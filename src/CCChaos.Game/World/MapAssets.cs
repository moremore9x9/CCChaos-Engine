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
    /// <summary>Spawn usado para acordar após sono ou colapso; exigido no mapa que possui ponto de sono.</summary>
    internal const string WakeSpawnName = "wake";

    private readonly Definition _definition;
    public string Id => _definition.Id;
    public string SourcePath => _definition.SourcePath;
    public TileMap Map { get; }
    public TileMapRenderer Renderer { get; }
    public IReadOnlyList<Transition> Transitions => _definition.Transitions;
    public IReadOnlyList<NpcDefinition> Npcs => _definition.Npcs;
    public IReadOnlyList<PropPlacement> Props => _definition.Props;
    public IReadOnlyDictionary<string, Vector2> Spawns => _definition.Spawns;
    public Vector2? SleepPoint => _definition.SleepPoint;

    private MapAssets(Definition definition, TileMap map, TileMapRenderer renderer)
    {
        _definition = definition;
        Map = map;
        Renderer = renderer;
    }

    public Vector2 GetSpawn(string name) => _definition.GetSpawn(name);

    /// <summary>Definição interpretada sem dependência de texturas, usada pela validação de save.</summary>
    internal Definition Data => _definition;

    /// <summary>Objeto autorado cujo footprint contém a célula, se houver.</summary>
    public PropPlacement? FindPropAt(Point tilePosition) => _definition.FindPropAt(tilePosition);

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

    public static void ValidateLinks(MapAssets[] maps, string initialSpawn, bool requireSleepPoint = false)
    {
        ArgumentNullException.ThrowIfNull(maps);
        var definitions = new Definition[maps.Length];
        for (int i = 0; i < maps.Length; i++) definitions[i] = maps[i]._definition;
        IReadOnlyList<LinkError> errors = Definition.FindLinkErrors(definitions, initialSpawn, requireSleepPoint);
        if (errors.Count > 0)
            throw new InvalidDataException($"Mapa '{errors[0].Path}': {errors[0].Message}");
    }

    /// <summary>Interpreta e valida os objetos visíveis sem exigir texturas ou GraphicsDevice.</summary>
    internal sealed class Definition
    {
        private readonly Dictionary<string, Vector2> _spawns;
        private readonly int _tileSize;

        public string Id { get; }
        public string SourcePath { get; }
        public TileMap Map { get; }
        public IReadOnlyDictionary<string, Vector2> Spawns => _spawns;
        public IReadOnlyList<Transition> Transitions { get; }
        public IReadOnlyList<NpcDefinition> Npcs { get; }
        public IReadOnlyList<PropPlacement> Props { get; }
        public Vector2? SleepPoint { get; }

        private Definition(string id, string sourcePath, TileMap map, Dictionary<string, Vector2> spawns,
            Transition[] transitions, NpcDefinition[] npcs, PropPlacement[] props, Vector2? sleepPoint,
            int tileSize)
        {
            Id = id;
            SourcePath = sourcePath;
            Map = map;
            _spawns = spawns;
            _tileSize = tileSize;
            Transitions = Array.AsReadOnly(transitions);
            Npcs = Array.AsReadOnly(npcs);
            Props = Array.AsReadOnly(props);
            SleepPoint = sleepPoint;
        }

        public Vector2 GetSpawn(string name) => _spawns.TryGetValue(name, out Vector2 position) ? position
            : throw new InvalidDataException($"Mapa '{SourcePath}': spawn '{name}' não definido.");

        /// <summary>Objeto autorado cujo footprint contém a célula; a ação de jogo decide se é interativo.</summary>
        public PropPlacement? FindPropAt(Point tilePosition)
        {
            foreach (PropPlacement prop in Props)
            {
                int left = (int)(prop.Position.X / _tileSize);
                int top = (int)(prop.Position.Y / _tileSize);
                int width = (int)(prop.Definition.FootprintSize.X / _tileSize);
                int height = (int)(prop.Definition.FootprintSize.Y / _tileSize);
                if (tilePosition.X >= left && tilePosition.X < left + width
                    && tilePosition.Y >= top && tilePosition.Y < top + height)
                {
                    return prop;
                }
            }
            return null;
        }

        internal static Definition Read(TileMap map, string sourcePath, int expectedTileSize, Vector2 playerSize,
            Func<string, PropAssets.PropDefinition> getProp)
        {
            ArgumentNullException.ThrowIfNull(map);
            ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
            ArgumentNullException.ThrowIfNull(getProp);
            if (map.TileSize != new Point(expectedTileSize))
                throw new InvalidDataException("O tile do mapa não corresponde ao tileSize configurado.");
            TerrainSemantics.Validate(map, sourcePath);
            var spawns = new Dictionary<string, Vector2>(StringComparer.Ordinal);
            var transitions = new List<Transition>();
            var npcs = new List<NpcDefinition>();
            var props = new List<PropPlacement>();
            Vector2? sleepPoint = null;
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
                    props.Add(new PropPlacement(id, item.Position, definition,
                        OptionalText(item.Properties, "checkDialogueId")));
                }
                else if (item.Type == "sleep")
                {
                    if (sleepPoint.HasValue || !item.IsPoint
                        || !IsTileAligned(item.Position.X, expectedTileSize)
                        || !IsTileAligned(item.Position.Y, expectedTileSize))
                        throw new InvalidDataException("Ponto de sono deve ser único, ser um ponto alinhado à grade e estar visível.");
                    if (TileCollision.IsBlocked(map, item.Position, playerSize))
                        throw new InvalidDataException("Ponto de sono obstruído ou fora do mapa.");
                    sleepPoint = item.Position;
                }
            }
            foreach ((string name, Vector2 position) in spawns)
                foreach (Transition transition in transitions)
                    if (transition.Region.Intersects(position, playerSize))
                        throw new InvalidDataException($"Spawn '{name}' sobrepõe o gatilho '{transition.Region.Name}'.");
            if (sleepPoint is Vector2 sleep)
                foreach (Transition transition in transitions)
                    if (transition.Region.Intersects(sleep, playerSize))
                        throw new InvalidDataException($"Ponto de sono sobrepõe o gatilho '{transition.Region.Name}'.");
            return new Definition(RequiredText(map.Properties, "mapId"), sourcePath, map, spawns,
                transitions.ToArray(), npcs.ToArray(), props.ToArray(), sleepPoint, expectedTileSize);
        }

        internal static IReadOnlyList<LinkError> FindLinkErrors(IReadOnlyList<Definition> maps, string initialSpawn,
            bool requireSleepPoint = false)
        {
            ArgumentNullException.ThrowIfNull(maps);
            ArgumentException.ThrowIfNullOrWhiteSpace(initialSpawn);
            var errors = new List<LinkError>();
            var byId = new Dictionary<string, Definition>(StringComparer.Ordinal);
            var entityIds = new HashSet<string>(StringComparer.Ordinal) { "player" };
            Definition? sleepMap = null;
            foreach (Definition map in maps)
            {
                if (!byId.TryAdd(map.Id, map))
                    errors.Add(new LinkError(map.SourcePath, "mapId", $"mapId repetido: '{map.Id}'.",
                        "mapId deve ser único entre os mapas listados."));
                if (!map.Spawns.ContainsKey(initialSpawn))
                    errors.Add(new LinkError(map.SourcePath, "initialSpawn", $"spawn '{initialSpawn}' não definido.",
                        "initialSpawn deve existir em todos os mapas listados."));
                if (map.SleepPoint.HasValue)
                {
                    if (sleepMap is not null)
                        errors.Add(new LinkError(map.SourcePath, "sleep", $"o mapa '{map.Id}' repete um ponto de sono.",
                            "no máximo um mapa pode declarar ponto de sono."));
                    else
                        sleepMap = map;
                    if (!map.Spawns.TryGetValue(WakeSpawnName, out Vector2 wakeSpawn))
                        errors.Add(new LinkError(map.SourcePath, WakeSpawnName,
                            $"o mapa '{map.Id}' declara ponto de sono sem o spawn '{WakeSpawnName}'.",
                            $"todo mapa com ponto de sono deve definir o spawn '{WakeSpawnName}'."));
                    else if (map.SleepPoint is Vector2 sleepPoint && wakeSpawn != sleepPoint)
                        errors.Add(new LinkError(map.SourcePath, WakeSpawnName,
                            $"o spawn '{WakeSpawnName}' não coincide com o ponto de sono do mapa '{map.Id}'.",
                            "o despertar deve ocorrer no ponto de sono autorado."));
                }
                foreach (NpcDefinition npc in map.Npcs)
                    if (!entityIds.Add(npc.Id))
                        errors.Add(new LinkError(map.SourcePath, "entityId", $"entityId repetido ou reservado: '{npc.Id}'.",
                            "entityId deve ser globalmente único e diferente de 'player'."));
                foreach (PropPlacement prop in map.Props)
                    if (!entityIds.Add(prop.Id))
                        errors.Add(new LinkError(map.SourcePath, "entityId", $"entityId repetido ou reservado: '{prop.Id}'.",
                            "entityId deve ser globalmente único e diferente de 'player'."));
            }
            if (requireSleepPoint && sleepMap is null)
                errors.Add(new LinkError(maps.Count > 0 ? maps[0].SourcePath : "Data",
                    "sleep", "nenhum mapa declara ponto de sono.",
                    "ao menos um mapa deve declarar um ponto de sono e o spawn de despertar."));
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

    private static string? OptionalText(IReadOnlyDictionary<string, JsonElement> properties, string name)
    {
        if (!properties.TryGetValue(name, out JsonElement value)) return null;
        if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
            throw new InvalidDataException($"Propriedade string opcional inválida: '{name}'.");
        return value.GetString();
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
    internal sealed record PropPlacement(string Id, Vector2 Position, PropAssets.PropDefinition Definition,
        string? DialogueId = null);
}
