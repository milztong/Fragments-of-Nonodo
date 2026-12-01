using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StickCardRoguelike.Domain;

public enum CombatResolutionStage
{
    AttackTypeModification = 100,
    DefenseTypeModification = 200,
    CounterPrevention = 300,
    CounterCheck = 400,
    InitiativeChange = 500,
    ArmorBreak = 600,
    Shield = 700,
    DirectDamage = 800,
    BonusDamage = 900,
    LifeSteal = 1000,
    ReflectionDamage = 1100,
    SelfDamage = 1200,
    Status = 1300,
    Healing = 1400,
    DeathCheck = 1500,
    CardDiscard = 1600,
    CardDraw = 1700,
    RoundEnd = 1800
}

public static class CombatResolutionOrder
{
    private static readonly IReadOnlyList<CombatResolutionStage> OrderedStages =
        new ReadOnlyCollection<CombatResolutionStage>(new[]
        {
            CombatResolutionStage.AttackTypeModification,
            CombatResolutionStage.DefenseTypeModification,
            CombatResolutionStage.CounterPrevention,
            CombatResolutionStage.CounterCheck,
            CombatResolutionStage.InitiativeChange,
            CombatResolutionStage.ArmorBreak,
            CombatResolutionStage.Shield,
            CombatResolutionStage.DirectDamage,
            CombatResolutionStage.BonusDamage,
            CombatResolutionStage.LifeSteal,
            CombatResolutionStage.ReflectionDamage,
            CombatResolutionStage.SelfDamage,
            CombatResolutionStage.Status,
            CombatResolutionStage.Healing,
            CombatResolutionStage.DeathCheck,
            CombatResolutionStage.CardDiscard,
            CombatResolutionStage.CardDraw,
            CombatResolutionStage.RoundEnd
        });

    public static IReadOnlyList<CombatResolutionStage> Stages => OrderedStages;

    public static CombatResolutionStage GetStage(CardEffectType effectType)
    {
        return effectType switch
        {
            CardEffectType.DirectDamage => CombatResolutionStage.DirectDamage,
            CardEffectType.BonusDamage => CombatResolutionStage.BonusDamage,
            CardEffectType.LifeSteal => CombatResolutionStage.LifeSteal,
            CardEffectType.Healing => CombatResolutionStage.Healing,
            CardEffectType.Shield => CombatResolutionStage.Shield,
            _ => throw new ArgumentOutOfRangeException(
                nameof(effectType),
                effectType,
                "The card effect has no combat resolution stage.")
        };
    }

    internal static IReadOnlyList<CardEffectDefinition> OrderEffects(
        IReadOnlyList<CardEffectDefinition> effects)
    {
        if (effects is null)
        {
            throw new ArgumentNullException(nameof(effects));
        }

        var indexedEffects = new List<IndexedEffect>(effects.Count);
        for (int index = 0; index < effects.Count; index++)
        {
            indexedEffects.Add(new IndexedEffect(effects[index], index));
        }

        indexedEffects.Sort(static (left, right) =>
        {
            int stageComparison = left.Stage.CompareTo(right.Stage);
            return stageComparison != 0
                ? stageComparison
                : left.OriginalIndex.CompareTo(right.OriginalIndex);
        });

        var orderedEffects = new List<CardEffectDefinition>(indexedEffects.Count);
        foreach (IndexedEffect indexedEffect in indexedEffects)
        {
            orderedEffects.Add(indexedEffect.Effect);
        }

        return new ReadOnlyCollection<CardEffectDefinition>(orderedEffects);
    }

    private sealed class IndexedEffect
    {
        public IndexedEffect(CardEffectDefinition effect, int originalIndex)
        {
            Effect = effect ?? throw new ArgumentNullException(nameof(effect));
            OriginalIndex = originalIndex;
            Stage = GetStage(effect.Type);
        }

        public CardEffectDefinition Effect { get; }

        public int OriginalIndex { get; }

        public CombatResolutionStage Stage { get; }
    }
}
