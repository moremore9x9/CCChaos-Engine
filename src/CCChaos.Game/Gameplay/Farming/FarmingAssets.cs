using System.Text.Json;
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

    /// <summary>Atlas derivado com os frames de cultivo sem o fundo de solo seco.</summary>
    public Texture2D PlantTexture { get; }

    private FarmingAssets(ItemCatalog items, CropCatalog crops, FarmlandCatalog farmland,
        FarmingMessages messages, Texture2D texture, Texture2D plantTexture)
    {
        Items = items;
        Crops = crops;
        Farmland = farmland;
        Messages = messages;
        Texture = texture;
        PlantTexture = plantTexture;
    }

    public static FarmingAssets Load(ContentManager content)
    {
        ArgumentNullException.ThrowIfNull(content);
        string dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
        try
        {
            ItemCatalog items = Read(dataDirectory, "items.json", ItemCatalog.ReadDocument);
            CropCatalog crops = Read(dataDirectory, "crops.json", CropCatalog.ReadDocument);
            FarmlandCatalog farmland = Read(dataDirectory, "farmland.json", FarmlandCatalog.ReadDocument);
            FarmingMessages messages = Read(dataDirectory, "farming-messages.json",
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

            Texture2D plantTexture = CreatePlantTexture(texture);
            return new FarmingAssets(items, crops, farmland, messages, texture, plantTexture);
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
