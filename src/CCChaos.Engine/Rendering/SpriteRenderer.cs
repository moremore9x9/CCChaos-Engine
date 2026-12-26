using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Engine.Rendering;

/// <summary>
/// Desenha mundo e UI nas coordenadas internas, rasterizando no destino de apresentação para
/// preservar os pixels lógicos em escalas reduzidas, e compõe no backbuffer.
/// Possui seus batches, target e pixel branco; empresta o device e todos os assets recebidos.
/// Deve ser usado e descartado no thread gráfico, antes do device.
/// </summary>
public sealed class SpriteRenderer : IDisposable
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly Point _internalSize;
    private SpriteBatch _spriteBatch = null!;
    private RenderTarget2D? _renderTarget;
    private Texture2D _whitePixel = null!;
    private RenderTarget2D? _lightMask;
    private Texture2D? _radial;
    private readonly bool _lightingEnabled;
    private bool _maskReady;
    private readonly BlendState? _accumulateLight;
    private readonly BlendState? _multiplyLight;

    public int VisibleLights { get; private set; }
    public int OwnedLightingResources => _lightMask is null ? 0 : 4;
    private ScalingMode _scalingMode;
    private Color _letterboxColor;
    private int _lastLayer;
    private bool _uiStarted;
    private float _uiScale = 1f;
    private bool _resourcesInvalid;
    private bool _disposed;
    private PassState _state;

    public PresentationLayout Layout { get; private set; }

    /// <summary>
    /// Compara o layout do último frame desenhado com o que seria usado agora. Quando falso,
    /// o host deve evitar ações de ponteiro até o próximo desenho publicar o novo layout.
    /// </summary>
    public bool IsLayoutCurrent(DisplayMetrics display)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return PresentationLayout.Calculate(_internalSize, display, _scalingMode).Equals(Layout);
    }

    public ScalingMode ScalingMode
    {
        get => _scalingMode;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Modo de escala desconhecido.");
            }

            if (_state != PassState.Idle)
            {
                throw new InvalidOperationException("Altere a escala entre frames.");
            }

            _scalingMode = value;
        }
    }

    public SpriteRenderer(GraphicsDevice graphicsDevice, RenderingSettings settings, bool enableLighting = false)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();
        _graphicsDevice = graphicsDevice;
        _internalSize = new Point(settings.InternalWidth, settings.InternalHeight);
        _scalingMode = settings.ScalingMode;
        _lightingEnabled = enableLighting;
        if (enableLighting)
        {
            _accumulateLight = new BlendState
            {
                ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.One,
                ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue,
            };
            _multiplyLight = new BlendState
            {
                ColorSourceBlend = Blend.DestinationColor, ColorDestinationBlend = Blend.Zero,
                ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue,
            };
        }
        try { RecreateResources(); }
        catch
        {
            _accumulateLight?.Dispose();
            _multiplyLight?.Dispose();
            throw;
        }
        _graphicsDevice.DeviceReset += OnDeviceReset;
    }

    /// <summary>
    /// Retorna false se não houver área desenhável. Nesse caso, nenhum passe deve ser iniciado.
    /// Redimensionar o backbuffer não altera a resolução interna.
    /// </summary>
    public bool BeginFrame(DisplayMetrics display, Color clearColor, Color letterboxColor)
        => BeginFrame(display, clearColor, letterboxColor, null, Color.White, [], 0);

    public bool BeginFrame(DisplayMetrics display, Color clearColor, Color letterboxColor,
        Camera2D? camera, Color ambient, ReadOnlySpan<Light2D> lights, float lightStrength)
    {
        RequireState(PassState.Idle);
        Layout = PresentationLayout.Calculate(_internalSize, display, _scalingMode);
        if (!Layout.IsDrawable)
        {
            return false;
        }

        if (_resourcesInvalid)
        {
            RecreateResources();
        }
        EnsureFrameTarget(new Point(Layout.Destination.Width, Layout.Destination.Height));

        _letterboxColor = letterboxColor;
        _lastLayer = -1;
        _uiStarted = false;
        _uiScale = 1f;
        VisibleLights = 0;
        _maskReady = camera is not null && _lightMask is not null && (ambient != Color.White || lightStrength > 0);
        if (_maskReady)
        {
            _graphicsDevice.SetRenderTarget(_lightMask);
            _graphicsDevice.Clear(ambient);
            if (lightStrength > 0)
            {
                _spriteBatch.Begin(blendState: _accumulateLight, samplerState: SamplerState.LinearClamp);
                int count = Math.Min(lights.Length, Light2D.MaximumPerFrame);
                for (int i = 0; i < count; i++)
                {
                    Light2D light = lights[i];
                    if (light.IsValid && light.TryProject(camera!, _internalSize, out Rectangle bounds))
                    {
                        _spriteBatch.Draw(_radial!, bounds, light.Color * (light.Intensity * lightStrength));
                        VisibleLights++;
                    }
                }
                _spriteBatch.End();
            }
        }
        _graphicsDevice.SetRenderTarget(_renderTarget!);
        _graphicsDevice.Clear(clearColor);
        _state = PassState.Frame;
        return true;
    }

    /// <summary>Multiplica o mundo já desenhado na escala do raster de destino.</summary>
    public void ComposeLighting()
    {
        RequireState(PassState.Frame);
        if (_uiStarted) throw new InvalidOperationException("Componha a luz antes da interface.");
        if (!_maskReady) return;
        Vector2 rasterScale = Layout.DestinationScale;
        _spriteBatch.Begin(blendState: _multiplyLight, samplerState: SamplerState.PointClamp,
            transformMatrix: Matrix.CreateScale(rasterScale.X, rasterScale.Y, 1f));
        _spriteBatch.Draw(_lightMask!, Vector2.Zero, Color.White);
        _spriteBatch.End();
        _maskReady = false;
    }

    public void BeginOverlay(Camera2D? camera = null)
    {
        RequireState(PassState.Frame);
        if (_uiStarted) throw new InvalidOperationException("Desenhe efeitos antes da interface.");
        Vector2 rasterScale = Layout.DestinationScale;
        Matrix presentation = Matrix.CreateScale(rasterScale.X, rasterScale.Y, 1f);
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp,
            transformMatrix: camera is null ? presentation : camera.GetRasterViewMatrix(rasterScale));
        _state = PassState.World;
    }

    public void DrawTransformedSprite(Texture2D texture, Vector2 position, Rectangle source, Color color,
        float rotation, Vector2 origin, Vector2 scale)
    {
        RequireState(PassState.World);
        _spriteBatch.Draw(texture, position, source, color, rotation, origin, scale, SpriteEffects.None, 0);
    }

    public void BeginWorld(Camera2D camera, RenderLayer layer)
    {
        RequireState(PassState.Frame);
        ArgumentNullException.ThrowIfNull(camera);
        if (!Enum.IsDefined(layer) || (int)layer <= _lastLayer || _uiStarted)
        {
            throw new InvalidOperationException("Execute camadas de mundo em ordem crescente, antes da UI.");
        }

        // Deferred preserva empates dentro da camada sem fila ou ordenação própria.
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp,
            transformMatrix: camera.GetRasterViewMatrix(Layout.DestinationScale));
        _lastLayer = (int)layer;
        _state = PassState.World;
    }

    /// <summary>
    /// Inicia o passe de UI. scale converte coordenadas lógicas para a resolução interna antes
    /// da escala física do destino; o passe de mundo e a câmera não são alterados. O valor 1
    /// preserva a geometria histórica. Fora de 100%, retângulos, ícones e posições de texto
    /// são alinhados ao pixel interno.
    /// </summary>
    public void BeginUi(float scale = 1f)
    {
        RequireState(PassState.Frame);
        if (_uiStarted)
        {
            throw new InvalidOperationException("O passe UI já foi executado neste frame.");
        }

        if (!float.IsFinite(scale) || scale <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), "A escala da UI deve ser finita e positiva.");
        }

        Vector2 rasterScale = Layout.DestinationScale;
        float scaleX = scale * rasterScale.X;
        float scaleY = scale * rasterScale.Y;
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp,
            transformMatrix: scaleX == 1f && scaleY == 1f ? null : Matrix.CreateScale(scaleX, scaleY, 1f));
        _uiScale = scale;
        _uiStarted = true;
        _state = PassState.Ui;
    }

    /// <summary>
    /// position usa coordenadas de mundo no passe World e internas no passe UI.
    /// Textura e fonte permanecem sob propriedade do chamador.
    /// </summary>
    public void DrawSprite(Texture2D texture, Vector2 position, Color color, Rectangle? sourceRectangle = null)
    {
        RequireDrawing();
        if (_state != PassState.Ui || _uiScale == 1f)
        {
            _spriteBatch.Draw(texture, position, sourceRectangle, color);
            return;
        }

        int sourceWidth = sourceRectangle?.Width ?? texture.Width;
        int sourceHeight = sourceRectangle?.Height ?? texture.Height;
        Vector2 drawScale = UiRasterSnap.SnapDrawScale(new Vector2(sourceWidth, sourceHeight), _uiScale);
        if (drawScale.X <= 0f || drawScale.Y <= 0f)
        {
            return;
        }

        _spriteBatch.Draw(texture, UiRasterSnap.SnapPosition(position, _uiScale), sourceRectangle, color,
            0f, Vector2.Zero, drawScale, SpriteEffects.None, 0f);
    }

    /// <summary>Desenha um recorte em um retângulo lógico com a mesma escala dos demais controles.</summary>
    public void DrawSprite(Texture2D texture, Rectangle destination, Color color, Rectangle? sourceRectangle = null)
    {
        RequireDrawing();
        if (_state != PassState.Ui || _uiScale == 1f)
        {
            _spriteBatch.Draw(texture, destination, sourceRectangle, color);
            return;
        }
        UiRasterRect snapped = UiRasterSnap.Snap(destination, _uiScale);
        if (snapped.Width <= 0 || snapped.Height <= 0) return;
        Vector2 size = snapped.LogicalSize(_uiScale);
        var sourceSize = new Vector2(sourceRectangle?.Width ?? texture.Width, sourceRectangle?.Height ?? texture.Height);
        _spriteBatch.Draw(texture, snapped.LogicalPosition(_uiScale), sourceRectangle, color, 0f,
            Vector2.Zero, size / sourceSize, SpriteEffects.None, 0f);
    }

    public void DrawRectangle(Rectangle bounds, Color color)
    {
        RequireDrawing();
        if (_state != PassState.Ui || _uiScale == 1f)
        {
            _spriteBatch.Draw(_whitePixel, bounds, color);
            return;
        }

        UiRasterRect snapped = UiRasterSnap.Snap(bounds, _uiScale);
        if (snapped.Width <= 0 || snapped.Height <= 0)
        {
            return;
        }

        _spriteBatch.Draw(_whitePixel, snapped.LogicalPosition(_uiScale), null, color, 0f, Vector2.Zero,
            snapped.LogicalSize(_uiScale), SpriteEffects.None, 0f);
    }

    public void DrawText(SpriteFont font, string text, Vector2 position, Color color)
    {
        RequireDrawing();
        _spriteBatch.DrawString(font, text, UiPosition(position), color);
    }

    /// <summary>Desenha texto com escala uniforme em relação ao tamanho declarado na fonte.</summary>
    public void DrawText(SpriteFont font, string text, Vector2 position, Color color, float scale)
    {
        if (!float.IsFinite(scale) || scale <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), "A escala do texto deve ser finita e positiva.");
        }
        if (scale == 1f)
        {
            DrawText(font, text, position, color);
            return;
        }
        RequireDrawing();
        _spriteBatch.DrawString(font, text, UiPosition(position), color, 0f, Vector2.Zero,
            scale, SpriteEffects.None, 0f);
    }

    public void DrawText(SpriteFont font, StringBuilder text, Vector2 position, Color color)
    {
        RequireDrawing();
        _spriteBatch.DrawString(font, text, UiPosition(position), color);
    }

    private Vector2 UiPosition(Vector2 position) =>
        _state == PassState.Ui && _uiScale != 1f ? UiRasterSnap.SnapPosition(position, _uiScale) : position;

    public void EndPass()
    {
        RequireDrawing();
        _spriteBatch.End();
        _state = PassState.Frame;
    }

    /// <summary>Captura diagnóstica do quadro após o fim dos passes, na resolução do destino.</summary>
    public void CaptureFrame(Stream stream)
    {
        RequireState(PassState.Frame);
        if (_renderTarget is null)
        {
            throw new InvalidOperationException("Nenhum quadro foi iniciado para captura.");
        }

        _graphicsDevice.SetRenderTarget(null);
        _renderTarget.SaveAsPng(stream, _renderTarget.Width, _renderTarget.Height);
    }

    public void EndFrame()
    {
        RequireState(PassState.Frame);
        if (_renderTarget is null)
        {
            throw new InvalidOperationException("Nenhum quadro foi iniciado para composição.");
        }

        _graphicsDevice.SetRenderTarget(null);
        _graphicsDevice.Clear(_letterboxColor);
        _spriteBatch.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp);
        _spriteBatch.Draw(_renderTarget, Layout.Destination, Color.White);
        _spriteBatch.End();
        _state = PassState.Idle;
    }

    private void OnDeviceReset(object? sender, EventArgs e) => _resourcesInvalid = true;

    private void EnsureFrameTarget(Point rasterSize)
    {
        if (rasterSize.X <= 0 || rasterSize.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rasterSize), "O raster de destino deve ser positivo.");
        }

        if (_renderTarget is not null
            && _renderTarget.Width == rasterSize.X && _renderTarget.Height == rasterSize.Y)
        {
            return;
        }

        RenderTarget2D created = new(_graphicsDevice, rasterSize.X, rasterSize.Y,
            false, SurfaceFormat.Color, DepthFormat.None);
        RenderTarget2D? previous = _renderTarget;
        _renderTarget = created;
        previous?.Dispose();
    }

    private void RecreateResources()
    {
        Texture2D? pixel = null;
        SpriteBatch? batch = null;
        RenderTarget2D? mask = null;
        Texture2D? radial = null;
        try
        {
            pixel = new Texture2D(_graphicsDevice, 1, 1);
            pixel.SetData(new[] { Color.White });
            batch = new SpriteBatch(_graphicsDevice);
            if (_lightingEnabled)
            {
                mask = new RenderTarget2D(_graphicsDevice, _internalSize.X, _internalSize.Y,
                    false, SurfaceFormat.Color, DepthFormat.None);
                const int size = 64;
                radial = new Texture2D(_graphicsDevice, size, size);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 offset = new((x + 0.5f) * 2 / size - 1, (y + 0.5f) * 2 / size - 1);
                        pixels[y * size + x] = Color.White * Light2D.RadialFalloff(offset.LengthSquared());
                    }
                radial.SetData(pixels);
            }
        }
        catch
        {
            radial?.Dispose();
            mask?.Dispose();
            batch?.Dispose();
            pixel?.Dispose();
            throw;
        }

        _spriteBatch?.Dispose();
        _whitePixel?.Dispose();
        _renderTarget?.Dispose();
        _renderTarget = null;
        _lightMask?.Dispose();
        _radial?.Dispose();
        _lightMask = mask;
        _radial = radial;
        _spriteBatch = batch;
        _whitePixel = pixel;
        _resourcesInvalid = false;
    }

    private void RequireState(PassState state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_state != state)
        {
            throw new InvalidOperationException("A sequência de passes de renderização é inválida.");
        }
    }

    private void RequireDrawing()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_state is not (PassState.World or PassState.Ui))
        {
            throw new InvalidOperationException("Inicie um passe antes de desenhar.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _graphicsDevice.DeviceReset -= OnDeviceReset;
        if (_state != PassState.Idle && !_graphicsDevice.IsDisposed)
        {
            _graphicsDevice.SetRenderTarget(null);
        }

        _spriteBatch.Dispose();
        _whitePixel.Dispose();
        _renderTarget?.Dispose();
        _renderTarget = null;
        _lightMask?.Dispose();
        _radial?.Dispose();
        _accumulateLight?.Dispose();
        _multiplyLight?.Dispose();
        _lightMask = null;
        _disposed = true;
    }

    private enum PassState
    {
        Idle,
        Frame,
        World,
        Ui,
    }
}
