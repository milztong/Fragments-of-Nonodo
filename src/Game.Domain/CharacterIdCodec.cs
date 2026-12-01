using System;

namespace StickCardRoguelike.Domain;

/// <summary>
/// Owns the stable serialized representation of characters and the migration aliases
/// from the two class names used by early prototypes.
/// </summary>
public static class CharacterIdCodec
{
    public static bool TryParse(string? value, out CharacterId characterId)
    {
        if (string.Equals(value, "Swordsman", StringComparison.OrdinalIgnoreCase))
        {
            characterId = CharacterId.Rain;
            return true;
        }

        if (string.Equals(value, "DarkMage", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "Dark Mage", StringComparison.OrdinalIgnoreCase))
        {
            characterId = CharacterId.Lasswell;
            return true;
        }

        return Enum.TryParse(value, true, out characterId) &&
            Enum.IsDefined(typeof(CharacterId), characterId);
    }

    public static CharacterId ParseRequired(string? value, string fieldName)
    {
        if (!TryParse(value, out CharacterId characterId))
        {
            throw new InvalidOperationException(
                $"Unknown {fieldName} value '{value}'.");
        }

        return characterId;
    }
}
