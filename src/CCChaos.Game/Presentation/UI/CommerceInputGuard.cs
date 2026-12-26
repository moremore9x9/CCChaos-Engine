namespace CCChaos.Game;

/// <summary>
/// Intervalo curto e configurável entre transações na camada de UI/input. Não é uma duração
/// oficial de Stardew Valley: é apenas uma proteção local contra clique duplo/callback repetido,
/// aplicada a compras e vendas; navegação, hover e rolagem não são afetados.
/// </summary>
internal sealed class CommerceInputGuard
{
    public static readonly TimeSpan DefaultCooldown = TimeSpan.FromMilliseconds(180);

    private TimeSpan _remaining;
    private readonly TimeSpan _cooldown;

    public CommerceInputGuard(TimeSpan? cooldown = null)
    {
        _cooldown = cooldown ?? DefaultCooldown;
        if (_cooldown < TimeSpan.Zero) _cooldown = TimeSpan.Zero;
        _remaining = TimeSpan.Zero;
    }

    public TimeSpan Cooldown => _cooldown;
    public bool IsCoolingDown => _remaining > TimeSpan.Zero;

    public void Advance(TimeSpan elapsed)
    {
        if (elapsed <= TimeSpan.Zero || _remaining <= TimeSpan.Zero) return;
        _remaining -= elapsed;
        if (_remaining < TimeSpan.Zero) _remaining = TimeSpan.Zero;
    }

    public bool TryBeginTransaction()
    {
        if (_remaining > TimeSpan.Zero) return false;
        _remaining = _cooldown;
        return true;
    }

    public void Reset() => _remaining = TimeSpan.Zero;
}
