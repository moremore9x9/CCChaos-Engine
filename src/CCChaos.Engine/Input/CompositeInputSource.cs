namespace CCChaos.Engine.Input;

/// <summary>
/// Combina fontes físicas para uma única amostra de ações.
/// A detecção de bordas continua pertencendo a <see cref="ActionInput{TAction}"/>.
/// </summary>
public sealed class CompositeInputSource<TAction> : IInputSource<TAction> where TAction : struct, Enum
{
    private readonly IInputSource<TAction>[] _sources;

    public CompositeInputSource(params IInputSource<TAction>[] sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        if (sources.Length == 0) throw new ArgumentException("É necessária ao menos uma fonte.", nameof(sources));

        _sources = (IInputSource<TAction>[])sources.Clone();
        for (int i = 0; i < _sources.Length; i++)
            ArgumentNullException.ThrowIfNull(_sources[i]);
    }

    public void Poll()
    {
        for (int i = 0; i < _sources.Length; i++) _sources[i].Poll();
    }

    public bool IsDown(TAction action)
    {
        for (int i = 0; i < _sources.Length; i++)
            if (_sources[i].IsDown(action)) return true;
        return false;
    }
}
