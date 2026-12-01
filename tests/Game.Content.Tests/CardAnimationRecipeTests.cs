using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using Xunit;

namespace StickCardRoguelike.Content.Tests;

public sealed class CardAnimationRecipeTests
{
    [Fact]
    public void RecipeRequiresExactlyThreeClips()
    {
        CardAnimationClipReference clip = Clip("3atk");

        Assert.Throws<ArgumentException>(() => new CardAnimationRecipe(
            "rain.light.test",
            CharacterId.Rain,
            CardAnimationRecipeStatus.SourceSelected,
            new[] { clip, clip }));
        Assert.Throws<ArgumentException>(() => new CardAnimationRecipe(
            "rain.light.test",
            CharacterId.Rain,
            CardAnimationRecipeStatus.SourceSelected,
            new[] { clip, clip, clip, clip }));
    }

    [Fact]
    public void ContentCatalogRejectsRecipeForUnknownCard()
    {
        var card = new CardDefinition("known", "Known", AttackType.Light, 2);
        var deck = new DeckDefinition(
            "deck",
            new[] { new DeckCardEntry(card.Id, 1) });
        var recipe = new CardAnimationRecipe(
            "missing",
            CharacterId.Rain,
            CardAnimationRecipeStatus.SourceSelected,
            new[] { Clip("2move"), Clip("3atk"), Clip("3atk") });

        Assert.Throws<ArgumentException>(() => new GameContentCatalog(
            new ContentVersion("test"),
            new[] { card },
            new[] { deck },
            cardAnimationRecipes: new CardAnimationRecipeCatalog(new[] { recipe })));
    }

    [Fact]
    public void RecipeValidatesAuthoredContactMetadata()
    {
        CardAnimationClipReference clip = Clip("3atk");

        Assert.Throws<ArgumentException>(() => new CardAnimationRecipe(
            "rain.light.test",
            CharacterId.Rain,
            CardAnimationRecipeStatus.SourceSelected,
            new[] { clip, clip, clip },
            new[] { 0.4f, 0.3f }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CardAnimationRecipe(
            "rain.light.test",
            CharacterId.Rain,
            CardAnimationRecipeStatus.SourceSelected,
            new[] { clip, clip, clip },
            new[] { 0.3f },
            0f));

        var recipe = new CardAnimationRecipe(
            "rain.light.test",
            CharacterId.Rain,
            CardAnimationRecipeStatus.SourceSelected,
            new[] { clip, clip, clip },
            new[] { 0.1f, 0.43f, 0.77f },
            1.9f);

        Assert.Equal(new[] { 0.1f, 0.43f, 0.77f }, recipe.ContactTimes);
        Assert.Equal(1.9f, recipe.ContactSpacing);
    }

    private static CardAnimationClipReference Clip(string key) =>
        new("100000102", "Rain", key);
}
