using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests.EditMode
{
    public sealed class DuelSpriteAnimationTests
    {
        [Test]
        public void LightAttack_UsesCompleteSpriteFramesForBothFighters()
        {
            DuelV2Cue cue = CreateLightExchange();
            var library = new DefaultDuelSpriteLibrary();

            DuelSpriteClip attacker = library.Resolve(
                CharacterId.Rain,
                Color.cyan,
                cue,
                PlayerId.PlayerOne);
            DuelSpriteClip defender = library.Resolve(
                CharacterId.Lasswell,
                Color.magenta,
                cue,
                PlayerId.PlayerTwo);

            Assert.That(attacker.Frames.Count, Is.EqualTo(12));
            Assert.That(defender.Frames.Count, Is.EqualTo(12));
            Assert.That(attacker.Frames[0].Body, Is.Not.SameAs(attacker.Frames[4].Body));
            Assert.That(defender.Frames[0].Body, Is.Not.SameAs(defender.Frames[4].Body));
            Assert.That(attacker.FrameWeights[0], Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(attacker.FrameWeights[11], Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void LightAttack_WeightedFramesPlaceAllThreeContactsOnStrikeSprites()
        {
            DuelV2Cue cue = CreateLightExchange();
            DuelSpriteClip attacker = new DefaultDuelSpriteLibrary().Resolve(
                CharacterId.Rain,
                Color.cyan,
                cue,
                cue.Attacker.Value);

            Assert.That(attacker.Sample(0.36f).Body.name, Does.EndWith("LightSweepHigh"));
            Assert.That(attacker.Sample(0.61f).Body.name, Does.EndWith("LightSweepHigh"));
            Assert.That(attacker.Sample(0.84f).Body.name, Does.EndWith("LightSweepWide"));
        }

        [Test]
        public void SpriteClip_FrameWeightsControlSamplingBoundaries()
        {
            var factory = new DuelStickSpriteFactory();
            DuelSpriteFrame guard = factory.CreateFrame(
                CharacterId.Rain,
                Color.cyan,
                DuelSpritePoseId.Guard);
            DuelSpriteFrame strike = factory.CreateFrame(
                CharacterId.Rain,
                Color.cyan,
                DuelSpritePoseId.SlashHigh);
            DuelSpriteFrame recovery = factory.CreateFrame(
                CharacterId.Rain,
                Color.cyan,
                DuelSpritePoseId.Pressure);
            var clip = new DuelSpriteClip(
                "weighted.test",
                new[] { guard, strike, recovery },
                new[] { 2f, 1f, 1f });

            Assert.That(clip.Sample(0.49f).Body, Is.SameAs(guard.Body));
            Assert.That(clip.Sample(0.5f).Body, Is.SameAs(strike.Body));
            Assert.That(clip.Sample(0.74f).Body, Is.SameAs(strike.Body));
            Assert.That(clip.Sample(0.75f).Body, Is.SameAs(recovery.Body));
        }

        [Test]
        public void SpriteClip_RejectsInvalidFrameWeights()
        {
            DuelSpriteFrame frame = new DuelStickSpriteFactory().CreateFrame(
                CharacterId.Rain,
                Color.cyan,
                DuelSpritePoseId.Guard);

            Assert.That(
                () => new DuelSpriteClip(
                    "invalid.weight.count",
                    new[] { frame },
                    new[] { 1f, 1f }),
                Throws.ArgumentException);
            Assert.That(
                () => new DuelSpriteClip(
                    "invalid.weight.value",
                    new[] { frame },
                    new[] { 0f }),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }

        [Test]
        public void SpriteActor_HasOneBodySpriteAndNoBodyPartHierarchy()
        {
            var host = new GameObject("Sprite Actor Test");
            try
            {
                var actor = new DuelSpriteActor(
                    host.transform,
                    "Sprite Fighter",
                    CharacterId.Rain,
                    true,
                    Color.cyan,
                    Vector3.zero);
                DuelSpriteFrame frame = new DuelStickSpriteFactory().CreateFrame(
                    CharacterId.Rain,
                    Color.cyan,
                    DuelSpritePoseId.Guard);

                actor.Apply(1.25f, frame);

                Assert.That(actor.Root.position.x, Is.EqualTo(1.25f).Within(0.001f));
                Assert.That(actor.Root.GetComponentsInChildren<SpriteRenderer>(true).Length, Is.EqualTo(2));
                Assert.That(actor.BodyRenderer.sprite, Is.SameAs(frame.Body));
                Assert.That(
                    actor.Root.GetComponentsInChildren<Transform>(true)
                        .Any(item => item.name.Contains("Arm") || item.name.Contains("Leg")),
                    Is.False);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void FallbackFrame_IsAFullBodyTextureWithTransparentBackground()
        {
            DuelSpriteFrame frame = new DuelStickSpriteFactory().CreateFrame(
                CharacterId.Rain,
                Color.cyan,
                DuelSpritePoseId.Guard);

            Assert.That(frame.Body.texture.width, Is.EqualTo(256));
            Assert.That(frame.Body.texture.height, Is.EqualTo(320));
            Assert.That(frame.Body.texture.GetPixel(0, 0).a, Is.Zero);
            Assert.That(frame.WeaponSocket.y, Is.GreaterThan(1.5f));
            Assert.That(frame.ContactAnchor.y, Is.EqualTo(2.02f).Within(0.001f));
        }

        [Test]
        public void Entrance_AlternatesCompleteLeadAndRearStepSprites()
        {
            CombatSequence sequence = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.LightAttack).Sequence;
            DuelV2Cue entrance = new DuelV2TimelineCompiler().Compile(sequence).Cues
                .First(item => item.Kind == DuelV2MotionKind.Entrance);
            var library = new DefaultDuelSpriteLibrary();

            DuelSpriteClip clip = library.Resolve(
                CharacterId.Rain,
                Color.cyan,
                entrance,
                PlayerId.PlayerOne);

            Assert.That(clip.Frames.Count, Is.EqualTo(4));
            Assert.That(clip.Frames[0].Body.name, Is.EqualTo("Duel Sprite Rain AdvanceLead"));
            Assert.That(clip.Frames[1].Body.name, Is.EqualTo("Duel Sprite Rain AdvanceRear"));
            Assert.That(clip.Frames[0].Body, Is.Not.SameAs(clip.Frames[1].Body));
            Assert.That(clip.Frames[2].Body, Is.SameAs(clip.Frames[0].Body));
        }

        [Test]
        public void Swordsman_DefersAllPosesToTheClassicSilhouetteGenerator()
        {
            var catalog = new DuelSpriteSheetCatalog();

            bool foundGuard = catalog.TryResolve(
                CharacterId.Rain,
                DuelSpritePoseId.Guard,
                out Sprite guard);
            bool foundStep = catalog.TryResolve(
                CharacterId.Rain,
                DuelSpritePoseId.AdvanceRear,
                out Sprite step);

            Assert.That(foundGuard, Is.False);
            Assert.That(foundStep, Is.False);
            Assert.That(guard, Is.Null);
            Assert.That(step, Is.Null);
        }

        [Test]
        public void ClassicSwordsman_IsPureBlackWithoutAnAccentEye()
        {
            DuelSpriteFrame frame = new DuelStickSpriteFactory().CreateFrame(
                CharacterId.Rain,
                Color.cyan,
                DuelSpritePoseId.Guard);
            Color[] pixels = frame.Body.texture.GetPixels();
            Color[] visible = pixels.Where(pixel => pixel.a > 0.01f).ToArray();

            Assert.That(visible.Length, Is.GreaterThan(1000));
            Assert.That(visible.All(pixel =>
                pixel.r < 0.01f && pixel.g < 0.01f && pixel.b < 0.01f), Is.True);
        }

        [Test]
        public void DarkMageSheet_UsesMatchingAuthoredBody()
        {
            DuelV2Cue cue = CreateLightExchange();
            var library = new DefaultDuelSpriteLibrary();

            DuelSpriteClip clip = library.Resolve(
                CharacterId.Lasswell,
                Color.magenta,
                cue,
                PlayerId.PlayerTwo);

            Assert.That(clip.Frames[0].Body.name, Does.StartWith("Authored Lasswell"));
        }

        [Test]
        public void AuthoredFrameProfile_OverridesWeaponSocketAndAngle()
        {
            DuelV2Cue cue = CreateLightExchange();
            var library = new DefaultDuelSpriteLibrary();

            DuelSpriteClip clip = library.Resolve(
                CharacterId.Lasswell,
                Color.magenta,
                cue,
                PlayerId.PlayerOne);
            DuelSpriteFrame thrust = clip.Frames.Single(
                frame => frame.Body.name.EndsWith("SlashThrust"));

            Assert.That(thrust.Body.name, Is.EqualTo("Authored Lasswell SlashThrust"));
            Assert.That(thrust.WeaponSocket.x, Is.EqualTo(1.62f).Within(0.001f));
            Assert.That(thrust.WeaponSocket.y, Is.EqualTo(1.97f).Within(0.001f));
            Assert.That(thrust.WeaponAngle, Is.EqualTo(-90f).Within(0.001f));
            Assert.That(thrust.ContactAnchor.x, Is.EqualTo(0.08f).Within(0.001f));
            Assert.That(thrust.ContactAnchor.y, Is.EqualTo(2.02f).Within(0.001f));
        }

        [Test]
        public void SpriteActor_MirrorsAuthorableContactAnchorWithFacing()
        {
            var host = new GameObject("Contact Anchor Test");
            try
            {
                var actor = new DuelSpriteActor(
                    host.transform,
                    "Facing Left Fighter",
                    CharacterId.Rain,
                    false,
                    Color.cyan,
                    new Vector3(10f, 20f, 0f));
                DuelSpriteFrame frame = new DuelStickSpriteFactory().CreateFrame(
                    CharacterId.Rain,
                    Color.cyan,
                    DuelSpritePoseId.Grounded);

                actor.Apply(1f, frame);

                Assert.That(actor.ContactPoint.x, Is.EqualTo(10.58f).Within(0.001f));
                Assert.That(actor.ContactPoint.y, Is.EqualTo(20.42f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void HeavyAttack_UsesItsOwnPairedAuthoredPoseSequence()
        {
            DuelV2Cue cue = CreateExchange(CombatPreviewScenario.HeavyAttack);
            var library = new DefaultDuelSpriteLibrary();

            DuelSpriteClip attacker = library.Resolve(
                CharacterId.Rain,
                Color.cyan,
                cue,
                cue.Attacker.Value);
            DuelSpriteClip defender = library.Resolve(
                CharacterId.Lasswell,
                Color.magenta,
                cue,
                cue.Defender.Value);

            Assert.That(attacker.Frames.Count, Is.EqualTo(7));
            Assert.That(defender.Frames.Count, Is.EqualTo(7));
            Assert.That(attacker.Frames[1].Body.name, Does.EndWith("Windup"));
            Assert.That(attacker.Frames[4].Body.name, Does.EndWith("SlashHigh"));
            Assert.That(defender.Frames[4].Body.name, Does.EndWith("HitHigh"));
            Assert.That(defender.Frames[5].Body.name, Does.EndWith("HitLow"));
        }

        [Test]
        public void ClassAttack_SelectsDifferentPoseSequencesPerCharacterId()
        {
            DuelV2Cue cue = CreateExchange(CombatPreviewScenario.ClassAttack);
            var catalog = new DuelSpriteMotionProfileCatalog();

            bool foundSwordsman = catalog.TryResolve(
                cue,
                cue.Attacker.Value,
                CharacterId.Rain,
                out DuelSpritePoseSequence swordsman);
            bool foundDarkMage = catalog.TryResolve(
                cue,
                cue.Attacker.Value,
                CharacterId.Lasswell,
                out DuelSpritePoseSequence darkMage);

            Assert.That(foundSwordsman, Is.True);
            Assert.That(foundDarkMage, Is.True);
            Assert.That(swordsman.Poses.Count, Is.EqualTo(7));
            Assert.That(darkMage.Poses.Count, Is.EqualTo(7));
            Assert.That(swordsman.Poses[1], Is.EqualTo(DuelSpritePoseId.Windup));
            Assert.That(darkMage.Poses[1], Is.EqualTo(DuelSpritePoseId.Guard));
            Assert.That(swordsman.Poses[4], Is.EqualTo(DuelSpritePoseId.SlashThrust));
            Assert.That(darkMage.Poses[4], Is.EqualTo(DuelSpritePoseId.SlashHigh));
        }

        [Test]
        public void BossTransformation_UsesNineFramePairedAwakeningSequence()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.BossTransformation);
            DuelV2Cue cue = new DuelV2TimelineCompiler()
                .Compile(preview.Sequence, preview.PhaseTransition)
                .Cues.Single(item => item.Kind == DuelV2MotionKind.PhaseTransition);
            var library = new DefaultDuelSpriteLibrary();

            DuelSpriteClip player = library.Resolve(
                CharacterId.Rain,
                Color.cyan,
                cue,
                PlayerId.PlayerOne);
            DuelSpriteClip boss = library.Resolve(
                CharacterId.Lasswell,
                Color.magenta,
                cue,
                PlayerId.PlayerTwo);

            Assert.That(player.Frames.Count, Is.EqualTo(9));
            Assert.That(boss.Frames.Count, Is.EqualTo(9));
            Assert.That(player.Frames[4].Body.name, Does.EndWith("Recoil"));
            Assert.That(boss.Frames[4].Body.name, Does.EndWith("Airborne"));
            Assert.That(boss.Frames[8].Body.name, Does.EndWith("CounterReady"));
        }

        [Test]
        public void BossCombo_UsesAuthoredVolleyAndGroundingFinisherFrames()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.BossCombo);
            DuelV2Cue[] exchanges = new DuelV2TimelineCompiler()
                .Compile(preview.Sequence, preview.PhaseTransition, preview.EnemyPhase)
                .Cues.Where(item => item.Kind == DuelV2MotionKind.Exchange)
                .ToArray();
            var library = new DefaultDuelSpriteLibrary();

            DuelSpriteClip volley = library.Resolve(
                CharacterId.Lasswell,
                Color.magenta,
                exchanges[0],
                PlayerId.PlayerTwo);
            DuelSpriteClip finisherTarget = library.Resolve(
                CharacterId.Rain,
                Color.cyan,
                exchanges[4],
                PlayerId.PlayerOne);

            Assert.That(volley.Frames.Count, Is.EqualTo(9));
            Assert.That(volley.Frames[2].Body.name, Does.EndWith("SlashHigh"));
            Assert.That(volley.Frames[6].Body.name, Does.EndWith("SlashThrust"));
            Assert.That(finisherTarget.Frames.Count, Is.EqualTo(9));
            Assert.That(finisherTarget.Frames[8].Body.name, Does.EndWith("Grounded"));
        }

        private static DuelV2Cue CreateLightExchange()
        {
            return CreateExchange(CombatPreviewScenario.LightAttack);
        }

        private static DuelV2Cue CreateExchange(CombatPreviewScenario scenario)
        {
            CombatSequence sequence = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                scenario).Sequence;
            return new DuelV2TimelineCompiler().Compile(sequence).Cues
                .First(item => item.Kind == DuelV2MotionKind.Exchange);
        }
    }
}
