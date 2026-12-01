using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Content;

public enum CharacterPresentationFamily
{
    Blade,
    Magic
}

public sealed class CharacterDefinition
{
    public CharacterDefinition(
        CharacterId id,
        string displayName,
        CharacterPresentationFamily presentationFamily,
        WeaponClassId defaultWeaponClassId)
    {
        if (!Enum.IsDefined(typeof(CharacterId), id))
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("A display name is required.", nameof(displayName));
        }

        if (!Enum.IsDefined(typeof(CharacterPresentationFamily), presentationFamily))
        {
            throw new ArgumentOutOfRangeException(nameof(presentationFamily));
        }

        if (defaultWeaponClassId.IsEmpty)
        {
            throw new ArgumentException("A default weapon class is required.", nameof(defaultWeaponClassId));
        }

        Id = id;
        DisplayName = displayName.Trim();
        PresentationFamily = presentationFamily;
        DefaultWeaponClassId = defaultWeaponClassId;
    }

    public CharacterId Id { get; }
    public string DisplayName { get; }
    public CharacterPresentationFamily PresentationFamily { get; }
    public WeaponClassId DefaultWeaponClassId { get; }
}

/// <summary>
/// Single source of truth for the playable character roster. Character-specific decks,
/// sprites and animation recipes can be attached without changing combat rules.
/// </summary>
public static class CharacterRoster
{
    private static readonly IReadOnlyDictionary<CharacterId, CharacterDefinition> ById;

    static CharacterRoster()
    {
        CharacterDefinition[] definitions =
        {
            Blade(CharacterId.Rain), Blade(CharacterId.Lasswell), Magic(CharacterId.Fina),
            Magic(CharacterId.Sakura), Magic(CharacterId.Nichol), Blade(CharacterId.Charlotte),
            Blade(CharacterId.Lightning), Blade(CharacterId.Jake), Blade(CharacterId.Cloud),
            Magic(CharacterId.Terra), Magic(CharacterId.Physalis), Blade(CharacterId.Zidane),
            Blade(CharacterId.Akstar), Blade(CharacterId.Tidus), Blade(CharacterId.Tifa),
            Blade(CharacterId.Elena), Blade(CharacterId.Raegen), Magic(CharacterId.Shantotto),
            Blade(CharacterId.Cecil), Blade(CharacterId.Aileen), Blade(CharacterId.Rikku),
            Blade(CharacterId.Balthier), Blade(CharacterId.Sephiroth), Blade(CharacterId.Noctis),
            Magic(CharacterId.Yuna), Magic(CharacterId.Aerith), Blade(CharacterId.Squall),
            Blade(CharacterId.Firion), Blade(CharacterId.OnionKnight, "Onion Knight"),
            Blade(CharacterId.Kain), Magic(CharacterId.Rydia), Magic(CharacterId.Vivi),
            Blade(CharacterId.Bartz), Blade(CharacterId.Sora), Magic(CharacterId.Lunafreya),
            Magic(CharacterId.Sol), Blade(CharacterId.Lid), Blade(CharacterId.Ramza),
            Magic(CharacterId.Ace), Blade(CharacterId.Fryevia)
        };

        CharacterId[] enumValues = (CharacterId[])Enum.GetValues(typeof(CharacterId));
        if (definitions.Select(value => value.Id).Distinct().Count() != enumValues.Length)
        {
            throw new InvalidOperationException(
                "The character roster must define every CharacterId exactly once.");
        }

        All = new ReadOnlyCollection<CharacterDefinition>(definitions);
        ById = new ReadOnlyDictionary<CharacterId, CharacterDefinition>(
            definitions.ToDictionary(value => value.Id));
    }

    public static IReadOnlyList<CharacterDefinition> All { get; }

    public static CharacterDefinition GetRequired(CharacterId id)
    {
        if (!ById.TryGetValue(id, out CharacterDefinition? definition))
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        return definition;
    }

    public static string DisplayName(CharacterId id) => GetRequired(id).DisplayName;

    private static CharacterDefinition Blade(CharacterId id, string? displayName = null) =>
        new(
            id,
            displayName ?? id.ToString(),
            CharacterPresentationFamily.Blade,
            WeaponClassIds.OneHandedSword);

    private static CharacterDefinition Magic(CharacterId id, string? displayName = null) =>
        new(
            id,
            displayName ?? id.ToString(),
            CharacterPresentationFamily.Magic,
            WeaponClassIds.Staff);
}
