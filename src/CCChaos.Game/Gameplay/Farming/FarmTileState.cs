namespace CCChaos.Game.Farming;

/// <summary>
/// Estado imutável de um cultivo em uma célula. DaysInPhase conta dias regados completos
/// na fase atual; a fase madura permanece com DaysInPhase igual à duração.
/// </summary>
internal sealed record CropState
{
    public required string CropId { get; init; }
    public required int Phase { get; init; }
    public required int DaysInPhase { get; init; }
    public bool IsRegrowing { get; init; }
    public int RegrowDaysRemaining { get; init; }
    public bool IsDead { get; init; }

    public static CropState Plant(CropDefinition crop)
    {
        ArgumentNullException.ThrowIfNull(crop);
        return new CropState { CropId = crop.Id, Phase = 0, DaysInPhase = 0 };
    }

    public bool IsMature(CropDefinition crop, string? fertilizerId = null)
    {
        ArgumentNullException.ThrowIfNull(crop);
        return !IsDead
            && CropId == crop.Id
            && !IsRegrowing
            && Phase == crop.MaturePhase
            && DaysInPhase >= FarmingGrowth.EffectivePhaseDays(crop, fertilizerId)[crop.MaturePhase];
    }

    /// <summary>
    /// Avança um dia regado. Um cultivo maduro não muda; um cultivo em regrowth consome
    /// RegrowDaysRemaining e volta a amadurecer, permitindo novas colheitas.
    /// </summary>
    public CropState AdvanceDay(CropDefinition crop, string? fertilizerId = null)
    {
        ArgumentNullException.ThrowIfNull(crop);
        if (CropId != crop.Id) throw new InvalidDataException($"O cultivo '{CropId}' não corresponde a '{crop.Id}'.");
        if (IsDead) return this;
        if (IsRegrowing)
        {
            if (crop.RegrowDays is not int regrowDays
                || RegrowDaysRemaining < 1 || RegrowDaysRemaining > regrowDays)
                throw new InvalidDataException($"O estado de regrowth de '{CropId}' é inválido.");
            if (RegrowDaysRemaining == 1)
                return this with
                {
                    IsRegrowing = false,
                    RegrowDaysRemaining = 0,
                    Phase = crop.MaturePhase,
                    DaysInPhase = FarmingGrowth.EffectivePhaseDays(crop, fertilizerId)[crop.MaturePhase],
                };
            return this with { RegrowDaysRemaining = RegrowDaysRemaining - 1 };
        }

        if (IsMature(crop, fertilizerId)) return this;
        if (Phase < 0 || Phase >= crop.DaysInPhase.Count)
            throw new InvalidDataException($"A fase {Phase} de '{CropId}' está fora do intervalo.");
        int duration = FarmingGrowth.EffectivePhaseDays(crop, fertilizerId)[Phase];
        if (DaysInPhase < 0 || DaysInPhase >= duration)
            throw new InvalidDataException($"Dias na fase {Phase} de '{CropId}' estão fora do intervalo.");

        int nextDays = DaysInPhase + 1;
        if (nextDays < duration) return this with { DaysInPhase = nextDays };
        if (Phase < crop.MaturePhase) return this with { Phase = Phase + 1, DaysInPhase = 0 };
        return this with { DaysInPhase = duration };
    }

    /// <summary>Deixa a planta em seu tile como morta, preservando a fase para representação e save.</summary>
    public CropState Wither()
    {
        if (IsDead) return this;
        return this with { IsDead = true, IsRegrowing = false, RegrowDaysRemaining = 0 };
    }

    public CropState BeginRegrow(CropDefinition crop, string? fertilizerId = null)
    {
        ArgumentNullException.ThrowIfNull(crop);
        if (CropId != crop.Id) throw new InvalidDataException($"O cultivo '{CropId}' não corresponde a '{crop.Id}'.");
        if (crop.RegrowDays is not int regrowDays)
            throw new InvalidOperationException($"O cultivo '{crop.Id}' não possui regrowth.");
        if (!IsMature(crop, fertilizerId)) throw new InvalidOperationException($"O cultivo '{crop.Id}' ainda não está maduro.");
        return new CropState
        {
            CropId = crop.Id,
            Phase = crop.MaturePhase,
            DaysInPhase = 0,
            IsRegrowing = true,
            RegrowDaysRemaining = regrowDays,
        };
    }

    /// <summary>Valida os invariantes canônicos de um estado vindo do save.</summary>
    public void Validate(CropDefinition crop)
    {
        ArgumentNullException.ThrowIfNull(crop);
        if (CropId != crop.Id) throw new InvalidDataException($"O estado salvo referencia '{CropId}', mas o cultivo é '{crop.Id}'.");
        if (Phase < 0 || Phase > crop.MaturePhase)
            throw new InvalidDataException($"A fase salva {Phase} de '{CropId}' está fora de 0..{crop.MaturePhase}.");
        if (DaysInPhase < 0)
            throw new InvalidDataException($"DaysInPhase salvo de '{CropId}' não pode ser negativo.");

        if (IsDead && IsRegrowing)
            throw new InvalidDataException($"O cultivo morto '{CropId}' não pode estar em regrowth.");

        if (IsRegrowing)
        {
            if (crop.RegrowDays is not int regrowDays)
                throw new InvalidDataException($"O cultivo '{CropId}' não pode estar em regrowth.");
            if (Phase != crop.MaturePhase || DaysInPhase != 0)
                throw new InvalidDataException($"O estado de regrowth de '{CropId}' deve estar na fase madura com zero dias.");
            if (RegrowDaysRemaining < 1 || RegrowDaysRemaining > regrowDays)
                throw new InvalidDataException($"RegrowDaysRemaining de '{CropId}' está fora de 1..{regrowDays}.");
            return;
        }

        if (RegrowDaysRemaining != 0)
            throw new InvalidDataException($"O cultivo '{CropId}' declara RegrowDaysRemaining sem IsRegrowing.");
        int duration = crop.DaysInPhase[Phase];
        if (DaysInPhase > duration)
            throw new InvalidDataException($"DaysInPhase salvo de '{CropId}' excede a duração da fase {Phase}.");
        if (Phase < crop.MaturePhase && DaysInPhase == duration)
            throw new InvalidDataException($"A fase não madura de '{CropId}' não pode ter a duração completa.");
    }
}

/// <summary>
/// Estado imutável de uma célula farmável: solo preparado, rega e cultivo opcional.
/// A água é consumida no limite de dia, mesmo quando não há cultivo.
/// </summary>
internal sealed record FarmTileState
{
    public static FarmTileState Untilled { get; } = new() { IsTilled = false, IsWatered = false, Crop = null };

    public bool IsTilled { get; init; }
    public bool IsWatered { get; init; }
    public CropState? Crop { get; init; }

    /// <summary>Fertilizante ativo na célula; um por tile e nunca dois ao mesmo tempo.</summary>
    public string? FertilizerId { get; init; }

    public bool IsDefault => !IsTilled && !IsWatered && Crop is null && FertilizerId is null;

    public FarmTileState Till()
    {
        if (IsTilled) throw new InvalidOperationException("A célula já está preparada.");
        if (IsWatered || Crop is not null) throw new InvalidOperationException("A célula não pode ser preparada neste estado.");
        return new FarmTileState { IsTilled = true };
    }

    public FarmTileState Water()
    {
        if (!IsTilled) throw new InvalidOperationException("A célula precisa ser preparada antes de ser regada.");
        if (IsWatered) throw new InvalidOperationException("A célula já está regada.");
        return this with { IsWatered = true };
    }

    public FarmTileState Plant(CropDefinition crop)
    {
        ArgumentNullException.ThrowIfNull(crop);
        if (!IsTilled) throw new InvalidOperationException("A célula precisa ser preparada antes do plantio.");
        if (Crop is not null) throw new InvalidOperationException("A célula já possui um cultivo.");
        return this with { Crop = CropState.Plant(crop) };
    }

    /// <summary>Retorna o solo ao estado não preparado; plantas vivas precisam ser removidas antes.</summary>
    public FarmTileState Untill()
    {
        if (!IsTilled) throw new InvalidOperationException("A célula não está preparada.");
        if (Crop is not null) throw new InvalidOperationException("Remova o cultivo antes de desfazer o solo.");
        return Untilled;
    }

    /// <summary>Aplica o fertilizante já validado pela política de domínio.</summary>
    public FarmTileState WithFertilizer(string fertilizerId)
    {
        if (string.IsNullOrWhiteSpace(fertilizerId))
            throw new ArgumentException("O fertilizante é obrigatório.", nameof(fertilizerId));
        if (!FertilizerCatalog.IsDefined(fertilizerId))
            throw new InvalidDataException($"Fertilizante desconhecido: '{fertilizerId}'.");
        if (!IsTilled) throw new InvalidOperationException("O fertilizante exige solo preparado.");
        if (FertilizerId is not null) throw new InvalidOperationException("A célula já possui fertilizante.");
        return this with { FertilizerId = fertilizerId };
    }

    /// <summary>
    /// Processa um único limite de dia. A rega só contribui para o primeiro dia; depois
    /// ela é limpa, exceto quando a retenção determinística mantém a umidade para o próximo dia.
    /// </summary>
    public FarmTileState AdvanceDay(CropCatalog crops)
        => AdvanceDay(crops, string.Empty, 0, 0, 0);

    public FarmTileState AdvanceDay(CropCatalog crops, string areaId, int tileX, int tileY, long day)
    {
        ArgumentNullException.ThrowIfNull(crops);
        Validate(crops);
        bool retain = IsWatered && FarmingGrowth.RetainsWater(areaId, tileX, tileY, day, FertilizerId);
        if (Crop is null) return this with { IsWatered = retain };
        CropDefinition crop = crops.Get(Crop.CropId);
        CropState nextCrop = IsWatered ? Crop.AdvanceDay(crop, FertilizerId) : Crop;
        return this with { Crop = nextCrop, IsWatered = retain };
    }

    public bool IsMature(CropCatalog crops)
    {
        ArgumentNullException.ThrowIfNull(crops);
        return Crop is not null && Crop.IsMature(crops.Get(Crop.CropId), FertilizerId);
    }

    public void Validate(CropCatalog crops)
    {
        ArgumentNullException.ThrowIfNull(crops);
        if (!IsTilled && (IsWatered || Crop is not null || FertilizerId is not null))
            throw new InvalidDataException(
                "Uma célula não preparada não pode estar regada, fertilizada nem possuir cultivo.");
        if (IsWatered && !IsTilled)
            throw new InvalidDataException("Uma célula regada precisa estar preparada.");
        if (FertilizerId is not null && !FertilizerCatalog.IsDefined(FertilizerId))
            throw new InvalidDataException($"Fertilizante salvo desconhecido: '{FertilizerId}'.");
        if (Crop is not null)
        {
            if (!IsTilled) throw new InvalidDataException("Um cultivo exige solo preparado.");
            Crop.Validate(crops.Get(Crop.CropId));
        }
    }
}
