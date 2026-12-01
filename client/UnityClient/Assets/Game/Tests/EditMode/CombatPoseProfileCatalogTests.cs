using System;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatPoseProfileCatalogTests
    {
        [Test]
        public void Resolve_GivesGreatswordAHeavierStanceThanOneHandedSword()
        {
            CombatPoseProfile sword = CombatPoseProfileCatalog.Resolve(
                CombatPoseFamily.OneHandedSword,
                CombatMotion.SwordHorizontalSlash);
            CombatPoseProfile greatsword = CombatPoseProfileCatalog.Resolve(
                CombatPoseFamily.Greatsword,
                CombatMotion.SwordHorizontalSlash);

            Assert.That(greatsword.FrontLegTarget, Is.LessThan(sword.FrontLegTarget));
            Assert.That(greatsword.TorsoTarget, Is.LessThan(sword.TorsoTarget));
            Assert.That(greatsword.WeaponArmEnd, Is.Not.EqualTo(sword.WeaponArmEnd));
        }

        [Test]
        public void Resolve_RejectsMotionFromAnIncompatibleWeaponFamily()
        {
            Assert.Throws<InvalidOperationException>(() =>
                CombatPoseProfileCatalog.Resolve(
                    CombatPoseFamily.StaffCasting,
                    CombatMotion.SwordHorizontalSlash));
        }

        [TestCase(WeaponAnimationProfileIds.OneHandedSword, (int)CombatPoseFamily.OneHandedSword)]
        [TestCase(WeaponAnimationProfileIds.Greatsword, (int)CombatPoseFamily.Greatsword)]
        [TestCase(WeaponAnimationProfileIds.StaffCasting, (int)CombatPoseFamily.StaffCasting)]
        public void FamilyFor_MapsStableAnimationProfileIds(
            string animationProfileId,
            int expectedFamilyValue)
        {
            var expectedFamily = (CombatPoseFamily)expectedFamilyValue;
            Assert.That(
                CombatPoseProfileCatalog.FamilyFor(animationProfileId),
                Is.EqualTo(expectedFamily));
        }

        [Test]
        public void ResolveDefense_ChangesDodgeMovementByWeaponFamily()
        {
            CombatDefensePoseProfile sword = CombatPoseProfileCatalog.ResolveDefense(
                CombatPoseFamily.OneHandedSword,
                DefenseType.Dodge);
            CombatDefensePoseProfile staff = CombatPoseProfileCatalog.ResolveDefense(
                CombatPoseFamily.StaffCasting,
                DefenseType.Dodge);

            Assert.That(staff.DodgeDistance, Is.GreaterThan(sword.DodgeDistance));
            Assert.That(staff.DodgeTorsoAngle, Is.GreaterThan(sword.DodgeTorsoAngle));
        }
    }
}
