using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatVfxTests
    {
        [Test]
        public void Catalog_SelectsDistinctBladeArcaneAndCounterProfiles()
        {
            CombatBeat swordBeat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.HeavyAttack).Sequence.Beats[0];
            CombatBeat mageFinisher = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                CombatPreviewScenario.FiveHitCombo).Sequence.Beats.Last();
            CombatBeat counterBeat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Counter).Sequence.Beats[0];

            CombatVfxProfile blade = CombatVfxCatalog.Resolve(
                swordBeat,
                SwordMotionCatalog.Resolve(swordBeat));
            CombatVfxProfile arcane = CombatVfxCatalog.Resolve(
                mageFinisher,
                DarkMageMotionCatalog.Resolve(mageFinisher));
            CombatVfxProfile counter = CombatVfxCatalog.Resolve(
                counterBeat,
                SwordMotionCatalog.Resolve(counterBeat));

            Assert.That(blade.Style, Is.EqualTo(CombatVfxStyle.Blade));
            Assert.That(arcane.Style, Is.EqualTo(CombatVfxStyle.Arcane));
            Assert.That(counter.Style, Is.EqualTo(CombatVfxStyle.Blade));
            Assert.That(counter.CounterImpact, Is.True);
            Assert.That(arcane.ParticleCount, Is.GreaterThan(blade.ParticleCount));
            Assert.That(counter.ParticleCount, Is.EqualTo(10));
        }

        [Test]
        public void Director_CreatesFixedPoolAndReusesItAcrossEffects()
        {
            var root = new GameObject("VFX Test Root", typeof(RectTransform));
            var director = new CombatVfxDirector(root.GetComponent<RectTransform>());
            CombatBeat beat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.LightAttack).Sequence.Beats[0];
            CombatVfxProfile profile = CombatVfxCatalog.Resolve(beat, SwordMotionCatalog.Resolve(beat));

            director.SetAnticipation(profile, 0.5f, new Vector2(10f, 20f));
            director.SetStrike(profile, 0.7f, Vector2.zero, new Vector2(100f, 30f), 1f);
            director.BeginImpact(profile, new Vector2(100f, 30f), 1f);
            director.SetImpact(0.5f);

            Assert.That(director.PoolSize, Is.EqualTo(16));
            Assert.That(root.transform.Find("Combat VFX Layer"), Is.Not.Null);
            Assert.That(Resources.FindObjectsOfTypeAll<GameObject>()
                .Count(item => item.name.StartsWith("VFX Spark ")), Is.GreaterThanOrEqualTo(16));

            director.ClearImpact();
            Object.DestroyImmediate(root);
        }

        [Test]
        public void CardEffectDirector_CreatesAndReusesFixedVisualPools()
        {
            var root = new GameObject("Card Effect VFX Test Root", typeof(RectTransform));
            var director = new CombatEffectVfxDirector(root.GetComponent<RectTransform>());

            director.SetShield(0.6f, new Vector2(100f, 120f), false);
            director.SetShield(0.5f, new Vector2(100f, 120f), true);
            director.SetBonusDamage(0.4f, new Vector2(100f, 120f));
            director.SetCritical(0.4f, new Vector2(100f, 120f), 1f);
            director.SetBleed(0.4f, new Vector2(100f, 120f), 1f);
            director.SetPoison(0.4f, new Vector2(100f, 120f));
            director.SetHealing(0.5f, new Vector2(50f, 100f));
            director.SetLifeSteal(0.5f, new Vector2(-100f, 100f), new Vector2(100f, 100f));

            Assert.That(director.ShieldSegmentPoolSize, Is.EqualTo(6));
            Assert.That(director.CriticalRayPoolSize, Is.EqualTo(8));
            Assert.That(director.StatusParticlePoolSize, Is.EqualTo(10));
            Assert.That(director.RecoveryParticlePoolSize, Is.EqualTo(8));
            Assert.That(director.TransferNodePoolSize, Is.EqualTo(8));
            Assert.That(root.transform.Find("Card Effect VFX Layer"), Is.Not.Null);

            director.Reset();
            Object.DestroyImmediate(root);
        }

        [Test]
        public void CardEffectDirector_LoadsInspectorSettingsAndSupportsCustomProfiles()
        {
            CombatEffectVfxSettingsAsset shipped =
                Resources.Load<CombatEffectVfxSettingsAsset>(
                    CombatEffectVfxSettingsCatalog.ResourcePath);

            Assert.That(shipped, Is.Not.Null);
            Assert.That(shipped.pools.shieldSegments, Is.EqualTo(6));
            Assert.That(shipped.critical.rayEndRadius, Is.EqualTo(190f));
            Assert.That(shipped.timing.recoveryDuration, Is.EqualTo(0.48f));

            CombatEffectVfxSettingsAsset custom =
                ScriptableObject.CreateInstance<CombatEffectVfxSettingsAsset>();
            custom.pools.shieldSegments = 3;
            custom.pools.criticalRays = 4;
            custom.pools.statusParticles = 5;
            custom.pools.recoveryParticles = 6;
            custom.pools.lifeStealNodes = 7;
            custom.timing.recoveryDuration = 0.75f;
            custom.timing.statusDuration = 0.9f;
            custom.timing.previewRecoveryShare = 0.6f;

            var root = new GameObject("Custom Effect VFX Test Root", typeof(RectTransform));
            var director = new CombatEffectVfxDirector(
                root.GetComponent<RectTransform>(),
                custom);

            Assert.That(director.ShieldSegmentPoolSize, Is.EqualTo(3));
            Assert.That(director.CriticalRayPoolSize, Is.EqualTo(4));
            Assert.That(director.StatusParticlePoolSize, Is.EqualTo(5));
            Assert.That(director.RecoveryParticlePoolSize, Is.EqualTo(6));
            Assert.That(director.TransferNodePoolSize, Is.EqualTo(7));
            Assert.That(director.RecoveryDuration, Is.EqualTo(0.75f));
            Assert.That(director.StatusDuration, Is.EqualTo(0.9f));
            Assert.That(director.PreviewRecoveryShare, Is.EqualTo(0.6f));

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(custom);
        }

        [Test]
        public void CardEffectDirector_UsesDistinctCriticalBleedAndPoisonVisuals()
        {
            var root = new GameObject("Weapon Effect VFX Test Root", typeof(RectTransform));
            var director = new CombatEffectVfxDirector(root.GetComponent<RectTransform>());
            Transform layer = root.transform.Find("Card Effect VFX Layer");
            Transform criticalRay = layer.Find("Critical Ray 1");
            Transform statusParticle = layer.Find("Status Particle 2");

            director.SetCritical(0.35f, Vector2.zero, 1f);

            Assert.That(criticalRay.gameObject.activeSelf, Is.True);
            Assert.That(statusParticle.gameObject.activeSelf, Is.False);

            director.SetBleed(0.5f, Vector2.zero, 1f);
            Color bleedColor = statusParticle.GetComponent<Image>().color;

            Assert.That(criticalRay.gameObject.activeSelf, Is.False);
            Assert.That(statusParticle.gameObject.activeSelf, Is.True);
            Assert.That(bleedColor.r, Is.GreaterThan(bleedColor.g));

            director.SetPoison(0.5f, Vector2.zero);
            Color poisonColor = statusParticle.GetComponent<Image>().color;

            Assert.That(statusParticle.gameObject.activeSelf, Is.True);
            Assert.That(poisonColor.g, Is.GreaterThan(poisonColor.r));

            director.ClearContact();
            Assert.That(statusParticle.gameObject.activeSelf, Is.False);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void EffectPlayback_RoutesResolvedCuesThroughSharedVisualMapping()
        {
            CombatBeat criticalBeat = CombatPreviewScenarioFactory.Create(
                    CharacterId.Rain,
                    CombatPreviewScenario.Critical)
                .Sequence.Beats
                .First(beat => beat.Choreography.HasEffect(CombatEffectCueType.Critical));
            Assert.That(
                CombatEffectVfxPlayback.SelectImpactEffect(criticalBeat.Choreography),
                Is.EqualTo(CombatEffectCueType.Critical));

            var root = new GameObject("Effect Playback Test Root", typeof(RectTransform));
            var director = new CombatEffectVfxDirector(root.GetComponent<RectTransform>());
            Transform layer = root.transform.Find("Card Effect VFX Layer");

            CombatEffectVfxPlayback.SetImpactEffect(
                director,
                CombatEffectCueType.Critical,
                0.35f,
                Vector2.zero,
                1f);
            Assert.That(layer.Find("Critical Ray 1").gameObject.activeSelf, Is.True);

            CombatEffectVfxPlayback.SetStatusEffect(
                director,
                StatusEffectType.Poison,
                0.5f,
                Vector2.zero,
                1f);
            Assert.That(layer.Find("Status Particle 2").gameObject.activeSelf, Is.True);

            CombatEffectVfxPlayback.SetRecoveryEffect(
                director,
                CombatEffectCueType.LifeSteal,
                0.5f,
                new Vector2(-100f, 100f),
                new Vector2(100f, 100f));
            Assert.That(layer.Find("Life Steal Node 1").gameObject.activeSelf, Is.True);

            Object.DestroyImmediate(root);
        }
    }
}
