using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using Xunit;

namespace StickCardRoguelike.Content.Tests;

public sealed class CharacterRosterTests
{
    [Fact]
    public void Roster_DefinesEveryStableCharacterIdExactlyOnce()
    {
        CharacterId[] ids = Enum.GetValues<CharacterId>();

        Assert.Equal(ids.Length, CharacterRoster.All.Count);
        Assert.Equal(ids.OrderBy(id => id), CharacterRoster.All.Select(value => value.Id).OrderBy(id => id));
    }

    [Fact]
    public void EveryCharacterCanEquipItsDefaultWeaponClass()
    {
        foreach (CharacterDefinition character in CharacterRoster.All)
        {
            WeaponClassDefinition weaponClass =
                WeaponClassCatalog.BuiltIn.GetRequired(character.DefaultWeaponClassId);
            Assert.True(weaponClass.Supports(character.Id));
        }
    }
}
