namespace CCChaos.Game.Farming;

/// <summary>
/// Ponto único de consulta do nível de Agricultura enquanto a Fase 33 não implementa XP,
/// níveis e profissões. O fallback é zero; buffs/profissões futuros entram aqui, não na
/// fórmula de qualidade.
/// </summary>
internal static class FarmingSkill
{
    public const int DefaultLevel = 0;
    public static int Level => DefaultLevel;
}
