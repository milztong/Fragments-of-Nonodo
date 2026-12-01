using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Domain.Tests;

public sealed class CombatResolverTests
{
    private readonly CombatResolver _resolver = new();

    [Theory]
    [InlineData(AttackType.Light, DefenseType.Parry, true)]
    [InlineData(AttackType.Light, DefenseType.Block, false)]
    [InlineData(AttackType.Light, DefenseType.Dodge, false)]
    [InlineData(AttackType.Heavy, DefenseType.Parry, false)]
    [InlineData(AttackType.Heavy, DefenseType.Block, true)]
    [InlineData(AttackType.Heavy, DefenseType.Dodge, false)]
    [InlineData(AttackType.Class, DefenseType.Parry, false)]
    [InlineData(AttackType.Class, DefenseType.Block, false)]
    [InlineData(AttackType.Class, DefenseType.Dodge, true)]
    public void CounterMatrixMatchesRules(
        AttackType attack,
        DefenseType defense,
        bool expected)
    {
        Assert.Equal(expected, CombatResolver.Counters(defense, attack));
    }

    [Fact]
    public void HitDamagesDefenderAndKeepsInitiative()
    {
        MatchState match = CreateResolvingMatch(
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        ResolutionStep result = _resolver.ResolveNext(match);

        Assert.Equal(PlayerId.PlayerOne, match.ActiveAttacker);
        Assert.Equal(99, match.PlayerTwo.Health);
        Assert.Equal(1, match.PlayerOne.AttackCursor);
        Assert.Equal(1, match.PlayerTwo.DefenseCursor);
        Assert.Equal(0, match.PlayerTwo.AttackCursor);
        Assert.Equal(0, match.PlayerOne.DefenseCursor);
        Assert.Contains(result.Events, item => item is DamageDealt damage && damage.Amount == 1);
    }

    [Fact]
    public void RevealedStandardCardDealsTwoDamageAndMovesToDiscardPile()
    {
        MatchState match = TestData.CreateMatch();
        string cardId = match.PlayerOne.Cards.Hand[0].InstanceId;
        TestData.SubmitBoth(
            match,
            TestData.PlanWithCard(cardId, 0, AttackType.Heavy, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        ResolutionStep result = _resolver.ResolveNext(match);

        Assert.Equal(98, match.PlayerTwo.Health);
        Assert.Equal(4, match.PlayerOne.Cards.Hand.Count);
        Assert.Single(match.PlayerOne.Cards.DiscardPile);
        Assert.Contains(
            result.Events,
            item => item is CardDiscarded discarded && discarded.CardInstanceId == cardId);
        Assert.Contains(
            result.Events,
            item => item is CardEffectApplied applied &&
                    applied.CardInstanceId == cardId &&
                    applied.EffectType == CardEffectType.DirectDamage &&
                    applied.Amount == BattleRules.StandardCardDamage);
        Assert.True(
            EventIndex<CardEffectApplied>(result) < EventIndex<CardDiscarded>(result),
            "A card must resolve its effects before it enters the discard pile.");
        AttackRevealed revealed = Assert.Single(result.Events.OfType<AttackRevealed>());
        Assert.Equal(
            match.PlayerOne.Cards.DiscardPile[0].Definition.Id,
            revealed.Attack.CardDefinitionId);
    }

    [Fact]
    public void CounteredStandardCardIsAlsoDiscarded()
    {
        MatchState match = TestData.CreateMatch();
        string cardId = match.PlayerOne.Cards.Hand[0].InstanceId;
        TestData.SubmitBoth(
            match,
            TestData.PlanWithCard(cardId, 0, AttackType.Heavy, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Parry));

        ResolutionStep result = _resolver.ResolveNext(match);

        Assert.Equal(100, match.PlayerTwo.Health);
        Assert.Equal(4, match.PlayerOne.Cards.Hand.Count);
        Assert.Single(match.PlayerOne.Cards.DiscardPile);
        Assert.DoesNotContain(result.Events, item => item is CardEffectApplied);
        Assert.DoesNotContain(result.Events, item => item is DamageDealt);
        Assert.True(
            EventIndex<AttackCountered>(result) < EventIndex<CardDiscarded>(result),
            "A counter must be resolved before the countered card enters the discard pile.");
    }

    [Fact]
    public void ShieldCardBlocksExactlyOneUncounteredAttackWithoutChangingInitiative()
    {
        var shield = CardDefinition.Defense(
            "shield",
            "Shield",
            DefenseType.Block,
            new[] { CardEffectDefinition.Shield() });
        CardInstance[] playerTwoDeck = TestData.CreateDeck("p2");
        playerTwoDeck[0] = new CardInstance("shield-01", shield);
        var match = new MatchState(
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            TestData.CreateDeck("p1"),
            CharacterId.Lasswell,
            playerTwoDeck,
            PlayerId.PlayerOne);
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.PlanWithDefenseCard(
                "shield-01",
                0,
                AttackType.Light,
                DefenseType.Block));

        ResolutionStep blocked = _resolver.ResolveNext(match);
        ResolutionStep following = _resolver.ResolveNext(match);

        Assert.Equal(99, match.PlayerTwo.Health);
        Assert.Equal(PlayerId.PlayerOne, match.ActiveAttacker);
        Assert.Contains(blocked.Events, item => item is AttackBlocked);
        Assert.DoesNotContain(blocked.Events, item => item is DamageDealt);
        Assert.Contains(blocked.Events, item =>
            item is CardEffectApplied applied && applied.EffectType == CardEffectType.Shield);
        Assert.Contains(blocked.Events, item =>
            item is CardDiscarded discarded && discarded.CardInstanceId == "shield-01");
        Assert.Contains(following.Events, item => item is DamageDealt damage && damage.Amount == 1);
    }

    [Fact]
    public void MatchingDefenseTypeCountersBeforeShieldCanTrigger()
    {
        var shield = CardDefinition.Defense(
            "shield",
            "Shield",
            DefenseType.Block,
            new[] { CardEffectDefinition.Shield() });
        CardInstance[] playerTwoDeck = TestData.CreateDeck("p2");
        playerTwoDeck[0] = new CardInstance("shield-01", shield);
        var match = new MatchState(
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            TestData.CreateDeck("p1"),
            CharacterId.Lasswell,
            playerTwoDeck,
            PlayerId.PlayerOne);
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block),
            TestData.PlanWithDefenseCard(
                "shield-01",
                0,
                AttackType.Light,
                DefenseType.Block));

        ResolutionStep result = _resolver.ResolveNext(match);

        Assert.Equal(PlayerId.PlayerTwo, match.ActiveAttacker);
        Assert.Contains(result.Events, item => item is AttackCountered);
        Assert.DoesNotContain(result.Events, item => item is AttackBlocked);
        Assert.DoesNotContain(result.Events, item => item is CardEffectApplied);
        Assert.Contains(result.Events, item =>
            item is CardDiscarded discarded && discarded.CardInstanceId == "shield-01");
    }

    [Fact]
    public void CounterAdvancesOnlyParticipatingQueuesAndSwitchesInitiative()
    {
        MatchState match = CreateResolvingMatch(
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Parry));

        _resolver.ResolveNext(match);

        Assert.Equal(PlayerId.PlayerTwo, match.ActiveAttacker);
        Assert.Equal(1, match.PlayerOne.AttackCursor);
        Assert.Equal(1, match.PlayerTwo.DefenseCursor);
        Assert.Equal(0, match.PlayerTwo.AttackCursor);
        Assert.Equal(0, match.PlayerOne.DefenseCursor);
        Assert.Equal(100, match.PlayerTwo.Health);
    }

    [Fact]
    public void CounteredPlayerResumesAtNextOwnAttackAfterInitiativeReturns()
    {
        MatchState match = CreateResolvingMatch(
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Parry));

        _resolver.ResolveNext(match);
        _resolver.ResolveNext(match);

        Assert.Equal(PlayerId.PlayerOne, match.ActiveAttacker);
        Assert.Equal(1, match.PlayerOne.AttackCursor);
        Assert.Equal(1, match.PlayerOne.DefenseCursor);
        Assert.Equal(1, match.PlayerTwo.AttackCursor);
        Assert.Equal(1, match.PlayerTwo.DefenseCursor);

        ResolutionStep resumedAttack = _resolver.ResolveNext(match);
        var reveal = Assert.IsType<AttackRevealed>(resumedAttack.Events[0]);

        Assert.Equal(PlayerId.PlayerOne, reveal.PlayerId);
        Assert.Equal(2, reveal.Position);
    }

    [Fact]
    public void UncounteredFifthAttackEndsRound()
    {
        MatchState match = CreateResolvingMatch(
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        ResolveFiveSteps(match);

        Assert.Equal(MatchPhase.RoundEnded, match.Phase);
        Assert.Equal(BattleRules.SlotsPerQueue, match.PlayerOne.AttackCursor);
        Assert.Equal(BattleRules.SlotsPerQueue, match.PlayerTwo.DefenseCursor);
    }

    [Fact]
    public void CounteredFifthAttackLetsOpponentStartOwnQueue()
    {
        DefenseType[] playerTwoDefenses =
        {
            DefenseType.Block,
            DefenseType.Block,
            DefenseType.Block,
            DefenseType.Block,
            DefenseType.Parry
        };
        MatchState match = CreateResolvingMatch(
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.Plan(AttackType.Heavy, playerTwoDefenses));

        ResolveFiveSteps(match);

        Assert.Equal(MatchPhase.Resolving, match.Phase);
        Assert.Equal(PlayerId.PlayerTwo, match.ActiveAttacker);
        Assert.Equal(BattleRules.SlotsPerQueue, match.PlayerOne.AttackCursor);
        Assert.Equal(0, match.PlayerTwo.AttackCursor);
    }

    [Fact]
    public void RoundEndsWhenExhaustedPlayerRegainsInitiative()
    {
        DefenseType[] playerTwoDefenses =
        {
            DefenseType.Block,
            DefenseType.Block,
            DefenseType.Block,
            DefenseType.Block,
            DefenseType.Parry
        };
        DefenseType[] playerOneDefenses =
        {
            DefenseType.Block,
            DefenseType.Parry,
            DefenseType.Parry,
            DefenseType.Parry,
            DefenseType.Parry
        };
        MatchState match = CreateResolvingMatch(
            TestData.Plan(AttackType.Light, playerOneDefenses),
            TestData.Plan(AttackType.Heavy, playerTwoDefenses));

        ResolveFiveSteps(match);
        ResolutionStep finalStep = _resolver.ResolveNext(match);

        Assert.Equal(MatchPhase.RoundEnded, match.Phase);
        Assert.Equal(PlayerId.PlayerOne, match.ActiveAttacker);
        Assert.Contains(
            finalStep.Events,
            item => item is RoundEnded round &&
                    round.Reason == RoundEndReason.ExhaustedPlayerRegainedInitiative);
    }

    [Fact]
    public void UnrevealedCardRemainsInHandAtRoundEnd()
    {
        MatchState match = TestData.CreateMatch();
        string cardId = match.PlayerOne.Cards.Hand[0].InstanceId;
        PlayerPlanSubmission playerOnePlan = TestData.PlanWithCard(
            cardId,
            4,
            AttackType.Light,
            DefenseType.Parry);
        PlayerPlanSubmission playerTwoPlan = TestData.BasicPlan(
            AttackType.Heavy,
            DefenseType.Parry);
        TestData.SubmitBoth(match, playerOnePlan, playerTwoPlan);

        _resolver.ResolveNext(match);
        ResolveFiveSteps(match);

        Assert.Equal(MatchPhase.RoundEnded, match.Phase);
        Assert.Contains(match.PlayerOne.Cards.Hand, card => card.InstanceId == cardId);
        Assert.Empty(match.PlayerOne.Cards.DiscardPile);
    }

    [Fact]
    public void StartingNextRoundResetsQueuesDrawsTwoAndPreservesHealth()
    {
        MatchState match = CreateResolvingMatch(
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));
        ResolveFiveSteps(match);

        match.StartNextRound();

        Assert.Equal(MatchPhase.Planning, match.Phase);
        Assert.Equal(2, match.RoundNumber);
        Assert.Equal(PlayerId.PlayerTwo, match.ActiveAttacker);
        Assert.Equal(PlayerId.PlayerTwo, match.RoundStartingAttacker);
        Assert.Equal(0, match.PlayerOne.AttackCursor);
        Assert.Equal(0, match.PlayerOne.DefenseCursor);
        Assert.False(match.PlayerOne.HasSubmittedPlan);
        Assert.Equal(7, match.PlayerOne.Cards.Hand.Count);
        Assert.Equal(13, match.PlayerOne.Cards.DrawPileCount);
        Assert.Equal(95, match.PlayerTwo.Health);
    }

    [Fact]
    public void StartingLaterRoundsAlternatesBetweenBothPlayers()
    {
        PlayerPlanSubmission playerOnePlan = TestData.BasicPlan(
            AttackType.Light,
            DefenseType.Parry);
        PlayerPlanSubmission playerTwoPlan = TestData.BasicPlan(
            AttackType.Heavy,
            DefenseType.Block);
        MatchState match = CreateResolvingMatch(playerOnePlan, playerTwoPlan);

        ResolveFiveSteps(match);
        match.StartNextRound();

        Assert.Equal(PlayerId.PlayerTwo, match.RoundStartingAttacker);
        Assert.Equal(PlayerId.PlayerTwo, match.ActiveAttacker);

        TestData.SubmitBoth(match, playerOnePlan, playerTwoPlan);
        ResolveFiveSteps(match);
        match.StartNextRound();

        Assert.Equal(3, match.RoundNumber);
        Assert.Equal(PlayerId.PlayerOne, match.RoundStartingAttacker);
        Assert.Equal(PlayerId.PlayerOne, match.ActiveAttacker);
    }

    [Fact]
    public void StartingNextRoundStopsAtMaximumHandSizeWithoutRemovingOverflow()
    {
        PlayerPlanSubmission playerOnePlan = TestData.BasicPlan(
            AttackType.Light,
            DefenseType.Parry);
        PlayerPlanSubmission playerTwoPlan = TestData.BasicPlan(
            AttackType.Heavy,
            DefenseType.Block);
        MatchState match = CreateResolvingMatch(playerOnePlan, playerTwoPlan);

        ResolveFiveSteps(match);
        match.StartNextRound();
        TestData.SubmitBoth(match, playerOnePlan, playerTwoPlan);
        ResolveFiveSteps(match);
        match.StartNextRound();

        Assert.Equal(BattleRules.MaximumHandSize, match.PlayerOne.Cards.Hand.Count);
        Assert.Equal(12, match.PlayerOne.Cards.DrawPileCount);
        Assert.Equal(
            "p1-09",
            match.CreateSnapshot().PlayerOne.Cards.DrawPile[0].InstanceId);
    }

    [Fact]
    public void StartingNextRoundDrawsRemainderThenShufflesDiscardPile()
    {
        var match = new MatchState(
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            TestData.CreateDeck("p1", 6, AttackType.Light),
            CharacterId.Lasswell,
            TestData.CreateDeck("p2", 6, AttackType.Light),
            PlayerId.PlayerOne);
        TestData.SubmitBoth(
            match,
            TestData.PlanWithHandCards(match.PlayerOne.Cards.Hand, DefenseType.Block),
            TestData.BasicPlan(AttackType.Light, DefenseType.Block));
        ResolveFiveSteps(match);

        match.StartNextRound();

        Assert.Equal(2, match.PlayerOne.Cards.Hand.Count);
        Assert.Equal("p1-06", match.PlayerOne.Cards.Hand[0].InstanceId);
        Assert.StartsWith("p1-0", match.PlayerOne.Cards.Hand[1].InstanceId);
        Assert.Empty(match.PlayerOne.Cards.DiscardPile);
        Assert.Equal(4, match.PlayerOne.Cards.DrawPileCount);
    }

    private MatchState CreateResolvingMatch(
        PlayerPlanSubmission playerOnePlan,
        PlayerPlanSubmission playerTwoPlan)
    {
        MatchState match = TestData.CreateMatch();
        TestData.SubmitBoth(match, playerOnePlan, playerTwoPlan);
        return match;
    }

    private void ResolveFiveSteps(MatchState match)
    {
        for (int index = 0; index < BattleRules.SlotsPerQueue; index++)
        {
            _resolver.ResolveNext(match);
        }
    }

    private static int EventIndex<TEvent>(ResolutionStep step)
        where TEvent : CombatEvent
    {
        for (int index = 0; index < step.Events.Count; index++)
        {
            if (step.Events[index] is TEvent)
            {
                return index;
            }
        }

        return -1;
    }
}
