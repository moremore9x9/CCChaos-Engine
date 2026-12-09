using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using CCChaos.Game;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Provas técnicas da arte autoral da Fase 26. Beleza não é automatizada:
/// aqui verificamos dimensões, pixels visíveis, variantes sazonais, identidade
/// do protagonista e o vínculo real com o pipeline de conteúdo.
/// </summary>
public sealed class ArtAssetTests
{
    private static string ContentRoot() => FarmingTestData.ProductionContentRoot();
    private static string Texture(string name) =>
        name == "Farming"
            ? Path.Combine(ContentRoot(), "Content", "Farming.png")
            : Path.Combine(ContentRoot(), "Content", "Textures", name + ".png");

    public static TheoryData<string, int, int> AtlasDimensions => new()
    {
        { "FarmTerrain", 128, 128 },
        { "FarmTerrainSeason1", 128, 128 },
        { "FarmTerrainSeason2", 128, 128 },
        { "FarmTerrainSeason3", 128, 128 },
        { "FarmhouseTerrain", 128, 128 },
        { "FarmProps", 256, 128 },
        { "FarmPropsSeason1", 256, 128 },
        { "FarmPropsSeason2", 256, 128 },
        { "FarmPropsSeason3", 256, 128 },
        { "Props", 256, 160 },
        { "Player", 54, 72 },
        { "Neighbor", 54, 72 },
        { "ToolPoses", 128, 480 },
        { "Combat", 160, 96 },
        { "Atmosphere", 144, 16 },
        { "PlayerMenu", 192, 160 },
        { "TitleAtlas", 384, 208 },
        { "TitleLandscape", 480, 270 },
        { "Terrain", 72, 36 },
        { "TerrainSeason1", 72, 36 },
        { "TerrainSeason2", 72, 36 },
        { "TerrainSeason3", 72, 36 },
    };

    [Theory]
    [MemberData(nameof(AtlasDimensions))]
    public void SuppliedAtlasKeepsItsAuthoredDimensions(string name, int width, int height)
    {
        Png image = Png.Read(Texture(name));
        Assert.Equal(width, image.Width);
        Assert.Equal(height, image.Height);
        Assert.Equal(8, image.BitDepth);
        Assert.Equal(6, image.ColorType);
    }

    [Fact]
    public void FarmingAtlasKeepsEightByFourCellContract()
    {
        Png image = Png.Read(Path.Combine(ContentRoot(), "Content", "Farming.png"));
        Assert.Equal(128, image.Width);
        Assert.Equal(64, image.Height);
        Assert.Equal(16, image.Width / 8);
        Assert.Equal(16, image.Height / 4);
    }

    [Fact]
    public void FarmTerrainSeasonsChangeVisiblePixelsInsteadOfOnlyHiddenRgb()
    {
        Png[] seasons = [.. new[] { "FarmTerrain", "FarmTerrainSeason1", "FarmTerrainSeason2", "FarmTerrainSeason3" }
            .Select(name => Png.Read(Texture(name)))];

        for (int i = 0; i < seasons.Length; i++)
            for (int j = i + 1; j < seasons.Length; j++)
            {
                int different = seasons[i].CountVisibleDifferences(seasons[j]);
                Assert.True(different > 800,
                    $"As variantes {i} e {j} de FarmTerrain diferem em apenas {different} pixels visíveis.");
            }
    }

    [Fact]
    public void FarmPropsSeasonsHaveRealDeciduousAndSnowVariants()
    {
        Png spring = Png.Read(Texture("FarmProps"));
        Png summer = Png.Read(Texture("FarmPropsSeason1"));
        Png autumn = Png.Read(Texture("FarmPropsSeason2"));
        Png winter = Png.Read(Texture("FarmPropsSeason3"));

        Assert.True(spring.CountVisibleDifferences(summer) > 1_500);
        Assert.True(spring.CountVisibleDifferences(autumn) > 1_500);
        Assert.True(spring.CountVisibleDifferences(winter) > 1_500);
        Assert.True(summer.CountVisibleDifferences(autumn) > 1_500);
        Assert.True(winter.CountVisibleDifferences(autumn) > 1_500);
    }

    [Fact]
    public void SpriteAtlasesUseBinaryAlphaAndRealTransparentBackgrounds()
    {
        foreach (string name in new[] { "Player", "Neighbor", "FarmTerrain", "FarmProps", "Props", "Combat", "FarmhouseTerrain" })
        {
            Png image = Png.Read(Texture(name));
            for (int index = 3; index < image.Pixels.Length; index += 4)
                Assert.True(image.Pixels[index] is 0 or 255,
                    $"{name} usa alfa parcial no pixel {index / 4}; sprites devem ser recortados, não translúcidos.");
            Assert.Contains(Enumerable.Range(0, image.Pixels.Length / 4), i => image.Pixels[i * 4 + 3] == 0);
        }
    }

    [Fact]
    public void ToolPosesReuseTheSameProtagonistAsPlayerIdleDown()
    {
        Png player = Png.Read(Texture("Player"));
        Png poses = Png.Read(Texture("ToolPoses"));
        int matches = 0;
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                // Frame idleDown fica em (1,1); a primeira pose (ferramenta 0, fase 0, down)
                // compõe o mesmo corpo em (8,11).
                int px = ((y + 1) * player.Width + x + 1) * 4;
                int qx = ((y + 11) * poses.Width + x + 8) * 4;
                if (player.Pixels[px + 3] == 0) continue;
                if (player.Pixels[px] == poses.Pixels[qx]
                    && player.Pixels[px + 1] == poses.Pixels[qx + 1]
                    && player.Pixels[px + 2] == poses.Pixels[qx + 2])
                    matches++;
            }
        Assert.True(matches >= 110,
            $"ToolPoses e Player compartilham apenas {matches} pixels do corpo; o protagonista divergiu.");
    }

    [Fact]
    public void NeighborIsAnOriginalCharacterNotAPlayerRecolor()
    {
        Png player = Png.Read(Texture("Player"));
        Png neighbor = Png.Read(Texture("Neighbor"));
        Assert.True(player.CountVisibleDifferences(neighbor) > 400);
        Assert.True(neighbor.ContainsColor(213, 174, 92), "O chapéu de palha do vizinho não está visível.");
        Assert.True(neighbor.ContainsColor(177, 174, 158), "O cabelo grisalho do vizinho não está visível.");
        Assert.False(neighbor.ContainsColor(63, 128, 74), "O vizinho ainda usa a camisa verde do protagonista.");
    }

    [Fact]
    public void NeighborAnimationReusesTheEightClipContractAndLoadsRealTexture()
    {
        string path = Path.Combine(ContentRoot(), "Data", "neighbor-animation.json");
        using FileStream stream = File.OpenRead(path);
        PlayerAssets.Definition definition = PlayerAssets.ReadDocument(stream);
        Assert.Equal("Textures/Neighbor", definition.TextureAsset);
        var clips = PlayerAssets.BuildClips(definition, frameCount: 12);
        Assert.Equal(8, clips.Count);
        Assert.True(File.Exists(Texture("Neighbor")));
    }

    [Fact]
    public void MgcbRegistersNeighborAndEveryRuntimeAtlas()
    {
        string mgcb = File.ReadAllText(Path.Combine(ContentRoot(), "Content", "Content.mgcb"));
        Assert.Contains("/build:Textures/Neighbor.png", mgcb, StringComparison.Ordinal);
        foreach (string name in new[]
                 {
                     "FarmTerrain", "FarmTerrainSeason1", "FarmTerrainSeason2", "FarmTerrainSeason3",
                     "FarmhouseTerrain", "FarmProps", "FarmPropsSeason1", "FarmPropsSeason2", "FarmPropsSeason3",
                     "Props", "Player", "ToolPoses", "Combat", "Atmosphere", "PlayerMenu",
                     "TitleAtlas", "TitleLandscape",
                 })
            Assert.Contains($"/build:Textures/{name}.png", mgcb, StringComparison.Ordinal);
        Assert.Contains("/build:Farming.png", mgcb, StringComparison.Ordinal);
    }

    private sealed class Png
    {
        private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];
        public required int Width { get; init; }
        public required int Height { get; init; }
        public required int BitDepth { get; init; }
        public required int ColorType { get; init; }
        public required byte[] Pixels { get; init; }

        public static Png Read(string path)
        {
            byte[] file = File.ReadAllBytes(path);
            Assert.True(file.AsSpan(0, 8).SequenceEqual(Signature), $"PNG inválido: {path}");
            int offset = 8;
            int width = 0, height = 0, bitDepth = 0, colorType = 0;
            using var idat = new MemoryStream();
            while (offset + 8 <= file.Length)
            {
                int length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(offset, 4));
                string type = System.Text.Encoding.ASCII.GetString(file, offset + 4, 4);
                offset += 8;
                if (type == "IHDR")
                {
                    width = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(offset, 4));
                    height = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(offset + 4, 4));
                    bitDepth = file[offset + 8];
                    colorType = file[offset + 9];
                }
                else if (type == "IDAT")
                {
                    idat.Write(file, offset, length);
                }
                else if (type == "IEND") break;
                offset += length + 4;
            }
            Assert.Equal(6, colorType);
            Assert.Equal(8, bitDepth);
            int stride = width * 4;
            byte[] compressed = idat.ToArray();
            using var input = new ZLibStream(new MemoryStream(compressed), CompressionMode.Decompress);
            byte[] raw = new byte[(stride + 1) * height];
            input.ReadExactly(raw);
            byte[] pixels = new byte[stride * height];
            for (int y = 0; y < height; y++)
            {
                int rawOffset = y * (stride + 1);
                int filter = raw[rawOffset];
                int row = y * stride;
                for (int x = 0; x < stride; x++)
                {
                    int left = x >= 4 ? pixels[row + x - 4] : 0;
                    int up = y > 0 ? pixels[row - stride + x] : 0;
                    int upLeft = y > 0 && x >= 4 ? pixels[row - stride + x - 4] : 0;
                    int value = raw[rawOffset + 1 + x];
                    value = filter switch
                    {
                        0 => value,
                        1 => value + left,
                        2 => value + up,
                        3 => value + ((left + up) / 2),
                        4 => value + Paeth(left, up, upLeft),
                        _ => throw new InvalidDataException($"Filtro PNG desconhecido: {filter}."),
                    };
                    pixels[row + x] = (byte)value;
                }
            }
            return new Png { Width = width, Height = height, BitDepth = bitDepth, ColorType = colorType, Pixels = pixels };
        }

        private static int Paeth(int a, int b, int c)
        {
            int p = a + b - c;
            int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
        }

        public int CountVisibleDifferences(Png other, int minimumAlpha = 1)
        {
            Assert.Equal(Width, other.Width);
            Assert.Equal(Height, other.Height);
            int count = 0;
            for (int i = 0; i < Pixels.Length; i += 4)
            {
                bool visible = Pixels[i + 3] >= minimumAlpha || other.Pixels[i + 3] >= minimumAlpha;
                if (!visible) continue;
                if (!Pixels.AsSpan(i, 4).SequenceEqual(other.Pixels.AsSpan(i, 4))) count++;
            }
            return count;
        }

        public bool ContainsColor(byte r, byte g, byte b)
        {
            for (int i = 0; i < Pixels.Length; i += 4)
                if (Pixels[i + 3] != 0 && Pixels[i] == r && Pixels[i + 1] == g && Pixels[i + 2] == b)
                    return true;
            return false;
        }
    }
}
