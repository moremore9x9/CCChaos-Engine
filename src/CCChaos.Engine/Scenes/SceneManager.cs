namespace CCChaos.Engine.Scenes;

/// <summary>
/// Possui uma cena ativa e, no máximo, uma pendente. Aplica transições somente no início de Update;
/// pedidos feitos por callbacks aguardam o próximo Update. Não cria filas nem registra tipos por reflection.
/// O host deve usar esta instância em um único thread.
/// </summary>
public sealed class SceneManager : IDisposable
{
    private IScene? _current;
    private IScene? _pending;
    private IScene? _transitionTarget;
    private IScene? _releasing;
    private bool _inCallback;
    private bool _disposed;

    /// <summary>Referência emprestada; o chamador não deve descartar a cena.</summary>
    public IScene? Current => _current;
    public long TransitionCount { get; private set; }

    /// <summary>
    /// Transfere propriedade somente se o pedido for aceito. Rejeita pedidos sobrepostos e instâncias já possuídas,
    /// inclusive o destino reservado durante a troca e a cena dentro de Exit/Dispose.
    /// </summary>
    public void RequestChange(IScene next)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(next);
        if (_pending is not null || ReferenceEquals(next, _current)
            || ReferenceEquals(next, _transitionTarget) || ReferenceEquals(next, _releasing))
        {
            throw new InvalidOperationException("Já existe uma transição pendente ou o gerenciador já possui a cena.");
        }

        _pending = next;
    }

    /// <summary>
    /// Descarta sem ativar a cena pendente, se houver. A cena foi transferida ao gerenciador em
    /// <see cref="RequestChange"/> e é liberada aqui; a cena ativa permanece inalterada.
    /// </summary>
    public bool DiscardPendingChange()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        RequireOutsideCallback();
        IScene? pending = _pending;
        _pending = null;
        if (pending is null) return false;
        pending.Dispose();
        return true;
    }

    public void Update(TimeSpan elapsed)
    {
        RequireOutsideCallback();
        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo decorrido não pode ser negativo.");
        }

        _inCallback = true;
        try
        {
            if (_pending is not null)
            {
                IScene next = _pending;
                _pending = null;
                // A propriedade continua reservada enquanto Current fica vazio entre Exit e Enter.
                _transitionTarget = next;
                try
                {
                    ReleaseCurrent();
                    next.Enter();
                    _current = next;
                    TransitionCount++;
                }
                catch
                {
                    next.Dispose();
                    throw;
                }
                finally
                {
                    _transitionTarget = null;
                }
            }

            _current?.Update(elapsed);
        }
        finally
        {
            _inCallback = false;
        }
    }

    public void Draw()
    {
        RequireOutsideCallback();
        _inCallback = true;
        try
        {
            _current?.Draw();
        }
        finally
        {
            _inCallback = false;
        }
    }

    private void ReleaseCurrent()
    {
        IScene? previous = _current;
        _current = null;
        if (previous is not null)
        {
            _releasing = previous;
            try
            {
                try { previous.Exit(); }
                finally { previous.Dispose(); }
            }
            finally
            {
                _releasing = null;
            }
        }
    }

    private void RequireOutsideCallback()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_inCallback)
        {
            throw new InvalidOperationException("Update, Draw e Dispose não podem ser reentrantes.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        RequireOutsideCallback();
        _disposed = true;
        IScene? pending = _pending;
        _pending = null;
        try
        {
            ReleaseCurrent();
        }
        finally
        {
            pending?.Dispose();
        }
    }
}
