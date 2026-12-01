using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatOutcome
    {
        Hit,
        Counter,
        Blocked
    }

    /// <summary>
    /// Presentation-only description of one resolved exchange. It contains no rule logic;
    /// every value is derived from the immutable event batch produced by the Domain.
    /// </summary>
    internal sealed class CombatChoreography
    {
        public CombatChoreography(
            PlayerId attacker,
            PlayerId defender,
            AttackType attackType,
            DefenseType defenseType,
            CombatOutcome outcome,
            int damage,
            IReadOnlyList<CombatEffectCue> effectCues,
            string cardDefinitionId = null)
        {
            Attacker = attacker;
            Defender = defender;
            AttackType = attackType;
            DefenseType = defenseType;
            Outcome = outcome;
            Damage = damage;
            EffectCues = effectCues ?? throw new ArgumentNullException(nameof(effectCues));
            CardDefinitionId = cardDefinitionId;
        }

        public PlayerId Attacker { get; }
        public PlayerId Defender { get; }
        public AttackType AttackType { get; }
        public DefenseType DefenseType { get; }
        public CombatOutcome Outcome { get; }
        public int Damage { get; }
        public IReadOnlyList<CombatEffectCue> EffectCues { get; }
        public string CardDefinitionId { get; }

        public bool HasEffect(CombatEffectCueType type)
        {
            return EffectCues.Any(item => item.Type == type);
        }
    }

    internal static class CombatChoreographyFactory
    {
        public static CombatChoreography Create(IReadOnlyList<CombatEvent> events)
        {
            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            AttackRevealed attack = events.OfType<AttackRevealed>().FirstOrDefault();
            DefenseRevealed defense = events.OfType<DefenseRevealed>().FirstOrDefault();
            if (attack == null || defense == null)
            {
                throw new InvalidOperationException("A combat choreography requires a revealed attack and defense.");
            }

            int statusDamage = events.OfType<StatusEffectTriggered>().Sum(item => item.Damage);
            int totalDamage = Math.Max(
                0,
                events.OfType<DamageDealt>().Sum(item => item.Amount) - statusDamage);
            CombatOutcome outcome = events.OfType<AttackCountered>().Any()
                ? CombatOutcome.Counter
                : events.OfType<AttackBlocked>().Any()
                    ? CombatOutcome.Blocked
                    : CombatOutcome.Hit;

            return new CombatChoreography(
                attack.PlayerId,
                defense.PlayerId,
                attack.Attack.Type,
                defense.Defense.Type,
                outcome,
                totalDamage,
                CombatEffectCueFactory.Create(events),
                attack.Attack.CardDefinitionId);
        }
    }
}
