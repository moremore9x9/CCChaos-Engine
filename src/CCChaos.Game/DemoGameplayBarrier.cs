namespace CCChaos.Game;

/// <summary>
/// Classifica todas as ações da demo para a barreira do GameplayInputGate. Algumas ações seguram a
/// barreira até serem liberadas; outras são explicitamente excluídas. Um teste percorre todos os
/// valores de DemoAction para impedir que uma ação nova fique sem classificação.
/// </summary>
internal static class DemoGameplayBarrier
{
    private static readonly DemoAction[] HeldActionData =
    [
        DemoAction.Interact,
        DemoAction.AdvanceDialogue,
        DemoAction.Exit,
        DemoAction.SwitchScene,
        DemoAction.ToggleCamera,
        DemoAction.MoveLeft,
        DemoAction.MoveRight,
        DemoAction.MoveUp,
        DemoAction.MoveDown,
        DemoAction.PlaceObject,
        DemoAction.RemoveObject,
        DemoAction.SelectTarget,
        DemoAction.SaveGame,
        DemoAction.LoadGame,
        DemoAction.HotbarPrevious,
        DemoAction.HotbarNext,
        DemoAction.UseFarmingTool,
        DemoAction.PlantSeed,
        DemoAction.HarvestCrop,
    ];

    private static readonly DemoAction[] ExcludedActionData =
    [
        DemoAction.ToggleScaling,
        DemoAction.ToggleDiagnostics,
        DemoAction.CycleMusicVolume,
        DemoAction.CycleEffectsVolume,
        DemoAction.ToggleMute,
        DemoAction.ToggleMenu,
    ];

    /// <summary>Ações que podem permanecer pressionadas ao fechar um modal.</summary>
    public static ReadOnlySpan<DemoAction> HeldActions => HeldActionData;

    /// <summary>Ações de borda que continuam disponíveis e não seguram a barreira.</summary>
    public static ReadOnlySpan<DemoAction> ExcludedActions => ExcludedActionData;

    public static int ClassifiedCount => HeldActionData.Length + ExcludedActionData.Length;

    public static bool IsClassified(DemoAction action) =>
        Array.IndexOf(HeldActionData, action) >= 0 || Array.IndexOf(ExcludedActionData, action) >= 0;
}
