using System;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Deliberately slower and heavier choreography for two-handed blades. Timing,
    /// impact and pose family are independent from the one-handed sword profile.
    /// </summary>
    internal static class GreatswordMotionCatalog
    {
        private static readonly CombatMotionProfile SweepingSlash = new CombatMotionProfile(
            "Breiter Großschwert-Hieb",
            CombatMotion.SwordHorizontalSlash,
            0.34f,
            0.34f,
            0.46f,
            0.38f,
            340f,
            58f,
            1.08f,
            0.065f,
            CombatPoseFamily.Greatsword);

        private static readonly CombatMotionProfile CrushingOverhead = new CombatMotionProfile(
            "Zerschmetternder Überkopfschlag",
            CombatMotion.SwordOverheadSlash,
            0.58f,
            0.42f,
            0.62f,
            0.5f,
            375f,
            70f,
            1.42f,
            0.11f,
            CombatPoseFamily.Greatsword);

        private static readonly CombatMotionProfile DrivingThrust = new CombatMotionProfile(
            "Kolossaler Durchbruch",
            CombatMotion.SwordDashThrust,
            0.4f,
            0.3f,
            0.5f,
            0.4f,
            425f,
            82f,
            1.28f,
            0.085f,
            CombatPoseFamily.Greatsword);

        private static readonly CombatMotionProfile ReverseSweep = new CombatMotionProfile(
            "Schwerer Rückschwung",
            CombatMotion.SwordReverseSlash,
            0.18f,
            0.27f,
            0.38f,
            0.22f,
            355f,
            70f,
            1.15f,
            0.065f,
            CombatPoseFamily.Greatsword);

        private static readonly CombatMotionProfile RisingCleave = new CombatMotionProfile(
            "Aufsteigender Spalter",
            CombatMotion.SwordRisingSlash,
            0.2f,
            0.29f,
            0.4f,
            0.23f,
            365f,
            74f,
            1.2f,
            0.07f,
            CombatPoseFamily.Greatsword);

        private static readonly CombatMotionProfile Earthbreaker = new CombatMotionProfile(
            "Erdbrecher-Finisher",
            CombatMotion.SwordComboFinisher,
            0.54f,
            0.4f,
            0.7f,
            0.5f,
            475f,
            105f,
            1.6f,
            0.13f,
            CombatPoseFamily.Greatsword);

        public static CombatMotionProfile Resolve(CombatBeat beat)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            if (beat.Variant == AnimationVariant.ComboFinisher)
            {
                return Earthbreaker;
            }

            if (beat.Variant == AnimationVariant.ComboFollowUp)
            {
                return beat.ComboIndex % 2 == 0 ? ReverseSweep : RisingCleave;
            }

            switch (beat.Choreography.AttackType)
            {
                case AttackType.Heavy:
                    return CrushingOverhead;
                case AttackType.Class:
                    return DrivingThrust;
                default:
                    return SweepingSlash;
            }
        }
    }
}
