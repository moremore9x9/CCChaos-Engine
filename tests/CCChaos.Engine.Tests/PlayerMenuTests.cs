using System.Text.Json.Nodes;
using CCChaos.Engine.Input;
using CCChaos.Engine.Rendering;
using CCChaos.Game;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class PlayerMenuTests
{
    private readonly ItemCatalog _catalog = FarmingTestData.Items();

    [Fact]
    public void SplitPartialMergeAndCancelKeepTheOriginalSaveIntact()
    {
        Inventory pack = Pack((0, FarmingItemIds.Wood, 98), (1, FarmingItemIds.Wood, 4),
            (2, FarmingItemIds.Hoe, 1));
        var cursor = new InventoryEdit();
        long before = pack.Revision;
        Assert.True(cursor.Transfer(pack, _catalog, 1, single: false));
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));
        Assert.Equal(new InventorySlot(FarmingItemIds.Wood, 99), cursor.Read(pack, 0));
        Assert.Equal(new InventorySlot(FarmingItemIds.Wood, 3), cursor.Held);
        Assert.False(cursor.Transfer(pack, _catalog, 0, single: false));
        Assert.False(cursor.Transfer(pack, _catalog, 2, single: true));
        Assert.False(cursor.Transfer(pack, _catalog, 12, single: false));
        Assert.Equal(new InventorySlot(FarmingItemIds.Wood, 4), pack.Slots[1]);
        Assert.Equal(102, Inventory.Restore(pack.CaptureState(), _catalog).Count(FarmingItemIds.Wood));
        Assert.Equal(before, pack.Revision);
        cursor.Cancel();
        Assert.True(cursor.Held.IsEmpty);
        Assert.Equal(98, cursor.Read(pack, 0).Quantity);
    }

    [Fact]
    public void WholeSwapWorksInAFullPackAndPublishesOnlyWhenCursorEmpties()
    {
        Inventory pack = Pack([(0, FarmingItemIds.StarterSword, 1), (1, FarmingItemIds.CropBSeed, 5),
            .. Enumerable.Range(2, 10).Select(i => (i, FarmingItemIds.Stone, 99))]);
        var cursor = new InventoryEdit();
        InventorySlot[] before = pack.Slots.ToArray();
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));
        Assert.True(cursor.Transfer(pack, _catalog, 1, single: false));
        Assert.Equal(before, pack.Slots);
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));
        Assert.True(cursor.Held.IsEmpty);
        Assert.Equal(before[0], pack.Slots[1]);
        Assert.Equal(before[1], pack.Slots[0]);
        Assert.Equal(before.Skip(2), pack.Slots.Skip(2));
        Assert.Equal(pack.Slots, Inventory.Restore(pack.CaptureState(), _catalog).Slots);
    }

    [Fact]
    public void RightClickTakesAndAccumulatesOnePerClickThenLeftClickCompletesTheMerge()
    {
        Inventory pack = Pack((0, FarmingItemIds.Stone, 7), (1, FarmingItemIds.Stone, 2),
            (2, FarmingItemIds.Wood, 4));
        var cursor = new InventoryEdit();
        long initialRevision = pack.Revision;

        Assert.True(cursor.Transfer(pack, _catalog, 0, single: true));
        Assert.Equal(1, cursor.Held.Quantity);
        Assert.Equal(6, cursor.Read(pack, 0).Quantity);
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: true));
        Assert.Equal(2, cursor.Held.Quantity);
        Assert.Equal(5, cursor.Read(pack, 0).Quantity);
        Assert.True(cursor.Transfer(pack, _catalog, 1, single: true));
        Assert.Equal(3, cursor.Held.Quantity);
        Assert.Equal(1, cursor.Read(pack, 1).Quantity);

        Assert.False(cursor.Transfer(pack, _catalog, 2, single: true)); // tipo diferente
        Assert.False(cursor.Transfer(pack, _catalog, 3, single: true)); // slot vazio
        Assert.Equal(3, cursor.Held.Quantity);
        Assert.Equal(initialRevision, pack.Revision);

        Assert.True(cursor.Transfer(pack, _catalog, 1, single: false));
        Assert.True(cursor.Held.IsEmpty);
        Assert.Equal(5, pack.Slots[0].Quantity);
        Assert.Equal(4, pack.Slots[1].Quantity);
        Assert.Equal(new InventorySlot(FarmingItemIds.Wood, 4), pack.Slots[2]);
        Assert.Equal(13, pack.Slots.Sum(slot => slot.Quantity));
    }

    [Fact]
    public void RightClickStopsAccumulatingAtMaxStackAndNeverDepositsOnTheSlot()
    {
        int maximum = _catalog.Get(FarmingItemIds.Stone).MaxStack;
        Inventory pack = Pack((0, FarmingItemIds.Stone, maximum), (1, FarmingItemIds.Stone, 5));
        var cursor = new InventoryEdit();
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));
        Assert.Equal(maximum, cursor.Held.Quantity);
        long revision = pack.Revision;
        Assert.False(cursor.Transfer(pack, _catalog, 1, single: true));
        Assert.Equal(maximum, cursor.Held.Quantity);
        Assert.Equal(5, cursor.Read(pack, 1).Quantity);
        Assert.Equal(revision, pack.Revision);
        cursor.Cancel();
        Assert.Equal(maximum, pack.Slots[0].Quantity);
        Assert.Equal(5, pack.Slots[1].Quantity);
    }

    [Fact]
    public void OrganizeMergesAndKeepsToolPositionsAndIsIdempotent()
    {
        Inventory pack = Pack((0, FarmingItemIds.Stone, 98), (2, FarmingItemIds.Stone, 3),
            (4, FarmingItemIds.Axe, 1), (6, FarmingItemIds.Wood, 3), (8, FarmingItemIds.StarterSword, 1));
        var cursor = new InventoryEdit();
        Assert.True(cursor.Organize(pack, _catalog));
        Assert.Equal(new InventorySlot(FarmingItemIds.Wood, 3), pack.Slots[0]);
        Assert.Equal(new InventorySlot(FarmingItemIds.Stone, 99), pack.Slots[1]);
        Assert.Equal(new InventorySlot(FarmingItemIds.Stone, 2), pack.Slots[2]);
        Assert.Equal(FarmingItemIds.Axe, pack.Slots[4].ItemId);
        Assert.Equal(FarmingItemIds.StarterSword, pack.Slots[8].ItemId);
        long revision = pack.Revision;
        Assert.True(cursor.Organize(pack, _catalog));
        Assert.Equal(revision, pack.Revision);
    }

    [Theory]
    [InlineData(FarmingItemIds.Hoe)]
    [InlineData(FarmingItemIds.StarterSword)]
    public void TrashProtectsToolsAndTheArenaSword(string id)
    {
        Inventory pack = Pack((0, id, 1), (1, FarmingItemIds.Wood, 8));
        var cursor = new InventoryEdit();
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));
        Assert.False(cursor.Discard(_catalog));
        Assert.Equal(id, cursor.Held.ItemId);
        cursor.Cancel();
        Assert.True(cursor.Transfer(pack, _catalog, 1, single: true));
        Assert.True(cursor.Discard(_catalog));
        Assert.Equal(7, pack.Count(FarmingItemIds.Wood));
        Assert.Equal(1, pack.Count(id));
    }

    [Fact]
    public void DragResizeAndTabChangesAbandonTheCandidateWithoutLosingItems()
    {
        Inventory pack = Pack((0, FarmingItemIds.Wood, 7));
        var menu = new PlayerMenuState();
        menu.Open(new Point(480, 270));
        Assert.True(menu.PressSlot(pack, _catalog, 0));
        Assert.True(menu.ReleaseSlot(pack, _catalog, 1));
        Assert.Equal(new InventorySlot(FarmingItemIds.Wood, 7), pack.Slots[1]);
        Assert.True(menu.PressSlot(pack, _catalog, 1));
        menu.Reflow(new Point(320, 180));
        Assert.True(menu.Items.Held.IsEmpty);
        Assert.False(menu.ReleaseSlot(pack, _catalog, 2));
        Assert.True(menu.PressSlot(pack, _catalog, 1));
        menu.StepPage(1);
        Assert.True(menu.Items.Held.IsEmpty);
        Assert.Equal(7, pack.Count(FarmingItemIds.Wood));
    }

    [Fact]
    public void AnotherInventoryOrRevisionCannotCommitAnOldCursor()
    {
        Inventory pack = Pack((0, FarmingItemIds.Wood, 7));
        var cursor = new InventoryEdit();
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));
        Assert.Equal(2, pack.Add(FarmingItemIds.Wood, 2, _catalog));
        Assert.False(cursor.Discard(_catalog));
        Assert.Equal(9, pack.Count(FarmingItemIds.Wood));
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));
        Inventory other = Pack((0, FarmingItemIds.CropASeed, 3));
        Assert.False(cursor.Transfer(other, _catalog, 1, single: false));
        Assert.True(cursor.Held.IsEmpty);
        Assert.Equal(3, other.Count(FarmingItemIds.CropASeed));
    }

    [Fact]
    public void PreferencesPersistSeparatelyAndInvalidValuesDoNotReplaceThem()
    {
        var directory = Directory.CreateTempSubdirectory("cc24-preferences-");
        try
        {
            var profiles = new LocalProfiles(directory.FullName, false);
            var options = new PlayerMenuPreferences(150, 200, ScalingMode.Fit, false, true, 0,
                new DemoAudioSettings { MusicVolume = .4f, EffectsVolume = 0, Muted = true });
            Assert.True(profiles.SavePreferences(new("pt-BR") { Menu = options }));
            Assert.False(profiles.SavePreferences(new("pt-BR") { Menu = options with { Zoom = 201 } }));
            Assert.True(profiles.SelectLanguage("en"));
            var reopened = new LocalProfiles(directory.FullName, false).ReadPreferences(ignoreCorrupt: false);
            Assert.Equal("en", reopened!.Language);
            Assert.Equal(options, reopened.Menu);
            Assert.Empty(profiles.List());
            FileInfo settingsFile = Assert.Single(directory.GetFiles());
            Assert.DoesNotContain("isValid", File.ReadAllText(settingsFile.FullName), StringComparison.Ordinal);
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void LegacyPreferencesDefaultToAutoRunAndExplicitValueRoundTrips()
    {
        var directory = Directory.CreateTempSubdirectory("cc24-autorun-");
        try
        {
            var profiles = new LocalProfiles(directory.FullName, false);
            var options = new PlayerMenuPreferences(100, 100, ScalingMode.Integer, false, false, 65, null);
            Assert.True(options.AutoRun);
            Assert.True(profiles.SavePreferences(new("pt-BR") { Menu = options }));
            string file = Path.Combine(directory.FullName, "title-options.json");
            JsonObject envelope = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            Assert.True(envelope["data"]!["menu"]!.AsObject().Remove("autoRun"));
            File.WriteAllText(file, envelope.ToJsonString());

            LocalProfiles.Preferences legacy = new LocalProfiles(directory.FullName, false)
                .ReadPreferences(ignoreCorrupt: false)!;
            Assert.True(legacy.Menu!.AutoRun);

            PlayerMenuPreferences disabled = options with { AutoRun = false };
            Assert.True(profiles.SavePreferences(new("pt-BR") { Menu = disabled }));
            LocalProfiles.Preferences reopened = new LocalProfiles(directory.FullName, false)
                .ReadPreferences(ignoreCorrupt: false)!;
            Assert.False(reopened.Menu!.AutoRun);
            Assert.Equal(disabled, reopened.Menu);
            Assert.True(reopened.Menu.IsValid);
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void LegacyPreferencesDefaultToLockToolbarOffAndExplicitValueRoundTrips()
    {
        var directory = Directory.CreateTempSubdirectory("cc24-lock-toolbar-");
        try
        {
            var profiles = new LocalProfiles(directory.FullName, false);
            var options = new PlayerMenuPreferences(100, 100, ScalingMode.Integer, false, false, 65, null);
            Assert.False(options.LockToolbar);
            Assert.True(profiles.SavePreferences(new("pt-BR") { Menu = options }));
            string file = Path.Combine(directory.FullName, "title-options.json");
            JsonObject envelope = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            Assert.True(envelope["data"]!["menu"]!.AsObject().Remove("lockToolbar"));
            File.WriteAllText(file, envelope.ToJsonString());

            LocalProfiles.Preferences legacy = new LocalProfiles(directory.FullName, false)
                .ReadPreferences(ignoreCorrupt: false)!;
            Assert.False(legacy.Menu!.LockToolbar);

            PlayerMenuPreferences locked = options with { LockToolbar = true };
            Assert.True(profiles.SavePreferences(new("pt-BR") { Menu = locked }));
            LocalProfiles.Preferences reopened = new LocalProfiles(directory.FullName, false)
                .ReadPreferences(ignoreCorrupt: false)!;
            Assert.True(reopened.Menu!.LockToolbar);
            Assert.Equal(locked, reopened.Menu);
            Assert.True(reopened.Menu.IsValid);
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void InjectedKeyboardStillUsesRealBindingsAndDisarmsWhenDisabled()
    {
        KeyboardState physical = new(Keys.E);
        int samples = 0;
        var source = new KeyboardInputSource<DemoAction>(new Dictionary<DemoAction, Keys[]> { [DemoAction.ToggleMenu] = [Keys.E] },
            () => { samples++; return physical; });
        source.Poll();
        Assert.True(source.IsDown(DemoAction.ToggleMenu));
        Assert.False(source.IsDown(DemoAction.Exit));
        source.Enabled = false;
        source.Poll();
        Assert.False(source.IsDown(DemoAction.ToggleMenu));
        Assert.Equal(1, samples);
        source.Enabled = true;
        physical = default;
        source.Poll();
        Assert.False(source.IsDown(DemoAction.ToggleMenu));
        Assert.Equal(2, samples);
    }

    [Theory]
    [InlineData("farm", 0)]
    [InlineData("farmhouse", 1)]
    public void MapProjectsEachRealAreaIntoTheSameHitTestBounds(string areaId, int index)
    {
        Assert.Equal(index, PlayerMenuMap.IndexOf(areaId));
        foreach (Point size in new[] { new Point(640, 360), new Point(480, 270), new Point(320, 180) })
        {
            var layout = new PlayerMenuLayout(size);
            Rectangle map = PlayerMenuMap.MapBounds(layout.Body);
            Point location = PlayerMenuMap.Project(PlayerMenuMap.Landmarks[index], map);
            Assert.True(map.Contains(location));
            Assert.Equal(index, PlayerMenuMap.HitTest(location, map));
            Assert.Equal(-1, PlayerMenuMap.HitTest(new Point(map.Right, map.Bottom), map));
        }
    }

    [Fact]
    public void DropTakesHeldStackCommitsTheSlotAndPreservesQuality()
    {
        InventorySlotSaveData[] slots = Enumerable.Range(0, Inventory.SlotCount)
            .Select(_ => new InventorySlotSaveData()).ToArray();
        slots[0] = new InventorySlotSaveData
        {
            ItemId = FarmingItemIds.CropAProduce, Quantity = 3, Quality = CropQuality.Gold,
        };
        Inventory pack = Inventory.Restore(new InventorySaveData { Slots = slots }, _catalog);
        var cursor = new InventoryEdit();
        Assert.False(cursor.TryTakeHeldForDrop(_catalog, out _));

        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));
        Assert.True(cursor.TryTakeHeldForDrop(_catalog, out InventorySlot dropped));

        Assert.Equal(new InventorySlot(FarmingItemIds.CropAProduce, 3, CropQuality.Gold), dropped);
        Assert.True(cursor.Held.IsEmpty);
        Assert.True(pack.Slots[0].IsEmpty);
        Assert.Equal(0, pack.Count(FarmingItemIds.CropAProduce));
        Assert.False(cursor.TryTakeHeldForDrop(_catalog, out _));
    }

    [Theory]
    [InlineData(FarmingItemIds.Hoe)]
    [InlineData(FarmingItemIds.StarterSword)]
    [InlineData("bambooRod")]
    public void DropProtectsSingleSlotItemsAndKeepsThemHeld(string id)
    {
        Inventory pack = Pack((0, id, 1), (1, FarmingItemIds.Wood, 8));
        var cursor = new InventoryEdit();
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));

        Assert.False(cursor.TryTakeHeldForDrop(_catalog, out InventorySlot dropped));

        Assert.Equal(default, dropped);
        Assert.Equal(new InventorySlot(id, 1), cursor.Held);
        Assert.Equal(1, pack.Count(id));
        cursor.Cancel();
    }

    [Fact]
    public void DropCannotCommitAStaleRevisionAndLeavesInventoryUntouched()
    {
        Inventory pack = Pack((0, FarmingItemIds.Wood, 7));
        var cursor = new InventoryEdit();
        Assert.True(cursor.Transfer(pack, _catalog, 0, single: false));
        Assert.Equal(1, pack.Add(FarmingItemIds.Stone, 1, _catalog));

        Assert.False(cursor.TryTakeHeldForDrop(_catalog, out InventorySlot dropped));

        Assert.Equal(default, dropped);
        Assert.True(cursor.Held.IsEmpty);
        Assert.Equal(7, pack.Slots[0].Quantity);
    }

    [Fact]
    public void LayoutClassifiesOutsidePointsAndKeepsMenuChromeInteractive()
    {
        var layout = new PlayerMenuLayout(new Point(480, 270));

        Assert.True(layout.IsOutsideMenu(null));
        Assert.True(layout.IsOutsideMenu(new Point(1, 1)));
        Assert.True(layout.IsOutsideMenu(new Point(layout.Panel.Right, layout.Panel.Center.Y)));
        Assert.False(layout.IsOutsideMenu(layout.Panel.Center));
        Assert.False(layout.IsOutsideMenu(layout.Close.Center));
        for (int index = 0; index < PlayerMenuLayout.PageCount; index++)
            Assert.False(layout.IsOutsideMenu(layout.Tab(index).Center));
    }

    private Inventory Pack(params (int Slot, string Id, int Qty)[] entries)
    {
        InventorySlotSaveData[] slots = Enumerable.Range(0, Inventory.SlotCount)
            .Select(_ => new InventorySlotSaveData()).ToArray();
        foreach (var (slot, id, qty) in entries)
            slots[slot] = new InventorySlotSaveData { ItemId = id, Quantity = qty };
        return Inventory.Restore(new InventorySaveData { Slots = slots }, _catalog);
    }
}
