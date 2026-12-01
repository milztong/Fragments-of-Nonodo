using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatPoseLibraryAssetTests
    {
        [Test]
        public void DefaultLibrary_LoadsEveryShippedAttackAndDefensePose()
        {
            CombatPoseLibraryAsset library = Resources.Load<CombatPoseLibraryAsset>(
                CombatPoseProfileCatalog.LibraryResourcePath);

            Assert.That(library, Is.Not.Null);
            Assert.That(library.AttackPoseCount, Is.EqualTo(21));
            Assert.That(library.DefensePoseCount, Is.EqualTo(9));
        }

        [Test]
        public void DefaultLibrary_ContainsSignatureLauncherAerialAndGroundPoses()
        {
            CombatPoseLibraryAsset library = Resources.Load<CombatPoseLibraryAsset>(
                CombatPoseProfileCatalog.LibraryResourcePath);

            Assert.That(library.TryResolveAttack(
                CombatPoseFamily.OneHandedSword,
                CombatMotion.SwordLauncher,
                out CombatPoseProfile launcher), Is.True);
            Assert.That(library.TryResolveAttack(
                CombatPoseFamily.OneHandedSword,
                CombatMotion.SwordAerialCross,
                out CombatPoseProfile aerial), Is.True);
            Assert.That(library.TryResolveAttack(
                CombatPoseFamily.OneHandedSword,
                CombatMotion.SwordGroundFinisher,
                out CombatPoseProfile ground), Is.True);
            Assert.That(launcher.AdvanceArcHeight, Is.EqualTo(26f));
            Assert.That(aerial.AdvanceArcHeight, Is.EqualTo(58f));
            Assert.That(ground.AdvanceArcHeight, Is.EqualTo(76f));
        }

        [Test]
        public void DefaultLibrary_ResolvesInspectorDataIntoRuntimeProfiles()
        {
            CombatPoseLibraryAsset library = Resources.Load<CombatPoseLibraryAsset>(
                CombatPoseProfileCatalog.LibraryResourcePath);

            bool foundAttack = library.TryResolveAttack(
                CombatPoseFamily.Greatsword,
                CombatMotion.SwordComboFinisher,
                out CombatPoseProfile attack);
            bool foundDefense = library.TryResolveDefense(
                CombatPoseFamily.StaffCasting,
                DefenseType.Dodge,
                out CombatDefensePoseProfile defense);

            Assert.That(foundAttack, Is.True);
            Assert.That(attack.Id, Is.EqualTo("greatsword.finisher"));
            Assert.That(attack.WeaponArmEnd, Is.EqualTo(142f));
            Assert.That(foundDefense, Is.True);
            Assert.That(defense.DodgeDistance, Is.EqualTo(92f));
        }
    }
}
