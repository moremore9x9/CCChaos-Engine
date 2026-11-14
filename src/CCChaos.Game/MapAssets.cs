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
    private readonly Definition _definition;
    public string Id => _definition.Id;
    public string SourcePath => _definition.SourcePath;
    public TileMap Map { get; }
    public TileMapRenderer Renderer { get; }
    public IReadOnlyList<Transition> Transitions => _definition.Transitions;
    public IReadOnlyList<NpcDefinition> Npcs => _definition.Npcs;
    public IReadOnlyList<PropPlacement> Props => _definition.Props;
    public IReadOnlyDictionary<string, Vector2> Spawns => _definition.Spawns;

    private MapAssets(Definition definition, TileMap map, TileMapRenderer renderer)
    {
        _definition = definition;
        Map = map;
        Renderer = renderer;
    }

    public Vector2 GetSpawn(string name) => _definition.GetSpawn(name);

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
            Definition definition = Definition.Read(map, path, expectedTileSize, playerSize, propAssets.Get);
            return new MapAssets(definition, map, new TileMapRenderer(map, textures));
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException or ContentLoadException)
        {
            throw new InvalidDataException($"Falha ao carregar a área '{path}': {exception.Message}", exception);
        }
    }

    public static void ValidateLinks(MapAssets[] maps, string initialSpawn)
    {
        ArgumentNullException.ThrowIfNull(maps);
        var definitions = new Definition[maps.Length];
        for (int i = 0; i < maps.Length; i++) definitions[i] = maps[i]._definition;
        IReadOnlyList<LinkError> errors = Definition.FindLinkErrors(definitions, initialSpawn);
        if (errors.Count > 0)
            throw new InvalidDataException($"Mapa '{errors[0].Path}': {errors[0].Message}");
    }

    /// <summary>Interpreta e valida os objetos visíveis sem exigir texturas ou GraphicsDevice.</summary>
    internal sealed class Definition
    {
        private readonly Dictionary<string, Vector2> _spawns;

        public string Id { get; }
        public string SourcePath { get; }
        public IReadOnlyDictionary<string, Vector2> Spawns => _spawns;
        public IReadOnlyList<Transition> Transitions { get; }
        public IReadOnlyList<NpcDefinition> Npcs { get; }
        public IReadOnlyList<PropPlacement> Props { get; }

        private Definition(string id, string sourcePath, Dictionary<string, Vector2> spawns,
            Transition[] transitions, NpcDefinition[] npcs, PropPlacement[] props)
        {
            Id = id;
            SourcePath = sourcePath;
            _spawns = spawns;
            Transitions = Array.AsReadOnly(transitions);
            Npcs = Array.AsReadOnly(npcs);
            Props = Array.AsReadOnly(props);
        }

        public Vector2 GetSpawn(string name) => _spawns.TryGetValue(name, out Vector2 position) ? position
            : throw new InvalidDataException($"Mapa '{SourcePath}': spawn '{name}' não definido.");

        internal static Definition Read(TileMap map, string sourcePath, int expectedTileSize, Vector2 playerSize,
            Func<string, PropAssets.PropDefinition> getProp)
        {
            ArgumentNullException.ThrowIfNull(map);
            ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
            ArgumentNullException.ThrowIfNull(getProp);
            if (map.TileSize != new Point(expectedTileSize))
                throw new InvalidDataException("O tile do mapa não corresponde ao tileSize configurado.");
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
                    PropAssets.PropDefinition definition = getProp(propId);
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
            return new Definition(RequiredText(map.Properties, "mapId"), sourcePath, spawns,
                transitions.ToArray(), npcs.ToArray(), props.ToArray());
        }

        internal static IReadOnlyList<LinkError> FindLinkErrors(IReadOnlyList<Definition> maps, string initialSpawn)
        {
            ArgumentNullException.ThrowIfNull(maps);
            ArgumentException.ThrowIfNullOrWhiteSpace(initialSpawn);
            var errors = new List<LinkError>();
            var byId = new Dictionary<string, Definition>(StringComparer.Ordinal);
            var entityIds = new HashSet<string>(StringComparer.Ordinal) { "player" };
            foreach (Definition map in maps)
            {
                if (!byId.TryAdd(map.Id, map))
                    errors.Add(new LinkError(map.SourcePath, "mapId", $"mapId repetido: '{map.Id}'.",
                        "mapId deve ser único entre os mapas listados."));
                if (!map.Spawns.ContainsKey(initialSpawn))
                    errors.Add(new LinkError(map.SourcePath, "initialSpawn", $"spawn '{initialSpawn}' não definido.",
                        "initialSpawn deve existir em todos os mapas listados."));
                foreach (NpcDefinition npc in map.Npcs)
                    if (!entityIds.Add(npc.Id))
                        errors.Add(new LinkError(map.SourcePath, "entityId", $"entityId repetido ou reservado: '{npc.Id}'.",
                            "entityId deve ser globalmente único e diferente de 'player'."));
                foreach (PropPlacement prop in map.Props)
                    if (!entityIds.Add(prop.Id))
                        errors.Add(new LinkError(map.SourcePath, "entityId", $"entityId repetido ou reservado: '{prop.Id}'.",
                            "entityId deve ser globalmente único e diferente de 'player'."));
            }
            foreach (Definition map in maps)
                foreach (Transition transition in map.Transitions)
                {
                    if (!byId.TryGetValue(transition.TargetMap, out Definition? target))
                        errors.Add(new LinkError(map.SourcePath, "targetMap", $"destino '{transition.TargetMap}' não registrado.",
                            "targetMap deve identificar um mapa listado em mapFiles."));
                    else if (!target.Spawns.ContainsKey(transition.TargetSpawn))
                        errors.Add(new LinkError(map.SourcePath, "targetSpawn",
                            $"o mapa de destino '{transition.TargetMap}' não define o spawn '{transition.TargetSpawn}'.",
                            "targetSpawn deve existir no mapa de destino."));
                }
            return errors;
        }
    }

    internal static string RequiredText(IReadOnlyDictionary<string, JsonElement> properties, string name)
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

    internal readonly record struct LinkError(string Path, string? Name, string Message, string Requirement);
    internal readonly record struct Transition(MapObject Region, string TargetMap, string TargetSpawn);
    internal sealed record NpcDefinition(string Id, Vector2 Position, float PatrolDistance, float PatrolSpeed, string ResponseText, string DialogueId);
    internal sealed record PropPlacement(string Id, Vector2 Position, PropAssets.PropDefinition Definition);
}
