using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal sealed record PlayerProfile(int Version, string Name, string Farm, string Favorite, int Appearance)
{
    public const int MaximumLength = 24;
    private static readonly Color Copper = new(255, 190, 146);

    public static Color Tint(int appearance) => appearance == 1 ? Copper : Color.White;

    public void Validate()
    {
        if (Version != 1 || Appearance is < 0 or > 1 || !IsValid(Name, required: true)
            || !IsValid(Farm, required: true) || !IsValid(Favorite, required: false))
            throw new InvalidDataException("Perfil da partida inválido.");
    }

    public static bool IsValid(string? value, bool required) => value is not null && value.Length <= MaximumLength
        && (!required || !string.IsNullOrWhiteSpace(value))
        && value.All(IsAllowedCharacter);

    public static bool IsAllowedCharacter(char character) => character is >= ' ' and <= '~'
        || (character is >= 'À' and <= 'ÿ' && char.IsLetter(character));
}
