using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatPreviewScenarioFactoryTests
    {
        [Test]
        public void RainTripleCut_UsesTheRealCardInTheResolvedCombatBeat()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.RainTripleCut);

            CombatBeat beat = preview.Sequence.Beats.Single();

            Assert.That(
                beat.Choreography.CardDefinitionId,
                Is.EqualTo("rain.light.triple-cut"));
            Assert.That(beat.Choreography.Attacker, Is.EqualTo(PlayerId.PlayerOne));
            Assert.That(beat.Choreography.Outcome, Is.EqualTo(CombatOutcome.Hit));
        }

        [Test]
        public void Create_SingleAttackUsesOneStandardBeatFromRealResolution()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.HeavyAttack);

            Assert.That(preview.Sequence.Beats.Count, Is.EqualTo(1));
            Assert.That(preview.Sequence.Beats[0].Choreography.AttackType, Is.EqualTo(AttackType.Heavy));
            Assert.That(preview.Sequence.Beats[0].Choreography.Outcome, Is.EqualTo(CombatOutcome.Hit));
            Assert.That(preview.Sequence.Beats[0].Variant, Is.EqualTo(AnimationVariant.Standard));
        }

        [Test]
        public void Create_CounterUsesDomainCounterOutcome()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Counter);

            Assert.That(preview.Sequence.Beats.Count, Is.EqualTo(1));
            Assert.That(preview.Sequence.Beats[0].Choreography.Outcome, Is.EqualTo(CombatOutcome.Counter));
            Assert.That(preview.Sequence.Beats[0].Variant, Is.EqualTo(AnimationVariant.CounterReversal));
        }

        [Test]
        public void Create_CounterChainKeepsReversalAndCompleteSecondPlayerQueue()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.CounterChain);

            Assert.That(preview.Sequence.Beats, Has.Count.EqualTo(6));
            Assert.That(preview.Sequence.Beats[0].Choreography.Outcome,
                Is.EqualTo(CombatOutcome.Counter));
            Assert.That(preview.Sequence.Beats[0].Choreography.Attacker,
                Is.EqualTo(PlayerId.PlayerOne));
            Assert.That(preview.Sequence.Beats.Skip(1).All(beat =>
                beat.Choreography.Attacker == PlayerId.PlayerTwo), Is.True);
            Assert.That(preview.Sequence.Beats[1].ComboIndex, Is.EqualTo(1));
            Assert.That(preview.Sequence.Beats[5].ComboIndex, Is.EqualTo(5));
            Assert.That(preview.Sequence.Beats[5].Variant,
                Is.EqualTo(AnimationVariant.ComboFinisher));
            AttackRevealed counteredAttack = preview.Sequence.Beats[0].Step.Events
                .OfType<AttackRevealed>()
                .Single();
            AttackRevealed reversedAttack = preview.Sequence.Beats[1].Step.Events
                .OfType<AttackRevealed>()
                .Single();
            DefenseRevealed reversedDefense = preview.Sequence.Beats[1].Step.Events
                .OfType<DefenseRevealed>()
                .Single();
            Assert.That(counteredAttack.Position, Is.EqualTo(1));
            Assert.That(reversedAttack.Position, Is.EqualTo(1));
            Assert.That(reversedDefense.Position, Is.EqualTo(1));
        }

        [Test]
        public void Create_GreatswordPreviewUsesHeavyAttackAndSeparateWeaponVisual()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Greatsword);

            Assert.That(preview.Sequence.Beats[0].Choreography.AttackType, Is.EqualTo(AttackType.Heavy));
            Assert.That(preview.PlayerOneWeapon.WeaponClassId, Is.EqualTo(WeaponClassIds.Greatsword));
            Assert.That(preview.PlayerTwoWeapon.WeaponClassId, Is.EqualTo(WeaponClassIds.OneHandedSword));
        }

        [Test]
        public void Create_ComboKeepsCompleteFiveHitSequence()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                CombatPreviewScenario.FiveHitCombo);

            Assert.That(preview.AttackerCharacterId, Is.EqualTo(CharacterId.Lasswell));
            Assert.That(preview.DefenderCharacterId, Is.EqualTo(CharacterId.Rain));
            Assert.That(preview.Sequence.Beats.Count, Is.EqualTo(BattleRules.SlotsPerQueue));
            Assert.That(preview.Sequence.Beats[4].Variant, Is.EqualTo(AnimationVariant.ComboFinisher));
        }

        [TestCase((int)CombatPreviewScenario.BonusDamage, (int)CombatEffectCueType.BonusDamage, 100)]
        [TestCase((int)CombatPreviewScenario.Healing, (int)CombatEffectCueType.Healing, 80)]
        [TestCase((int)CombatPreviewScenario.LifeSteal, (int)CombatEffectCueType.LifeSteal, 80)]
        [TestCase((int)CombatPreviewScenario.Shield, (int)CombatEffectCueType.Shield, 100)]
        public void Create_CardEffectScenarioUsesRealResolutionEvents(
            int scenarioValue,
            int expectedEffectValue,
            int expectedPlayerHealth)
        {
            var scenario = (CombatPreviewScenario)scenarioValue;
            var expectedEffect = (CombatEffectCueType)expectedEffectValue;
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                scenario);

            Assert.That(preview.Sequence.Beats.Count, Is.EqualTo(1));
            Assert.That(preview.Sequence.Beats[0].Choreography.HasEffect(expectedEffect), Is.True);
            Assert.That(preview.InitialPlayerOneHealth, Is.EqualTo(expectedPlayerHealth));
            Assert.That(
                preview.Sequence.Beats[0].Choreography.Outcome,
                Is.EqualTo(scenario == CombatPreviewScenario.Shield
                    ? CombatOutcome.Blocked
                    : CombatOutcome.Hit));
        }

        [TestCase((int)CombatPreviewScenario.Critical, (int)CombatEffectCueType.Critical)]
        [TestCase((int)CombatPreviewScenario.Bleed, (int)CombatEffectCueType.Bleed)]
        [TestCase((int)CombatPreviewScenario.Poison, (int)CombatEffectCueType.Poison)]
        [TestCase((int)CombatPreviewScenario.LifeDrain, (int)CombatEffectCueType.LifeSteal)]
        public void Create_WeaponBuildScenarioUsesRealWeaponProfileAndEvents(
            int scenarioValue,
            int expectedEffectValue)
        {
            var scenario = (CombatPreviewScenario)scenarioValue;
            var expectedEffect = (CombatEffectCueType)expectedEffectValue;
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                scenario);

            Assert.That(
                preview.Sequence.Beats.Any(beat => beat.Choreography.HasEffect(expectedEffect)),
                Is.True);
            Assert.That(
                preview.Sequence.Beats.Count,
                Is.EqualTo(scenario == CombatPreviewScenario.LifeDrain
                    ? 1
                    : BattleRules.SlotsPerQueue));
            Assert.That(
                preview.InitialPlayerOneHealth,
                Is.EqualTo(scenario == CombatPreviewScenario.LifeDrain ? 80 : 100));
        }

        [TestCase((int)CombatPreviewScenario.Bleed, (int)StatusEffectType.Bleed, 0)]
        [TestCase((int)CombatPreviewScenario.Poison, (int)StatusEffectType.Poison, 9)]
        public void Create_StatusBuildPreviewIncludesResolvedRoundEndTick(
            int scenarioValue,
            int statusValue,
            int expectedRemainingStacks)
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                (CombatPreviewScenario)scenarioValue);
            StatusEffectTriggered trigger = preview.Sequence.Beats
                .SelectMany(beat => beat.Step.Events)
                .OfType<StatusEffectTriggered>()
                .Single(item => item.StatusType == (StatusEffectType)statusValue);

            Assert.That(trigger.Damage, Is.EqualTo(10));
            Assert.That(trigger.RemainingStacks, Is.EqualTo(expectedRemainingStacks));
        }

        [Test]
        public void Create_CriticalPreviewTriggersOnDeterministicThirdHitOnly()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                CombatPreviewScenario.Critical);

            Assert.That(preview.Sequence.Beats[0].Choreography.HasEffect(CombatEffectCueType.Critical), Is.False);
            Assert.That(preview.Sequence.Beats[1].Choreography.HasEffect(CombatEffectCueType.Critical), Is.False);
            Assert.That(preview.Sequence.Beats[2].Choreography.HasEffect(CombatEffectCueType.Critical), Is.True);
            Assert.That(preview.Sequence.Beats[3].Choreography.HasEffect(CombatEffectCueType.Critical), Is.False);
            Assert.That(preview.Sequence.Beats[4].Choreography.HasEffect(CombatEffectCueType.Critical), Is.False);
        }

        [Test]
        public void Create_BossTransformationUsesEmptyCombatSequenceAndPhaseCue()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.BossTransformation);

            Assert.That(preview.Sequence.Beats, Is.Empty);
            Assert.That(preview.DefenderCharacterId, Is.EqualTo(CharacterId.Sol));
            Assert.That(preview.PhaseTransition, Is.Not.Null);
            Assert.That(
                preview.PhaseTransition.PhaseName,
                Is.EqualTo("Entfesselte Finsternis"));
        }

        [Test]
        public void Create_BossComboUsesFiveEnemyBeatsAndPersistentPhasePresentation()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.BossCombo);

            Assert.That(preview.Sequence.Beats.Count, Is.EqualTo(BattleRules.SlotsPerQueue));
            foreach (CombatBeat beat in preview.Sequence.Beats)
            {
                Assert.That(beat.Choreography.Attacker, Is.EqualTo(PlayerId.PlayerTwo));
            }

            Assert.That(preview.PhaseTransition, Is.Null);
            Assert.That(preview.EnemyPhase, Is.Not.Null);
        }
    }
}
