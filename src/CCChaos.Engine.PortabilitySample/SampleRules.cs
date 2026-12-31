namespace CCChaos.Engine.PortabilitySample;

/// <summary>Configuração e vocabulário próprios desta amostra; nada aqui deriva de CCChaos.Game.</summary>
public static class SampleRules
{
    public const string Identity = "Lumen Drift Portability Sample";
    public const string Version = "1.0.0";

    public const int TileSize = 16;
    public const int InternalWidth = 384;
    public const int InternalHeight = 224;
    public const int WindowWidth = 768;
    public const int WindowHeight = 448;
    public const int ActorSize = 12;
    public const int ActorInset = 2;
    public const float MoveSpeedPixelsPerSecond = 96f;
    public const float InteractionRange = 40f;
    public const float CameraZoom = 2f;
    public const long FixedStepTicks = 166_666;
    public const long PulseIntervalTicks = TimeSpan.TicksPerSecond;
    public const ulong DefaultSeed = 0xD21F7A11C0FFEE01UL;

    public const string CourtyardArea = "courtyard";
    public const string TerraceArea = "terrace";
    public const string ArchPortal = "arch";

    public const string ActorId = "drift.actor";
    public const string KeeperId = "drift.keeper";
    public const string ChestId = "drift.chest";
    public const string BeaconId = "drift.beacon";
    public const string PortalId = "drift.portal";
    public const string PebbleId = "drift.pebble";
    public const string SparkId = "drift.spark";

    public const int InventoryCapacity = 6;
    public const int ChestCapacity = 4;
    public const int MaxStack = 9;
}

public enum SampleAction
{
    MoveLeft,
    MoveRight,
    MoveUp,
    MoveDown,
    Interact,
    Confirm,
    CycleSlot,
    PauseGame,
}

public enum SamplePauseDomain
{
    Menu,
}
