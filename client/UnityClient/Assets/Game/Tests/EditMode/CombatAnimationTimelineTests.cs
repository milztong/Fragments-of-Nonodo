using System;
using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatAnimationTimelineTests
    {
        private static readonly CombatAnimationTimeline Timeline =
            new CombatAnimationTimeline(
                anticipationDuration: 0.2f,
                strikeDuration: 0.3f,
                hitReactionDuration: 0.4f,
                recoveryDuration: 0.5f,
                hitStopDuration: 0.06f);

        [Test]
        public void ResolveDuration_UsesShortTransitionsInsideACombo()
        {
            var context = new CombatAnimationTimingContext(
                CombatOutcome.Hit,
                continuesFromPrevious: true,
                continuesIntoNext: true);

            Assert.That(
                Timeline.ResolveDuration(CombatAnimationPhase.Engagement, context),
                Is.EqualTo(0.035f));
            Assert.That(
                Timeline.ResolveDuration(CombatAnimationPhase.Settle, context),
                Is.EqualTo(0.035f));
        }

        [Test]
        public void SwingTimeline_AlternatesThreeCutsWithoutPoseSnaps()
        {
            CombatSwingFrame firstEnd = CombatSwingTimeline.Sample(0.333f, 3);
            CombatSwingFrame reverseStart = CombatSwingTimeline.Sample(0.334f, 3);
            CombatSwingFrame reverseEnd = CombatSwingTimeline.Sample(0.666f, 3);
            CombatSwingFrame finalStart = CombatSwingTimeline.Sample(0.667f, 3);

            Assert.That(firstEnd.SwingIndex, Is.Zero);
            Assert.That(reverseStart.SwingIndex, Is.EqualTo(1));
            Assert.That(reverseEnd.SwingIndex, Is.EqualTo(1));
            Assert.That(finalStart.SwingIndex, Is.EqualTo(2));
            Assert.That(reverseStart.PoseProgress,
                Is.EqualTo(firstEnd.PoseProgress).Within(0.01f));
            Assert.That(finalStart.PoseProgress,
                Is.EqualTo(reverseEnd.PoseProgress).Within(0.01f));
        }

        [Test]
        public void SwingTimeline_RejectsEmptyPatterns()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CombatSwingTimeline.Sample(0.5f, 0));
        }

        [Test]
        public void DuelTimeline_GivesEveryCutAMatchingDefenderReaction()
        {
            CombatDuelFrame firstContact = CombatDuelTimeline.Sample(0.24f, 3);
            CombatDuelFrame secondContact = CombatDuelTimeline.Sample(0.57f, 3);
            CombatDuelFrame thirdContact = CombatDuelTimeline.Sample(0.90f, 3);

            Assert.That(firstContact.Swing.SwingIndex, Is.Zero);
            Assert.That(secondContact.Swing.SwingIndex, Is.EqualTo(1));
            Assert.That(thirdContact.Swing.SwingIndex, Is.EqualTo(2));
            Assert.That(firstContact.DefenderReaction, Is.GreaterThan(0f));
            Assert.That(secondContact.DefenderReaction, Is.GreaterThan(0f));
            Assert.That(thirdContact.DefenderReaction, Is.GreaterThan(0f));
            Assert.That(firstContact.ReactionDirection, Is.EqualTo(1f));
            Assert.That(secondContact.ReactionDirection, Is.EqualTo(-1f));
            Assert.That(thirdContact.ReactionDirection, Is.EqualTo(1f));
        }

        [TestCase((int)CombatOutcome.Hit, 0.4f)]
        [TestCase((int)CombatOutcome.Counter, 0.48f)]
        [TestCase((int)CombatOutcome.Blocked, 0.34f)]
        public void ResolveDuration_SelectsReactionForCombatOutcome(
            int outcomeValue,
            float expectedDuration)
        {
            var outcome = (CombatOutcome)outcomeValue;
            var context = new CombatAnimationTimingContext(outcome, false, false);

            float duration = Timeline.ResolveDuration(
                CombatAnimationPhase.Reaction,
                context);

            Assert.That(duration, Is.EqualTo(expectedDuration));
        }

        [Test]
        public void ResolveDuration_GivesCounterExtraContactEmphasis()
        {
            var hit = new CombatAnimationTimingContext(CombatOutcome.Hit, false, false);
            var counter = new CombatAnimationTimingContext(
                CombatOutcome.Counter,
                false,
                false);

            Assert.That(
                Timeline.ResolveDuration(CombatAnimationPhase.Contact, counter),
                Is.GreaterThan(Timeline.ResolveDuration(CombatAnimationPhase.Contact, hit)));
        }

        [Test]
        public void Constructor_RejectsInvalidDurations()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new CombatAnimationTimeline(
                    anticipationDuration: -0.01f,
                    strikeDuration: 0.3f,
                    hitReactionDuration: 0.4f,
                    recoveryDuration: 0.5f,
                    hitStopDuration: 0.06f));
        }

        [Test]
        public void MotionProfile_CanReceiveACustomTimeline()
        {
            var customTimeline = new CombatAnimationTimeline(
                engagementDuration: 0.1f,
                chainedEngagementDuration: 0.02f,
                anticipationDuration: 0.3f,
                strikeDuration: 0.4f,
                hitStopDuration: 0.05f,
                contactDuration: 0.2f,
                counterContactDuration: 0.28f,
                hitReactionDuration: 0.45f,
                counterReactionDuration: 0.5f,
                blockedReactionDuration: 0.35f,
                recoveryDuration: 0.25f,
                settleDuration: 0.08f,
                chainedSettleDuration: 0.01f);

            var motion = new CombatMotionProfile(
                "Test motion",
                CombatMotion.SwordHorizontalSlash,
                customTimeline,
                lungeDistance: 100f,
                stageTravel: 20f,
                impactStrength: 1f);

            Assert.That(motion.Timeline, Is.SameAs(customTimeline));
            Assert.That(motion.AnticipationDuration, Is.EqualTo(0.3f));
            Assert.That(motion.ReactionDuration, Is.EqualTo(0.45f));
        }

        [Test]
        public void ResolveTotalDuration_SumsAllVisiblePhases()
        {
            var context = new CombatAnimationTimingContext(
                CombatOutcome.Hit,
                continuesFromPrevious: false,
                continuesIntoNext: false);

            Assert.That(
                Timeline.ResolveTotalDuration(context),
                Is.EqualTo(1.9f).Within(0.0001f));
        }

        [Test]
        public void DefaultSwordPacing_KeepsReadableWeightAndFastComboFlow()
        {
            CombatMotionLibraryAsset library = Resources.Load<CombatMotionLibraryAsset>(
                CombatMotionLibraryCatalog.ResourcePath);
            CombatBeat lightBeat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.LightAttack).Sequence.Beats[0];
            CombatBeat heavyBeat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.HeavyAttack).Sequence.Beats[0];
            CombatSequence combo = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.FiveHitCombo).Sequence;
            CombatBeat followUpBeat = combo.Beats.First(beat =>
                beat.Variant == AnimationVariant.ComboFollowUp);
            CombatBeat finisherBeat = combo.Beats.Single(beat =>
                beat.Variant == AnimationVariant.ComboFinisher);

            Assert.That(library.TryResolve(
                WeaponAnimationProfileIds.OneHandedSword,
                lightBeat,
                out CombatMotionProfile light), Is.True);
            Assert.That(library.TryResolve(
                WeaponAnimationProfileIds.OneHandedSword,
                heavyBeat,
                out CombatMotionProfile heavy), Is.True);
            Assert.That(library.TryResolve(
                WeaponAnimationProfileIds.OneHandedSword,
                followUpBeat,
                out CombatMotionProfile followUp), Is.True);
            Assert.That(library.TryResolve(
                WeaponAnimationProfileIds.OneHandedSword,
                finisherBeat,
                out CombatMotionProfile finisher), Is.True);

            float lightDuration = light.Timeline.ResolveTotalDuration(
                CombatAnimationTimingContext.From(lightBeat));
            float heavyDuration = heavy.Timeline.ResolveTotalDuration(
                CombatAnimationTimingContext.From(heavyBeat));
            float followUpDuration = followUp.Timeline.ResolveTotalDuration(
                CombatAnimationTimingContext.From(followUpBeat));
            float finisherDuration = finisher.Timeline.ResolveTotalDuration(
                CombatAnimationTimingContext.From(finisherBeat));

            Assert.That(lightDuration, Is.InRange(1.3f, 1.6f));
            Assert.That(heavyDuration, Is.InRange(2f, 2.4f));
            Assert.That(followUpDuration, Is.InRange(0.8f, 1.1f));
            Assert.That(finisherDuration, Is.InRange(1.8f, 2.3f));
            Assert.That(followUpDuration, Is.LessThan(lightDuration));
            Assert.That(heavyDuration, Is.GreaterThan(lightDuration));
            Assert.That(finisherDuration, Is.GreaterThan(followUpDuration));
        }
    }
}
