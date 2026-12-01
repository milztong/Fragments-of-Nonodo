using System;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    [CreateAssetMenu(
        fileName = "CombatEffectVfxSettings",
        menuName = "Stick Card Roguelike/Animation/Combat Effect VFX Settings")]
    public sealed class CombatEffectVfxSettingsAsset : ScriptableObject
    {
        [SerializeField] internal CombatEffectPoolSettings pools = new CombatEffectPoolSettings();
        [SerializeField] internal CombatEffectTimingSettings timing = new CombatEffectTimingSettings();
        [SerializeField] internal ShieldVfxSettings shield = new ShieldVfxSettings();
        [SerializeField] internal RadialBurstVfxSettings bonus = RadialBurstVfxSettings.Bonus();
        [SerializeField] internal CriticalVfxSettings critical = new CriticalVfxSettings();
        [SerializeField] internal BleedVfxSettings bleed = new BleedVfxSettings();
        [SerializeField] internal PoisonVfxSettings poison = new PoisonVfxSettings();
        [SerializeField] internal HealingVfxSettings healing = new HealingVfxSettings();
        [SerializeField] internal LifeStealVfxSettings lifeSteal = new LifeStealVfxSettings();

        private void OnValidate()
        {
            pools.Sanitize();
            timing.Sanitize();
        }
    }

    internal static class CombatEffectVfxSettingsCatalog
    {
        internal const string ResourcePath =
            "CombatAnimation/DefaultCombatEffectVfxSettings";

        private static CombatEffectVfxSettingsAsset fallback;

        internal static CombatEffectVfxSettingsAsset LoadDefault()
        {
            CombatEffectVfxSettingsAsset asset =
                Resources.Load<CombatEffectVfxSettingsAsset>(ResourcePath);
            if (asset != null)
            {
                asset.pools.Sanitize();
                asset.timing.Sanitize();
                return asset;
            }

            if (fallback == null)
            {
                fallback = ScriptableObject.CreateInstance<CombatEffectVfxSettingsAsset>();
                fallback.name = "Fallback Combat Effect VFX Settings";
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }

            return fallback;
        }
    }

    [Serializable]
    internal sealed class CombatEffectPoolSettings
    {
        [Min(1)] [SerializeField] internal int shieldSegments = 6;
        [Min(1)] [SerializeField] internal int criticalRays = 8;
        [Min(1)] [SerializeField] internal int statusParticles = 10;
        [Min(1)] [SerializeField] internal int recoveryParticles = 8;
        [Min(1)] [SerializeField] internal int lifeStealNodes = 8;

        internal void Sanitize()
        {
            shieldSegments = Mathf.Clamp(shieldSegments, 1, 64);
            criticalRays = Mathf.Clamp(criticalRays, 1, 64);
            statusParticles = Mathf.Clamp(statusParticles, 1, 64);
            recoveryParticles = Mathf.Clamp(recoveryParticles, 1, 64);
            lifeStealNodes = Mathf.Clamp(lifeStealNodes, 1, 64);
        }
    }

    [Serializable]
    internal sealed class CombatEffectTimingSettings
    {
        [Min(0.01f)] [SerializeField] internal float recoveryDuration = 0.48f;
        [Min(0.01f)] [SerializeField] internal float statusDuration = 0.52f;
        [Range(0.05f, 0.95f)] [SerializeField] internal float previewRecoveryShare = 0.52f;

        internal void Sanitize()
        {
            recoveryDuration = Mathf.Max(0.01f, recoveryDuration);
            statusDuration = Mathf.Max(0.01f, statusDuration);
            previewRecoveryShare = Mathf.Clamp(previewRecoveryShare, 0.05f, 0.95f);
        }
    }

    [Serializable]
    internal sealed class ShieldVfxSettings
    {
        [SerializeField] internal Color color = new Color(0.25f, 0.9f, 1f, 1f);
        [SerializeField] internal float appearSpeed = 2.2f;
        [SerializeField] internal float formingStartRadius = 78f;
        [SerializeField] internal float formedRadius = 100f;
        [SerializeField] internal float brokenRadius = 185f;
        [SerializeField] internal float verticalScale = 1.12f;
        [SerializeField] internal float angleOffset = 30f;
        [SerializeField] internal float rotationOffset = 90f;
        [SerializeField] internal float breakRotation = 22f;
        [SerializeField] internal float startWidth = 62f;
        [SerializeField] internal float endWidth = 88f;
        [SerializeField] internal float height = 13f;
        [SerializeField] internal float brokenHeight = 5f;
        [Range(0f, 1f)] [SerializeField] internal float alpha = 0.9f;
    }

    [Serializable]
    internal sealed class RadialBurstVfxSettings
    {
        [SerializeField] internal Color glowColor;
        [SerializeField] internal Color coreColor = Color.white;
        [Range(0f, 1f)] [SerializeField] internal float glowAlpha;
        [Range(0f, 1f)] [SerializeField] internal float coreAlpha;
        [SerializeField] internal float glowStartSize;
        [SerializeField] internal float glowEndSize;
        [SerializeField] internal float coreStartSize;
        [SerializeField] internal float coreEndSize;

        internal static RadialBurstVfxSettings Bonus()
        {
            return new RadialBurstVfxSettings
            {
                glowColor = new Color(1f, 0.62f, 0.12f, 1f),
                coreColor = Color.white,
                glowAlpha = 0.34f,
                coreAlpha = 0.82f,
                glowStartSize = 90f,
                glowEndSize = 330f,
                coreStartSize = 28f,
                coreEndSize = 128f
            };
        }

        internal static RadialBurstVfxSettings Critical()
        {
            return new RadialBurstVfxSettings
            {
                glowColor = new Color(1f, 0.86f, 0.28f, 1f),
                coreColor = Color.white,
                glowAlpha = 0.58f,
                coreAlpha = 1f,
                glowStartSize = 145f,
                glowEndSize = 440f,
                coreStartSize = 48f,
                coreEndSize = 168f
            };
        }

        internal static RadialBurstVfxSettings Bleed()
        {
            return new RadialBurstVfxSettings
            {
                glowColor = new Color(0.88f, 0.06f, 0.13f, 1f),
                coreColor = new Color(1f, 0.32f, 0.28f, 1f),
                glowAlpha = 0.34f,
                coreAlpha = 0.82f,
                glowStartSize = 85f,
                glowEndSize = 280f,
                coreStartSize = 24f,
                coreEndSize = 92f
            };
        }

        internal static RadialBurstVfxSettings Poison()
        {
            return new RadialBurstVfxSettings
            {
                glowColor = new Color(0.34f, 0.95f, 0.18f, 1f),
                coreColor = new Color(0.55f, 0.2f, 0.82f, 1f),
                glowAlpha = 0.28f,
                coreAlpha = 0.72f,
                glowStartSize = 95f,
                glowEndSize = 310f,
                coreStartSize = 30f,
                coreEndSize = 105f
            };
        }
    }

    [Serializable]
    internal sealed class CriticalVfxSettings
    {
        [SerializeField] internal RadialBurstVfxSettings burst = RadialBurstVfxSettings.Critical();
        [SerializeField] internal float mirroredAngleOffset = 22.5f;
        [SerializeField] internal float rayStartRadius = 42f;
        [SerializeField] internal float rayEndRadius = 190f;
        [SerializeField] internal float rayStartLength = 126f;
        [SerializeField] internal float rayEndLength = 42f;
        [SerializeField] internal float rayStartThickness = 15f;
        [SerializeField] internal float rayEndThickness = 4f;
        [Range(0f, 1f)] [SerializeField] internal float primaryAlpha = 0.95f;
        [Range(0f, 1f)] [SerializeField] internal float secondaryAlpha = 0.72f;
    }

    [Serializable]
    internal sealed class BleedVfxSettings
    {
        [SerializeField] internal RadialBurstVfxSettings burst = RadialBurstVfxSettings.Bleed();
        [SerializeField] internal Color accentColor = new Color(1f, 0.24f, 0.2f, 1f);
        [SerializeField] internal float spawnSpeed = 1.4f;
        [SerializeField] internal float spawnDelay = 0.035f;
        [SerializeField] internal float spread = 15f;
        [SerializeField] internal float forwardTravel = 52f;
        [SerializeField] internal float forwardTravelPerParticle = 3f;
        [SerializeField] internal float startHeight = 16f;
        [SerializeField] internal float heightVariation = 10f;
        [SerializeField] internal float endHeight = -145f;
        [SerializeField] internal float fallPerParticle = 3f;
        [SerializeField] internal float startRotation = -18f;
        [SerializeField] internal float rotationPerParticle = 7f;
        [SerializeField] internal float baseWidth = 12f;
        [SerializeField] internal float widthVariation = 4f;
        [SerializeField] internal float startLength = 42f;
        [SerializeField] internal float endLength = 15f;
        [Range(0f, 1f)] [SerializeField] internal float alpha = 0.9f;
    }

    [Serializable]
    internal sealed class PoisonVfxSettings
    {
        [SerializeField] internal RadialBurstVfxSettings burst = RadialBurstVfxSettings.Poison();
        [SerializeField] internal float spawnSpeed = 1.35f;
        [SerializeField] internal float spawnDelay = 0.03f;
        [SerializeField] internal float angleStep = 2.17f;
        [SerializeField] internal float rotationTurns = 1.4f;
        [SerializeField] internal float startRadius = 22f;
        [SerializeField] internal float radiusPerParticle = 8f;
        [SerializeField] internal float radialTravel = 32f;
        [SerializeField] internal float startHeight = -18f;
        [SerializeField] internal float endHeight = 128f;
        [SerializeField] internal float heightPerParticle = 4f;
        [SerializeField] internal float waveHeight = 18f;
        [SerializeField] internal float baseSize = 13f;
        [SerializeField] internal float sizeVariation = 5f;
        [SerializeField] internal float endSize = 30f;
        [Range(0f, 1f)] [SerializeField] internal float alpha = 0.82f;
    }

    [Serializable]
    internal sealed class HealingVfxSettings
    {
        [SerializeField] internal Color color = new Color(0.3f, 1f, 0.5f, 1f);
        [Range(0f, 1f)] [SerializeField] internal float glowAlpha = 0.24f;
        [SerializeField] internal float glowStartSize = 110f;
        [SerializeField] internal float glowEndSize = 230f;
        [SerializeField] internal float spawnSpeed = 1.35f;
        [SerializeField] internal float spawnDelay = 0.055f;
        [SerializeField] internal float horizontalPhase = 2.41f;
        [SerializeField] internal float horizontalSpread = 34f;
        [SerializeField] internal float spreadPerParticle = 4f;
        [SerializeField] internal float waveAmplitude = 14f;
        [SerializeField] internal float startHeight = -70f;
        [SerializeField] internal float endHeight = 155f;
        [Range(0f, 1f)] [SerializeField] internal float particleAlpha = 0.85f;
        [SerializeField] internal float particleSize = 13f;
        [SerializeField] internal float sizeVariation = 5f;
    }

    [Serializable]
    internal sealed class LifeStealVfxSettings
    {
        [SerializeField] internal Color color = new Color(0.94f, 0.14f, 0.38f, 1f);
        [SerializeField] internal Color alternateColor = new Color(0.58f, 0.16f, 0.92f, 1f);
        [Range(0f, 1f)] [SerializeField] internal float glowAlpha = 0.28f;
        [SerializeField] internal float glowStartSize = 90f;
        [SerializeField] internal float glowEndSize = 205f;
        [SerializeField] internal float spawnSpeed = 1.45f;
        [SerializeField] internal float spawnDelay = 0.075f;
        [SerializeField] internal float arcHeight = 55f;
        [SerializeField] internal float arcHeightPerNode = 7f;
        [Range(0f, 1f)] [SerializeField] internal float alpha = 0.9f;
        [SerializeField] internal float startSize = 24f;
        [SerializeField] internal float endSize = 10f;
    }
}
