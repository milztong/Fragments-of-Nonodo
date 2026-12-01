using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatMotionLibraryAssetTests
    {
        [Test]
        public void DefaultLibrary_LoadsAllWeaponAndBossSlots()
        {
            CombatMotionLibraryAsset library = Resources.Load<CombatMotionLibraryAsset>(
                CombatMotionLibraryCatalog.ResourcePath);

            Assert.That(library, Is.Not.Null);
            Assert.That(library.Count, Is.EqualTo(29));

            CombatBeat heavyBeat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.HeavyAttack).Sequence.Beats[0];
            bool found = library.TryResolve(
                WeaponAnimationProfileIds.Greatsword,
                heavyBeat,
                out CombatMotionProfile motion);

            Assert.That(found, Is.True);
            Assert.That(motion.DisplayName, Is.EqualTo("Zerschmetternder Überkopfschlag"));
            Assert.That(motion.LungeDistance, Is.EqualTo(375f));
            Assert.That(motion.ImpactStrength, Is.EqualTo(1.42f));
        }

        [Test]
        public void DefaultLibrary_ResolvesFiveLightSignatureByExactStep()
        {
            CombatSequence combo = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.FiveHitCombo).Sequence;
            WeaponVisualSpec sword = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.OneHandedSword);

            CombatMotionProfile launcher = WeaponAnimationProfileCatalog.Resolve(
                sword,
                combo.Beats[2]);
            CombatMotionProfile aerial = WeaponAnimationProfileCatalog.Resolve(
                sword,
                combo.Beats[3]);
            CombatMotionProfile finisher = WeaponAnimationProfileCatalog.Resolve(
                sword,
                combo.Beats[4]);

            Assert.That(launcher.Motion, Is.EqualTo(CombatMotion.SwordLauncher));
            Assert.That(launcher.PhraseRole, Is.EqualTo(CombatPhraseRole.Launcher));
            Assert.That(aerial.Motion, Is.EqualTo(CombatMotion.SwordAerialCross));
            Assert.That(finisher.Motion, Is.EqualTo(CombatMotion.SwordGroundFinisher));
            Assert.That(finisher.DisplayName, Is.EqualTo("Fallender Abschluss"));
            Assert.That(launcher.VisualSwingCount, Is.EqualTo(3));
            Assert.That(aerial.VisualSwingCount, Is.EqualTo(3));
            Assert.That(finisher.VisualSwingCount, Is.EqualTo(3));
        }

        [Test]
        public void CustomLibrary_CanOverrideEveryTimelineCategory()
        {
            CombatBeat beat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.LightAttack).Sequence.Beats[0];
            CombatMotionLibraryAsset library =
                ScriptableObject.CreateInstance<CombatMotionLibraryAsset>();
            library.sharedTiming = new CombatExtendedTimingAssetData
            {
                engagement = 0.91f,
                chainedEngagement = 0.12f,
                contact = 0.23f,
                counterContact = 0.34f,
                counterReaction = 0.45f,
                blockedReaction = 0.56f,
                settle = 0.67f,
                chainedSettle = 0.18f
            };
            library.motions = new[]
            {
                new CombatMotionAssetEntry
                {
                    animationProfileId = WeaponAnimationProfileIds.OneHandedSword,
                    slot = CombatMotionSlot.Light,
                    displayName = "Testbewegung",
                    motion = CombatMotion.SwordHorizontalSlash,
                    poseFamily = CombatPoseFamily.OneHandedSword,
                    anticipation = 0.11f,
                    strike = 0.22f,
                    hitStop = 0.33f,
                    hitReaction = 0.44f,
                    recovery = 0.55f,
                    lungeDistance = 123f,
                    stageTravel = 45f,
                    impactStrength = 1.23f,
                    lightAttackSwingCount = 4
                }
            };

            bool found = library.TryResolve(
                WeaponAnimationProfileIds.OneHandedSword,
                beat,
                out CombatMotionProfile motion);

            Assert.That(found, Is.True);
            Assert.That(motion.Timeline.EngagementDuration, Is.EqualTo(0.91f));
            Assert.That(motion.Timeline.AnticipationDuration, Is.EqualTo(0.11f));
            Assert.That(motion.Timeline.StrikeDuration, Is.EqualTo(0.22f));
            Assert.That(motion.Timeline.HitStopDuration, Is.EqualTo(0.33f));
            Assert.That(motion.Timeline.ContactDuration, Is.EqualTo(0.23f));
            Assert.That(motion.Timeline.HitReactionDuration, Is.EqualTo(0.44f));
            Assert.That(motion.Timeline.RecoveryDuration, Is.EqualTo(0.55f));
            Assert.That(motion.Timeline.SettleDuration, Is.EqualTo(0.67f));
            Assert.That(motion.LungeDistance, Is.EqualTo(123f));
            Assert.That(motion.StageTravel, Is.EqualTo(45f));
            Assert.That(motion.VisualSwingCount, Is.EqualTo(4));

            Object.DestroyImmediate(library);
        }
    }
}
