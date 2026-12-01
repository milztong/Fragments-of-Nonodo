using System;
using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Domain.Tests;

public sealed class MatchSnapshotTests
{
    [Fact]
    public void SnapshotRestoresAPlanningMatchWithOneSubmittedPlan()
    {
        MatchState original = TestData.CreateMatch(PlayerId.PlayerTwo);
        original.SubmitPlan(
            PlayerId.PlayerOne,
            TestData.BasicPlan(AttackType.Class, DefenseType.Dodge));

        MatchState restored = Restore(original.CreateSnapshot());

        Assert.Equal(MatchPhase.Planning, restored.Phase);
        Assert.Equal(PlayerId.PlayerTwo, restored.ActiveAttacker);
        Assert.Equal(PlayerId.PlayerTwo, restored.RoundStartingAttacker);
        Assert.True(restored.PlayerOne.HasSubmittedPlan);
        Assert.False(restored.PlayerTwo.HasSubmittedPlan);
        Assert.Equal(5, restored.PlayerOne.Cards.Hand.Count);
        Assert.Equal(15, restored.PlayerOne.Cards.DrawPileCount);
    }

    [Fact]
    public void SnapshotRestoresAConsumedCardAndContinuesTheSameResolution()
    {
        var resolver = new CombatResolver();
        MatchState original = TestData.CreateMatch();
        string cardId = original.PlayerOne.Cards.Hand[0].InstanceId;
        TestData.SubmitBoth(
            original,
            TestData.PlanWithCard(cardId, 0, AttackType.Heavy, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Dodge));

        resolver.ResolveNext(original);
        MatchState restored = Restore(original.CreateSnapshot());

        Assert.Equal(98, restored.PlayerTwo.Health);
        Assert.Equal(1, restored.PlayerOne.AttackCursor);
        Assert.Equal(1, restored.PlayerTwo.DefenseCursor);
        Assert.DoesNotContain(restored.PlayerOne.Cards.Hand, card => card.InstanceId == cardId);
        Assert.Contains(restored.PlayerOne.Cards.DiscardPile, card => card.InstanceId == cardId);

        ResolutionStep continued = resolver.ResolveNext(restored);
        var reveal = Assert.IsType<AttackRevealed>(continued.Events[0]);
        Assert.Equal(2, reveal.Position);
        Assert.Equal(97, restored.PlayerTwo.Health);
    }

    [Fact]
    public void SnapshotPreservesDrawPileOrderAcrossTheNextRound()
    {
        var resolver = new CombatResolver();
        MatchState original = TestData.CreateMatch();
        TestData.SubmitBoth(
            original,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));
        while (original.Phase == MatchPhase.Resolving)
        {
            resolver.ResolveNext(original);
        }

        MatchState restored = Restore(original.CreateSnapshot());
        restored.StartNextRound();

        Assert.Equal("p1-06", restored.PlayerOne.Cards.Hand[5].InstanceId);
        Assert.Equal("p1-07", restored.PlayerOne.Cards.Hand[6].InstanceId);
        Assert.Equal("p2-06", restored.PlayerTwo.Cards.Hand[5].InstanceId);
        Assert.Equal("p2-07", restored.PlayerTwo.Cards.Hand[6].InstanceId);
    }

    [Fact]
    public void SnapshotKeepsRoundStarterSeparateFromCounterChangedInitiative()
    {
        var resolver = new CombatResolver();
        MatchState original = TestData.CreateMatch(PlayerId.PlayerTwo);
        TestData.SubmitBoth(
            original,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        resolver.ResolveNext(original);
        MatchState restored = Restore(original.CreateSnapshot());

        Assert.Equal(PlayerId.PlayerTwo, restored.RoundStartingAttacker);
        Assert.Equal(PlayerId.PlayerOne, restored.ActiveAttacker);
    }

    [Fact]
    public void SnapshotPreservesDeterministicDiscardShuffle()
    {
        var resolver = new CombatResolver();
        var original = new MatchState(
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            TestData.CreateDeck("p1", 6, AttackType.Light),
            CharacterId.Lasswell,
            TestData.CreateDeck("p2", 6, AttackType.Light),
            PlayerId.PlayerOne);
        TestData.SubmitBoth(
            original,
            TestData.PlanWithHandCards(original.PlayerOne.Cards.Hand, DefenseType.Block),
            TestData.BasicPlan(AttackType.Light, DefenseType.Block));
        while (original.Phase == MatchPhase.Resolving)
        {
            resolver.ResolveNext(original);
        }

        MatchState restored = Restore(original.CreateSnapshot());
        original.StartNextRound();
        restored.StartNextRound();

        Assert.Equal(
            original.PlayerOne.Cards.Hand.Select(card => card.InstanceId),
            restored.PlayerOne.Cards.Hand.Select(card => card.InstanceId));
        Assert.Equal(
            original.CreateSnapshot().PlayerOne.Cards.DrawPile.Select(card => card.InstanceId),
            restored.CreateSnapshot().PlayerOne.Cards.DrawPile.Select(card => card.InstanceId));
        Assert.Equal(
            original.CreateSnapshot().PlayerOne.Cards.ShuffleState,
            restored.CreateSnapshot().PlayerOne.Cards.ShuffleState);
    }

    [Fact]
    public void SnapshotRejectsUnsupportedFormatVersion()
    {
        MatchSnapshot current = TestData.CreateMatch().CreateSnapshot();

        Assert.Throws<NotSupportedException>(() => new MatchSnapshot(
            999,
            current.ContentVersion.Value,
            current.RoundNumber,
            current.Phase,
            current.ActiveAttacker,
            current.RoundStartingAttacker,
            current.PlayerOne,
            current.PlayerTwo));
    }

    private static MatchState Restore(MatchSnapshot snapshot)
    {
        return MatchState.Restore(snapshot, definitionId =>
        {
            AttackType attackType = definitionId.EndsWith(".light", StringComparison.Ordinal)
                ? AttackType.Light
                : definitionId.EndsWith(".heavy", StringComparison.Ordinal)
                    ? AttackType.Heavy
                    : AttackType.Class;
            return new CardDefinition(
                definitionId,
                definitionId,
                attackType,
                BattleRules.StandardCardDamage);
        });
    }
}
