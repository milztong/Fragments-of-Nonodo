using System;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatVfxStyle
    {
        Blade,
        Arcane
    }

    internal sealed class CombatVfxProfile
    {
        public CombatVfxProfile(
            CombatVfxStyle style,
            Color primaryColor,
            Color secondaryColor,
            int particleCount,
            float scale,
            bool counterImpact)
        {
            Style = style;
            PrimaryColor = primaryColor;
            SecondaryColor = secondaryColor;
            ParticleCount = particleCount;
            Scale = scale;
            CounterImpact = counterImpact;
        }

        public CombatVfxStyle Style { get; }
        public Color PrimaryColor { get; }
        public Color SecondaryColor { get; }
        public int ParticleCount { get; }
        public float Scale { get; }
        public bool CounterImpact { get; }
    }

    /// <summary>
    /// Maps presentation context to an effect profile. It does not inspect or decide rules.
    /// </summary>
    internal static class CombatVfxCatalog
    {
        public static CombatVfxProfile Resolve(CombatBeat beat, CombatMotionProfile motion)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            if (motion == null)
            {
                throw new ArgumentNullException(nameof(motion));
            }

            bool isFinisher = beat.Variant == AnimationVariant.ComboFinisher;
            bool isArcane = motion.UsesProjectile;
            bool isCounter = beat.Choreography.Outcome == CombatOutcome.Counter;
            float scale = Mathf.Clamp(0.8f + motion.ImpactStrength * 0.34f, 1f, 1.45f);
            if (isArcane)
            {
                return new CombatVfxProfile(
                    CombatVfxStyle.Arcane,
                    new Color(0.9f, 0.48f, 1f, 1f),
                    new Color(0.35f, 0.12f, 0.95f, 1f),
                    isCounter ? 10 : isFinisher ? 14 : 9,
                    isCounter ? scale * 1.08f : isFinisher ? scale * 1.2f : scale,
                    isCounter);
            }

            return new CombatVfxProfile(
                CombatVfxStyle.Blade,
                new Color(1f, 0.95f, 0.7f, 1f),
                new Color(1f, 0.5f, 0.16f, 1f),
                isCounter ? 10 : isFinisher ? 14 : 7,
                isCounter ? scale * 1.08f : isFinisher ? scale * 1.2f : scale,
                isCounter);
        }
    }

    /// <summary>
    /// Allocation-free runtime effect player for the combat overlay. All effect objects are
    /// created once and reused for every beat, avoiding garbage collection during combos.
    /// </summary>
    internal sealed class CombatVfxDirector
    {
        private const int SparkPoolSize = 16;
        private const int EchoCount = 3;

        private readonly RectTransform root;
        private readonly Image slashGlow;
        private readonly Image slashCore;
        private readonly Image chargeGlow;
        private readonly Image chargeCore;
        private readonly Image impactGlow;
        private readonly Image impactCore;
        private readonly Image[] projectileEchoes = new Image[EchoCount];
        private readonly Image[] sparks = new Image[SparkPoolSize];

        private CombatVfxProfile impactProfile;
        private Vector2 impactPosition;
        private float impactFacing;

        public CombatVfxDirector(RectTransform parent)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            root = CreateRect(parent, "Combat VFX Layer");
            Stretch(root);
            slashGlow = CreateImage(root, "Blade Arc Glow", Color.clear);
            slashCore = CreateImage(root, "Blade Arc Core", Color.clear);
            chargeGlow = CreateCircle(root, "Spell Charge Glow", Color.clear);
            chargeCore = CreateCircle(root, "Spell Charge Core", Color.clear);
            impactGlow = CreateCircle(root, "Impact Burst Glow", Color.clear);
            impactCore = CreateCircle(root, "Impact Burst Core", Color.clear);

            for (int index = 0; index < projectileEchoes.Length; index++)
            {
                projectileEchoes[index] = CreateCircle(root, "Projectile Echo " + (index + 1), Color.clear);
            }

            for (int index = 0; index < sparks.Length; index++)
            {
                Image spark = CreateImage(root, "VFX Spark " + (index + 1).ToString("00"), Color.clear);
                spark.rectTransform.pivot = new Vector2(0.5f, 0f);
                sparks[index] = spark;
            }

            Reset();
        }

        public int PoolSize => sparks.Length;

        public void Reset()
        {
            Hide(slashGlow);
            Hide(slashCore);
            Hide(chargeGlow);
            Hide(chargeCore);
            Hide(impactGlow);
            Hide(impactCore);
            foreach (Image echo in projectileEchoes)
            {
                Hide(echo);
            }

            foreach (Image spark in sparks)
            {
                Hide(spark);
            }

            impactProfile = null;
        }

        public void SetAnticipation(CombatVfxProfile profile, float progress, Vector2 origin)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            if (profile.Style == CombatVfxStyle.Arcane)
            {
                float pulse = 0.86f + Mathf.Sin(progress * Mathf.PI * 4f) * 0.14f;
                SetCircle(
                    chargeGlow,
                    origin,
                    profile.SecondaryColor,
                    0.18f + progress * 0.28f,
                    (80f + progress * 90f) * profile.Scale * pulse);
                SetCircle(
                    chargeCore,
                    origin,
                    profile.PrimaryColor,
                    0.45f + progress * 0.45f,
                    (22f + progress * 34f) * profile.Scale);
            }
            else
            {
                SetBladeArc(profile, origin, progress * 0.18f, 0f);
            }
        }

        public void SetStrike(
            CombatVfxProfile profile,
            float progress,
            Vector2 start,
            Vector2 end,
            float facing)
        {
            float eased = EaseOut(progress);
            Vector2 position = Vector2.Lerp(start, end, eased);
            if (profile.Style == CombatVfxStyle.Arcane)
            {
                Hide(chargeGlow);
                Hide(chargeCore);
                for (int index = 0; index < projectileEchoes.Length; index++)
                {
                    float delay = (index + 1) * 0.065f;
                    float echoProgress = Mathf.Clamp01(progress - delay);
                    Vector2 echoPosition = Vector2.Lerp(start, end, EaseOut(echoProgress));
                    float alpha = Mathf.Clamp01(progress * 4f) * (0.28f - index * 0.065f);
                    SetCircle(
                        projectileEchoes[index],
                        echoPosition,
                        profile.SecondaryColor,
                        alpha,
                        (62f - index * 12f) * profile.Scale);
                }
            }
            else
            {
                float arcProgress = Mathf.Clamp01(progress * 1.35f);
                SetBladeArc(profile, position, arcProgress, facing);
            }
        }

        public void BeginImpact(CombatVfxProfile profile, Vector2 position, float facing)
        {
            impactProfile = profile ?? throw new ArgumentNullException(nameof(profile));
            impactPosition = position;
            impactFacing = facing;
            SetImpact(0f);
        }

        public void SetImpact(float progress)
        {
            if (impactProfile == null)
            {
                return;
            }

            float eased = EaseOut(progress);
            float fade = 1f - eased;
            float coreSize = Mathf.Lerp(42f, 230f * impactProfile.Scale, eased);
            float glowSize = Mathf.Lerp(76f, 390f * impactProfile.Scale, eased);
            Color primary = impactProfile.CounterImpact
                ? new Color(0.88f, 1f, 1f, 1f)
                : impactProfile.PrimaryColor;
            Color secondary = impactProfile.CounterImpact
                ? new Color(0.3f, 0.88f, 1f, 1f)
                : impactProfile.SecondaryColor;
            SetCircle(impactGlow, impactPosition, secondary, fade * 0.34f, glowSize);
            SetCircle(impactCore, impactPosition, primary, fade * 0.82f, coreSize);

            int count = Mathf.Min(impactProfile.ParticleCount, sparks.Length);
            for (int index = 0; index < sparks.Length; index++)
            {
                if (index >= count)
                {
                    Hide(sparks[index]);
                    continue;
                }

                float angle = (360f / count) * index +
                    (impactProfile.Style == CombatVfxStyle.Arcane ? 17f : 0f);
                angle += impactFacing < 0f ? 12f : -12f;
                float radians = angle * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                float distance = Mathf.Lerp(12f, 135f * impactProfile.Scale, eased);
                RectTransform spark = sparks[index].rectTransform;
                spark.anchoredPosition = impactPosition + direction * distance;
                spark.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
                spark.sizeDelta = new Vector2(
                    Mathf.Lerp(8f, 3f, eased) * impactProfile.Scale,
                    Mathf.Lerp(30f, 92f, eased) * impactProfile.Scale);
                SetColor(sparks[index], index % 2 == 0
                    ? primary
                    : secondary, fade);
            }
        }

        public void ClearImpact()
        {
            Hide(impactGlow);
            Hide(impactCore);
            Hide(slashGlow);
            Hide(slashCore);
            Hide(chargeGlow);
            Hide(chargeCore);
            foreach (Image echo in projectileEchoes)
            {
                Hide(echo);
            }

            foreach (Image spark in sparks)
            {
                Hide(spark);
            }

            impactProfile = null;
        }

        private void SetBladeArc(CombatVfxProfile profile, Vector2 position, float progress, float facing)
        {
            float visibility = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI);
            float angle = Mathf.Lerp(72f, -38f, progress) * (facing == 0f ? 1f : facing);
            SetArc(slashGlow, position, profile.SecondaryColor, visibility * 0.38f,
                new Vector2(34f, 310f) * profile.Scale, angle);
            SetArc(slashCore, position, profile.PrimaryColor, visibility * 0.92f,
                new Vector2(10f, 280f) * profile.Scale, angle);
        }

        private static void SetArc(
            Image image,
            Vector2 position,
            Color color,
            float alpha,
            Vector2 size,
            float rotation)
        {
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            SetColor(image, color, alpha);
        }

        private static void SetCircle(
            Image image,
            Vector2 position,
            Color color,
            float alpha,
            float size)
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
        }

        private static void Hide(Image image)
        {
            Color color = image.color;
            color.a = 0f;
            image.color = color;
        }

        private static Image CreateCircle(Transform parent, string name, Color color)
        {
            Image image = CreateImage(parent, name, color);
            image.sprite = RuntimeSpriteCatalog.Circle;
            return image;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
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
            float inverse = 1f - value;
            return 1f - inverse * inverse;
        }
    }
}
