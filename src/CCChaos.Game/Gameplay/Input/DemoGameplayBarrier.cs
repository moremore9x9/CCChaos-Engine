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
        DemoAction.CheckAction,
        DemoAction.MoveLeft,
        DemoAction.MoveRight,
        DemoAction.MoveUp,
        DemoAction.MoveDown,
        DemoAction.Sprint,
        DemoAction.Exit,
        DemoAction.SwitchScene,
        DemoAction.AdvanceDialogue,
        DemoAction.CancelDialogue,
        DemoAction.PlaceObject,
        DemoAction.RemoveObject,
        DemoAction.SaveGame,
        DemoAction.LoadGame,
        DemoAction.ToggleCamera,
        DemoAction.InspectTarget,
        DemoAction.HotbarPrevious,
        DemoAction.HotbarNext,
        DemoAction.HotbarSlot1,
        DemoAction.HotbarSlot2,
        DemoAction.HotbarSlot3,
        DemoAction.HotbarSlot4,
        DemoAction.HotbarSlot5,
        DemoAction.HotbarSlot6,
        DemoAction.HotbarSlot7,
        DemoAction.HotbarSlot8,
        DemoAction.HotbarSlot9,
        DemoAction.HotbarSlot10,
        DemoAction.UseTool,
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
