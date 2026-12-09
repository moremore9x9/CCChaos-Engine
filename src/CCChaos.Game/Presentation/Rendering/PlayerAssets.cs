using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Engine.Animation;
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

// Agrupa assets emprestados e definições imutáveis da demo; Content continua sendo o único dono da textura.
internal sealed class PlayerAssets
{
    private readonly Dictionary<string, AnimationClip> _clips;
    public Texture2D Texture { get; }
    public SpriteSheet Sheet { get; }
    public AnimationClip this[string name] => _clips[name];

    private PlayerAssets(Texture2D texture, SpriteSheet sheet, Dictionary<string, AnimationClip> clips)
    {
        Texture = texture;
        Sheet = sheet;
        _clips = clips;
    }

    public static PlayerAssets Load(ContentManager content, string definitionPath = "Data/player-animation.json")
    {
        string path = Path.Combine(AppContext.BaseDirectory, definitionPath);
        try
        {
            using FileStream stream = File.OpenRead(path);
            Definition definition = ReadDocument(stream);
            Texture2D texture = content.Load<Texture2D>(definition.TextureAsset);
            var sheet = new SpriteSheet(new Point(texture.Width, texture.Height),
                new Point(definition.FrameWidth, definition.FrameHeight), definition.Margin, definition.Spacing);
            Dictionary<string, AnimationClip> clips = BuildClips(definition, sheet.FrameCount);
            return new PlayerAssets(texture, sheet, clips);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or JsonException or ArgumentException or ContentLoadException)
        {
            throw new InvalidDataException($"Não foi possível carregar a animação em '{path}': {exception.Message}", exception);
        }
    }

    /// <summary>Lê e valida a forma do JSON sem carregar textura.</summary>
    internal static Definition ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        Definition definition = JsonSerializer.Deserialize<Definition>(stream, options)
            ?? throw new JsonException("A definição está vazia.");
        ArgumentException.ThrowIfNullOrWhiteSpace(definition.TextureAsset);
        ArgumentNullException.ThrowIfNull(definition.Clips);
        return definition;
    }

    /// <summary>Valida clipes e clipes obrigatórios; os limites de quadro dependem do atlas quando conhecido.</summary>
    internal static Dictionary<string, AnimationClip> BuildClips(Definition definition, int? frameCount)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(definition.Clips);
        SpriteSheet.ValidateFrameGeometry(new Point(definition.FrameWidth, definition.FrameHeight),
            definition.Margin, definition.Spacing);
        var clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
        foreach ((string name, ClipDefinition clip) in definition.Clips)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(clip);
            ArgumentNullException.ThrowIfNull(clip.Frames);
            if (clip.FrameDurationMilliseconds <= 0)
                throw new JsonException($"Duração inválida no clip '{name}'.");
            foreach (int frame in clip.Frames)
                if (frame < 0 || (frameCount is int count && (uint)frame >= (uint)count))
                    throw new JsonException($"Frame {frame} fora do atlas no clip '{name}'.");
            clips.Add(name, new AnimationClip(clip.Frames,
                TimeSpan.FromTicks(clip.FrameDurationMilliseconds * (long)TimeSpan.TicksPerMillisecond), clip.Loop));
        }

        // Estes nomes são contrato do personagem da demo, não convenções impostas pela engine.
        string[] required = ["idleDown", "idleUp", "idleLeft", "idleRight", "walkDown", "walkUp", "walkLeft", "walkRight"];
        foreach (string name in required)
            if (!clips.ContainsKey(name)) throw new JsonException($"Falta o clip obrigatório '{name}'.");
        return clips;
    }

    internal sealed class Definition
    {
        public required string TextureAsset { get; init; }
        public required int FrameWidth { get; init; }
        public required int FrameHeight { get; init; }
        public required int Margin { get; init; }
        public required int Spacing { get; init; }
        public required Dictionary<string, ClipDefinition> Clips { get; init; }
    }

    internal sealed class ClipDefinition
    {
        public required int[] Frames { get; init; }
        public required int FrameDurationMilliseconds { get; init; }
        public required bool Loop { get; init; }
    }
}
