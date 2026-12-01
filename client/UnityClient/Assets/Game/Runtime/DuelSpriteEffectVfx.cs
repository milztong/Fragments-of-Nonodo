using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// World-space effect presentation for the rig-free duel. It consumes only immutable
    /// effect cues from the resolved beat and never derives or changes combat outcomes.
    /// </summary>
    internal sealed class DuelSpriteEffectVfx
    {
        private readonly CombatEffectVfxSettingsAsset settings;
        private readonly SpriteRenderer[] shieldSegments;
        private readonly SpriteRenderer burstGlow;
        private readonly SpriteRenderer burstCore;
        private readonly SpriteRenderer[] criticalRays;
        private readonly SpriteRenderer[] statusParticles;
        private readonly SpriteRenderer recoveryAura;
        private readonly SpriteRenderer[] recoveryParticles;
        private readonly SpriteRenderer[] transferNodes;

        public DuelSpriteEffectVfx(
            Transform parent,
            CombatEffectVfxSettingsAsset settings = null)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            this.settings = settings ?? CombatEffectVfxSettingsCatalog.LoadDefault();
            var root = new GameObject("Duel Sprite Effect VFX").transform;
            root.SetParent(parent, false);

            shieldSegments = CreatePool(
                root,
                "Duel Shield Segment ",
                this.settings.pools.shieldSegments,
                RuntimeSpriteCatalog.TaperedCapsule,
                23);
            burstGlow = CreateSprite(
                root,
                "Duel Effect Burst Glow",
                RuntimeSpriteCatalog.Circle,
                24);
            burstCore = CreateSprite(
                root,
                "Duel Effect Burst Core",
                RuntimeSpriteCatalog.Circle,
                25);
            criticalRays = CreatePool(
                root,
                "Duel Critical Ray ",
                this.settings.pools.criticalRays,
                RuntimeSpriteCatalog.TaperedCapsule,
                26);
            statusParticles = CreatePool(
                root,
                "Duel Status Particle ",
                this.settings.pools.statusParticles,
                RuntimeSpriteCatalog.Circle,
                24);
            recoveryAura = CreateSprite(
                root,
                "Duel Recovery Aura",
                RuntimeSpriteCatalog.Circle,
                21);
            recoveryParticles = CreatePool(
                root,
                "Duel Recovery Particle ",
                this.settings.pools.recoveryParticles,
                RuntimeSpriteCatalog.Circle,
                24);
            transferNodes = CreatePool(
                root,
                "Duel Life Steal Node ",
                this.settings.pools.lifeStealNodes,
                RuntimeSpriteCatalog.Circle,
                25);
            Reset();
        }

        public void Apply(
            DuelV2Cue cue,
            float progress,
            DuelSpriteActor playerOne,
            DuelSpriteActor playerTwo)
        {
            Reset();
            if (cue == null || cue.Kind != DuelV2MotionKind.Exchange ||
                cue.SourceBeat == null || playerOne == null || playerTwo == null)
            {
                return;
            }

            IReadOnlyList<CombatEffectCue> effects =
                cue.SourceBeat.Choreography.EffectCues;
            if (effects.Count == 0)
            {
                return;
            }

            float contactTime = ResolveRuleContact(cue);
            CombatEffectCue shield = Find(effects, CombatEffectCueType.Shield);
            if (shield != null)
            {
                float formingStart = Mathf.Max(0f, contactTime - 0.3f);
                float forming = Mathf.InverseLerp(formingStart, contactTime, progress);
                float breaking = progress <= contactTime
                    ? 0f
                    : Mathf.InverseLerp(contactTime, 1f, progress);
                if (progress >= formingStart)
                {
                    ApplyShield(
                        forming,
                        breaking,
                        ActorFor(shield.Target, playerOne, playerTwo)
                            .WorldPoint(new Vector2(0f, 1.65f)));
                }
            }

            if (progress < contactTime)
            {
                return;
            }

            float effectProgress = Mathf.InverseLerp(contactTime, 1f, progress);
            RenderAfterContact(
                cue,
                effects,
                effectProgress,
                playerOne,
                playerTwo);
        }

        public void Apply(
            IReadOnlyList<DuelV2Cue> cues,
            int cueIndex,
            float time,
            DuelSpriteActor playerOne,
            DuelSpriteActor playerTwo)
        {
            Reset();
            if (cues == null || cueIndex < 0 || cueIndex >= cues.Count ||
                playerOne == null || playerTwo == null)
            {
                return;
            }

            DuelV2Cue currentCue = cues[cueIndex];
            DuelV2Cue presentationCue = null;
            IReadOnlyList<CombatEffectCue> presentationEffects = null;
            float presentationProgress = 0f;
            float maximumTail = Mathf.Max(
                settings.timing.recoveryDuration,
                settings.timing.statusDuration);

            for (int index = cueIndex; index >= 0; index--)
            {
                DuelV2Cue candidate = cues[index];
                IReadOnlyList<CombatEffectCue> effects = EffectCues(candidate);
                if (effects.Count == 0)
                {
                    continue;
                }

                float contactTime = candidate.StartTime +
                    candidate.Duration * ResolveRuleContact(candidate);
                float elapsed = time - contactTime;
                if (elapsed < 0f)
                {
                    continue;
                }

                float duration = PresentationDuration(effects);
                if (elapsed <= duration)
                {
                    presentationCue = candidate;
                    presentationEffects = effects;
                    presentationProgress = Mathf.Clamp01(elapsed / duration);
                    break;
                }

                if (elapsed > maximumTail)
                {
                    break;
                }
            }

            if (presentationCue != null)
            {
                RenderAfterContact(
                    presentationCue,
                    presentationEffects,
                    presentationProgress,
                    playerOne,
                    playerTwo);
            }

            IReadOnlyList<CombatEffectCue> currentEffects = EffectCues(currentCue);
            CombatEffectCue shield = Find(currentEffects, CombatEffectCueType.Shield);
            if (shield == null)
            {
                return;
            }

            float currentProgress = currentCue.Duration <= 0f
                ? 1f
                : Mathf.Clamp01((time - currentCue.StartTime) / currentCue.Duration);
            float currentContact = ResolveRuleContact(currentCue);
            if (currentProgress >= currentContact)
            {
                return;
            }

            float formingStart = Mathf.Max(0f, currentContact - 0.3f);
            if (currentProgress >= formingStart)
            {
                ApplyShield(
                    Mathf.InverseLerp(formingStart, currentContact, currentProgress),
                    0f,
                    ActorFor(shield.Target, playerOne, playerTwo)
                        .WorldPoint(new Vector2(0f, 1.65f)));
            }
        }

        private void RenderAfterContact(
            DuelV2Cue cue,
            IReadOnlyList<CombatEffectCue> effects,
            float effectProgress,
            DuelSpriteActor playerOne,
            DuelSpriteActor playerTwo)
        {
            CombatEffectCue shield = Find(effects, CombatEffectCueType.Shield);
            if (shield != null)
            {
                ApplyShield(
                    1f,
                    effectProgress,
                    ActorFor(shield.Target, playerOne, playerTwo)
                        .WorldPoint(new Vector2(0f, 1.65f)));
            }

            CombatEffectCue critical = Find(effects, CombatEffectCueType.Critical);
            CombatEffectCue bonus = Find(effects, CombatEffectCueType.BonusDamage);
            CombatEffectCue bleed = Find(effects, CombatEffectCueType.Bleed);
            CombatEffectCue poison = Find(effects, CombatEffectCueType.Poison);
            CombatEffectCue healing = Find(effects, CombatEffectCueType.Healing);
            CombatEffectCue lifeSteal = Find(effects, CombatEffectCueType.LifeSteal);

            CombatEffectCue contactEffect = critical ?? bonus ?? bleed ?? poison;
            if (contactEffect != null)
            {
                Vector3 contactPosition = ActorFor(
                    contactEffect.Target,
                    playerOne,
                    playerTwo).WorldPoint(new Vector2(0f, 1.72f));
                if (critical != null)
                {
                    ApplyCritical(effectProgress, contactPosition, cue);
                }
                else
                {
                    RadialBurstVfxSettings burst = bonus != null
                        ? settings.bonus
                        : bleed != null
                            ? settings.bleed.burst
                            : settings.poison.burst;
                    ApplyBurst(
                        burst,
                        effectProgress,
                        contactPosition,
                        1f + Mathf.Min(0.35f, contactEffect.Amount * 0.04f));
                }
            }

            if (bleed != null)
            {
                ApplyBleed(
                    effectProgress,
                    ActorFor(bleed.Target, playerOne, playerTwo)
                        .WorldPoint(new Vector2(0f, 1.75f)),
                    cue.Attacker == PlayerId.PlayerOne ? -1f : 1f);
            }
            else if (poison != null)
            {
                ApplyPoison(
                    effectProgress,
                    ActorFor(poison.Target, playerOne, playerTwo)
                        .WorldPoint(new Vector2(0f, 1.35f)));
            }

            if (lifeSteal != null)
            {
                DuelSpriteActor targetActor = ActorFor(
                    lifeSteal.Target,
                    playerOne,
                    playerTwo);
                DuelSpriteActor sourceActor = lifeSteal.Source == lifeSteal.Target
                    ? ActorFor(
                        lifeSteal.Target == PlayerId.PlayerOne
                            ? PlayerId.PlayerTwo
                            : PlayerId.PlayerOne,
                        playerOne,
                        playerTwo)
                    : ActorFor(lifeSteal.Source, playerOne, playerTwo);
                ApplyLifeSteal(
                    effectProgress,
                    sourceActor.WorldPoint(new Vector2(0f, 1.55f)),
                    targetActor.WorldPoint(new Vector2(0f, 1.55f)));
            }
            else if (healing != null)
            {
                ApplyHealing(
                    effectProgress,
                    ActorFor(healing.Target, playerOne, playerTwo)
                        .WorldPoint(new Vector2(0f, 1.35f)));
            }
        }

        private float PresentationDuration(IReadOnlyList<CombatEffectCue> effects)
        {
            return Find(effects, CombatEffectCueType.Healing) != null ||
                Find(effects, CombatEffectCueType.LifeSteal) != null
                ? settings.timing.recoveryDuration
                : settings.timing.statusDuration;
        }

        private static IReadOnlyList<CombatEffectCue> EffectCues(DuelV2Cue cue)
        {
            return cue != null && cue.Kind == DuelV2MotionKind.Exchange &&
                cue.SourceBeat != null
                ? cue.SourceBeat.Choreography.EffectCues
                : Array.Empty<CombatEffectCue>();
        }

        public void Reset()
        {
            Hide(shieldSegments);
            Hide(criticalRays);
            Hide(statusParticles);
            Hide(recoveryParticles);
            Hide(transferNodes);
            Hide(burstGlow);
            Hide(burstCore);
            Hide(recoveryAura);
        }

        public float ResolvePresentationEndTime(IReadOnlyList<DuelV2Cue> cues)
        {
            float endTime = 0f;
            if (cues == null)
            {
                return endTime;
            }

            for (int index = 0; index < cues.Count; index++)
            {
                DuelV2Cue cue = cues[index];
                endTime = Mathf.Max(endTime, cue.EndTime);
                IReadOnlyList<CombatEffectCue> effects = EffectCues(cue);
                if (effects.Count == 0)
                {
                    continue;
                }

                float contactTime = cue.StartTime +
                    cue.Duration * ResolveRuleContact(cue);
                endTime = Mathf.Max(
                    endTime,
                    contactTime + PresentationDuration(effects));
            }

            return endTime;
        }

        private void ApplyShield(
            float forming,
            float breaking,
            Vector3 center)
        {
            ShieldVfxSettings profile = settings.shield;
            float easedForming = EaseOut(forming);
            float easedBreaking = EaseOut(breaking);
            float visibility = breaking > 0f
                ? 1f - easedBreaking
                : Mathf.Clamp01(forming * profile.appearSpeed);
            float radius = Mathf.Lerp(
                profile.formingStartRadius,
                breaking > 0f ? profile.brokenRadius : profile.formedRadius,
                breaking > 0f ? easedBreaking : easedForming) / 100f;

            for (int index = 0; index < shieldSegments.Length; index++)
            {
                float angle = index * (360f / shieldSegments.Length) + profile.angleOffset;
                float radians = angle * Mathf.Deg2Rad;
                SpriteRenderer segment = shieldSegments[index];
                segment.transform.position = center + new Vector3(
                    Mathf.Cos(radians) * radius,
                    Mathf.Sin(radians) * radius * profile.verticalScale,
                    -0.1f);
                segment.transform.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    angle + profile.rotationOffset + easedBreaking * profile.breakRotation);
                segment.transform.localScale = new Vector3(
                    Mathf.Lerp(profile.startWidth, profile.endWidth, visibility) / 100f,
                    Mathf.Lerp(
                        profile.height,
                        breaking > 0f ? profile.brokenHeight : profile.height,
                        easedBreaking) / 100f,
                    1f);
                SetColor(segment, profile.color, visibility * profile.alpha);
            }
        }

        private void ApplyCritical(
            float progress,
            Vector3 center,
            DuelV2Cue cue)
        {
            CriticalVfxSettings profile = settings.critical;
            float eased = ApplyBurst(profile.burst, progress, center, 1.18f);
            float visibility = 1f - eased;
            float facing = cue.Attacker == PlayerId.PlayerOne ? -1f : 1f;
            for (int index = 0; index < criticalRays.Length; index++)
            {
                float angle = index * (360f / criticalRays.Length) +
                    (facing < 0f ? profile.mirroredAngleOffset : 0f);
                float radians = angle * Mathf.Deg2Rad;
                float radius = Mathf.Lerp(
                    profile.rayStartRadius,
                    profile.rayEndRadius,
                    eased) / 100f;
                SpriteRenderer ray = criticalRays[index];
                ray.transform.position = center + new Vector3(
                    Mathf.Cos(radians) * radius,
                    Mathf.Sin(radians) * radius,
                    -0.12f);
                ray.transform.localRotation = Quaternion.Euler(0f, 0f, angle + 90f);
                ray.transform.localScale = new Vector3(
                    Mathf.Lerp(profile.rayStartThickness, profile.rayEndThickness, eased) / 100f,
                    Mathf.Lerp(profile.rayStartLength, profile.rayEndLength, eased) / 100f,
                    1f);
                SetColor(
                    ray,
                    index % 2 == 0 ? profile.burst.glowColor : profile.burst.coreColor,
                    visibility * (index % 2 == 0
                        ? profile.primaryAlpha
                        : profile.secondaryAlpha));
            }
        }

        private void ApplyBleed(float progress, Vector3 center, float direction)
        {
            BleedVfxSettings profile = settings.bleed;
            for (int index = 0; index < statusParticles.Length; index++)
            {
                float delayed = Mathf.Clamp01(
                    progress * profile.spawnSpeed - index * profile.spawnDelay);
                float spread = (index - (statusParticles.Length - 1) * 0.5f) *
                    profile.spread / 100f;
                SpriteRenderer particle = statusParticles[index];
                particle.sprite = RuntimeSpriteCatalog.TaperedCapsule;
                particle.transform.position = center + new Vector3(
                    spread + direction * Mathf.Lerp(
                        0f,
                        profile.forwardTravel + index * profile.forwardTravelPerParticle,
                        delayed) / 100f,
                    Mathf.Lerp(
                        profile.startHeight + index % 3 * profile.heightVariation,
                        profile.endHeight - index * profile.fallPerParticle,
                        EaseIn(delayed)) / 100f,
                    -0.12f);
                particle.transform.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    direction * (profile.startRotation + index * profile.rotationPerParticle));
                particle.transform.localScale = new Vector3(
                    (profile.baseWidth + index % 3 * profile.widthVariation) / 100f,
                    Mathf.Lerp(profile.startLength, profile.endLength, delayed) / 100f,
                    1f);
                SetColor(
                    particle,
                    index % 3 == 0 ? profile.accentColor : profile.burst.glowColor,
                    Mathf.Sin(delayed * Mathf.PI) * profile.alpha);
            }
        }

        private void ApplyPoison(float progress, Vector3 center)
        {
            PoisonVfxSettings profile = settings.poison;
            for (int index = 0; index < statusParticles.Length; index++)
            {
                float delayed = Mathf.Clamp01(
                    progress * profile.spawnSpeed - index * profile.spawnDelay);
                float angle = index * profile.angleStep +
                    delayed * Mathf.PI * profile.rotationTurns;
                float radius = (profile.startRadius + index * profile.radiusPerParticle +
                    delayed * profile.radialTravel) / 100f;
                float size = Mathf.Lerp(
                    profile.baseSize + index % 4 * profile.sizeVariation,
                    profile.endSize,
                    delayed) / 100f;
                SpriteRenderer particle = statusParticles[index];
                particle.sprite = RuntimeSpriteCatalog.Circle;
                particle.transform.position = center + new Vector3(
                    Mathf.Sin(angle) * radius,
                    (Mathf.Lerp(
                        profile.startHeight,
                        profile.endHeight + index * profile.heightPerParticle,
                        EaseOut(delayed)) + Mathf.Cos(angle) * profile.waveHeight) / 100f,
                    -0.12f);
                particle.transform.localRotation = Quaternion.identity;
                particle.transform.localScale = Vector3.one * size;
                SetColor(
                    particle,
                    index % 3 == 0
                        ? profile.burst.coreColor
                        : profile.burst.glowColor,
                    Mathf.Sin(delayed * Mathf.PI) * profile.alpha);
            }
        }

        private void ApplyHealing(float progress, Vector3 center)
        {
            HealingVfxSettings profile = settings.healing;
            float pulse = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI);
            SetCircle(
                recoveryAura,
                center,
                profile.color,
                pulse * profile.glowAlpha,
                Mathf.Lerp(profile.glowStartSize, profile.glowEndSize, EaseOut(progress)) / 100f);

            for (int index = 0; index < recoveryParticles.Length; index++)
            {
                float delayed = Mathf.Clamp01(
                    progress * profile.spawnSpeed - index * profile.spawnDelay);
                float horizontal = Mathf.Sin(index * profile.horizontalPhase) *
                    (profile.horizontalSpread + index * profile.spreadPerParticle) / 100f;
                Vector3 position = center + new Vector3(
                    horizontal + Mathf.Sin(delayed * Mathf.PI * 2f + index) *
                        profile.waveAmplitude / 100f,
                    Mathf.Lerp(profile.startHeight, profile.endHeight, EaseOut(delayed)) / 100f,
                    -0.12f);
                SetCircle(
                    recoveryParticles[index],
                    position,
                    profile.color,
                    Mathf.Sin(delayed * Mathf.PI) * profile.particleAlpha,
                    (profile.particleSize + index % 3 * profile.sizeVariation) / 100f);
            }
        }

        private void ApplyLifeSteal(float progress, Vector3 source, Vector3 target)
        {
            LifeStealVfxSettings profile = settings.lifeSteal;
            float pulse = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI);
            SetCircle(
                recoveryAura,
                target,
                profile.color,
                pulse * profile.glowAlpha,
                Mathf.Lerp(profile.glowStartSize, profile.glowEndSize, EaseOut(progress)) / 100f);

            for (int index = 0; index < transferNodes.Length; index++)
            {
                float delayed = Mathf.Clamp01(
                    progress * profile.spawnSpeed - index * profile.spawnDelay);
                float eased = EaseInOut(delayed);
                Vector3 position = Vector3.Lerp(source, target, eased);
                position.y += Mathf.Sin(eased * Mathf.PI) *
                    (profile.arcHeight + index * profile.arcHeightPerNode) / 100f;
                SetCircle(
                    transferNodes[index],
                    position,
                    index % 2 == 0 ? profile.color : profile.alternateColor,
                    Mathf.Sin(delayed * Mathf.PI) * profile.alpha,
                    Mathf.Lerp(profile.startSize, profile.endSize, eased) / 100f);
            }
        }

        private float ApplyBurst(
            RadialBurstVfxSettings profile,
            float progress,
            Vector3 center,
            float scale)
        {
            float eased = EaseOut(progress);
            float visibility = 1f - eased;
            SetCircle(
                burstGlow,
                center,
                profile.glowColor,
                visibility * profile.glowAlpha,
                Mathf.Lerp(profile.glowStartSize, profile.glowEndSize, eased) * scale / 100f);
            SetCircle(
                burstCore,
                center,
                profile.coreColor,
                visibility * profile.coreAlpha,
                Mathf.Lerp(profile.coreStartSize, profile.coreEndSize, eased) * scale / 100f);
            return eased;
        }

        private static float ResolveRuleContact(DuelV2Cue cue)
        {
            float contact = cue.Contacts.Count == 0 ? 0.68f : cue.Contacts[cue.Contacts.Count - 1].NormalizedTime;
            for (int index = 0; index < cue.Contacts.Count; index++)
            {
                if (cue.Contacts[index].ResolvesRuleOutcome)
                {
                    contact = cue.Contacts[index].NormalizedTime;
                }
            }

            return contact;
        }

        private static CombatEffectCue Find(
            IReadOnlyList<CombatEffectCue> effects,
            CombatEffectCueType type)
        {
            for (int index = 0; index < effects.Count; index++)
            {
                if (effects[index].Type == type)
                {
                    return effects[index];
                }
            }

            return null;
        }

        private static DuelSpriteActor ActorFor(
            PlayerId player,
            DuelSpriteActor playerOne,
            DuelSpriteActor playerTwo)
        {
            return player == PlayerId.PlayerOne ? playerOne : playerTwo;
        }

        private static SpriteRenderer[] CreatePool(
            Transform parent,
            string namePrefix,
            int count,
            Sprite sprite,
            int sortingOrder)
        {
            var result = new SpriteRenderer[Mathf.Max(1, count)];
            for (int index = 0; index < result.Length; index++)
            {
                result[index] = CreateSprite(
                    parent,
                    namePrefix + (index + 1),
                    sprite,
                    sortingOrder);
            }

            return result;
        }

        private static SpriteRenderer CreateSprite(
            Transform parent,
            string name,
            Sprite sprite,
            int sortingOrder)
        {
            var item = new GameObject(name, typeof(SpriteRenderer));
            item.transform.SetParent(parent, false);
            SpriteRenderer renderer = item.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.clear;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private static void SetCircle(
            SpriteRenderer renderer,
            Vector3 position,
            Color color,
            float alpha,
            float size)
        {
            renderer.sprite = RuntimeSpriteCatalog.Circle;
            renderer.transform.position = position;
            renderer.transform.localRotation = Quaternion.identity;
            renderer.transform.localScale = Vector3.one * size;
            SetColor(renderer, color, alpha);
        }

        private static void SetColor(SpriteRenderer renderer, Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            renderer.color = color;
            renderer.gameObject.SetActive(color.a > 0.001f);
        }

        private static void Hide(SpriteRenderer renderer)
        {
            renderer.color = Color.clear;
            renderer.gameObject.SetActive(false);
        }

        private static void Hide(SpriteRenderer[] renderers)
        {
            for (int index = 0; index < renderers.Length; index++)
            {
                Hide(renderers[index]);
            }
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
