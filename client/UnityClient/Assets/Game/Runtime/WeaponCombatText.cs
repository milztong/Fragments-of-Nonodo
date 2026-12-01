using System;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// German presentation text derived from the resolved weapon profile. Values always come
    /// from the authoritative effect definitions rather than being repeated in individual views.
    /// </summary>
    internal static class WeaponCombatText
    {
        public static string Title(WeaponCombatProfile profile)
        {
            return "WAFFE · " + Require(profile).DisplayName.ToUpperInvariant();
        }

        public static string Describe(WeaponCombatProfile profile)
        {
            profile = Require(profile);
            return profile.Effects.Count == 0
                ? "KEINE WAFFENEFFEKTE"
                : string.Join(
                    " · ",
                    profile.Effects.Select(DescribeEffect).Concat(
                        profile.CardSynergies.Select(synergy => DescribeSynergy(profile, synergy))));
        }

        private static string DescribeSynergy(
            WeaponCombatProfile profile,
            WeaponCardSynergyDefinition synergy)
        {
            WeaponEffectDefinition target = profile.Effects.Single(effect =>
                string.Equals(effect.Id, synergy.TargetEffectId, StringComparison.Ordinal));
            string bonus = target.Type == WeaponEffectType.LifeSteal
                ? "+" + synergy.BonusAmount + " % LEBENSRAUB"
                : target.Type == WeaponEffectType.ApplyBleed
                    ? "+" + synergy.BonusAmount + " BLUTUNGSSTAPEL"
                    : target.Type == WeaponEffectType.ApplyPoison
                        ? "+" + synergy.BonusAmount + " GIFTSTAPEL"
                        : target.Type == WeaponEffectType.CriticalDamage
                            ? "+" + synergy.BonusAmount + " KRIT-SCHADEN"
                            : "+" + synergy.BonusAmount + " SCHADEN";
            return "SYNERGIE " + CardTagText.Label(synergy.RequiredCardTag) + ": " + bonus;
        }

        private static string DescribeEffect(WeaponEffectDefinition effect)
        {
            return TriggerLabel(effect) + ": " + EffectLabel(effect);
        }

        private static string TriggerLabel(WeaponEffectDefinition effect)
        {
            if (effect.ActivationInterval > 1)
            {
                switch (effect.Trigger)
                {
                    case WeaponEffectTrigger.LightHit:
                        return "ALLE " + effect.ActivationInterval + " LEICHTEN TREFFER";
                    case WeaponEffectTrigger.HeavyHit:
                        return "ALLE " + effect.ActivationInterval + " SCHWEREN TREFFER";
                    case WeaponEffectTrigger.ClassHit:
                        return "ALLE " + effect.ActivationInterval + " KLASSENTREFFER";
                    default:
                        return "JEDER " + effect.ActivationInterval + ". TREFFER";
                }
            }

            switch (effect.Trigger)
            {
                case WeaponEffectTrigger.LightHit:
                    return "LEICHTER TREFFER";
                case WeaponEffectTrigger.HeavyHit:
                    return "SCHWERER TREFFER";
                case WeaponEffectTrigger.ClassHit:
                    return "KLASSENTREFFER";
                default:
                    return "JEDER TREFFER";
            }
        }

        private static string EffectLabel(WeaponEffectDefinition effect)
        {
            switch (effect.Type)
            {
                case WeaponEffectType.BonusDamage:
                    return "+" + effect.Amount + " SCHADEN";
                case WeaponEffectType.CriticalDamage:
                    return "+" + effect.Amount + " KRIT-SCHADEN";
                case WeaponEffectType.ApplyBleed:
                    return "+" + effect.Amount + " BLUTUNGSSTAPEL";
                case WeaponEffectType.ApplyPoison:
                    return "+" + effect.Amount + " GIFTSTAPEL";
                case WeaponEffectType.LifeSteal:
                    return effect.Amount + " % LEBENSRAUB";
                case WeaponEffectType.Healing:
                    return "+" + effect.Amount + " LP";
                default:
                    throw new ArgumentOutOfRangeException(nameof(effect));
            }
        }

        private static WeaponCombatProfile Require(WeaponCombatProfile profile)
        {
            return profile ?? throw new ArgumentNullException(nameof(profile));
        }
    }
}
