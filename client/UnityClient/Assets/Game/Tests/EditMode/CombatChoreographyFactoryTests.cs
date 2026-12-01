using NUnit.Framework;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatChoreographyFactoryTests
    {
        [Test]
        public void Create_MapsCounterWithoutRecalculatingRules()
        {
            CombatEvent[] events =
            {
                new AttackRevealed(PlayerId.PlayerOne, 3, AttackMove.Basic(AttackType.Light)),
                new DefenseRevealed(PlayerId.PlayerTwo, 3, new DefenseMove(DefenseType.Parry)),
                new AttackCountered(PlayerId.PlayerOne, PlayerId.PlayerTwo)
            };

            CombatChoreography choreography = CombatChoreographyFactory.Create(events);

            Assert.That(choreography.Attacker, Is.EqualTo(PlayerId.PlayerOne));
            Assert.That(choreography.Defender, Is.EqualTo(PlayerId.PlayerTwo));
            Assert.That(choreography.AttackType, Is.EqualTo(AttackType.Light));
            Assert.That(choreography.DefenseType, Is.EqualTo(DefenseType.Parry));
            Assert.That(choreography.Outcome, Is.EqualTo(CombatOutcome.Counter));
            Assert.That(choreography.Damage, Is.Zero);
        }

        [Test]
        public void Create_UsesDamageEventAsPresentationData()
        {
            CombatEvent[] events =
            {
                new AttackRevealed(PlayerId.PlayerTwo, 1, AttackMove.Basic(AttackType.Heavy)),
                new DefenseRevealed(PlayerId.PlayerOne, 1, new DefenseMove(DefenseType.Dodge)),
                new DamageDealt(PlayerId.PlayerTwo, PlayerId.PlayerOne, 1, 99)
            };

            CombatChoreography choreography = CombatChoreographyFactory.Create(events);

            Assert.That(choreography.Outcome, Is.EqualTo(CombatOutcome.Hit));
            Assert.That(choreography.Damage, Is.EqualTo(1));
        }

        [Test]
        public void Create_SumsMultipleDamageEffectsWithinOneAttack()
        {
            CombatEvent[] events =
            {
                new AttackRevealed(PlayerId.PlayerOne, 1, AttackMove.Basic(AttackType.Light)),
                new DefenseRevealed(PlayerId.PlayerTwo, 1, new DefenseMove(DefenseType.Block)),
                new DamageDealt(PlayerId.PlayerOne, PlayerId.PlayerTwo, 2, 98),
                new DamageDealt(PlayerId.PlayerOne, PlayerId.PlayerTwo, 3, 95)
            };

            CombatChoreography choreography = CombatChoreographyFactory.Create(events);

            Assert.That(choreography.Damage, Is.EqualTo(5));
        }

        [Test]
        public void Create_SeparatesRoundEndStatusDamageFromAttackDamage()
        {
            CombatEvent[] events =
            {
                new AttackRevealed(PlayerId.PlayerOne, 5, AttackMove.Basic(AttackType.Light)),
                new DefenseRevealed(PlayerId.PlayerTwo, 5, new DefenseMove(DefenseType.Block)),
                new DamageDealt(PlayerId.PlayerOne, PlayerId.PlayerTwo, 1, 99),
                new StatusEffectTriggered(
                    PlayerId.PlayerOne,
                    PlayerId.PlayerTwo,
                    StatusEffectType.Poison,
                    4,
                    95,
                    3),
                new DamageDealt(PlayerId.PlayerOne, PlayerId.PlayerTwo, 4, 95),
                new RoundEnded(RoundEndReason.AttackQueueCompleted)
            };

            CombatChoreography choreography = CombatChoreographyFactory.Create(events);

            Assert.That(choreography.Damage, Is.EqualTo(1));
        }

        [Test]
        public void Create_UsesBlockedOutcomeFromDomainEvent()
        {
            CombatEvent[] events =
            {
                new AttackRevealed(PlayerId.PlayerOne, 1, AttackMove.Basic(AttackType.Light)),
                new DefenseRevealed(PlayerId.PlayerTwo, 1, new DefenseMove(DefenseType.Block)),
                new AttackBlocked(PlayerId.PlayerOne, PlayerId.PlayerTwo, "shield-01")
            };

            CombatChoreography choreography = CombatChoreographyFactory.Create(events);

            Assert.That(choreography.Outcome, Is.EqualTo(CombatOutcome.Blocked));
            Assert.That(choreography.Damage, Is.Zero);
            Assert.That(choreography.HasEffect(CombatEffectCueType.Shield), Is.True);
        }

        [Test]
        public void Create_DerivesCardEffectCuesFromResolvedEvents()
        {
            CombatEvent[] events =
            {
                new AttackRevealed(PlayerId.PlayerOne, 1, AttackMove.Basic(AttackType.Light)),
                new DefenseRevealed(PlayerId.PlayerTwo, 1, new DefenseMove(DefenseType.Block)),
                new CardEffectApplied(
                    PlayerId.PlayerOne,
                    PlayerId.PlayerTwo,
                    "bonus-01",
                    CardEffectType.BonusDamage,
                    1),
                new DamageDealt(PlayerId.PlayerOne, PlayerId.PlayerTwo, 1, 99),
                new CardEffectApplied(
                    PlayerId.PlayerOne,
                    PlayerId.PlayerOne,
                    "heal-01",
                    CardEffectType.Healing,
                    2),
                new HealthRestored(PlayerId.PlayerOne, PlayerId.PlayerOne, 2, 82)
            };

            CombatChoreography choreography = CombatChoreographyFactory.Create(events);

            Assert.That(choreography.EffectCues, Has.Count.EqualTo(2));
            Assert.That(choreography.EffectCues[0].Type, Is.EqualTo(CombatEffectCueType.BonusDamage));
            Assert.That(choreography.EffectCues[0].Amount, Is.EqualTo(1));
            Assert.That(choreography.EffectCues[1].Type, Is.EqualTo(CombatEffectCueType.Healing));
            Assert.That(choreography.EffectCues[1].Amount, Is.EqualTo(2));
            Assert.That(choreography.EffectCues[1].RemainingHealth, Is.EqualTo(82));
        }
    }
}
