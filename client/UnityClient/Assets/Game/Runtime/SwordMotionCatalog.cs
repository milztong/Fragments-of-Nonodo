using System;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatMotion
    {
        SwordHorizontalSlash,
        SwordReverseSlash,
        SwordRisingSlash,
        SwordOverheadSlash,
        SwordDashThrust,
        SwordComboFinisher,
        MagicBolt,
        MagicBurst,
        MagicVoidLance,
        MagicChainPulse,
        MagicShadowLance,
        MagicFinisher,
        SwordLauncher,
        SwordAerialCross,
        SwordGroundFinisher
    }

    /// <summary>
    /// Presentation-only timing, pose and movement data for one combat action.
    /// These values never influence damage, counters or initiative.
    /// </summary>
    internal sealed class CombatMotionProfile
    {
        public CombatMotionProfile(
            string displayName,
            CombatMotion motion,
            float anticipationDuration,
            float strikeDuration,
            float reactionDuration,
            float recoveryDuration,
            float lungeDistance,
            float stageTravel,
            float impactStrength,
            float hitStopDuration,
            CombatPoseFamily poseFamily = CombatPoseFamily.Automatic,
            CombatPhraseRole phraseRole = CombatPhraseRole.None,
            int visualSwingCount = 1)
            : this(
                displayName,
                motion,
                new CombatAnimationTimeline(
                    anticipationDuration,
                    strikeDuration,
                    reactionDuration,
                    recoveryDuration,
                    hitStopDuration),
                lungeDistance,
                stageTravel,
                impactStrength,
                CombatPoseProfileCatalog.Resolve(poseFamily, motion),
                phraseRole,
                visualSwingCount)
        {
        }

        public CombatMotionProfile(
            string displayName,
            CombatMotion motion,
            CombatAnimationTimeline timeline,
            float lungeDistance,
            float stageTravel,
            float impactStrength,
            CombatPoseProfile poseProfile = null,
            CombatPhraseRole phraseRole = CombatPhraseRole.None,
            int visualSwingCount = 1)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A display name is required.", nameof(displayName));
            }

            if (timeline == null)
            {
                throw new ArgumentNullException(nameof(timeline));
            }

            if (visualSwingCount < 1 || visualSwingCount > 8)
            {
                throw new ArgumentOutOfRangeException(nameof(visualSwingCount));
            }

            DisplayName = displayName;
            Motion = motion;
            Timeline = timeline;
            PoseProfile = poseProfile ?? CombatPoseProfileCatalog.Resolve(
                CombatPoseFamily.Automatic,
                motion);
            LungeDistance = lungeDistance;
            StageTravel = stageTravel;
            ImpactStrength = impactStrength;
            PhraseRole = phraseRole;
            VisualSwingCount = visualSwingCount;
        }

        public string DisplayName { get; }
        public CombatMotion Motion { get; }
        public CombatAnimationTimeline Timeline { get; }
        public CombatPoseProfile PoseProfile { get; }
        public float AnticipationDuration => Timeline.AnticipationDuration;
        public float StrikeDuration => Timeline.StrikeDuration;
        public float ReactionDuration => Timeline.HitReactionDuration;
        public float RecoveryDuration => Timeline.RecoveryDuration;
        public float LungeDistance { get; }
        public float StageTravel { get; }
        public float ImpactStrength { get; }
        public float HitStopDuration => Timeline.HitStopDuration;
        public CombatPhraseRole PhraseRole { get; }
        public int VisualSwingCount { get; }
        public bool UsesProjectile => CombatMotionTraits.IsMagic(Motion);

        public CombatMotionProfile WithVisualSwingCount(int visualSwingCount)
        {
            return visualSwingCount == VisualSwingCount
                ? this
                : new CombatMotionProfile(
                    DisplayName,
                    Motion,
                    Timeline,
                    LungeDistance,
                    StageTravel,
                    ImpactStrength,
                    PoseProfile,
                    PhraseRole,
                    visualSwingCount);
        }
    }

    internal static class CombatMotionTraits
    {
        public static bool IsMagic(CombatMotion motion)
        {
            return (int)motion >= (int)CombatMotion.MagicBolt &&
                (int)motion <= (int)CombatMotion.MagicFinisher;
        }
    }

    /// <summary>
    /// Selects a readable move from the complete combat context. A later weapon content
    /// system can replace this catalog without changing the sequence or rule layers.
    /// </summary>
    internal static class SwordMotionCatalog
    {
        private static readonly CombatMotionProfile LightSlash = new CombatMotionProfile(
            "Schneller Seitenhieb",
            CombatMotion.SwordHorizontalSlash,
            0.18f,
            0.24f,
            0.32f,
            0.26f,
            310f,
            48f,
            0.75f,
            0.035f);

        private static readonly CombatMotionProfile HeavySlash = new CombatMotionProfile(
            "Schwerer Überkopfschlag",
            CombatMotion.SwordOverheadSlash,
            0.46f,
            0.34f,
            0.52f,
            0.4f,
            350f,
            62f,
            1.15f,
            0.075f);

        private static readonly CombatMotionProfile ClassThrust = new CombatMotionProfile(
            "Klingensturm-Ansturm",
            CombatMotion.SwordDashThrust,
            0.28f,
            0.22f,
            0.4f,
            0.3f,
            405f,
            76f,
            1f,
            0.06f);

        private static readonly CombatMotionProfile ReverseFollowUp = new CombatMotionProfile(
            "Kreuzhieb",
            CombatMotion.SwordReverseSlash,
            0.1f,
            0.19f,
            0.28f,
            0.14f,
            325f,
            64f,
            0.82f,
            0.035f);

        private static readonly CombatMotionProfile RisingFollowUp = new CombatMotionProfile(
            "Aufwärtshieb",
            CombatMotion.SwordRisingSlash,
            0.11f,
            0.2f,
            0.3f,
            0.14f,
            335f,
            68f,
            0.88f,
            0.04f);

        private static readonly CombatMotionProfile Finisher = new CombatMotionProfile(
            "Durchbruch-Finisher",
            CombatMotion.SwordComboFinisher,
            0.4f,
            0.3f,
            0.58f,
            0.38f,
            445f,
            96f,
            1.45f,
            0.105f);

        private static readonly CombatMotionProfile SignatureOpener = new CombatMotionProfile(
            "Blitz-Einstieg",
            CombatMotion.SwordHorizontalSlash,
            0.16f,
            0.21f,
            0.28f,
            0.12f,
            330f,
            24f,
            0.78f,
            0.035f,
            CombatPoseFamily.OneHandedSword,
            CombatPhraseRole.RushOpener);

        private static readonly CombatMotionProfile SignatureCrossCut = new CombatMotionProfile(
            "Kreuzschnitt",
            CombatMotion.SwordReverseSlash,
            0.08f,
            0.17f,
            0.25f,
            0.1f,
            330f,
            18f,
            0.82f,
            0.03f,
            CombatPoseFamily.OneHandedSword,
            CombatPhraseRole.CrossCut);

        private static readonly CombatMotionProfile SignatureLauncher = new CombatMotionProfile(
            "Aufbrecher",
            CombatMotion.SwordLauncher,
            0.1f,
            0.2f,
            0.34f,
            0.12f,
            350f,
            0f,
            0.96f,
            0.045f,
            CombatPoseFamily.OneHandedSword,
            CombatPhraseRole.Launcher);

        private static readonly CombatMotionProfile SignatureAerial = new CombatMotionProfile(
            "Luft-Kreuzhieb",
            CombatMotion.SwordAerialCross,
            0.08f,
            0.18f,
            0.32f,
            0.1f,
            365f,
            0f,
            1.04f,
            0.05f,
            CombatPoseFamily.OneHandedSword,
            CombatPhraseRole.AerialFollowUp);

        private static readonly CombatMotionProfile SignatureGroundFinisher =
            new CombatMotionProfile(
                "Fallender Abschluss",
                CombatMotion.SwordGroundFinisher,
                0.28f,
                0.26f,
                0.62f,
                0.34f,
                430f,
                92f,
                1.5f,
                0.11f,
                CombatPoseFamily.OneHandedSword,
                CombatPhraseRole.GroundFinisher);

        public static CombatMotionProfile Resolve(CombatBeat beat)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            if (beat.HasComboSignature &&
                string.Equals(
                    beat.ComboSignatureId,
                    "combo.five-light-rush",
                    StringComparison.Ordinal))
            {
                switch (beat.PhraseRole)
                {
                    case CombatPhraseRole.RushOpener:
                        return WithLightSwings(beat, SignatureOpener);
                    case CombatPhraseRole.CrossCut:
                        return WithLightSwings(beat, SignatureCrossCut);
                    case CombatPhraseRole.Launcher:
                        return WithLightSwings(beat, SignatureLauncher);
                    case CombatPhraseRole.AerialFollowUp:
                        return WithLightSwings(beat, SignatureAerial);
                    case CombatPhraseRole.GroundFinisher:
                        return WithLightSwings(beat, SignatureGroundFinisher);
                }
            }

            if (beat.Variant == AnimationVariant.ComboFinisher)
            {
                return WithLightSwings(beat, Finisher);
            }

            if (beat.Variant == AnimationVariant.ComboFollowUp)
            {
                return WithLightSwings(
                    beat,
                    beat.ComboIndex % 2 == 0 ? ReverseFollowUp : RisingFollowUp);
            }

            switch (beat.Choreography.AttackType)
            {
                case AttackType.Heavy:
                    return HeavySlash;
                case AttackType.Class:
                    return ClassThrust;
                default:
                    return WithLightSwings(beat, LightSlash);
            }
        }

        private static CombatMotionProfile WithLightSwings(
            CombatBeat beat,
            CombatMotionProfile profile)
        {
            return beat.Choreography.AttackType == AttackType.Light
                ? profile.WithVisualSwingCount(3)
                : profile;
        }
    }
}
