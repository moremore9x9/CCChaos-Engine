using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Input;
using CCChaos.Engine.Maps;
using CCChaos.Game;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoConfigurationTests
{
    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CCChaos.sln")))
            directory = directory.Parent;
        return directory?.FullName
            ?? throw new InvalidOperationException("Raiz do repositório não encontrada a partir do diretório de testes.");
    }

    private static string CurrentSettings() =>
        File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Content", "Data", "settings.json"));

    private static DemoConfiguration ReadSettings(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return DemoConfiguration.Read(stream);
    }

    private static DemoConfiguration CurrentConfiguration() => ReadSettings(CurrentSettings());

    [Fact]
    public void StardewDefaultsMapMovementToolCheckAndSprint()
    {
        DemoConfiguration configuration = CurrentConfiguration();

        Assert.Equal(new[] { Keys.W, Keys.Up }, configuration.Bindings[DemoAction.MoveUp]);
        Assert.Equal(new[] { Keys.C }, configuration.Bindings[DemoAction.UseTool]);
        Assert.Equal(new[] { Keys.X }, configuration.Bindings[DemoAction.CheckAction]);
        Assert.Equal(new[] { Keys.LeftShift }, configuration.Bindings[DemoAction.Sprint]);
        Assert.Equal(MouseButton.Left, configuration.MouseBindings[DemoAction.UseTool]);
        Assert.Equal(MouseButton.Right, configuration.MouseBindings[DemoAction.CheckAction]);
        Assert.Equal(1.5f, configuration.RunSpeedMultiplier);
    }

    [Fact]
    public void MenuAndHotbarUseStardewDefaults()
    {
        DemoConfiguration configuration = CurrentConfiguration();

        Assert.Equal(new[] { Keys.E, Keys.Escape }, configuration.Bindings[DemoAction.ToggleMenu]);
        Assert.Equal(new[] { Keys.Escape }, configuration.Bindings[DemoAction.CancelDialogue]);
        Assert.Equal(new[] { Keys.OemMinus }, configuration.Bindings[DemoAction.HotbarPrevious]);
        Assert.Equal(new[] { Keys.OemPlus }, configuration.Bindings[DemoAction.HotbarNext]);
        Assert.Equal(new[] { Keys.D1, Keys.NumPad1 }, configuration.Bindings[DemoAction.HotbarSlot1]);
        Assert.Equal(new[] { Keys.D0, Keys.NumPad0 }, configuration.Bindings[DemoAction.HotbarSlot10]);
    }

    [Fact]
    public void DiagnosticsAndDeveloperShortcutsDoNotCollideWithGameplay()
    {
        DemoConfiguration configuration = CurrentConfiguration();

        Assert.Equal(new[] { Keys.F12 }, configuration.Bindings[DemoAction.ToggleDiagnostics]);
        Assert.Equal(new[] { Keys.F3 }, configuration.Bindings[DemoAction.SwitchScene]);
        Assert.Equal(new[] { Keys.P }, configuration.Bindings[DemoAction.PlaceObject]);
        Assert.Equal(new[] { Keys.Delete }, configuration.Bindings[DemoAction.RemoveObject]);
    }

    [Fact]
    public void RunSpeedMultiplierIsRequiredAndMustBePositive()
    {
        JsonObject missing = JsonNode.Parse(CurrentSettings())!.AsObject();
        Assert.True(missing.Remove("runSpeedMultiplier"));
        Assert.Throws<JsonException>(() => ReadSettings(missing.ToJsonString()));

        JsonObject invalid = JsonNode.Parse(CurrentSettings())!.AsObject();
        invalid["runSpeedMultiplier"] = 0;
        Assert.Throws<JsonException>(() => ReadSettings(invalid.ToJsonString()));
    }

    [Theory]
    [InlineData("hotbarPrevious")]
    [InlineData("hotbarNext")]
    [InlineData("toggleMenu")]
    [InlineData("toggleDiagnostics")]
    public void SettingsReadRequiresEachUiBinding(string actionName)
    {
        JsonObject root = JsonNode.Parse(CurrentSettings())!.AsObject();
        Assert.True(root["bindings"]!.AsObject().Remove(actionName));

        Assert.Throws<JsonException>(() => ReadSettings(root.ToJsonString()));
    }

    [Fact]
    public void OnlyIntentionallySharedBindingsCollide()
    {
        DemoConfiguration configuration = CurrentConfiguration();
        var allowed = new HashSet<(DemoAction First, DemoAction Second, Keys Key)>
        {
            (DemoAction.AdvanceDialogue, DemoAction.ToggleMenu, Keys.E),
            (DemoAction.CancelDialogue, DemoAction.ToggleMenu, Keys.Escape),
        };

        foreach ((DemoAction action, Keys[] keys) in configuration.Bindings)
        {
            foreach (Keys key in keys)
            {
                foreach ((DemoAction other, Keys[] otherKeys) in configuration.Bindings)
                {
                    if (action == other || Array.IndexOf(otherKeys, key) < 0) continue;
                    (DemoAction first, DemoAction second) = action < other ? (action, other) : (other, action);
                    Assert.True(allowed.Contains((first, second, key)),
                        $"{action} compartilha {key} com {other} fora do allow-list.");
                }
            }
        }
    }

    [Fact]
    public void EveryDemoActionHasExactlyOneBarrierClassification()
    {
        DemoAction[] actions = Enum.GetValues<DemoAction>();
        DemoAction[] held = DemoGameplayBarrier.HeldActions.ToArray();
        DemoAction[] excluded = DemoGameplayBarrier.ExcludedActions.ToArray();

        Assert.Equal(actions.Length, DemoGameplayBarrier.ClassifiedCount);
        Assert.Equal(actions.Length, held.Length + excluded.Length);
        Assert.Empty(held.Intersect(excluded));
        Assert.All(actions, action => Assert.True(DemoGameplayBarrier.IsClassified(action),
            $"A ação {action} não está classificada para a barreira."));
    }

    [Fact]
    public void HotbarActionsHoldTheGameplayBarrier()
    {
        DemoAction[] held = DemoGameplayBarrier.HeldActions.ToArray();

        Assert.Contains(DemoAction.HotbarPrevious, held);
        Assert.Contains(DemoAction.HotbarNext, held);
        Assert.Contains(DemoAction.HotbarSlot1, held);
        Assert.Contains(DemoAction.HotbarSlot10, held);
        Assert.Contains(DemoAction.UseTool, held);
        Assert.Contains(DemoAction.CheckAction, held);
    }

    [Fact]
    public void MenuToggleDoesNotHoldTheGameplayBarrier()
    {
        DemoAction[] held = DemoGameplayBarrier.HeldActions.ToArray();
        DemoAction[] excluded = DemoGameplayBarrier.ExcludedActions.ToArray();

        Assert.DoesNotContain(DemoAction.ToggleMenu, held);
        Assert.Contains(DemoAction.ToggleMenu, excluded);
    }

    [Fact]
    public void DemoActionValuesFitTheUltrashortProfileMask()
    {
        FieldInfo? held = typeof(DemoPerformanceRun).GetField("_held", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(held);
        Assert.Equal(typeof(ulong), held!.FieldType);

        foreach (DemoAction action in Enum.GetValues<DemoAction>())
        {
            Assert.InRange((int)action, 0, 63);
        }
    }

    [Fact]
    public void ProfileScriptLeavesTheNewUiActionsReleased()
    {
        var run = new DemoPerformanceRun(1800);
        bool anyUiActionHeld = false;
        for (int tick = 0; tick < 1200; tick++)
        {
            run.Poll();
            anyUiActionHeld |= run.IsDown(DemoAction.HotbarPrevious) || run.IsDown(DemoAction.HotbarNext)
                || run.IsDown(DemoAction.ToggleMenu);
        }

        Assert.False(anyUiActionHeld);
    }

    [Fact]
    public void PerformanceProfileStartsWithExplicitRegisteredArea()
    {
        DemoConfiguration configuration = CurrentConfiguration();
        Assert.Equal("farm", DemoPerformanceRun.StartingAreaId);

        string? profileFile = null;
        foreach (string mapFile in configuration.MapFiles)
        {
            TileMap map = TiledMapReader.Load(
                Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Content", mapFile));
            Assert.True(map.Properties.TryGetValue("mapId", out JsonElement id));
            if (string.Equals(id.GetString(), DemoPerformanceRun.StartingAreaId, StringComparison.Ordinal))
            {
                profileFile = mapFile;
                break;
            }
        }

        Assert.NotNull(profileFile);
        // A Fazenda é a área inicial explícita do perfil e também a primeira área registrada.
        Assert.Equal(configuration.MapFiles[0], profileFile);
    }

    [Fact]
    public void WorldZoomDefaultsTo100WhenAbsent()
    {
        JsonObject root = JsonNode.Parse(CurrentSettings())!.AsObject();
        Assert.True(root.Remove("worldZoomPercent"));

        Assert.Equal(100, ReadSettings(root.ToJsonString()).WorldZoomPercent);
    }

    [Theory]
    [InlineData(75)]
    [InlineData(100)]
    [InlineData(125)]
    [InlineData(200)]
    public void WorldZoomAcceptsConfiguredSteps(int percent)
    {
        JsonObject root = JsonNode.Parse(CurrentSettings())!.AsObject();
        root["worldZoomPercent"] = percent;

        Assert.Equal(percent, ReadSettings(root.ToJsonString()).WorldZoomPercent);
    }

    [Theory]
    [InlineData(70)]
    [InlineData(205)]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(72)]
    [InlineData(101)]
    [InlineData(199)]
    public void WorldZoomRejectsOutOfRangeOrOffStepValues(int percent)
    {
        JsonObject root = JsonNode.Parse(CurrentSettings())!.AsObject();
        root["worldZoomPercent"] = percent;

        Assert.Throws<JsonException>(() => ReadSettings(root.ToJsonString()));
    }

    [Theory]
    [InlineData("\"100\"")]
    [InlineData("100.5")]
    [InlineData("1e20")]
    public void WorldZoomRejectsWrongTypeOrOverflow(string jsonValue)
    {
        JsonObject root = JsonNode.Parse(CurrentSettings())!.AsObject();
        root["worldZoomPercent"] = JsonNode.Parse(jsonValue);

        Assert.Throws<JsonException>(() => ReadSettings(root.ToJsonString()));
    }

    [Fact]
    public void CurrentSettingsKeepWorldZoomAt100()
    {
        Assert.Equal(100, CurrentConfiguration().WorldZoomPercent);
    }

    private static string SettingsWithUiScaleLiteral(string literal) =>
        CurrentSettings().Replace("\"uiScalePercent\": 100", $"\"uiScalePercent\": {literal}",
            StringComparison.Ordinal);

    [Fact]
    public void UiScaleDefaultsTo100WhenAbsent()
    {
        JsonObject root = JsonNode.Parse(CurrentSettings())!.AsObject();
        Assert.True(root.Remove("uiScalePercent"));

        Assert.Equal(100, ReadSettings(root.ToJsonString()).UiScalePercent);
    }

    public static IEnumerable<object[]> UiScalePercents()
    {
        for (int percent = 75; percent <= 150; percent += 5)
        {
            yield return [percent];
        }
    }

    [Theory]
    [MemberData(nameof(UiScalePercents))]
    public void UiScaleAcceptsConfiguredSteps(int percent)
    {
        JsonObject root = JsonNode.Parse(CurrentSettings())!.AsObject();
        root["uiScalePercent"] = percent;

        Assert.Equal(percent, ReadSettings(root.ToJsonString()).UiScalePercent);
    }

    [Theory]
    [InlineData(70)]
    [InlineData(151)]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(101)]
    [InlineData(155)]
    public void UiScaleRejectsOutOfRangeOrOffStepValues(int percent)
    {
        JsonObject root = JsonNode.Parse(CurrentSettings())!.AsObject();
        root["uiScalePercent"] = percent;

        Assert.Throws<JsonException>(() => ReadSettings(root.ToJsonString()));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"100\"")]
    [InlineData("true")]
    [InlineData("100.5")]
    [InlineData("1e20")]
    [InlineData("999999999999999999999")]
    public void UiScaleRejectsWrongTypeNullOrOverflow(string literal)
    {
        Assert.Throws<JsonException>(() => ReadSettings(SettingsWithUiScaleLiteral(literal)));
    }

    [Fact]
    public void UiScaleAndWorldZoomRemainIndependent()
    {
        JsonObject root = JsonNode.Parse(CurrentSettings())!.AsObject();
        root["uiScalePercent"] = 75;
        root["worldZoomPercent"] = 200;

        DemoConfiguration configuration = ReadSettings(root.ToJsonString());

        Assert.Equal(75, configuration.UiScalePercent);
        Assert.Equal(200, configuration.WorldZoomPercent);
    }

    [Fact]
    public void CurrentSettingsKeepUiScaleAt100()
    {
        Assert.Equal(100, CurrentConfiguration().UiScalePercent);
    }
}
