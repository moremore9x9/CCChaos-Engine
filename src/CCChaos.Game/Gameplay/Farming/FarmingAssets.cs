using System.Text.Json;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Fishing;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game.Farming;

/// <summary>
/// Catálogos e atlas de farming emprestados pelo ContentManager. O conteúdo é validado na
/// inicialização e a textura original continua pertencendo ao Content; apenas a camada
/// derivada de cultivo é descartada por este tipo.
/// </summary>
internal sealed class FarmingAssets : IDisposable
{
    public ItemCatalog Items { get; }
    public CropCatalog Crops { get; }
    public FarmlandCatalog Farmland { get; }
    public FarmingMessages Messages { get; }
    public Texture2D Texture { get; }
    public Texture2D IconTexture { get; }
    public Texture2D FishingIconTexture { get; }
    public Texture2D ForagingIconTexture { get; }
    public Texture2D BackpackIconTexture { get; }
    public Texture2D ForagingSpriteTexture { get; }
    public Texture2D FarmPropsTexture { get; }
    public Texture2D FruitTreeTexture { get; }

    /// <summary>Atlas derivado com os frames de cultivo sem o fundo de solo seco.</summary>
    public Texture2D PlantTexture { get; }

    private FarmingAssets(ItemCatalog items, CropCatalog crops, FarmlandCatalog farmland,
        FarmingMessages messages, Texture2D texture, Texture2D iconTexture, Texture2D fishingIconTexture,
        Texture2D foragingIconTexture, Texture2D backpackIconTexture, Texture2D foragingSpriteTexture,
        Texture2D farmPropsTexture, Texture2D fruitTreeTexture, Texture2D plantTexture)
    {
        Items = items;
        Crops = crops;
        Farmland = farmland;
        Messages = messages;
        Texture = texture;
        IconTexture = iconTexture;
        FishingIconTexture = fishingIconTexture;
        ForagingIconTexture = foragingIconTexture;
        BackpackIconTexture = backpackIconTexture;
        ForagingSpriteTexture = foragingSpriteTexture;
        FarmPropsTexture = farmPropsTexture;
        FruitTreeTexture = fruitTreeTexture;
        PlantTexture = plantTexture;
    }

    /// <summary>Seleciona o atlas de ícones conforme o item autorado.</summary>
    public Texture2D GetIconTexture(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.IconTextureAsset == FishingIconAtlas.TextureAsset) return FishingIconTexture;
        if (item.IconTextureAsset == ForagingIconAtlas.TextureAsset) return ForagingIconTexture;
        if (item.IconTextureAsset == BackpackIconAtlas.TextureAsset) return BackpackIconTexture;
        return IconTexture;
    }

    /// <summary>Recorte 16x16 do ícone do item no atlas correspondente.</summary>
    public Rectangle GetIconCell(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.IconFrame is not int iconFrame)
            throw new InvalidOperationException($"O item '{item.Id}' não declara iconFrame.");
        if (item.IconTextureAsset == FishingIconAtlas.TextureAsset) return FishingIconAtlas.GetCell(iconFrame);
        if (item.IconTextureAsset == ForagingIconAtlas.TextureAsset) return ForagingIconAtlas.GetCell(iconFrame);
        if (item.IconTextureAsset == BackpackIconAtlas.TextureAsset) return BackpackIconAtlas.GetCell(iconFrame);
        return FarmingIconAtlas.GetCell(iconFrame);
    }

    public static FarmingAssets Load(ContentManager content)
    {
        ArgumentNullException.ThrowIfNull(content);
        string dataDirectory = Path.Combine(AppContext.BaseDirectory, "Content", "Data");
        try
        {
            ItemCatalog items = Read(dataDirectory, "items.json", ItemCatalog.ReadDocument);
            CropCatalog crops = Read(dataDirectory, "crops.json", CropCatalog.ReadDocument);
            FarmlandCatalog farmland = Read(dataDirectory, "farmland.json", FarmlandCatalog.ReadDocument);
            FarmingMessages messages = Read(Path.Combine(AppContext.BaseDirectory, "Content", "Localization"), "farming-messages.json",
                FarmingMessages.ReadDocument);

            IReadOnlyList<FarmingContentError> errors = FarmingContentValidator.Validate(items, crops, farmland);
            if (errors.Count > 0)
                throw new InvalidDataException($"Conteúdo de farming inválido: {errors[0].Message}");

            Texture2D texture = content.Load<Texture2D>(items.TextureAsset);
            if (texture.Width != FarmingAtlas.TextureWidth || texture.Height != FarmingAtlas.TextureHeight)
            {
                throw new InvalidDataException(
                    $"O atlas '{items.TextureAsset}' mede {texture.Width}x{texture.Height}, mas o contrato exige {FarmingAtlas.TextureWidth}x{FarmingAtlas.TextureHeight}.");
            }

            if (items.IconTextureAsset is null)
                throw new InvalidDataException("O catálogo de itens precisa declarar iconTextureAsset.");
            Texture2D iconTexture = content.Load<Texture2D>(items.IconTextureAsset);
            if (iconTexture.Width != FarmingIconAtlas.TextureWidth
                || iconTexture.Height != FarmingIconAtlas.TextureHeight)
                throw new InvalidDataException(
                    $"O atlas de ícones '{items.IconTextureAsset}' mede {iconTexture.Width}x{iconTexture.Height}; esperado {FarmingIconAtlas.TextureWidth}x{FarmingIconAtlas.TextureHeight}.");

            Texture2D fishingIconTexture = content.Load<Texture2D>(FishingIconAtlas.TextureAsset);
            if (fishingIconTexture.Width != FishingIconAtlas.TextureWidth
                || fishingIconTexture.Height != FishingIconAtlas.TextureHeight)
                throw new InvalidDataException(
                    $"O atlas de ícones '{FishingIconAtlas.TextureAsset}' mede {fishingIconTexture.Width}x{fishingIconTexture.Height}; esperado {FishingIconAtlas.TextureWidth}x{FishingIconAtlas.TextureHeight}.");

            Texture2D foragingIconTexture = content.Load<Texture2D>(ForagingIconAtlas.TextureAsset);
            if (foragingIconTexture.Width != ForagingIconAtlas.TextureWidth
                || foragingIconTexture.Height != ForagingIconAtlas.TextureHeight)
                throw new InvalidDataException(
                    $"O atlas de ícones '{ForagingIconAtlas.TextureAsset}' mede {foragingIconTexture.Width}x{foragingIconTexture.Height}; esperado {ForagingIconAtlas.TextureWidth}x{ForagingIconAtlas.TextureHeight}.");

            Texture2D backpackIconTexture = content.Load<Texture2D>(BackpackIconAtlas.TextureAsset);
            if (backpackIconTexture.Width != BackpackIconAtlas.TextureWidth
                || backpackIconTexture.Height != BackpackIconAtlas.TextureHeight)
                throw new InvalidDataException(
                    $"O atlas de ícones '{BackpackIconAtlas.TextureAsset}' mede {backpackIconTexture.Width}x{backpackIconTexture.Height}; esperado {BackpackIconAtlas.TextureWidth}x{BackpackIconAtlas.TextureHeight}.");

            Texture2D foragingSpriteTexture = content.Load<Texture2D>(ForagingSpriteAtlas.TextureAsset);
            if (foragingSpriteTexture.Width != ForagingSpriteAtlas.TextureWidth
                || foragingSpriteTexture.Height != ForagingSpriteAtlas.TextureHeight)
                throw new InvalidDataException(
                    $"O atlas de sprites '{ForagingSpriteAtlas.TextureAsset}' mede {foragingSpriteTexture.Width}x{foragingSpriteTexture.Height}; esperado {ForagingSpriteAtlas.TextureWidth}x{ForagingSpriteAtlas.TextureHeight}.");

            Texture2D farmPropsTexture = content.Load<Texture2D>(WildTreeAtlas.TextureAsset);
            if (farmPropsTexture.Width != WildTreeAtlas.TextureWidth
                || farmPropsTexture.Height != WildTreeAtlas.TextureHeight)
                throw new InvalidDataException(
                    $"O atlas de árvores silvestres '{WildTreeAtlas.TextureAsset}' mede {farmPropsTexture.Width}x{farmPropsTexture.Height}; esperado {WildTreeAtlas.TextureWidth}x{WildTreeAtlas.TextureHeight}.");

            const string fruitTreeTextureAsset = "Sprites/Farming/FruitTrees";
            Texture2D fruitTreeTexture = content.Load<Texture2D>(fruitTreeTextureAsset);
            if (fruitTreeTexture.Width != FruitTreeAtlas.TextureWidth
                || fruitTreeTexture.Height != FruitTreeAtlas.TextureHeight)
                throw new InvalidDataException(
                    $"O atlas de árvores '{fruitTreeTextureAsset}' mede {fruitTreeTexture.Width}x{fruitTreeTexture.Height}; esperado {FruitTreeAtlas.TextureWidth}x{FruitTreeAtlas.TextureHeight}.");

            Texture2D plantTexture = CreatePlantTexture(texture);
            return new FarmingAssets(items, crops, farmland, messages, texture, iconTexture,
                fishingIconTexture, foragingIconTexture, backpackIconTexture, foragingSpriteTexture,
                farmPropsTexture, fruitTreeTexture, plantTexture);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or JsonException or ArgumentException or ContentLoadException or InvalidDataException)
        {
            throw new InvalidDataException(
                $"Não foi possível carregar o conteúdo de farming em '{dataDirectory}': {exception.Message}",
                exception);
        }
    }

    private static Texture2D CreatePlantTexture(Texture2D source)
    {
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        Color[] plantPixels = FarmingAtlas.CreatePlantLayer(pixels);

        var texture = new Texture2D(source.GraphicsDevice, source.Width, source.Height);
        try
        {
            texture.SetData(plantPixels);
        }
        catch
        {
            texture.Dispose();
            throw;
        }

        return texture;
    }

    private static T Read<T>(string dataDirectory, string fileName, Func<Stream, T> reader)
    {
        string path = Path.Combine(dataDirectory, fileName);
        using FileStream stream = File.OpenRead(path);
        return reader(stream);
    }

    public void Dispose() => PlantTexture.Dispose();
}
