using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Collision;

/// <summary>
/// Grade de obstáculos dinâmicos que compõe uma fonte de colisão base sem alterar o mapa estático.
/// Rastreia bloqueadores independentes por célula e preserva a colisão do terreno permanente.
/// </summary>
public sealed class DynamicObstacleGrid : ICollisionSource
{
    private readonly ICollisionSource _baseSource;
    private readonly int[] _dynamicBlockers;

    public int Width { get; }
    public int Height { get; }
    public Point TileSize => _baseSource.TileSize;
    public Point PixelSize => _baseSource.PixelSize;

    public DynamicObstacleGrid(ICollisionSource baseSource)
    {
        ArgumentNullException.ThrowIfNull(baseSource);
        if (baseSource.TileSize.X <= 0 || baseSource.TileSize.Y <= 0)
            throw new ArgumentException("O tamanho do tile da fonte base deve ser estritamente positivo.", nameof(baseSource));
        if (baseSource.PixelSize.X <= 0 || baseSource.PixelSize.Y <= 0)
            throw new ArgumentException("O tamanho em pixels da fonte base deve ser estritamente positivo.", nameof(baseSource));

        _baseSource = baseSource;
        Width = checked(baseSource.PixelSize.X / baseSource.TileSize.X);
        Height = checked(baseSource.PixelSize.Y / baseSource.TileSize.Y);
        _dynamicBlockers = new int[checked(Width * Height)];
    }

    /// <summary>
    /// Consulta se uma célula é sólida. É sólida se estiver fora dos limites da grade,
    /// se possuir bloqueador dinâmico ativo ou se o terreno base for sólido.
    /// </summary>
    public bool IsSolid(int column, int row)
    {
        if ((uint)column >= (uint)Width || (uint)row >= (uint)Height) return true;
        return _dynamicBlockers[row * Width + column] > 0 || _baseSource.IsSolid(column, row);
    }

    /// <summary>
    /// Consulta se a célula possui bloqueador dinâmico ativo.
    /// Retorna true se estiver fora dos limites ou se contiver um obstáculo dinâmico.
    /// </summary>
    public bool IsOccupied(int column, int row)
    {
        if ((uint)column >= (uint)Width || (uint)row >= (uint)Height) return true;
        return _dynamicBlockers[row * Width + column] > 0;
    }

    /// <summary>
    /// Adiciona um obstáculo na célula indicada.
    /// Rejeita coordenadas fora dos limites da grade.
    /// </summary>
    public void AddObstacle(int column, int row) => AddObstacle(new Point(column, row), new Point(1, 1));

    /// <summary>
    /// Adiciona um obstáculo com a pegada (footprint) retangular especificada em tiles.
    /// Incrementa a contagem de bloqueadores independentes para cada célula da pegada.
    /// </summary>
    public void AddObstacle(Point origin, Point sizeInTiles)
    {
        ValidateFootprint(origin, sizeInTiles);
        for (int y = origin.Y; y < origin.Y + sizeInTiles.Y; y++)
        {
            for (int x = origin.X; x < origin.X + sizeInTiles.X; x++)
            {
                _dynamicBlockers[y * Width + x]++;
            }
        }
    }

    /// <summary>
    /// Remove um obstáculo na célula indicada.
    /// Rejeita coordenadas fora dos limites da grade.
    /// </summary>
    public bool RemoveObstacle(int column, int row) => RemoveObstacle(new Point(column, row), new Point(1, 1));

    /// <summary>
    /// Remove a contribuição de bloqueio da pegada especificada.
    /// Decrementa a contagem de bloqueadores para cada célula da pegada sem permitir contagem negativa.
    /// Retorna false se qualquer célula da pegada não possuía bloqueador dinâmico prévio.
    /// </summary>
    public bool RemoveObstacle(Point origin, Point sizeInTiles)
    {
        ValidateFootprint(origin, sizeInTiles);
        bool allHadBlocker = true;
        for (int y = origin.Y; y < origin.Y + sizeInTiles.Y; y++)
        {
            for (int x = origin.X; x < origin.X + sizeInTiles.X; x++)
            {
                int index = y * Width + x;
                if (_dynamicBlockers[index] > 0)
                {
                    _dynamicBlockers[index]--;
                }
                else
                {
                    allHadBlocker = false;
                }
            }
        }
        return allHadBlocker;
    }

    /// <summary>
    /// Verifica se uma pegada em tiles pode receber colocação:
    /// precisa estar dentro dos limites e nenhuma célula pode ser sólida na base ou estar dinamicamente ocupada.
    /// </summary>
    public bool CanPlace(Point origin, Point sizeInTiles)
    {
        if (sizeInTiles.X <= 0 || sizeInTiles.Y <= 0) return false;
        if (origin.X < 0 || origin.Y < 0 || origin.X + sizeInTiles.X > Width || origin.Y + sizeInTiles.Y > Height)
            return false;

        for (int y = origin.Y; y < origin.Y + sizeInTiles.Y; y++)
        {
            for (int x = origin.X; x < origin.X + sizeInTiles.X; x++)
            {
                if (IsOccupied(x, y) || _baseSource.IsSolid(x, y))
                    return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Limpa todos os bloqueadores dinâmicos, restaurando a colisão base original.
    /// </summary>
    public void ClearDynamicObstacles() => Array.Clear(_dynamicBlockers);

    private void ValidateFootprint(Point origin, Point sizeInTiles)
    {
        if (sizeInTiles.X <= 0 || sizeInTiles.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(sizeInTiles), "As dimensões da pegada devem ser estritamente positivas.");
        if (origin.X < 0 || origin.Y < 0 || origin.X + sizeInTiles.X > Width || origin.Y + sizeInTiles.Y > Height)
            throw new ArgumentOutOfRangeException(nameof(origin), "A pegada do obstáculo excede os limites da grade.");
    }
}
