namespace StickCardRoguelike.Domain;

public abstract class CombatEvent
{
    protected CombatEvent(string eventType)
    {
        EventType = eventType;
    }

    public string EventType { get; }
}

public sealed class AttackRevealed : CombatEvent
{
    public AttackRevealed(PlayerId playerId, int position, AttackMove attack)
        : base(nameof(AttackRevealed))
    {
        PlayerId = playerId;
        Position = position;
        Attack = attack;
    }

    public PlayerId PlayerId { get; }
    public int Position { get; }
    public AttackMove Attack { get; }
}

public sealed class DefenseRevealed : CombatEvent
{
    public DefenseRevealed(PlayerId playerId, int position, DefenseMove defense)
        : base(nameof(DefenseRevealed))
    {
        PlayerId = playerId;
        Position = position;
        Defense = defense;
    }

    public PlayerId PlayerId { get; }
    public int Position { get; }
    public DefenseMove Defense { get; }
}

public sealed class AttackCountered : CombatEvent
{
    public AttackCountered(PlayerId attackerId, PlayerId defenderId)
        : base(nameof(AttackCountered))
    {
        AttackerId = attackerId;
        DefenderId = defenderId;
    }

    public PlayerId AttackerId { get; }
    public PlayerId DefenderId { get; }
}

public sealed class AttackBlocked : CombatEvent
{
    public AttackBlocked(PlayerId attackerId, PlayerId defenderId, string cardInstanceId)
        : base(nameof(AttackBlocked))
    {
        AttackerId = attackerId;
        DefenderId = defenderId;
        CardInstanceId = cardInstanceId;
    }

    public PlayerId AttackerId { get; }
    public PlayerId DefenderId { get; }
    public string CardInstanceId { get; }
}

public sealed class DamageDealt : CombatEvent
{
    public DamageDealt(PlayerId sourceId, PlayerId targetId, int amount, int remainingHealth)
        : base(nameof(DamageDealt))
    {
        SourceId = sourceId;
        TargetId = targetId;
        Amount = amount;
        RemainingHealth = remainingHealth;
    }

    public PlayerId SourceId { get; }
    public PlayerId TargetId { get; }
    public int Amount { get; }
    public int RemainingHealth { get; }
}

public sealed class HealthRestored : CombatEvent
{
    public HealthRestored(PlayerId sourceId, PlayerId targetId, int amount, int remainingHealth)
        : base(nameof(HealthRestored))
    {
        SourceId = sourceId;
        TargetId = targetId;
        Amount = amount;
        RemainingHealth = remainingHealth;
    }

    public PlayerId SourceId { get; }
    public PlayerId TargetId { get; }
    public int Amount { get; }
    public int RemainingHealth { get; }
}

public sealed class CardEffectApplied : CombatEvent
{
    public CardEffectApplied(
        PlayerId sourceId,
        PlayerId targetId,
        string cardInstanceId,
        CardEffectType effectType,
        int amount)
        : base(nameof(CardEffectApplied))
    {
        SourceId = sourceId;
        TargetId = targetId;
        CardInstanceId = cardInstanceId;
        EffectType = effectType;
        Amount = amount;
    }

    public PlayerId SourceId { get; }
    public PlayerId TargetId { get; }
    public string CardInstanceId { get; }
    public CardEffectType EffectType { get; }
    public int Amount { get; }
}

public sealed class WeaponEffectApplied : CombatEvent
{
    public WeaponEffectApplied(
        PlayerId sourceId,
        PlayerId targetId,
        string weaponInstanceId,
        string weaponDisplayName,
        string effectId,
        WeaponEffectType effectType,
        int amount)
        : base(nameof(WeaponEffectApplied))
    {
        if (sourceId != PlayerId.PlayerOne && sourceId != PlayerId.PlayerTwo)
        {
            throw new System.ArgumentOutOfRangeException(nameof(sourceId));
        }

        if (targetId != PlayerId.PlayerOne && targetId != PlayerId.PlayerTwo)
        {
            throw new System.ArgumentOutOfRangeException(nameof(targetId));
        }

        if (!System.Enum.IsDefined(typeof(WeaponEffectType), effectType))
        {
            throw new System.ArgumentOutOfRangeException(nameof(effectType));
        }

        if (amount <= 0 || (effectType == WeaponEffectType.LifeSteal && amount > 100))
        {
            throw new System.ArgumentOutOfRangeException(nameof(amount));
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

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new System.ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}

public sealed class StatusEffectApplied : CombatEvent
{
    public StatusEffectApplied(
        PlayerId sourceId,
        PlayerId targetId,
        StatusEffectType statusType,
        int addedStacks,
        int totalStacks)
        : base(nameof(StatusEffectApplied))
    {
        ValidateParticipants(sourceId, targetId);
        if (!System.Enum.IsDefined(typeof(StatusEffectType), statusType))
        {
            throw new System.ArgumentOutOfRangeException(nameof(statusType));
        }

        if (addedStacks <= 0 || totalStacks <= 0 || addedStacks > totalStacks ||
            totalStacks > BattleRules.MaximumStatusStacks)
        {
            throw new System.ArgumentOutOfRangeException(nameof(addedStacks));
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

    private static void ValidateParticipants(PlayerId sourceId, PlayerId targetId)
    {
        if ((sourceId != PlayerId.PlayerOne && sourceId != PlayerId.PlayerTwo) ||
            (targetId != PlayerId.PlayerOne && targetId != PlayerId.PlayerTwo) ||
            sourceId == targetId)
        {
            throw new System.ArgumentException(
                "Status source and target must be different valid players.");
        }
    }
}

public sealed class StatusEffectTriggered : CombatEvent
{
    public StatusEffectTriggered(
        PlayerId sourceId,
        PlayerId targetId,
        StatusEffectType statusType,
        int damage,
        int remainingHealth,
        int remainingStacks)
        : base(nameof(StatusEffectTriggered))
    {
        ValidateParticipants(sourceId, targetId);
        if (!System.Enum.IsDefined(typeof(StatusEffectType), statusType))
        {
            throw new System.ArgumentOutOfRangeException(nameof(statusType));
        }

        if (damage <= 0 || remainingHealth < 0 || remainingStacks < 0 ||
            remainingStacks > BattleRules.MaximumStatusStacks)
        {
            throw new System.ArgumentOutOfRangeException(nameof(damage));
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

    private static void ValidateParticipants(PlayerId sourceId, PlayerId targetId)
    {
        if ((sourceId != PlayerId.PlayerOne && sourceId != PlayerId.PlayerTwo) ||
            (targetId != PlayerId.PlayerOne && targetId != PlayerId.PlayerTwo) ||
            sourceId == targetId)
        {
            throw new System.ArgumentException(
                "Status source and target must be different valid players.");
        }
    }
}

public sealed class InitiativeChanged : CombatEvent
{
    public InitiativeChanged(PlayerId previousAttackerId, PlayerId newAttackerId)
        : base(nameof(InitiativeChanged))
    {
        PreviousAttackerId = previousAttackerId;
        NewAttackerId = newAttackerId;
    }

    public PlayerId PreviousAttackerId { get; }
    public PlayerId NewAttackerId { get; }
}

public sealed class CardDiscarded : CombatEvent
{
    public CardDiscarded(PlayerId playerId, string cardInstanceId)
        : base(nameof(CardDiscarded))
    {
        PlayerId = playerId;
        CardInstanceId = cardInstanceId;
    }

    public PlayerId PlayerId { get; }
    public string CardInstanceId { get; }
}

public sealed class RoundEnded : CombatEvent
{
    public RoundEnded(RoundEndReason reason)
        : base(nameof(RoundEnded))
    {
        Reason = reason;
    }

    public RoundEndReason Reason { get; }
}

public sealed class MatchEnded : CombatEvent
{
    public MatchEnded(PlayerId winnerId)
        : this((PlayerId?)winnerId)
    {
    }

    private MatchEnded(PlayerId? winnerId)
        : base(nameof(MatchEnded))
    {
        WinnerId = winnerId;
    }

    public PlayerId? WinnerId { get; }

    public bool IsDraw => !WinnerId.HasValue;

    public static MatchEnded Draw()
    {
        return new MatchEnded(null);
    }
}
