using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StickCardRoguelike.Domain;

public sealed class PlayerPlanSubmission
{
    private readonly AttackSelection[] _attacks;
    private readonly DefenseSelection[] _defenses;

    public PlayerPlanSubmission(AttackSelection[] attacks, DefenseType[] defenses)
        : this(
            attacks,
            defenses is null
                ? throw new ArgumentNullException(nameof(defenses))
                : Array.ConvertAll(defenses, DefenseSelection.Basic))
    {
    }

    public PlayerPlanSubmission(AttackSelection[] attacks, DefenseSelection[] defenses)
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
                $"A submission requires exactly {BattleRules.SlotsPerQueue} attacks.",
                nameof(attacks));
        }

        if (defenses.Length != BattleRules.SlotsPerQueue)
        {
            throw new ArgumentException(
                $"A submission requires exactly {BattleRules.SlotsPerQueue} defenses.",
                nameof(defenses));
        }

        if (Array.Exists(attacks, attack => attack is null))
        {
            throw new ArgumentException("Attack slots cannot be empty.", nameof(attacks));
        }

        var selectedCardIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (AttackSelection attack in attacks)
        {
            if (attack.Kind == AttackSelectionKind.Card &&
                !selectedCardIds.Add(attack.CardInstanceId!))
            {
                throw new ArgumentException(
                    "A card instance can only be assigned to one attack slot.",
                    nameof(attacks));
            }
        }

        foreach (DefenseSelection defense in defenses)
        {
            if (defense is null)
            {
                throw new ArgumentException("Defense slots cannot be empty.", nameof(defenses));
            }

            if (defense.Kind == DefenseSelectionKind.Card &&
                !selectedCardIds.Add(defense.CardInstanceId!))
            {
                throw new ArgumentException(
                    "A card instance can only be assigned to one plan slot.",
                    nameof(defenses));
            }
        }

        _attacks = (AttackSelection[])attacks.Clone();
        _defenses = (DefenseSelection[])defenses.Clone();
        Attacks = new ReadOnlyCollection<AttackSelection>(_attacks);
        Defenses = new ReadOnlyCollection<DefenseSelection>(_defenses);
    }

    public IReadOnlyList<AttackSelection> Attacks { get; }

    public IReadOnlyList<DefenseSelection> Defenses { get; }

    internal AttackSelection GetAttack(int zeroBasedPosition)
    {
        return _attacks[zeroBasedPosition];
    }

    internal DefenseSelection GetDefense(int zeroBasedPosition)
    {
        return _defenses[zeroBasedPosition];
    }
}
