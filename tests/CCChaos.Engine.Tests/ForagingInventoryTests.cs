using CCChaos.Engine.Containers;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§10.4 — entrega atômica, inventário cheio preserva fontes e pilhas combinam sem perda.</summary>
public sealed class ForagingInventoryTests
{
    private static readonly ItemCatalog Items = ForagingTestData.Items;

    private static Inventory InventoryWithPartialMoss(out int freeCapacity)
    {
        Inventory inventory = ForagingTestData.NewInventory();
        int maxMoss = Items.Get("treeMoss").MaxStack;
        Assert.Equal(maxMoss - 1, inventory.Add("treeMoss", maxMoss - 1, Items));
        foreach (string filler in new[]
                 {
                     "fertilizerQualityBasic", "fertilizerQualityQuality", "stone", "slime",
                     "cropAProduce", "fertilizerSpeedBasic", "fertilizerRetainingBasic", "cropBProduce",
                 })
        {
            if (!inventory.Slots.Any(slot => slot.IsEmpty)) break;
            int max = Items.Get(filler).MaxStack;
            Assert.Equal(max, inventory.Add(filler, max, Items));
        }
        Assert.DoesNotContain(inventory.Slots, slot => slot.IsEmpty);
        freeCapacity = 1;
        return inventory;
    }

    [Fact]
    public void FullInventoryPreservesGroundSourceAndRevisionUntilSpaceExists()
    {
        var active = new[]
        {
            new ForagingActiveSaveData("forage.test.full", ForagingTestData.MapId, 6, 5,
                "amberMorel", 2, "ground", 1, 10, 0, false),
        };
        ForagingSession session = ForagingTestData.Restore(ForagingTestData.SaveWith(1, active: active));
        Inventory inventory = ForagingTestData.NewInventory();
        ForagingTestData.FillInventory(inventory);
        long revision = inventory.Revision;
        ForageActionOutcome full = session.CollectAt(ForagingTestData.MapId, 6, 5, 1, inventory, Items);
        Assert.Equal(ForageActionResult.InventoryFull, full.Result);
        Assert.Equal(0, inventory.Count("amberMorel"));
        Assert.Equal(revision, inventory.Revision);
        Assert.Single(session.ActiveForMap(ForagingTestData.MapId));
        session.ValidateState(Items);

        // Libera um slot e repete: a coleta acontece uma única vez com quantidade integral.
        inventory.Remove("cropAProduce", inventory.Slots.Single(slot => slot.ItemId == "cropAProduce").Quantity, Items);
        ForageActionOutcome collected = session.CollectAt(ForagingTestData.MapId, 6, 5, 1, inventory, Items);
        Assert.Equal(ForageActionResult.Collected, collected.Result);
        Assert.Equal(2, collected.Quantity);
        Assert.Equal(2, inventory.Count("amberMorel"));
        Assert.Empty(session.ActiveForMap(ForagingTestData.MapId));
        ForageActionOutcome repeat = session.CollectAt(ForagingTestData.MapId, 6, 5, 1, inventory, Items);
        Assert.Equal(ForageActionResult.Unavailable, repeat.Result);
        Assert.Equal(2, inventory.Count("amberMorel"));
    }

    [Fact]
    public void PartialStackThatCannotHoldWholeQuantityFailsAtomicallyWithoutConsumingSource()
    {
        Inventory inventory = InventoryWithPartialMoss(out int capacity);
        int maxMoss = Items.Get("treeMoss").MaxStack;
        Assert.Equal(1, capacity);
        var active = new[]
        {
            new ForagingActiveSaveData("forage.test.moss", ForagingTestData.MapId, 7, 5,
                "treeMoss", 2, "ground", 1, 10, 0, false),
        };
        ForagingSession session = ForagingTestData.Restore(ForagingTestData.SaveWith(1, active: active));
        long revision = inventory.Revision;
        ForageActionOutcome failed = session.CollectAt(ForagingTestData.MapId, 7, 5, 1, inventory, Items);
        Assert.Equal(ForageActionResult.InventoryFull, failed.Result);
        Assert.Equal(maxMoss - 1, inventory.Count("treeMoss"));
        Assert.Equal(revision, inventory.Revision);
        Assert.Single(session.ActiveForMap(ForagingTestData.MapId));

        var single = new[]
        {
            new ForagingActiveSaveData("forage.test.moss.one", ForagingTestData.MapId, 7, 5,
                "treeMoss", 1, "ground", 1, 10, 0, false),
        };
        ForagingSession one = ForagingTestData.Restore(ForagingTestData.SaveWith(1, active: single));
        ForageActionOutcome merged = one.CollectAt(ForagingTestData.MapId, 7, 5, 1, inventory, Items);
        Assert.Equal(ForageActionResult.Collected, merged.Result);
        Assert.Equal(maxMoss, inventory.Count("treeMoss"));
        Assert.Equal(maxMoss, inventory.Slots.Single(slot => slot.ItemId == "treeMoss").Quantity);
        Assert.Equal(revision + 1, inventory.Revision);
        Assert.Empty(one.ActiveForMap(ForagingTestData.MapId));
    }

    [Fact]
    public void BushMossAndTreeActionsRespectInventoryFullAndPreserveState()
    {
        // Arbusto carregado: colheita falha com inventário cheio e não marca LastHarvestDay.
        ForagingSession bushSession = ForagingTestData.Create(seed: 31, startingDay: 4);
        Inventory full = ForagingTestData.NewInventory();
        ForagingTestData.FillInventory(full);
        ForageActionOutcome bushFail = bushSession.CollectAt(ForagingTestData.BrambleMapId, 8, 10, 4, full, Items);
        Assert.Equal(ForageActionResult.InventoryFull, bushFail.Result);
        Assert.All(bushSession.BushesForMap(ForagingTestData.BrambleMapId, 4),
            bush => Assert.False(bush.HarvestedToday));
        bushSession.ValidateState(Items);

        // Musgo: não derruba a árvore e só zera MossLevel após entrega atômica.
        Point tile = ForagingTestData.FreePlantingTile(bushSession);
        string entity = "wild.inv.moss";
        ForagingSaveData state = ForagingTestData.SaveWith(4,
            trees: [ForagingTestData.TreeSave(entity, "sunwillow", tile.X, tile.Y, 4, mossLevel: 2)]);
        ForagingSession mossSession = ForagingTestData.Restore(state);
        Assert.Equal(ForageActionResult.InventoryFull,
            mossSession.CollectAt(ForagingTestData.NurseryMapId, tile.X, tile.Y, 4, full, Items).Result);
        Assert.Equal(2, mossSession.TreesForMap(ForagingTestData.NurseryMapId).Single(tree => tree.EntityId == entity).MossLevel);
        full.Remove("cropAProduce", full.Slots.Single(slot => slot.ItemId == "cropAProduce").Quantity, Items);
        ForageActionOutcome moss = mossSession.CollectAt(ForagingTestData.NurseryMapId, tile.X, tile.Y, 4, full, Items);
        Assert.Equal(ForageActionResult.Collected, moss.Result);
        Assert.Equal("treeMoss", moss.ItemId);
        Assert.Equal(2, moss.Quantity);
        Assert.Equal(0, mossSession.TreesForMap(ForagingTestData.NurseryMapId).Single(tree => tree.EntityId == entity).MossLevel);
        Assert.Single(mossSession.TreesForMap(ForagingTestData.NurseryMapId));

        // Corte maduro: recompensas wood+sap são atômicas; com um slot apenas falha e preserva a árvore.
        Inventory oneSlot = ForagingTestData.NewInventory();
        ForagingTestData.FillInventory(oneSlot);
        oneSlot.Remove("cropAProduce", oneSlot.Slots.Single(slot => slot.ItemId == "cropAProduce").Quantity, Items);
        ForagingSession chopSession = ForagingTestData.Create(seed: 31, startingDay: 4);
        for (int hit = 0; hit < 3; hit++)
            Assert.Equal(ForageActionResult.Damaged, chopSession.ChopWildTree(ForagingTestData.GroveMapId,
                8, 8, FarmingItemIds.Axe, oneSlot, Items).Result);
        ForageActionOutcome chopFail = chopSession.ChopWildTree(ForagingTestData.GroveMapId, 8, 8,
            FarmingItemIds.Axe, oneSlot, Items);
        Assert.Equal(ForageActionResult.InventoryFull, chopFail.Result);
        Assert.Equal(0, oneSlot.Count("wood"));
        Assert.Equal(0, oneSlot.Count("sap"));
        WildTreeView preserved = chopSession.TreesForMap(ForagingTestData.GroveMapId)
            .Single(tree => tree.EntityId == "tree.grove.sunwillow01");
        Assert.Equal(1, preserved.RemainingHits);
        chopSession.ValidateState(Items);

        // Com espaço para ambos, o corte entrega tudo e remove a árvore.
        Inventory twoSlots = ForagingTestData.NewInventory();
        ForagingTestData.FillInventory(twoSlots);
        twoSlots.Remove("cropAProduce", twoSlots.Slots.Single(slot => slot.ItemId == "cropAProduce").Quantity, Items);
        twoSlots.Remove("slime", twoSlots.Slots.Single(slot => slot.ItemId == "slime").Quantity, Items);
        Assert.Equal(ForageActionResult.Chopped, chopSession.ChopWildTree(ForagingTestData.GroveMapId,
            8, 8, FarmingItemIds.Axe, twoSlots, Items).Result);
        Assert.Equal(6, twoSlots.Count("wood"));
        Assert.Equal(2, twoSlots.Count("sap"));
        Assert.DoesNotContain(chopSession.TreesForMap(ForagingTestData.GroveMapId),
            tree => tree.EntityId == "tree.grove.sunwillow01");
    }

    [Fact]
    public void CollectedRewardsSurviveSaveRoundTripWithoutDuplication()
    {
        var active = new[]
        {
            new ForagingActiveSaveData("forage.test.save", ForagingTestData.MapId, 8, 5,
                "dawnClover", 2, "ground", 1, 10, 0, false),
        };
        ForagingSession session = ForagingTestData.Restore(ForagingTestData.SaveWith(1, active: active));
        Inventory inventory = ForagingTestData.NewInventory();
        Assert.Equal(ForageActionResult.Collected,
            session.CollectAt(ForagingTestData.MapId, 8, 5, 1, inventory, Items).Result);
        Assert.Equal(2, inventory.Count("dawnClover"));
        ForagingSaveData saved = session.CaptureState();
        ForagingSession reloaded = ForagingTestData.Restore(saved);
        Assert.Empty(reloaded.ActiveForMap(ForagingTestData.MapId));
        Assert.Equal(ForageActionResult.Unavailable,
            reloaded.CollectAt(ForagingTestData.MapId, 8, 5, 1, inventory, Items).Result);
        Assert.Equal(2, inventory.Count("dawnClover"));
        ForagingSession twice = ForagingTestData.Restore(saved);
        Assert.Empty(twice.ActiveForMap(ForagingTestData.MapId));
        Assert.Equal(2, inventory.Count("dawnClover"));
    }
}
