using CCChaos.Engine.Entities;
using CCChaos.Engine.World;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Targeting;

/// <summary>
/// Representa o tile resolvido e os candidatos encontrados nele.
/// A entidade e o objeto colocado são candidatos independentes; a ação do jogo decide qual é elegível.
/// O resultado não autoriza mutação; a execução deve revalidar as identidades no estado atual.
/// </summary>
public readonly struct TileTarget
{
    /// <summary>Posição do tile no mundo (coordenadas de grade).</summary>
    public Point TilePosition { get; }

    /// <summary>Centro do tile em coordenadas de mundo (pixels).</summary>
    public Vector2 WorldCenter { get; }

    /// <summary>Entidade presente neste tile, se houver (NPC, etc).</summary>
    public Entity? Entity { get; }

    /// <summary>Objeto persistente neste tile, se houver (objeto colocado pelo jogador).</summary>
    public PlacedObjectState? PlacedObject { get; }

    /// <summary>Indica se o tile contém uma entidade ou um objeto colocado.</summary>
    public bool HasInteractable => Entity is not null || PlacedObject is not null;

    /// <summary>Cria um alvo vazio para um tile sem entidades.</summary>
    public TileTarget(Point tilePosition, Vector2 worldCenter, int tileSize)
    {
        TilePosition = tilePosition;
        WorldCenter = worldCenter;
        Entity = null;
        PlacedObject = null;
    }

    /// <summary>Cria um alvo com uma entidade.</summary>
    public TileTarget(Point tilePosition, Vector2 worldCenter, Entity entity)
    {
        TilePosition = tilePosition;
        WorldCenter = worldCenter;
        Entity = entity;
        PlacedObject = null;
    }

    /// <summary>Cria um alvo com um objeto persistence.</summary>
    public TileTarget(Point tilePosition, Vector2 worldCenter, PlacedObjectState placedObject)
    {
        TilePosition = tilePosition;
        WorldCenter = worldCenter;
        Entity = null;
        PlacedObject = placedObject;
    }

    /// <summary>Cria um alvo com os candidatos encontrados, que podem ser independentes ou nulos.</summary>
    public TileTarget(Point tilePosition, Vector2 worldCenter, Entity? entity, PlacedObjectState? placedObject)
    {
        TilePosition = tilePosition;
        WorldCenter = worldCenter;
        Entity = entity;
        PlacedObject = placedObject;
    }

    public override string ToString() => $"TileTarget({TilePosition}, Entity={Entity is not null}, Placed={PlacedObject is not null})";
}