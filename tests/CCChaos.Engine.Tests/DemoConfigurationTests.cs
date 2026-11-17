using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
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
        File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "settings.json"));

    private static DemoConfiguration ReadSettings(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return DemoConfiguration.Read(stream);
    }

    private static DemoConfiguration CurrentConfiguration() => ReadSettings(CurrentSettings());

    [Fact]
    public void HotbarPreviousAndNextUseQAndRAndMenuUsesI()
    {
        DemoConfiguration configuration = CurrentConfiguration();

        Assert.Equal(new[] { Keys.Q }, configuration.Bindings[DemoAction.HotbarPrevious]);
        Assert.Equal(new[] { Keys.R }, configuration.Bindings[DemoAction.HotbarNext]);
        Assert.Equal(new[] { Keys.I }, configuration.Bindings[DemoAction.ToggleMenu]);
    }

    [Fact]
    public void FarmingActionsUseGAndHAndNWithoutCollisions()
    {
        DemoConfiguration configuration = CurrentConfiguration();

        Assert.Equal(new[] { Keys.G }, configuration.Bindings[DemoAction.UseFarmingTool]);
        Assert.Equal(new[] { Keys.H }, configuration.Bindings[DemoAction.PlantSeed]);
        Assert.Equal(new[] { Keys.N }, configuration.Bindings[DemoAction.HarvestCrop]);
        Assert.Contains("{0}", configuration.Text.FarmingDayNotification);
    }

    [Fact]
    public void DiagnosticsToggleUsesF12AndF3IsUnbound()
    {
        DemoConfiguration configuration = CurrentConfiguration();

        Assert.Equal(new[] { Keys.F12 }, configuration.Bindings[DemoAction.ToggleDiagnostics]);
        Assert.All(configuration.Bindings.Values, keys => Assert.DoesNotContain(Keys.F3, keys));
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
            (DemoAction.Interact, DemoAction.AdvanceDialogue, Keys.E),
            (DemoAction.Interact, DemoAction.AdvanceDialogue, Keys.Enter),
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
}
