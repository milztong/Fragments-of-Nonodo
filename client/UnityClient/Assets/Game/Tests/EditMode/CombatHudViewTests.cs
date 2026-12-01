using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatHudViewTests
    {
        [Test]
        public void HitBeat_ShowsHealthOnlyDuringResolvedImpact()
        {
            var root = new GameObject("HUD Test Root", typeof(RectTransform));
            var hud = new CombatHudView(root.transform);
            CombatBeat beat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.HeavyAttack).Sequence.Beats[0];

            hud.Begin(100, 100, 100, CharacterId.Rain, CharacterId.Lasswell);
            Assert.That(hud.HealthVisible, Is.True);
            hud.ShowBeat(beat);

            Assert.That(hud.CurrentExchange, Is.Empty);
            Assert.That(hud.ContextVisible, Is.False);
            Assert.That(hud.HealthVisible, Is.False);
            Assert.That(hud.PlayerTwoHealth, Is.EqualTo(100));

            hud.BeginImpact(CombatOutcome.Hit);
            Assert.That(hud.HealthVisible, Is.True);
            hud.SetImpactProgress(1f);
            hud.CommitBeat();

            Assert.That(hud.PlayerTwoHealth, Is.EqualTo(99));
            Assert.That(hud.HealthVisible, Is.False);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void CounterBeat_DoesNotChangeHealth()
        {
            var root = new GameObject("Counter HUD Test Root", typeof(RectTransform));
            var hud = new CombatHudView(root.transform);
            CombatBeat beat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Counter).Sequence.Beats[0];

            hud.Begin(80, 70, 100, CharacterId.Rain, CharacterId.Lasswell);
            hud.ShowBeat(beat);
            hud.BeginImpact(CombatOutcome.Counter);
            Assert.That(hud.HealthVisible, Is.False);
            hud.SetImpactProgress(1f);
            hud.CommitBeat();

            Assert.That(hud.PlayerOneHealth, Is.EqualTo(80));
            Assert.That(hud.PlayerTwoHealth, Is.EqualTo(70));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void HealingBeat_AnimatesResolvedRestorationAfterDamage()
        {
            var root = new GameObject("Healing HUD Test Root", typeof(RectTransform));
            var hud = new CombatHudView(root.transform);
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Healing);
            CombatBeat beat = preview.Sequence.Beats[0];

            hud.Begin(
                preview.InitialPlayerOneHealth,
                preview.InitialPlayerTwoHealth,
                100,
                CharacterId.Rain,
                CharacterId.Lasswell);
            hud.ShowBeat(beat);
            hud.SetImpactProgress(1f);
            hud.CommitBeat();
            hud.BeginRestoration(beat.Choreography.EffectCues[0]);
            Assert.That(hud.HealthVisible, Is.True);
            hud.SetRestorationProgress(1f);
            hud.CommitRestoration();

            Assert.That(hud.PlayerOneHealth, Is.EqualTo(82));
            Assert.That(hud.PlayerTwoHealth, Is.EqualTo(99));
            Assert.That(hud.HealthVisible, Is.False);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void ComboBeat_KeepsCinematicContextHidden()
        {
            var root = new GameObject("Combo HUD Test Root", typeof(RectTransform));
            var hud = new CombatHudView(root.transform);
            CombatBeat finisher = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                CombatPreviewScenario.FiveHitCombo).Sequence.Beats[4];

            hud.Begin(100, 100, 100, CharacterId.Lasswell, CharacterId.Rain);
            hud.ShowBeat(finisher);

            Assert.That(hud.CurrentCombo, Is.Empty);
            Assert.That(hud.ContextVisible, Is.False);
            Assert.That(hud.HealthVisible, Is.False);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void StatusDamage_UpdatesHealthOnlyDuringItsOwnPresentation()
        {
            var root = new GameObject("Status HUD Test Root", typeof(RectTransform));
            var hud = new CombatHudView(root.transform);
            var trigger = new StatusEffectTriggered(
                PlayerId.PlayerOne,
                PlayerId.PlayerTwo,
                StatusEffectType.Poison,
                4,
                95,
                3);

            hud.Begin(100, 99, 100, CharacterId.Rain, CharacterId.Lasswell);
            hud.BeginStatusDamage(trigger);

            Assert.That(hud.PlayerTwoHealth, Is.EqualTo(99));
            Assert.That(hud.HealthVisible, Is.True);

            hud.SetStatusDamageProgress(1f);
            hud.CommitStatusDamage();

            Assert.That(hud.PlayerTwoHealth, Is.EqualTo(95));
            Assert.That(hud.HealthVisible, Is.False);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void RoundEnd_ShowsOnlySummaryHealth()
        {
            var root = new GameObject("Round End HUD Test Root", typeof(RectTransform));
            var hud = new CombatHudView(root.transform);

            hud.Begin(75, 42, 100, CharacterId.Rain, CharacterId.Lasswell);
            hud.ShowBeat(CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.LightAttack).Sequence.Beats[0]);
            hud.ShowRoundEnd();

            Assert.That(hud.HealthVisible, Is.True);
            Assert.That(hud.ContextVisible, Is.False);
            Assert.That(hud.CurrentExchange, Is.Empty);
            Object.DestroyImmediate(root);
        }
    }
}
