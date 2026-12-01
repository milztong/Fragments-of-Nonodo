using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class WeaponAnimationProfileCatalogTests
    {
        [Test]
        public void Resolve_UsesTheEquippedWeaponInsteadOfTheCharacterId()
        {
            CombatBeat beat = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.LightAttack).Sequence.Beats[0];
            WeaponVisualSpec sword = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.OneHandedSword);
            WeaponVisualSpec greatsword = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.Greatsword);

            CombatMotionProfile swordMotion = WeaponAnimationProfileCatalog.Resolve(sword, beat);
            CombatMotionProfile greatswordMotion = WeaponAnimationProfileCatalog.Resolve(
                greatsword,
                beat);

            Assert.That(swordMotion.Motion, Is.EqualTo(CombatMotion.SwordHorizontalSlash));
            Assert.That(greatswordMotion.Motion, Is.EqualTo(CombatMotion.SwordHorizontalSlash));
            Assert.That(greatswordMotion.ImpactStrength, Is.GreaterThan(swordMotion.ImpactStrength));
            Assert.That(greatswordMotion.AnticipationDuration,
                Is.GreaterThan(swordMotion.AnticipationDuration));
            Assert.That(swordMotion.PoseProfile.Family,
                Is.EqualTo(CombatPoseFamily.OneHandedSword));
            Assert.That(greatswordMotion.PoseProfile.Family,
                Is.EqualTo(CombatPoseFamily.Greatsword));
            Assert.That(greatswordMotion.PoseProfile.WeaponArmEnd,
                Is.Not.EqualTo(swordMotion.PoseProfile.WeaponArmEnd));
            Assert.That(swordMotion.VisualSwingCount, Is.EqualTo(3));
            Assert.That(greatswordMotion.VisualSwingCount, Is.EqualTo(1));
        }

        [Test]
        public void Resolve_MapsStaffProfileToMagicChoreography()
        {
            CombatBeat beat = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                CombatPreviewScenario.LightAttack).Sequence.Beats[0];
            WeaponVisualSpec staff = WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.Staff);

            CombatMotionProfile motion = WeaponAnimationProfileCatalog.Resolve(staff, beat);

            Assert.That(staff.AnimationProfileId,
                Is.EqualTo(WeaponAnimationProfileIds.StaffCasting));
            Assert.That(motion.Motion, Is.EqualTo(CombatMotion.MagicBolt));
            Assert.That(motion.UsesProjectile, Is.True);
            Assert.That(motion.PoseProfile.Family,
                Is.EqualTo(CombatPoseFamily.StaffCasting));
        }

        [Test]
        public void GreatswordProfile_HasADistinctHeavyAndFinisherIdentity()
        {
            CombatPreview heavy = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.HeavyAttack);
            CombatPreview combo = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.FiveHitCombo);
            WeaponVisualSpec greatsword = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.Greatsword);

            CombatMotionProfile heavyMotion = WeaponAnimationProfileCatalog.Resolve(
                greatsword,
                heavy.Sequence.Beats[0]);
            CombatMotionProfile finisher = WeaponAnimationProfileCatalog.Resolve(
                greatsword,
                combo.Sequence.Beats[combo.Sequence.Beats.Count - 1]);

            Assert.That(heavyMotion.DisplayName, Does.Contain("Zerschmetternder"));
            Assert.That(finisher.Motion, Is.EqualTo(CombatMotion.SwordComboFinisher));
            Assert.That(finisher.ImpactStrength, Is.GreaterThan(heavyMotion.ImpactStrength));
        }
    }
}
