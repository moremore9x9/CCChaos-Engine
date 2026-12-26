namespace CCChaos.Game;

/// <summary>
/// Repetição da compra enquanto o botão direito permanece segurado sobre uma oferta.
/// Replica a sondagem do menu de loja do Stardew Valley 1.6: a compra inicial ocorre no
/// clique e as repetições só começam depois de mais de 650 ms; cada repetição reinicia a
/// contagem em 600 ms (intervalo efetivo de ~50 ms mais a granularidade do quadro).
/// </summary>
internal struct CommerceBuyRepeat
{
    public const int InitialThresholdMilliseconds = 650;
    public const int ResetMilliseconds = 600;

    private int _elapsedMilliseconds;
    private bool _active;

    public bool Active => _active;

    public void Begin()
    {
        _active = true;
        _elapsedMilliseconds = 0;
    }

    public void Reset()
    {
        _active = false;
        _elapsedMilliseconds = 0;
    }

    public bool Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo decorrido não pode ser negativo.");
        if (!_active) return false;
        double milliseconds = elapsed.TotalMilliseconds;
        int room = int.MaxValue - _elapsedMilliseconds;
        if (milliseconds >= room)
            _elapsedMilliseconds = int.MaxValue;
        else if (milliseconds >= 1d)
            _elapsedMilliseconds += (int)milliseconds;
        if (_elapsedMilliseconds <= InitialThresholdMilliseconds) return false;
        _elapsedMilliseconds = ResetMilliseconds;
        return true;
    }
}
