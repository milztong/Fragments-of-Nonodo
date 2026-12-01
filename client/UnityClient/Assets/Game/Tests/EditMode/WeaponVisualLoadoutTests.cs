using System;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class WeaponVisualLoadoutTests
    {
        [Test]
        public void DefaultsMatchBothCharacterIds()
        {
            WeaponVisualLoadout loadout = WeaponVisualLoadout.ForCharacters(
                CharacterId.Rain,
                CharacterId.Fina);

            Assert.DoesNotThrow(() => loadout.ValidateFor(
                CharacterId.Rain,
                CharacterId.Fina));
            Assert.That(
                loadout.PlayerOneWeapon.WeaponClassId,
                Is.EqualTo(WeaponClassIds.OneHandedSword));
            Assert.That(
                loadout.PlayerTwoWeapon.WeaponClassId,
                Is.EqualTo(WeaponClassIds.Staff));
        }

        [Test]
        public void SwordsmanCanEquipGreatsword()
        {
            var loadout = new WeaponVisualLoadout(
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.Greatsword),
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.Staff));

            Assert.DoesNotThrow(() => loadout.ValidateFor(
                CharacterId.Rain,
                CharacterId.Fina));
        }

        [Test]
        public void RejectsWeaponFromAnotherCharacterId()
        {
            var loadout = new WeaponVisualLoadout(
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.Staff),
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.Staff));

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => loadout.ValidateFor(
                    CharacterId.Rain,
                    CharacterId.Fina));
            Assert.That(exception.Message, Does.Contain("PlayerOne"));
            Assert.That(exception.Message, Does.Contain(WeaponClassIds.Staff.Value));
        }
    }
}
