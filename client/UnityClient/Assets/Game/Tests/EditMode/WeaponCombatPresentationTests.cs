using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class WeaponCombatPresentationTests
    {
        [Test]
        public void BonusDamageUsesTheExistingBonusDamagePresentationCue()
        {
            var applied = new WeaponEffectApplied(
                PlayerId.PlayerOne,
                PlayerId.PlayerTwo,
                "weapon-1",
                "Runenbrecher",
                "weapon.greatsword.crushing",
                WeaponEffectType.BonusDamage,
                1);

            CombatEffectCue cue = CombatEffectCueFactory.Create(new CombatEvent[] { applied })
                .Single();

            Assert.That(cue.Type, Is.EqualTo(CombatEffectCueType.BonusDamage));
            Assert.That(cue.Amount, Is.EqualTo(1));
            Assert.That(
                BattleText.Describe(applied),
                Is.EqualTo("Waffeneffekt · Runenbrecher: Zusatzschaden (1)."));
        }

        [Test]
        public void LifeStealPairsItsEffectWithTheResolvedHealingEvent()
        {
            var applied = new WeaponEffectApplied(
                PlayerId.PlayerTwo,
                PlayerId.PlayerTwo,
                "weapon-2",
                "Seelenstab",
                "weapon.staff.life-steal",
                WeaponEffectType.LifeSteal,
                100);
            var restored = new HealthRestored(
                PlayerId.PlayerTwo,
                PlayerId.PlayerTwo,
                2,
                75);

            CombatEffectCue cue = CombatEffectCueFactory.Create(
                new CombatEvent[] { applied, restored }).Single();

            Assert.That(cue.Type, Is.EqualTo(CombatEffectCueType.LifeSteal));
            Assert.That(cue.Amount, Is.EqualTo(2));
            Assert.That(cue.RemainingHealth, Is.EqualTo(75));
        }

        [TestCase(WeaponEffectType.CriticalDamage, (int)CombatEffectCueType.Critical)]
        [TestCase(WeaponEffectType.ApplyBleed, (int)CombatEffectCueType.Bleed)]
        [TestCase(WeaponEffectType.ApplyPoison, (int)CombatEffectCueType.Poison)]
        public void BuildEffectsHaveTypedPresentationCues(
            WeaponEffectType effectType,
            int expectedCueValue)
        {
            var applied = new WeaponEffectApplied(
                PlayerId.PlayerOne,
                PlayerId.PlayerTwo,
                "weapon-build",
                "Buildwaffe",
                "weapon.build.test",
                effectType,
                2);

            CombatEffectCue cue = CombatEffectCueFactory.Create(
                new CombatEvent[] { applied }).Single();

            Assert.That(cue.Type, Is.EqualTo((CombatEffectCueType)expectedCueValue));
            Assert.That(cue.Amount, Is.EqualTo(2));
        }
    }
}
