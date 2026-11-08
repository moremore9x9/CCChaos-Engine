using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Collision;

/// <summary>
/// Fonte de dados para consultas de colisão por grade.
/// Permite que TileCollision opere sobre mapas estáticos ou grades dinâmicas com zero alocações.
/// </summary>
public interface ICollisionSource
{
    Point TileSize { get; }
    Point PixelSize { get; }
    bool IsSolid(int column, int row);
}
