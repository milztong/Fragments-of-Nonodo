using System;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Maps resolved presentation events to their visual effect. Both the runtime combat
    /// director and editor previews use this class so effect semantics cannot drift apart.
    /// </summary>
    internal static class CombatEffectVfxPlayback
    {
        public static CombatEffectCueType? SelectImpactEffect(
            CombatChoreography choreography)
        {
            if (choreography == null)
            {
                throw new ArgumentNullException(nameof(choreography));
            }

            if (choreography.HasEffect(CombatEffectCueType.Critical))
            {
                return CombatEffectCueType.Critical;
            }

            if (choreography.HasEffect(CombatEffectCueType.Bleed))
            {
                return CombatEffectCueType.Bleed;
            }

            if (choreography.HasEffect(CombatEffectCueType.Poison))
            {
                return CombatEffectCueType.Poison;
            }

            return choreography.HasEffect(CombatEffectCueType.BonusDamage)
                ? CombatEffectCueType.BonusDamage
                : (CombatEffectCueType?)null;
        }

        public static void SetImpactEffect(
            CombatEffectVfxDirector effects,
            CombatEffectCueType effect,
            float progress,
            Vector2 position,
            float facingDirection)
        {
            if (effects == null)
            {
                throw new ArgumentNullException(nameof(effects));
            }

            switch (effect)
            {
                case CombatEffectCueType.Critical:
                    effects.SetCritical(progress, position, facingDirection);
                    break;
                case CombatEffectCueType.Bleed:
                    effects.SetBleed(progress, position, facingDirection);
                    break;
                case CombatEffectCueType.Poison:
                    effects.SetPoison(progress, position);
                    break;
                case CombatEffectCueType.BonusDamage:
                    effects.SetBonusDamage(progress, position);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(effect),
                        effect,
                        "The cue is not an impact effect.");
            }
        }

        public static void SetRecoveryEffect(
            CombatEffectVfxDirector effects,
            CombatEffectCueType effect,
            float progress,
            Vector2 source,
            Vector2 target)
        {
            if (effects == null)
            {
                throw new ArgumentNullException(nameof(effects));
            }

            switch (effect)
            {
                case CombatEffectCueType.Healing:
                    effects.SetHealing(progress, target);
                    break;
                case CombatEffectCueType.LifeSteal:
                    effects.SetLifeSteal(progress, source, target);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(effect),
                        effect,
                        "The cue is not a recovery effect.");
            }
        }

        public static void SetStatusEffect(
            CombatEffectVfxDirector effects,
            StatusEffectType status,
            float progress,
            Vector2 position,
            float facingDirection)
        {
            if (effects == null)
            {
                throw new ArgumentNullException(nameof(effects));
            }

            switch (status)
            {
                case StatusEffectType.Bleed:
                    effects.SetBleed(progress, position, facingDirection);
                    break;
                case StatusEffectType.Poison:
                    effects.SetPoison(progress, position);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(status),
                        status,
                        "The status has no combat VFX mapping.");
            }
        }
    }
}
