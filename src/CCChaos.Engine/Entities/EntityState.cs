namespace CCChaos.Engine.Entities;

/// <summary>Snapshot persistível de identidade e posição; não contém definição, recursos ou estado de animação.</summary>
public sealed record EntityState
{
    public string Id { get; }
    public float X { get; }
    public float Y { get; }

    public EntityState(string id, float x, float y)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (!float.IsFinite(x)) throw new ArgumentOutOfRangeException(nameof(x));
        if (!float.IsFinite(y)) throw new ArgumentOutOfRangeException(nameof(y));
        Id = id;
        X = x;
        Y = y;
    }
}
