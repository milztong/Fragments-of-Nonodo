using System;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    [CreateAssetMenu(
        fileName = "CombatDirectionSettings",
        menuName = "Stick Card Roguelike/Animation/Combat Direction Settings")]
    public sealed class CombatDirectionSettingsAsset : ScriptableObject
    {
        [SerializeField] internal CombatCameraDirectionSettings camera =
            new CombatCameraDirectionSettings();
        [SerializeField] internal CombatActorDirectionSettings actors =
            new CombatActorDirectionSettings();
        [SerializeField] internal CombatProjectileDirectionSettings projectile =
            new CombatProjectileDirectionSettings();
        [SerializeField] internal CombatImpactDirectionSettings impact =
            new CombatImpactDirectionSettings();

        internal float AnticipationZoom(float impactStrength)
        {
            return Mathf.Clamp(
                camera.anticipationZoomBase + impactStrength * camera.anticipationStrengthScale,
                camera.anticipationZoomMin,
                camera.anticipationZoomMax);
        }

        internal float ImpactZoom(float impactStrength)
        {
            return Mathf.Clamp(
                camera.impactZoomBase + impactStrength * camera.impactStrengthScale,
                camera.impactZoomMin,
                camera.impactZoomMax);
        }
    }

    internal static class CombatDirectionSettingsCatalog
    {
        internal const string ResourcePath =
            "CombatAnimation/DefaultCombatDirectionSettings";

        private static CombatDirectionSettingsAsset fallback;

        internal static CombatDirectionSettingsAsset LoadDefault()
        {
            CombatDirectionSettingsAsset asset =
                Resources.Load<CombatDirectionSettingsAsset>(ResourcePath);
            if (asset != null)
            {
                return asset;
            }

            if (fallback == null)
            {
                fallback = ScriptableObject.CreateInstance<CombatDirectionSettingsAsset>();
                fallback.name = "Fallback Combat Direction Settings";
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }

            return fallback;
        }
    }

    [Serializable]
    internal sealed class CombatCameraDirectionSettings
    {
        [SerializeField] internal float introDuration = 0.28f;
        [SerializeField] internal float introStartZoom = 0.94f;
        [Range(0f, 1f)] [SerializeField] internal float engagementFocusBlend = 0.42f;
        [SerializeField] internal float chainedEngagementZoom = 1.075f;
        [SerializeField] internal float anticipationZoomBase = 1.035f;
        [SerializeField] internal float anticipationStrengthScale = 0.035f;
        [SerializeField] internal float anticipationZoomMin = 1.04f;
        [SerializeField] internal float anticipationZoomMax = 1.095f;
        [SerializeField] internal float anticipationZoomPush = 0.025f;
        [SerializeField] internal float engagementTilt = 0.35f;
        [SerializeField] internal float anticipationTilt = 0.8f;
        [SerializeField] internal float anticipationVerticalOffset = -8f;
        [SerializeField] internal float strikeZoomBase = 1.1f;
        [SerializeField] internal float strikeStrengthScale = 0.035f;
        [SerializeField] internal float strikeEndTilt = 0.15f;
        [SerializeField] internal float strikeVerticalArc = 10f;
        [SerializeField] internal float impactZoomBase = 1.12f;
        [SerializeField] internal float impactStrengthScale = 0.055f;
        [SerializeField] internal float impactZoomMin = 1.15f;
        [SerializeField] internal float impactZoomMax = 1.22f;
        [SerializeField] internal float hitImpactTilt = 1.1f;
        [SerializeField] internal float counterImpactTilt = -1.8f;
    }

    [Serializable]
    internal sealed class CombatActorDirectionSettings
    {
        [Range(0f, 1f)] [SerializeField] internal float attackWindupPose = 0.32f;
        [Range(0f, 1f)] [SerializeField] internal float defenseWindupPose = 0.55f;
        [SerializeField] internal float weaponTrailRamp = 1.5f;
        [Range(0f, 1f)] [SerializeField] internal float chainedHitRetreat = 0.72f;
        [Range(0f, 1f)] [SerializeField] internal float finalHitRetreat = 0.25f;
        [SerializeField] internal float counterAttackRewind = 0.7f;
        [SerializeField] internal float counterDefenseHold = 0.35f;
        [SerializeField] internal float blockedRecoil = 0.65f;
        [SerializeField] internal float blockedAttackRewind = 0.45f;
        [SerializeField] internal float blockedDefenseHold = 0.18f;
        [SerializeField] internal float hitAttackRewind = 0.35f;
    }

    [Serializable]
    internal sealed class CombatProjectileDirectionSettings
    {
        [SerializeField] internal Vector2 startOffset = new Vector2(105f, 218f);
        [SerializeField] internal Vector2 impactOffset = new Vector2(90f, 218f);
        [SerializeField] internal float standardArcHeight = 34f;
        [SerializeField] internal float burstArcHeight = 90f;
        [SerializeField] internal float startScale = 0.65f;
        [SerializeField] internal float endScale = 1.15f;
        [SerializeField] internal float impactStrengthScale = 0.25f;
    }

    [Serializable]
    internal sealed class CombatImpactDirectionSettings
    {
        [SerializeField] internal float flashBaseAlpha = 0.12f;
        [SerializeField] internal float flashStrengthScale = 0.16f;
        [SerializeField] internal float blockedFlashScale = 0.86f;
        [SerializeField] internal float shakeCycles = 8f;
        [SerializeField] internal float shakeStrength = 8f;
        [SerializeField] internal float verticalShakeScale = 0.35f;
    }
}
