using CCChaos.Game.Farming;

namespace CCChaos.Game.Fishing;

internal sealed record FishingCatchRecordSaveData
{
    public string? ItemId { get; init; }
    public int CaughtCount { get; init; }
    public double LargestSizeCm { get; init; }
    public CropQuality BestQuality { get; init; } = CropQuality.Normal;
    public long FirstCaughtDay { get; init; }
    public long LastCaughtDay { get; init; }
    public string? FirstRegionId { get; init; }
    public string? BestRegionId { get; init; }
    public FishingCatchMethod FirstMethod { get; init; } = FishingCatchMethod.Rod;
    public FishingCatchMethod BestMethod { get; init; } = FishingCatchMethod.Rod;
}

internal sealed record FishingPendingCatchSaveData
{
    public string? SpeciesItemId { get; init; }
    public double SizeCm { get; init; }
    public CropQuality Quality { get; init; } = CropQuality.Normal;
    public bool Perfect { get; init; }
    public string? RegionId { get; init; }
    public long Day { get; init; }
    public FishingCatchMethod Method { get; init; } = FishingCatchMethod.Rod;
    public string? TreasureItemId { get; init; }
}

internal sealed record CrabPotSaveData
{
    public int? Id { get; init; }
    public string? MapId { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public string? RegionId { get; init; }
    public int Depth { get; init; }
    public CrabPotPhase? Phase { get; init; }
    public string? BaitItemId { get; init; }
    public string? PendingItemId { get; init; }
    public int PendingQuantity { get; init; }
    public CropQuality PendingQuality { get; init; } = CropQuality.Normal;
    public double PendingSizeCm { get; init; }
    public long LastProcessedDay { get; init; } = -1;
    public int Version { get; init; }
}

/// <summary>
/// Estado persistente da pesca. Aditivo ao save principal: a ausência do bloco significa um
/// save anterior à Fase 30 e restaura registros/covos vazios; nulo explícito é inválido.
/// Campos novos têm padrões compatíveis com blobs anteriores da própria Fase 30.
/// </summary>
internal sealed record FishingSaveData
{
    public const int MaximumCrabPots = 64;

    public FishingCatchRecordSaveData[]? Records { get; init; }
    public long EncounterCounter { get; init; }
    public CrabPotSaveData[]? CrabPots { get; init; }
    public FishingPendingCatchSaveData[]? PendingCatches { get; init; }
    public string? EquippedRodId { get; init; }
    public string? AttachedBaitItemId { get; init; }
    public string? AttachedTackleItemId { get; init; }
    public long Attempts { get; init; }
    public long Escapes { get; init; }
    public int? NextCrabPotId { get; init; }

    public void ValidateStructure()
    {
        if (Records is null)
            throw new InvalidDataException("O estado de pesca presente precisa declarar records.");
        if (Records.Length > FishingCatalog.MaximumSpecies)
            throw new InvalidDataException($"O estado de pesca excede {FishingCatalog.MaximumSpecies} registros.");
        if (EncounterCounter < 0 || Attempts < 0 || Escapes < 0)
            throw new InvalidDataException("Os contadores de pesca não podem ser negativos.");
        if (NextCrabPotId is <= 0)
            throw new InvalidDataException("nextCrabPotId deve ser positivo quando declarado.");
        if (EquippedRodId is not null && !FarmingIdentifier.IsValid(EquippedRodId))
            throw new InvalidDataException("equippedRodId inválido.");
        if (AttachedBaitItemId is not null && !FarmingIdentifier.IsValid(AttachedBaitItemId))
            throw new InvalidDataException("attachedBaitItemId inválido.");
        if (AttachedTackleItemId is not null && !FarmingIdentifier.IsValid(AttachedTackleItemId))
            throw new InvalidDataException("attachedTackleItemId inválido.");
        var recordIds = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < Records.Length; index++)
        {
            FishingCatchRecordSaveData? record = Records[index]
                ?? throw new InvalidDataException($"O registro de pesca {index} é nulo.");
            if (!FarmingIdentifier.IsValid(record.ItemId))
                throw new InvalidDataException($"O registro de pesca {index} tem itemId inválido.");
            if (!recordIds.Add(record.ItemId!))
                throw new InvalidDataException($"O registro de pesca repete o item '{record.ItemId}'.");
            if (record.CaughtCount < 1)
                throw new InvalidDataException($"O registro '{record.ItemId}' tem contagem não positiva.");
            if (!double.IsFinite(record.LargestSizeCm) || record.LargestSizeCm < 0)
                throw new InvalidDataException($"O registro '{record.ItemId}' tem tamanho inválido.");
            if (record.BestQuality is < CropQuality.Normal or > CropQuality.Iridium)
                throw new InvalidDataException($"O registro '{record.ItemId}' tem qualidade inválida.");
            if (record.FirstCaughtDay < 0 || record.LastCaughtDay < 0)
                throw new InvalidDataException($"O registro '{record.ItemId}' tem dia negativo.");
            if (record.FirstRegionId is not null
                && !FarmingIdentifier.IsValid(record.FirstRegionId, allowDot: true))
                throw new InvalidDataException($"O registro '{record.ItemId}' tem firstRegionId inválido.");
            if (record.BestRegionId is not null
                && !FarmingIdentifier.IsValid(record.BestRegionId, allowDot: true))
                throw new InvalidDataException($"O registro '{record.ItemId}' tem bestRegionId inválido.");
            if (record.FirstMethod is < FishingCatchMethod.Rod or > FishingCatchMethod.CrabPot
                || record.BestMethod is < FishingCatchMethod.Rod or > FishingCatchMethod.CrabPot)
                throw new InvalidDataException($"O registro '{record.ItemId}' tem método inválido.");
        }

        if (CrabPots is null)
            throw new InvalidDataException("O estado de pesca presente precisa declarar crabPots.");
        if (CrabPots.Length > MaximumCrabPots)
            throw new InvalidDataException($"O estado de pesca excede {MaximumCrabPots} covos.");
        var cells = new HashSet<(string MapId, int X, int Y)>();
        var ids = new HashSet<int>();
        for (int index = 0; index < CrabPots.Length; index++)
        {
            CrabPotSaveData? pot = CrabPots[index]
                ?? throw new InvalidDataException($"O covo {index} é nulo.");
            if (!FarmingIdentifier.IsValid(pot.MapId))
                throw new InvalidDataException($"O covo {index} tem mapId inválido.");
            if (pot.X < 0 || pot.Y < 0)
                throw new InvalidDataException($"O covo {index} tem coordenadas negativas.");
            if (!cells.Add((pot.MapId!, pot.X, pot.Y)))
                throw new InvalidDataException($"Há mais de um covo em '{pot.MapId}' ({pot.X},{pot.Y}).");
            if (pot.Id is <= 0 || (pot.Id is int id && !ids.Add(id)))
                throw new InvalidDataException($"O covo {index} tem identificador inválido ou repetido.");
            if (pot.RegionId is not null && !FarmingIdentifier.IsValid(pot.RegionId, allowDot: true))
                throw new InvalidDataException($"O covo {index} tem regionId inválido.");
            if (pot.Depth < 0)
                throw new InvalidDataException($"O covo {index} tem profundidade negativa.");
            if (pot.Phase is CrabPotPhase phase && !Enum.IsDefined(phase))
                throw new InvalidDataException($"O covo {index} tem estado inválido.");
            if (pot.BaitItemId is not null && !FarmingIdentifier.IsValid(pot.BaitItemId))
                throw new InvalidDataException($"O covo {index} tem baitItemId inválido.");
            if (pot.PendingItemId is not null && !FarmingIdentifier.IsValid(pot.PendingItemId))
                throw new InvalidDataException($"O covo {index} tem pendingItemId inválido.");
            if (pot.PendingQuantity is < 0 or > 99)
                throw new InvalidDataException($"O covo {index} tem quantidade pendente inválida.");
            if (pot.PendingQuality is < CropQuality.Normal or > CropQuality.Iridium)
                throw new InvalidDataException($"O covo {index} tem qualidade pendente inválida.");
            if (!double.IsFinite(pot.PendingSizeCm) || pot.PendingSizeCm < 0)
                throw new InvalidDataException($"O covo {index} tem tamanho pendente inválido.");
            if (pot.LastProcessedDay < -1)
                throw new InvalidDataException($"O covo {index} tem lastProcessedDay inválido.");
            if (pot.Version is < 0 or > FishingState.CrabPotDataVersion)
                throw new InvalidDataException($"O covo {index} tem versão inválida.");
            if (pot.Phase == CrabPotPhase.Ready && pot.PendingItemId is null)
                throw new InvalidDataException($"O covo {index} está pronto sem item pendente.");
            if (pot.Phase == CrabPotPhase.Empty && pot.PendingItemId is not null)
                throw new InvalidDataException($"O covo {index} está vazio com item pendente.");
            if (pot.Phase == CrabPotPhase.Waiting && pot.BaitItemId is null)
                throw new InvalidDataException($"O covo {index} está aguardando sem isca.");
            if (pot.Phase == CrabPotPhase.Waiting && pot.PendingItemId is not null)
                throw new InvalidDataException($"O covo {index} está aguardando com item pendente.");
            if (pot.Phase is CrabPotPhase.Empty or CrabPotPhase.Ready && pot.BaitItemId is not null)
                throw new InvalidDataException($"O covo {index} não pode manter isca no estado {pot.Phase}.");
        }

        if (PendingCatches is { Length: > FishingState.MaximumPendingCatches })
            throw new InvalidDataException($"O estado de pesca excede {FishingState.MaximumPendingCatches} capturas pendentes.");
        foreach (FishingPendingCatchSaveData pending in PendingCatches ?? [])
        {
            if (pending is null)
                throw new InvalidDataException("Uma captura pendente é nula.");
            if (!FarmingIdentifier.IsValid(pending.SpeciesItemId))
                throw new InvalidDataException("Captura pendente tem speciesItemId inválido.");
            if (!double.IsFinite(pending.SizeCm) || pending.SizeCm < 0 || pending.Day < 0)
                throw new InvalidDataException("Captura pendente tem tamanho ou dia inválido.");
            if (pending.Quality is < CropQuality.Normal or > CropQuality.Iridium)
                throw new InvalidDataException("Captura pendente tem qualidade inválida.");
            if (pending.Method is < FishingCatchMethod.Rod or > FishingCatchMethod.CrabPot)
                throw new InvalidDataException("Captura pendente tem método inválido.");
            if (!FarmingIdentifier.IsValid(pending.RegionId, allowDot: true))
                throw new InvalidDataException("Captura pendente tem regionId inválido.");
            if (pending.TreasureItemId is not null && !FarmingIdentifier.IsValid(pending.TreasureItemId))
                throw new InvalidDataException("Captura pendente tem treasureItemId inválido.");
        }
    }
}
