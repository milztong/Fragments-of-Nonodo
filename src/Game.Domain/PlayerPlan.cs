using System;
using System.Linq;

namespace StickCardRoguelike.Domain;

public sealed class PlayerPlan
{
    private readonly AttackMove[] _attacks;
    private readonly DefenseMove[] _defenses;

    internal PlayerPlan(AttackMove[] attacks, DefenseMove[] defenses)
    {
        if (attacks is null)
        {
            throw new ArgumentNullException(nameof(attacks));
        }

        if (defenses is null)
        {
            throw new ArgumentNullException(nameof(defenses));
        }

        if (attacks.Length != BattleRules.SlotsPerQueue)
        {
            throw new ArgumentException(
                $"A plan requires exactly {BattleRules.SlotsPerQueue} attacks.",
                nameof(attacks));
        }

        if (defenses.Length != BattleRules.SlotsPerQueue)
        {
            throw new ArgumentException(
                $"A plan requires exactly {BattleRules.SlotsPerQueue} defenses.",
                nameof(defenses));
        }

        if (Array.Exists(attacks, attack => attack is null))
        {
            throw new ArgumentException("Attack slots cannot be empty.", nameof(attacks));
        }

        if (Array.Exists(defenses, defense => defense is null))
        {
            throw new ArgumentException("Defense slots cannot be empty.", nameof(defenses));
        }

        _attacks = (AttackMove[])attacks.Clone();
        _defenses = (DefenseMove[])defenses.Clone();
    }

    public AttackMove GetAttack(int zeroBasedPosition)
    {
        return _attacks[ValidatePosition(zeroBasedPosition)];
    }

    public DefenseMove GetDefense(int zeroBasedPosition)
    {
        return _defenses[ValidatePosition(zeroBasedPosition)];
    }

    internal PlayerPlanSnapshot CreateSnapshot()
    {
        return new PlayerPlanSnapshot(
            _attacks.Select(attack => new AttackMoveSnapshot(
                attack.Source,
                attack.Type,
                attack.CardInstanceId)),
            _defenses.Select(defense => new DefenseMoveSnapshot(
                defense.Source,
                defense.Type,
                defense.CardInstanceId)));
    }

    internal static PlayerPlan Restore(
        PlayerPlanSnapshot snapshot,
        PlayerDeckState cards)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        if (cards is null)
        {
            throw new ArgumentNullException(nameof(cards));
        }

        AttackMove[] attacks = snapshot.Attacks
            .Select(attack => attack.Source == ActionSource.Basic
                ? AttackMove.Basic(attack.AttackType)
                : RestoreCardAttack(attack, cards))
            .ToArray();
        DefenseMove[] defenses = snapshot.Defenses
            .Select(defense => defense.Source == ActionSource.Basic
                ? new DefenseMove(defense.DefenseType)
                : RestoreCardDefense(defense, cards))
            .ToArray();
        return new PlayerPlan(attacks, defenses);
    }

    private static DefenseMove RestoreCardDefense(
        DefenseMoveSnapshot snapshot,
        PlayerDeckState cards)
    {
        CardInstance card = cards.GetCard(snapshot.CardInstanceId!);
        if (card.Definition.DefenseType != snapshot.DefenseType)
        {
            throw new InvalidOperationException(
                $"Card '{card.InstanceId}' no longer matches its saved defense type.");
        }

        return DefenseMove.FromCard(card);
    }

    private static AttackMove RestoreCardAttack(
        AttackMoveSnapshot snapshot,
        PlayerDeckState cards)
    {
        CardInstance card = cards.GetCard(snapshot.CardInstanceId!);
        if (card.Definition.AttackType != snapshot.AttackType)
        {
            throw new InvalidOperationException(
                $"Card '{card.InstanceId}' no longer matches its saved attack type.");
        }

        return AttackMove.FromCard(card);
    }

    private static int ValidatePosition(int position)
    {
        if (position < 0 || position >= BattleRules.SlotsPerQueue)
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }

        return position;
    }
}
