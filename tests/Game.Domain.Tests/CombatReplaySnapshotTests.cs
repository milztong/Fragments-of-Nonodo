using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Domain.Tests;

public sealed class CombatReplaySnapshotTests
{
    [Fact]
    public void RecordedCardAttackRestoresWithoutLiveMatchState()
    {
        var resolver = new CombatResolver();
        MatchState match = TestData.CreateMatch();
        string cardId = match.PlayerOne.Cards.Hand[0].InstanceId;
        TestData.SubmitBoth(
            match,
            TestData.PlanWithCard(cardId, 0, AttackType.Heavy, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));
        ResolutionStep original = resolver.ResolveNext(match);

        ResolutionStep restored = ResolutionStep.Restore(original.CreateSnapshot());

        Assert.Equal(original.Events.Count, restored.Events.Count);
        var attack = Assert.IsType<AttackRevealed>(restored.Events[0]);
        Assert.Equal(cardId, attack.Attack.CardInstanceId);
        Assert.Equal(AttackType.Light, attack.Attack.Type);
        Assert.Equal(BattleRules.StandardCardDamage, attack.Attack.Damage);
        Assert.Contains(restored.Events, item => item is CardEffectApplied effect &&
            effect.CardInstanceId == cardId &&
            effect.Amount == BattleRules.StandardCardDamage);
    }

    [Fact]
    public void RecordedCounterPreservesInitiativeEventsInOrder()
    {
        var resolver = new CombatResolver();
        MatchState match = TestData.CreateMatch();
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Parry));

        ResolutionStep restored = ResolutionStep.Restore(
            resolver.ResolveNext(match).CreateSnapshot());

        Assert.Collection(
            restored.Events,
            item => Assert.IsType<AttackRevealed>(item),
            item => Assert.IsType<DefenseRevealed>(item),
            item => Assert.IsType<AttackCountered>(item),
            item => Assert.IsType<InitiativeChanged>(item));
    }

    [Fact]
    public void RecordedShieldBlockPreservesDefenseCardAndOutcome()
    {
        var shield = CardDefinition.Defense(
            "shield",
            "Shield",
            DefenseType.Block,
            new[] { CardEffectDefinition.Shield() });
        CardInstance[] playerTwoDeck = TestData.CreateDeck("p2");
        playerTwoDeck[0] = new CardInstance("shield-01", shield);
        var match = new MatchState(
            new ContentVersion("test"),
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

        ResolutionStep restored = ResolutionStep.Restore(
            new CombatResolver().ResolveNext(match).CreateSnapshot());

        DefenseRevealed defense = Assert.IsType<DefenseRevealed>(restored.Events[1]);
        Assert.Equal("shield-01", defense.Defense.CardInstanceId);
        Assert.Equal(CardEffectType.Shield, Assert.Single(defense.Defense.Effects).Type);
        Assert.Contains(restored.Events, item => item is AttackBlocked);
    }

    [Fact]
    public void DrawOutcomeRoundTripsWithoutInventingWinner()
    {
        ResolutionStep restored = ResolutionStep.Restore(
            new ResolutionStepSnapshot(new CombatEventSnapshot[]
            {
                MatchEndedSnapshot.Draw()
            }));

        MatchEnded matchEnded = Assert.IsType<MatchEnded>(Assert.Single(restored.Events));
        Assert.True(matchEnded.IsDraw);
        Assert.Null(matchEnded.WinnerId);
    }
}
