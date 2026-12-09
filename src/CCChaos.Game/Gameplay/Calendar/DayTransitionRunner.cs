using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game.Combat;
using CCChaos.Game.Containers;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Calendar;

/// <summary>Entradas Game-owned imutáveis da transação de dia; a cena de despertar é criada por callback.</summary>
internal sealed record DayTransitionContext(
    FarmingSession Farming,
    ResourceSession Resources,
    WorldState WorldState,
    SimulationClockState ClockState,
    DemoAudioSettings Audio,
    Vector2 PlayerSize,
    IReadOnlyList<MapAssets.Definition> Maps,
    Func<string, PropAssets.PropDefinition> GetProp,
    SimulationClock ValidationClock,
    FarmlandCatalog Farmland,
    int PlayerHealth = PlayerCombatState.MaximumHealth,
    ValleyWeather? Weather = null,
    PlayerProfile? Profile = null,
    ChestCollectionSaveData? Chests = null);

/// <summary>Candidato validado, entregue para publicação somente após a gravação bem-sucedida.</summary>
internal sealed record DayTransitionPrepared<TScene>(
    DayTransitionPlan Plan,
    int SleepIndex,
    DemoSaveData Candidate,
    FarmingSession Farming,
    TScene WakeScene) where TScene : class;

/// <summary>
/// Orquestra a transação compartilhada por sono voluntário e colapso: prepara um candidato a
/// partir do estado vivo, valida, grava e publica somente depois da gravação bem-sucedida.
/// A cena concreta é injetada pelo chamador, que mantém a posse de câmera, gráficos e input.
/// </summary>
internal static class DayTransitionRunner
{
    public static bool TryRun<TScene>(long worldTicks, bool voluntarySleep,
        DayTransitionContext context,
        Func<MapAssets.Definition, long, DemoNpc.State[]> captureWakeNpcStates,
        Func<DayTransitionPlan, int, DemoSaveData, FarmingSession, TScene> createWakeScene,
        Func<DemoSaveData, SaveWriteResult> write,
        Action<DayTransitionPrepared<TScene>> publish,
        Action<TScene> dispose,
        Action<string> onInvalid,
        Action<SaveWriteResult> onSaveFailed, Action<TScene>? prepareActivation = null) where TScene : class
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(captureWakeNpcStates);
        ArgumentNullException.ThrowIfNull(createWakeScene);
        ArgumentNullException.ThrowIfNull(write);
        ArgumentNullException.ThrowIfNull(publish);
        ArgumentNullException.ThrowIfNull(dispose);
        ArgumentNullException.ThrowIfNull(onInvalid);
        ArgumentNullException.ThrowIfNull(onSaveFailed);

        if (voluntarySleep ? !DayTransitionPlanner.CanSleep(worldTicks)
            : !DayTransitionPlanner.RequiresCollapse(worldTicks))
        {
            return false;
        }

        DayTransitionPlan plan = voluntarySleep
            ? DayTransitionPlanner.PlanSleep(worldTicks)
            : DayTransitionPlanner.PlanCollapse(worldTicks);
        int sleepIndex = -1;
        for (int i = 0; i < context.Maps.Count; i++)
        {
            if (!context.Maps[i].SleepPoint.HasValue) continue;
            sleepIndex = i;
            break;
        }
        if (sleepIndex < 0)
        {
            onInvalid("Nenhum mapa declara ponto de sono.");
            return false;
        }

        MapAssets.Definition wakeMap = context.Maps[sleepIndex];
        TScene? wakeScene = null;
        DemoSaveData candidate;
        FarmingSession candidateFarming;
        try
        {
            int wakeHealth = PlayerCombatState.GetWakeHealth(context.PlayerHealth, voluntarySleep);
            candidateFarming = plan.PrepareFarming(context.Farming);
            ValleyWeather? wakeWeather = context.Weather?.NextDay(plan.FarmingDay);
            if (wakeWeather is { IsRainy: true }) candidateFarming.State.WaterOutdoorSoil(context.Maps);
            Vector2 wake = wakeMap.GetSpawn(MapAssets.WakeSpawnName);
            DemoNpc.State[] npcs = captureWakeNpcStates(wakeMap, plan.WakeWorldTicks);
            candidate = DemoSaveData.Capture(wakeMap.Id, new EntityState("player", wake.X, wake.Y), npcs,
                context.Audio, context.WorldState, plan.CreateClockState(context.ClockState),
                candidateFarming.State.CaptureState(), context.Resources.CaptureState(),
                DemoSaveData.CurrentCalendarVersion) with
            {
                Combat = CombatSaveData.Capture(wakeHealth),
                ContentRevision = DemoSaveData.CurrentContentRevision,
                Chests = context.Chests,
            };
            if (context.Profile is not null) candidate = candidate with { Profile = context.Profile };
            if (wakeWeather is not null) candidate = candidate with { Weather = wakeWeather };
            // A validação usa a sessão de recursos ativa e confere colisão restaurada antes de
            // player, NPCs e objetos persistidos, preservando posições liberadas por recursos.
            candidate.Validate(context.Maps, context.PlayerSize, context.GetProp,
                context.ValidationClock, context.Farmland, context.Resources.Catalog);
            wakeScene = createWakeScene(plan, sleepIndex, candidate, candidateFarming);
            prepareActivation?.Invoke(wakeScene);
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException
            or InvalidOperationException)
        {
            if (wakeScene is not null) dispose(wakeScene);
            onInvalid(exception.Message);
            return false;
        }

        // O registro e a ativação do candidato são preparados antes da publicação no disco.
        var prepared = new DayTransitionPrepared<TScene>(plan, sleepIndex, candidate, candidateFarming, wakeScene);
        SaveWriteResult result = default;
        try { result = write(candidate); }
        finally
        {
            if (!result.Succeeded) dispose(wakeScene);
        }
        if (!result.Succeeded)
        {
            onSaveFailed(result);
            return false;
        }

        publish(prepared);
        return true;
    }
}
