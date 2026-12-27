using System.Text.Json;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.World;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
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
    private readonly TileLayer _terrain;
    private readonly HashSet<uint> _dustTerrain = [];

    public bool SupportsFootstep(Vector2 position)
    {
        int x = (int)position.X / Map.TileSize.X;
        int y = (int)position.Y / Map.TileSize.Y;
        return (uint)x < (uint)Map.Width && (uint)y < (uint)Map.Height && _dustTerrain.Contains(_terrain.GetTile(x, y));
    }
    public string Id => _definition.Id;
    public string SourcePath => _definition.SourcePath;
    public TileMap Map { get; }
    private readonly TileMapRenderer[] _renderers;
    public TileMapRenderer Renderer => _renderers[0];
    public TileMapRenderer RendererForSeason(int season) => _renderers.Length == 1 ? Renderer : _renderers[season];

    internal static string? SeasonalAsset(string baseAsset, int season) => season > 0 && baseAsset is
        "Tilesheets/Terrain" or "Tilesheets/FarmTerrain" or "Sprites/Objects/FarmProps" or "Tilesheets/EcologyTerrain" ? baseAsset + "Season" + season : null;
    public IReadOnlyList<Transition> Transitions => _definition.Transitions;
    public IReadOnlyList<NpcDefinition> Npcs => _definition.Npcs;
    public IReadOnlyList<PropPlacement> Props => _definition.Props;
    public IReadOnlyList<DepthElement> DepthElements => _definition.DepthElements;
    public IReadOnlyDictionary<string, Vector2> Spawns => _definition.Spawns;
    public AreaClimate Climate => _definition.Climate;
    public Light2D[] Lights => _definition.Lights;
    public Vector2? SleepPoint => _definition.SleepPoint;
    public TrainingDummyPlacement? TrainingDummy => _definition.TrainingDummy;

    private MapAssets(Definition definition, TileMap map, TileMapRenderer[] renderers)
    {
        _definition = definition;
        Map = map;
        _renderers = renderers;
        _terrain = TerrainSemantics.RequireTerrainLayer(map);
        if (definition.Climate == AreaClimate.Outdoor)
        {
            var seen = new HashSet<uint>();
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                    if (seen.Add(_terrain.GetTile(x, y))
                        && TerrainSemantics.GetCell(map, x, y).Id is "grass" or "dirt" or "dirtPath")
                        _dustTerrain.Add(_terrain.GetTile(x, y));
        }
    }

    public Vector2 GetSpawn(string name) => _definition.GetSpawn(name);

    /// <summary>Definição interpretada sem dependência de texturas, usada pela validação de save.</summary>
    internal Definition Data => _definition;

    /// <summary>Objeto autorado cujo footprint contém a célula, se houver.</summary>
    public PropPlacement? FindPropAt(Point tilePosition) => _definition.FindPropAt(tilePosition);

    public static MapAssets Load(ContentManager content, string relativePath, int expectedTileSize, Vector2 playerSize,
        PropAssets propAssets)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", relativePath);
        try
        {
            TileMap map = TiledMapReader.Load(path);
            if (map.TileSize != new Point(expectedTileSize))
                throw new InvalidDataException("O tile do mapa não corresponde ao tileSize configurado.");
            var textures = new Texture2D[map.TileSets.Count];
            for (int i = 0; i < textures.Length; i++)
                textures[i] = content.Load<Texture2D>(RequiredText(map.TileSets[i].Properties, "contentAsset"));
            Definition definition = Definition.Read(map, path, expectedTileSize, playerSize, propAssets.Get, requireClimate: true);
            var renderers = new TileMapRenderer[definition.Climate == AreaClimate.Outdoor ? 4 : 1];
            renderers[0] = new TileMapRenderer(map, textures);
            for (int season = 1; season < renderers.Length; season++)
            {
                var variants = (Texture2D[])textures.Clone();
                for (int i = 0; i < variants.Length; i++)
                    if (SeasonalAsset(RequiredText(map.TileSets[i].Properties, "contentAsset"), season) is string variant)
                        variants[i] = content.Load<Texture2D>(variant);
                renderers[season] = new TileMapRenderer(map, variants);
            }
            return new MapAssets(definition, map, renderers);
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
        public string? ContentRevision { get; }
        public string SourcePath { get; }
        public TileMap Map { get; }
        public IReadOnlyDictionary<string, Vector2> Spawns => _spawns;
        public IReadOnlyList<Transition> Transitions { get; }
        public IReadOnlyList<NpcDefinition> Npcs { get; }
        public IReadOnlyList<PropPlacement> Props { get; }

        /// <summary>Camadas originais com depthMode=feet, cada uma tratada como uma unidade visual.</summary>
        public IReadOnlyList<DepthElement> DepthElements { get; }
        public AreaClimate Climate { get; }
        public Light2D[] Lights { get; }
        public Vector2? ForecastPoint { get; }
        public Vector2? SleepPoint { get; }
        public TrainingDummyPlacement? TrainingDummy { get; }
        public IReadOnlyList<ForageZoneDefinition> ForageZones { get; }
        public IReadOnlyList<ForageBushDefinition> ForageBushes { get; }
        public IReadOnlyList<ForageTreeDefinition> ForageTrees { get; }

        private Definition(string id, string? contentRevision, string sourcePath, TileMap map, Dictionary<string, Vector2> spawns,
            Transition[] transitions, NpcDefinition[] npcs, PropPlacement[] props, DepthElement[] depthElements,
            Vector2? sleepPoint, TrainingDummyPlacement? trainingDummy, int tileSize,
            AreaClimate climate, Light2D[] lights, Vector2? forecastPoint,
            ForageZoneDefinition[] forageZones, ForageBushDefinition[] forageBushes,
            ForageTreeDefinition[] forageTrees)
        {
            Id = id;
            ContentRevision = contentRevision;
            SourcePath = sourcePath;
            Map = map;
            _spawns = spawns;
            _tileSize = tileSize;
            Transitions = Array.AsReadOnly(transitions);
            Npcs = Array.AsReadOnly(npcs);
            Props = Array.AsReadOnly(props);
            DepthElements = Array.AsReadOnly(depthElements);
            Climate = climate;
            Lights = lights;
            ForecastPoint = forecastPoint;
            SleepPoint = sleepPoint;
            TrainingDummy = trainingDummy;
            ForageZones = Array.AsReadOnly(forageZones);
            ForageBushes = Array.AsReadOnly(forageBushes);
            ForageTrees = Array.AsReadOnly(forageTrees);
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
            Func<string, PropAssets.PropDefinition> getProp, bool requireClimate = false)
        {
            ArgumentNullException.ThrowIfNull(map);
            ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
            ArgumentNullException.ThrowIfNull(getProp);
            if (map.TileSize != new Point(expectedTileSize))
                throw new InvalidDataException("O tile do mapa não corresponde ao tileSize configurado.");
            TerrainSemantics.Validate(map, sourcePath);
            DepthElement[] depthElements = ReadDepthElements(map, expectedTileSize, sourcePath);
            var spawns = new Dictionary<string, Vector2>(StringComparer.Ordinal);
            var transitions = new List<Transition>();
            var npcs = new List<NpcDefinition>();
            var props = new List<PropPlacement>();
            var containerIds = new HashSet<string>(StringComparer.Ordinal);
            var shippingBinIds = new HashSet<string>(StringComparer.Ordinal);
            var commerceIds = new HashSet<string>(StringComparer.Ordinal);
            string? classification = requireClimate
                ? RequiredText(map.Properties, "climate") : OptionalText(map.Properties, "climate");
            AreaClimate climate = classification switch
            {
                "outdoor" => AreaClimate.Outdoor,
                "protected" => AreaClimate.Protected,
                null or "indoor" => AreaClimate.Indoor,
                _ => throw new InvalidDataException("climate deve ser outdoor, indoor ou protected."),
            };
            var lights = new List<Light2D>();
            var lightIds = new HashSet<string>(StringComparer.Ordinal);
            var forageZones = new List<ForageZoneDefinition>();
            var forageZoneIds = new HashSet<string>(StringComparer.Ordinal);
            var forageBushes = new List<ForageBushDefinition>();
            var forageTrees = new List<ForageTreeDefinition>();
            Vector2? forecastPoint = null;
            Vector2? sleepPoint = null;
            TrainingDummyPlacement? trainingDummy = null;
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
                    transitions.Add(new Transition(item, RequiredText(item.Properties, "targetMap"),
                        RequiredText(item.Properties, "targetSpawn"),
                        OptionalBool(item.Properties, "requiresInteraction")));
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
                    string? npcCommerceId = OptionalText(item.Properties, "commerceId");
                    if (npcCommerceId is not null && (!FarmingIdentifier.IsValid(npcCommerceId, allowDot: true) || !commerceIds.Add(npcCommerceId)))
                        throw new InvalidDataException($"commerceId inválido ou repetido no NPC '{id}': '{npcCommerceId}'.");
                    npcs.Add(new NpcDefinition(id, item.Position, distance, speed, RequiredText(item.Properties, "responseText"),
                        RequiredText(item.Properties, "dialogueId"), npcCommerceId));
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
                    string? containerId = OptionalText(item.Properties, "containerId");
                    string? shippingBinId = OptionalText(item.Properties, "shippingBinId");
                    if (containerId is not null && shippingBinId is not null)
                        throw new InvalidDataException(
                            $"O prop '{id}' não pode declarar containerId e shippingBinId ao mesmo tempo.");
                    if (containerId is not null && !containerIds.Add(containerId))
                        throw new InvalidDataException($"containerId repetido: '{containerId}'.");
                    if (shippingBinId is not null && !shippingBinIds.Add(shippingBinId))
                        throw new InvalidDataException($"shippingBinId repetido: '{shippingBinId}'.");
                    string? commerceId = OptionalText(item.Properties, "commerceId");
                    if (commerceId is not null && (!FarmingIdentifier.IsValid(commerceId, allowDot: true) || !commerceIds.Add(commerceId)))
                        throw new InvalidDataException($"commerceId inválido ou repetido no prop '{id}': '{commerceId}'.");
                    props.Add(new PropPlacement(id, item.Position, definition,
                        OptionalText(item.Properties, "checkDialogueId"), containerId, shippingBinId, commerceId));
                }
                else if (item.Type is "light" or "weatherForecast")
                {
                    if (!item.IsPoint || item.Position.X < 0 || item.Position.Y < 0
                        || item.Position.X >= map.PixelSize.X || item.Position.Y >= map.PixelSize.Y)
                        throw new InvalidDataException($"Ponto atmosférico fora do mapa: '{item.Name}'.");
                    if (item.Type == "weatherForecast")
                    {
                        if (forecastPoint.HasValue || climate != AreaClimate.Indoor)
                            throw new InvalidDataException("A previsão exige um ponto único no interior.");
                        forecastPoint = item.Position;
                        continue;
                    }
                    string rgb = RequiredText(item.Properties, "rgb");
                    if (string.IsNullOrWhiteSpace(item.Name) || !lightIds.Add(item.Name) || rgb.Length != 6
                        || !int.TryParse(rgb, System.Globalization.NumberStyles.HexNumber, null, out int color))
                        throw new InvalidDataException($"ID ou cor de luz inválido: '{item.Name}'.");
                    var light = new Light2D(item.Position, RequiredNumber(item.Properties, "radius"),
                        new Color((color >> 16) & 255, (color >> 8) & 255, color & 255),
                        RequiredNumber(item.Properties, "intensity"));
                    if (!light.IsValid || lights.Count == Light2D.MaximumPerFrame)
                        throw new InvalidDataException($"Limite ou parâmetros de luz inválidos: '{item.Name}'.");
                    lights.Add(light);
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
                else if (item.Type == "trainingDummy")
                {
                    string id = RequiredText(item.Properties, "entityId");
                    if (trainingDummy is not null || item.IsPoint
                        || !IsTileAligned(item.Position.X, expectedTileSize)
                        || !IsTileAligned(item.Position.Y, expectedTileSize)
                        || !IsTileAligned(item.Size.X, expectedTileSize)
                        || !IsTileAligned(item.Size.Y, expectedTileSize))
                        throw new InvalidDataException(
                            $"Boneco de treino '{id}' deve ser único, retangular e alinhado à grade.");
                    if (item.Position.X < 0 || item.Position.Y < 0
                        || (double)item.Position.X + item.Size.X > map.PixelSize.X
                        || (double)item.Position.Y + item.Size.Y > map.PixelSize.Y)
                        throw new InvalidDataException($"Boneco de treino '{id}' está fora do mapa.");
                    if (TileCollision.IsBlocked(map, item.Position, item.Size))
                        throw new InvalidDataException(
                            $"Boneco de treino '{id}' deve ocupar uma área transitável e não pode criar colisão.");
                    trainingDummy = new TrainingDummyPlacement(id, item.Position, item.Size);
                }
                else if (item.Type == "forageZone")
                {
                    if (string.IsNullOrWhiteSpace(item.Name) || !forageZoneIds.Add(item.Name)
                        || item.IsPoint || item.Size.X <= 0 || item.Size.Y <= 0
                        || !IsTileAligned(item.Position.X, expectedTileSize)
                        || !IsTileAligned(item.Position.Y, expectedTileSize)
                        || !IsTileAligned(item.Size.X, expectedTileSize)
                        || !IsTileAligned(item.Size.Y, expectedTileSize))
                        throw new InvalidDataException(
                            "Zona de coleta exige nome único, retângulo alinhado à grade e dimensões positivas.");
                    if (item.Position.X < 0 || item.Position.Y < 0
                        || (double)item.Position.X + item.Size.X > map.PixelSize.X
                        || (double)item.Position.Y + item.Size.Y > map.PixelSize.Y)
                        throw new InvalidDataException($"Zona de coleta '{item.Name}' fora dos limites do mapa.");
                    string zoneKind = RequiredText(item.Properties, "zoneKind");
                    int left = (int)(item.Position.X / expectedTileSize);
                    int top = (int)(item.Position.Y / expectedTileSize);
                    int width = (int)(item.Size.X / expectedTileSize);
                    int height = (int)(item.Size.Y / expectedTileSize);
                    forageZones.Add(new ForageZoneDefinition(item.Name, zoneKind,
                        new Rectangle(left, top, width, height)));
                }
                else if (item.Type is "forageBush" or "forageTree")
                {
                    string entityId = RequiredText(item.Properties, "entityId");
                    string speciesId = RequiredText(item.Properties, "speciesId");
                    if (!item.IsPoint || !IsTileAligned(item.Position.X, expectedTileSize)
                        || !IsTileAligned(item.Position.Y, expectedTileSize))
                        throw new InvalidDataException(
                            $"Fonte ecológica '{entityId}' exige ponto alinhado à grade.");
                    int tileX = (int)(item.Position.X / expectedTileSize);
                    int tileY = (int)(item.Position.Y / expectedTileSize);
                    if (!FarmingIdentifier.IsValid(entityId, allowDot: true)
                        || !FarmingIdentifier.IsValid(speciesId))
                        throw new InvalidDataException($"Identificador de fonte ecológica inválido: '{entityId}'.");
                    if (item.Type == "forageBush")
                    {
                        forageBushes.Add(new ForageBushDefinition(entityId, speciesId, tileX, tileY));
                    }
                    else
                    {
                        int stage = OptionalInt(item.Properties, "stage", 3);
                        if (stage is < 0 or > 6)
                            throw new InvalidDataException($"Estágio inicial inválido em árvore silvestre '{entityId}'.");
                        forageTrees.Add(new ForageTreeDefinition(entityId, speciesId, tileX, tileY, stage));
                    }
                }
                else
                {
                    throw new InvalidDataException(
                        $"Objeto Tiled '{item.Name}' possui tipo desconhecido: '{item.Type}'.");
                }
            }
            if (trainingDummy is TrainingDummyPlacement dummy)
            {
                foreach ((string name, Vector2 position) in spawns)
                    if (Overlaps(dummy.Position, dummy.Size, position, playerSize))
                        throw new InvalidDataException($"Boneco de treino '{dummy.Id}' sobrepõe o spawn '{name}'.");
                foreach (Transition transition in transitions)
                    if (transition.Region.Intersects(dummy.Position, dummy.Size))
                        throw new InvalidDataException(
                            $"Boneco de treino '{dummy.Id}' sobrepõe o gatilho '{transition.Region.Name}'.");
                foreach (PropPlacement prop in props)
                    if (Overlaps(dummy.Position, dummy.Size, prop.Position, prop.Definition.FootprintSize))
                        throw new InvalidDataException($"Boneco de treino '{dummy.Id}' sobrepõe o prop '{prop.Id}'.");
                foreach (NpcDefinition npc in npcs)
                    if (Overlaps(dummy.Position, dummy.Size, npc.Position,
                            new Vector2(playerSize.X + npc.PatrolDistance, playerSize.Y)))
                        throw new InvalidDataException($"Boneco de treino '{dummy.Id}' invade a rota do NPC '{npc.Id}'.");
                if (sleepPoint is Vector2 sleepPosition
                    && Overlaps(dummy.Position, dummy.Size, sleepPosition, playerSize))
                    throw new InvalidDataException($"Boneco de treino '{dummy.Id}' sobrepõe o ponto de sono.");
                Vector2[] approaches =
                [
                    dummy.Position + new Vector2(0, -expectedTileSize),
                    dummy.Position + new Vector2(0, dummy.Size.Y),
                    dummy.Position + new Vector2(-expectedTileSize, 0),
                    dummy.Position + new Vector2(dummy.Size.X, 0),
                ];
                foreach (Vector2 approach in approaches)
                    if (TileCollision.IsBlocked(map, approach, playerSize))
                        throw new InvalidDataException(
                            $"Boneco de treino '{dummy.Id}' precisa de aproximação livre nas quatro direções.");
            }
            foreach ((string name, Vector2 position) in spawns)
                foreach (Transition transition in transitions)
                    if (transition.Region.Intersects(position, playerSize))
                        throw new InvalidDataException($"Spawn '{name}' sobrepõe o gatilho '{transition.Region.Name}'.");
            if (sleepPoint is Vector2 sleep)
                foreach (Transition transition in transitions)
                    if (transition.Region.Intersects(sleep, playerSize))
                        throw new InvalidDataException($"Ponto de sono sobrepõe o gatilho '{transition.Region.Name}'.");
            string? contentRevision = OptionalText(map.Properties, "contentRevision");
            if (contentRevision is not null && (contentRevision.Length > 64 || !contentRevision.All(character =>
                    char.IsAsciiLetterOrDigit(character) || character is '-' or '.' or '_')))
                throw new InvalidDataException("contentRevision deve conter apenas letras ASCII, dígitos, hífen, ponto ou underscore.");
            return new Definition(RequiredText(map.Properties, "mapId"), contentRevision, sourcePath, map, spawns,
                transitions.ToArray(), npcs.ToArray(), props.ToArray(), depthElements, sleepPoint,
                trainingDummy, expectedTileSize, climate, lights.ToArray(), forecastPoint,
                forageZones.ToArray(), forageBushes.ToArray(), forageTrees.ToArray());
        }

        /// <summary>
        /// Interpreta a convenção opcional depthMode=feet: cada camada é uma composição visual
        /// única, ancorada na base da linha mais baixa. A camada de terreno e o primeiro plano
        /// permanente continuam fora dessa lista.
        /// </summary>
        private static DepthElement[] ReadDepthElements(TileMap map, int tileSize, string sourcePath)
        {
            TileLayer terrain = TerrainSemantics.RequireTerrainLayer(map);
            var elements = new List<DepthElement>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < map.Layers.Count; i++)
            {
                TileLayer layer = map.Layers[i];
                if (!layer.IsDepthSorted) continue;
                if (ReferenceEquals(layer, terrain))
                    throw new InvalidDataException(
                        $"Mapa '{sourcePath}': a camada de terreno '{layer.Name}' não pode declarar depthMode=feet.");
                if (!layer.Visible || layer.Opacity == 0) continue;
                if (layer.RenderLayer != RenderLayer.World)
                    throw new InvalidDataException(
                        $"Mapa '{sourcePath}': a camada '{layer.Name}' com depthMode=feet deve usar renderLayer=world.");
                if (!names.Add(layer.Name))
                    throw new InvalidDataException(
                        $"Mapa '{sourcePath}': camada com depthMode=feet repetida: '{layer.Name}'.");

                var cells = new List<DepthCell>();
                int minColumn = int.MaxValue;
                int minRow = int.MaxValue;
                int maxColumn = -1;
                int maxRow = -1;
                for (int row = 0; row < layer.Height; row++)
                    for (int column = 0; column < layer.Width; column++)
                    {
                        if (layer.GetTile(column, row) == 0) continue;
                        cells.Add(new DepthCell(column, row,
                            new Rectangle(column * tileSize, row * tileSize, tileSize, tileSize)));
                        minColumn = Math.Min(minColumn, column);
                        minRow = Math.Min(minRow, row);
                        maxColumn = Math.Max(maxColumn, column);
                        maxRow = Math.Max(maxRow, row);
                    }
                if (cells.Count == 0)
                    throw new InvalidDataException(
                        $"Mapa '{sourcePath}': a camada '{layer.Name}' declara depthMode=feet sem células.");

                var bounds = new Rectangle(minColumn * tileSize, minRow * tileSize,
                    (maxColumn - minColumn + 1) * tileSize, (maxRow - minRow + 1) * tileSize);
                elements.Add(new DepthElement($"depth:{layer.Name}", layer, (maxRow + 1) * tileSize,
                    bounds, cells.ToArray()));
            }
            return elements.ToArray();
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
                if (map.TrainingDummy is TrainingDummyPlacement dummy && !entityIds.Add(dummy.Id))
                    errors.Add(new LinkError(map.SourcePath, "entityId",
                        $"entityId repetido ou reservado: '{dummy.Id}'.",
                        "entityId deve ser globalmente único e diferente de 'player'."));
                foreach (ForageBushDefinition bush in map.ForageBushes)
                    if (!entityIds.Add(bush.EntityId))
                        errors.Add(new LinkError(map.SourcePath, "entityId",
                            $"entityId repetido ou reservado: '{bush.EntityId}'.",
                            "entityId deve ser globalmente único e diferente de 'player'."));
                foreach (ForageTreeDefinition tree in map.ForageTrees)
                    if (!entityIds.Add(tree.EntityId))
                        errors.Add(new LinkError(map.SourcePath, "entityId",
                            $"entityId repetido ou reservado: '{tree.EntityId}'.",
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

            // A validação de alcance usa o grafo público da Engine, sem presumir duas áreas.
            if (errors.Count == 0)
            {
                try
                {
                    var graph = new AreaGraph();
                    foreach (Definition map in maps)
                        graph.Register(new AreaNode(map.Id, [.. map.Spawns.Keys]));
                    foreach (Definition map in maps)
                        foreach (Transition transition in map.Transitions)
                            graph.Connect(map.Id, new AreaLink(transition.Region.Name,
                                transition.TargetMap, transition.TargetSpawn));
                    graph.ValidateReachable(maps[0].Id, initialSpawn);
                }
                catch (Exception exception) when (exception is ArgumentException or InvalidDataException)
                {
                    errors.Add(new LinkError(maps[0].SourcePath, "areaGraph", exception.Message,
                        "as áreas devem formar um grafo alcançável a partir da entrada inicial."));
                }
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

    private static bool OptionalBool(IReadOnlyDictionary<string, JsonElement> properties, string name)
    {
        if (!properties.TryGetValue(name, out JsonElement value)) return false;
        if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new InvalidDataException($"Propriedade booleana opcional inválida: '{name}'.");
        return value.GetBoolean();
    }

    private static int OptionalInt(IReadOnlyDictionary<string, JsonElement> properties, string name, int fallback)
    {
        if (!properties.TryGetValue(name, out JsonElement value)) return fallback;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int number))
            throw new InvalidDataException($"Propriedade inteira opcional inválida: '{name}'.");
        return number;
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

    private static bool Overlaps(Vector2 position, Vector2 size, Vector2 otherPosition, Vector2 otherSize) =>
        position.X < otherPosition.X + otherSize.X && position.X + size.X > otherPosition.X
        && position.Y < otherPosition.Y + otherSize.Y && position.Y + size.Y > otherPosition.Y;

    internal readonly record struct LinkError(string Path, string? Name, string Message, string Requirement);
    internal readonly record struct TrainingDummyPlacement(string Id, Vector2 Position, Vector2 Size);
    internal readonly record struct Transition(MapObject Region, string TargetMap, string TargetSpawn,
        bool RequiresInteraction = false);
    internal sealed record NpcDefinition(string Id, Vector2 Position, float PatrolDistance, float PatrolSpeed, string ResponseText, string DialogueId, string? CommerceId = null);
    internal sealed record PropPlacement(string Id, Vector2 Position, PropAssets.PropDefinition Definition,
        string? DialogueId = null, string? ContainerId = null, string? ShippingBinId = null, string? CommerceId = null);
    internal sealed record ForageZoneDefinition(string Id, string ZoneKind, Rectangle TileBounds);
    internal sealed record ForageBushDefinition(string EntityId, string SpeciesId, int TileX, int TileY);
    internal sealed record ForageTreeDefinition(string EntityId, string SpeciesId, int TileX, int TileY,
        int InitialStage);

    /// <summary>Uma célula da composição, com bounds próprios para culling e ordem interna estável.</summary>
    internal readonly record struct DepthCell(int Column, int Row, Rectangle Bounds);

    /// <summary>
    /// Composição autorada de uma camada condicional. Todas as células compartilham a mesma
    /// âncora, portanto o ator nunca aparece entre partes da mesma copa/parede.
    /// </summary>
    internal sealed class DepthElement
    {
        public string Id { get; }
        public TileLayer Layer { get; }
        public int FeetY { get; }
        public Rectangle VisualBounds { get; }
        public IReadOnlyList<DepthCell> Cells { get; }

        internal DepthElement(string id, TileLayer layer, int feetY, Rectangle visualBounds, DepthCell[] cells)
        {
            Id = id;
            Layer = layer;
            FeetY = feetY;
            VisualBounds = visualBounds;
            Cells = Array.AsReadOnly(cells);
        }

        /// <summary>Culling pela área visual inteira, não apenas pela célula de apoio.</summary>
        public bool IsVisible(Rectangle worldView) => VisualBounds.Intersects(worldView);
    }
}
