namespace CCChaos.Game.Combat;

/// <summary>
/// Dados originais de uma arma branca. Dano, alcance lateral e fases do golpe são
/// deliberadamente explícitos para que o executor e o validador falem do mesmo contrato.
/// </summary>
internal sealed record WeaponDefinition(
    int Damage,
    int Reach,
    int LateralExtension,
    int PreparationMilliseconds,
    int ActiveMilliseconds,
    int RecoveryMilliseconds)
{
    public const int MaximumDamage = 999;
    public const int MaximumReach = 128;
    public const int MaximumLateralExtension = 64;
    public const int MaximumPhaseMilliseconds = 1000;
    public const int MaximumTotalMilliseconds = 3000;

    public TimeSpan Preparation => TimeSpan.FromMilliseconds(PreparationMilliseconds);
    public TimeSpan Active => TimeSpan.FromMilliseconds(ActiveMilliseconds);
    public TimeSpan Recovery => TimeSpan.FromMilliseconds(RecoveryMilliseconds);
    public TimeSpan Total => Preparation + Active + Recovery;

    /// <summary>Valida todos os campos antes de o item ser publicado no catálogo.</summary>
    public void Validate()
    {
        if (Damage is < 1 or > MaximumDamage)
            throw new InvalidDataException($"weapon.damage deve ficar entre 1 e {MaximumDamage}.");
        if (Reach is < 1 or > MaximumReach)
            throw new InvalidDataException($"weapon.reach deve ficar entre 1 e {MaximumReach}.");
        if (LateralExtension is < 0 or > MaximumLateralExtension)
            throw new InvalidDataException(
                $"weapon.lateralExtension deve ficar entre 0 e {MaximumLateralExtension}.");
        if (PreparationMilliseconds is < 1 or > MaximumPhaseMilliseconds)
            throw new InvalidDataException(
                $"weapon.preparationMilliseconds deve ficar entre 1 e {MaximumPhaseMilliseconds}.");
        if (ActiveMilliseconds is < 1 or > MaximumPhaseMilliseconds)
            throw new InvalidDataException(
                $"weapon.activeMilliseconds deve ficar entre 1 e {MaximumPhaseMilliseconds}.");
        if (RecoveryMilliseconds is < 1 or > MaximumPhaseMilliseconds)
            throw new InvalidDataException(
                $"weapon.recoveryMilliseconds deve ficar entre 1 e {MaximumPhaseMilliseconds}.");
        long total = (long)PreparationMilliseconds + ActiveMilliseconds + RecoveryMilliseconds;
        if (total > MaximumTotalMilliseconds)
            throw new InvalidDataException(
                $"A duração total do golpe deve ser no máximo {MaximumTotalMilliseconds} ms.");
    }
}
