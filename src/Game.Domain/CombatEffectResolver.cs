using System;
using System.Collections.Generic;

namespace StickCardRoguelike.Domain;

internal sealed class CombatEffectResolver
{
    public bool BlocksAttack(
        DefenseMove defense,
        PlayerState attacker,
        PlayerState defender,
        ICollection<CombatEvent> events)
    {
        foreach (CardEffectDefinition effect in CombatResolutionOrder.OrderEffects(defense.Effects))
        {
            if (effect.Type != CardEffectType.Shield)
            {
                throw new InvalidOperationException(
                    $"Unsupported defense card effect type: {effect.Type}.");
            }

            if (defense.CardInstanceId is null)
            {
                throw new InvalidOperationException("A shield effect requires a defense card.");
            }

            events.Add(new CardEffectApplied(
                defender.Id,
                defender.Id,
                defense.CardInstanceId,
                effect.Type,
                effect.Amount));
            events.Add(new AttackBlocked(attacker.Id, defender.Id, defense.CardInstanceId));
            return true;
        }

        return false;
    }

    public int ApplyAttack(
        AttackMove attack,
        PlayerState attacker,
        PlayerState defender,
        ICollection<CombatEvent> events)
    {
        int damageDealtByAttack = 0;

        foreach (CardEffectDefinition effect in CombatResolutionOrder.OrderEffects(attack.Effects))
        {
            switch (effect.Type)
            {
                case CardEffectType.DirectDamage:
                case CardEffectType.BonusDamage:
                    AddAppliedEffect(attack, attacker.Id, defender.Id, effect, events);
                    int healthBeforeDamage = defender.Health;
                    defender.TakeDamage(effect.Amount);
                    int actualDamage = healthBeforeDamage - defender.Health;
                    damageDealtByAttack = checked(damageDealtByAttack + actualDamage);
                    events.Add(new DamageDealt(
                        attacker.Id,
                        defender.Id,
                        actualDamage,
                        defender.Health));
                    break;

                case CardEffectType.LifeSteal:
                    AddAppliedEffect(attack, attacker.Id, attacker.Id, effect, events);
                    int lifeStealAmount = checked(damageDealtByAttack * effect.Amount) / 100;
                    RestoreHealth(attacker, attacker.Id, lifeStealAmount, events);
                    break;

                case CardEffectType.Healing:
                    AddAppliedEffect(attack, attacker.Id, attacker.Id, effect, events);
                    RestoreHealth(attacker, attacker.Id, effect.Amount, events);
                    break;

                default:
                    throw new InvalidOperationException($"Unsupported card effect type: {effect.Type}.");
            }
        }

        return damageDealtByAttack;
    }

    private static void AddAppliedEffect(
        AttackMove attack,
        PlayerId sourceId,
        PlayerId targetId,
        CardEffectDefinition effect,
        ICollection<CombatEvent> events)
    {
        if (attack.CardInstanceId is null)
        {
            return;
        }

        events.Add(new CardEffectApplied(
            sourceId,
            targetId,
            attack.CardInstanceId,
            effect.Type,
            effect.Amount));
    }

    private static void RestoreHealth(
        PlayerState target,
        PlayerId sourceId,
        int requestedAmount,
        ICollection<CombatEvent> events)
    {
        int restoredAmount = target.RestoreHealth(requestedAmount);
        events.Add(new HealthRestored(
            sourceId,
            target.Id,
            restoredAmount,
            target.Health));
    }
}
