using System;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.Serialization;

namespace StickCardRoguelike.UnityClient
{
    [CreateAssetMenu(
        fileName = "CombatPresentationStyle",
        menuName = "Stick Card Roguelike/Animation/Combat Presentation Style")]
    public sealed class CombatPresentationStyleAsset : ScriptableObject
    {
        [SerializeField] internal CombatArenaStyle arena = new CombatArenaStyle();
        [SerializeField] internal CombatHudStyle hud = new CombatHudStyle();
        [SerializeField] internal CombatPlaybackControlStyle playbackControls =
            new CombatPlaybackControlStyle();
        [SerializeField] internal CombatStatusStyle status = new CombatStatusStyle();
        [SerializeField] internal StickFigureStyle stickFigures = new StickFigureStyle();
        [SerializeField] internal CombatResponsiveLayoutStyle responsiveLayout =
            new CombatResponsiveLayoutStyle();
        [SerializeField] internal PhaseTransitionMotionAssetData phaseMotion =
            new PhaseTransitionMotionAssetData();
        [SerializeField] internal PhaseTransitionStyleEntry[] phaseTransitions =
            Array.Empty<PhaseTransitionStyleEntry>();

        internal bool TryResolvePhase(
            EnemyPlanStyle planStyle,
            out PhaseTransitionProfile profile)
        {
            if (phaseTransitions != null)
            {
                foreach (PhaseTransitionStyleEntry entry in phaseTransitions)
                {
                    if (entry != null && entry.planStyle == planStyle &&
                        entry.TryCreate(phaseMotion, out profile))
                    {
                        return true;
                    }
                }
            }

            profile = null;
            return false;
        }
    }

    internal static class CombatPresentationStyleCatalog
    {
        internal const string ResourcePath =
            "CombatAnimation/DefaultCombatPresentationStyle";

        private static CombatPresentationStyleAsset fallback;

        internal static CombatPresentationStyleAsset LoadDefault()
        {
            CombatPresentationStyleAsset asset =
                Resources.Load<CombatPresentationStyleAsset>(ResourcePath);
            if (asset != null)
            {
                return asset;
            }

            if (fallback == null)
            {
                fallback = ScriptableObject.CreateInstance<CombatPresentationStyleAsset>();
                fallback.name = "Fallback Combat Presentation Style";
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }

            return fallback;
        }
    }

    [Serializable]
    internal sealed class CombatArenaStyle
    {
        [SerializeField] internal Color background = ColorFromHex("3D4D66");
        [SerializeField] internal Color horizon = ColorFromHex("526685");
        [SerializeField] internal Color floor = ColorFromHex("2E3B4F");
        [SerializeField] internal Color player = ColorFromHex("36A4D9");
        [SerializeField] internal Color enemy = ColorFromHex("8D5BD1");
        [SerializeField] internal Color gold = ColorFromHex("F2B84B");
        [SerializeField] internal Color white = ColorFromHex("F4F7FC");
        [SerializeField] internal Color muted = ColorFromHex("93A0B6");
        [Min(1)] [SerializeField] internal int headlineFontSize = 30;
        [Min(1)] [SerializeField] internal int actionFontSize = 21;
        [Min(1)] [SerializeField] internal int outcomeFontSize = 34;
        [Min(1)] [SerializeField] internal int actorLabelFontSize = 18;
        [Min(0.01f)] [SerializeField] internal float endSequenceDuration = 0.42f;
        [SerializeField] internal float endSequenceZoom = 0.94f;
        private static Color ColorFromHex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }

    [Serializable]
    internal sealed class CombatHudStyle
    {
        [SerializeField] internal Color panel = new Color(0.055f, 0.075f, 0.12f, 0f);
        [SerializeField] internal Color track = new Color(0.02f, 0.028f, 0.05f, 0.72f);
        [SerializeField] internal bool showIntroHealth = true;
        [SerializeField] internal bool showPersistentHealth;
        [SerializeField] internal bool showHealthOnValueChange = true;
        [SerializeField] internal bool showRoundEndHealth = true;
        [SerializeField] internal bool showRoundEndLabel;
        [SerializeField] internal bool showWeaponText;
        [Min(1)] [SerializeField] internal int exchangeFontSize = 18;
        [Min(1)] [SerializeField] internal int comboFontSize = 22;
        [Min(1)] [SerializeField] internal int statusFontSize = 16;
        [Min(1)] [SerializeField] internal int nameFontSize = 17;
        [Min(1)] [SerializeField] internal int weaponFontSize = 11;
        [Min(1)] [SerializeField] internal int healthFontSize = 13;
    }

    [Serializable]
    internal sealed class CombatPlaybackControlStyle
    {
        [Min(0f)] [SerializeField] internal float autoHideSeconds = 2.5f;
        [SerializeField] internal float[] playbackSpeeds = { 0.5f, 1f, 1.5f };
        [SerializeField] internal Vector2 panelSize = new Vector2(420f, 108f);
        [SerializeField] internal Vector2 margin = new Vector2(24f, 24f);
        [Min(0f)] [SerializeField] internal float buttonGap = 12f;
        [SerializeField] internal Color panel = new Color(0.025f, 0.035f, 0.065f, 0.88f);
        [SerializeField] internal Color button = new Color(0.12f, 0.17f, 0.27f, 0.96f);
        [SerializeField] internal Color text = new Color(0.96f, 0.97f, 0.99f, 1f);
        [Min(1)] [SerializeField] internal int fontSize = 24;
    }

    [Serializable]
    internal sealed class CombatStatusStyle
    {
        [SerializeField] internal Color bleedPanel =
            new Color(0.42f, 0.025f, 0.055f, 0.94f);
        [SerializeField] internal Color bleedText =
            new Color(1f, 0.34f, 0.36f, 1f);
        [SerializeField] internal Color poisonPanel =
            new Color(0.09f, 0.25f, 0.045f, 0.94f);
        [SerializeField] internal Color poisonText =
            new Color(0.55f, 1f, 0.34f, 1f);
        [SerializeField] internal Vector2 widgetSize = new Vector2(276f, 44f);
        [SerializeField] internal Vector2 badgeSize = new Vector2(128f, 38f);
        [SerializeField] internal float badgeOffset = 70f;
        [Min(1)] [SerializeField] internal int fontSize = 15;
    }

    [Serializable]
    internal sealed class StickFigureStyle
    {
        [SerializeField] internal Color ink = new Color(0.09f, 0.095f, 0.105f, 1f);
        [Range(0f, 1f)] [SerializeField] internal float accentAlpha = 0.92f;
        [FormerlySerializedAs("outlineThickness")]
        [Range(1f, 8f)] [SerializeField] internal float identityRingThickness = 2f;
        [Range(0f, 12f)] [SerializeField] internal float jointOverlap = 4f;
        [SerializeField] internal StickFigureSilhouette swordsman =
            new StickFigureSilhouette();
        [SerializeField] internal StickFigureSilhouette darkMage =
            StickFigureSilhouette.CreateDarkMage();

        internal StickFigureSilhouette Resolve(CharacterId characterId)
        {
            StickFigureSilhouette resolved = CharacterRoster.GetRequired(characterId).PresentationFamily ==
                CharacterPresentationFamily.Magic
                ? darkMage
                : swordsman;
            return resolved ?? new StickFigureSilhouette();
        }
    }

    [Serializable]
    internal sealed class StickFigureSilhouette
    {
        [SerializeField] internal Vector2 rootSize = new Vector2(270f, 345f);
        [SerializeField] internal Vector2 torsoSize = new Vector2(32f, 116f);
        [SerializeField] internal Vector2 torsoPosition = new Vector2(0f, 178f);
        [SerializeField] internal Vector2 headSize = new Vector2(82f, 82f);
        [SerializeField] internal Vector2 headPosition = new Vector2(0f, 276f);
        [SerializeField] internal Vector2 upperArmSize = new Vector2(23f, 78f);
        [SerializeField] internal Vector2 forearmSize = new Vector2(20f, 72f);
        [SerializeField] internal float shoulderHeight = 231f;
        [SerializeField] internal float shoulderSpread = 7f;
        [SerializeField] internal Vector2 thighSize = new Vector2(26f, 92f);
        [SerializeField] internal Vector2 shinSize = new Vector2(22f, 88f);
        [SerializeField] internal float hipHeight = 116f;
        [SerializeField] internal float hipSpread = 7f;
        [SerializeField] internal float jointSize = 22f;
        [SerializeField] internal Vector2 footSize = new Vector2(42f, 17f);

        internal static StickFigureSilhouette CreateDarkMage()
        {
            return new StickFigureSilhouette
            {
                rootSize = new Vector2(260f, 350f),
                torsoSize = new Vector2(25f, 128f),
                torsoPosition = new Vector2(0f, 176f),
                headSize = new Vector2(76f, 76f),
                headPosition = new Vector2(0f, 280f),
                upperArmSize = new Vector2(19f, 82f),
                forearmSize = new Vector2(17f, 78f),
                shoulderHeight = 235f,
                shoulderSpread = 5f,
                thighSize = new Vector2(22f, 94f),
                shinSize = new Vector2(18f, 91f),
                hipHeight = 116f,
                hipSpread = 5f,
                jointSize = 19f,
                footSize = new Vector2(37f, 14f)
            };
        }
    }

    [Serializable]
    internal sealed class PhaseTransitionStyleEntry
    {
        [SerializeField] internal EnemyPlanStyle planStyle;
        [SerializeField] internal Color accentColor = new Color(0.76f, 0.3f, 1f, 1f);
        [SerializeField] internal Color veilColor = new Color(0.12f, 0.015f, 0.2f, 0.72f);
        [Min(0.01f)] [SerializeField] internal float focusDuration = 0.46f;
        [Min(0.01f)] [SerializeField] internal float surgeDuration = 0.72f;
        [Min(0.01f)] [SerializeField] internal float revealDuration = 1.05f;
        [Range(1f, 1.28f)] [SerializeField] internal float focusZoom = 1.22f;
        [Min(1)] [SerializeField] internal int eyePulseCount = 3;
        [Range(0f, 1f)] [SerializeField] internal float persistentAuraIntensity = 0.34f;
        [Range(0f, 1f)] [SerializeField] internal float persistentEyeIntensity = 0.2f;

        internal bool TryCreate(
            PhaseTransitionMotionAssetData motion,
            out PhaseTransitionProfile profile)
        {
            try
            {
                profile = new PhaseTransitionProfile(
                    accentColor,
                    veilColor,
                    focusDuration,
                    surgeDuration,
                    revealDuration,
                    focusZoom,
                    eyePulseCount,
                    persistentAuraIntensity,
                    persistentEyeIntensity,
                    motion == null ? null : motion.Create());
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                profile = null;
                return false;
            }
        }
    }

    [Serializable]
    internal sealed class PhaseTransitionMotionAssetData
    {
        [SerializeField] internal float playerFocusIdleSpeed = 0.35f;
        [SerializeField] internal float enemyFocusIdleSpeed = 0.25f;
        [SerializeField] internal float enemyFocusIdleOffset = 0.55f;
        [SerializeField] internal float focusAuraIntensity = 0.35f;
        [SerializeField] internal float focusCameraTilt = -1.4f;
        [Range(0f, 1f)] [SerializeField] internal float eyeBaseIntensity = 0.28f;
        [Range(0f, 1f)] [SerializeField] internal float eyePulseIntensity = 0.72f;
        [Range(0f, 1f)] [SerializeField] internal float auraBaseIntensity = 0.42f;
        [Range(0f, 1f)] [SerializeField] internal float auraPulseIntensity = 0.58f;
        [Range(0f, 1f)] [SerializeField] internal float trailRiseIntensity = 0.65f;
        [Range(0f, 1f)] [SerializeField] internal float trailPulseIntensity = 0.35f;
        [Range(0f, 1f)] [SerializeField] internal float contactPulseIntensity = 0.45f;
        [Range(0f, 1f)] [SerializeField] internal float flashAlpha = 0.16f;
        [Range(0f, 1f)] [SerializeField] internal float shakeFade = 0.45f;
        [SerializeField] internal float shakeStrength = 9f;
        [SerializeField] internal float shakeCycles = 12f;
        [SerializeField] internal float verticalShake = 2.5f;
        [Range(0f, 1f)] [SerializeField] internal float revealBaseIntensity = 0.68f;
        [Range(0f, 1f)] [SerializeField] internal float revealBreathAmplitude = 0.14f;
        [SerializeField] internal float revealBreathCycles = 2f;
        [Range(0f, 1f)] [SerializeField] internal float revealTrailScale = 0.72f;
        [SerializeField] internal float revealEnemyIdleOffset = 0.4f;
        [SerializeField] internal float revealZoomPullback = 0.035f;

        internal PhaseTransitionMotionProfile Create()
        {
            return new PhaseTransitionMotionProfile(
                playerFocusIdleSpeed,
                enemyFocusIdleSpeed,
                enemyFocusIdleOffset,
                focusAuraIntensity,
                focusCameraTilt,
                eyeBaseIntensity,
                eyePulseIntensity,
                auraBaseIntensity,
                auraPulseIntensity,
                trailRiseIntensity,
                trailPulseIntensity,
                contactPulseIntensity,
                flashAlpha,
                shakeFade,
                shakeStrength,
                shakeCycles,
                verticalShake,
                revealBaseIntensity,
                revealBreathAmplitude,
                revealBreathCycles,
                revealTrailScale,
                revealEnemyIdleOffset,
                revealZoomPullback);
        }
    }
}
