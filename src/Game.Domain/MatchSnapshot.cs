using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public sealed class CardInstanceSnapshot
{
    public CardInstanceSnapshot(string instanceId, string definitionId)
    {
        InstanceId = RequireText(instanceId, nameof(instanceId));
        DefinitionId = RequireText(definitionId, nameof(definitionId));
    }

    public string InstanceId { get; }
    public string DefinitionId { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}

public sealed class PlayerDeckSnapshot
{
    public PlayerDeckSnapshot(
        IEnumerable<CardInstanceSnapshot> drawPile,
        IEnumerable<CardInstanceSnapshot> hand,
        IEnumerable<CardInstanceSnapshot> discardPile,
        int shuffleState)
    {
        DrawPile = CopyCards(drawPile, nameof(drawPile));
        Hand = CopyCards(hand, nameof(hand));
        DiscardPile = CopyCards(discardPile, nameof(discardPile));

        CardInstanceSnapshot[] allCards = DrawPile
            .Concat(Hand)
            .Concat(DiscardPile)
            .ToArray();
        int uniqueIds = allCards
            .Select(card => card.InstanceId)
            .Distinct(StringComparer.Ordinal)
            .Count();
        if (uniqueIds != allCards.Length)
        {
            throw new ArgumentException(
                "Every card instance id in a deck snapshot must be unique.");
        }

        if (Hand.Count > BattleRules.MaximumHandSize)
        {
            throw new ArgumentException(
                "A deck snapshot cannot exceed the maximum hand size.",
                nameof(hand));
        }

        if (shuffleState == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(shuffleState));
        }

        ShuffleState = shuffleState;
    }

    public IReadOnlyList<CardInstanceSnapshot> DrawPile { get; }
    public IReadOnlyList<CardInstanceSnapshot> Hand { get; }
    public IReadOnlyList<CardInstanceSnapshot> DiscardPile { get; }
    public int ShuffleState { get; }

    private static IReadOnlyList<CardInstanceSnapshot> CopyCards(
        IEnumerable<CardInstanceSnapshot> cards,
        string parameterName)
    {
        if (cards is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        CardInstanceSnapshot[] copy = cards.ToArray();
        if (copy.Any(card => card is null))
        {
            throw new ArgumentException("A card collection cannot contain null entries.", parameterName);
        }

        return new ReadOnlyCollection<CardInstanceSnapshot>(copy);
    }
}

public sealed class AttackMoveSnapshot
{
    public AttackMoveSnapshot(
        ActionSource source,
        AttackType attackType,
        string? cardInstanceId)
    {
        ValidateAttackType(attackType);
        if (source != ActionSource.Basic && source != ActionSource.StandardCard)
        {
            throw new ArgumentOutOfRangeException(nameof(source));
        }

        if (source == ActionSource.Basic && cardInstanceId is not null)
        {
            throw new ArgumentException("A basic attack cannot reference a card.", nameof(cardInstanceId));
        }

        if (source == ActionSource.StandardCard && string.IsNullOrWhiteSpace(cardInstanceId))
        {
            throw new ArgumentException("A card attack requires a card instance id.", nameof(cardInstanceId));
        }

        Source = source;
        AttackType = attackType;
        CardInstanceId = cardInstanceId;
    }

    public ActionSource Source { get; }
    public AttackType AttackType { get; }
    public string? CardInstanceId { get; }

    private static void ValidateAttackType(AttackType attackType)
    {
        if (attackType != AttackType.Light &&
            attackType != AttackType.Heavy &&
            attackType != AttackType.Class)
        {
            throw new ArgumentOutOfRangeException(nameof(attackType));
        }
    }
}

public sealed class DefenseMoveSnapshot
{
    public DefenseMoveSnapshot(
        ActionSource source,
        DefenseType defenseType,
        string? cardInstanceId)
    {
        if (defenseType != DefenseType.Parry &&
            defenseType != DefenseType.Block &&
            defenseType != DefenseType.Dodge)
        {
            throw new ArgumentOutOfRangeException(nameof(defenseType));
        }

        if (source != ActionSource.Basic && source != ActionSource.StandardCard)
        {
            throw new ArgumentOutOfRangeException(nameof(source));
        }

        if (source == ActionSource.Basic && cardInstanceId is not null)
        {
            throw new ArgumentException("A basic defense cannot reference a card.", nameof(cardInstanceId));
        }

        if (source == ActionSource.StandardCard && string.IsNullOrWhiteSpace(cardInstanceId))
        {
            throw new ArgumentException("A card defense requires a card instance id.", nameof(cardInstanceId));
        }

        Source = source;
        DefenseType = defenseType;
        CardInstanceId = cardInstanceId;
    }

    public ActionSource Source { get; }

    public DefenseType DefenseType { get; }

    public string? CardInstanceId { get; }
}

public sealed class PlayerPlanSnapshot
{
    public PlayerPlanSnapshot(
        IEnumerable<AttackMoveSnapshot> attacks,
        IEnumerable<DefenseMoveSnapshot> defenses)
    {
        if (attacks is null)
        {
            throw new ArgumentNullException(nameof(attacks));
        }

        if (defenses is null)
        {
            throw new ArgumentNullException(nameof(defenses));
        }

        AttackMoveSnapshot[] attackCopy = attacks.ToArray();
        DefenseMoveSnapshot[] defenseCopy = defenses.ToArray();
        if (attackCopy.Length != BattleRules.SlotsPerQueue)
        {
            throw new ArgumentException(
                $"A plan snapshot requires exactly {BattleRules.SlotsPerQueue} attacks.",
                nameof(attacks));
        }

        if (defenseCopy.Length != BattleRules.SlotsPerQueue)
        {
            throw new ArgumentException(
                $"A plan snapshot requires exactly {BattleRules.SlotsPerQueue} defenses.",
                nameof(defenses));
        }

        if (attackCopy.Any(attack => attack is null))
        {
            throw new ArgumentException("Attack slots cannot be empty.", nameof(attacks));
        }

        if (defenseCopy.Any(defense => defense is null))
        {
            throw new ArgumentException("Defense slots cannot be empty.", nameof(defenses));
        }

        string[] selectedCardIds = attackCopy
            .Where(attack => attack.Source == ActionSource.StandardCard)
            .Select(attack => attack.CardInstanceId!)
            .Concat(defenseCopy
                .Where(defense => defense.Source == ActionSource.StandardCard)
                .Select(defense => defense.CardInstanceId!))
            .ToArray();
        if (selectedCardIds.Distinct(StringComparer.Ordinal).Count() != selectedCardIds.Length)
        {
            throw new ArgumentException(
                "A card instance can only occur in one saved plan slot.",
                nameof(attacks));
        }

        Attacks = new ReadOnlyCollection<AttackMoveSnapshot>(attackCopy);
        Defenses = new ReadOnlyCollection<DefenseMoveSnapshot>(defenseCopy);
    }

    public IReadOnlyList<AttackMoveSnapshot> Attacks { get; }
    public IReadOnlyList<DefenseMoveSnapshot> Defenses { get; }
}

public sealed class PlayerStateSnapshot
{
    public PlayerStateSnapshot(
        PlayerId id,
        CharacterId characterId,
        int health,
        int attackCursor,
        int defenseCursor,
        PlayerDeckSnapshot cards,
        PlayerPlanSnapshot? plan,
        WeaponCombatProfile? equippedWeapon = null,
        int successfulWeaponHits = 0,
        IEnumerable<StatusEffectSnapshot>? statusEffects = null)
    {
        if (id != PlayerId.PlayerOne && id != PlayerId.PlayerTwo)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        if (!Enum.IsDefined(typeof(CharacterId), characterId))
        {
            throw new ArgumentOutOfRangeException(nameof(characterId));
        }

        if (health < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(health));
        }

        ValidateCursor(attackCursor, nameof(attackCursor));
        ValidateCursor(defenseCursor, nameof(defenseCursor));

        Id = id;
        CharacterId = characterId;
        Health = health;
        AttackCursor = attackCursor;
        DefenseCursor = defenseCursor;
        Cards = cards ?? throw new ArgumentNullException(nameof(cards));
        Plan = plan;
        EquippedWeapon = equippedWeapon ?? WeaponCombatProfile.Neutral;
        if (successfulWeaponHits < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(successfulWeaponHits));
        }

        StatusEffectSnapshot[] statusCopy = (statusEffects ??
            Array.Empty<StatusEffectSnapshot>()).ToArray();
        if (statusCopy.Any(status => status is null) ||
            statusCopy.Select(status => status.Type).Distinct().Count() != statusCopy.Length)
        {
            throw new ArgumentException(
                "Status effects must be valid and unique by type.",
                nameof(statusEffects));
        }

        SuccessfulWeaponHits = successfulWeaponHits;
        StatusEffects = new ReadOnlyCollection<StatusEffectSnapshot>(statusCopy);
    }

    public PlayerId Id { get; }
    public CharacterId CharacterId { get; }
    public int Health { get; }
    public int AttackCursor { get; }
    public int DefenseCursor { get; }
    public PlayerDeckSnapshot Cards { get; }
    public PlayerPlanSnapshot? Plan { get; }
    public WeaponCombatProfile EquippedWeapon { get; }
    public int SuccessfulWeaponHits { get; }
    public IReadOnlyList<StatusEffectSnapshot> StatusEffects { get; }

    private static void ValidateCursor(int cursor, string parameterName)
    {
        if (cursor < 0 || cursor > BattleRules.SlotsPerQueue)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}

public sealed class MatchSnapshot
{
    public const int CurrentFormatVersion = 7;

    public MatchSnapshot(
        int formatVersion,
        string contentVersion,
        int roundNumber,
        MatchPhase phase,
        PlayerId activeAttacker,
        PlayerId roundStartingAttacker,
        PlayerStateSnapshot playerOne,
        PlayerStateSnapshot playerTwo)
    {
        if (formatVersion != CurrentFormatVersion)
        {
            throw new NotSupportedException(
                $"Match snapshot format {formatVersion} is not supported.");
        }

        if (roundNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(roundNumber));
        }

        if (phase != MatchPhase.Planning &&
            phase != MatchPhase.Resolving &&
            phase != MatchPhase.RoundEnded &&
            phase != MatchPhase.MatchEnded)
        {
            throw new ArgumentOutOfRangeException(nameof(phase));
        }

        if (activeAttacker != PlayerId.PlayerOne && activeAttacker != PlayerId.PlayerTwo)
        {
            throw new ArgumentOutOfRangeException(nameof(activeAttacker));
        }

        if (roundStartingAttacker != PlayerId.PlayerOne &&
            roundStartingAttacker != PlayerId.PlayerTwo)
        {
            throw new ArgumentOutOfRangeException(nameof(roundStartingAttacker));
        }

        ContentVersion = new ContentVersion(contentVersion);
        PlayerOne = playerOne ?? throw new ArgumentNullException(nameof(playerOne));
        PlayerTwo = playerTwo ?? throw new ArgumentNullException(nameof(playerTwo));
        if (PlayerOne.Id != PlayerId.PlayerOne || PlayerTwo.Id != PlayerId.PlayerTwo)
        {
            throw new ArgumentException("Snapshot players must occupy their matching player slots.");
        }

        FormatVersion = formatVersion;
        RoundNumber = roundNumber;
        Phase = phase;
        ActiveAttacker = activeAttacker;
        RoundStartingAttacker = roundStartingAttacker;
    }

    public int FormatVersion { get; }
    public ContentVersion ContentVersion { get; }
    public int RoundNumber { get; }
    public MatchPhase Phase { get; }
    public PlayerId ActiveAttacker { get; }
    public PlayerId RoundStartingAttacker { get; }
    public PlayerStateSnapshot PlayerOne { get; }
    public PlayerStateSnapshot PlayerTwo { get; }
}
