using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public sealed class CardEffectSnapshot
{
    public CardEffectSnapshot(CardEffectType type, int amount)
    {
        if (type != CardEffectType.DirectDamage &&
            type != CardEffectType.BonusDamage &&
            type != CardEffectType.LifeSteal &&
            type != CardEffectType.Healing &&
            type != CardEffectType.Shield)
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (type == CardEffectType.Shield && amount != 1)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (type == CardEffectType.LifeSteal && (amount == 0 || amount > 100))
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        Type = type;
        Amount = amount;
    }

    public CardEffectType Type { get; }
    public int Amount { get; }

    internal CardEffectDefinition Restore()
    {
        return Type switch
        {
            CardEffectType.DirectDamage => CardEffectDefinition.DirectDamage(Amount),
            CardEffectType.BonusDamage => CardEffectDefinition.BonusDamage(Amount),
            CardEffectType.LifeSteal => CardEffectDefinition.LifeSteal(Amount),
            CardEffectType.Healing => CardEffectDefinition.Healing(Amount),
            CardEffectType.Shield when Amount == 1 => CardEffectDefinition.Shield(),
            _ => throw new NotSupportedException($"Card effect type '{Type}' is not supported.")
        };
    }
}

public sealed class RecordedDefense
{
    public RecordedDefense(
        DefenseType type,
        IEnumerable<CardEffectSnapshot> effects,
        ActionSource source,
        string displayName,
        string? cardInstanceId,
        string? cardDefinitionId = null)
    {
        if (type != DefenseType.Parry &&
            type != DefenseType.Block &&
            type != DefenseType.Dodge)
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        if (effects is null)
        {
            throw new ArgumentNullException(nameof(effects));
        }

        CardEffectSnapshot[] effectCopy = effects.ToArray();
        if (effectCopy.Any(effect => effect is null))
        {
            throw new ArgumentException("A recorded defense cannot contain a null effect.", nameof(effects));
        }

        if (source != ActionSource.Basic && source != ActionSource.StandardCard)
        {
            throw new ArgumentOutOfRangeException(nameof(source));
        }

        if (source == ActionSource.Basic &&
            (cardInstanceId is not null || cardDefinitionId is not null || effectCopy.Length != 0))
        {
            throw new ArgumentException("A basic defense cannot contain card data.");
        }

        if (source == ActionSource.StandardCard &&
            (string.IsNullOrWhiteSpace(cardInstanceId) || effectCopy.Length == 0))
        {
            throw new ArgumentException("A card defense requires an id and effects.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("A display name is required.", nameof(displayName));
        }

        Type = type;
        Effects = new ReadOnlyCollection<CardEffectSnapshot>(effectCopy);
        Source = source;
        DisplayName = displayName;
        CardInstanceId = cardInstanceId;
        CardDefinitionId = cardDefinitionId;
    }

    public DefenseType Type { get; }
    public IReadOnlyList<CardEffectSnapshot> Effects { get; }
    public ActionSource Source { get; }
    public string DisplayName { get; }
    public string? CardInstanceId { get; }
    public string? CardDefinitionId { get; }

    internal static RecordedDefense Capture(DefenseMove defense)
    {
        return new RecordedDefense(
            defense.Type,
            defense.Effects.Select(effect => new CardEffectSnapshot(effect.Type, effect.Amount)),
            defense.Source,
            defense.DisplayName,
            defense.CardInstanceId,
            defense.CardDefinitionId);
    }

    internal DefenseMove Restore()
    {
        return DefenseMove.FromRecording(
            Type,
            Effects.Select(effect => effect.Restore()),
            Source,
            DisplayName,
            CardInstanceId,
            CardDefinitionId);
    }
}

public sealed class RecordedAttack
{
    public RecordedAttack(
        AttackType type,
        IEnumerable<CardEffectSnapshot> effects,
        ActionSource source,
        string displayName,
        string? cardInstanceId,
        string? cardDefinitionId = null)
    {
        if (type != AttackType.Light && type != AttackType.Heavy && type != AttackType.Class)
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        if (effects is null)
        {
            throw new ArgumentNullException(nameof(effects));
        }

        CardEffectSnapshot[] effectCopy = effects.ToArray();
        if (effectCopy.Length == 0 || effectCopy.Any(effect => effect is null))
        {
            throw new ArgumentException(
                "A recorded attack requires at least one valid effect.",
                nameof(effects));
        }

        if (source != ActionSource.Basic && source != ActionSource.StandardCard)
        {
            throw new ArgumentOutOfRangeException(nameof(source));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("A display name is required.", nameof(displayName));
        }

        if (source == ActionSource.Basic &&
            (cardInstanceId is not null || cardDefinitionId is not null))
        {
            throw new ArgumentException("A basic attack cannot reference a card.", nameof(cardInstanceId));
        }

        if (source == ActionSource.StandardCard && string.IsNullOrWhiteSpace(cardInstanceId))
        {
            throw new ArgumentException("A card attack requires a card instance id.", nameof(cardInstanceId));
        }

        Type = type;
        Effects = new ReadOnlyCollection<CardEffectSnapshot>(effectCopy);
        Source = source;
        DisplayName = displayName;
        CardInstanceId = cardInstanceId;
        CardDefinitionId = cardDefinitionId;
    }

    public AttackType Type { get; }
    public IReadOnlyList<CardEffectSnapshot> Effects { get; }
    public ActionSource Source { get; }
    public string DisplayName { get; }
    public string? CardInstanceId { get; }
    public string? CardDefinitionId { get; }

    internal static RecordedAttack Capture(AttackMove attack)
    {
        return new RecordedAttack(
            attack.Type,
            attack.Effects.Select(effect => new CardEffectSnapshot(effect.Type, effect.Amount)),
            attack.Source,
            attack.DisplayName,
            attack.CardInstanceId,
            attack.CardDefinitionId);
    }

    internal AttackMove Restore()
    {
        return AttackMove.FromRecording(
            Type,
            Effects.Select(effect => effect.Restore()),
            Source,
            DisplayName,
            CardInstanceId,
            null,
            CardDefinitionId);
    }
}

public abstract class CombatEventSnapshot
{
    internal abstract CombatEvent Restore();

    internal static CombatEventSnapshot Capture(CombatEvent combatEvent)
    {
        return combatEvent switch
        {
            AttackRevealed value => new AttackRevealedSnapshot(
                value.PlayerId,
                value.Position,
                RecordedAttack.Capture(value.Attack)),
            DefenseRevealed value => new DefenseRevealedSnapshot(
                value.PlayerId,
                value.Position,
                RecordedDefense.Capture(value.Defense)),
            AttackCountered value => new AttackCounteredSnapshot(
                value.AttackerId,
                value.DefenderId),
            AttackBlocked value => new AttackBlockedSnapshot(
                value.AttackerId,
                value.DefenderId,
                value.CardInstanceId),
            DamageDealt value => new DamageDealtSnapshot(
                value.SourceId,
                value.TargetId,
                value.Amount,
                value.RemainingHealth),
            HealthRestored value => new HealthRestoredSnapshot(
                value.SourceId,
                value.TargetId,
                value.Amount,
                value.RemainingHealth),
            CardEffectApplied value => new CardEffectAppliedSnapshot(
                value.SourceId,
                value.TargetId,
                value.CardInstanceId,
                value.EffectType,
                value.Amount),
            WeaponEffectApplied value => new WeaponEffectAppliedSnapshot(
                value.SourceId,
                value.TargetId,
                value.WeaponInstanceId,
                value.WeaponDisplayName,
                value.EffectId,
                value.EffectType,
                value.Amount),
            StatusEffectApplied value => new StatusEffectAppliedSnapshot(
                value.SourceId,
                value.TargetId,
                value.StatusType,
                value.AddedStacks,
                value.TotalStacks),
            StatusEffectTriggered value => new StatusEffectTriggeredSnapshot(
                value.SourceId,
                value.TargetId,
                value.StatusType,
                value.Damage,
                value.RemainingHealth,
                value.RemainingStacks),
            InitiativeChanged value => new InitiativeChangedSnapshot(
                value.PreviousAttackerId,
                value.NewAttackerId),
            CardDiscarded value => new CardDiscardedSnapshot(
                value.PlayerId,
                value.CardInstanceId),
            RoundEnded value => new RoundEndedSnapshot(value.Reason),
            MatchEnded value => value.WinnerId.HasValue
                ? new MatchEndedSnapshot(value.WinnerId.Value)
                : MatchEndedSnapshot.Draw(),
            _ => throw new NotSupportedException(
                $"Combat event '{combatEvent.GetType().Name}' cannot be recorded.")
        };
    }

    protected static void ValidatePlayerId(PlayerId playerId, string parameterName)
    {
        if (playerId != PlayerId.PlayerOne && playerId != PlayerId.PlayerTwo)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }

    protected static void ValidatePosition(int position, string parameterName)
    {
        if (position < 1 || position > BattleRules.SlotsPerQueue)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }

    protected static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}

public sealed class AttackRevealedSnapshot : CombatEventSnapshot
{
    public AttackRevealedSnapshot(PlayerId playerId, int position, RecordedAttack attack)
    {
        ValidatePlayerId(playerId, nameof(playerId));
        ValidatePosition(position, nameof(position));
        PlayerId = playerId;
        Position = position;
        Attack = attack ?? throw new ArgumentNullException(nameof(attack));
    }

    public PlayerId PlayerId { get; }
    public int Position { get; }
    public RecordedAttack Attack { get; }
    internal override CombatEvent Restore() => new AttackRevealed(PlayerId, Position, Attack.Restore());
}

public sealed class DefenseRevealedSnapshot : CombatEventSnapshot
{
    public DefenseRevealedSnapshot(PlayerId playerId, int position, RecordedDefense defense)
    {
        ValidatePlayerId(playerId, nameof(playerId));
        ValidatePosition(position, nameof(position));

        PlayerId = playerId;
        Position = position;
        Defense = defense ?? throw new ArgumentNullException(nameof(defense));
    }

    public PlayerId PlayerId { get; }
    public int Position { get; }
    public RecordedDefense Defense { get; }
    internal override CombatEvent Restore() =>
        new DefenseRevealed(PlayerId, Position, Defense.Restore());
}

public sealed class AttackCounteredSnapshot : CombatEventSnapshot
{
    public AttackCounteredSnapshot(PlayerId attackerId, PlayerId defenderId)
    {
        ValidatePlayerId(attackerId, nameof(attackerId));
        ValidatePlayerId(defenderId, nameof(defenderId));
        if (attackerId == defenderId)
        {
            throw new ArgumentException("Attacker and defender must be different players.");
        }

        AttackerId = attackerId;
        DefenderId = defenderId;
    }

    public PlayerId AttackerId { get; }
    public PlayerId DefenderId { get; }
    internal override CombatEvent Restore() => new AttackCountered(AttackerId, DefenderId);
}

public sealed class AttackBlockedSnapshot : CombatEventSnapshot
{
    public AttackBlockedSnapshot(
        PlayerId attackerId,
        PlayerId defenderId,
        string cardInstanceId)
    {
        ValidatePlayerId(attackerId, nameof(attackerId));
        ValidatePlayerId(defenderId, nameof(defenderId));
        if (attackerId == defenderId)
        {
            throw new ArgumentException("Attacker and defender must be different players.");
        }

        AttackerId = attackerId;
        DefenderId = defenderId;
        CardInstanceId = RequireText(cardInstanceId, nameof(cardInstanceId));
    }

    public PlayerId AttackerId { get; }
    public PlayerId DefenderId { get; }
    public string CardInstanceId { get; }
    internal override CombatEvent Restore() =>
        new AttackBlocked(AttackerId, DefenderId, CardInstanceId);
}

public sealed class DamageDealtSnapshot : CombatEventSnapshot
{
    public DamageDealtSnapshot(PlayerId sourceId, PlayerId targetId, int amount, int remainingHealth)
    {
        ValidatePlayerId(sourceId, nameof(sourceId));
        ValidatePlayerId(targetId, nameof(targetId));
        if (sourceId == targetId)
        {
            throw new ArgumentException("Damage source and target must be different players.");
        }

        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (remainingHealth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(remainingHealth));
        }

        SourceId = sourceId;
        TargetId = targetId;
        Amount = amount;
        RemainingHealth = remainingHealth;
    }

    public PlayerId SourceId { get; }
    public PlayerId TargetId { get; }
    public int Amount { get; }
    public int RemainingHealth { get; }
    internal override CombatEvent Restore() =>
        new DamageDealt(SourceId, TargetId, Amount, RemainingHealth);
}

public sealed class HealthRestoredSnapshot : CombatEventSnapshot
{
    public HealthRestoredSnapshot(
        PlayerId sourceId,
        PlayerId targetId,
        int amount,
        int remainingHealth)
    {
        ValidatePlayerId(sourceId, nameof(sourceId));
        ValidatePlayerId(targetId, nameof(targetId));
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (remainingHealth < 0 || remainingHealth > BattleRules.StartingHealth)
        {
            throw new ArgumentOutOfRangeException(nameof(remainingHealth));
        }

        SourceId = sourceId;
        TargetId = targetId;
        Amount = amount;
        RemainingHealth = remainingHealth;
    }

    public PlayerId SourceId { get; }
    public PlayerId TargetId { get; }
    public int Amount { get; }
    public int RemainingHealth { get; }
    internal override CombatEvent Restore() =>
        new HealthRestored(SourceId, TargetId, Amount, RemainingHealth);
}

public sealed class CardEffectAppliedSnapshot : CombatEventSnapshot
{
    public CardEffectAppliedSnapshot(
        PlayerId sourceId,
        PlayerId targetId,
        string cardInstanceId,
        CardEffectType effectType,
        int amount)
    {
        ValidatePlayerId(sourceId, nameof(sourceId));
        ValidatePlayerId(targetId, nameof(targetId));
        if (effectType != CardEffectType.DirectDamage &&
            effectType != CardEffectType.BonusDamage &&
            effectType != CardEffectType.LifeSteal &&
            effectType != CardEffectType.Healing &&
            effectType != CardEffectType.Shield)
        {
            throw new ArgumentOutOfRangeException(nameof(effectType));
        }

        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (effectType == CardEffectType.Shield && amount != 1)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (effectType == CardEffectType.LifeSteal && (amount == 0 || amount > 100))
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        SourceId = sourceId;
        TargetId = targetId;
        CardInstanceId = RequireText(cardInstanceId, nameof(cardInstanceId));
        EffectType = effectType;
        Amount = amount;
    }

    public PlayerId SourceId { get; }
    public PlayerId TargetId { get; }
    public string CardInstanceId { get; }
    public CardEffectType EffectType { get; }
    public int Amount { get; }
    internal override CombatEvent Restore() =>
        new CardEffectApplied(SourceId, TargetId, CardInstanceId, EffectType, Amount);
}

public sealed class WeaponEffectAppliedSnapshot : CombatEventSnapshot
{
    public WeaponEffectAppliedSnapshot(
        PlayerId sourceId,
        PlayerId targetId,
        string weaponInstanceId,
        string weaponDisplayName,
        string effectId,
        WeaponEffectType effectType,
        int amount)
    {
        ValidatePlayerId(sourceId, nameof(sourceId));
        ValidatePlayerId(targetId, nameof(targetId));
        if (!Enum.IsDefined(typeof(WeaponEffectType), effectType))
        {
            throw new ArgumentOutOfRangeException(nameof(effectType));
        }

        if (amount <= 0 || (effectType == WeaponEffectType.LifeSteal && amount > 100))
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        SourceId = sourceId;
        TargetId = targetId;
        WeaponInstanceId = RequireText(weaponInstanceId, nameof(weaponInstanceId));
        WeaponDisplayName = RequireText(weaponDisplayName, nameof(weaponDisplayName));
        EffectId = RequireText(effectId, nameof(effectId));
        EffectType = effectType;
        Amount = amount;
    }

    public PlayerId SourceId { get; }
    public PlayerId TargetId { get; }
    public string WeaponInstanceId { get; }
    public string WeaponDisplayName { get; }
    public string EffectId { get; }
    public WeaponEffectType EffectType { get; }
    public int Amount { get; }

    internal override CombatEvent Restore() => new WeaponEffectApplied(
        SourceId,
        TargetId,
        WeaponInstanceId,
        WeaponDisplayName,
        EffectId,
        EffectType,
        Amount);
}

public sealed class StatusEffectAppliedSnapshot : CombatEventSnapshot
{
    public StatusEffectAppliedSnapshot(
        PlayerId sourceId,
        PlayerId targetId,
        StatusEffectType statusType,
        int addedStacks,
        int totalStacks)
    {
        ValidatePlayerId(sourceId, nameof(sourceId));
        ValidatePlayerId(targetId, nameof(targetId));
        if (!Enum.IsDefined(typeof(StatusEffectType), statusType) || addedStacks <= 0 ||
            totalStacks < addedStacks || totalStacks > BattleRules.MaximumStatusStacks)
        {
            throw new ArgumentOutOfRangeException(nameof(statusType));
        }

        SourceId = sourceId;
        TargetId = targetId;
        StatusType = statusType;
        AddedStacks = addedStacks;
        TotalStacks = totalStacks;
    }

    public PlayerId SourceId { get; }
    public PlayerId TargetId { get; }
    public StatusEffectType StatusType { get; }
    public int AddedStacks { get; }
    public int TotalStacks { get; }
    internal override CombatEvent Restore() => new StatusEffectApplied(
        SourceId, TargetId, StatusType, AddedStacks, TotalStacks);
}

public sealed class StatusEffectTriggeredSnapshot : CombatEventSnapshot
{
    public StatusEffectTriggeredSnapshot(
        PlayerId sourceId,
        PlayerId targetId,
        StatusEffectType statusType,
        int damage,
        int remainingHealth,
        int remainingStacks)
    {
        ValidatePlayerId(sourceId, nameof(sourceId));
        ValidatePlayerId(targetId, nameof(targetId));
        if (!Enum.IsDefined(typeof(StatusEffectType), statusType) || damage <= 0 ||
            remainingHealth < 0 || remainingStacks < 0 ||
            remainingStacks > BattleRules.MaximumStatusStacks)
        {
            throw new ArgumentOutOfRangeException(nameof(statusType));
        }

        SourceId = sourceId;
        TargetId = targetId;
        StatusType = statusType;
        Damage = damage;
        RemainingHealth = remainingHealth;
        RemainingStacks = remainingStacks;
    }

    public PlayerId SourceId { get; }
    public PlayerId TargetId { get; }
    public StatusEffectType StatusType { get; }
    public int Damage { get; }
    public int RemainingHealth { get; }
    public int RemainingStacks { get; }
    internal override CombatEvent Restore() => new StatusEffectTriggered(
        SourceId, TargetId, StatusType, Damage, RemainingHealth, RemainingStacks);
}

public sealed class InitiativeChangedSnapshot : CombatEventSnapshot
{
    public InitiativeChangedSnapshot(PlayerId previousAttackerId, PlayerId newAttackerId)
    {
        ValidatePlayerId(previousAttackerId, nameof(previousAttackerId));
        ValidatePlayerId(newAttackerId, nameof(newAttackerId));
        if (previousAttackerId == newAttackerId)
        {
            throw new ArgumentException("Initiative must change between different players.");
        }

        PreviousAttackerId = previousAttackerId;
        NewAttackerId = newAttackerId;
    }

    public PlayerId PreviousAttackerId { get; }
    public PlayerId NewAttackerId { get; }
    internal override CombatEvent Restore() =>
        new InitiativeChanged(PreviousAttackerId, NewAttackerId);
}

public sealed class CardDiscardedSnapshot : CombatEventSnapshot
{
    public CardDiscardedSnapshot(PlayerId playerId, string cardInstanceId)
    {
        ValidatePlayerId(playerId, nameof(playerId));
        PlayerId = playerId;
        CardInstanceId = RequireText(cardInstanceId, nameof(cardInstanceId));
    }

    public PlayerId PlayerId { get; }
    public string CardInstanceId { get; }
    internal override CombatEvent Restore() => new CardDiscarded(PlayerId, CardInstanceId);
}

public sealed class RoundEndedSnapshot : CombatEventSnapshot
{
    public RoundEndedSnapshot(RoundEndReason reason)
    {
        if (reason != RoundEndReason.AttackQueueCompleted &&
            reason != RoundEndReason.ExhaustedPlayerRegainedInitiative)
        {
            throw new ArgumentOutOfRangeException(nameof(reason));
        }

        Reason = reason;
    }

    public RoundEndReason Reason { get; }
    internal override CombatEvent Restore() => new RoundEnded(Reason);
}

public sealed class MatchEndedSnapshot : CombatEventSnapshot
{
    public MatchEndedSnapshot(PlayerId winnerId)
        : this((PlayerId?)winnerId)
    {
    }

    private MatchEndedSnapshot(PlayerId? winnerId)
    {
        if (winnerId.HasValue)
        {
            ValidatePlayerId(winnerId.Value, nameof(winnerId));
        }

        WinnerId = winnerId;
    }

    public PlayerId? WinnerId { get; }

    public bool IsDraw => !WinnerId.HasValue;

    public static MatchEndedSnapshot Draw()
    {
        return new MatchEndedSnapshot(null);
    }

    internal override CombatEvent Restore() =>
        WinnerId.HasValue ? new MatchEnded(WinnerId.Value) : MatchEnded.Draw();
}

public sealed class ResolutionStepSnapshot
{
    public ResolutionStepSnapshot(IEnumerable<CombatEventSnapshot> events)
    {
        if (events is null)
        {
            throw new ArgumentNullException(nameof(events));
        }

        CombatEventSnapshot[] eventCopy = events.ToArray();
        if (eventCopy.Length == 0 || eventCopy.Any(item => item is null))
        {
            throw new ArgumentException(
                "A recorded resolution step requires at least one valid event.",
                nameof(events));
        }

        Events = new ReadOnlyCollection<CombatEventSnapshot>(eventCopy);
    }

    public IReadOnlyList<CombatEventSnapshot> Events { get; }
}
