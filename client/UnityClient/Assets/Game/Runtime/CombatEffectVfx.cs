using System;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Reusable, allocation-free visuals for card effects. The shapes are prototype assets;
    /// final particles or shaders can replace this class without touching combat rules.
    /// </summary>
    internal sealed class CombatEffectVfxDirector
    {
        private readonly CombatEffectVfxSettingsAsset settings;
        private readonly RectTransform root;
        private readonly Image[] shieldSegments;
        private readonly Image bonusGlow;
        private readonly Image bonusCore;
        private readonly Image[] criticalRays;
        private readonly Image[] statusParticles;
        private readonly Image recoveryGlow;
        private readonly Image[] recoveryParticles;
        private readonly Image[] transferNodes;

        public CombatEffectVfxDirector(
            RectTransform parent,
            CombatEffectVfxSettingsAsset settings = null)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            this.settings = settings ?? CombatEffectVfxSettingsCatalog.LoadDefault();
            shieldSegments = new Image[this.settings.pools.shieldSegments];
            criticalRays = new Image[this.settings.pools.criticalRays];
            statusParticles = new Image[this.settings.pools.statusParticles];
            recoveryParticles = new Image[this.settings.pools.recoveryParticles];
            transferNodes = new Image[this.settings.pools.lifeStealNodes];

            root = CreateRect(parent, "Card Effect VFX Layer");
            Stretch(root);

            for (int index = 0; index < shieldSegments.Length; index++)
            {
                shieldSegments[index] = CreateImage(root, "Shield Segment " + (index + 1), Color.clear);
            }

            bonusGlow = CreateCircle(root, "Bonus Damage Glow", Color.clear);
            bonusCore = CreateCircle(root, "Bonus Damage Core", Color.clear);

            for (int index = 0; index < criticalRays.Length; index++)
            {
                criticalRays[index] = CreateImage(
                    root,
                    "Critical Ray " + (index + 1),
                    Color.clear);
            }

            for (int index = 0; index < statusParticles.Length; index++)
            {
                statusParticles[index] = CreateCircle(
                    root,
                    "Status Particle " + (index + 1),
                    Color.clear);
            }

            recoveryGlow = CreateCircle(root, "Recovery Aura", Color.clear);

            for (int index = 0; index < recoveryParticles.Length; index++)
            {
                recoveryParticles[index] = CreateCircle(
                    root,
                    "Recovery Particle " + (index + 1),
                    Color.clear);
            }

            for (int index = 0; index < transferNodes.Length; index++)
            {
                transferNodes[index] = CreateCircle(
                    root,
                    "Life Steal Node " + (index + 1),
                    Color.clear);
            }

            Reset();
        }

        public int ShieldSegmentPoolSize => shieldSegments.Length;
        public int CriticalRayPoolSize => criticalRays.Length;
        public int StatusParticlePoolSize => statusParticles.Length;
        public int RecoveryParticlePoolSize => recoveryParticles.Length;
        public int TransferNodePoolSize => transferNodes.Length;
        public float RecoveryDuration => settings.timing.recoveryDuration;
        public float StatusDuration => settings.timing.statusDuration;
        public float PreviewRecoveryShare => settings.timing.previewRecoveryShare;

        public void Reset()
        {
            Hide(shieldSegments);
            Hide(criticalRays);
            Hide(statusParticles);
            Hide(recoveryParticles);
            Hide(transferNodes);
            Hide(bonusGlow);
            Hide(bonusCore);
            Hide(recoveryGlow);
        }

        public void SetShield(float progress, Vector2 position, bool breaking)
        {
            float eased = EaseOut(progress);
            ShieldVfxSettings profile = settings.shield;
            float visibility = breaking
                ? 1f - eased
                : Mathf.Clamp01(progress * profile.appearSpeed);
            float radius = breaking
                ? Mathf.Lerp(profile.formedRadius, profile.brokenRadius, eased)
                : Mathf.Lerp(profile.formingStartRadius, profile.formedRadius, eased);

            for (int index = 0; index < shieldSegments.Length; index++)
            {
                float angle = index * (360f / shieldSegments.Length) + profile.angleOffset;
                float radians = angle * Mathf.Deg2Rad;
                RectTransform segment = shieldSegments[index].rectTransform;
                segment.anchoredPosition = position + new Vector2(
                    Mathf.Cos(radians) * radius,
                    Mathf.Sin(radians) * radius * profile.verticalScale);
                segment.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    angle + profile.rotationOffset +
                    eased * (breaking ? profile.breakRotation : 0f));
                segment.sizeDelta = new Vector2(
                    Mathf.Lerp(profile.startWidth, profile.endWidth, visibility),
                    breaking
                        ? Mathf.Lerp(profile.height, profile.brokenHeight, eased)
                        : profile.height);
                SetColor(shieldSegments[index], profile.color, visibility * profile.alpha);
            }
        }

        public void SetBonusDamage(float progress, Vector2 position)
        {
            Hide(criticalRays);
            Hide(statusParticles);
            SetBurst(settings.bonus, progress, position);
        }

        public void SetCritical(float progress, Vector2 position, float facingDirection)
        {
            Hide(statusParticles);
            CriticalVfxSettings profile = settings.critical;
            float eased = SetBurst(profile.burst, progress, position);
            float visibility = 1f - eased;

            for (int index = 0; index < criticalRays.Length; index++)
            {
                float angle = index * (360f / criticalRays.Length) +
                    (facingDirection < 0f ? profile.mirroredAngleOffset : 0f);
                float radians = angle * Mathf.Deg2Rad;
                RectTransform ray = criticalRays[index].rectTransform;
                float radius = Mathf.Lerp(profile.rayStartRadius, profile.rayEndRadius, eased);
                ray.anchoredPosition = position + new Vector2(
                    Mathf.Cos(radians) * radius,
                    Mathf.Sin(radians) * radius);
                ray.localRotation = Quaternion.Euler(0f, 0f, angle);
                ray.sizeDelta = new Vector2(
                    Mathf.Lerp(profile.rayStartLength, profile.rayEndLength, eased),
                    Mathf.Lerp(profile.rayStartThickness, profile.rayEndThickness, eased));
                SetColor(
                    criticalRays[index],
                    index % 2 == 0 ? profile.burst.glowColor : profile.burst.coreColor,
                    visibility * (index % 2 == 0
                        ? profile.primaryAlpha
                        : profile.secondaryAlpha));
            }
        }

        public void SetBleed(float progress, Vector2 position, float facingDirection)
        {
            Hide(criticalRays);
            BleedVfxSettings profile = settings.bleed;
            SetBurst(profile.burst, progress, position);

            for (int index = 0; index < statusParticles.Length; index++)
            {
                float delayed = Mathf.Clamp01(
                    progress * profile.spawnSpeed - index * profile.spawnDelay);
                float spread = (index - (statusParticles.Length - 1) * 0.5f) *
                    profile.spread;
                float direction = facingDirection < 0f ? -1f : 1f;
                Vector2 particlePosition = position + new Vector2(
                    spread + direction * Mathf.Lerp(
                        0f,
                        profile.forwardTravel + index * profile.forwardTravelPerParticle,
                        delayed),
                    Mathf.Lerp(
                        profile.startHeight + index % 3 * profile.heightVariation,
                        profile.endHeight - index * profile.fallPerParticle,
                        EaseIn(delayed)));
                RectTransform particle = statusParticles[index].rectTransform;
                particle.anchoredPosition = particlePosition;
                particle.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    direction * (profile.startRotation + index * profile.rotationPerParticle));
                particle.sizeDelta = new Vector2(
                    profile.baseWidth + index % 3 * profile.widthVariation,
                    Mathf.Lerp(profile.startLength, profile.endLength, delayed));
                SetColor(
                    statusParticles[index],
                    index % 3 == 0 ? profile.accentColor : profile.burst.glowColor,
                    Mathf.Sin(delayed * Mathf.PI) * profile.alpha);
            }
        }

        public void SetPoison(float progress, Vector2 position)
        {
            Hide(criticalRays);
            PoisonVfxSettings profile = settings.poison;
            SetBurst(profile.burst, progress, position);

            for (int index = 0; index < statusParticles.Length; index++)
            {
                float delayed = Mathf.Clamp01(
                    progress * profile.spawnSpeed - index * profile.spawnDelay);
                float angle = index * profile.angleStep +
                    delayed * Mathf.PI * profile.rotationTurns;
                float radius = profile.startRadius + index * profile.radiusPerParticle +
                    delayed * profile.radialTravel;
                Vector2 particlePosition = position + new Vector2(
                    Mathf.Sin(angle) * radius,
                    Mathf.Lerp(
                        profile.startHeight,
                        profile.endHeight + index * profile.heightPerParticle,
                        EaseOut(delayed)) + Mathf.Cos(angle) * profile.waveHeight);
                float size = Mathf.Lerp(
                    profile.baseSize + index % 4 * profile.sizeVariation,
                    profile.endSize,
                    delayed);
                SetCircle(
                    statusParticles[index],
                    particlePosition,
                    index % 3 == 0
                        ? profile.burst.coreColor
                        : profile.burst.glowColor,
                    Mathf.Sin(delayed * Mathf.PI) * profile.alpha,
                    size);
            }
        }

        public void SetHealing(float progress, Vector2 target)
        {
            HealingVfxSettings profile = settings.healing;
            float pulse = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI);
            SetCircle(
                recoveryGlow,
                target,
                profile.color,
                pulse * profile.glowAlpha,
                Mathf.Lerp(profile.glowStartSize, profile.glowEndSize, EaseOut(progress)));
            SetRisingParticles(progress, target, profile);
            Hide(transferNodes);
        }

        public void SetLifeSteal(float progress, Vector2 source, Vector2 target)
        {
            Hide(recoveryParticles);
            LifeStealVfxSettings profile = settings.lifeSteal;
            float pulse = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI);
            SetCircle(
                recoveryGlow,
                target,
                profile.color,
                pulse * profile.glowAlpha,
                Mathf.Lerp(profile.glowStartSize, profile.glowEndSize, EaseOut(progress)));

            for (int index = 0; index < transferNodes.Length; index++)
            {
                float delayed = Mathf.Clamp01(
                    progress * profile.spawnSpeed - index * profile.spawnDelay);
                float eased = EaseInOut(delayed);
                Vector2 position = Vector2.Lerp(source, target, eased);
                position.y += Mathf.Sin(eased * Mathf.PI) *
                    (profile.arcHeight + index * profile.arcHeightPerNode);
                float visibility = Mathf.Sin(delayed * Mathf.PI);
                SetCircle(
                    transferNodes[index],
                    position,
                    index % 2 == 0 ? profile.color : profile.alternateColor,
                    visibility * profile.alpha,
                    Mathf.Lerp(profile.startSize, profile.endSize, eased));
            }
        }

        public void ClearContact()
        {
            Hide(shieldSegments);
            Hide(criticalRays);
            Hide(statusParticles);
            Hide(bonusGlow);
            Hide(bonusCore);
        }

        public void ClearRecovery()
        {
            Hide(recoveryParticles);
            Hide(transferNodes);
            Hide(recoveryGlow);
        }

        private float SetBurst(
            RadialBurstVfxSettings profile,
            float progress,
            Vector2 position)
        {
            float eased = EaseOut(progress);
            float visibility = 1f - eased;
            SetCircle(
                bonusGlow,
                position,
                profile.glowColor,
                visibility * profile.glowAlpha,
                Mathf.Lerp(profile.glowStartSize, profile.glowEndSize, eased));
            SetCircle(
                bonusCore,
                position,
                profile.coreColor,
                visibility * profile.coreAlpha,
                Mathf.Lerp(profile.coreStartSize, profile.coreEndSize, eased));
            return eased;
        }

        private void SetRisingParticles(
            float progress,
            Vector2 target,
            HealingVfxSettings profile)
        {
            for (int index = 0; index < recoveryParticles.Length; index++)
            {
                float delayed = Mathf.Clamp01(
                    progress * profile.spawnSpeed - index * profile.spawnDelay);
                float visibility = Mathf.Sin(delayed * Mathf.PI);
                float horizontal = Mathf.Sin(index * profile.horizontalPhase) *
                    (profile.horizontalSpread + index * profile.spreadPerParticle);
                Vector2 position = target + new Vector2(
                    horizontal + Mathf.Sin(delayed * Mathf.PI * 2f + index) *
                    profile.waveAmplitude,
                    Mathf.Lerp(profile.startHeight, profile.endHeight, EaseOut(delayed)));
                SetCircle(
                    recoveryParticles[index],
                    position,
                    profile.color,
                    visibility * profile.particleAlpha,
                    profile.particleSize + index % 3 * profile.sizeVariation);
            }
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Image CreateCircle(Transform parent, string name, Color color)
        {
            Image image = CreateImage(parent, name, color);
            image.sprite = RuntimeSpriteCatalog.Circle;
            return image;
        }

        private static void SetCircle(Image image, Vector2 position, Color color, float alpha, float size)
        {
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            image.rectTransform.localScale = Vector3.one;
            SetColor(image, color, alpha);
        }

        private static void SetColor(Image image, Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            image.color = color;
            image.gameObject.SetActive(color.a > 0.001f);
        }

        private static void Hide(Image image)
        {
            image.color = Color.clear;
            image.gameObject.SetActive(false);
        }

        private static void Hide(Image[] images)
        {
            foreach (Image image in images)
            {
                Hide(image);
            }
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static float EaseOut(float value)
        {
            float inverse = 1f - Mathf.Clamp01(value);
            return 1f - inverse * inverse;
        }

        private static float EaseIn(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value;
        }

        private static float EaseInOut(float value)
        {
            value = Mathf.Clamp01(value);
            return value < 0.5f
                ? 2f * value * value
                : 1f - Mathf.Pow(-2f * value + 2f, 2f) * 0.5f;
        }
    }
}
