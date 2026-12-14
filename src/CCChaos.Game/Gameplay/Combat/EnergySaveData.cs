namespace CCChaos.Game.Combat;

/// <summary>Estado persistente da energia; a ausência do campo no save é compatível com legado.</summary>
internal sealed record EnergySaveData
{
    public const int CurrentVersion = 1;

    public required int Version { get; init; }
    public required float Current { get; init; }
    public required float Maximum { get; init; }
    public required bool IsExhausted { get; init; }

    public static EnergySaveData Capture(PlayerEnergyState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var snapshot = new EnergySaveData
        {
            Version = CurrentVersion,
            Current = state.CurrentEnergy,
            Maximum = state.MaximumEnergy,
            IsExhausted = state.IsExhausted,
        };
        snapshot.Validate();
        return snapshot;
    }

    public static EnergySaveData Capture(float current, float maximum, bool exhausted)
    {
        var snapshot = new EnergySaveData
        {
            Version = CurrentVersion,
            Current = current,
            Maximum = maximum,
            IsExhausted = exhausted,
        };
        snapshot.Validate();
        return snapshot;
    }

    public void Validate()
    {
        if (Version != CurrentVersion)
            throw new InvalidDataException("Versão do estado de energia desconhecida.");
        PlayerEnergyState.ValidateState(Current, Maximum, IsExhausted);
        // O limiar de colapso encerra o dia; um save nesse ponto ou abaixo não representa
        // um estado persistível entre dias. Valores negativos acima dele são válidos.
        if (Current <= PlayerEnergyState.CollapseThreshold)
            throw new InvalidDataException("Energia salva no limiar de colapso ou abaixo dele.");
    }
}
