using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game.Combat;
using CCChaos.Game.Containers;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Farming.Greenhouse;
using CCChaos.Game.Fishing;
using CCChaos.Game.Foraging;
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
    float PlayerEnergy = PlayerEnergyState.StartingMaximumEnergy,
    float PlayerMaximumEnergy = PlayerEnergyState.StartingMaximumEnergy,
    bool PlayerExhausted = false,
    ValleyWeather? Weather = null,
    PlayerProfile? Profile = null,
    ChestCollectionSaveData? Chests = null,
    GreenhouseState? Greenhouse = null,
    FruitTreeCollection? FruitTrees = null,
    WalletSaveData? Wallet = null,
    ShippingBinSaveData? ShippingBin = null,
    EconomyPricing? Pricing = null,
    CommerceState? Commerce = null,
    CommerceCatalog? CommerceCatalog = null,
    FishingState? Fishing = null,
    FishingCatalog? FishingCatalog = null,
    ulong? FishingWorldSeed = null,
    ForagingSession? Foraging = null,
    ForagingCatalog? ForagingCatalog = null,
    Func<string, int, int, bool>? ForagingOccupied = null);

/// <summary>Candidato validado, entregue para publicação somente após a gravação bem-sucedida.</summary>
internal sealed record DayTransitionPrepared<TScene>(
    DayTransitionPlan Plan,
    int SleepIndex,
    DemoSaveData Candidate,
    FarmingSession Farming,
    GreenhouseState Greenhouse,
    FruitTreeCollection FruitTrees,
    TScene WakeScene,
    FishingState? Fishing = null,
    ForagingSession? Foraging = null) where TScene : class;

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
        Func<DayTransitionPlan, int, DemoSaveData, FarmingSession, FruitTreeCollection, TScene> createWakeScene,
        Func<DemoSaveData, SaveWriteResult> write,
        Action<DayTransitionPrepared<TScene>> publish,
        Action<TScene> dispose,
        Action<string> onInvalid,
        Action<SaveWriteResult> onSaveFailed, Action<TScene>? prepareActivation = null,
        bool energyCollapse = false) where TScene : class
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(captureWakeNpcStates);
        ArgumentNullException.ThrowIfNull(createWakeScene);
        ArgumentNullException.ThrowIfNull(write);
        ArgumentNullException.ThrowIfNull(publish);
        ArgumentNullException.ThrowIfNull(dispose);
        ArgumentNullException.ThrowIfNull(onInvalid);
        ArgumentNullException.ThrowIfNull(onSaveFailed);

        if (voluntarySleep
            ? !DayTransitionPlanner.CanSleep(worldTicks)
            : !energyCollapse && !DayTransitionPlanner.RequiresCollapse(worldTicks))
        {
            return false;
        }

        // O colapso por energia pode ser detectado no mesmo update em que o relógio cruza
        // 26:00. Nesse instante o plano de energia não é mais elegível; o colapso por horário
        // é o caminho canônico e evita um retry permanente de fade sem transição.
        DayTransitionPlan plan;
        if (voluntarySleep)
            plan = DayTransitionPlanner.PlanSleep(worldTicks);
        else if (energyCollapse && !DayTransitionPlanner.RequiresCollapse(worldTicks))
            plan = DayTransitionPlanner.PlanEnergyCollapse(worldTicks);
        else
            plan = DayTransitionPlanner.PlanCollapse(worldTicks);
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
        GreenhouseState candidateGreenhouse = context.Greenhouse ?? GreenhouseState.Default;
        FruitTreeCollection candidateFruitTrees = context.FruitTrees is null
            ? FruitTreeCollection.Create()
            : FruitTreeCollectionSaveData.RestoreOrEmpty(context.FruitTrees.CaptureState());
        FishingState? candidateFishing = context.Fishing;
        ForagingSession? candidateForaging = context.Foraging;
        try
        {
            int wakeHealth = PlayerCombatState.GetWakeHealth(context.PlayerHealth, voluntarySleep);
            float wakeEnergy = PlayerEnergyState.CalculateWakeEnergy(context.PlayerEnergy,
                context.PlayerMaximumEnergy, context.PlayerExhausted, worldTicks);
            var climates = new Dictionary<string, AreaClimate>(StringComparer.Ordinal);
            foreach (MapAssets.Definition map in context.Maps) climates[map.Id] = map.Climate;
            candidateFarming = plan.PrepareFarming(context.Farming,
                areaId => climates.TryGetValue(areaId, out AreaClimate climate) ? climate : AreaClimate.Outdoor);
            candidateFruitTrees.AdvanceDay(plan.FarmingDay,
                FruitTreeCollection.SeasonForDay(plan.FarmingDay),
                tree => string.Equals(tree.AreaId, GreenhouseDefinition.AreaId, StringComparison.Ordinal));
            SprinklerIrrigation.Apply(candidateFarming.State, candidateFarming.Crops,
                candidateFarming.Farmland, context.WorldState);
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
                Energy = EnergySaveData.Capture(wakeEnergy, context.PlayerMaximumEnergy, exhausted: false),
                ContentRevision = DemoSaveData.CurrentContentRevision,
                Chests = context.Chests,
                Greenhouse = candidateGreenhouse.CaptureState(),
                FruitTrees = candidateFruitTrees.CaptureState().ToEmbeddedSaveData(),
            };
            if (context.Profile is not null) candidate = candidate with { Profile = context.Profile };
            if (wakeWeather is not null) candidate = candidate with { Weather = wakeWeather };
            if (context.Fishing is not null && context.FishingCatalog is not null)
            {
                candidateFishing = context.Fishing.AdvanceDay(context.FishingCatalog, plan.FarmingDay,
                    GameDate.FromDayIndex(plan.FarmingDay).SeasonIndex,
                    wakeWeather?.Today ?? WeatherKind.Sunny, context.FishingWorldSeed);
                candidate = candidate with { Fishing = candidateFishing.Capture() };
            }
            if (context.Foraging is not null && context.ForagingCatalog is not null)
            {
                candidateForaging = context.Foraging.Clone();
                candidateForaging.AdvanceDay(plan.FarmingDay,
                    wakeWeather?.Today ?? WeatherKind.Sunny,
                    context.FishingWorldSeed ?? context.Weather?.Seed, context.ForagingOccupied);
                candidate = candidate with { Foraging = candidateForaging.CaptureState() };
            }
            if (context.Wallet is not null) candidate = candidate with { Wallet = context.Wallet };
            if (context.Commerce is not null) candidate = candidate with { Commerce = context.Commerce.Capture() };
            if (context.ShippingBin is not null)
            {
                if (context.Pricing is null)
                    throw new InvalidDataException("A remessa diária requer a tabela de preços da economia.");
                ShippingBin bin = ShippingBin.Restore(context.ShippingBin, context.Farming.Items,
                    context.Pricing);
                Wallet activeWallet = context.Wallet is null
                    ? Wallet.Create(context.Pricing)
                    : Wallet.Restore(context.Wallet, context.Pricing);
                ShippingSale sale = ShippingBin.SellAll(bin, activeWallet, context.Pricing,
                    context.Farming.Items, plan.FarmingDay);
                candidate = candidate with
                {
                    Wallet = sale.Wallet.CaptureState(),
                    ShippingBin = sale.ClearedBin,
                };
                if (sale.Summary is not null)
                    candidate = candidate with { ShippingSummary = sale.Summary };
            }
            if (context.CommerceCatalog is not null && context.Commerce is not null)
            {
                if (context.Pricing is null || context.Weather is null)
                    throw new InvalidDataException(
                        "O comércio diário requer preços, clima e catálogo comercial.");
                CommerceState commerce = context.Commerce.Restock(context.CommerceCatalog,
                    plan.FarmingDay);
                commerce = commerce.EnsureItinerantOffer(context.CommerceCatalog,
                    context.Farming.Items, context.Pricing, context.Weather.Seed,
                    plan.WakeWorldTicks);
                candidate = candidate with { Commerce = commerce.Capture() };
            }
            // A validação usa a sessão de recursos ativa e confere colisão restaurada antes de
            // player, NPCs e objetos persistidos, preservando posições liberadas por recursos.
            candidate.Validate(context.Maps, context.PlayerSize, context.GetProp,
                context.ValidationClock, context.Farmland, context.Resources.Catalog);
            wakeScene = createWakeScene(plan, sleepIndex, candidate, candidateFarming, candidateFruitTrees);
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
        var prepared = new DayTransitionPrepared<TScene>(plan, sleepIndex, candidate, candidateFarming,
            candidateGreenhouse, candidateFruitTrees, wakeScene, candidateFishing, candidateForaging);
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
