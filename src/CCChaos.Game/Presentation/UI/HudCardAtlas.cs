using CCChaos.Game.Calendar;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Contrato do atlas original provisório do cartão superior do HUD (data, estação, clima,
/// horário e ouro). São 16 células 16×16 (8 colunas × 2 linhas, 128×32 px): cinco climas,
/// quatro estações e uma moeda; as demais células ficam transparentes. O texto é desenhado
/// pela fonte do jogo, não pelo atlas.
/// </summary>
internal static class HudCardAtlas
{
    public const string TextureAsset = "Sprites/UI/HudCard";
    public const int TextureWidth = 128;
    public const int TextureHeight = 32;
    public const int CellSize = 16;
    public const int Columns = 8;
    public const int Rows = 2;
    public const int FrameCount = Columns * Rows;

    public const int Sunny = 0;
    public const int Rain = 1;
    public const int Wind = 2;
    public const int Storm = 3;
    public const int Snow = 4;
    public const int Spring = 5;
    public const int Summer = 6;
    public const int Autumn = 7;
    public const int Winter = 8;
    public const int Coin = 9;

    public static Rectangle Cell(int frame)
    {
        if ((uint)frame >= FrameCount) throw new ArgumentOutOfRangeException(nameof(frame));
        return new Rectangle(frame % Columns * CellSize, frame / Columns * CellSize,
            CellSize, CellSize);
    }

    public static int WeatherFrame(WeatherKind weather) => weather switch
    {
        WeatherKind.Sunny => Sunny,
        WeatherKind.Rain => Rain,
        WeatherKind.Wind => Wind,
        WeatherKind.Storm => Storm,
        WeatherKind.Snow => Snow,
        _ => throw new ArgumentOutOfRangeException(nameof(weather)),
    };

    public static int SeasonFrame(int seasonIndex) => seasonIndex switch
    {
        0 => Spring,
        1 => Summer,
        2 => Autumn,
        3 => Winter,
        _ => throw new ArgumentOutOfRangeException(nameof(seasonIndex)),
    };
}
