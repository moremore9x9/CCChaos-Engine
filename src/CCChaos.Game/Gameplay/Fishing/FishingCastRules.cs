using Microsoft.Xna.Framework;

namespace CCChaos.Game.Fishing;

/// <summary>
/// Regras puras do lançamento carregado, adaptadas do comportamento do Stardew Valley:
/// a força sobe de 0 a 1 em 1 s, desce de 1 a 0 no segundo seguinte e reinicia o ciclo;
/// a distância máxima é o alcance da vara, com mínimo de 2 tiles como no jogo original.
/// </summary>
internal static class FishingCastRules
{
    public const double PowerOneWaySeconds = 1.0;
    public const float MaxPowerThreshold = 0.99f;
    public const int MinimumCastTiles = 2;
    public const double BobberShakeStepSeconds = 0.05;

    public static float EvaluatePower(TimeSpan held)
    {
        double seconds = Math.Max(0.0, held.TotalSeconds);
        double cycle = seconds % (PowerOneWaySeconds * 2.0);
        double phase = cycle / PowerOneWaySeconds;
        double power = phase <= 1.0 ? phase : 2.0 - phase;
        return (float)Math.Clamp(power, 0.0, 1.0);
    }

    public static bool IsMaxPower(float power) => power > MaxPowerThreshold;

    public static int ResolveDistanceTiles(double power, int reach)
    {
        if (reach <= 0) return 0;
        double clamped = Math.Clamp(power, 0.0, 1.0);
        int minimum = Math.Min(MinimumCastTiles, reach);
        double raw = Math.Max(minimum, clamped * reach);
        return Math.Clamp((int)Math.Floor(raw + 0.5), 1, reach);
    }

    /// <summary>
    /// Deslocamento determinístico do tremor da boia durante a janela de mordida.
    /// O passo fixo de 50 ms troca o offset em -1..1 nos dois eixos, sem relógio global.
    /// </summary>
    public static Point BobberShakeOffset(TimeSpan biteElapsed)
    {
        long step = biteElapsed <= TimeSpan.Zero
            ? 0
            : (long)(biteElapsed.TotalSeconds / BobberShakeStepSeconds);
        ulong hash = unchecked((ulong)step + 0x9E3779B97F4A7C15UL);
        hash ^= hash >> 30;
        hash *= 0xBF58476D1CE4E5B9UL;
        hash ^= hash >> 27;
        hash *= 0x94D049BB133111EBUL;
        hash ^= hash >> 31;
        int x = (int)(hash % 3) - 1;
        int y = (int)((hash >> 8) % 3) - 1;
        return new Point(x, y);
    }
}
