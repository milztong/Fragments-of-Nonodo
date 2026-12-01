using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public readonly struct CardTag : IEquatable<CardTag>
{
    private const int MaximumLength = 64;

    public CardTag(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumLength ||
            value.Any(character =>
                !(char.IsLower(character) || char.IsDigit(character) || character == '-')))
        {
            throw new ArgumentException(
                "A card tag must use lowercase letters, digits or hyphens.",
                nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    public bool Equals(CardTag other) =>
        string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is CardTag other && Equals(other);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(Value ?? string.Empty);

    public override string ToString() => Value;

    public static bool operator ==(CardTag left, CardTag right) => left.Equals(right);

    public static bool operator !=(CardTag left, CardTag right) => !left.Equals(right);
}

public static class CardTags
{
    public static CardTag Precision { get; } = new("precision");
    public static CardTag Forceful { get; } = new("forceful");
    public static CardTag MultiHit { get; } = new("multi-hit");
    public static CardTag Toxic { get; } = new("toxic");
    public static CardTag Vampiric { get; } = new("vampiric");
    public static CardTag Recovery { get; } = new("recovery");
}

public sealed class CardDefinition
{
    public CardDefinition(string id, string displayName, AttackType attackType, int damage)
        : this(
            id,
            displayName,
            attackType,
            new[] { CardEffectDefinition.DirectDamage(damage) })
    {
    }

    public CardDefinition(
        string id,
        string displayName,
        AttackType attackType,
        IEnumerable<CardEffectDefinition> effects)
        : this(
            id,
            displayName,
            CardPlayArea.Attack,
            attackType,
            null,
            effects,
            Array.Empty<CardTag>())
    {
    }

    public CardDefinition(
        string id,
        string displayName,
        AttackType attackType,
        IEnumerable<CardEffectDefinition> effects,
        IEnumerable<CardTag> tags)
        : this(id, displayName, CardPlayArea.Attack, attackType, null, effects, tags)
    {
    }

    private CardDefinition(
        string id,
        string displayName,
        CardPlayArea playArea,
        AttackType? attackType,
        DefenseType? defenseType,
        IEnumerable<CardEffectDefinition> effects,
        IEnumerable<CardTag> tags)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A card definition requires an id.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("A card definition requires a display name.", nameof(displayName));
        }

        if (effects is null)
        {
            throw new ArgumentNullException(nameof(effects));
        }

        if (tags is null)
        {
            throw new ArgumentNullException(nameof(tags));
        }

        var effectList = new List<CardEffectDefinition>();
        foreach (CardEffectDefinition effect in effects)
        {
            effectList.Add(effect ?? throw new ArgumentException(
                "A card definition cannot contain a null effect.",
                nameof(effects)));
        }

        if (effectList.Count == 0)
        {
            throw new ArgumentException(
                "A card definition requires at least one effect.",
                nameof(effects));
        }

        ValidatePlacement(playArea, attackType, defenseType, effectList);

        CardTag[] tagList = tags.ToArray();
        if (tagList.Any(tag => string.IsNullOrEmpty(tag.Value)) ||
            tagList.Distinct().Count() != tagList.Length)
        {
            throw new ArgumentException("Card tags must be valid and unique.", nameof(tags));
        }

        Id = id;
        DisplayName = displayName;
        PlayArea = playArea;
        AttackType = attackType;
        DefenseType = defenseType;
        Effects = new ReadOnlyCollection<CardEffectDefinition>(effectList);
        Tags = new ReadOnlyCollection<CardTag>(tagList);
        Damage = CalculateDirectDamage(effectList);
    }

    public string Id { get; }
    public string DisplayName { get; }
    public CardPlayArea PlayArea { get; }
    public AttackType? AttackType { get; }
    public DefenseType? DefenseType { get; }
    public int Damage { get; }
    public IReadOnlyList<CardEffectDefinition> Effects { get; }
    public IReadOnlyList<CardTag> Tags { get; }

    public static CardDefinition Defense(
        string id,
        string displayName,
        DefenseType defenseType,
        IEnumerable<CardEffectDefinition> effects)
    {
        return new CardDefinition(
            id,
            displayName,
            CardPlayArea.Defense,
            null,
            defenseType,
            effects,
            Array.Empty<CardTag>());
    }

    private static int CalculateDirectDamage(IEnumerable<CardEffectDefinition> effects)
    {
        int damage = 0;
        foreach (CardEffectDefinition effect in effects)
        {
            if (effect.Type == CardEffectType.DirectDamage ||
                effect.Type == CardEffectType.BonusDamage)
            {
                damage = checked(damage + effect.Amount);
            }
        }

        return damage;
    }

    private static void ValidatePlacement(
        CardPlayArea playArea,
        AttackType? attackType,
        DefenseType? defenseType,
        IReadOnlyList<CardEffectDefinition> effects)
    {
        if (playArea == CardPlayArea.Attack)
        {
            if (!attackType.HasValue || defenseType.HasValue)
            {
                throw new ArgumentException("An attack card requires only an attack type.");
            }

            foreach (CardEffectDefinition effect in effects)
            {
                if (effect.Type == CardEffectType.Shield)
                {
                    throw new ArgumentException("A shield effect requires a defense card.");
                }
            }

            return;
        }

        if (playArea == CardPlayArea.Defense)
        {
            if (attackType.HasValue || !defenseType.HasValue)
            {
                throw new ArgumentException("A defense card requires only a defense type.");
            }

            if (effects.Count != 1 || effects[0].Type != CardEffectType.Shield)
            {
                throw new ArgumentException(
                    "The current prototype requires exactly one shield effect on a defense card.");
            }

            return;
        }

        throw new ArgumentOutOfRangeException(nameof(playArea));
    }
}

public sealed class CardInstance
{
    public CardInstance(string instanceId, CardDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
        {
            throw new ArgumentException("A card instance requires an id.", nameof(instanceId));
        }

        InstanceId = instanceId;
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
    }

    public string InstanceId { get; }
    public CardDefinition Definition { get; }
}
