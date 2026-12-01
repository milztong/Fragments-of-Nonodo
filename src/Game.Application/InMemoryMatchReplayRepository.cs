using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public sealed class InMemoryMatchReplayRepository : IMatchReplayRepository
{
    private readonly Dictionary<string, List<RecordedResolutionStep>> _replays =
        new(StringComparer.Ordinal);

    public void Create(string matchId)
    {
        ValidateMatchId(matchId);
        if (!_replays.TryAdd(matchId, new List<RecordedResolutionStep>()))
        {
            throw new InvalidOperationException($"Replay for match '{matchId}' already exists.");
        }
    }

    public void Append(string matchId, int roundNumber, ResolutionStep step)
    {
        List<RecordedResolutionStep> replay = GetMutable(matchId);
        replay.Add(new RecordedResolutionStep(
            roundNumber,
            (step ?? throw new ArgumentNullException(nameof(step))).CreateSnapshot()));
    }

    public IReadOnlyList<RecordedResolutionStep> Get(string matchId)
    {
        return new ReadOnlyCollection<RecordedResolutionStep>(GetMutable(matchId).ToArray());
    }

    public void Restore(string matchId, IReadOnlyList<RecordedResolutionStep> replay)
    {
        ValidateMatchId(matchId);
        if (replay is null)
        {
            throw new ArgumentNullException(nameof(replay));
        }

        if (!_replays.TryAdd(matchId, replay.ToList()))
        {
            throw new InvalidOperationException($"Replay for match '{matchId}' already exists.");
        }
    }

    private List<RecordedResolutionStep> GetMutable(string matchId)
    {
        ValidateMatchId(matchId);
        return _replays.TryGetValue(matchId, out List<RecordedResolutionStep>? replay)
            ? replay
            : throw new KeyNotFoundException($"Replay for match '{matchId}' was not found.");
    }

    private static void ValidateMatchId(string matchId)
    {
        if (string.IsNullOrWhiteSpace(matchId))
        {
            throw new ArgumentException("A match id is required.", nameof(matchId));
        }
    }
}
