using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Application;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatSequenceCompilerTests
    {
        [Test]
        public void Compile_MarksContinuousFiveHitChain()
        {
            CombatSequence sequence = ResolveRound(
                AttackType.Light,
                DefenseType.Parry,
                AttackType.Heavy,
                DefenseType.Block);

            Assert.That(sequence.Beats, Has.Count.EqualTo(5));
            Assert.That(sequence.Beats[0].Variant, Is.EqualTo(AnimationVariant.ComboOpener));
            Assert.That(sequence.Beats[1].Variant, Is.EqualTo(AnimationVariant.ComboFollowUp));
            Assert.That(sequence.Beats[4].Variant, Is.EqualTo(AnimationVariant.ComboFinisher));
            Assert.That(sequence.Beats.Select(beat => beat.ComboIndex),
                Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
            Assert.That(sequence.Beats.All(beat => beat.ComboLength == 5), Is.True);
            Assert.That(
                sequence.Beats.All(beat => beat.ComboSignatureId == "combo.five-light-rush"),
                Is.True);
            Assert.That(
                sequence.Beats.Select(beat => beat.PhraseRole),
                Is.EqualTo(new[]
                {
                    CombatPhraseRole.RushOpener,
                    CombatPhraseRole.CrossCut,
                    CombatPhraseRole.Launcher,
                    CombatPhraseRole.AerialFollowUp,
                    CombatPhraseRole.GroundFinisher
                }));
            Assert.That(
                sequence.Beats.Select(beat => beat.NextPhraseRole),
                Is.EqualTo(new[]
                {
                    CombatPhraseRole.CrossCut,
                    CombatPhraseRole.Launcher,
                    CombatPhraseRole.AerialFollowUp,
                    CombatPhraseRole.GroundFinisher,
                    CombatPhraseRole.None
                }));
        }

        [Test]
        public void Compile_StartsNewChainAfterCounterReversal()
        {
            CombatSequence sequence = ResolveRound(
                AttackType.Light,
                DefenseType.Parry,
                AttackType.Heavy,
                DefenseType.Parry);

            Assert.That(sequence.Beats, Has.Count.EqualTo(6));
            Assert.That(sequence.Beats[0].Variant, Is.EqualTo(AnimationVariant.CounterReversal));
            Assert.That(sequence.Beats[0].ComboIndex, Is.Zero);
            Assert.That(sequence.Beats[1].Choreography.Attacker, Is.EqualTo(PlayerId.PlayerTwo));
            Assert.That(sequence.Beats[1].Variant, Is.EqualTo(AnimationVariant.ComboOpener));
            Assert.That(sequence.Beats[5].Variant, Is.EqualTo(AnimationVariant.ComboFinisher));
        }

        [Test]
        public void SwordCatalog_GivesEveryBaseAttackADistinctMotion()
        {
            CombatSequence light = ResolveRound(
                AttackType.Light,
                DefenseType.Parry,
                AttackType.Heavy,
                DefenseType.Block);
            CombatSequence heavy = ResolveRound(
                AttackType.Heavy,
                DefenseType.Parry,
                AttackType.Light,
                DefenseType.Parry);
            CombatSequence classAttack = ResolveRound(
                AttackType.Class,
                DefenseType.Block,
                AttackType.Light,
                DefenseType.Block);

            Assert.That(SwordMotionCatalog.Resolve(light.Beats[0]).Motion,
                Is.EqualTo(CombatMotion.SwordHorizontalSlash));
            Assert.That(SwordMotionCatalog.Resolve(heavy.Beats[0]).Motion,
                Is.EqualTo(CombatMotion.SwordOverheadSlash));
            Assert.That(SwordMotionCatalog.Resolve(classAttack.Beats[0]).Motion,
                Is.EqualTo(CombatMotion.SwordDashThrust));
        }

        [Test]
        public void SwordCatalog_UsesAuthoredFiveLightSignaturePhrases()
        {
            CombatSequence sequence = ResolveRound(
                AttackType.Light,
                DefenseType.Parry,
                AttackType.Heavy,
                DefenseType.Block);

            Assert.That(SwordMotionCatalog.Resolve(sequence.Beats[1]).Motion,
                Is.EqualTo(CombatMotion.SwordReverseSlash));
            Assert.That(SwordMotionCatalog.Resolve(sequence.Beats[2]).Motion,
                Is.EqualTo(CombatMotion.SwordLauncher));
            Assert.That(SwordMotionCatalog.Resolve(sequence.Beats[3]).Motion,
                Is.EqualTo(CombatMotion.SwordAerialCross));
            Assert.That(SwordMotionCatalog.Resolve(sequence.Beats[4]).Motion,
                Is.EqualTo(CombatMotion.SwordGroundFinisher));
            Assert.That(
                SwordMotionCatalog.Resolve(sequence.Beats[4]).PhraseRole,
                Is.EqualTo(CombatPhraseRole.GroundFinisher));
            Assert.That(SwordMotionCatalog.Resolve(sequence.Beats[4]).UsesProjectile, Is.False);
            Assert.That(SwordMotionCatalog.Resolve(sequence.Beats[4]).ImpactStrength,
                Is.GreaterThan(SwordMotionCatalog.Resolve(sequence.Beats[0]).ImpactStrength));
        }

        [Test]
        public void DarkMageCatalog_GivesEveryBaseAttackADistinctProjectile()
        {
            CombatSequence light = ResolveRound(
                AttackType.Light,
                DefenseType.Block,
                AttackType.Light,
                DefenseType.Parry);
            CombatSequence heavy = ResolveRound(
                AttackType.Light,
                DefenseType.Parry,
                AttackType.Heavy,
                DefenseType.Parry);
            CombatSequence classAttack = ResolveRound(
                AttackType.Light,
                DefenseType.Block,
                AttackType.Class,
                DefenseType.Parry);

            Assert.That(DarkMageMotionCatalog.Resolve(light.Beats[1]).Motion,
                Is.EqualTo(CombatMotion.MagicBolt));
            Assert.That(DarkMageMotionCatalog.Resolve(heavy.Beats[1]).Motion,
                Is.EqualTo(CombatMotion.MagicBurst));
            Assert.That(DarkMageMotionCatalog.Resolve(classAttack.Beats[1]).Motion,
                Is.EqualTo(CombatMotion.MagicVoidLance));
            Assert.That(DarkMageMotionCatalog.Resolve(classAttack.Beats[1]).UsesProjectile, Is.True);
        }

        [Test]
        public void DarkMageCatalog_EndsAChainWithEclipseFinisher()
        {
            CombatSequence sequence = ResolveRound(
                AttackType.Light,
                DefenseType.Parry,
                AttackType.Heavy,
                DefenseType.Parry);

            Assert.That(DarkMageMotionCatalog.Resolve(sequence.Beats[2]).Motion,
                Is.EqualTo(CombatMotion.MagicChainPulse));
            Assert.That(DarkMageMotionCatalog.Resolve(sequence.Beats[3]).Motion,
                Is.EqualTo(CombatMotion.MagicShadowLance));
            Assert.That(DarkMageMotionCatalog.Resolve(sequence.Beats[5]).Motion,
                Is.EqualTo(CombatMotion.MagicFinisher));
        }

        private static CombatSequence ResolveRound(
            AttackType playerOneAttack,
            DefenseType playerOneDefense,
            AttackType playerTwoAttack,
            DefenseType playerTwoDefense)
        {
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            const string matchId = "sequence-compiler-test";
            service.CreateMatch(new CreateMatchRequest(
                matchId,
                PrototypeGameContent.Version,
                CharacterId.Rain,
                CreateDeck("p1"),
                CharacterId.Lasswell,
                CreateDeck("p2"),
                PlayerId.PlayerOne));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerOne,
                CreatePlan(playerOneAttack, playerOneDefense));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerTwo,
                CreatePlan(playerTwoAttack, playerTwoDefense));

            return CombatSequenceCompiler.Compile(service.ResolveCurrentRound(matchId).Steps);
        }

        private static CardInstance[] CreateDeck(string prefix)
        {
            return UnityGameContentLoader.LoadPrototype()
                .CreateDeck(PrototypeDeckIds.Standard, prefix)
                .ToArray();
        }

        private static PlayerPlanSubmission CreatePlan(AttackType attack, DefenseType defense)
        {
            return new PlayerPlanSubmission(
                Enumerable.Repeat(AttackSelection.Basic(attack), BattleRules.SlotsPerQueue).ToArray(),
                Enumerable.Repeat(defense, BattleRules.SlotsPerQueue).ToArray());
        }
    }
}
