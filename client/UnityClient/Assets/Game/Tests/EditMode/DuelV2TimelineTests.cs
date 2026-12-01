using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class DuelV2TimelineTests
    {
        [Test]
        public void Compile_CarriesPositionsAndPosesAcrossTheWholeRound()
        {
            CombatSequence source = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.FiveHitCombo).Sequence;

            DuelV2Timeline timeline = new DuelV2TimelineCompiler().Compile(source);

            Assert.That(timeline.Cues.First().Kind, Is.EqualTo(DuelV2MotionKind.Entrance));
            for (int index = 1; index < timeline.Cues.Count; index++)
            {
                DuelV2Cue previous = timeline.Cues[index - 1];
                DuelV2Cue current = timeline.Cues[index];
                Assert.That(current.StartTime, Is.EqualTo(previous.EndTime).Within(0.0001f));
                Assert.That(current.PlayerOneStartX, Is.EqualTo(previous.PlayerOneEndX));
                Assert.That(current.PlayerTwoStartX, Is.EqualTo(previous.PlayerTwoEndX));
                Assert.That(current.PlayerOneEntryPose, Is.EqualTo(previous.PlayerOneExitPose));
                Assert.That(current.PlayerTwoEntryPose, Is.EqualTo(previous.PlayerTwoExitPose));
            }
        }

        [Test]
        public void Compile_LightAttackUsesThreeContactsButOnlyFinalContactResolvesBeat()
        {
            CombatSequence source = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.LightAttack).Sequence;

            DuelV2Cue exchange = new DuelV2TimelineCompiler()
                .Compile(source)
                .Cues.Single(cue => cue.Kind == DuelV2MotionKind.Exchange);

            Assert.That(exchange.MotionId, Does.StartWith("duel.light.triple"));
            Assert.That(exchange.Contacts.Count, Is.EqualTo(3));
            Assert.That(exchange.Contacts.Count(contact => contact.ResolvesRuleOutcome),
                Is.EqualTo(1));
            Assert.That(exchange.Contacts.Last().ResolvesRuleOutcome, Is.True);
        }

        [Test]
        public void Compile_CardBeatSelectsItsThreeClipAnimationRecipe()
        {
            const string cardId = "rain.light.triple-cut";
            GameContentCatalog content = UnityGameContentLoader.LoadPrototype();
            CombatBeat source = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.LightAttack).Sequence.Beats.Single();
            var choreography = new CombatChoreography(
                source.Choreography.Attacker,
                source.Choreography.Defender,
                source.Choreography.AttackType,
                source.Choreography.DefenseType,
                source.Choreography.Outcome,
                source.Choreography.Damage,
                source.Choreography.EffectCues,
                cardId);
            var cardBeat = new CombatBeat(
                source.Step,
                choreography,
                source.Variant,
                source.ComboIndex,
                source.ComboLength);

            DuelV2Cue exchange = new DuelV2TimelineCompiler(
                    cardAnimationRecipes: content.CardAnimationRecipes)
                .Compile(new CombatSequence(new[] { cardBeat }))
                .Cues.Single(cue => cue.Kind == DuelV2MotionKind.Exchange);
            DuelSpriteClip clip = new DefaultDuelSpriteLibrary().Resolve(
                CharacterId.Rain,
                UnityEngine.Color.white,
                exchange,
                PlayerId.PlayerOne);

            Assert.That(exchange.CardAnimationRecipe, Is.Not.Null);
            Assert.That(exchange.CardAnimationRecipe.CardDefinitionId, Is.EqualTo(cardId));
            Assert.That(exchange.CardAnimationRecipe.Clips, Has.Count.EqualTo(3));
            Assert.That(clip.Id, Is.EqualTo("card." + cardId + ".PlayerOne"));
            Assert.That(exchange.Contacts.Select(contact => contact.NormalizedTime),
                Is.EqualTo(new[] { 0.10f, 0.43f, 0.77f }));
            Assert.That(exchange.CardAnimationRecipe.ContactSpacing, Is.EqualTo(1.90f));
            Assert.That(clip.Frames, Has.Count.EqualTo(45));
            Assert.That(clip.Frames[0].Body.name, Is.EqualTo("100000102.3atk.0000"));
            Assert.That(clip.Frames[15].Body.name, Is.EqualTo("100000102.3atk.0000"));
            Assert.That(clip.Frames[30].Body.name, Is.EqualTo("100000102.3atk.0000"));
            Assert.That(clip.Frames.All(frame => !frame.ShowExternalWeapon), Is.True);
            Assert.That(clip.FrameWeights[0], Is.EqualTo(50f));
            Assert.That(clip.FrameWeights.Last(), Is.EqualTo(170f));
        }

        [Test]
        public void SourceFrames_RequireAVisuallyApprovedRecipe()
        {
            GameContentCatalog content = UnityGameContentLoader.LoadPrototype();
            CardAnimationRecipe selectedOnly = content.CardAnimationRecipes.GetRequired(
                "rain.light.forward-slash");
            var catalog = new FfbeCombatSpriteCatalog();

            bool found = catalog.TryResolve(
                selectedOnly,
                PlayerId.PlayerOne,
                out DuelSpriteClip clip);

            Assert.That(selectedOnly.Status, Is.EqualTo(CardAnimationRecipeStatus.SourceSelected));
            Assert.That(found, Is.False);
            Assert.That(clip, Is.Null);
        }

        [Test]
        public void RainVersusLasswell_UsesCharacterSpritesForBothSides()
        {
            GameContentCatalog content = UnityGameContentLoader.LoadPrototype();
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.RainTripleCut);
            DuelV2Cue exchange = new DuelV2TimelineCompiler(
                    cardAnimationRecipes: content.CardAnimationRecipes)
                .Compile(preview.Sequence)
                .Cues.Single(cue => cue.Kind == DuelV2MotionKind.Exchange);
            var library = new DefaultDuelSpriteLibrary();

            DuelSpriteClip rain = library.Resolve(
                CharacterId.Rain,
                UnityEngine.Color.white,
                exchange,
                PlayerId.PlayerOne);
            DuelSpriteClip lasswell = library.Resolve(
                CharacterId.Lasswell,
                UnityEngine.Color.white,
                exchange,
                PlayerId.PlayerTwo);

            Assert.That(rain.Frames[0].Body.name, Does.StartWith("100000102."));
            Assert.That(lasswell.Frames[0].Body.name, Does.StartWith("100000202."));
            Assert.That(rain.Frames.All(frame => !frame.ShowExternalWeapon), Is.True);
            Assert.That(lasswell.Frames.All(frame => !frame.ShowExternalWeapon), Is.True);
            Assert.That(rain.Frames.All(frame => frame.BodyScale == 1f), Is.True);
            Assert.That(lasswell.Frames.All(frame => frame.BodyScale == 1f), Is.True);
            Assert.That(rain.Frames.All(frame => frame.GroundOffset == 0f), Is.True);
            Assert.That(lasswell.Frames.All(frame => frame.GroundOffset == 0f), Is.True);
            Assert.That(rain.Frames.All(frame => !frame.NativeFacesRight), Is.True);
            Assert.That(lasswell.Frames.All(frame => !frame.NativeFacesRight), Is.True);
            Assert.That(rain.Frames.All(frame => frame.ContactAnchor.y == 1.72f), Is.True);
            Assert.That(lasswell.Frames.All(frame => frame.ContactAnchor.y == 1.72f), Is.True);
        }

        [Test]
        public void ContactSpacing_ClosesAtHitAndPreservesTimelineEndpoints()
        {
            GameContentCatalog content = UnityGameContentLoader.LoadPrototype();
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.RainTripleCut);
            DuelV2Cue exchange = new DuelV2TimelineCompiler(
                    cardAnimationRecipes: content.CardAnimationRecipes)
                .Compile(preview.Sequence)
                .Cues.Single(cue => cue.Kind == DuelV2MotionKind.Exchange);
            var spacing = new DuelContactSpacingProfileCatalog();

            float startOne = exchange.PlayerOneStartX;
            float startTwo = exchange.PlayerTwoStartX;
            float playerOneX = startOne;
            float playerTwoX = startTwo;
            spacing.Apply(exchange, 0f, ref playerOneX, ref playerTwoX);
            Assert.That(playerOneX, Is.EqualTo(startOne));
            Assert.That(playerTwoX, Is.EqualTo(startTwo));

            playerOneX = startOne;
            playerTwoX = startTwo;
            spacing.Apply(
                exchange,
                exchange.Contacts[0].NormalizedTime,
                ref playerOneX,
                ref playerTwoX);
            Assert.That(
                UnityEngine.Mathf.Abs(playerOneX - playerTwoX),
                Is.EqualTo(1.90f).Within(0.001f));

            playerOneX = exchange.PlayerOneEndX;
            playerTwoX = exchange.PlayerTwoEndX;
            spacing.Apply(exchange, 1f, ref playerOneX, ref playerTwoX);
            Assert.That(playerOneX, Is.EqualTo(exchange.PlayerOneEndX));
            Assert.That(playerTwoX, Is.EqualTo(exchange.PlayerTwoEndX));
        }

        [Test]
        public void Compile_CounterLeavesDefenderReadyForImmediateFollowUp()
        {
            CombatSequence source = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Counter).Sequence;

            DuelV2Cue counter = new DuelV2TimelineCompiler()
                .Compile(source)
                .Cues.Single(cue => cue.Kind == DuelV2MotionKind.Exchange);

            DuelV2Pose defenderExit = counter.Defender == PlayerId.PlayerOne
                ? counter.PlayerOneExitPose
                : counter.PlayerTwoExitPose;
            DuelV2Pose attackerExit = counter.Attacker == PlayerId.PlayerOne
                ? counter.PlayerOneExitPose
                : counter.PlayerTwoExitPose;

            Assert.That(defenderExit, Is.EqualTo(DuelV2Pose.CounterReady));
            Assert.That(attackerExit, Is.EqualTo(DuelV2Pose.Recoiling));
            Assert.That(counter.PlayerOneEndX, Is.Not.EqualTo(2f));
            Assert.That(counter.PlayerTwoEndX, Is.Not.EqualTo(-2f));
        }

        [Test]
        public void Compile_SettleHoldsTheLastDuelStateInsteadOfResettingHome()
        {
            CombatSequence source = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.FiveHitCombo).Sequence;

            DuelV2Timeline timeline = new DuelV2TimelineCompiler().Compile(source);
            DuelV2Cue settle = timeline.Cues.Last();

            Assert.That(settle.Kind, Is.EqualTo(DuelV2MotionKind.Settle));
            Assert.That(settle.PlayerOneEndX, Is.EqualTo(settle.PlayerOneStartX));
            Assert.That(settle.PlayerTwoEndX, Is.EqualTo(settle.PlayerTwoStartX));
            Assert.That(settle.PlayerOneExitPose, Is.EqualTo(settle.PlayerOneEntryPose));
            Assert.That(settle.PlayerTwoExitPose, Is.EqualTo(settle.PlayerTwoEntryPose));
            Assert.That(settle.PlayerOneEndX, Is.Not.EqualTo(4.5f));
            Assert.That(settle.PlayerTwoEndX, Is.Not.EqualTo(-4.5f));
        }

        [Test]
        public void Compile_BossTransformationInsertsContinuousPhaseCueBeforeSettle()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.BossTransformation);

            DuelV2Timeline timeline = new DuelV2TimelineCompiler().Compile(
                preview.Sequence,
                preview.PhaseTransition);
            DuelV2Cue phase = timeline.Cues.Single(
                cue => cue.Kind == DuelV2MotionKind.PhaseTransition);

            Assert.That(timeline.Cues[0].Kind, Is.EqualTo(DuelV2MotionKind.Entrance));
            Assert.That(timeline.Cues[1], Is.SameAs(phase));
            Assert.That(timeline.Cues[2].Kind, Is.EqualTo(DuelV2MotionKind.Settle));
            Assert.That(phase.MotionId, Is.EqualTo("duel.phase.dark-awakening"));
            Assert.That(phase.Attacker, Is.EqualTo(PlayerId.PlayerTwo));
            Assert.That(phase.SourcePhaseTransition, Is.SameAs(preview.PhaseTransition));
            Assert.That(
                phase.Duration,
                Is.EqualTo(
                    preview.PhaseTransition.Profile.FocusDuration +
                    preview.PhaseTransition.Profile.SurgeDuration +
                    preview.PhaseTransition.Profile.RevealDuration)
                    .Within(0.0001f));
            Assert.That(phase.PlayerOneEndX, Is.EqualTo(phase.PlayerOneStartX));
            Assert.That(phase.PlayerTwoEndX, Is.EqualTo(phase.PlayerTwoStartX));
            Assert.That(
                timeline.Cues[2].PlayerTwoEntryPose,
                Is.EqualTo(DuelV2Pose.CounterReady));
        }

        [Test]
        public void Compile_UnleashedBossComboUsesFiveSignatureMotionsWithoutPhaseReplay()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.BossCombo);

            DuelV2Timeline timeline = new DuelV2TimelineCompiler().Compile(
                preview.Sequence,
                preview.PhaseTransition,
                preview.EnemyPhase);
            DuelV2Cue[] exchanges = timeline.Cues
                .Where(cue => cue.Kind == DuelV2MotionKind.Exchange)
                .ToArray();

            Assert.That(
                exchanges.Select(cue => cue.MotionId),
                Is.EqualTo(new[]
                {
                    "duel.boss.abyss-volley",
                    "duel.boss.rift-pulse",
                    "duel.boss.starless-lance",
                    "duel.boss.rift-pulse",
                    "duel.boss.world-eclipse"
                }));
            Assert.That(
                timeline.Cues.Any(cue => cue.Kind == DuelV2MotionKind.PhaseTransition),
                Is.False);
            Assert.That(exchanges[0].Contacts.Count, Is.EqualTo(3));
            Assert.That(exchanges[1].Contacts.Count, Is.EqualTo(2));
            Assert.That(exchanges[4].PlayerOneExitPose, Is.EqualTo(DuelV2Pose.Grounded));
        }
    }
}
