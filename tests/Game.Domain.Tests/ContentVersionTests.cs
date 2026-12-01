using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Domain.Tests;

public sealed class ContentVersionTests
{
    [Fact]
    public void EqualVersionValuesUseOrdinalValueEquality()
    {
        var first = new ContentVersion("prototype-0.1");
        var second = new ContentVersion("prototype-0.1");
        var differentCase = new ContentVersion("Prototype-0.1");

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, differentCase);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyVersionIsRejected(string value)
    {
        Assert.Throws<ArgumentException>(() => new ContentVersion(value));
    }

    [Fact]
    public void MatchRetainsItsContentVersion()
    {
        MatchState match = TestData.CreateMatch();

        Assert.Equal(new ContentVersion("test-content-1"), match.ContentVersion);
    }
}
