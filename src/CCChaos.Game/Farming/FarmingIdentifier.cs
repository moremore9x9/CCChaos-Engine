namespace CCChaos.Game.Farming;

/// <summary>
/// Formato estável dos IDs autorados. IDs começam com letra minúscula e usam apenas
/// letras ASCII, dígitos e, quando permitido, pontos entre segmentos.
/// </summary>
internal static class FarmingIdentifier
{
    public const int MaximumLength = 64;

    public static bool IsValid(string? value, bool allowDot = false)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumLength) return false;
        if (!char.IsAsciiLetterLower(value[0])) return false;
        bool previousDot = false;
        foreach (char character in value)
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                previousDot = false;
                continue;
            }
            if (allowDot && character == '.')
            {
                if (previousDot) return false;
                previousDot = true;
                continue;
            }
            return false;
        }
        return !previousDot;
    }
}
