namespace CCChaos.Engine.Rendering;

/// <summary>
/// Passes de mundo executados nesta ordem. A ordem das chamadas dentro do passe é preservada.
/// </summary>
public enum RenderLayer
{
    Background,
    World,
    Foreground,
}
