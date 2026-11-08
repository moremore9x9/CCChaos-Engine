using System.Text.Json.Nodes;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DynamicObstacleGridTests
{
    private static (TileMap Map, DynamicObstacleGrid Grid) CreateFixture(int width = 8, int height = 6)
    {
        JsonObject data = MapTestData.Create(width, height);
        MapTestData.SetSolid(data, 1, 1); // Célula (1, 1) é sólida no terreno base
        TileMap map = MapTestData.Read(data);
        var grid = new DynamicObstacleGrid(map);
        return (map, grid);
    }

    [Fact]
    public void PreservesBaseTerrainSolidityAndFreeCellsWhenEmpty()
    {
        var (_, grid) = CreateFixture();

        Assert.True(grid.IsSolid(1, 1));
        Assert.False(grid.IsOccupied(1, 1)); // Sólido na base, mas não ocupado dinamicamente

        Assert.False(grid.IsSolid(2, 2));
        Assert.False(grid.IsOccupied(2, 2));
    }

    [Fact]
    public void PlacementMakesEmptyCellOccupiedAndSolid()
    {
        var (_, grid) = CreateFixture();

        grid.AddObstacle(3, 3);

        Assert.True(grid.IsSolid(3, 3));
        Assert.True(grid.IsOccupied(3, 3));
    }

    [Fact]
    public void RemovalRestoresTraversabilityForDynamicallyPlacedObstacle()
    {
        var (_, grid) = CreateFixture();

        grid.AddObstacle(3, 3);
        bool removed = grid.RemoveObstacle(3, 3);

        Assert.True(removed);
        Assert.False(grid.IsOccupied(3, 3));
        Assert.False(grid.IsSolid(3, 3));
    }

    [Fact]
    public void BaseTerrainRemainsSolidEvenIfDynamicObstacleIsPlacedAndRemovedOverIt()
    {
        var (_, grid) = CreateFixture();

        Assert.True(grid.IsSolid(1, 1));
        grid.AddObstacle(1, 1);
        Assert.True(grid.IsOccupied(1, 1));
        Assert.True(grid.IsSolid(1, 1));

        grid.RemoveObstacle(1, 1);
        Assert.False(grid.IsOccupied(1, 1));
        Assert.True(grid.IsSolid(1, 1)); // Permanece sólido pelo terreno permanente
    }

    [Fact]
    public void TracksMultipleIndependentBlockersOnSameCell()
    {
        var (_, grid) = CreateFixture();

        grid.AddObstacle(2, 2);
        grid.AddObstacle(2, 2); // Segundo bloqueador na mesma célula

        Assert.True(grid.IsSolid(2, 2));
        Assert.True(grid.IsOccupied(2, 2));

        grid.RemoveObstacle(2, 2); // Remove apenas uma contribuição
        Assert.True(grid.IsSolid(2, 2));
        Assert.True(grid.IsOccupied(2, 2));

        grid.RemoveObstacle(2, 2); // Remove a segunda contribuição
        Assert.False(grid.IsOccupied(2, 2));
        Assert.False(grid.IsSolid(2, 2));
    }

    [Fact]
    public void RepeatedRemovalDoesNotUnderflowAndReturnsFalse()
    {
        var (_, grid) = CreateFixture();

        Assert.False(grid.RemoveObstacle(4, 4));
        Assert.False(grid.IsOccupied(4, 4));
        Assert.False(grid.IsSolid(4, 4));

        grid.AddObstacle(4, 4);
        Assert.True(grid.IsOccupied(4, 4));
        Assert.True(grid.RemoveObstacle(4, 4));
        Assert.False(grid.IsOccupied(4, 4));
    }

    [Fact]
    public void TreatsOutOfBoundsAsSolidAndOccupied()
    {
        var (_, grid) = CreateFixture(8, 6);

        Assert.True(grid.IsSolid(-1, 0));
        Assert.True(grid.IsSolid(0, -1));
        Assert.True(grid.IsSolid(8, 0));
        Assert.True(grid.IsSolid(0, 6));

        Assert.True(grid.IsOccupied(-1, 0));
        Assert.True(grid.IsOccupied(8, 0));
    }

    [Fact]
    public void RejectsInvalidFootprintsInAddAndRemove()
    {
        var (_, grid) = CreateFixture(8, 6);

        Assert.Throws<ArgumentOutOfRangeException>(() => grid.AddObstacle(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.AddObstacle(8, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.AddObstacle(new Point(0, 0), new Point(0, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.AddObstacle(new Point(0, 0), new Point(1, -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.AddObstacle(new Point(7, 0), new Point(2, 1)));

        Assert.Throws<ArgumentOutOfRangeException>(() => grid.RemoveObstacle(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.RemoveObstacle(new Point(0, 0), new Point(-1, 1)));
    }

    [Fact]
    public void SupportsMultiTileFootprintPlacementAndRemoval()
    {
        var (_, grid) = CreateFixture(8, 6);

        var origin = new Point(2, 2);
        var size = new Point(2, 3);

        grid.AddObstacle(origin, size);

        for (int y = 2; y < 5; y++)
            for (int x = 2; x < 4; x++)
            {
                Assert.True(grid.IsOccupied(x, y));
                Assert.True(grid.IsSolid(x, y));
            }

        // Células adjacentes permanecem livres
        Assert.False(grid.IsOccupied(1, 2));
        Assert.False(grid.IsOccupied(4, 2));

        Assert.True(grid.RemoveObstacle(origin, size));

        for (int y = 2; y < 5; y++)
            for (int x = 2; x < 4; x++)
            {
                Assert.False(grid.IsOccupied(x, y));
                Assert.False(grid.IsSolid(x, y));
            }
    }

    [Fact]
    public void CanPlaceRejectsOutOfBoundsSolidTerrainAndOccupiedCells()
    {
        var (_, grid) = CreateFixture(8, 6);

        // Livre
        Assert.True(grid.CanPlace(new Point(3, 3), new Point(1, 1)));

        // Terreno base sólido em (1, 1)
        Assert.False(grid.CanPlace(new Point(1, 1), new Point(1, 1)));

        // Parcialmente cobrindo terreno sólido
        Assert.False(grid.CanPlace(new Point(0, 0), new Point(2, 2)));

        // Célula dinamicamente ocupada
        grid.AddObstacle(3, 3);
        Assert.False(grid.CanPlace(new Point(3, 3), new Point(1, 1)));

        // Fora dos limites
        Assert.False(grid.CanPlace(new Point(-1, 0), new Point(1, 1)));
        Assert.False(grid.CanPlace(new Point(7, 5), new Point(2, 2)));
        Assert.False(grid.CanPlace(new Point(0, 0), new Point(0, 1)));
    }

    [Fact]
    public void IntegratesWithTileCollisionMoveAndIsBlocked()
    {
        var (_, grid) = CreateFixture(8, 6);

        // Jogador em (32, 32), tamanho 16x16 (ocupa célula 2, 2).
        // Célula (3, 2) está em X=48, Y=32.
        var playerPos = new Vector2(32, 32);
        var playerSize = new Vector2(16, 16);

        Assert.False(TileCollision.IsBlocked(grid, playerPos, playerSize));

        // Mover para a direita sem obstáculo
        Vector2 moved = TileCollision.Move(grid, playerPos, playerSize, new Vector2(16, 0));
        Assert.Equal(new Vector2(48, 32), moved);

        // Adiciona obstáculo dinâmico na célula (3, 2)
        grid.AddObstacle(3, 2);

        // Agora colisão reporta bloqueado ao tentar entrar em (48, 32)
        Assert.True(TileCollision.IsBlocked(grid, new Vector2(48, 32), playerSize));

        // Tentar mover em direção ao obstáculo para na borda (X=32)
        Vector2 blocked = TileCollision.Move(grid, playerPos, playerSize, new Vector2(16, 0));
        Assert.Equal(new Vector2(32, 32), blocked);

        // Remove o obstáculo dinâmico
        grid.RemoveObstacle(3, 2);

        // Agora o movimento livre é restaurado
        Vector2 unblocked = TileCollision.Move(grid, playerPos, playerSize, new Vector2(16, 0));
        Assert.Equal(new Vector2(48, 32), unblocked);
    }

    [Fact]
    public void ClearDynamicObstaclesRestoresOriginalState()
    {
        var (_, grid) = CreateFixture(8, 6);

        grid.AddObstacle(2, 2);
        grid.AddObstacle(3, 3);
        grid.AddObstacle(4, 4);

        Assert.True(grid.IsOccupied(2, 2));
        Assert.True(grid.IsOccupied(3, 3));
        Assert.True(grid.IsOccupied(4, 4));

        grid.ClearDynamicObstacles();

        Assert.False(grid.IsOccupied(2, 2));
        Assert.False(grid.IsOccupied(3, 3));
        Assert.False(grid.IsOccupied(4, 4));
        Assert.True(grid.IsSolid(1, 1)); // Terreno base permanece
    }
}
