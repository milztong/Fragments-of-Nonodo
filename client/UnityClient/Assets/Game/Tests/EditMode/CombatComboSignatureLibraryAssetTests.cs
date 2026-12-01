using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatComboSignatureLibraryAssetTests
    {
        [Test]
        public void DefaultLibrary_RecognizesOnlyTheExactFiveLightPattern()
        {
            CombatComboSignatureLibraryAsset library =
                Resources.Load<CombatComboSignatureLibraryAsset>(
                    CombatComboSignatureCatalog.ResourcePath);

            Assert.That(library, Is.Not.Null);
            Assert.That(library.Count, Is.EqualTo(1));
            Assert.That(library.TryResolve(
                new[]
                {
                    AttackType.Light,
                    AttackType.Light,
                    AttackType.Light,
                    AttackType.Light,
                    AttackType.Light
                },
                out CombatComboSignatureMatch match), Is.True);
            Assert.That(match.Id, Is.EqualTo("combo.five-light-rush"));
            Assert.That(match.Roles[2], Is.EqualTo(CombatPhraseRole.Launcher));
            Assert.That(match.Roles[4], Is.EqualTo(CombatPhraseRole.GroundFinisher));
            Assert.That(library.TryResolve(
                new[]
                {
                    AttackType.Light,
                    AttackType.Light,
                    AttackType.Heavy,
                    AttackType.Light,
                    AttackType.Light
                },
                out _), Is.False);
        }
    }
}
