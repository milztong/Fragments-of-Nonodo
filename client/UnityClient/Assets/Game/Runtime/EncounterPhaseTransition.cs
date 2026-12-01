using System;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Immutable presentation data for an encounter phase change. Gameplay content
    /// selects a profile, while the animation director only interprets visual values.
    /// </summary>
    internal sealed class PhaseTransitionProfile
    {
        public PhaseTransitionProfile(
            Color accentColor,
            Color veilColor,
            float focusDuration,
            float surgeDuration,
            float revealDuration,
            float focusZoom,
            int eyePulseCount,
            float persistentAuraIntensity,
            float persistentEyeIntensity,
            PhaseTransitionMotionProfile motion = null)
        {
            if (focusDuration <= 0f || surgeDuration <= 0f || revealDuration <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(focusDuration));
            }

            if (focusZoom < 1f || focusZoom > 1.28f)
            {
                throw new ArgumentOutOfRangeException(nameof(focusZoom));
            }

            if (eyePulseCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(eyePulseCount));
            }

            if (persistentAuraIntensity < 0f || persistentAuraIntensity > 1f ||
                persistentEyeIntensity < 0f || persistentEyeIntensity > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(persistentAuraIntensity));
            }

            AccentColor = accentColor;
            VeilColor = veilColor;
            FocusDuration = focusDuration;
            SurgeDuration = surgeDuration;
            RevealDuration = revealDuration;
            FocusZoom = focusZoom;
            EyePulseCount = eyePulseCount;
            PersistentAuraIntensity = persistentAuraIntensity;
            PersistentEyeIntensity = persistentEyeIntensity;
            Motion = motion ?? PhaseTransitionMotionProfile.Default;
        }

        public Color AccentColor { get; }
        public Color VeilColor { get; }
        public float FocusDuration { get; }
        public float SurgeDuration { get; }
        public float RevealDuration { get; }
        public float FocusZoom { get; }
        public int EyePulseCount { get; }
        public float PersistentAuraIntensity { get; }
        public float PersistentEyeIntensity { get; }
        public PhaseTransitionMotionProfile Motion { get; }
    }

    internal sealed class PhaseTransitionMotionProfile
    {
        internal static readonly PhaseTransitionMotionProfile Default =
            new PhaseTransitionMotionAssetData().Create();

        public PhaseTransitionMotionProfile(
            float playerFocusIdleSpeed,
            float enemyFocusIdleSpeed,
            float enemyFocusIdleOffset,
            float focusAuraIntensity,
            float focusCameraTilt,
            float eyeBaseIntensity,
            float eyePulseIntensity,
            float auraBaseIntensity,
            float auraPulseIntensity,
            float trailRiseIntensity,
            float trailPulseIntensity,
            float contactPulseIntensity,
            float flashAlpha,
            float shakeFade,
            float shakeStrength,
            float shakeCycles,
            float verticalShake,
            float revealBaseIntensity,
            float revealBreathAmplitude,
            float revealBreathCycles,
            float revealTrailScale,
            float revealEnemyIdleOffset,
            float revealZoomPullback)
        {
            PlayerFocusIdleSpeed = playerFocusIdleSpeed;
            EnemyFocusIdleSpeed = enemyFocusIdleSpeed;
            EnemyFocusIdleOffset = enemyFocusIdleOffset;
            FocusAuraIntensity = focusAuraIntensity;
            FocusCameraTilt = focusCameraTilt;
            EyeBaseIntensity = eyeBaseIntensity;
            EyePulseIntensity = eyePulseIntensity;
            AuraBaseIntensity = auraBaseIntensity;
            AuraPulseIntensity = auraPulseIntensity;
            TrailRiseIntensity = trailRiseIntensity;
            TrailPulseIntensity = trailPulseIntensity;
            ContactPulseIntensity = contactPulseIntensity;
            FlashAlpha = flashAlpha;
            ShakeFade = shakeFade;
            ShakeStrength = shakeStrength;
            ShakeCycles = shakeCycles;
            VerticalShake = verticalShake;
            RevealBaseIntensity = revealBaseIntensity;
            RevealBreathAmplitude = revealBreathAmplitude;
            RevealBreathCycles = revealBreathCycles;
            RevealTrailScale = revealTrailScale;
            RevealEnemyIdleOffset = revealEnemyIdleOffset;
            RevealZoomPullback = revealZoomPullback;
        }

        public float PlayerFocusIdleSpeed { get; }
        public float EnemyFocusIdleSpeed { get; }
        public float EnemyFocusIdleOffset { get; }
        public float FocusAuraIntensity { get; }
        public float FocusCameraTilt { get; }
        public float EyeBaseIntensity { get; }
        public float EyePulseIntensity { get; }
        public float AuraBaseIntensity { get; }
        public float AuraPulseIntensity { get; }
        public float TrailRiseIntensity { get; }
        public float TrailPulseIntensity { get; }
        public float ContactPulseIntensity { get; }
        public float FlashAlpha { get; }
        public float ShakeFade { get; }
        public float ShakeStrength { get; }
        public float ShakeCycles { get; }
        public float VerticalShake { get; }
        public float RevealBaseIntensity { get; }
        public float RevealBreathAmplitude { get; }
        public float RevealBreathCycles { get; }
        public float RevealTrailScale { get; }
        public float RevealEnemyIdleOffset { get; }
        public float RevealZoomPullback { get; }
    }

    internal sealed class EncounterPhaseTransition
    {
        public EncounterPhaseTransition(
            string encounterName,
            string phaseName,
            PhaseTransitionProfile profile)
        {
            EncounterName = RequireText(encounterName, nameof(encounterName));
            PhaseName = RequireText(phaseName, nameof(phaseName));
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
        }

        public string EncounterName { get; }
        public string PhaseName { get; }
        public PhaseTransitionProfile Profile { get; }

        private static string RequireText(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("A value is required.", parameterName);
            }

            return value;
        }
    }

    /// <summary>
    /// Presentation-only profile catalog. New themes can be added without touching
    /// phase detection, combat resolution or the animation algorithm.
    /// </summary>
    internal static class EncounterPhaseTransitionCatalog
    {
        private static readonly PhaseTransitionProfile DarkAwakening = new PhaseTransitionProfile(
            FromHex("C34CFF"),
            new Color(0.12f, 0.015f, 0.2f, 0.72f),
            0.46f,
            0.72f,
            1.05f,
            1.22f,
            3,
            0.34f,
            0.2f);

        private static readonly PhaseTransitionProfile Standard = new PhaseTransitionProfile(
            FromHex("F2B84B"),
            new Color(0.08f, 0.03f, 0.13f, 0.58f),
            0.38f,
            0.58f,
            0.9f,
            1.16f,
            2,
            0.18f,
            0.08f);

        public static EncounterPhaseTransition Create(
            EncounterDefinition encounter,
            EncounterPhaseDefinition phase)
        {
            if (encounter == null)
            {
                throw new ArgumentNullException(nameof(encounter));
            }

            if (phase == null)
            {
                throw new ArgumentNullException(nameof(phase));
            }

            CombatPresentationStyleAsset presentation =
                CombatPresentationStyleCatalog.LoadDefault();
            PhaseTransitionProfile profile;
            if (!presentation.TryResolvePhase(phase.PlanStyle, out profile))
            {
                profile = phase.PlanStyle == EnemyPlanStyle.Combo
                    ? DarkAwakening
                    : Standard;
            }
            return new EncounterPhaseTransition(
                encounter.DisplayName,
                phase.DisplayName,
                profile);
        }

        private static Color FromHex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}
