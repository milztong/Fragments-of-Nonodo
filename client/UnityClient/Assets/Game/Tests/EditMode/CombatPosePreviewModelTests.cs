using NUnit.Framework;
using StickCardRoguelike.Content;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Editor.Tests
{
    public sealed class CombatPosePreviewModelTests
    {
        [Test]
        public void SetFamily_SwitchesToACompatibleMotionAndWeapon()
        {
            var model = new CombatPosePreviewModel();

            model.SetFamily(CombatPoseFamily.StaffCasting);

            Assert.That(model.Motion, Is.EqualTo(CombatMotion.MagicBolt));
            Assert.That(model.WeaponClassId, Is.EqualTo(WeaponClassIds.Staff));
            Assert.That(model.AvailableMotions, Has.Length.EqualTo(6));
        }

        [Test]
        public void SetMotion_RejectsMotionFromAnotherWeaponFamily()
        {
            var model = new CombatPosePreviewModel();

            Assert.Throws<System.InvalidOperationException>(() =>
                model.SetMotion(CombatMotion.MagicBurst));
        }

        [Test]
        public void Advance_LoopsPreviewProgressWhilePlaying()
        {
            var model = new CombatPosePreviewModel
            {
                IsPlaying = true
            };
            model.SetProgress(0.9f);

            model.Advance(0.2f, 1f);

            Assert.That(model.Progress, Is.EqualTo(0.1f).Within(0.001f));
        }

        [Test]
        public void CombatTimeline_MapsNormalizedProgressToStablePhases()
        {
            Assert.That(
                CombatPreviewTimeline.Sample(0.1f).Phase,
                Is.EqualTo(CombatPreviewPhase.Anticipation));
            Assert.That(
                CombatPreviewTimeline.Sample(0.4f).Phase,
                Is.EqualTo(CombatPreviewPhase.Strike));
            Assert.That(
                CombatPreviewTimeline.Sample(0.6f).Phase,
                Is.EqualTo(CombatPreviewPhase.Impact));
            Assert.That(
                CombatPreviewTimeline.Sample(0.75f).Phase,
                Is.EqualTo(CombatPreviewPhase.Reaction));
            Assert.That(
                CombatPreviewTimeline.Sample(0.95f).Phase,
                Is.EqualTo(CombatPreviewPhase.Recovery));
        }

        [Test]
        public void OpponentFamily_SelectsItsOwnWeaponClass()
        {
            var model = new CombatPosePreviewModel();

            model.SetOpponentFamily(CombatPoseFamily.Greatsword);

            Assert.That(model.OpponentWeaponClassId, Is.EqualTo(WeaponClassIds.Greatsword));
        }

        [Test]
        public void ComboTimeline_MapsProgressToTheCorrectHit()
        {
            CombatComboPreviewFrame frame = CombatComboPreviewTimeline.Sample(0.41f, 5);

            Assert.That(frame.BeatIndex, Is.EqualTo(2));
            Assert.That(frame.BeatCount, Is.EqualTo(5));
            Assert.That(frame.IsFinisher, Is.False);
        }

        [Test]
        public void ComboMotionAt_UsesFamilySpecificFinisher()
        {
            var model = new CombatPosePreviewModel();
            model.SetComboLength(5);

            Assert.That(
                model.ComboMotionAt(0),
                Is.EqualTo(CombatMotion.SwordHorizontalSlash));
            Assert.That(
                model.ComboMotionAt(4),
                Is.EqualTo(CombatMotion.SwordComboFinisher));

            model.SetFamily(CombatPoseFamily.StaffCasting);

            Assert.That(
                model.ComboMotionAt(4),
                Is.EqualTo(CombatMotion.MagicFinisher));
        }

        [Test]
        public void ResolvedSequenceTimeline_SupportsCounterChainWithSixBeats()
        {
            ResolvedSequencePreviewFrame frame = ResolvedSequencePreviewTimeline.Sample(
                0.2f,
                6);

            Assert.That(frame.BeatIndex, Is.EqualTo(1));
            Assert.That(frame.BeatCount, Is.EqualTo(6));
        }

        [Test]
        public void SequenceScenario_RejectsPresentationWithoutCombatBeats()
        {
            var model = new CombatPosePreviewModel();

            Assert.Throws<System.ArgumentException>(() =>
                model.SetSequenceScenario(CombatPreviewScenario.BossTransformation));
        }

        [Test]
        public void ViewportResolver_ProvidesLandscapePortraitAndGameViewSizes()
        {
            CombatPreviewViewportSpec landscape = CombatPreviewViewportResolver.Resolve(
                CombatPreviewViewportMode.Landscape,
                Vector2.zero);
            CombatPreviewViewportSpec portrait = CombatPreviewViewportResolver.Resolve(
                CombatPreviewViewportMode.Portrait,
                Vector2.zero);
            CombatPreviewViewportSpec gameView = CombatPreviewViewportResolver.Resolve(
                CombatPreviewViewportMode.GameView,
                new Vector2(2340f, 1080f));

            Assert.That(landscape.ScreenSize, Is.EqualTo(new Vector2Int(1920, 1080)));
            Assert.That(landscape.TextureSize, Is.EqualTo(new Vector2Int(960, 540)));
            Assert.That(portrait.ScreenSize, Is.EqualTo(new Vector2Int(1080, 1920)));
            Assert.That(portrait.TextureSize, Is.EqualTo(new Vector2Int(540, 960)));
            Assert.That(gameView.ScreenSize, Is.EqualTo(new Vector2Int(2340, 1080)));
            Assert.That(gameView.TextureSize.x, Is.EqualTo(960));
            Assert.That(gameView.Aspect, Is.EqualTo(2340f / 1080f).Within(0.0001f));
        }

        [Test]
        public void AudioPreview_IsSupportedByCurrentUnityEditor()
        {
            Assert.That(CombatAudioPreviewPlayer.IsSupported, Is.True);
        }
    }
}
