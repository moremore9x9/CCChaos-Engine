using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Farming.Greenhouse;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Regressões do override de data da Developer Tools: o candidato deve sincronizar o dia
/// agrícola com o clima determinístico sem simular efeitos retroativos e sem derrubar o jogo.
/// </summary>
public sealed class DeveloperDateOverrideTests
{
    [Fact]
    public void DateOverrideSynchronizesFarmingAndFruitTreesAndValidates()
    {
        var world = new DayTransitionTestWorld();
        const uint seed = 4242;
        long currentTicks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
        long targetTicks = currentTicks + GameCalendar.DayLengthTicks;
        DemoSaveData currentState = world.CaptureBaseline(new SimulationClockState(currentTicks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator)) with
        {
            Weather = ValleyWeather.Create(seed, 2),
            Greenhouse = GreenhouseSaveData.CreateUnrestored(),
            FruitTrees = new FruitTreesSaveData { LastAdvancedDay = 1, Trees = [] },
        };

        DemoSaveData? candidate = DemoGame.TryCreateDateOverrideCandidate(currentState, targetTicks,
            out string error);

        Assert.NotNull(candidate);
        Assert.Empty(error);
        Assert.Equal(3, GameCalendar.DayIndex(candidate.WorldTime.WorldTicks));
        Assert.Equal(targetTicks, candidate.WorldTime.WorldTicks);
        Assert.Equal(3, candidate.Farming!.LastProcessedDay);
        Assert.Equal(3, candidate.FruitTrees!.LastAdvancedDay);
        Assert.NotNull(candidate.Weather);
        Assert.Equal(3, candidate.Weather!.Day);
        candidate.Validate(world.Maps, new Vector2(16, 16), world.GetProp, world.Clock,
            world.Farmland, world.Catalog);
    }

    [Fact]
    public void DateOverrideIntoFixedRainDayUsesDeterministicRainWeather()
    {
        var world = new DayTransitionTestWorld();
        const uint seed = 4242;
        long currentTicks = GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
        long targetTicks = currentTicks + GameCalendar.DayLengthTicks;
        DemoSaveData currentState = world.CaptureBaseline(new SimulationClockState(currentTicks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator)) with
        {
            Weather = ValleyWeather.Create(seed, 1),
            Farming = world.Farming.State.CaptureState() with { LastProcessedDay = 1 },
        };

        DemoSaveData? candidate = DemoGame.TryCreateDateOverrideCandidate(currentState, targetTicks,
            out string error);

        Assert.NotNull(candidate);
        Assert.Empty(error);
        Assert.Equal(2, GameCalendar.DayIndex(candidate.WorldTime.WorldTicks));
        Assert.Equal(2, candidate.Weather!.Day);
        Assert.True(candidate.Weather.IsRainy);
        Assert.Equal(2, candidate.Farming!.LastProcessedDay);
        candidate.Validate(world.Maps, new Vector2(16, 16), world.GetProp, world.Clock,
            world.Farmland, world.Catalog);
    }

    [Fact]
    public void DateOverrideRejectsTargetBehindProcessedDayWithoutThrowing()
    {
        var world = new DayTransitionTestWorld();
        const uint seed = 4242;
        long currentTicks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
        long targetTicks = currentTicks - GameCalendar.DayLengthTicks;
        DemoSaveData currentState = world.CaptureBaseline(new SimulationClockState(currentTicks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator)) with
        {
            Weather = ValleyWeather.Create(seed, 2),
        };

        DemoSaveData? candidate = DemoGame.TryCreateDateOverrideCandidate(currentState, targetTicks,
            out string error);

        Assert.Null(candidate);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void DayTransitionHandsCandidateFruitTreesToWakeSceneAndSave()
    {
        var world = new DayTransitionTestWorld();
        long ticks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
        var time = new SimulationClockState(ticks, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        var context = world.Context(time) with { FruitTrees = FruitTreeCollection.Create() };
        FruitTreeCollection? sceneTrees = null;
        DayTransitionPrepared<object>? published = null;

        bool transitioned = DayTransitionRunner.TryRun(ticks, true, context,
            (map, _) => map.Npcs.Select(entry => new CCChaos.Game.DemoNpc.State(
                new EntityState(entry.Id, entry.Position.X, entry.Position.Y), 0)).ToArray(),
            (_, _, _, _, trees) => { sceneTrees = trees; return new object(); },
            _ => new SaveWriteResult(true),
            value => published = value,
            _ => { }, _ => Assert.Fail("Transição válida não deveria falhar."),
            _ => Assert.Fail("Gravação simulada não deveria falhar."));

        Assert.True(transitioned);
        Assert.NotNull(published);
        Assert.NotNull(sceneTrees);
        Assert.Same(published!.FruitTrees, sceneTrees);
        Assert.Equal(3, published.Candidate.FruitTrees!.LastAdvancedDay);
    }
}
