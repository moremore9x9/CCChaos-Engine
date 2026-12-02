namespace CCChaos.Engine.Combat;

/// <summary>Resultado explícito de uma tentativa de dano; alvos já derrotados não geram novo evento.</summary>
public readonly record struct DamageResult(
    bool Accepted,
    int AppliedDamage,
    int RemainingHealth,
    bool DefeatedNow);

/// <summary>
/// Vida genérica de um alvo de combate. Não substitui a vida específica de recursos,
/// nem é adicionada automaticamente a entidades que não participam de combate.
/// </summary>
public sealed class HealthState
{
    public int MaximumHealth { get; }
    public int CurrentHealth { get; private set; }
    public bool IsDefeated => CurrentHealth == 0;
    public bool IsAlive => CurrentHealth > 0;

    public HealthState(int maximumHealth, int? currentHealth = null)
    {
        if (maximumHealth <= 0) throw new ArgumentOutOfRangeException(nameof(maximumHealth));
        int current = currentHealth ?? maximumHealth;
        if (current < 0 || current > maximumHealth)
            throw new ArgumentOutOfRangeException(nameof(currentHealth));
        MaximumHealth = maximumHealth;
        CurrentHealth = current;
    }

    /// <summary>
    /// Aplica dano inteiro positivo. O dano é saturado no HP restante e a transição para
    /// zero é sinalizada apenas na chamada que efetivamente derrota o alvo.
    /// </summary>
    public DamageResult ApplyDamage(int amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (IsDefeated) return new DamageResult(false, 0, 0, false);

        int applied = Math.Min(amount, CurrentHealth);
        int remaining = CurrentHealth - applied;
        CurrentHealth = remaining;
        return new DamageResult(true, applied, remaining, remaining == 0);
    }

    /// <summary>Restaura um valor já validado; útil para um futuro snapshot de combate.</summary>
    public void Restore(int currentHealth)
    {
        if (currentHealth < 0 || currentHealth > MaximumHealth)
            throw new ArgumentOutOfRangeException(nameof(currentHealth));
        CurrentHealth = currentHealth;
    }
}
