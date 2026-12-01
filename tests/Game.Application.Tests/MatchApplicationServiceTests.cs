using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Application.Tests;

public sealed class MatchApplicationServiceTests
{
    private readonly InMemoryMatchRepository _repository = new();
    private readonly MatchApplicationService _service;

    public MatchApplicationServiceTests()
    {
        _service = new MatchApplicationService(_repository, new CombatResolver());
    }

    [Fact]
    public void CreateMatchStoresPlanningMatch()
    {
        MatchState match = CreateMatch();

        Assert.Same(match, _service.GetMatch("match-1"));
        Assert.Equal(MatchPhase.Planning, match.Phase);
        Assert.Equal(new ContentVersion("test-content-1"), match.ContentVersion);
    }

    [Fact]
    public void ResolveCurrentRoundReturnsCompleteEventStream()
    {
        MatchState match = CreateMatch();
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerOne,
            BasicPlan(AttackType.Light, DefenseType.Block));
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerTwo,
            BasicPlan(AttackType.Heavy, DefenseType.Block));

        RoundResolutionResult result = _service.ResolveCurrentRound("match-1");

        Assert.Equal(MatchPhase.RoundEnded, result.ResultingPhase);
        Assert.Equal(MatchPhase.RoundEnded, match.Phase);
        Assert.Contains(result.Events, item => item is RoundEnded);
        Assert.NotEmpty(result.Steps);
        Assert.All(result.Steps, step => Assert.NotEmpty(step.Events));
        Assert.Equal(
            result.Events.Count,
            result.Steps.Sum(step => step.Events.Count));
        Assert.Equal(3, _repository.SaveCount);
    }

    [Fact]
    public void ResolveCurrentRoundRejectsIncompletePlanning()
    {
        CreateMatch();

        Assert.Throws<InvalidOperationException>(() =>
            _service.ResolveCurrentRound("match-1"));
    }

    [Fact]
    public void ResolveNextExchangeReturnsOneAnimationSizedStep()
    {
        MatchState match = CreateMatch();
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerOne,
            BasicPlan(AttackType.Light, DefenseType.Block));
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerTwo,
            BasicPlan(AttackType.Heavy, DefenseType.Block));

        ResolutionStep step = _service.ResolveNextExchange("match-1");

        Assert.Equal(MatchPhase.Resolving, match.Phase);
        Assert.Collection(
            step.Events,
            item => Assert.IsType<AttackRevealed>(item),
            item => Assert.IsType<DefenseRevealed>(item),
            item => Assert.IsType<DamageDealt>(item));
        Assert.Equal(3, _repository.SaveCount);
    }

    [Fact]
    public void StartNextRoundAlternatesStarterInsideDomain()
    {
        MatchState match = CreateMatch();
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerOne,
            BasicPlan(AttackType.Light, DefenseType.Block));
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerTwo,
            BasicPlan(AttackType.Heavy, DefenseType.Block));
        _service.ResolveCurrentRound("match-1");

        _service.StartNextRound("match-1");

        Assert.Equal(MatchPhase.Planning, match.Phase);
        Assert.Equal(PlayerId.PlayerTwo, match.ActiveAttacker);
        Assert.Equal(PlayerId.PlayerTwo, match.RoundStartingAttacker);
        Assert.Equal(2, match.RoundNumber);
    }

    [Fact]
    public void ArchiveContainsCurrentStateAndPresentationReadyReplay()
    {
        CreateMatch();
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerOne,
            BasicPlan(AttackType.Light, DefenseType.Block));
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerTwo,
            BasicPlan(AttackType.Heavy, DefenseType.Block));
        RoundResolutionResult result = _service.ResolveCurrentRound("match-1");

        MatchArchive archive = _service.CreateArchive("match-1");

        Assert.Equal(MatchArchive.CurrentFormatVersion, archive.FormatVersion);
        Assert.Equal(MatchPhase.RoundEnded, archive.Match.Phase);
        Assert.Equal(result.Steps.Count, archive.Replay.Count);
        Assert.All(archive.Replay, step => Assert.Equal(1, step.RoundNumber));

        ResolutionStep replayedFirstStep = archive.Replay[0].RestoreStep();
        var attack = Assert.IsType<AttackRevealed>(replayedFirstStep.Events[0]);
        Assert.Equal(PlayerId.PlayerOne, attack.PlayerId);
        Assert.Equal(AttackType.Light, attack.Attack.Type);
        Assert.Equal(BattleRules.BaseAttackDamage, attack.Attack.Damage);
    }

    [Fact]
    public void RestoredArchiveContinuesMidResolutionAndKeepsReplayHistory()
    {
        MatchState original = CreateMatch();
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerOne,
            BasicPlan(AttackType.Light, DefenseType.Block));
        _service.SubmitPlan(
            "match-1",
            PlayerId.PlayerTwo,
            BasicPlan(AttackType.Heavy, DefenseType.Block));
        _service.ResolveNextExchange("match-1");
        MatchArchive archive = _service.CreateArchive("match-1");

        var restoredService = new MatchApplicationService(
            new InMemoryMatchRepository(),
            new CombatResolver());
        MatchState restored = restoredService.RestoreArchive(
            archive,
            snapshot => MatchState.Restore(snapshot, ResolveDefinition));
        RoundResolutionResult remainder = restoredService.ResolveCurrentRound("match-1");
        MatchArchive completed = restoredService.CreateArchive("match-1");

        Assert.NotSame(original, restored);
        Assert.Equal(MatchPhase.RoundEnded, restored.Phase);
        Assert.Equal(4, remainder.Steps.Count);
        Assert.Equal(5, completed.Replay.Count);
        Assert.Equal(95, restored.PlayerTwo.Health);
    }

    private MatchState CreateMatch()
    {
        return _service.CreateMatch(new CreateMatchRequest(
            "match-1",
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            CreateDeck("p1"),
            CharacterId.Lasswell,
            CreateDeck("p2"),
            PlayerId.PlayerOne));
    }

    private static CardInstance[] CreateDeck(string prefix)
    {
        var definition = new CardDefinition(
            $"{prefix}.light",
            $"{prefix} Light",
            AttackType.Light,
            BattleRules.StandardCardDamage);

        return Enumerable.Range(1, 20)
            .Select(index => new CardInstance($"{prefix}-{index:00}", definition))
            .ToArray();
    }

    private static PlayerPlanSubmission BasicPlan(
        AttackType attack,
        DefenseType defense)
    {
        AttackSelection[] attacks = Enumerable.Range(0, BattleRules.SlotsPerQueue)
            .Select(_ => AttackSelection.Basic(attack))
            .ToArray();
        DefenseType[] defenses = Enumerable.Repeat(defense, BattleRules.SlotsPerQueue)
            .ToArray();
        return new PlayerPlanSubmission(attacks, defenses);
    }

    private static CardDefinition ResolveDefinition(string definitionId)
    {
        return new CardDefinition(
            definitionId,
            definitionId,
            AttackType.Light,
            BattleRules.StandardCardDamage);
    }
}
