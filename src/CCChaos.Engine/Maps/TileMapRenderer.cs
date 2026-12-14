using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Engine.Maps;

/// <summary>Empresta mapa e texturas do ContentManager; não possui recursos nem exige descarte.</summary>
public sealed class TileMapRenderer
{
    private readonly TileMap _map;
    private readonly Texture2D[] _textures;

    /// <summary>Tamanho nativo de uma célula do mapa; consumidores usam para alinhar desenhos.</summary>
    public Point TileSize => _map.TileSize;

    /// <summary>Texturas seguem a ordem de TileMap.TileSets e devem corresponder às dimensões declaradas.</summary>
    public TileMapRenderer(TileMap map, IReadOnlyList<Texture2D> textures)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(textures);
        if (textures.Count != map.TileSets.Count) throw new ArgumentException("É necessária uma textura por tileset.", nameof(textures));
        _map = map;
        _textures = new Texture2D[textures.Count];
        for (int i = 0; i < textures.Count; i++)
        {
            Texture2D texture = textures[i];
            ArgumentNullException.ThrowIfNull(texture);
            if (texture.IsDisposed || new Point(texture.Width, texture.Height) != map.TileSets[i].Sheet.TextureSize)
                throw new ArgumentException("A textura não corresponde ao atlas declarado.", nameof(textures));
            _textures[i] = texture;
        }
    }

    /// <summary>
    /// Desenha somente células visíveis no passe World já aberto para a camada informada.
    /// Preserva a ordem do arquivo dentro desse grupo e retorna o número de tiles desenhados.
    /// Camadas com <see cref="TileLayer.IsDepthSorted"/> ficam fora do passe plano e são
    /// desenhadas pelo chamador, célula a célula, na lista ordenada por profundidade.
    /// </summary>
    public int DrawLayer(SpriteRenderer renderer, Camera2D camera, Point viewportSize, RenderLayer renderLayer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(camera);
        if (!Enum.IsDefined(renderLayer)) throw new ArgumentOutOfRangeException(nameof(renderLayer));
        Vector2 visibleWorldSize = camera.GetVisibleWorldSize(viewportSize);
        Rectangle bounds = _map.GetVisibleTileBounds(camera.DrawPosition, visibleWorldSize);
        int drawn = 0;
        for (int i = 0; i < _map.Layers.Count; i++)
        {
            TileLayer layer = _map.Layers[i];
            if (!layer.Visible || layer.Opacity == 0 || layer.IsDepthSorted
                || layer.RenderLayer != renderLayer) continue;
            Color tint = Color.White * layer.Opacity;
            for (int row = bounds.Top; row < bounds.Bottom; row++)
                for (int column = bounds.Left; column < bounds.Right; column++)
                {
                    uint gid = layer.GetTile(column, row);
                    int setIndex = _map.GetTileSetIndex(gid);
                    if (setIndex < 0) continue;
                    TileSet set = _map.TileSets[setIndex];
                    renderer.DrawSprite(_textures[setIndex], new Vector2(column * _map.TileSize.X, row * _map.TileSize.Y), tint,
                        set.Sheet.GetFrameRectangle((int)(gid - set.FirstGlobalId)));
                    drawn++;
                }
        }
        return drawn;
    }

    /// <summary>
    /// Desenha uma única célula da camada informada no passe World já aberto. Usado somente por
    /// camadas condicionais, cuja posição na composição é decidida pelo jogo. Uma célula vazia,
    /// camada oculta ou opacidade zero não produz desenho.
    /// </summary>
    public bool DrawTileCell(SpriteRenderer renderer, TileLayer layer, int column, int row)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(layer);
        if (!Owns(layer)) throw new ArgumentException("A camada não pertence a este mapa.", nameof(layer));
        if (!layer.Visible || layer.Opacity == 0) return false;
        uint gid = layer.GetTile(column, row);
        int setIndex = _map.GetTileSetIndex(gid);
        if (setIndex < 0) return false;
        TileSet set = _map.TileSets[setIndex];
        renderer.DrawSprite(_textures[setIndex], new Vector2(column * _map.TileSize.X, row * _map.TileSize.Y),
            Color.White * layer.Opacity, set.Sheet.GetFrameRectangle((int)(gid - set.FirstGlobalId)));
        return true;
    }

    /// <summary>
    /// Desenha uma célula da camada em um destino arbitrário. O recorte de origem continua nativo;
    /// o jogo usa a escala inteira para apresentar composições menores sem editar o atlas.
    /// </summary>
    public bool DrawTileCell(SpriteRenderer renderer, TileLayer layer, int column, int row, Rectangle destination)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(layer);
        if (!Owns(layer)) throw new ArgumentException("A camada não pertence a este mapa.", nameof(layer));
        if (!layer.Visible || layer.Opacity == 0) return false;
        uint gid = layer.GetTile(column, row);
        int setIndex = _map.GetTileSetIndex(gid);
        if (setIndex < 0) return false;
        TileSet set = _map.TileSets[setIndex];
        renderer.DrawSprite(_textures[setIndex], destination, Color.White * layer.Opacity,
            set.Sheet.GetFrameRectangle((int)(gid - set.FirstGlobalId)));
        return true;
    }

    /// <summary>Desenha uma célula autorada girada ao redor de um pivô de mundo.</summary>
    public void DrawRotatedCell(SpriteRenderer renderer, TileLayer layer, int column, int row,
        Vector2 pivot, Vector2 offset, float angle, Color color)
    {
        uint gid = layer.GetTile(column, row);
        int setIndex = _map.GetTileSetIndex(gid);
        if (setIndex < 0) return;
        TileSet set = _map.TileSets[setIndex];
        Vector2 topLeft = new(column * _map.TileSize.X, row * _map.TileSize.Y);
        renderer.DrawTransformedSprite(_textures[setIndex], pivot + offset,
            set.Sheet.GetFrameRectangle((int)(gid - set.FirstGlobalId)), color * layer.Opacity,
            angle, pivot - topLeft, Vector2.One);
    }

    private bool Owns(TileLayer layer)
    {
        for (int i = 0; i < _map.Layers.Count; i++)
            if (ReferenceEquals(_map.Layers[i], layer)) return true;
        return false;
    }
}
