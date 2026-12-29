using System.Buffers.Binary;
using System.Text.Json;
using CCChaos.Engine.Maps;
using CCChaos.Game.Calendar;
using CCChaos.Game.Combat;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Fishing;
using CCChaos.Game.Foraging;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.ContentValidation;

/// <summary>Valida a estrutura e as referências do conteúdo sem criar Game, GraphicsDevice, ContentManager ou fontes.</summary>
internal static class ContentValidator
{
    private static readonly string[] TextureSourceExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".tga", ".dds"];

    public static ContentValidationReport Validate(string contentRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRoot);
        var report = new ContentValidationReport();
        string root = Path.GetFullPath(contentRoot);
        string contentDirectory = Path.Combine(root, "Content");
        string dataDirectory = Path.Combine(contentDirectory, "Data");
        string localizationDirectory = Path.Combine(contentDirectory, "Localization");
        if (!Directory.Exists(contentDirectory))
        {
            report.Error("Content", null, null,
                "O diretório Content não existe.",
                "a raiz de conteúdo deve conter Content/ com os recursos do jogo.");
            return report;
        }

        if (!Directory.Exists(dataDirectory))
        {
            report.Error("Content/Data", null, null,
                "O diretório Content/Data não existe.",
                "a raiz de conteúdo deve conter Content/Data/ com os arquivos autorados.");
            return report;
        }

        _ = ReadJsonFile(report, localizationDirectory, "title-text.json",
            "os dois idiomas do título devem declarar as mesmas chaves e formatos.", TitleText.Read,
            "Content/Localization");
        DemoConfiguration? configuration = ValidateSettings(report, dataDirectory);
        PropReadResult? props = ValidateProps(report, dataDirectory);
        PlayerReadResult? player = ValidatePlayerAnimation(report, dataDirectory);
        HashSet<string>? dialogueIds = ValidateDialogue(report, localizationDirectory);
        FarmingReadResult? farming = ValidateFarming(report, dataDirectory, localizationDirectory);
        ResourceCatalog? resources = ReadJsonFile(report, dataDirectory, "resources.json",
            "os tipos e recursos devem ter IDs estáveis, hits, camada visual e footprint válidos.",
            ResourceCatalog.ReadDocument);
        EnemyCatalog? enemies = ReadJsonFile(report, dataDirectory, "enemies.json",
            "as espécies e spawns devem ter IDs estáveis, parâmetros finitos, hurtbox e terreno compatíveis.",
            EnemyCatalog.ReadDocument);
        NpcScheduleCatalog? schedules = ReadJsonFile(report, dataDirectory, "schedules.json",
            "cada NPC autorado deve ter um default e as partidas devem avançar em blocos de 10 minutos entre 06:00 e 26:00.",
            NpcScheduleCatalog.ReadDocument);
        List<MapDocument> maps = configuration is null ? [] : ValidateMaps(report, contentDirectory, configuration);
        ValidateAssetReferences(report, root, props, player, maps, farming);
        ValidateWeatherAudio(report, contentDirectory);

        if (configuration is not null && props is not null && player is not null)
            ValidateMapSemantics(report, maps, configuration, props.Definitions, player.FrameSize, dialogueIds,
                farming, schedules, resources, enemies);
        return report;
    }

    private static DemoConfiguration? ValidateSettings(ContentValidationReport report, string dataDirectory) =>
        ReadJsonFile(report, dataDirectory, "settings.json",
            "a configuração deve conter janela, rendering, mapas, bindings, textos e áudio válidos.",
            DemoConfiguration.Read);

    private static PropReadResult? ValidateProps(ContentValidationReport report, string dataDirectory) =>
        ReadJsonFile(report, dataDirectory, "props.json",
            "as definições devem ter dimensões positivas, footprint contido na área visual e recortes não negativos.",
            stream =>
            {
                PropAssets.Definition definition = PropAssets.ReadDocument(stream);
                Dictionary<string, PropAssets.PropDefinition> definitions =
                    PropAssets.BuildDefinitions(definition, textureSize: null);
                return new PropReadResult(definition, definitions);
            });

    private static PlayerReadResult? ValidatePlayerAnimation(ContentValidationReport report, string dataDirectory) =>
        ReadJsonFile(report, dataDirectory, "player-animation.json",
            "os quadros, a duração e os clipes obrigatórios devem respeitar o contrato da animação.",
            stream =>
            {
                PlayerAssets.Definition definition = PlayerAssets.ReadDocument(stream);
                _ = PlayerAssets.BuildClips(definition, frameCount: null);
                return new PlayerReadResult(definition, new Point(definition.FrameWidth, definition.FrameHeight));
            });

    private static HashSet<string>? ValidateDialogue(ContentValidationReport report, string dataDirectory) =>
        ReadJsonFile(report, dataDirectory, "dialogue.json",
            "cada diálogo deve ter id único, falante e ao menos uma fala.",
            stream =>
            {
                DialogueCatalog.Document document = DialogueCatalog.ReadDocument(stream);
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (DialogueCatalog.Definition definition in document.Dialogues)
                {
                    DialogueCatalog.ValidateShape(definition);
                    if (!ids.Add(definition.Id))
                        throw new JsonException($"ID de diálogo repetido: '{definition.Id}'.");
                }
                return ids;
            }, "Content/Localization");

    private static FarmingReadResult? ValidateFarming(ContentValidationReport report, string dataDirectory,
        string localizationDirectory)
    {
        ItemCatalog? items = ReadJsonFile(report, dataDirectory, "items.json",
            "os itens devem ter IDs únicos, categoria, stack e frame do atlas válidos.",
            ItemCatalog.ReadDocument);
        CropCatalog? crops = ReadJsonFile(report, dataDirectory, "crops.json",
            "os cultivos devem ter fases positivas, frames do atlas e referências de itens válidas.",
            CropCatalog.ReadDocument);
        FarmlandCatalog? farmland = ReadJsonFile(report, dataDirectory, "farmland.json",
            "o farmland deve ter regiões não sobrepostas, dentro dos limites e com um comprimento de dia positivo.",
            FarmlandCatalog.ReadDocument);
        _ = ReadJsonFile(report, localizationDirectory, "farming-messages.json",
            "as mensagens devem ser não vazias e ter placeholders compatíveis com a ação.",
            FarmingMessages.ReadDocument, "Content/Localization");
        EconomyPricing? economy = ReadJsonFile(report, dataDirectory, "economy.json",
            "cada item do catálogo deve ter preço base positivo e percentuais entre 1 e 1000.",
            EconomyPricing.ReadDocument);
        CommerceDocument? commerce = ReadJsonFile(report, dataDirectory, "commerce.json",
            "o catálogo comercial deve declarar lojas/compradores/itinerante com agenda, estoque e itens reais.",
            CommerceCatalog.ReadDocument);
        // fishing.json é aditivo: fixtures legadas anteriores à Fase 30 não o possuem e continuam válidas.
        FishingCatalog? fishing = null;
        if (File.Exists(Path.Combine(dataDirectory, "fishing.json")))
        {
            fishing = ReadJsonFile(report, dataDirectory, "fishing.json",
                "o catálogo de pesca deve declarar regras finitas, regiões ancoradas, equipamento e espécies com itens reais.",
                FishingCatalog.ReadDocument);
            if (fishing is not null && items is not null)
            {
                foreach (FishingContentError error in FishingContentValidator.Validate(fishing, items))
                    report.Error(error.Path, null, error.Name, error.Message, error.Requirement);
            }
        }

        // foraging.json é aditivo: fixtures legadas sem o arquivo continuam válidas.
        ForagingCatalog? foraging = null;
        if (File.Exists(Path.Combine(dataDirectory, "foraging.json")))
        {
            foraging = ReadJsonFile(report, dataDirectory, "foraging.json",
                "o catálogo de coleta deve declarar itens, mapas, zonas, pools, arbustos, árvores, musgo e evento com referências reais.",
                ForagingCatalog.ReadDocument);
        }

        CommerceCatalog? catalog = null;
        if (items is not null && economy is not null)
        {
            foreach (EconomyContentError error in EconomyContentValidator.Validate(economy, items))
                report.Error(error.Path, null, error.Name, error.Message, error.Requirement);
            if (commerce is not null)
            {
                List<EconomyContentError> commerceErrors =
                    CommerceCatalog.ValidateDocument(commerce, items, economy);
                foreach (EconomyContentError error in commerceErrors)
                    report.Error(error.Path, null, error.Name, error.Message, error.Requirement);
                if (commerceErrors.Count == 0)
                    catalog = CommerceCatalog.Create(commerce, items, economy);
            }
        }

        if (items is not null && crops is not null && farmland is not null)
        {
            foreach (FarmingContentError error in FarmingContentValidator.Validate(items, crops, farmland))
                report.Error(error.Path, null, error.Name, error.Message, error.Requirement);
            return new FarmingReadResult(items, crops, farmland, catalog, fishing, foraging);
        }
        return null;
    }

    private static T? ReadJsonFile<T>(ContentValidationReport report, string dataDirectory, string fileName,
        string requirement, Func<Stream, T> read, string displayDirectory = "Content/Data") where T : class
    {
        string relative = $"{displayDirectory}/{fileName}";
        string path = Path.Combine(dataDirectory, fileName);
        if (!File.Exists(path))
        {
            report.Error(relative, null, null, "Arquivo obrigatório ausente.",
                $"o runtime carrega '{fileName}' na inicialização.");
            return null;
        }

        try
        {
            using FileStream stream = File.OpenRead(path);
            return read(stream);
        }
        catch (JsonException exception)
        {
            report.Error(relative, JsonLocation(exception), null,
                $"Conteúdo JSON inválido: {CleanJsonMessage(exception)}", requirement);
            return null;
        }
        catch (InvalidDataException exception) when (FindInner<JsonException>(exception) is JsonException json)
        {
            report.Error(relative, JsonLocation(json), null, exception.Message, requirement);
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            report.Error(relative, null, null, "Não foi possível ler o arquivo.",
                "o arquivo deve existir e ser legível.");
            return null;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or FormatException)
        {
            report.Error(relative, null, null, exception.Message, requirement);
            return null;
        }
    }

    private static List<MapDocument> ValidateMaps(ContentValidationReport report, string contentDirectory,
        DemoConfiguration configuration)
    {
        var maps = new List<MapDocument>();
        for (int index = 0; index < configuration.MapFiles.Length; index++)
        {
            string mapFile = configuration.MapFiles[index];
            string display = $"Content/{mapFile.Replace('\\', '/')}";
            string name = $"mapFiles[{index}]";
            if (!TryResolvePath(contentDirectory, mapFile, out string fullPath))
            {
                report.Error(display, null, name,
                    "O caminho do mapa é inválido, absoluto ou escapa do diretório Content.",
                    "o caminho deve ser relativo e permanecer dentro de Content/.");
                continue;
            }
            if (!File.Exists(fullPath))
            {
                report.Error(display, null, name,
                    "O mapa listado em settings.json não existe.",
                    "o arquivo deve existir em Content/.");
                continue;
            }

            try
            {
                using FileStream stream = File.OpenRead(fullPath);
                TileMap map = TiledMapReader.Read(stream, display);
                bool tileSizeValid = map.TileSize == new Point(configuration.TileSize);
                if (!tileSizeValid)
                    report.Error(display, null, "tileSize",
                        "O tile do mapa não corresponde ao tileSize configurado.",
                        "tilewidth/tileheight devem ser iguais a tileSize em settings.json.");
                maps.Add(new MapDocument(display, map, tileSizeValid));
            }
            catch (InvalidDataException exception)
            {
                string message = CleanMapMessage(exception, display);
                if (FindInner<JsonException>(exception) is not null)
                    message = $"Conteúdo JSON inválido: {message}";
                report.Error(display, JsonLocation(exception), null, message,
                    "o mapa deve usar o subset Tiled suportado.");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                report.Error(display, null, null, "Não foi possível ler o mapa.",
                    "o arquivo deve existir e ser legível.");
            }
        }
        return maps;
    }

    private static void ValidateWeatherAudio(ContentValidationReport report, string contentDirectory)
    {
        foreach (string name in new[] { "Ambience/Rain", "Ambience/Wind" })
        {
            string relative = Path.Combine(contentDirectory, "Audio", name);
            if (!File.Exists(relative + ".wav") && !File.Exists(relative + ".xnb"))
                report.Error("Content/Content.mgcb", null, name, $"O áudio '{name}' está ausente.",
                    "gere a ambiência original e compile com MGCB.");
        }
    }

    private static void ValidateAssetReferences(ContentValidationReport report, string contentRoot,
        PropReadResult? props, PlayerReadResult? player, List<MapDocument> maps, FarmingReadResult? farming)
    {
        var references = new List<AssetReference>();
        if (props is not null)
            references.Add(new AssetReference("Content/Data/props.json", "textureAsset", props.Definition.TextureAsset,
                AssetUsage.PropTexture, null));
        if (player is not null)
            references.Add(new AssetReference("Content/Data/player-animation.json", "textureAsset", player.Definition.TextureAsset,
                AssetUsage.PlayerTexture, null));
        if (farming is not null)
        {
            references.Add(new AssetReference("Content/Data/items.json", "textureAsset", farming.Items.TextureAsset,
                AssetUsage.FarmingAtlas, null));
            if (farming.Items.IconTextureAsset is string iconAsset)
                references.Add(new AssetReference("Content/Data/items.json", "iconTextureAsset", iconAsset,
                    AssetUsage.FarmingIconAtlas, null));
            if (farming.Items.Items.Any(item => item.IconTextureAsset == FishingIconAtlas.TextureAsset))
                references.Add(new AssetReference("Content/Data/items.json", "iconTextureAsset",
                    FishingIconAtlas.TextureAsset, AssetUsage.FishingIconAtlas, null));
            if (farming.Items.Items.Any(item => item.IconTextureAsset == ForagingIconAtlas.TextureAsset))
                references.Add(new AssetReference("Content/Data/items.json", "iconTextureAsset",
                    ForagingIconAtlas.TextureAsset, AssetUsage.ForagingIconAtlas, null));
            if (farming.Items.Items.Any(item => item.IconTextureAsset == BackpackIconAtlas.TextureAsset))
                references.Add(new AssetReference("Content/Data/items.json", "iconTextureAsset",
                    BackpackIconAtlas.TextureAsset, AssetUsage.BackpackIconAtlas, null));
        }
        references.Add(new AssetReference("Content/Content.mgcb", "foragingSprites",
            ForagingSpriteAtlas.TextureAsset, AssetUsage.ForagingSpriteAtlas, null));
        references.Add(new AssetReference("Content/Content.mgcb", "fruitTrees", "Sprites/Farming/FruitTrees",
            AssetUsage.FruitTreeAtlas, null));
        references.Add(new AssetReference("Content/Content.mgcb", "combatAtlas", CombatAtlas.TextureAsset,
            AssetUsage.CombatAtlas, null));
        references.Add(new AssetReference("Content/Content.mgcb", "particles", EffectArt.ParticleAsset, AssetUsage.Particles, null));
        references.Add(new AssetReference("Content/Content.mgcb", "toolPoses", EffectArt.PoseAsset, AssetUsage.ToolPoses, null));
        references.Add(new AssetReference("Content/Content.mgcb", "titleLandscape", "Sprites/UI/TitleLandscape", AssetUsage.TitleLandscape, null));
        references.Add(new AssetReference("Content/Content.mgcb", "titleAtlas", "Sprites/UI/TitleAtlas", AssetUsage.TitleAtlas, null));
        references.Add(new AssetReference("Content/Content.mgcb", "playerMenu", "Sprites/UI/PlayerMenu", AssetUsage.PlayerMenu, null));
        references.Add(new AssetReference("Content/Content.mgcb", "shippingSummary",
            ShippingSummaryAtlas.TextureAsset, AssetUsage.ShippingSummary, null));
        references.Add(new AssetReference("Content/Content.mgcb", "hudCard",
            HudCardAtlas.TextureAsset, AssetUsage.HudCard, null));
        foreach (MapDocument document in maps)
        {
            bool outdoor = document.Map.Properties.TryGetValue("climate", out JsonElement climate)
                && climate.ValueKind == JsonValueKind.String && climate.GetString() == "outdoor";
            for (int index = 0; index < document.Map.TileSets.Count; index++)
            {
                TileSet set = document.Map.TileSets[index];
                string name = $"tilesets[{index}].contentAsset";
                try
                {
                    string asset = MapAssets.RequiredText(set.Properties, "contentAsset");
                    references.Add(new AssetReference(document.DisplayPath, name, asset, AssetUsage.MapTileset, set));
                    if (outdoor)
                        for (int season = 1; season < 4; season++)
                            if (MapAssets.SeasonalAsset(asset, season) is string variant)
                                references.Add(new AssetReference(document.DisplayPath, $"tilesets[{index}].seasonalAsset[{season}]",
                                    variant, AssetUsage.MapTileset, set));
                }
                catch (InvalidDataException exception)
                {
                    report.Error(document.DisplayPath, null, name, exception.Message,
                        "cada tileset deve declarar contentAsset com o nome do asset no ContentManager.");
                }
            }
        }
        if (references.Count == 0) return;

        string contentDirectory = Path.Combine(contentRoot, "Content");
        if (!Directory.Exists(contentDirectory))
        {
            report.Error("Content", null, null,
                "O diretório Content não existe.",
                "as referências de textura devem apontar para assets em Content/.");
            return;
        }

        foreach (AssetReference reference in references)
            ValidateAssetReference(report, contentDirectory, reference, props, player, farming);
    }

    private static void ValidateAssetReference(ContentValidationReport report, string contentDirectory,
        AssetReference reference, PropReadResult? props, PlayerReadResult? player, FarmingReadResult? farming)
    {
        if (!TryResolvePath(contentDirectory, reference.Asset, out _))
        {
            report.Error(reference.Path, null, reference.Name,
                "A referência de conteúdo é inválida, absoluta ou escapa do diretório Content.",
                "o asset deve ser um caminho relativo dentro de Content/.");
            return;
        }

        string? sourcePath = null;
        foreach (string extension in TextureSourceExtensions)
        {
            if (TryResolvePath(contentDirectory, reference.Asset + extension, out string candidate)
                && File.Exists(candidate))
            {
                sourcePath = candidate;
                break;
            }
        }
        bool builtExists = TryResolvePath(contentDirectory, reference.Asset + ".xnb", out string builtPath)
            && File.Exists(builtPath);
        if (sourcePath is null && !builtExists)
        {
            report.Error(reference.Path, null, reference.Name,
                $"O asset de conteúdo '{reference.Asset}' não existe em Content/.",
                "o asset deve existir como fonte ou compilado em Content/.");
            return;
        }
        if (sourcePath is null || !Path.GetExtension(sourcePath).Equals(".png", StringComparison.OrdinalIgnoreCase))
            return;
        if (!TryReadPngSize(sourcePath, out Point textureSize, out string? error))
        {
            report.Error(reference.Path, null, reference.Name,
                $"Não foi possível ler as dimensões do asset '{reference.Asset}': {error}.",
                "o PNG deve ter assinatura e cabeçalho IHDR válidos.");
            return;
        }

        switch (reference.Usage)
        {
            case AssetUsage.PlayerTexture when player is not null:
                ValidatePlayerTexture(report, player.Definition, textureSize);
                break;
            case AssetUsage.PropTexture when props is not null:
                ValidatePropTexture(report, props.Definition, textureSize);
                break;
            case AssetUsage.MapTileset when reference.TileSet is not null:
                ValidateTilesetTexture(report, reference, reference.TileSet, textureSize);
                break;
            case AssetUsage.FarmingAtlas when farming is not null:
                ValidateFarmingTexture(report, textureSize);
                break;
            case AssetUsage.FarmingIconAtlas when farming is not null:
                ValidateFarmingIconTexture(report, textureSize);
                break;
            case AssetUsage.FishingIconAtlas when farming is not null:
                ValidateFishingIconTexture(report, textureSize);
                break;
            case AssetUsage.ForagingIconAtlas when farming is not null:
                ValidateForagingIconTexture(report, textureSize);
                break;
            case AssetUsage.BackpackIconAtlas when farming is not null:
                ValidateBackpackIconTexture(report, textureSize);
                break;
            case AssetUsage.ForagingSpriteAtlas:
                ValidateForagingSpriteTexture(report, textureSize);
                break;
            case AssetUsage.FruitTreeAtlas when textureSize != new Point(FruitTreeAtlas.TextureWidth, FruitTreeAtlas.TextureHeight):
                report.Error("Content/Content.mgcb", null, "fruitTrees",
                    $"O atlas de árvores frutíferas mede {textureSize.X}x{textureSize.Y}, mas o contrato exige {FruitTreeAtlas.TextureWidth}x{FruitTreeAtlas.TextureHeight}.",
                    "o atlas deve ter 4 estágios x 8 espécies de 32x48 px.");
                break;
            case AssetUsage.CombatAtlas:
                ValidateCombatTexture(report, textureSize);
                break;
            case AssetUsage.PlayerMenu when textureSize != new Point(192, 160):
                report.Error(reference.Path, null, reference.Name, $"Atlas do menu com dimensões inválidas: {textureSize}.",
                    "O atlas do menu usa 192×160.");
                break;
            case AssetUsage.ShippingSummary when textureSize
                != new Point(ShippingSummaryAtlas.TextureWidth, ShippingSummaryAtlas.TextureHeight):
                report.Error(reference.Path, null, reference.Name,
                    $"Atlas do resumo de remessas com dimensões inválidas: {textureSize.X}x{textureSize.Y}.",
                    "O atlas do resumo usa 128×64 (32 células de 16×16).");
                break;
            case AssetUsage.HudCard when textureSize
                != new Point(HudCardAtlas.TextureWidth, HudCardAtlas.TextureHeight):
                report.Error(reference.Path, null, reference.Name,
                    $"Atlas do cartão superior do HUD com dimensões inválidas: {textureSize.X}x{textureSize.Y}.",
                    "O atlas do cartão superior usa 128×32 (16 células de 16×16).");
                break;
            case AssetUsage.TitleLandscape when textureSize != new Point(480, 270):
            case AssetUsage.TitleAtlas when textureSize != new Point(384, 208):
                report.Error(reference.Path, null, reference.Name, $"Arte de título com dimensões inválidas: {textureSize}.",
                    "Paisagem usa 480×270 e atlas usa 384×208.");
                break;
            case AssetUsage.Particles when textureSize != new Point(144, 16):
            case AssetUsage.ToolPoses when textureSize != new Point(128, 480):
                report.Error(reference.Path, null, reference.Name, $"Atlas atmosférico com dimensões inválidas: {textureSize}.",
                    "Partículas usam 144×16 e poses usam 128×480.");
                break;
        }
    }

    private static void ValidateCombatTexture(ContentValidationReport report, Point textureSize)
    {
        if (CombatAtlas.FitsTexture(textureSize)) return;
        report.Error("Content/Content.mgcb", null, "combatAtlas",
            $"O atlas de combate mede {textureSize.X}x{textureSize.Y}, mas o contrato exige {CombatAtlas.TextureWidth}x{CombatAtlas.TextureHeight}.",
            "o atlas Sprites/Characters/Combat.png deve comportar os recortes do boneco de treino e da espada.");
    }

    private static void ValidateFarmingTexture(ContentValidationReport report, Point textureSize)
    {
        if (textureSize.X == FarmingAtlas.TextureWidth && textureSize.Y == FarmingAtlas.TextureHeight) return;
        report.Error("Content/Data/items.json", null, "textureAsset",
            $"O atlas de farming mede {textureSize.X}x{textureSize.Y}, mas o contrato exige {FarmingAtlas.TextureWidth}x{FarmingAtlas.TextureHeight}.",
            $"o atlas deve ter {FarmingAtlas.Columns} colunas e {FarmingAtlas.Rows} linhas de {FarmingAtlas.CellSize} px.");
    }

    private static void ValidateFarmingIconTexture(ContentValidationReport report, Point textureSize)
    {
        if (textureSize.X == FarmingIconAtlas.TextureWidth && textureSize.Y == FarmingIconAtlas.TextureHeight) return;
        report.Error("Content/Data/items.json", null, "iconTextureAsset",
            $"O atlas de ícones de farming mede {textureSize.X}x{textureSize.Y}, mas o contrato exige {FarmingIconAtlas.TextureWidth}x{FarmingIconAtlas.TextureHeight}.",
            $"o atlas deve ter {FarmingIconAtlas.Columns} colunas e {FarmingIconAtlas.Rows} linhas de {FarmingIconAtlas.CellSize} px.");
    }

    private static void ValidateFishingIconTexture(ContentValidationReport report, Point textureSize)
    {
        if (textureSize.X == FishingIconAtlas.TextureWidth && textureSize.Y == FishingIconAtlas.TextureHeight) return;
        report.Error("Content/Data/items.json", null, "iconTextureAsset",
            $"O atlas de ícones de pesca mede {textureSize.X}x{textureSize.Y}, mas o contrato exige {FishingIconAtlas.TextureWidth}x{FishingIconAtlas.TextureHeight}.",
            $"o atlas deve ter {FishingIconAtlas.Columns} colunas e {FishingIconAtlas.Rows} linhas de {FishingIconAtlas.CellSize} px.");
    }

    private static void ValidateForagingIconTexture(ContentValidationReport report, Point textureSize)
    {
        if (textureSize.X == ForagingIconAtlas.TextureWidth && textureSize.Y == ForagingIconAtlas.TextureHeight) return;
        report.Error("Content/Data/items.json", null, "iconTextureAsset",
            $"O atlas de ícones de coleta mede {textureSize.X}x{textureSize.Y}, mas o contrato exige {ForagingIconAtlas.TextureWidth}x{ForagingIconAtlas.TextureHeight}.",
            $"o atlas deve ter {ForagingIconAtlas.Columns} colunas e {ForagingIconAtlas.Rows} linhas de {ForagingIconAtlas.CellSize} px.");
    }

    private static void ValidateForagingSpriteTexture(ContentValidationReport report, Point textureSize)
    {
        if (textureSize.X == ForagingSpriteAtlas.TextureWidth && textureSize.Y == ForagingSpriteAtlas.TextureHeight) return;
        report.Error("Content/Content.mgcb", null, "foragingSprites",
            $"O atlas de sprites de coleta mede {textureSize.X}x{textureSize.Y}, mas o contrato exige {ForagingSpriteAtlas.TextureWidth}x{ForagingSpriteAtlas.TextureHeight}.",
            $"o atlas deve ter {ForagingSpriteAtlas.Columns} colunas e {ForagingSpriteAtlas.Rows} linhas de {ForagingSpriteAtlas.CellSize} px.");
    }

    private static void ValidateBackpackIconTexture(ContentValidationReport report, Point textureSize)
    {
        if (textureSize.X == BackpackIconAtlas.TextureWidth && textureSize.Y == BackpackIconAtlas.TextureHeight) return;
        report.Error("Content/Data/items.json", null, "iconTextureAsset",
            $"O atlas de ícones de mochilas mede {textureSize.X}x{textureSize.Y}, mas o contrato exige {BackpackIconAtlas.TextureWidth}x{BackpackIconAtlas.TextureHeight}.",
            "o atlas de mochilas usa 32×16 (2 células de 16×16).");
    }

    private static void ValidatePlayerTexture(ContentValidationReport report, PlayerAssets.Definition definition,
        Point textureSize)
    {
        try
        {
            var sheet = new CCChaos.Engine.Rendering.SpriteSheet(textureSize,
                new Point(definition.FrameWidth, definition.FrameHeight), definition.Margin, definition.Spacing);
            _ = PlayerAssets.BuildClips(definition, sheet.FrameCount);
        }
        catch (Exception exception) when (exception is ArgumentException or JsonException)
        {
            report.Error("Content/Data/player-animation.json", null, "textureAsset", exception.Message,
                "a textura real deve conter todos os quadros declarados e células completas.");
        }
    }

    private static void ValidatePropTexture(ContentValidationReport report, PropAssets.Definition definition,
        Point textureSize)
    {
        try
        {
            _ = PropAssets.BuildDefinitions(definition, textureSize);
        }
        catch (Exception exception) when (exception is ArgumentException or JsonException)
        {
            report.Error("Content/Data/props.json", null, "textureAsset", exception.Message,
                "a textura real deve conter todos os recortes declarados.");
        }
    }

    private static void ValidateTilesetTexture(ContentValidationReport report, AssetReference reference,
        TileSet set, Point textureSize)
    {
        Point declared = set.Sheet.TextureSize;
        if (textureSize == declared) return;
        report.Error(reference.Path, null, reference.Name,
            $"O asset '{reference.Asset}' mede {textureSize.X}x{textureSize.Y}, mas o tileset declara {declared.X}x{declared.Y}.",
            "a textura real deve corresponder a imagewidth/imageheight do tileset.");
    }

    private static void ValidateMapSemantics(ContentValidationReport report, List<MapDocument> maps,
        DemoConfiguration configuration, Dictionary<string, PropAssets.PropDefinition> props, Point playerSize,
        HashSet<string>? dialogueIds, FarmingReadResult? farming, NpcScheduleCatalog? schedules,
        ResourceCatalog? resources, EnemyCatalog? enemies)
    {
        var definitions = new List<MapAssets.Definition>(maps.Count);
        var tilesBySource = new Dictionary<string, TileMap>(StringComparer.Ordinal);
        bool complete = maps.Count == configuration.MapFiles.Length;
        foreach (MapDocument document in maps)
        {
            if (!document.TileSizeValid)
            {
                complete = false;
                continue;
            }
            try
            {
                MapAssets.Definition definition = MapAssets.Definition.Read(document.Map, document.DisplayPath,
                    configuration.TileSize, playerSize.ToVector2(), propId => GetProp(props, propId), requireClimate: true);
                definitions.Add(definition);
                tilesBySource[definition.SourcePath] = document.Map;
            }
            catch (Exception exception) when (exception is InvalidDataException or ArgumentException)
            {
                report.Error(document.DisplayPath, null, null, exception.Message,
                    "o terreno autorado e os objetos visíveis devem respeitar o contrato do runtime.");
                complete = false;
            }
        }

        if (dialogueIds is not null)
            foreach (MapAssets.Definition definition in definitions)
            {
                foreach (MapAssets.NpcDefinition npc in definition.Npcs)
                    if (!dialogueIds.Contains(npc.DialogueId))
                        report.Error(definition.SourcePath, null, "dialogueId",
                            $"O NPC '{npc.Id}' referencia o diálogo '{npc.DialogueId}', que não está definido em Content/Localization/dialogue.json.",
                            "todo dialogueId de NPC deve existir no catálogo.");
                foreach (MapAssets.PropPlacement prop in definition.Props)
                    if (prop.DialogueId is string dialogueId && !dialogueIds.Contains(dialogueId))
                        report.Error(definition.SourcePath, null, "checkDialogueId",
                            $"O prop '{prop.Id}' referencia o diálogo '{dialogueId}', que não está definido em Content/Localization/dialogue.json.",
                            "todo checkDialogueId de prop deve existir no catálogo.");
            }

        if (farming?.Commerce is CommerceCatalog commerce)
        {
            try { CommerceCatalog.ValidateBindings(commerce, definitions); }
            catch (InvalidDataException exception)
            {
                report.Error("Content/Data/commerce.json", null, "bindings", exception.Message,
                    "cada comércio deve apontar para um prop ou NPC real com o mesmo commerceId e todo commerceId autorado deve ter definição correspondente.");
            }
        }

        if (farming is not null && complete)
            ValidateFarmland(report, farming.Farmland, definitions, tilesBySource, configuration.TileSize, playerSize);

        if (farming?.Fishing is FishingCatalog fishingCatalog && complete)
        {
            var mapsById = new Dictionary<string, TileMap>(StringComparer.Ordinal);
            foreach (MapAssets.Definition definition in definitions)
                mapsById[definition.Id] = tilesBySource[definition.SourcePath];
            foreach (FishingContentError error in FishingContentValidator.ValidateRegions(fishingCatalog, mapsById))
                report.Error(error.Path, null, error.Name, error.Message, error.Requirement);
        }

        if (farming?.Foraging is ForagingCatalog foragingCatalog && complete)
        {
            foreach (ForagingContentError error in ForagingContentValidator.Validate(
                foragingCatalog, farming.Items, definitions))
                report.Error("Content/Data/foraging.json", null, error.Name, error.Message,
                    "itens, fontes, zonas, arbustos, árvores, musgo e evento devem ser coerentes com itens.json e os mapas autorados.");
        }

        if (complete)
        {
            int dummyCount = 0;
            foreach (MapAssets.Definition definition in definitions)
            {
                if (definition.TrainingDummy is not MapAssets.TrainingDummyPlacement dummy) continue;
                dummyCount++;
                if (farming is null) continue;
                int left = (int)(dummy.Position.X / configuration.TileSize);
                int top = (int)(dummy.Position.Y / configuration.TileSize);
                int right = (int)((dummy.Position.X + dummy.Size.X) / configuration.TileSize);
                int bottom = (int)((dummy.Position.Y + dummy.Size.Y) / configuration.TileSize);
                for (int row = top; row < bottom; row++)
                    for (int column = left; column < right; column++)
                        if (farming.Farmland.FindRegion(definition.Id, column, row) is not null)
                            report.Error(definition.SourcePath, null, "trainingDummy",
                                $"O boneco de treino '{dummy.Id}' sobrepõe uma região de farmland.",
                                "o alvo de treino deve ficar fora das áreas cultiváveis.");
            }
            if (dummyCount != 1)
                report.Error("Content/Maps", null, "trainingDummy",
                    $"O conteúdo deve declarar exatamente um boneco de treino; encontrado(s): {dummyCount}.",
                    "a demonstração 19A usa um único alvo de treino autorado.");
        }

        if (resources is not null && complete)
        {
            foreach (ResourceContentError error in ResourceValidator.Validate(resources, definitions,
                farming?.Farmland, playerSize.ToVector2(), farming?.Items))
            {
                report.Error("Content/Data/resources.json", null, error.Name, error.Message, error.Requirement);
            }
        }

        if (enemies is not null && complete)
        {
            foreach (EnemyContentError error in EnemyValidator.Validate(enemies, definitions,
                playerSize.ToVector2(), farming?.Items))
            {
                report.Error("Content/Data/enemies.json", null, error.Name, error.Message, error.Requirement);
            }
        }

        if (!complete) return;

        // Uma topologia de mapas inválida impede validar rotas de agenda com sentido; relatar
        // os erros de link primeiro evita uma cascata de diagnósticos derivados.
        IReadOnlyList<MapAssets.LinkError> linkErrors = MapAssets.Definition.FindLinkErrors(
            definitions, configuration.InitialSpawn, requireSleepPoint: true);
        if (linkErrors.Count > 0)
        {
            foreach (MapAssets.LinkError error in linkErrors)
                report.Error(error.Path, null, error.Name, error.Message, error.Requirement);
            return;
        }

        try { PlayerMenuMap.Validate(definitions); }
        catch (InvalidDataException exception)
        {
            report.Error("Content/Maps", null, "playerMenuMap", exception.Message,
                "o mapa ilustrado deve cobrir as áreas autoradas.");
        }

        if (schedules is not null)
        {
            foreach (NpcScheduleError error in NpcScheduleValidator.Validate(schedules, definitions,
                farming?.Farmland))
            {
                report.Error("Content/Data/schedules.json", null, error.Name, error.Message, error.Requirement);
            }
        }
    }

    private static void ValidateFarmland(ContentValidationReport report, FarmlandCatalog farmland,
        List<MapAssets.Definition> maps, IReadOnlyDictionary<string, TileMap> tilesBySource, int tileSize,
        Point playerSize)
    {
        if (farmland.DayLengthWorldTicks != GameCalendar.DayLengthTicks)
        {
            report.Error("Content/Data/farmland.json", null, "dayLengthWorldTicks",
                $"O comprimento do dia do farmland ({farmland.DayLengthWorldTicks} ticks) não corresponde ao calendário do jogo ({GameCalendar.DayLengthTicks} ticks).",
                "dayLengthWorldTicks deve ser igual a 24 horas simuladas para que a agricultura use a única autoridade temporal.");
        }

        for (int index = 0; index < farmland.Regions.Count; index++)
        {
            FarmRegionDefinition region = farmland.Regions[index];
            string name = $"regions[{index}]";
            MapAssets.Definition? map = maps.Find(candidate => candidate.Id == region.AreaId);
            if (map is null || !tilesBySource.TryGetValue(map.SourcePath, out TileMap? tileMap) || tileMap is null)
            {
                report.Error("Content/Data/farmland.json", null, $"{name}.areaId",
                    $"A área '{region.AreaId}' da região '{region.Id}' não existe entre os mapas carregados.",
                    "areaId deve identificar um mapa listado em settings.json.");
                continue;
            }
            if ((long)region.TileX + region.Width > tileMap.Width
                || (long)region.TileY + region.Height > tileMap.Height)
            {
                report.Error("Content/Data/farmland.json", null, name,
                    $"A região '{region.Id}' termina fora dos limites do mapa '{region.AreaId}'.",
                    "a região deve caber dentro do mapa.");
                continue;
            }

            int solidCount = 0;
            Point firstSolid = default;
            int nonFarmableCount = 0;
            Point firstNonFarmable = default;
            for (int y = region.TileY; y < region.TileY + region.Height; y++)
            {
                for (int x = region.TileX; x < region.TileX + region.Width; x++)
                {
                    if (tileMap.IsSolid(x, y))
                    {
                        if (solidCount == 0) firstSolid = new Point(x, y);
                        solidCount++;
                    }
                    else if (!TerrainSemantics.IsFarmable(tileMap, x, y))
                    {
                        if (nonFarmableCount == 0) firstNonFarmable = new Point(x, y);
                        nonFarmableCount++;
                    }
                }
            }
            if (solidCount > 0)
                report.Error("Content/Data/farmland.json", null, name,
                    $"A região '{region.Id}' contém {solidCount} tile(s) de terreno sólido; o primeiro é ({firstSolid.X}, {firstSolid.Y}).",
                    "o farmland deve estar livre de colisão estática.");
            if (nonFarmableCount > 0)
                report.Error("Content/Data/farmland.json", null, name,
                    $"A região '{region.Id}' contém {nonFarmableCount} tile(s) sem terreno farmável; o primeiro é ({firstNonFarmable.X}, {firstNonFarmable.Y}).",
                    "todo tile da região deve usar um terreno autorado com farmable=true.");

            var regionBounds = new Rectangle(region.TileX * tileSize, region.TileY * tileSize,
                region.Width * tileSize, region.Height * tileSize);
            foreach (MapAssets.Transition transition in map.Transitions)
            {
                if (!Intersects(transition.Region, regionBounds)) continue;
                report.Error("Content/Data/farmland.json", null, name,
                    $"A região '{region.Id}' sobrepõe o portal '{transition.Region.Name}'.",
                    "o farmland não pode sobrepor portais autorados.");
                break;
            }

            foreach ((string spawnName, Vector2 spawn) in map.Spawns)
            {
                var spawnBounds = new Rectangle((int)spawn.X, (int)spawn.Y, playerSize.X, playerSize.Y);
                if (!Intersects(region, spawnBounds, tileSize)) continue;
                report.Error("Content/Data/farmland.json", null, name,
                    $"A região '{region.Id}' sobrepõe o spawn '{spawnName}' do jogador.",
                    "o farmland não pode sobrepor spawns autorados.");
                break;
            }

            foreach (MapAssets.NpcDefinition npc in map.Npcs)
            {
                if (!RegionIntersectsNpc(region, tileSize, npc, playerSize)) continue;
                report.Error("Content/Data/farmland.json", null, name,
                    $"A região '{region.Id}' sobrepõe a área protegida do NPC '{npc.Id}'.",
                    "o farmland não pode sobrepor a AABB ou o corredor de patrulha de um NPC.");
                break;
            }

            foreach (MapAssets.PropPlacement prop in map.Props)
            {
                var propBounds = new Rectangle((int)prop.Position.X, (int)prop.Position.Y,
                    (int)prop.Definition.FootprintSize.X, (int)prop.Definition.FootprintSize.Y);
                if (!Intersects(region, propBounds, tileSize)) continue;
                report.Error("Content/Data/farmland.json", null, name,
                    $"A região '{region.Id}' sobrepõe o prop autorado '{prop.Id}'.",
                    "o farmland não pode sobrepor props autorados.");
                break;
            }
        }
    }

    private static bool Intersects(FarmRegionDefinition region, Rectangle bounds, int tileSize)
    {
        var regionBounds = new Rectangle(region.TileX * tileSize, region.TileY * tileSize,
            region.Width * tileSize, region.Height * tileSize);
        return regionBounds.Intersects(bounds);
    }

    private static bool Intersects(MapObject region, Rectangle bounds) =>
        region.Intersects(new Vector2(bounds.X, bounds.Y), new Vector2(bounds.Width, bounds.Height));

    private static bool RegionIntersectsNpc(FarmRegionDefinition region, int tileSize,
        MapAssets.NpcDefinition npc, Point playerSize)
    {
        for (int y = region.TileY; y < region.TileY + region.Height; y++)
        {
            for (int x = region.TileX; x < region.TileX + region.Width; x++)
            {
                var tile = new Rectangle(x * tileSize, y * tileSize, tileSize, tileSize);
                if (NpcPlacementProtection.IntersectsProtectedArea(npc, npc.Position, playerSize.ToVector2(), tile))
                    return true;
            }
        }
        return false;
    }

    private static PropAssets.PropDefinition GetProp(Dictionary<string, PropAssets.PropDefinition> definitions,
        string id) => definitions.TryGetValue(id, out PropAssets.PropDefinition? definition) ? definition
        : throw new InvalidDataException($"Prop não definido: '{id}'.");

    private static bool TryReadPngSize(string path, out Point size, out string? error)
    {
        size = default;
        error = null;
        try
        {
            using FileStream stream = File.OpenRead(path);
            Span<byte> header = stackalloc byte[24];
            stream.ReadExactly(header);
            ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
            if (!header[..8].SequenceEqual(signature))
            {
                error = "assinatura PNG inválida";
                return false;
            }
            if (BinaryPrimitives.ReadUInt32BigEndian(header[8..12]) != 13 || !header[12..16].SequenceEqual("IHDR"u8))
            {
                error = "cabeçalho IHDR ausente";
                return false;
            }
            uint width = BinaryPrimitives.ReadUInt32BigEndian(header[16..20]);
            uint height = BinaryPrimitives.ReadUInt32BigEndian(header[20..24]);
            if (width == 0 || height == 0 || width > int.MaxValue || height > int.MaxValue)
            {
                error = "dimensões inválidas";
                return false;
            }
            size = new Point((int)width, (int)height);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error = exception.Message;
            return false;
        }
    }

    private static bool TryResolvePath(string root, string relativePath, out string fullPath)
    {
        fullPath = string.Empty;
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath)) return false;
        char[] separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];
        string[] segments = relativePath.Split(separators, StringSplitOptions.RemoveEmptyEntries);
        if (Array.Exists(segments, segment => segment is "." or "..")) return false;
        try
        {
            string rootFull = Path.GetFullPath(root);
            string candidate = Path.GetFullPath(Path.Combine(rootFull, relativePath));
            string prefix = rootFull.EndsWith(Path.DirectorySeparatorChar)
                ? rootFull
                : rootFull + Path.DirectorySeparatorChar;
            StringComparison comparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!candidate.StartsWith(prefix, comparison)) return false;
            fullPath = candidate;
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    private static string CleanMapMessage(Exception exception, string sourceName)
    {
        string prefix = $"Mapa inválido '{sourceName}': ";
        string message = exception.Message.StartsWith(prefix, StringComparison.Ordinal)
            ? exception.Message[prefix.Length..]
            : exception.Message;
        return StripJsonLocationSuffix(message);
    }

    private static string CleanJsonMessage(Exception exception) =>
        StripJsonLocationSuffix(exception.Message);

    private static string StripJsonLocationSuffix(string message)
    {
        int index = message.IndexOf(" LineNumber:", StringComparison.Ordinal);
        return index >= 0 ? message[..index].TrimEnd() : message;
    }

    private static string? JsonLocation(Exception exception)
    {
        JsonException? json = FindInner<JsonException>(exception);
        if (json is null || json.LineNumber is not long line || json.BytePositionInLine is not long bytePosition)
            return null;
        return FormattableString.Invariant($"linha {line + 1}, byte {bytePosition + 1}");
    }

    private static T? FindInner<T>(Exception exception) where T : Exception
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current is T found) return found;
        return null;
    }

    private enum AssetUsage
    {
        PlayerTexture,
        PropTexture,
        MapTileset,
        FarmingAtlas,
        FarmingIconAtlas,
        FishingIconAtlas,
        ForagingIconAtlas,
        BackpackIconAtlas,
        ForagingSpriteAtlas,
        FruitTreeAtlas,
        CombatAtlas,
        Particles,
        ToolPoses,
        TitleLandscape,
        TitleAtlas,
        PlayerMenu,
        ShippingSummary,
        HudCard,
    }

    private sealed record PropReadResult(PropAssets.Definition Definition,
        Dictionary<string, PropAssets.PropDefinition> Definitions);

    private sealed record PlayerReadResult(PlayerAssets.Definition Definition, Point FrameSize);

    private sealed record FarmingReadResult(ItemCatalog Items, CropCatalog Crops, FarmlandCatalog Farmland,
        CommerceCatalog? Commerce = null, FishingCatalog? Fishing = null, ForagingCatalog? Foraging = null);

    private sealed record MapDocument(string DisplayPath, TileMap Map, bool TileSizeValid);

    private sealed record AssetReference(string Path, string Name, string Asset, AssetUsage Usage, TileSet? TileSet);
}
