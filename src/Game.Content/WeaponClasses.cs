using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Content;

/// <summary>
/// Stable, serialization-safe identity of a weapon class. Unlike an enum, this value can
/// accept classes added by future content updates without recompiling every consumer.
/// </summary>
public readonly struct WeaponClassId : IEquatable<WeaponClassId>
{
    public const int MaximumLength = 64;
    private readonly string? value;

    public WeaponClassId(string value)
    {
        if (!IsValid(value))
        {
            throw new ArgumentException(
                "A weapon class id must be a lower-case dotted or hyphenated identifier.",
                nameof(value));
        }

        this.value = value;
    }

    public string Value => value ?? string.Empty;
    public bool IsEmpty => string.IsNullOrEmpty(value);

    public static bool TryCreate(string? value, out WeaponClassId id)
    {
        if (!IsValid(value))
        {
            id = default;
            return false;
        }

        id = new WeaponClassId(value!);
        return true;
    }

    public bool Equals(WeaponClassId other) =>
        string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) =>
        obj is WeaponClassId other && Equals(other);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(Value);

    public override string ToString() => Value;

    public static bool operator ==(WeaponClassId left, WeaponClassId right) => left.Equals(right);
    public static bool operator !=(WeaponClassId left, WeaponClassId right) => !left.Equals(right);

    private static bool IsValid(string? candidate)
    {
        if (string.IsNullOrEmpty(candidate) || candidate.Length > MaximumLength ||
            candidate[0] < 'a' || candidate[0] > 'z')
        {
            return false;
        }

        bool previousWasSeparator = false;
        foreach (char character in candidate)
        {
            bool separator = character is '.' or '-';
            bool supported = separator ||
                character is >= 'a' and <= 'z' ||
                character is >= '0' and <= '9';
            if (!supported || (separator && previousWasSeparator))
            {
                return false;
            }

            previousWasSeparator = separator;
        }

        return !previousWasSeparator;
    }
}

/// <summary>
/// Finite technical capabilities of the current stick-figure rig. Many weapon classes can
/// share a rig profile; adding a class therefore does not require another code branch.
/// </summary>
public enum WeaponRigProfile
{
    Blade,
    HeavyBlade,
    FocusStaff
}

public sealed class WeaponClassDefinition
{
    public const int MaximumDescriptionLength = 240;

    public WeaponClassDefinition(
        WeaponClassId id,
        string displayName,
        WeaponRigProfile rigProfile,
        string animationProfileId,
        string generationShapeDescription,
        IEnumerable<CharacterId> compatibleCharacterIds)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException("A weapon class id is required.", nameof(id));
        }

        Id = id;
        DisplayName = RequireText(displayName, nameof(displayName), 80);
        if (!Enum.IsDefined(typeof(WeaponRigProfile), rigProfile))
        {
            throw new ArgumentOutOfRangeException(nameof(rigProfile));
        }

        RigProfile = rigProfile;
        AnimationProfileId = new WeaponClassId(animationProfileId).Value;
        GenerationShapeDescription = RequireText(
            generationShapeDescription,
            nameof(generationShapeDescription),
            MaximumDescriptionLength);

        if (compatibleCharacterIds is null)
        {
            throw new ArgumentNullException(nameof(compatibleCharacterIds));
        }

        CharacterId[] classes = compatibleCharacterIds.Distinct().ToArray();
        if (classes.Length == 0 || classes.Any(value => !Enum.IsDefined(typeof(CharacterId), value)))
        {
            throw new ArgumentException(
                "At least one valid compatible character id is required.",
                nameof(compatibleCharacterIds));
        }

        CompatibleCharacterIds = new ReadOnlyCollection<CharacterId>(classes);
    }

    public WeaponClassId Id { get; }
    public string DisplayName { get; }
    public WeaponRigProfile RigProfile { get; }
    public string AnimationProfileId { get; }
    public string GenerationShapeDescription { get; }
    public IReadOnlyList<CharacterId> CompatibleCharacterIds { get; }

    public bool Supports(CharacterId characterId) =>
        CompatibleCharacterIds.Contains(characterId);

    private static string RequireText(string value, string parameterName, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maximumLength ||
            value.Any(char.IsControl))
        {
            throw new ArgumentException("Weapon class text is invalid.", parameterName);
        }

        return value.Trim();
    }
}

public static class WeaponClassIds
{
    public static readonly WeaponClassId OneHandedSword =
        new("weapon.one-handed-sword");
    public static readonly WeaponClassId Greatsword =
        new("weapon.greatsword");
    public static readonly WeaponClassId Staff =
        new("weapon.staff");
}

public static class WeaponAnimationProfileIds
{
    public const string OneHandedSword = "animation.sword-one-handed";
    public const string Greatsword = "animation.sword-greatsword";
    public const string StaffCasting = "animation.staff-casting";
}

/// <summary>
/// Versioned built-in content. A future external catalog can construct the same definitions
/// and reuse an existing rig profile while preserving stable weapon class ids in save data.
/// </summary>
public sealed class WeaponClassCatalog
{
    public const int CurrentVersion = 1;
    private readonly IReadOnlyDictionary<WeaponClassId, WeaponClassDefinition> definitions;

    public WeaponClassCatalog(int version, IEnumerable<WeaponClassDefinition> definitions)
    {
        if (version <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(version));
        }

        if (definitions is null)
        {
            throw new ArgumentNullException(nameof(definitions));
        }

        WeaponClassDefinition[] entries = definitions.ToArray();
        if (entries.Length == 0 || entries.Any(definition => definition is null))
        {
            throw new ArgumentException(
                "A weapon class catalog requires definitions.",
                nameof(definitions));
        }

        if (entries.Select(definition => definition.Id).Distinct().Count() != entries.Length)
        {
            throw new ArgumentException(
                "A weapon class catalog cannot contain duplicate ids.",
                nameof(definitions));
        }

        Version = version;
        this.definitions = new ReadOnlyDictionary<WeaponClassId, WeaponClassDefinition>(
            entries.ToDictionary(definition => definition.Id));
        All = new ReadOnlyCollection<WeaponClassDefinition>(entries);
    }

    public static WeaponClassCatalog BuiltIn { get; } = CreateBuiltIn();

    public int Version { get; }
    public IReadOnlyCollection<WeaponClassDefinition> All { get; }

    public bool TryGet(WeaponClassId id, out WeaponClassDefinition definition)
    {
        if (definitions.TryGetValue(id, out WeaponClassDefinition? found))
        {
            definition = found;
            return true;
        }

        definition = null!;
        return false;
    }

    public WeaponClassDefinition GetRequired(WeaponClassId id)
    {
        if (!TryGet(id, out WeaponClassDefinition definition))
        {
            throw new KeyNotFoundException($"Weapon class '{id}' is not installed.");
        }

        return definition;
    }

    private static WeaponClassCatalog CreateBuiltIn()
    {
        CharacterId[] bladeCharacters = CharacterRoster.All
            .Where(character =>
                character.PresentationFamily == CharacterPresentationFamily.Blade)
            .Select(character => character.Id)
            .ToArray();
        CharacterId[] magicCharacters = CharacterRoster.All
            .Where(character =>
                character.PresentationFamily == CharacterPresentationFamily.Magic)
            .Select(character => character.Id)
            .ToArray();

        var definitions = new[]
        {
            new WeaponClassDefinition(
                WeaponClassIds.OneHandedSword,
                "One-handed sword",
                WeaponRigProfile.Blade,
                WeaponAnimationProfileIds.OneHandedSword,
                "Exactly one complete medieval arming sword. Blade points straight upward. " +
                "Crossguard above a visible leather grip and pommel at bottom.",
                bladeCharacters),
            new WeaponClassDefinition(
                WeaponClassIds.Greatsword,
                "Greatsword",
                WeaponRigProfile.HeavyBlade,
                WeaponAnimationProfileIds.Greatsword,
                "Exactly one complete two-handed greatsword. Long blade points straight upward. " +
                "Wide crossguard above a long leather grip and pommel at bottom.",
                bladeCharacters),
            new WeaponClassDefinition(
                WeaponClassIds.Staff,
                "Staff",
                WeaponRigProfile.FocusStaff,
                WeaponAnimationProfileIds.StaffCasting,
                "Exactly one complete magic staff. Ornamental head at top. " +
                "Long straight shaft ends in a small grip at bottom.",
                magicCharacters)
        };

        return new WeaponClassCatalog(CurrentVersion, definitions);
    }
}
