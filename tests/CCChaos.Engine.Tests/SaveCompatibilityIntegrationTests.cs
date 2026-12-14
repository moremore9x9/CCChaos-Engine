using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Combat;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class SaveCompatibilityIntegrationTests(ITestOutputHelper output)
{
    // Formas sintéticas baseadas nos contratos dos lotes. Nenhum save real é copiado.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void HistoricalSnapshotsUpgradeAndReloadWithoutRegrants(int era)
    {
        var world = new DayTransitionTestWorld();
        FarmingSession original = world.Farming;
        SimulationClockState time = world.Clock.CaptureState() with { WorldTicks = 2 * GameCalendar.DayLengthTicks };
        DemoSaveData snapshot = world.CaptureBaseline(time) with { Npcs = RoomRoster(world) };
        var slots = new InventorySlotSaveData[Inventory.SlotCount];
        for (int index = 0; index < slots.Length; index++) slots[index] = new();
        slots[0] = new() { ItemId = FarmingItemIds.Hoe, Quantity = 1 };
        slots[1] = new() { ItemId = FarmingItemIds.WateringCan, Quantity = 1 };
        slots[2] = new() { ItemId = FarmingItemIds.CropASeed, Quantity = 8 };
        if (era >= 2)
        {
            slots[3] = new() { ItemId = FarmingItemIds.Axe, Quantity = 1 };
            slots[4] = new() { ItemId = FarmingItemIds.Pickaxe, Quantity = 1 };
            for (int hit = 0; hit < 10; hit++)
                world.Resources.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe, _ => true);
        }
        snapshot = snapshot with
        {
            CalendarVersion = era >= 2 ? DemoSaveData.CurrentCalendarVersion : 0,
            Farming = era == 0 ? null : original.State.CaptureState() with
            {
                Inventory = new InventorySaveData { Slots = slots },
            },
            Resources = era < 2 ? null : world.Resources.CaptureState(),
        };
        if (era >= 3) snapshot = snapshot with { Combat = CombatSaveData.Capture(36) };
        if (era >= 4) snapshot = snapshot with { Weather = ValleyWeather.FromLegacy(2) };
        string directory = Directory.CreateTempSubdirectory("ccchaos-21-migration-").FullName;
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new DesktopStorageLocation(directory), "save.json", 1);
            Assert.True(store.Save(snapshot).Succeeded);
            DemoSaveData upgraded = Canonicalize(store.Load().Value!);
            Assert.Equal(era >= 3 ? 36 : 100, upgraded.SavedPlayerHealth);
            Assert.Equal(WeatherKind.Sunny, upgraded.Weather!.Today);
            Assert.Equal(ValleyWeather.FromLegacy(2).Tomorrow, upgraded.Weather.Tomorrow);
            Assert.Equal(era >= 2 ? ResourceStage.Stump : ResourceStage.Intact,
                ResourceSession.Restore(world.Catalog, upgraded.Resources).Get("farm.tree.west_b").Stage);
            var inventory = Inventory.Restore(upgraded.Farming!.Inventory, original.Items);
            Assert.Equal(era == 0 ? 6 : 8, inventory.Count(FarmingItemIds.CropASeed));
            Assert.Equal(1, inventory.Count(FarmingItemIds.Axe));
            Assert.Equal(1, inventory.Count(FarmingItemIds.Pickaxe));
            Assert.Equal(0, inventory.Count(FarmingItemIds.StarterSword));
            Assert.Equal(SwordGrantResult.Granted, ArenaVisit.GrantSword(inventory, original.Items));
            upgraded = upgraded with { Farming = upgraded.Farming with { Inventory = inventory.CaptureState() } };
            Assert.True(store.Save(upgraded).Succeeded);
            DemoSaveData reloaded = Canonicalize(store.Load().Value!);
            Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(upgraded), JsonSerializer.SerializeToNode(reloaded)));
            Assert.Equal(SwordGrantResult.AlreadyOwned,
                ArenaVisit.GrantSword(Inventory.Restore(reloaded.Farming!.Inventory, original.Items), original.Items));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }

        DemoSaveData Canonicalize(DemoSaveData data)
        {
            data = data.MigrateCalendar();
            Assert.Equal(1, data.Validate(world.Maps, new Vector2(16), world.GetProp, world.Clock, world.Farmland, world.Catalog));
            FarmingSession restored = FarmingSession.RestoreForWorldDay(data.Farming, original.Items, original.Crops,
                original.Farmland, original.Messages, currentDay: 2);
            restored.ReconcileLegacyToolsOnLoad();
            return data with
            {
                CalendarVersion = DemoSaveData.CurrentCalendarVersion,
                Farming = restored.State.CaptureState(),
                Resources = ResourceSession.Restore(world.Catalog, data.Resources).CaptureState(),
                Combat = data.Combat ?? CombatSaveData.Capture(100),
                Weather = data.Weather ?? ValleyWeather.FromLegacy(2),
            };
        }
    }

    [Fact]
    public void AllAuthoredSoilsWithCropsRoundTripWithinTheExistingByteLimit()
    {
        var world = new DayTransitionTestWorld();
        FarmingSession farm = world.Farming;
        ValleyWeather rain = ValleyWeather.Create(1, 2);
        Assert.True(rain.IsRainy);
        int tiles = 0;
        foreach (var region in farm.Farmland.Regions)
        {
            for (int y = region.TileY; y < region.TileY + region.Height; y++)
            for (int x = region.TileX; x < region.TileX + region.Width; x++)
            {
                Assert.Equal(1, farm.Inventory.Add(FarmingItemIds.CropBSeed, 1, farm.Items));
                Assert.True(farm.UseTool(region.AreaId, x, y, FarmingItemIds.Hoe, rainWater: true).Succeeded);
                Assert.True(farm.Plant(region.AreaId, x, y, FarmingItemIds.CropBSeed).Succeeded);
                tiles++;
            }
        }
        Assert.Equal(1665, tiles);
        DemoSaveData snapshot = world.CaptureBaseline(world.Clock.CaptureState() with
        {
            WorldTicks = 2 * GameCalendar.DayLengthTicks,
        }) with { Npcs = RoomRoster(world), Weather = rain, Combat = CombatSaveData.Capture(51) };
        string directory = Directory.CreateTempSubdirectory("ccchaos-21-dense-").FullName;
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new DesktopStorageLocation(directory), "save.json", 1);
            Assert.True(store.Save(snapshot, out SaveWriteMetrics metrics).Succeeded);
            Assert.InRange(metrics.Bytes, 65536, 1024 * 1024);
            Assert.Equal(metrics.Bytes, new FileInfo(store.FilePath).Length);
            DemoSaveData loaded = store.Load().Value!;
            Assert.Equal(1, loaded.Validate(world.Maps, new Vector2(16), world.GetProp, world.Clock, world.Farmland, world.Catalog));
            FarmingSession restored = FarmingSession.Restore(loaded.Farming!, farm.Items, farm.Crops, farm.Farmland, farm.Messages);
            Assert.Equal(tiles, restored.State.Count);
            Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(snapshot), JsonSerializer.SerializeToNode(loaded)));
            output.WriteLine($"Snapshot com {tiles} solos cultivados e regados: {metrics.Bytes} bytes.");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static DemoNpc.State[] RoomRoster(DayTransitionTestWorld world) => world.Maps[1].Npcs.Select(npc =>
        new DemoNpc.State(new EntityState(npc.Id, npc.Position.X, npc.Position.Y), 0)).ToArray();
}
