using System;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Immutable presentation loadout for one battle. It deliberately stores only validated
    /// visuals; generated sprite ownership remains with the importing boundary.
    /// </summary>
    internal sealed class WeaponVisualLoadout
    {
        public WeaponVisualLoadout(
            WeaponVisualSpec playerOneWeapon,
            WeaponVisualSpec playerTwoWeapon)
        {
            PlayerOneWeapon = playerOneWeapon ??
                throw new ArgumentNullException(nameof(playerOneWeapon));
            PlayerTwoWeapon = playerTwoWeapon ??
                throw new ArgumentNullException(nameof(playerTwoWeapon));
        }

        public WeaponVisualSpec PlayerOneWeapon { get; }
        public WeaponVisualSpec PlayerTwoWeapon { get; }

        public static WeaponVisualLoadout ForCharacters(
            CharacterId playerOneCharacterId,
            CharacterId playerTwoCharacterId)
        {
            return new WeaponVisualLoadout(
                WeaponVisualCatalog.ForCharacter(playerOneCharacterId),
                WeaponVisualCatalog.ForCharacter(playerTwoCharacterId));
        }

        public void ValidateFor(
            CharacterId playerOneCharacterId,
            CharacterId playerTwoCharacterId)
        {
            ValidateWeapon(PlayerOneWeapon, playerOneCharacterId, PlayerId.PlayerOne);
            ValidateWeapon(PlayerTwoWeapon, playerTwoCharacterId, PlayerId.PlayerTwo);
        }

        private static void ValidateWeapon(
            WeaponVisualSpec weapon,
            CharacterId characterId,
            PlayerId playerId)
        {
            WeaponClassDefinition weaponClass = RuntimeWeaponClassCatalog.Current.GetRequired(
                weapon.WeaponClassId);
            if (!weaponClass.Supports(characterId))
            {
                throw new InvalidOperationException(
                    playerId + " cannot equip weapon class '" + weapon.WeaponClassId.Value +
                    "' because it is not compatible with " + characterId + ".");
            }
        }
    }
}
