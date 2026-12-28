using System.Text.Json;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class TitleIntegrationTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("ccchaos-title-test-").FullName;

    [Fact]
    public void LocalCatalogKeepsDistinctSlotsAndDeletesOnlyTheSelectedFile()
    {
        var catalog = new LocalProfiles(_root, false);
        LocalProfiles.Slot first = catalog.Allocate();
        LocalProfiles.Slot second = catalog.Allocate();
        Assert.NotEqual(first.Id, second.Id);
        Assert.Empty(catalog.List());
        Assert.False(Directory.Exists(first.Directory));

        var firstStore = catalog.Open(first);
        Assert.True(firstStore.Save(Snapshot(0, "João")).Succeeded);
        byte[] firstBytes = File.ReadAllBytes(firstStore.FilePath);
        var secondStore = catalog.Open(second);
        Assert.True(secondStore.Save(Snapshot(1, "Lúcia")).Succeeded);

        var restart = new LocalProfiles(_root, false);
        Assert.Equal(2, restart.List().Count);
        Assert.Equal("João", restart.Open(first).Load().Value!.Profile!.Name);
        Assert.Equal(1, restart.Open(second).Load().Value!.Profile!.Appearance);
        Assert.Equal(firstBytes, File.ReadAllBytes(firstStore.FilePath));

        string unrelated = Path.Combine(second.Directory, "retain.txt");
        File.WriteAllText(unrelated, "preserve");
        restart.Delete(restart.List().Single(entry => entry.Slot == second));
        Assert.Equal("preserve", File.ReadAllText(unrelated));
        Assert.False(File.Exists(secondStore.FilePath));
        Assert.Equal(firstBytes, File.ReadAllBytes(firstStore.FilePath));
        Assert.False(Directory.Exists(Path.Combine(_root, "archive")));
        Assert.Equal(first.Id, Assert.Single(restart.List()).Slot.Id);
        Assert.Equal(SaveLoadStatus.Missing, restart.Open(second).Load().Status);
    }

    [Fact]
    public void ExplicitSlotAndLegacyRemainInTheirOriginalDirectory()
    {
        var explicitCatalog = new LocalProfiles(_root, true);
        LocalProfiles.Slot slot = explicitCatalog.Allocate();
        var store = explicitCatalog.Open(slot);
        Assert.Equal(Path.Combine(_root, "save.json"), store.FilePath);
        Assert.True(store.Save(Snapshot()).Succeeded);
        byte[] original = File.ReadAllBytes(store.FilePath);
        Assert.False(explicitCatalog.CanDelete);
        Assert.Throws<IOException>(explicitCatalog.Allocate);
        Assert.Throws<IOException>(() => explicitCatalog.Delete(Assert.Single(explicitCatalog.List())));
        Assert.Equal(original, File.ReadAllBytes(store.FilePath));
        var catalog = new LocalProfiles(_root, false);
        Assert.True(catalog.CanDelete);
        Assert.Null(Assert.Single(catalog.List()).Profile);
        string options = Path.Combine(_root, "title-options.json");
        File.WriteAllText(options, "{}");
        catalog.Delete(Assert.Single(catalog.List()));
        Assert.False(File.Exists(store.FilePath));
        Assert.Null(store.Load().Value);
        Assert.Equal("{}", File.ReadAllText(options));
        Assert.Empty(catalog.List());
    }

    [Fact]
    public void CorruptAndRemovedSlotsCannotBeLoadedOrDeletedAndValidNeighborSurvives()
    {
        var catalog = new LocalProfiles(_root, false);
        LocalProfiles.Slot valid = catalog.Allocate();
        Assert.True(catalog.Open(valid).Save(Snapshot(0, "Lúcia")).Succeeded);
        LocalProfiles.Slot bad = catalog.Allocate();
        Directory.CreateDirectory(bad.Directory);
        string badPath = catalog.Open(bad).FilePath;
        File.WriteAllText(badPath, "{");
        Assert.Contains(catalog.List(), item => item.Slot == bad && item.Status == SaveLoadStatus.Invalid);
        Assert.Contains(catalog.List(), item => item.Slot == valid && item.Status == SaveLoadStatus.Loaded);
        Assert.Throws<IOException>(() => catalog.Delete(catalog.List().Single(entry => entry.Slot == bad)));
        Assert.Equal("{", File.ReadAllText(badPath));
        File.Delete(badPath);
        Assert.Equal(SaveLoadStatus.Missing, catalog.Open(bad).Load().Status);
        Assert.Single(catalog.List());
    }

    [Fact]
    public void PathsCannotEscapeTheCatalogThroughIdsOrLinks()
    {
        var catalog = new LocalProfiles(_root, false);
        Assert.Throws<IOException>(() => catalog.Open(new LocalProfiles.Slot("../outside", _root)));
        LocalProfiles.Slot slot = catalog.Allocate();
        Assert.Throws<IOException>(() => catalog.Open(slot with { Directory = _root }));
        if (OperatingSystem.IsWindows()) return;

        Directory.CreateDirectory(slot.Directory);
        string protectedFile = Path.Combine(_root, "protected.txt");
        File.WriteAllText(protectedFile, "outside");
        File.CreateSymbolicLink(Path.Combine(slot.Directory, "save.json"), protectedFile);
        Assert.Throws<IOException>(() => catalog.Open(slot));
        Assert.Throws<IOException>(() => catalog.Delete(catalog.List().Single(entry => entry.Slot == slot)));
        Assert.Equal("outside", File.ReadAllText(protectedFile));

        LocalProfiles.Slot linked = catalog.Allocate();
        Directory.CreateSymbolicLink(linked.Directory, slot.Directory);
        Assert.Throws<IOException>(() => catalog.Open(linked));
    }

    [Fact]
    public void CatalogCapacityRefusesAmbiguousTruncationAndKeepsLegacyAsAnExtraSlot()
    {
        var catalog = new LocalProfiles(_root, false);
        var legacy = new LocalProfiles.Slot("legacy", _root);
        Assert.True(catalog.Open(legacy).Save(Snapshot()).Succeeded);
        for (int i = 0; i < 96; i++)
        {
            LocalProfiles.Slot slot = catalog.Allocate();
            Assert.True(catalog.Open(slot).Save(Snapshot(0, "A")).Succeeded);
        }
        Assert.Equal(97, catalog.List().Count);
        Assert.Throws<IOException>(catalog.Allocate);
        Directory.CreateDirectory(Path.Combine(_root, "profiles", "excedente"));
        Assert.Throws<IOException>(catalog.List);
        Assert.Single(new LocalProfiles(_root, true).List());
        Directory.Delete(Path.Combine(_root, "profiles", "excedente"));
        var selected = catalog.List().First(entry => entry.Slot.Id != "legacy");
        catalog.Delete(selected);
        Assert.False(Directory.Exists(selected.Slot.Directory));
        Assert.NotNull(catalog.Allocate());
    }

    [Fact]
    public void DeleteRefusesAChangedIdentityAfterTheListWasRead()
    {
        var catalog = new LocalProfiles(_root, false);
        LocalProfiles.Slot slot = catalog.Allocate();
        var store = catalog.Open(slot);
        Assert.True(store.Save(Snapshot(0, "A")).Succeeded);
        LocalProfiles.Summary selection = Assert.Single(catalog.List());
        Assert.True(store.Save(Snapshot(1, "B")).Succeeded);
        Assert.Throws<IOException>(() => catalog.Delete(selection));
        Assert.Equal("B", store.Load().Value!.Profile!.Name);
        Assert.True(File.Exists(store.FilePath));
        Assert.False(Directory.Exists(Path.Combine(_root, "archive")));
    }

    [Fact]
    public void LanguagePreferenceIsSeparateAndCorruptionHasExplicitFallback()
    {
        var catalog = new LocalProfiles(_root, false);
        Assert.Null(catalog.ReadPreferences(ignoreCorrupt: true));
        Assert.True(catalog.SelectLanguage("en"));
        Assert.Equal("en", new LocalProfiles(_root, false).ReadPreferences(ignoreCorrupt: false)!.Language);
        Assert.False(catalog.SelectLanguage("unknown"));
        Assert.Empty(catalog.List());
        string preferenceFile = Path.Combine(_root, "title-options.json");
        File.WriteAllText(preferenceFile, "{");
        Assert.Null(catalog.ReadPreferences(ignoreCorrupt: true));
        Assert.Throws<IOException>(() => catalog.ReadPreferences(ignoreCorrupt: false));
        Assert.Equal("{", File.ReadAllText(preferenceFile));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("nome\tinválido")]
    [InlineData("Nome😀")]
    public void ProfileRejectsEmptyControlAndUnavailableGlyphs(string name)
    {
        Assert.Throws<InvalidDataException>(() => new PlayerProfile(1, name, "Ipê", "", 0).Validate());
    }

    [Fact]
    public void TitleTranslationHasNoDuplicateOrPartialDictionaries()
    {
        string resource = Path.Combine(FarmingTestData.ContentRoot(), "Content", "Localization", "title-text.json");
        var text = new TitleText(resource);
        Assert.Equal("CARREGAR", text[TitleKey.Load]);
        Assert.Equal("Apagar", text[TitleKey.Delete]);
        Assert.Equal("Corrida automática", text[TitleKey.MenuAutoRun]);
        Assert.Equal("Travar barra de ferramentas", text[TitleKey.MenuLockToolbar]);
        text.SetLanguage("en");
        Assert.Equal("Return to title", text[TitleKey.Return]);
        Assert.Equal("Delete", text[TitleKey.Delete]);
        Assert.Equal("Auto Run", text[TitleKey.MenuAutoRun]);
        Assert.Equal("Lock Toolbar", text[TitleKey.MenuLockToolbar]);
        text.SetLanguage("invalid");
        Assert.Equal("pt-BR", text.Language);
        using var duplicate = new MemoryStream("""{"en": {}, "en": {}}"""u8.ToArray());
        Assert.Throws<JsonException>(() => TitleText.Read(duplicate));
        using var partial = new MemoryStream("""{"en": {"Load": "Load"}}"""u8.ToArray());
        Assert.Throws<InvalidDataException>(() => TitleText.Read(partial));
    }

    [Theory]
    [InlineData(803, 487, 75)]
    [InlineData(1280, 720, 100)]
    [InlineData(1920, 1080, 150)]
    [InlineData(1024, 768, 150)]
    [InlineData(2560, 1080, 100)]
    public void TitleControlsFitAndUseTheSamePointerTransform(int width, int height, int percent)
    {
        Point internalSize = new(480, 270);
        UiScaleTransform scale = UiScaleTransform.FromPercent(percent);
        Point logical = scale.GetLogicalSize(internalSize);
        var layout = new TitleLayout(logical);
        PresentationLayout view = PresentationLayout.Calculate(internalSize, new DisplayMetrics(width, height), ScalingMode.Fit);
        var viewport = new Rectangle(Point.Zero, logical);
        Assert.True(viewport.Contains(layout.Panel));
        for (int i = 0; i < 3; i++)
        {
            Rectangle button = layout.MainButton(i);
            Assert.True(viewport.Contains(button));
            Assert.False(layout.Sign.Intersects(button));
            if (i > 0) Assert.True(layout.MainButton(i - 1).Right < button.Left);
            var pointer = new Vector2(view.Destination.X, view.Destination.Y)
                + (button.Center.ToVector2() * scale.Scale / internalSize.ToVector2()) * view.Destination.Size.ToVector2();
            Assert.True(scale.TryWindowToLogical(view, pointer, new Point(width, height), out Vector2 mapped));
            Assert.True(button.Contains(mapped.ToPoint()));
        }
        Assert.True(viewport.Contains(layout.UtilityButton(0)));
        Assert.True(viewport.Contains(layout.UtilityButton(1)));
    }

    [Fact]
    public void MainOrderKeepsQuitSeparateFromLanguageAndCredits()
    {
        Assert.Equal(new[] { TitleAction.New, TitleAction.Load, TitleAction.Quit },
            Enumerable.Range(0, 3).Select(TitleLayout.MainAction));
        Assert.Throws<ArgumentOutOfRangeException>(() => TitleLayout.MainAction(3));
    }

    [Fact]
    public void PointerReleaseAndTextSelectionAreBounded()
    {
        var focus = new MenuFocus();
        Assert.Equal(-1, focus.Selected);
        focus.Move(4, -1);
        Assert.Equal(3, focus.Selected);
        focus.Press(2);
        Assert.Equal(-1, focus.Release(3));
        focus.Press(0);
        Assert.Equal(0, focus.Release(0));
        Assert.Equal(-1, focus.Release(0));

        var entry = new TextEntry(4);
        Assert.True(entry.Insert('á', PlayerProfile.IsAllowedCharacter));
        Assert.False(entry.Insert('\ud800', PlayerProfile.IsAllowedCharacter));
        Assert.False(entry.Insert('W', PlayerProfile.IsAllowedCharacter, value => value.Length < 2));
        Assert.True(entry.Insert('é', PlayerProfile.IsAllowedCharacter));
        entry.SelectAll();
        Assert.Equal(2, entry.SelectionLength);
        Assert.True(entry.Insert('í', PlayerProfile.IsAllowedCharacter));
        Assert.Equal("í", entry.Value);
        entry.Delete(backwards: true);
        Assert.Empty(entry.Value);
    }

    private static DemoSaveData Snapshot(int appearance = 0, string? name = null)
    {
        var data = new DemoSaveData
        {
            AreaId = "farm", Player = new EntityState("player", 96, 144), Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = .2f, EffectsVolume = .4f, Muted = false },
        };
        return name is null ? data : data with { Profile = new PlayerProfile(1, name, "Vale", "Café", appearance) };
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
