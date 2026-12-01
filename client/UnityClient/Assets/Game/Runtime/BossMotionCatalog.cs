using System;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Signature motion profiles for the unleashed boss. They replace presentation
    /// timing and names only; the resolved attack, damage and counter outcome stay intact.
    /// </summary>
    internal static class BossMotionCatalog
    {
        private static readonly CombatMotionProfile AbyssVolley = new CombatMotionProfile(
            "Abgrundsalve",
            CombatMotion.MagicChainPulse,
            0.16f,
            0.26f,
            0.34f,
            0.18f,
            20f,
            0f,
            0.96f,
            0.05f);

        private static readonly CombatMotionProfile DarkCollapse = new CombatMotionProfile(
            "Finsterer Kollaps",
            CombatMotion.MagicBurst,
            0.52f,
            0.44f,
            0.58f,
            0.4f,
            16f,
            0f,
            1.38f,
            0.095f);

        private static readonly CombatMotionProfile StarlessLance = new CombatMotionProfile(
            "Sternenlose Lanze",
            CombatMotion.MagicVoidLance,
            0.3f,
            0.3f,
            0.46f,
            0.28f,
            30f,
            0f,
            1.2f,
            0.075f);

        private static readonly CombatMotionProfile RiftPulse = new CombatMotionProfile(
            "Rissimpuls",
            CombatMotion.MagicShadowLance,
            0.085f,
            0.21f,
            0.3f,
            0.12f,
            18f,
            0f,
            1.02f,
            0.045f);

        private static readonly CombatMotionProfile WorldEclipse = new CombatMotionProfile(
            "Weltenfinsternis",
            CombatMotion.MagicFinisher,
            0.62f,
            0.5f,
            0.7f,
            0.44f,
            10f,
            0f,
            1.6f,
            0.125f);

        public static CombatMotionProfile Resolve(CombatBeat beat)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            if (CombatMotionLibraryCatalog.TryResolve(
                CombatMotionLibraryCatalog.BossProfileId,
                beat,
                out CombatMotionProfile configured))
            {
                return configured;
            }

            if (beat.Variant == AnimationVariant.ComboFinisher)
            {
                return WorldEclipse;
            }

            if (beat.Variant == AnimationVariant.ComboFollowUp)
            {
                return beat.ComboIndex % 2 == 0 ? RiftPulse : AbyssVolley;
            }

            switch (beat.Choreography.AttackType)
            {
                case AttackType.Heavy:
                    return DarkCollapse;
                case AttackType.Class:
                    return StarlessLance;
                default:
                    return AbyssVolley;
            }
        }
    }
}
