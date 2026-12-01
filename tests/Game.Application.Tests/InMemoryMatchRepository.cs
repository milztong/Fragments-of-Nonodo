using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;

namespace Game.Application.Tests;

internal sealed class InMemoryMatchRepository : IMatchRepository
{
    private readonly Dictionary<string, MatchState> _matches = new(StringComparer.Ordinal);

    public int SaveCount { get; private set; }

    public void Add(string matchId, MatchState match)
    {
        if (!_matches.TryAdd(matchId, match))
        {
            throw new InvalidOperationException($"Match '{matchId}' already exists.");
        }
    }

    public MatchState Get(string matchId)
    {
        return _matches.TryGetValue(matchId, out MatchState? match)
            ? match
            : throw new KeyNotFoundException($"Match '{matchId}' was not found.");
    }

    public void Save(string matchId, MatchState match)
    {
        if (!_matches.ContainsKey(matchId))
        {
            throw new KeyNotFoundException($"Match '{matchId}' was not found.");
        }

        _matches[matchId] = match;
        SaveCount++;
    }
}
