using System.Text.Json;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

// Os mapas são dados imutáveis; texturas pertencem ao Game.Content e são emprestadas a todas as cenas.
internal sealed class MapAssets
{
    private readonly Dictionary<string, Vector2> _spawns;
    public string Id { get; }
    public string SourcePath { get; }
    public TileMap Map { get; }
    public TileMapRenderer Renderer { get; }
    public IReadOnlyList<Transition> Transitions { get; }
    public IReadOnlyList<NpcDefinition> Npcs { get; }
    public IReadOnlyList<PropPlacement> Props { get; }
    public IReadOnlyDictionary<string, Vector2> Spawns => _spawns;

    private MapAssets(string id, string sourcePath, TileMap map, TileMapRenderer renderer,
        Dictionary<string, Vector2> spawns, Transition[] transitions, NpcDefinition[] npcs, PropPlacement[] props)
    {
        Id = id;
        SourcePath = sourcePath;
        Map = map;
        Renderer = renderer;
        _spawns = spawns;
        Transitions = Array.AsReadOnly(transitions);
        Npcs = Array.AsReadOnly(npcs);
        Props = Array.AsReadOnly(props);
    }

    public Vector2 GetSpawn(string name) => _spawns.TryGetValue(name, out Vector2 position) ? position
        : throw new InvalidDataException($"Mapa '{SourcePath}': spawn '{name}' não definido.");

    public static MapAssets Load(ContentManager content, string relativePath, int expectedTileSize, Vector2 playerSize,
        PropAssets propAssets)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Data", relativePath);
        try
        {
            TileMap map = TiledMapReader.Load(path);
            if (map.TileSize != new Point(expectedTileSize))
                throw new InvalidDataException("O tile do mapa não corresponde ao tileSize configurado.");
            var textures = new Texture2D[map.TileSets.Count];
            for (int i = 0; i < textures.Length; i++)
                textures[i] = content.Load<Texture2D>(RequiredText(map.TileSets[i].Properties, "contentAsset"));
            var spawns = new Dictionary<string, Vector2>(StringComparer.Ordinal);
            var transitions = new List<Transition>();
            var npcs = new List<NpcDefinition>();
            var props = new List<PropPlacement>();
            for (int i = 0; i < map.Objects.Count; i++)
            {
                MapObject item = map.Objects[i];
                if (!item.Visible) continue;
                if (item.Type == "spawn")
                {
                    if (!item.IsPoint || string.IsNullOrWhiteSpace(item.Name) || !spawns.TryAdd(item.Name, item.Position))
                        throw new InvalidDataException($"Spawn inválido ou repetido: '{item.Name}'.");
                    if (TileCollision.IsBlocked(map, item.Position, playerSize))
                        throw new InvalidDataException($"Spawn '{item.Name}' obstruído ou fora do mapa.");
                }
                else if (item.Type == "transition")
                {
                    if (item.IsPoint || item.Position.X < 0 || item.Position.Y < 0
                        || (double)item.Position.X + item.Size.X > map.PixelSize.X
                        || (double)item.Position.Y + item.Size.Y > map.PixelSize.Y)
                        throw new InvalidDataException($"Gatilho '{item.Name}' deve ser retângulo dentro do mapa.");
                    transitions.Add(new Transition(item, RequiredText(item.Properties, "targetMap"), RequiredText(item.Properties, "targetSpawn")));
                }
                else if (item.Type == "npc")
                {
                    string id = RequiredText(item.Properties, "entityId");
                    float distance = RequiredNumber(item.Properties, "patrolDistance");
                    float speed = RequiredNumber(item.Properties, "patrolSpeed");
                    if (!item.IsPoint || distance < 0 || speed <= 0
                        || !IsTileAligned(item.Position.X, expectedTileSize)
                        || !IsTileAligned(item.Position.Y, expectedTileSize)
                        || !IsTileAligned(distance, expectedTileSize)
                        || TileCollision.IsBlocked(map, item.Position, new Vector2(playerSize.X + distance, playerSize.Y)))
                        throw new InvalidDataException($"NPC '{id}' precisa de ponto alinhado à grade, corredor de patrulha livre, distância não negativa múltipla do tile e velocidade positiva.");
                    npcs.Add(new NpcDefinition(id, item.Position, distance, speed, RequiredText(item.Properties, "responseText"),
                        RequiredText(item.Properties, "dialogueId")));
                }
                else if (item.Type == "prop")
                {
                    string id = RequiredText(item.Properties, "entityId");
                    string propId = RequiredText(item.Properties, "propId");
                    PropAssets.PropDefinition definition = propAssets.Get(propId);
                    if (item.IsPoint || item.Size != definition.FootprintSize)
                        throw new InvalidDataException($"Prop '{id}' deve ser retângulo com o footprint de '{propId}'.");
                    if (item.Position.X % expectedTileSize != 0 || item.Position.Y % expectedTileSize != 0)
                        throw new InvalidDataException($"Prop '{id}' deve estar alinhado à grade de tiles.");
                    int left = (int)(item.Position.X / expectedTileSize);
                    int top = (int)(item.Position.Y / expectedTileSize);
                    int right = (int)((item.Position.X + item.Size.X) / expectedTileSize);
                    int bottom = (int)((item.Position.Y + item.Size.Y) / expectedTileSize);
                    if (left < 0 || top < 0 || right > map.Width || bottom > map.Height)
                        throw new InvalidDataException($"Footprint do prop '{id}' está fora do mapa.");
                    for (int row = top; row < bottom; row++)
                        for (int column = left; column < right; column++)
                            if (!map.IsSolid(column, row))
                                throw new InvalidDataException($"Footprint do prop '{id}' precisa ser sólido.");
                    Vector2 visual = item.Position + definition.VisualOffset;
                    if (visual.X < 0 || visual.Y < 0
                        || (double)visual.X + definition.Size.X > map.PixelSize.X
                        || (double)visual.Y + definition.Size.Y > map.PixelSize.Y)
                        throw new InvalidDataException($"Área visual do prop '{id}' está fora do mapa.");
                    props.Add(new PropPlacement(id, item.Position, definition));
                }
            }
            foreach ((string name, Vector2 position) in spawns)
                foreach (Transition transition in transitions)
                    if (transition.Region.Intersects(position, playerSize))
                        throw new InvalidDataException($"Spawn '{name}' sobrepõe o gatilho '{transition.Region.Name}'.");
            return new MapAssets(RequiredText(map.Properties, "mapId"), path, map,
                new TileMapRenderer(map, textures), spawns, transitions.ToArray(), npcs.ToArray(), props.ToArray());
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException or ContentLoadException)
        {
            throw new InvalidDataException($"Falha ao carregar a área '{path}': {exception.Message}", exception);
        }
    }

    public static void ValidateLinks(MapAssets[] maps, string initialSpawn)
    {
        var byId = new Dictionary<string, MapAssets>(StringComparer.Ordinal);
        var entityIds = new HashSet<string>(StringComparer.Ordinal) { "player" };
        foreach (MapAssets map in maps)
        {
            if (!byId.TryAdd(map.Id, map)) throw new InvalidDataException($"mapId repetido: '{map.Id}'.");
            _ = map.GetSpawn(initialSpawn);
            foreach (NpcDefinition npc in map.Npcs)
                if (!entityIds.Add(npc.Id)) throw new InvalidDataException($"Mapa '{map.SourcePath}': entityId repetido ou reservado: '{npc.Id}'.");
            foreach (PropPlacement prop in map.Props)
                if (!entityIds.Add(prop.Id)) throw new InvalidDataException($"Mapa '{map.SourcePath}': entityId repetido ou reservado: '{prop.Id}'.");
        }
        foreach (MapAssets map in maps)
            foreach (Transition transition in map.Transitions)
            {
                if (!byId.TryGetValue(transition.TargetMap, out MapAssets? target))
                    throw new InvalidDataException($"Mapa '{map.SourcePath}': destino '{transition.TargetMap}' não registrado.");
                _ = target.GetSpawn(transition.TargetSpawn);
            }
    }

    private static string RequiredText(IReadOnlyDictionary<string, JsonElement> properties, string name)
    {
        if (!properties.TryGetValue(name, out JsonElement value) || value.ValueKind != JsonValueKind.String
            || string.IsNullOrWhiteSpace(value.GetString()))
            throw new InvalidDataException($"Propriedade string obrigatória ausente/inválida: '{name}'.");
        return value.GetString()!;
    }

    private static float RequiredNumber(IReadOnlyDictionary<string, JsonElement> properties, string name)
    {
        if (!properties.TryGetValue(name, out JsonElement value) || value.ValueKind != JsonValueKind.Number
            || !value.TryGetSingle(out float number) || !float.IsFinite(number))
            throw new InvalidDataException($"Propriedade numérica finita obrigatória: '{name}'.");
        return number;
    }

    private static bool IsTileAligned(float value, int tileSize) =>
        value == MathF.Floor(value / tileSize) * tileSize;

    internal readonly record struct Transition(MapObject Region, string TargetMap, string TargetSpawn);
    internal sealed record NpcDefinition(string Id, Vector2 Position, float PatrolDistance, float PatrolSpeed, string ResponseText, string DialogueId);
    internal sealed record PropPlacement(string Id, Vector2 Position, PropAssets.PropDefinition Definition);
}
