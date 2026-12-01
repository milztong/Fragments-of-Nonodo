using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public sealed class PlayerState
{
    private readonly Dictionary<StatusEffectType, int> statuses = new();
    internal PlayerState(
        PlayerId id,
        CharacterId characterId,
        IEnumerable<CardInstance> orderedDeck,
        WeaponCombatProfile equippedWeapon)
    {
        Id = id;
        CharacterId = characterId;
        EquippedWeapon = equippedWeapon ?? throw new ArgumentNullException(nameof(equippedWeapon));
        Cards = new PlayerDeckState(orderedDeck);
        Cards.Draw(BattleRules.InitialHandSize, BattleRules.MaximumHandSize);
        Health = BattleRules.StartingHealth;
    }

    private PlayerState(
        PlayerStateSnapshot snapshot,
        Func<string, CardDefinition> definitionResolver)
    {
        Id = snapshot.Id;
        CharacterId = snapshot.CharacterId;
        EquippedWeapon = snapshot.EquippedWeapon;
        Health = snapshot.Health;
        SuccessfulWeaponHits = snapshot.SuccessfulWeaponHits;
        foreach (StatusEffectSnapshot status in snapshot.StatusEffects)
        {
            statuses.Add(status.Type, status.Stacks);
        }
        AttackCursor = snapshot.AttackCursor;
        DefenseCursor = snapshot.DefenseCursor;
        Cards = PlayerDeckState.Restore(snapshot.Cards, definitionResolver);
        Plan = snapshot.Plan is null
            ? null
            : PlayerPlan.Restore(snapshot.Plan, Cards);
    }

    public PlayerId Id { get; }
    public CharacterId CharacterId { get; }
    public WeaponCombatProfile EquippedWeapon { get; }
    public int Health { get; private set; }
    public int AttackCursor { get; private set; }
    public int DefenseCursor { get; private set; }
    public int SuccessfulWeaponHits { get; private set; }
    public IReadOnlyDictionary<StatusEffectType, int> Statuses =>
        new ReadOnlyDictionary<StatusEffectType, int>(statuses);
    public bool HasSubmittedPlan => Plan is not null;
    public PlayerDeckState Cards { get; }
    public bool HasRemainingAttack => AttackCursor < BattleRules.SlotsPerQueue;

    internal PlayerPlan? Plan { get; private set; }

    internal PlayerStateSnapshot CreateSnapshot()
    {
        return new PlayerStateSnapshot(
            Id,
            CharacterId,
            Health,
            AttackCursor,
            DefenseCursor,
            Cards.CreateSnapshot(),
            Plan?.CreateSnapshot(),
            EquippedWeapon,
            SuccessfulWeaponHits,
            statuses.Select(status => new StatusEffectSnapshot(status.Key, status.Value)));
    }

    internal static PlayerState Restore(
        PlayerStateSnapshot snapshot,
        Func<string, CardDefinition> definitionResolver)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        if (definitionResolver is null)
        {
            throw new ArgumentNullException(nameof(definitionResolver));
        }

        return new PlayerState(snapshot, definitionResolver);
    }

    internal void SubmitPlan(PlayerPlanSubmission submission)
    {
        if (submission is null)
        {
            throw new ArgumentNullException(nameof(submission));
        }

        if (HasSubmittedPlan)
        {
            throw new InvalidOperationException("The player has already submitted a plan.");
        }

        var attacks = new AttackMove[BattleRules.SlotsPerQueue];
        var defenses = new DefenseMove[BattleRules.SlotsPerQueue];

        for (int index = 0; index < BattleRules.SlotsPerQueue; index++)
        {
            AttackSelection selection = submission.GetAttack(index);
            attacks[index] = selection.Kind switch
            {
                AttackSelectionKind.Basic => AttackMove.Basic(selection.BasicAttackType),
                AttackSelectionKind.Card => AttackMove.FromCard(
                    Cards.GetCardInHand(selection.CardInstanceId!)),
                _ => throw new InvalidOperationException("Unknown attack selection kind.")
            };

            DefenseSelection defenseSelection = submission.GetDefense(index);
            defenses[index] = defenseSelection.Kind switch
            {
                DefenseSelectionKind.Basic => new DefenseMove(defenseSelection.BasicDefenseType),
                DefenseSelectionKind.Card => DefenseMove.FromCard(
                    Cards.GetCardInHand(defenseSelection.CardInstanceId!)),
                _ => throw new InvalidOperationException("Unknown defense selection kind.")
            };
        }

        Plan = new PlayerPlan(attacks, defenses);
    }

    internal AttackMove GetCurrentAttack()
    {
        return RequirePlan().GetAttack(AttackCursor);
    }

    internal DefenseMove GetCurrentDefense()
    {
        return RequirePlan().GetDefense(DefenseCursor);
    }

    internal void ConsumeRevealedCard(AttackMove attack)
    {
        if (attack.Source == ActionSource.StandardCard)
        {
            Cards.DiscardFromHand(attack.CardInstanceId!);
        }
    }

    internal void ConsumeRevealedCard(DefenseMove defense)
    {
        if (defense.Source == ActionSource.StandardCard)
        {
            Cards.DiscardFromHand(defense.CardInstanceId!);
        }
    }

    internal void AdvanceAttack()
    {
        if (!HasRemainingAttack)
        {
            throw new InvalidOperationException("The attack queue is already exhausted.");
        }

        AttackCursor++;
    }

    internal void AdvanceDefense()
    {
        if (DefenseCursor >= BattleRules.SlotsPerQueue)
        {
            throw new InvalidOperationException("The defense queue is already exhausted.");
        }

        DefenseCursor++;
    }

    internal void TakeDamage(int damage)
    {
        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage));
        }

        Health = Math.Max(0, Health - damage);
    }

    internal int RestoreHealth(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        int previousHealth = Health;
        Health = Math.Min(BattleRules.StartingHealth, checked(Health + amount));
        return Health - previousHealth;
    }

    internal int RecordSuccessfulWeaponHit()
    {
        SuccessfulWeaponHits = checked(SuccessfulWeaponHits + 1);
        return SuccessfulWeaponHits;
    }

    internal int AddStatus(StatusEffectType type, int stacks)
    {
        if (!Enum.IsDefined(typeof(StatusEffectType), type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        if (stacks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stacks));
        }

        statuses.TryGetValue(type, out int current);
        int updated = Math.Min(BattleRules.MaximumStatusStacks, checked(current + stacks));
        statuses[type] = updated;
        return updated;
    }

    internal int GetStatusStacks(StatusEffectType type)
    {
        return statuses.TryGetValue(type, out int stacks) ? stacks : 0;
    }

    internal int ResolveStatusAtRoundEnd(StatusEffectType type)
    {
        int stacks = GetStatusStacks(type);
        if (stacks == 0)
        {
            return 0;
        }

        int remaining = type == StatusEffectType.Poison ? stacks - 1 : 0;
        if (remaining == 0)
        {
            statuses.Remove(type);
        }
        else
        {
            statuses[type] = remaining;
        }

        return remaining;
    }

    internal void PrepareNextRound()
    {
        Plan = null;
        AttackCursor = 0;
        DefenseCursor = 0;
        Cards.Draw(BattleRules.CardsDrawnPerRound, BattleRules.MaximumHandSize);
    }

    private PlayerPlan RequirePlan()
    {
        return Plan ?? throw new InvalidOperationException("The player has not submitted a plan.");
    }
}
