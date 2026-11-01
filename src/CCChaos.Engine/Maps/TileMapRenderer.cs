using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Engine.Maps;

/// <summary>Empresta mapa e texturas do ContentManager; não possui recursos nem exige descarte.</summary>
public sealed class TileMapRenderer
{
    private readonly TileMap _map;
    private readonly Texture2D[] _textures;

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
    /// </summary>
    public int DrawLayer(SpriteRenderer renderer, Camera2D camera, Point viewportSize, RenderLayer renderLayer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(camera);
        if (!Enum.IsDefined(renderLayer)) throw new ArgumentOutOfRangeException(nameof(renderLayer));
        Rectangle bounds = _map.GetVisibleTileBounds(camera.DrawPosition, viewportSize);
        int drawn = 0;
        for (int i = 0; i < _map.Layers.Count; i++)
        {
            TileLayer layer = _map.Layers[i];
            if (!layer.Visible || layer.Opacity == 0 || layer.RenderLayer != renderLayer) continue;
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
}
