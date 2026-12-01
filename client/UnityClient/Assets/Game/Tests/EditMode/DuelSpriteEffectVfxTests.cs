using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests.EditMode
{
    public sealed class DuelSpriteEffectVfxTests
    {
        [TestCase(
            (int)CombatPreviewScenario.BonusDamage,
            (int)CombatEffectCueType.BonusDamage,
            "Duel Effect Burst Glow")]
        [TestCase(
            (int)CombatPreviewScenario.Healing,
            (int)CombatEffectCueType.Healing,
            "Duel Recovery Aura")]
        [TestCase(
            (int)CombatPreviewScenario.LifeSteal,
            (int)CombatEffectCueType.LifeSteal,
            "Duel Life Steal Node 1")]
        [TestCase(
            (int)CombatPreviewScenario.Shield,
            (int)CombatEffectCueType.Shield,
            "Duel Shield Segment 1")]
        [TestCase(
            (int)CombatPreviewScenario.Critical,
            (int)CombatEffectCueType.Critical,
            "Duel Critical Ray 1")]
        [TestCase(
            (int)CombatPreviewScenario.Bleed,
            (int)CombatEffectCueType.Bleed,
            "Duel Status Particle 1")]
        [TestCase(
            (int)CombatPreviewScenario.Poison,
            (int)CombatEffectCueType.Poison,
            "Duel Status Particle 1")]
        public void ResolvedEffectCue_ActivatesMatchingWorldSpaceVisual(
            int scenarioValue,
            int effectValue,
            string expectedRendererName)
        {
            var scenario = (CombatPreviewScenario)scenarioValue;
            var effect = (CombatEffectCueType)effectValue;
            var host = new GameObject("Duel Effect VFX Test");
            try
            {
                var playerOne = new DuelSpriteActor(
                    host.transform,
                    "Player One",
                    CharacterId.Rain,
                    false,
                    Color.cyan,
                    Vector3.zero);
                var playerTwo = new DuelSpriteActor(
                    host.transform,
                    "Player Two",
                    CharacterId.Lasswell,
                    true,
                    Color.magenta,
                    Vector3.zero);
                var frameFactory = new DuelStickSpriteFactory();
                playerOne.Apply(
                    2f,
                    frameFactory.CreateFrame(
                        CharacterId.Rain,
                        Color.cyan,
                        DuelSpritePoseId.Guard));
                playerTwo.Apply(
                    -2f,
                    frameFactory.CreateFrame(
                        CharacterId.Lasswell,
                        Color.magenta,
                        DuelSpritePoseId.Guard));

                CombatPreview preview = CombatPreviewScenarioFactory.Create(
                    CharacterId.Rain,
                    scenario);
                DuelV2Cue cue = new DuelV2TimelineCompiler()
                    .Compile(preview.Sequence)
                    .Cues.First(item =>
                        item.Kind == DuelV2MotionKind.Exchange &&
                        item.SourceBeat.Choreography.HasEffect(effect));
                DuelV2Contact contact = cue.Contacts.First(item => item.ResolvesRuleOutcome);
                float sampleProgress = effect == CombatEffectCueType.Shield
                    ? Mathf.Max(0f, contact.NormalizedTime - 0.08f)
                    : Mathf.Lerp(contact.NormalizedTime, 1f, 0.24f);
                var vfx = new DuelSpriteEffectVfx(host.transform);

                vfx.Apply(cue, sampleProgress, playerOne, playerTwo);

                SpriteRenderer expected = host
                    .GetComponentsInChildren<SpriteRenderer>(true)
                    .Single(item => item.name == expectedRendererName);
                Assert.That(expected.gameObject.activeSelf, Is.True);
                Assert.That(expected.color.a, Is.GreaterThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void TimelineAwareApply_KeepsHealingVisibleInFollowingCue()
        {
            var host = new GameObject("Duel Healing Tail Test");
            try
            {
                var playerOne = new DuelSpriteActor(
                    host.transform,
                    "Player One",
                    CharacterId.Rain,
                    false,
                    Color.cyan,
                    Vector3.zero);
                var playerTwo = new DuelSpriteActor(
                    host.transform,
                    "Player Two",
                    CharacterId.Lasswell,
                    true,
                    Color.magenta,
                    Vector3.zero);
                var frameFactory = new DuelStickSpriteFactory();
                playerOne.Apply(
                    2f,
                    frameFactory.CreateFrame(
                        CharacterId.Rain,
                        Color.cyan,
                        DuelSpritePoseId.Guard));
                playerTwo.Apply(
                    -2f,
                    frameFactory.CreateFrame(
                        CharacterId.Lasswell,
                        Color.magenta,
                        DuelSpritePoseId.Guard));

                CombatPreview preview = CombatPreviewScenarioFactory.Create(
                    CharacterId.Rain,
                    CombatPreviewScenario.Healing);
                DuelV2Timeline timeline = new DuelV2TimelineCompiler()
                    .Compile(preview.Sequence);
                int exchangeIndex = timeline.Cues
                    .Select((item, index) => new { item, index })
                    .Single(entry =>
                        entry.item.Kind == DuelV2MotionKind.Exchange &&
                        entry.item.SourceBeat.Choreography.HasEffect(
                            CombatEffectCueType.Healing))
                    .index;
                DuelV2Cue exchange = timeline.Cues[exchangeIndex];
                Assert.That(exchangeIndex + 1, Is.LessThan(timeline.Cues.Count));
                DuelV2Cue followingCue = timeline.Cues[exchangeIndex + 1];
                float sampleTime = followingCue.StartTime + 0.04f;
                float contactTime = exchange.StartTime + exchange.Duration *
                    exchange.Contacts.Single(item => item.ResolvesRuleOutcome).NormalizedTime;
                Assert.That(sampleTime, Is.GreaterThan(contactTime));
                Assert.That(sampleTime - contactTime, Is.LessThan(0.48f));
                var vfx = new DuelSpriteEffectVfx(host.transform);
                Assert.That(
                    vfx.ResolvePresentationEndTime(timeline.Cues),
                    Is.GreaterThan(timeline.Duration));

                vfx.Apply(
                    timeline.Cues,
                    exchangeIndex + 1,
                    sampleTime,
                    playerOne,
                    playerTwo);

                SpriteRenderer aura = host
                    .GetComponentsInChildren<SpriteRenderer>(true)
                    .Single(item => item.name == "Duel Recovery Aura");
                Assert.That(aura.gameObject.activeSelf, Is.True);
                Assert.That(aura.color.a, Is.GreaterThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
