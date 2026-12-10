using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class AtmosphereTests
{
    [Fact]
    public void ParticleLifetimeIntegrationSaturationAndReuseAreBounded()
    {
        var pool = new ParticlePool(1);
        Particle particle = new() { Position = new(10, 0), Velocity = new(4, 0), Acceleration = new(2, 0), Lifetime = 1 };
        Assert.True(pool.Emit(particle));
        Assert.False(pool.Emit(particle));
        Assert.Equal(1, pool.Dropped);
        pool.Update(TimeSpan.FromSeconds(.5));
        Assert.Equal(12.25f, pool.Active[0].Position.X);
        pool.Update(TimeSpan.Zero);
        Assert.Equal(.5f, pool.Active[0].Opacity);
        pool.Update(TimeSpan.FromDays(1));
        Assert.Empty(pool.Active.ToArray());
        Assert.True(pool.Emit(particle));
        pool.Clear();
        pool.Clear();
        Assert.Equal(0, pool.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => pool.Emit(particle with { Spin = float.NaN }));
        float remainder = 0;
        Assert.Equal(10, ParticlePool.CountDue(ref remainder, TimeSpan.FromDays(1), 100, 10));
        Assert.Equal(0, ParticlePool.CountDue(ref remainder, TimeSpan.Zero, 100, 10));
    }

    [Fact]
    public void EqualVisualEventSequencesProduceTheSameParticlesAndPausePreservesThem()
    {
        var first = new SceneEffects(64, 16, ["0", "1", "2"], ["0", "1"]);
        var second = new SceneEffects(64, 16, ["0", "1", "2"], ["0", "1"]);
        var view = new Rectangle(0, 0, 480, 270);
        var origin = new Vector2(12, 24);
        first.Damage(origin, 2, player: false, defeated: false);
        second.Damage(origin, 2, player: false, defeated: false);
        first.Pickup(origin, 1);
        second.Pickup(origin, 1);
        Assert.Equal(first.WorldParticles.ToArray(), second.WorldParticles.ToArray());
        Particle[] paused = first.WorldParticles.ToArray();
        first.Update(TimeSpan.Zero, WeatherKind.Rain, 0, view.Size, view);
        Assert.Equal(paused, first.WorldParticles.ToArray());
        first.Update(TimeSpan.FromSeconds(1), WeatherKind.Sunny, 0, view.Size, view);
        Assert.Empty(first.WorldParticles.ToArray());
    }

    [Theory]
    [InlineData(1, 0, 1, .001, WeatherKind.Sunny)]
    [InlineData(1, 0, 2, .001, WeatherKind.Sunny)]
    [InlineData(1, 0, 3, .99, WeatherKind.Rain)]
    [InlineData(1, 0, 4, .001, WeatherKind.Sunny)]
    [InlineData(1, 0, 5, .001, WeatherKind.Sunny)]
    [InlineData(1, 0, 6, .01, WeatherKind.Rain)]
    [InlineData(2, 0, 6, .04, WeatherKind.Storm)]
    [InlineData(2, 0, 6, .046, WeatherKind.Rain)]
    [InlineData(2, 0, 6, .183, WeatherKind.Wind)]
    [InlineData(2, 0, 6, .347, WeatherKind.Sunny)]
    [InlineData(1, 1, 13, .99, WeatherKind.Storm)]
    [InlineData(2, 1, 26, .99, WeatherKind.Storm)]
    [InlineData(2, 1, 10, .127, WeatherKind.Storm)]
    [InlineData(2, 1, 10, .128, WeatherKind.Rain)]
    [InlineData(2, 1, 10, .15, WeatherKind.Sunny)]
    [InlineData(2, 2, 6, .67, WeatherKind.Wind)]
    [InlineData(2, 2, 6, .674, WeatherKind.Sunny)]
    [InlineData(2, 3, 4, .6299, WeatherKind.Snow)]
    [InlineData(2, 3, 4, .63, WeatherKind.Sunny)]
    public void WeatherMatchesForcedDaysAndWeightEdges(int year, int season, int day, double value, object expected) =>
        Assert.Equal((WeatherKind)expected, ValleyWeather.Resolve(new GameDate(year, season, day), value));

    [Fact]
    public void WeatherSurvivesNewYearAndLegacyTodayDoesNotAlterForecast()
    {
        ValleyWeather legacy = ValleyWeather.FromLegacy(2);
        legacy.Validate(2);
        Assert.Equal(WeatherKind.Sunny, legacy.Today);
        Assert.Equal(WeatherKind.Rain, ValleyWeather.Forecast(legacy.Seed, 2));
        Assert.False(legacy.NextDay(3).LegacyToday);
        ValleyWeather yearEnd = ValleyWeather.Create(1000, GameCalendar.DaysPerYear - 1);
        Assert.Equal(WeatherKind.Sunny, yearEnd.Tomorrow);
        Assert.Equal(yearEnd.Tomorrow, yearEnd.NextDay(GameCalendar.DaysPerYear).Today);
        Assert.Throws<InvalidDataException>(() => (legacy with { Seed = 0 }).Validate(2));
        Assert.Throws<InvalidDataException>(() => (yearEnd with { Tomorrow = WeatherKind.Snow }).Validate(yearEnd.Day));
        Assert.Throws<InvalidDataException>(() => yearEnd.Validate(20));
    }

    [Fact]
    public void CurrentWeatherOverrideRoundTripsWithoutApplyingRainToExistingSoil()
    {
        var world = new DayTransitionTestWorld();
        Assert.True(world.Farming.UseTool("farm", 9, 24, FarmingItemIds.Hoe).Succeeded);
        ValleyWeather baseline = ValleyWeather.Create(901, 2);
        JsonObject versionOneJson = JsonSerializer.SerializeToNode(baseline)!.AsObject();
        versionOneJson[nameof(ValleyWeather.Version)] = ValleyWeather.PreviousVersion;
        versionOneJson.Remove(nameof(ValleyWeather.TodayOverridden));
        versionOneJson.Remove(nameof(ValleyWeather.TomorrowOverridden));
        versionOneJson.Remove(nameof(ValleyWeather.TodayEffectsApplied));
        ValleyWeather versionOne = JsonSerializer.Deserialize<ValleyWeather>(versionOneJson)!;
        versionOne.Validate(2);
        Assert.True(versionOne.TodayEffectsApplied);

        ValleyWeather overridden = baseline.OverrideToday(WeatherKind.Rain);
        Assert.Equal(ValleyWeather.CurrentVersion, overridden.Version);
        overridden.Validate(2);
        overridden.ValidateSoil(world.Farming.State.CaptureState(), world.Maps);
        Assert.False(world.Farming.State.GetTile("farm", 9, 24).IsWatered);

        ValleyWeather restored = JsonSerializer.Deserialize<ValleyWeather>(
            JsonSerializer.Serialize(overridden))!;
        Assert.Equal(overridden, restored);
        Assert.True(restored.TodayOverridden);
        Assert.False(restored.TodayEffectsApplied);
    }

    [Fact]
    public void DawnRainWatersBothOutdoorAreasAfterGrowthAndRetryPublishesOnce()
    {
        var world = new DayTransitionTestWorld();
        var farm = FarmingSession.CreateStarting(world.Farming.Items, world.Farming.Crops,
            world.Farmland, world.Farming.Messages, lastProcessedDay: 3);
        Assert.True(farm.UseTool("farm", 12, 20, FarmingItemIds.Hoe).Succeeded);
        Assert.True(farm.Plant("farm", 12, 20, FarmingItemIds.CropASeed).Succeeded);
        Assert.True(farm.UseTool("farm", 9, 24, FarmingItemIds.Hoe).Succeeded);
        long ticks = GameCalendar.DayLengthTicks * 3 + 8 * TimeSpan.TicksPerHour;
        var time = new SimulationClockState(ticks, 0, DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        ValleyWeather today = ValleyWeather.Create(901, 3);
        Assert.Equal(WeatherKind.Sunny, today.Today);
        Assert.Equal(WeatherKind.Sunny, today.Tomorrow);
        today = today.OverrideTomorrow(WeatherKind.Rain);
        Assert.True(today.TomorrowOverridden);
        DayTransitionContext context = world.Context(time) with { Farming = farm, Weather = today, PlayerHealth = 40 };
        int published = 0, disposed = 0;
        bool Run(bool allow)
        {
            return DayTransitionRunner.TryRun(ticks, true, context,
                (map, _) => map.Npcs.Select(n => new DemoNpc.State(
                    new CCChaos.Engine.Entities.EntityState(n.Id, n.Position.X, n.Position.Y), 0)).ToArray(),
                (_, _, _, _) => new object(),
                candidate =>
                {
                    Assert.Equal(WeatherKind.Rain, candidate.Weather!.Today);
                    Assert.True(candidate.Weather.TodayOverridden);
                    Assert.True(candidate.Weather.TodayEffectsApplied);
                    Assert.Equal(100, candidate.SavedPlayerHealth);
                    return new SaveWriteResult(allow, allow ? null : "falha de teste");
                },
                prepared =>
                {
                    published++;
                    var watered = prepared.Farming.State.GetTile("farm", 12, 20);
                    Assert.True(watered.IsWatered);
                    Assert.Equal(0, watered.Crop!.DaysInPhase);
                    Assert.True(prepared.Farming.State.GetTile("farm", 9, 24).IsWatered);
                    Assert.Equal(4, prepared.Farming.LastProcessedDay);
                }, _ => disposed++, err => throw new InvalidOperationException(err), _ => { });
        }
        Assert.False(Run(false));
        Assert.Equal(0, published);
        Assert.Equal(1, disposed);
        Assert.False(farm.State.GetTile("farm", 12, 20).IsWatered);
        Assert.False(farm.State.GetTile("farm", 9, 24).IsWatered);
        Assert.Equal(3, farm.LastProcessedDay);
        Assert.True(Run(true));
        Assert.Equal(1, published);
    }

    [Fact]
    public void TillingInRainKeepsWaterAfterPlantingAndDrySaveIsRejected()
    {
        var world = new DayTransitionTestWorld();
        var farm = world.Farming;
        ValleyWeather rain = ValleyWeather.Create(901, 2);
        Assert.True(farm.UseTool("farm", 9, 24, FarmingItemIds.Hoe, rainWater: rain.IsRainy).Tile.IsWatered);
        Assert.True(farm.Plant("farm", 9, 24, FarmingItemIds.CropASeed).Tile.IsWatered);
        rain.ValidateSoil(farm.State.CaptureState(), world.Maps);
        Assert.Throws<InvalidDataException>(() =>
            rain.ValidateSoil(farm.State.CaptureState() with { Areas = [null!] }, world.Maps));
        Assert.True(farm.UseTool("farm", 12, 20, FarmingItemIds.Hoe).Succeeded);
        Assert.Throws<InvalidDataException>(() => rain.ValidateSoil(farm.State.CaptureState(), world.Maps));
        farm.AdvanceToDay(3);
        Assert.False(farm.State.GetTile("farm", 9, 24).IsWatered);
        Assert.NotNull(farm.State.GetTile("farm", 9, 24).Crop);
    }

    [Fact]
    public void EffectAcceptsLiveResourceOutcomeOnlyAndCancelsPoseOnSelection()
    {
        var harness = new ResourceGameplayHarness(ResourceGameplayHarness.LoadFarmMap(),
            ResourceGameplayHarness.LoadCatalog(), "farm");
        var effects = new SceneEffects(64, 16, ["0", "1", "2"], ["0", "1"]);
        ResourceState tree = harness.Session.Get("farm.tree.west_a");
        Point left = new(-1, 0);
        Assert.False(effects.Resource(harness.Execute(tree, FarmingItemIds.Hoe), true, FarmingItemIds.Hoe, Vector2.Zero, left));
        Assert.Equal(0, effects.Count);
        for (int hit = 0; hit < 10; hit++)
            Assert.Equal(hit == 9, effects.Resource(harness.Execute(tree, FarmingItemIds.Axe), true,
                FarmingItemIds.Axe, new Vector2(40, 40), left));
        Assert.Equal(ResourceStage.Stump, tree.Stage);
        Assert.Equal(12, harness.Farming.Inventory.Count(FarmingItemIds.Wood));
        Assert.Equal(10, effects.Events);
        Assert.Equal(EffectArt.PoseFrame(ToolPose.Axe, 1, left), effects.Pose(FarmingItemIds.Axe));
        Assert.Null(effects.Pose(FarmingItemIds.Pickaxe));
        Assert.Null(effects.Pose(FarmingItemIds.Axe));
        effects.Clear();
        Assert.Equal(0, effects.Count);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 20)]
    [InlineData(2, 19)]
    [InlineData(3, 18)]
    public void LightingReachesNightOnScheduleAndPreservesRgbMultiplication(int season, int night)
    {
        long At(int hour) => season * 28L * GameCalendar.DayLengthTicks + (hour - 6) * TimeSpan.TicksPerHour;
        Color day = ValleyWeather.Ambient(AreaClimate.Outdoor, At(8), WeatherKind.Sunny, out float dayLights);
        Color end = ValleyWeather.Ambient(AreaClimate.Outdoor, At(night), WeatherKind.Sunny, out float nightLights);
        Color dawn = ValleyWeather.Ambient(AreaClimate.Outdoor, At(6), WeatherKind.Sunny, out _);
        Assert.True(day.R > dawn.R && dawn.R > end.R);
        Assert.Equal(0, dayLights);
        Assert.Equal(1, nightLights);
        Assert.Equal(end, ValleyWeather.Ambient(AreaClimate.Outdoor, At(24), WeatherKind.Sunny, out _));
        Assert.Equal(end, ValleyWeather.Ambient(AreaClimate.Outdoor, At(26), WeatherKind.Sunny, out _));
        Assert.True(ValleyWeather.Ambient(AreaClimate.Outdoor, At(8), WeatherKind.Rain, out _).R < day.R);
        Assert.Equal(ValleyWeather.Ambient(AreaClimate.Protected, At(6), WeatherKind.Sunny, out _),
            ValleyWeather.Ambient(AreaClimate.Protected, At(24), WeatherKind.Storm, out _));
        var pixel = new Color(200, 100, 50, 255);
        Assert.Equal(1, Light2D.RadialFalloff(0));
        Assert.Equal(.25f, Light2D.RadialFalloff(.5f));
        Assert.Equal(0, Light2D.RadialFalloff(1));
        Assert.Equal(pixel, Light2D.Compose(pixel, Color.White));
        Assert.Equal(new Color(100, 50, 25, 255), Light2D.Compose(pixel, new Color(128, 128, 128)));
        var camera = new Camera2D { Position = new Vector2(10, 10), Zoom = 2 };
        Light2D light = new(new Vector2(28), 5, Color.White, 1);
        Assert.True(light.TryProject(camera, new Point(480, 270), out Rectangle bounds));
        Assert.Equal(new Rectangle(26, 26, 20, 20), bounds);
        Assert.False((light with { Position = new Vector2(999) }).TryProject(camera, new Point(480, 270), out _));
    }

    [Theory]
    [InlineData(75)]
    [InlineData(150)]
    public void AtmosphereOptionsStayInsideViewportAndAreSessionOnly(int percent)
    {
        var ui = new DemoUiState(new Point(480, 270), percent);
        Assert.False(ui.LightFlashes);
        Assert.False(ui.LightFlashes);
        Assert.Equal(65, ui.SnowOpacity);
        Assert.True(ui.OpenMenu());
        ui.ApplyMenuPreferences(true, true, 100);
        Assert.True(ui.LightFlashes);
        Assert.Equal(100, ui.SnowOpacity);
        ui.ApplyMenuPreferences(false, false, 0);
        Assert.False(ui.LightFlashes);
        Assert.False(ui.ShowDiagnosticsAndHints);
        Assert.Equal(0, ui.SnowOpacity);
        Assert.True(ui.CloseMenu());
        Assert.Equal(0, ui.SnowOpacity);
    }
}
