using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatEffectCueType
    {
        BonusDamage,
        Healing,
        LifeSteal,
        Shield,
        Critical,
        Bleed,
        Poison
    }

    /// <summary>
    /// Immutable presentation data derived from resolved domain events. It contains no
    /// combat decisions and can therefore be replaced without affecting match results.
    /// </summary>
    internal sealed class CombatEffectCue
    {
        public CombatEffectCue(
            CombatEffectCueType type,
            PlayerId source,
            PlayerId target,
            int amount,
            int? remainingHealth = null)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Type = type;
            Source = source;
            Target = target;
            Amount = amount;
            RemainingHealth = remainingHealth;
        }

        public CombatEffectCueType Type { get; }
        public PlayerId Source { get; }
        public PlayerId Target { get; }
        public int Amount { get; }
        public int? RemainingHealth { get; }
    }

    internal static class CombatEffectCueFactory
    {
        public static IReadOnlyList<CombatEffectCue> Create(IReadOnlyList<CombatEvent> events)
        {
            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            var cues = new List<CombatEffectCue>();
            var pendingRecoveryEffects = new Queue<CombatEffectCueType>();

            foreach (CombatEvent combatEvent in events)
            {
                CardEffectApplied applied = combatEvent as CardEffectApplied;
                if (applied != null)
                {
                    if (applied.EffectType == CardEffectType.BonusDamage)
                    {
                        cues.Add(new CombatEffectCue(
                            CombatEffectCueType.BonusDamage,
                            applied.SourceId,
                            applied.TargetId,
                            applied.Amount));
                    }
                    else if (applied.EffectType == CardEffectType.Healing ||
                        applied.EffectType == CardEffectType.LifeSteal)
                    {
                        pendingRecoveryEffects.Enqueue(
                            applied.EffectType == CardEffectType.LifeSteal
                                ? CombatEffectCueType.LifeSteal
                                : CombatEffectCueType.Healing);
                    }

                    continue;
                }

                WeaponEffectApplied weaponEffect = combatEvent as WeaponEffectApplied;
                if (weaponEffect != null)
                {
                    if (weaponEffect.EffectType == WeaponEffectType.BonusDamage ||
                        weaponEffect.EffectType == WeaponEffectType.CriticalDamage)
                    {
                        cues.Add(new CombatEffectCue(
                            weaponEffect.EffectType == WeaponEffectType.CriticalDamage
                                ? CombatEffectCueType.Critical
                                : CombatEffectCueType.BonusDamage,
                            weaponEffect.SourceId,
                            weaponEffect.TargetId,
                            weaponEffect.Amount));
                    }
                    else if (weaponEffect.EffectType == WeaponEffectType.ApplyBleed ||
                        weaponEffect.EffectType == WeaponEffectType.ApplyPoison)
                    {
                        cues.Add(new CombatEffectCue(
                            weaponEffect.EffectType == WeaponEffectType.ApplyBleed
                                ? CombatEffectCueType.Bleed
                                : CombatEffectCueType.Poison,
                            weaponEffect.SourceId,
                            weaponEffect.TargetId,
                            weaponEffect.Amount));
                    }
                    else if (weaponEffect.EffectType == WeaponEffectType.LifeSteal ||
                        weaponEffect.EffectType == WeaponEffectType.Healing)
                    {
                        pendingRecoveryEffects.Enqueue(
                            weaponEffect.EffectType == WeaponEffectType.LifeSteal
                                ? CombatEffectCueType.LifeSteal
                                : CombatEffectCueType.Healing);
                    }

                    continue;
                }

                HealthRestored restored = combatEvent as HealthRestored;
                if (restored != null && pendingRecoveryEffects.Count > 0)
                {
                    CombatEffectCueType recovery = pendingRecoveryEffects.Dequeue();
                    cues.Add(new CombatEffectCue(
                        recovery,
                        restored.SourceId,
                        restored.TargetId,
                        restored.Amount,
                        restored.RemainingHealth));
                    continue;
                }

                AttackBlocked blocked = combatEvent as AttackBlocked;
                if (blocked != null)
                {
                    cues.Add(new CombatEffectCue(
                        CombatEffectCueType.Shield,
                        blocked.DefenderId,
                        blocked.DefenderId,
                        1));
                }
            }

            return new ReadOnlyCollection<CombatEffectCue>(cues);
        }
    }
}
