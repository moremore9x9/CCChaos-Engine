namespace CCChaos.Game;

/// <summary>Limites e passo da escala da interface, compartilhados por configuração, estado e testes.</summary>
internal static class DemoUiScale
{
    public const int MinPercent = 75;
    public const int MaxPercent = 150;
    public const int Step = 5;

    public static bool IsValid(int percent) =>
        percent is >= MinPercent and <= MaxPercent && percent % Step == 0;
}
