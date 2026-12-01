using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public sealed class AttackMove
{
    private AttackMove(
        AttackType type,
        IEnumerable<CardEffectDefinition> effects,
        IEnumerable<CardTag> tags,
        ActionSource source,
        string displayName,
        string? cardInstanceId,
        string? cardDefinitionId)
    {
        if (effects is null)
        {
            throw new ArgumentNullException(nameof(effects));
        }

        if (tags is null)
        {
            throw new ArgumentNullException(nameof(tags));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("A move requires a display name.", nameof(displayName));
        }

        var effectList = new List<CardEffectDefinition>();
        int damage = 0;
        foreach (CardEffectDefinition effect in effects)
        {
            if (effect is null)
            {
                throw new ArgumentException("A move cannot contain a null effect.", nameof(effects));
            }

            effectList.Add(effect);
            if (effect.Type == CardEffectType.DirectDamage)
            {
                damage = checked(damage + effect.Amount);
            }
        }

        if (effectList.Count == 0)
        {
            throw new ArgumentException("A move requires at least one effect.", nameof(effects));
        }

        Type = type;
        Damage = damage;
        Effects = new ReadOnlyCollection<CardEffectDefinition>(effectList);
        Tags = new ReadOnlyCollection<CardTag>(tags.Distinct().ToArray());
        Source = source;
        DisplayName = displayName;
        CardInstanceId = cardInstanceId;
        CardDefinitionId = cardDefinitionId;
    }

    public AttackType Type { get; }

    public int Damage { get; }

    public IReadOnlyList<CardEffectDefinition> Effects { get; }

    public IReadOnlyList<CardTag> Tags { get; }

    public ActionSource Source { get; }

    public string DisplayName { get; }

    public string? CardInstanceId { get; }

    public string? CardDefinitionId { get; }

    public static AttackMove Basic(AttackType type)
    {
        return new AttackMove(
            type,
            new[] { CardEffectDefinition.DirectDamage(BattleRules.BaseAttackDamage) },
            Array.Empty<CardTag>(),
            ActionSource.Basic,
            type.ToString(),
            null,
            null);
    }

    internal static AttackMove FromCard(CardInstance card)
    {
        if (card is null)
        {
            throw new ArgumentNullException(nameof(card));
        }

        return new AttackMove(
            card.Definition.AttackType ?? throw new InvalidOperationException(
                $"Card '{card.InstanceId}' is not an attack card."),
            card.Definition.Effects,
            card.Definition.Tags,
            ActionSource.StandardCard,
            card.Definition.DisplayName,
            card.InstanceId,
            card.Definition.Id);
    }

    internal static AttackMove FromRecording(
        AttackType type,
        IEnumerable<CardEffectDefinition> effects,
        ActionSource source,
        string displayName,
        string? cardInstanceId,
        IEnumerable<CardTag>? tags = null,
        string? cardDefinitionId = null)
    {
        return new AttackMove(
            type,
            effects,
            tags ?? Array.Empty<CardTag>(),
            source,
            displayName,
            cardInstanceId,
            cardDefinitionId);
    }

    public bool HasTag(CardTag tag) => Tags.Contains(tag);
}

public sealed class DefenseMove
{
    public DefenseMove(DefenseType type)
        : this(
            type,
            Array.Empty<CardEffectDefinition>(),
            ActionSource.Basic,
            type.ToString(),
            null,
            null)
    {
    }

    private DefenseMove(
        DefenseType type,
        IEnumerable<CardEffectDefinition> effects,
        ActionSource source,
        string displayName,
        string? cardInstanceId,
        string? cardDefinitionId)
    {
        if (effects is null)
        {
            throw new ArgumentNullException(nameof(effects));
        }

        var effectList = new List<CardEffectDefinition>();
        foreach (CardEffectDefinition effect in effects)
        {
            effectList.Add(effect ?? throw new ArgumentException(
                "A defense move cannot contain a null effect.",
                nameof(effects)));
        }

        if (source == ActionSource.StandardCard && effectList.Count == 0)
        {
            throw new ArgumentException("A defense card requires at least one effect.", nameof(effects));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("A move requires a display name.", nameof(displayName));
        }

        Type = type;
        Effects = new ReadOnlyCollection<CardEffectDefinition>(effectList);
        Source = source;
        DisplayName = displayName;
        CardInstanceId = cardInstanceId;
        CardDefinitionId = cardDefinitionId;
    }

    public DefenseType Type { get; }

    public IReadOnlyList<CardEffectDefinition> Effects { get; }

    public ActionSource Source { get; }

    public string DisplayName { get; }

    public string? CardInstanceId { get; }

    public string? CardDefinitionId { get; }

    internal static DefenseMove FromCard(CardInstance card)
    {
        if (card is null)
        {
            throw new ArgumentNullException(nameof(card));
        }

        return new DefenseMove(
            card.Definition.DefenseType ?? throw new InvalidOperationException(
                $"Card '{card.InstanceId}' is not a defense card."),
            card.Definition.Effects,
            ActionSource.StandardCard,
            card.Definition.DisplayName,
            card.InstanceId,
            card.Definition.Id);
    }

    internal static DefenseMove FromRecording(
        DefenseType type,
        IEnumerable<CardEffectDefinition> effects,
        ActionSource source,
        string displayName,
        string? cardInstanceId,
        string? cardDefinitionId = null)
    {
        return new DefenseMove(
            type,
            effects,
            source,
            displayName,
            cardInstanceId,
            cardDefinitionId);
    }
}
