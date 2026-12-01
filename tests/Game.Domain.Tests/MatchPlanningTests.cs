using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Domain.Tests;

public sealed class MatchPlanningTests
{
    [Fact]
    public void NewMatchStartsInPlanningAndDrawsFiveCardsPerPlayer()
    {
        MatchState match = TestData.CreateMatch();

        Assert.Equal(MatchPhase.Planning, match.Phase);
        Assert.Equal(1, match.RoundNumber);
        Assert.Equal(5, match.PlayerOne.Cards.Hand.Count);
        Assert.Equal(5, match.PlayerTwo.Cards.Hand.Count);
        Assert.Equal(15, match.PlayerOne.Cards.DrawPileCount);
        Assert.Equal(15, match.PlayerTwo.Cards.DrawPileCount);
    }

    [Fact]
    public void ResolutionStartsOnlyAfterBothPlayersSubmit()
    {
        MatchState match = TestData.CreateMatch();

        match.SubmitPlan(
            PlayerId.PlayerOne,
            TestData.BasicPlan(AttackType.Light, DefenseType.Parry));

        Assert.Equal(MatchPhase.Planning, match.Phase);

        match.SubmitPlan(
            PlayerId.PlayerTwo,
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        Assert.Equal(MatchPhase.Resolving, match.Phase);
    }

    [Fact]
    public void PlayerCannotSubmitCardThatIsNotInHand()
    {
        MatchState match = TestData.CreateMatch();
        PlayerPlanSubmission plan = TestData.PlanWithCard(
            "unknown-card",
            0,
            AttackType.Light,
            DefenseType.Parry);

        Assert.Throws<InvalidOperationException>(() =>
            match.SubmitPlan(PlayerId.PlayerOne, plan));
    }

    [Fact]
    public void SameCardCannotBeAssignedToMultipleSlots()
    {
        AttackSelection[] attacks =
        {
            AttackSelection.Card("p1-01"),
            AttackSelection.Card("p1-01"),
            AttackSelection.Basic(AttackType.Light),
            AttackSelection.Basic(AttackType.Light),
            AttackSelection.Basic(AttackType.Light)
        };
        DefenseType[] defenses = Enumerable
            .Repeat(DefenseType.Parry, BattleRules.SlotsPerQueue)
            .ToArray();

        Assert.Throws<ArgumentException>(() =>
            new PlayerPlanSubmission(attacks, defenses));
    }

    [Fact]
    public void PlanRequiresExactlyFiveAttackAndDefenseSlots()
    {
        AttackSelection[] attacks =
        {
            AttackSelection.Basic(AttackType.Light)
        };
        DefenseType[] defenses = Enumerable
            .Repeat(DefenseType.Parry, BattleRules.SlotsPerQueue)
            .ToArray();

        Assert.Throws<ArgumentException>(() =>
            new PlayerPlanSubmission(attacks, defenses));
    }

    [Fact]
    public void ResolverRejectsMatchStillInPlanning()
    {
        MatchState match = TestData.CreateMatch();

        Assert.Throws<InvalidOperationException>(() =>
            new CombatResolver().ResolveNext(match));
    }

    [Fact]
    public void MatchRejectsUnknownInitialAttacker()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MatchState(
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            TestData.CreateDeck("p1"),
            CharacterId.Lasswell,
            TestData.CreateDeck("p2"),
            (PlayerId)999));
    }
}
