using System;

namespace StickCardRoguelike.Domain;

public enum CardEffectType
{
    DirectDamage,
    BonusDamage,
    LifeSteal,
    Healing,
    Shield
}

public sealed class CardEffectDefinition
{
    private CardEffectDefinition(CardEffectType type, int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "An effect amount cannot be negative.");
        }

        Type = type;
        Amount = amount;
    }

    public CardEffectType Type { get; }

    public int Amount { get; }

    public static CardEffectDefinition DirectDamage(int amount)
    {
        return new CardEffectDefinition(CardEffectType.DirectDamage, amount);
    }

    public static CardEffectDefinition BonusDamage(int amount)
    {
        return new CardEffectDefinition(CardEffectType.BonusDamage, amount);
    }

    public static CardEffectDefinition LifeSteal(int percentage = 100)
    {
        if (percentage <= 0 || percentage > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(percentage),
                "Life steal must be between 1 and 100 percent.");
        }

        return new CardEffectDefinition(CardEffectType.LifeSteal, percentage);
    }

    public static CardEffectDefinition Healing(int amount)
    {
        return new CardEffectDefinition(CardEffectType.Healing, amount);
    }

    public static CardEffectDefinition Shield()
    {
        return new CardEffectDefinition(CardEffectType.Shield, 1);
    }
}
