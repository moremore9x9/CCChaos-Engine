namespace CCChaos.Engine.Scenes;

/// <summary>
/// Possui uma cena ativa e, no máximo, uma pendente. Trocas comuns ocorrem no início de Update.
/// Uma troca preparada espera publicação ou cancelamento explícito pelo host.
/// O host deve usar esta instância em um único thread.
/// </summary>
public sealed class SceneManager : IDisposable
{
    private IScene? _current;
    private IScene? _pending;
    private bool _pendingPrepared;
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
    /// Ativa um candidato independente sem retirar a cena corrente. O chamador conserva a posse
    /// se Enter falhar. Até o commit, apenas a cena corrente recebe Update e Draw.
    /// </summary>
    public void PrepareChange(IScene next)
    {
        RequireOutsideCallback();
        RequestChange(next);
        _inCallback = true;
        try
        {
            next.Enter();
            _pendingPrepared = true;
        }
        catch
        {
            _pending = null;
            throw;
        }
        finally
        {
            _inCallback = false;
        }
    }

    /// <summary>Publica o candidato preparado sem chamar Enter ou Update novamente.</summary>
    public void CommitPreparedChange()
    {
        RequireOutsideCallback();
        if (!_pendingPrepared || _pending is not IScene next)
            throw new InvalidOperationException("Nenhuma cena preparada para publicação.");
        _pending = null;
        _pendingPrepared = false;
        _transitionTarget = next;
        _inCallback = true;
        try
        {
            ReleaseCurrent();
        }
        finally
        {
            // Uma falha inesperada de teardown já é posterior ao ponto de publicação.
            // O candidato continua possuído pelo gerenciador e será descartado normalmente.
            _current = next;
            TransitionCount++;
            _transitionTarget = null;
            _inCallback = false;
        }
    }

    /// <summary>
    /// Descarta a cena pendente e chama Exit se sua ativação já foi preparada.
    /// A cena corrente permanece inalterada.
    /// </summary>
    public bool DiscardPendingChange()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        RequireOutsideCallback();
        if (_pending is null) return false;
        ReleasePending();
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
            if (_pending is not null && !_pendingPrepared)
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

    /// <summary>Encerra a cena corrente mantendo o gerenciador disponível para outra sessão.</summary>
    public void ClearCurrent()
    {
        RequireOutsideCallback();
        if (_pending is not null) throw new InvalidOperationException("Há uma cena pendente.");
        _inCallback = true;
        try { ReleaseCurrent(); }
        finally { _inCallback = false; }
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

    private void ReleasePending()
    {
        IScene? pending = _pending;
        bool prepared = _pendingPrepared;
        _pending = null;
        _pendingPrepared = false;
        if (pending is null) return;
        if (!prepared)
        {
            pending.Dispose();
            return;
        }

        _releasing = pending;
        _inCallback = true;
        try
        {
            try { pending.Exit(); }
            finally { pending.Dispose(); }
        }
        finally
        {
            _releasing = null;
            _inCallback = false;
        }
    }

    private void RequireOutsideCallback()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_inCallback)
        {
            throw new InvalidOperationException("Operações de ciclo de vida não podem ser reentrantes.");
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
        try
        {
            ReleaseCurrent();
        }
        finally
        {
            ReleasePending();
        }
    }
}
