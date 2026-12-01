using System;
using System.Collections.Generic;

namespace StickCardRoguelike.Domain;

public sealed class MatchState
{
    public MatchState(
        ContentVersion contentVersion,
        CharacterId playerOneCharacterId,
        IEnumerable<CardInstance> playerOneDeck,
        CharacterId playerTwoCharacterId,
        IEnumerable<CardInstance> playerTwoDeck,
        PlayerId initialAttacker,
        WeaponCombatProfile? playerOneWeapon = null,
        WeaponCombatProfile? playerTwoWeapon = null)
    {
        ContentVersion = contentVersion ?? throw new ArgumentNullException(nameof(contentVersion));
        ValidateCharacterId(playerOneCharacterId, nameof(playerOneCharacterId));
        ValidateCharacterId(playerTwoCharacterId, nameof(playerTwoCharacterId));
        ValidatePlayerId(initialAttacker, nameof(initialAttacker));

        PlayerOne = new PlayerState(
            PlayerId.PlayerOne,
            playerOneCharacterId,
            playerOneDeck,
            playerOneWeapon ?? WeaponCombatProfile.Neutral);
        PlayerTwo = new PlayerState(
            PlayerId.PlayerTwo,
            playerTwoCharacterId,
            playerTwoDeck,
            playerTwoWeapon ?? WeaponCombatProfile.Neutral);
        ActiveAttacker = initialAttacker;
        RoundStartingAttacker = initialAttacker;
        Phase = MatchPhase.Planning;
        RoundNumber = 1;
    }

    private MatchState(
        MatchSnapshot snapshot,
        Func<string, CardDefinition> definitionResolver)
    {
        ContentVersion = snapshot.ContentVersion;
        PlayerOne = PlayerState.Restore(snapshot.PlayerOne, definitionResolver);
        PlayerTwo = PlayerState.Restore(snapshot.PlayerTwo, definitionResolver);
        ActiveAttacker = snapshot.ActiveAttacker;
        RoundStartingAttacker = snapshot.RoundStartingAttacker;
        Phase = snapshot.Phase;
        RoundNumber = snapshot.RoundNumber;

        ValidateRestoredState();
    }

    public ContentVersion ContentVersion { get; }
    public PlayerState PlayerOne { get; }
    public PlayerState PlayerTwo { get; }
    public PlayerId ActiveAttacker { get; internal set; }
    public PlayerId RoundStartingAttacker { get; private set; }
    public MatchPhase Phase { get; internal set; }
    public int RoundNumber { get; private set; }

    public MatchSnapshot CreateSnapshot()
    {
        return new MatchSnapshot(
            MatchSnapshot.CurrentFormatVersion,
            ContentVersion.Value,
            RoundNumber,
            Phase,
            ActiveAttacker,
            RoundStartingAttacker,
            PlayerOne.CreateSnapshot(),
            PlayerTwo.CreateSnapshot());
    }

    public static MatchState Restore(
        MatchSnapshot snapshot,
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

        return new MatchState(snapshot, definitionResolver);
    }

    public void SubmitPlan(PlayerId playerId, PlayerPlanSubmission submission)
    {
        if (Phase != MatchPhase.Planning)
        {
            throw new InvalidOperationException("Plans can only be submitted during planning.");
        }

        GetPlayer(playerId).SubmitPlan(submission);

        if (PlayerOne.HasSubmittedPlan && PlayerTwo.HasSubmittedPlan)
        {
            Phase = MatchPhase.Resolving;
        }
    }

    public void StartNextRound()
    {
        if (Phase != MatchPhase.RoundEnded)
        {
            throw new InvalidOperationException("A new round can only start after the previous round ended.");
        }

        PlayerOne.PrepareNextRound();
        PlayerTwo.PrepareNextRound();
        RoundStartingAttacker = GetOpponentId(RoundStartingAttacker);
        ActiveAttacker = RoundStartingAttacker;
        RoundNumber++;
        Phase = MatchPhase.Planning;
    }

    public PlayerState GetPlayer(PlayerId playerId)
    {
        return playerId switch
        {
            PlayerId.PlayerOne => PlayerOne,
            PlayerId.PlayerTwo => PlayerTwo,
            _ => throw new ArgumentOutOfRangeException(nameof(playerId))
        };
    }

    public PlayerState GetOpponent(PlayerId playerId)
    {
        return playerId switch
        {
            PlayerId.PlayerOne => PlayerTwo,
            PlayerId.PlayerTwo => PlayerOne,
            _ => throw new ArgumentOutOfRangeException(nameof(playerId))
        };
    }

    private static void ValidateCharacterId(CharacterId characterId, string parameterName)
    {
        if (!Enum.IsDefined(typeof(CharacterId), characterId))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }

    private static void ValidatePlayerId(PlayerId playerId, string parameterName)
    {
        if (playerId != PlayerId.PlayerOne && playerId != PlayerId.PlayerTwo)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }

    private static PlayerId GetOpponentId(PlayerId playerId)
    {
        return playerId == PlayerId.PlayerOne
            ? PlayerId.PlayerTwo
            : PlayerId.PlayerOne;
    }

    private void ValidateRestoredState()
    {
        bool playerOnePlanned = PlayerOne.HasSubmittedPlan;
        bool playerTwoPlanned = PlayerTwo.HasSubmittedPlan;

        ValidatePlayerId(RoundStartingAttacker, nameof(RoundStartingAttacker));

        if (Phase == MatchPhase.Planning && ActiveAttacker != RoundStartingAttacker)
        {
            throw new InvalidOperationException(
                "The active attacker must match the round starter during planning.");
        }

        if (Phase == MatchPhase.Planning && playerOnePlanned && playerTwoPlanned)
        {
            throw new InvalidOperationException(
                "A planning snapshot cannot contain two submitted plans.");
        }

        if (Phase == MatchPhase.Planning &&
            (PlayerOne.AttackCursor != 0 ||
             PlayerOne.DefenseCursor != 0 ||
             PlayerTwo.AttackCursor != 0 ||
             PlayerTwo.DefenseCursor != 0))
        {
            throw new InvalidOperationException(
                "Queue cursors must be at their starting positions during planning.");
        }

        if (Phase != MatchPhase.Planning && (!playerOnePlanned || !playerTwoPlanned))
        {
            throw new InvalidOperationException(
                "A resolved match phase requires plans from both players.");
        }

        if ((!playerOnePlanned && (PlayerOne.AttackCursor != 0 || PlayerOne.DefenseCursor != 0)) ||
            (!playerTwoPlanned && (PlayerTwo.AttackCursor != 0 || PlayerTwo.DefenseCursor != 0)))
        {
            throw new InvalidOperationException(
                "A player without a plan cannot have advanced queue cursors.");
        }
    }
}
