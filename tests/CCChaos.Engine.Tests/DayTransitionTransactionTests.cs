using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Fecha a lacuna do 18C no caminho compartilhado por sono e colapso: falha de gravação não
/// publica candidato, o save antigo permanece, e a repetição avança exatamente um dia.
/// </summary>
public sealed class DayTransitionTransactionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FailedWriteDoesNotPublishAndRetryAdvancesExactlyOneDay(bool voluntarySleep)
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine(Path.GetTempPath(), $"ccchaos-18d-day-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 2 * GameCalendar.DayLengthTicks
                + (voluntarySleep ? 8 : 20) * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);
            string savePath = Path.Combine(directory, "save.json");
            byte[] oldSave = File.ReadAllBytes(savePath);

            world.PrepareDirtyLiveState();
            int wood = world.Farming.Inventory.Count(FarmingItemIds.Wood);
            int stone = world.Farming.Inventory.Count(FarmingItemIds.Stone);
            DayTransitionPrepared<WakeScene>? prepared = null;
            int published = 0;
            int disposed = 0;
            string? invalid = null;
            SaveWriteResult? writeFailure = null;

            bool first = DayTransitionRunner.TryRun(ticks, voluntarySleep, world.Context(time),
                AuthoredNpcStates, (_, _, _, _) => new WakeScene(),
                _ => new SaveWriteResult(false, "falha simulada"),
                value => { published++; prepared = value; },
                _ => disposed++, message => invalid = message, result => writeFailure = result);

            Assert.False(first);
            Assert.Equal(0, published);
            Assert.True(invalid is null, invalid);
            Assert.Equal(1, disposed);
            Assert.Equal("falha simulada", writeFailure?.Error);
            Assert.Null(prepared);
            Assert.True(oldSave.SequenceEqual(File.ReadAllBytes(savePath)));
            Assert.Equal(2, world.Farming.LastProcessedDay);
            Assert.Equal(0, world.Farming.State.GetTile("courtyard", 12, 20).Crop!.Phase);
            Assert.Equal(ResourceStage.Stump, world.Resources.Get("farm.tree.west_b").Stage);
            Assert.Equal(5, world.Resources.Get("farm.tree.west_b").RemainingHits);
            Assert.Equal(wood, world.Farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(stone, world.Farming.Inventory.Count(FarmingItemIds.Stone));

            writeFailure = null;
            bool retry = DayTransitionRunner.TryRun(ticks, voluntarySleep, world.Context(time),
                AuthoredNpcStates, (_, _, _, _) => new WakeScene(), store.Save,
                value => { published++; prepared = value; },
                _ => disposed++, message => invalid = message, result => writeFailure = result);

            Assert.True(retry);
            Assert.Equal(1, published);
            Assert.Equal(1, disposed);
            Assert.Null(invalid);
            Assert.Null(writeFailure);
            DayTransitionPrepared<WakeScene> result = prepared!;
            Assert.Equal(3, result.Plan.FarmingDay);
            Assert.Equal(3, result.Farming.LastProcessedDay);
            Assert.Equal(3, result.Candidate.WorldTime.WorldTicks / GameCalendar.DayLengthTicks);
            Assert.Equal(1, result.Farming.State.GetTile("courtyard", 12, 20).Crop!.Phase);
            Assert.False(result.Farming.State.GetTile("courtyard", 12, 20).IsWatered);
            Assert.Equal(wood, result.Farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(stone, result.Farming.Inventory.Count(FarmingItemIds.Stone));
            Assert.Single(result.Candidate.Npcs);
            Assert.Equal("room.greeter", result.Candidate.Npcs[0].Entity.Id);

            var restored = ResourceSession.Restore(world.Catalog, result.Candidate.Resources);
            Assert.Equal(ResourceStage.Stump, restored.Get("farm.tree.west_b").Stage);
            Assert.Equal(5, restored.Get("farm.tree.west_b").RemainingHits);
            Assert.True(restored.BlocksCell("farm", 3, 25));
            Assert.Equal(ResourceStage.Removed, restored.Get("farm.rock.west").Stage);
            Assert.False(restored.BlocksCell("farm", 4, 27));
            Assert.Equal(2, world.Farming.LastProcessedDay);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.Equal(3, loaded.Value!.WorldTime.WorldTicks / GameCalendar.DayLengthTicks);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ValidationFailureDoesNotCreateWriteOrPublishCandidate()
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine(Path.GetTempPath(), $"ccchaos-18d-invalid-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);
            string savePath = Path.Combine(directory, "save.json");
            byte[] oldSave = File.ReadAllBytes(savePath);

            world.PrepareDirtyLiveState();
            int wood = world.Farming.Inventory.Count(FarmingItemIds.Wood);
            int stone = world.Farming.Inventory.Count(FarmingItemIds.Stone);
            int created = 0;
            int written = 0;
            int published = 0;
            int disposed = 0;
            string? invalid = null;

            // O roster vazio viola a exigência de todos os NPCs da área ativa antes de criar a cena.
            bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, world.Context(time),
                (_, _) => [],
                (_, _, _, _) => { created++; return new WakeScene(); },
                _ => { written++; return new SaveWriteResult(true); },
                _ => published++, _ => disposed++, message => invalid = message, _ => { });

            Assert.False(result);
            Assert.Equal(0, created);
            Assert.Equal(0, written);
            Assert.Equal(0, published);
            Assert.Equal(0, disposed);
            Assert.Contains("room.greeter", invalid);
            Assert.True(oldSave.SequenceEqual(File.ReadAllBytes(savePath)));
            Assert.Equal(2, world.Farming.LastProcessedDay);
            Assert.Equal(ResourceStage.Stump, world.Resources.Get("farm.tree.west_b").Stage);
            Assert.Equal(5, world.Resources.Get("farm.tree.west_b").RemainingHits);
            Assert.Equal(wood, world.Farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(stone, world.Farming.Inventory.Count(FarmingItemIds.Stone));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Roster mínimo válido: cada NPC da área de despertar na posição autoral.</summary>
    private static DemoNpc.State[] AuthoredNpcStates(MapAssets.Definition wakeMap, long _) =>
        wakeMap.Npcs.Select(npc => new DemoNpc.State(
            new EntityState(npc.Id, npc.Position.X, npc.Position.Y), 0)
        {
            AreaId = wakeMap.Id,
        }).ToArray();

    private sealed class WakeScene;

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
}
