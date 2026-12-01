using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests.EditMode
{
    public sealed class DuelRootMotionProfileCatalogTests
    {
        [Test]
        public void LightTriple_AdvancesInThreeAuthoredBursts()
        {
            DuelV2Cue cue = Exchange(CombatPreviewScenario.LightAttack);
            var catalog = new DuelRootMotionProfileCatalog();

            float afterFirst = catalog.Sample(cue, cue.Attacker.Value, 0.39f);
            float holdAfterFirst = catalog.Sample(cue, cue.Attacker.Value, 0.44f);
            float afterSecond = catalog.Sample(cue, cue.Attacker.Value, 0.64f);
            float holdAfterSecond = catalog.Sample(cue, cue.Attacker.Value, 0.69f);
            float afterThird = catalog.Sample(cue, cue.Attacker.Value, 0.87f);

            Assert.That(afterFirst, Is.GreaterThan(0.3f));
            Assert.That(holdAfterFirst - afterFirst, Is.LessThan(0.08f));
            Assert.That(afterSecond, Is.GreaterThan(0.6f));
            Assert.That(holdAfterSecond - afterSecond, Is.LessThan(0.08f));
            Assert.That(afterThird, Is.GreaterThan(0.9f));
        }

        [Test]
        public void Counter_LungesBeforeRecoilingAndLeavesNewAttackerForward()
        {
            DuelV2Cue cue = Exchange(CombatPreviewScenario.Counter);
            var catalog = new DuelRootMotionProfileCatalog();

            float oldAttackerLunge = catalog.Sample(cue, cue.Attacker.Value, 0.4f);
            float oldAttackerRecoil = catalog.Sample(cue, cue.Attacker.Value, 0.8f);
            float newAttackerPressure = catalog.Sample(cue, cue.Defender.Value, 0.8f);

            Assert.That(oldAttackerLunge, Is.LessThan(0f));
            Assert.That(oldAttackerRecoil, Is.GreaterThan(0.85f));
            Assert.That(newAttackerPressure, Is.GreaterThan(0.9f));
        }

        [Test]
        public void UnknownMotion_UsesSafeSmoothStepFallback()
        {
            DuelV2Cue source = Exchange(CombatPreviewScenario.LightAttack);
            var unknown = new DuelV2Cue(
                source.Kind,
                "duel.unknown",
                source.StartTime,
                source.Duration,
                source.SourceBeat,
                source.Attacker,
                source.Defender,
                source.PlayerOneEntryPose,
                source.PlayerTwoEntryPose,
                source.PlayerOneExitPose,
                source.PlayerTwoExitPose,
                source.PlayerOneStartX,
                source.PlayerTwoStartX,
                source.PlayerOneEndX,
                source.PlayerTwoEndX,
                source.Contacts);
            var catalog = new DuelRootMotionProfileCatalog();

            float progress = catalog.Sample(unknown, PlayerId.PlayerOne, 0.25f);

            Assert.That(progress, Is.EqualTo(0.15625f).Within(0.0001f));
        }

        private static DuelV2Cue Exchange(CombatPreviewScenario scenario)
        {
            return new DuelV2TimelineCompiler()
                .Compile(CombatPreviewScenarioFactory.Create(
                    CharacterId.Rain,
                    scenario).Sequence)
                .Cues.First(item => item.Kind == DuelV2MotionKind.Exchange);
        }
    }
}
