using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public sealed class MatchApplicationService
{
    private readonly IMatchRepository _repository;
    private readonly CombatResolver _resolver;
    private readonly IMatchReplayRepository _replayRepository;

    public MatchApplicationService(IMatchRepository repository, CombatResolver resolver)
        : this(repository, resolver, new InMemoryMatchReplayRepository())
    {
    }

    public MatchApplicationService(
        IMatchRepository repository,
        CombatResolver resolver,
        IMatchReplayRepository replayRepository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        _replayRepository = replayRepository ?? throw new ArgumentNullException(nameof(replayRepository));
    }

    public MatchState CreateMatch(CreateMatchRequest request)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        ValidateMatchId(request.MatchId);

        var match = new MatchState(
            request.ContentVersion,
            request.PlayerOneCharacterId,
            request.PlayerOneDeck,
            request.PlayerTwoCharacterId,
            request.PlayerTwoDeck,
            request.InitialAttacker,
            request.PlayerOneWeapon,
            request.PlayerTwoWeapon);

        _repository.Add(request.MatchId, match);
        _replayRepository.Create(request.MatchId);
        return match;
    }

    public void SubmitPlan(
        string matchId,
        PlayerId playerId,
        PlayerPlanSubmission submission)
    {
        MatchState match = GetMatch(matchId);
        match.SubmitPlan(playerId, submission);
        _repository.Save(matchId, match);
    }

    public RoundResolutionResult ResolveCurrentRound(string matchId)
    {
        MatchState match = GetMatch(matchId);
        if (match.Phase != MatchPhase.Resolving)
        {
            throw new InvalidOperationException("The match is not ready for resolution.");
        }

        var steps = new List<ResolutionStep>();
        int maximumExchanges = BattleRules.SlotsPerQueue * 2;

        for (int exchange = 0;
             exchange < maximumExchanges && match.Phase == MatchPhase.Resolving;
             exchange++)
        {
            ResolutionStep step = _resolver.ResolveNext(match);
            steps.Add(step);
            _replayRepository.Append(matchId, match.RoundNumber, step);
        }

        if (match.Phase == MatchPhase.Resolving)
        {
            throw new InvalidOperationException(
                "Round resolution exceeded the maximum number of exchanges.");
        }

        _repository.Save(matchId, match);
        return new RoundResolutionResult(steps.AsReadOnly(), match.Phase);
    }

    public ResolutionStep ResolveNextExchange(string matchId)
    {
        MatchState match = GetMatch(matchId);
        if (match.Phase != MatchPhase.Resolving)
        {
            throw new InvalidOperationException("The match is not ready for resolution.");
        }

        ResolutionStep step = _resolver.ResolveNext(match);
        _replayRepository.Append(matchId, match.RoundNumber, step);
        _repository.Save(matchId, match);
        return step;
    }

    public void StartNextRound(string matchId)
    {
        MatchState match = GetMatch(matchId);
        match.StartNextRound();
        _repository.Save(matchId, match);
    }

    public MatchState GetMatch(string matchId)
    {
        ValidateMatchId(matchId);
        return _repository.Get(matchId);
    }

    public MatchArchive CreateArchive(string matchId)
    {
        MatchState match = GetMatch(matchId);
        return new MatchArchive(
            MatchArchive.CurrentFormatVersion,
            matchId,
            match.CreateSnapshot(),
            _replayRepository.Get(matchId));
    }

    public MatchState RestoreArchive(
        MatchArchive archive,
        Func<MatchSnapshot, MatchState> matchRestorer)
    {
        if (archive is null)
        {
            throw new ArgumentNullException(nameof(archive));
        }

        if (matchRestorer is null)
        {
            throw new ArgumentNullException(nameof(matchRestorer));
        }

        MatchState match = matchRestorer(archive.Match)
            ?? throw new InvalidOperationException("The match restorer returned null.");
        if (!match.ContentVersion.Equals(archive.Match.ContentVersion))
        {
            throw new InvalidOperationException(
                "The restored match does not use the archive's content version.");
        }

        _repository.Add(archive.MatchId, match);
        _replayRepository.Restore(archive.MatchId, archive.Replay);
        return match;
    }

    private static void ValidateMatchId(string matchId)
    {
        if (string.IsNullOrWhiteSpace(matchId))
        {
            throw new ArgumentException("A match id is required.", nameof(matchId));
        }
    }
}
