using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public enum WeaponEffectType
{
    BonusDamage,
    LifeSteal,
    Healing,
    CriticalDamage,
    ApplyBleed,
    ApplyPoison
}

public enum WeaponEffectTrigger
{
    EveryHit,
    LightHit,
    HeavyHit,
    ClassHit
}

public sealed class WeaponCardSynergyDefinition
{
    public WeaponCardSynergyDefinition(
        string id,
        CardTag requiredCardTag,
        string targetEffectId,
        int bonusAmount)
    {
        Id = RequireText(id, nameof(id));
        if (string.IsNullOrEmpty(requiredCardTag.Value))
        {
            throw new ArgumentException("A synergy requires a card tag.", nameof(requiredCardTag));
        }

        RequiredCardTag = requiredCardTag;
        TargetEffectId = RequireText(targetEffectId, nameof(targetEffectId));
        if (bonusAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bonusAmount));
        }

        BonusAmount = bonusAmount;
    }

    public string Id { get; }
    public CardTag RequiredCardTag { get; }
    public string TargetEffectId { get; }
    public int BonusAmount { get; }

    public bool Matches(AttackMove attack, WeaponEffectDefinition effect)
    {
        if (attack is null)
        {
            throw new ArgumentNullException(nameof(attack));
        }

        if (effect is null)
        {
            throw new ArgumentNullException(nameof(effect));
        }

        return attack.HasTag(RequiredCardTag) &&
            string.Equals(TargetEffectId, effect.Id, StringComparison.Ordinal);
    }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 128 || value.Any(char.IsControl))
        {
            throw new ArgumentException("Weapon synergy text is invalid.", parameterName);
        }

        return value.Trim();
    }
}

public sealed class WeaponEffectDefinition
{
    public WeaponEffectDefinition(
        string id,
        WeaponEffectType type,
        WeaponEffectTrigger trigger,
        int amount,
        int activationInterval = 1)
    {
        Id = RequireText(id, nameof(id));
        if (!Enum.IsDefined(typeof(WeaponEffectType), type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        if (!Enum.IsDefined(typeof(WeaponEffectTrigger), trigger))
        {
            throw new ArgumentOutOfRangeException(nameof(trigger));
        }

        if (amount <= 0 || (type == WeaponEffectType.LifeSteal && amount > 100))
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (activationInterval <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(activationInterval));
        }

        Type = type;
        Trigger = trigger;
        Amount = amount;
        ActivationInterval = activationInterval;
    }

    public string Id { get; }
    public WeaponEffectType Type { get; }
    public WeaponEffectTrigger Trigger { get; }
    public int Amount { get; }
    public int ActivationInterval { get; }

    public bool Matches(AttackType attackType)
    {
        return Trigger == WeaponEffectTrigger.EveryHit ||
            (Trigger == WeaponEffectTrigger.LightHit && attackType == AttackType.Light) ||
            (Trigger == WeaponEffectTrigger.HeavyHit && attackType == AttackType.Heavy) ||
            (Trigger == WeaponEffectTrigger.ClassHit && attackType == AttackType.Class);
    }

    public bool ActivatesOnHit(int successfulHitNumber)
    {
        if (successfulHitNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(successfulHitNumber));
        }

        return successfulHitNumber % ActivationInterval == 0;
    }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 128 || value.Any(char.IsControl))
        {
            throw new ArgumentException("Weapon effect text is invalid.", parameterName);
        }

        return value.Trim();
    }
}

public sealed class WeaponCombatProfile
{
    public WeaponCombatProfile(
        string weaponInstanceId,
        string displayName,
        IEnumerable<WeaponEffectDefinition> effects,
        IEnumerable<WeaponCardSynergyDefinition>? cardSynergies = null)
    {
        WeaponInstanceId = RequireText(weaponInstanceId, nameof(weaponInstanceId));
        DisplayName = RequireText(displayName, nameof(displayName));
        if (effects is null)
        {
            throw new ArgumentNullException(nameof(effects));
        }

        WeaponEffectDefinition[] copy = effects.ToArray();
        if (copy.Any(effect => effect is null))
        {
            throw new ArgumentException("Weapon effects cannot contain null.", nameof(effects));
        }

        if (copy.Select(effect => effect.Id).Distinct(StringComparer.Ordinal).Count() != copy.Length)
        {
            throw new ArgumentException("Weapon effect ids must be unique.", nameof(effects));
        }

        Effects = new ReadOnlyCollection<WeaponEffectDefinition>(copy);

        WeaponCardSynergyDefinition[] synergyCopy = (cardSynergies ??
            Array.Empty<WeaponCardSynergyDefinition>()).ToArray();
        if (synergyCopy.Any(synergy => synergy is null) ||
            synergyCopy.Select(synergy => synergy.Id)
                .Distinct(StringComparer.Ordinal).Count() != synergyCopy.Length)
        {
            throw new ArgumentException(
                "Weapon card synergies must be valid and have unique ids.",
                nameof(cardSynergies));
        }

        foreach (WeaponCardSynergyDefinition synergy in synergyCopy)
        {
            WeaponEffectDefinition? target = copy.SingleOrDefault(effect =>
                string.Equals(effect.Id, synergy.TargetEffectId, StringComparison.Ordinal));
            if (target is null)
            {
                throw new ArgumentException(
                    "A weapon card synergy must target an effect on the same weapon.",
                    nameof(cardSynergies));
            }
        }

        CardSynergies = new ReadOnlyCollection<WeaponCardSynergyDefinition>(synergyCopy);
    }

    public static WeaponCombatProfile Neutral { get; } = new(
        "weapon.none",
        "Keine Waffe",
        Array.Empty<WeaponEffectDefinition>());

    public string WeaponInstanceId { get; }
    public string DisplayName { get; }
    public IReadOnlyList<WeaponEffectDefinition> Effects { get; }
    public IReadOnlyList<WeaponCardSynergyDefinition> CardSynergies { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 128 || value.Any(char.IsControl))
        {
            throw new ArgumentException("Weapon profile text is invalid.", parameterName);
        }

        return value.Trim();
    }
}

internal sealed class WeaponCombatResolver
{
    public void ApplyOnHit(
        WeaponCombatProfile weapon,
        AttackMove attack,
        PlayerState attacker,
        PlayerState defender,
        int damageDealtByAttack,
        ICollection<CombatEvent> events)
    {
        if (weapon is null)
        {
            throw new ArgumentNullException(nameof(weapon));
        }

        int totalDamage = damageDealtByAttack;
        int successfulHitNumber = attacker.RecordSuccessfulWeaponHit();
        WeaponEffectDefinition[] effects = weapon.Effects
            .Where(effect => effect.Matches(attack.Type) &&
                effect.ActivatesOnHit(successfulHitNumber))
            .ToArray();

        foreach (WeaponEffectDefinition effect in effects.Where(item =>
            item.Type == WeaponEffectType.BonusDamage ||
            item.Type == WeaponEffectType.CriticalDamage))
        {
            int effectAmount = EffectiveAmount(weapon, attack, effect);
            events.Add(new WeaponEffectApplied(
                attacker.Id,
                defender.Id,
                weapon.WeaponInstanceId,
                weapon.DisplayName,
                effect.Id,
                effect.Type,
                effectAmount));
            int healthBeforeDamage = defender.Health;
            defender.TakeDamage(effectAmount);
            int actualDamage = healthBeforeDamage - defender.Health;
            totalDamage = checked(totalDamage + actualDamage);
            events.Add(new DamageDealt(
                attacker.Id,
                defender.Id,
                actualDamage,
                defender.Health));
        }

        foreach (WeaponEffectDefinition effect in effects.Where(item =>
            item.Type == WeaponEffectType.ApplyBleed ||
            item.Type == WeaponEffectType.ApplyPoison))
        {
            int effectAmount = EffectiveAmount(weapon, attack, effect);
            StatusEffectType statusType = effect.Type == WeaponEffectType.ApplyBleed
                ? StatusEffectType.Bleed
                : StatusEffectType.Poison;
            events.Add(new WeaponEffectApplied(
                attacker.Id,
                defender.Id,
                weapon.WeaponInstanceId,
                weapon.DisplayName,
                effect.Id,
                effect.Type,
                effectAmount));
            int stacksBefore = defender.GetStatusStacks(statusType);
            int totalStacks = defender.AddStatus(statusType, effectAmount);
            int addedStacks = totalStacks - stacksBefore;
            if (addedStacks > 0)
            {
                events.Add(new StatusEffectApplied(
                    attacker.Id,
                    defender.Id,
                    statusType,
                    addedStacks,
                    totalStacks));
            }
        }

        foreach (WeaponEffectDefinition effect in effects.Where(item =>
            item.Type == WeaponEffectType.LifeSteal))
        {
            int effectAmount = EffectiveAmount(weapon, attack, effect);
            events.Add(new WeaponEffectApplied(
                attacker.Id,
                attacker.Id,
                weapon.WeaponInstanceId,
                weapon.DisplayName,
                effect.Id,
                effect.Type,
                effectAmount));
            RestoreHealth(
                attacker,
                totalDamage == 0
                    ? 0
                    : checked((totalDamage * effectAmount + 99) / 100),
                events);
        }

        foreach (WeaponEffectDefinition effect in effects.Where(item =>
            item.Type == WeaponEffectType.Healing))
        {
            int effectAmount = EffectiveAmount(weapon, attack, effect);
            events.Add(new WeaponEffectApplied(
                attacker.Id,
                attacker.Id,
                weapon.WeaponInstanceId,
                weapon.DisplayName,
                effect.Id,
                effect.Type,
                effectAmount));
            RestoreHealth(attacker, effectAmount, events);
        }
    }

    private static int EffectiveAmount(
        WeaponCombatProfile weapon,
        AttackMove attack,
        WeaponEffectDefinition effect)
    {
        int bonus = weapon.CardSynergies
            .Where(synergy => synergy.Matches(attack, effect))
            .Sum(synergy => synergy.BonusAmount);
        int amount = checked(effect.Amount + bonus);
        return effect.Type == WeaponEffectType.LifeSteal
            ? Math.Min(100, amount)
            : amount;
    }

    private static void RestoreHealth(
        PlayerState target,
        int requestedAmount,
        ICollection<CombatEvent> events)
    {
        int restored = target.RestoreHealth(requestedAmount);
        events.Add(new HealthRestored(target.Id, target.Id, restored, target.Health));
    }
}
