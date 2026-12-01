using StickCardRoguelike.Domain;
using Xunit;

namespace StickCardRoguelike.Domain.Tests;

public sealed class CharacterIdCodecTests
{
    [Theory]
    [InlineData("Rain", CharacterId.Rain)]
    [InlineData("OnionKnight", CharacterId.OnionKnight)]
    [InlineData("Swordsman", CharacterId.Rain)]
    [InlineData("DarkMage", CharacterId.Lasswell)]
    public void TryParse_AcceptsCurrentIdsAndPrototypeAliases(
        string serialized,
        CharacterId expected)
    {
        Assert.True(CharacterIdCodec.TryParse(serialized, out CharacterId actual));
        Assert.Equal(expected, actual);
    }
}
