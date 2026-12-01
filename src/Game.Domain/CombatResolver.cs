using System;
using System.Collections.Generic;

namespace StickCardRoguelike.Domain;

public sealed class CombatResolver
{
    private readonly CombatEffectResolver _effectResolver = new();
    private readonly WeaponCombatResolver _weaponResolver = new();

    public ResolutionStep ResolveNext(MatchState match)
    {
        if (match is null)
        {
            throw new ArgumentNullException(nameof(match));
        }

        if (match.Phase != MatchPhase.Resolving)
        {
            throw new InvalidOperationException("Only a resolving match can advance combat.");
        }

        PlayerState attacker = match.GetPlayer(match.ActiveAttacker);
        PlayerState defender = match.GetOpponent(match.ActiveAttacker);

        if (!attacker.HasRemainingAttack)
        {
            var roundEvents = new List<CombatEvent>();
            CompleteRound(
                match,
                RoundEndReason.ExhaustedPlayerRegainedInitiative,
                roundEvents);
            return new ResolutionStep(roundEvents);
        }

        if (defender.DefenseCursor >= BattleRules.SlotsPerQueue)
        {
            throw new InvalidOperationException("The defender has no remaining defense slot.");
        }

        int attackPosition = attacker.AttackCursor;
        int defensePosition = defender.DefenseCursor;
        AttackMove attack = attacker.GetCurrentAttack();
        DefenseMove defense = defender.GetCurrentDefense();

        var events = new List<CombatEvent>
        {
            new AttackRevealed(attacker.Id, attackPosition + 1, attack),
            new DefenseRevealed(defender.Id, defensePosition + 1, defense)
        };

        bool wasCountered = Counters(defense.Type, attack.Type);

        attacker.AdvanceAttack();
        defender.AdvanceDefense();

        if (wasCountered)
        {
            events.Add(new AttackCountered(attacker.Id, defender.Id));

            PlayerId previousAttacker = attacker.Id;
            match.ActiveAttacker = defender.Id;
            events.Add(new InitiativeChanged(previousAttacker, defender.Id));

            DiscardRevealedCards(attacker, attack, defender, defense, events);

            if (!defender.HasRemainingAttack)
            {
                CompleteRound(
                    match,
                    RoundEndReason.ExhaustedPlayerRegainedInitiative,
                    events);
            }

            return new ResolutionStep(events);
        }

        bool wasBlocked = _effectResolver.BlocksAttack(
            defense,
            attacker,
            defender,
            events);
        if (!wasBlocked)
        {
            int attackDamage = _effectResolver.ApplyAttack(
                attack,
                attacker,
                defender,
                events);
            _weaponResolver.ApplyOnHit(
                attacker.EquippedWeapon,
                attack,
                attacker,
                defender,
                attackDamage,
                events);
        }

        bool attackerWasDefeated = attacker.Health == 0;
        bool defenderWasDefeated = defender.Health == 0;

        DiscardRevealedCards(attacker, attack, defender, defense, events);

        if (attackerWasDefeated || defenderWasDefeated)
        {
            match.Phase = MatchPhase.MatchEnded;
            events.Add(attackerWasDefeated && defenderWasDefeated
                ? MatchEnded.Draw()
                : new MatchEnded(defenderWasDefeated ? attacker.Id : defender.Id));
            return new ResolutionStep(events);
        }

        if (!attacker.HasRemainingAttack)
        {
            CompleteRound(match, RoundEndReason.AttackQueueCompleted, events);
        }

        return new ResolutionStep(events);
    }

    private static void CompleteRound(
        MatchState match,
        RoundEndReason reason,
        ICollection<CombatEvent> events)
    {
        ResolveRoundEndStatuses(match.PlayerOne, match.PlayerTwo, events);
        ResolveRoundEndStatuses(match.PlayerTwo, match.PlayerOne, events);

        bool playerOneDefeated = match.PlayerOne.Health == 0;
        bool playerTwoDefeated = match.PlayerTwo.Health == 0;
        if (playerOneDefeated || playerTwoDefeated)
        {
            match.Phase = MatchPhase.MatchEnded;
            events.Add(playerOneDefeated && playerTwoDefeated
                ? MatchEnded.Draw()
                : new MatchEnded(playerOneDefeated ? PlayerId.PlayerTwo : PlayerId.PlayerOne));
            return;
        }

        match.Phase = MatchPhase.RoundEnded;
        events.Add(new RoundEnded(reason));
    }

    private static void ResolveRoundEndStatuses(
        PlayerState target,
        PlayerState source,
        ICollection<CombatEvent> events)
    {
        foreach (StatusEffectType type in new[] { StatusEffectType.Bleed, StatusEffectType.Poison })
        {
            if (target.Health == 0)
            {
                break;
            }

            int stacks = target.GetStatusStacks(type);
            if (stacks == 0)
            {
                continue;
            }

            int healthBefore = target.Health;
            target.TakeDamage(stacks);
            int actualDamage = healthBefore - target.Health;
            int remainingStacks = target.ResolveStatusAtRoundEnd(type);
            events.Add(new StatusEffectTriggered(
                source.Id,
                target.Id,
                type,
                actualDamage,
                target.Health,
                remainingStacks));
            events.Add(new DamageDealt(source.Id, target.Id, actualDamage, target.Health));
        }
    }

    private static void DiscardRevealedCards(
        PlayerState attacker,
        AttackMove attack,
        PlayerState defender,
        DefenseMove defense,
        ICollection<CombatEvent> events)
    {
        attacker.ConsumeRevealedCard(attack);
        if (attack.CardInstanceId is not null)
        {
            events.Add(new CardDiscarded(attacker.Id, attack.CardInstanceId));
        }


        defender.ConsumeRevealedCard(defense);
        if (defense.CardInstanceId is not null)
        {
            events.Add(new CardDiscarded(defender.Id, defense.CardInstanceId));
        }
    }

    public static bool Counters(DefenseType defense, AttackType attack)
    {
        return (defense == DefenseType.Parry && attack == AttackType.Light) ||
               (defense == DefenseType.Block && attack == AttackType.Heavy) ||
               (defense == DefenseType.Dodge && attack == AttackType.Class);
    }
}
