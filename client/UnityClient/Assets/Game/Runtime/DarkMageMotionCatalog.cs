using System;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Presentation profiles for the Dark Mage. Projectiles and casting poses remain
    /// presentation-only and consume the same resolved combat beats as melee weapons.
    /// </summary>
    internal static class DarkMageMotionCatalog
    {
        private static readonly CombatMotionProfile ShadowBolt = new CombatMotionProfile(
            "Schattenfunke",
            CombatMotion.MagicBolt,
            0.2f,
            0.3f,
            0.32f,
            0.24f,
            24f,
            0f,
            0.72f,
            0.035f);

        private static readonly CombatMotionProfile DarkBurst = new CombatMotionProfile(
            "Dunkle Explosion",
            CombatMotion.MagicBurst,
            0.48f,
            0.42f,
            0.52f,
            0.38f,
            18f,
            0f,
            1.2f,
            0.08f);

        private static readonly CombatMotionProfile VoidLance = new CombatMotionProfile(
            "Leerenlanze",
            CombatMotion.MagicVoidLance,
            0.32f,
            0.34f,
            0.42f,
            0.3f,
            32f,
            0f,
            1.02f,
            0.06f);

        private static readonly CombatMotionProfile ChainPulse = new CombatMotionProfile(
            "Kettenimpuls",
            CombatMotion.MagicChainPulse,
            0.1f,
            0.24f,
            0.28f,
            0.14f,
            16f,
            0f,
            0.8f,
            0.035f);

        private static readonly CombatMotionProfile ShadowLance = new CombatMotionProfile(
            "Schattenlanze",
            CombatMotion.MagicShadowLance,
            0.12f,
            0.26f,
            0.3f,
            0.14f,
            20f,
            0f,
            0.88f,
            0.04f);

        private static readonly CombatMotionProfile Eclipse = new CombatMotionProfile(
            "Eklipsen-Finisher",
            CombatMotion.MagicFinisher,
            0.52f,
            0.46f,
            0.62f,
            0.42f,
            12f,
            0f,
            1.5f,
            0.11f);

        public static CombatMotionProfile Resolve(CombatBeat beat)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            if (beat.Variant == AnimationVariant.ComboFinisher)
            {
                return Eclipse;
            }

            if (beat.Variant == AnimationVariant.ComboFollowUp)
            {
                return beat.ComboIndex % 2 == 0 ? ChainPulse : ShadowLance;
            }

            switch (beat.Choreography.AttackType)
            {
                case AttackType.Heavy:
                    return DarkBurst;
                case AttackType.Class:
                    return VoidLance;
                default:
                    return ShadowBolt;
            }
        }
    }
}
