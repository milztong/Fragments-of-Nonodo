using System.Collections.Generic;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public sealed class CreateMatchRequest
{
    public CreateMatchRequest(
        string matchId,
        ContentVersion contentVersion,
        CharacterId playerOneCharacterId,
        IEnumerable<CardInstance> playerOneDeck,
        CharacterId playerTwoCharacterId,
        IEnumerable<CardInstance> playerTwoDeck,
        PlayerId initialAttacker,
        WeaponCombatProfile? playerOneWeapon = null,
        WeaponCombatProfile? playerTwoWeapon = null)
    {
        MatchId = matchId;
        ContentVersion = contentVersion;
        PlayerOneCharacterId = playerOneCharacterId;
        PlayerOneDeck = playerOneDeck;
        PlayerTwoCharacterId = playerTwoCharacterId;
        PlayerTwoDeck = playerTwoDeck;
        InitialAttacker = initialAttacker;
        PlayerOneWeapon = playerOneWeapon ?? WeaponCombatProfile.Neutral;
        PlayerTwoWeapon = playerTwoWeapon ?? WeaponCombatProfile.Neutral;
    }

    public string MatchId { get; }
    public ContentVersion ContentVersion { get; }
    public CharacterId PlayerOneCharacterId { get; }
    public IEnumerable<CardInstance> PlayerOneDeck { get; }
    public CharacterId PlayerTwoCharacterId { get; }
    public IEnumerable<CardInstance> PlayerTwoDeck { get; }
    public PlayerId InitialAttacker { get; }
    public WeaponCombatProfile PlayerOneWeapon { get; }
    public WeaponCombatProfile PlayerTwoWeapon { get; }
}
