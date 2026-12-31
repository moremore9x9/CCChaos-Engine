using CCChaos.Engine.Persistence;

namespace CCChaos.Engine.PortabilitySample;

/// <summary>Esquema de save exclusivo da amostra, independente do save de CCChaos.</summary>
public sealed class SampleSaveData
{
    public string AreaId { get; set; } = string.Empty;
    public float ActorX { get; set; }
    public float ActorY { get; set; }
    public int FacingX { get; set; }
    public int FacingY { get; set; }
    public List<SampleAreaSave> Areas { get; set; } = [];
    public List<SampleSlotSave> Inventory { get; set; } = [];
    public List<SampleSlotSave> Chest { get; set; } = [];
    public List<string> LitObjectIds { get; set; } = [];
    public long ClockTicks { get; set; }
    public long ClockRateRemainder { get; set; }
    public long TimelineAccumulatorTicks { get; set; }
    public long TimelineTotalSteps { get; set; }
    public ulong RandomState { get; set; }
    public int Pulses { get; set; }
    public int AmbientPaletteIndex { get; set; }
    public float AmbientPhase { get; set; }
}

public sealed class SampleAreaSave
{
    public string AreaId { get; set; } = string.Empty;
    public long LastProcessedWorldTicks { get; set; }
    public List<SamplePlacedSave> Objects { get; set; } = [];
}

public sealed class SamplePlacedSave
{
    public string Id { get; set; } = string.Empty;
    public string DefinitionId { get; set; } = string.Empty;
    public int TileX { get; set; }
    public int TileY { get; set; }
}

public sealed class SampleSlotSave
{
    public string? ItemId { get; set; }
    public int Quantity { get; set; }
}

public sealed class SampleStorageLocation(string directory) : IStorageLocation
{
    public string DirectoryPath { get; } = directory;
}
