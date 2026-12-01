using System;
using System.Collections.Generic;
using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class InMemoryMatchRepository : IMatchRepository
    {
        private readonly Dictionary<string, MatchState> matches =
            new Dictionary<string, MatchState>(StringComparer.Ordinal);

        public void Add(string matchId, MatchState match)
        {
            matches.Add(matchId, match);
        }

        public MatchState Get(string matchId)
        {
            MatchState match;
            if (!matches.TryGetValue(matchId, out match))
            {
                throw new KeyNotFoundException("Unknown match: " + matchId);
            }

            return match;
        }

        public void Save(string matchId, MatchState match)
        {
            matches[matchId] = match;
        }
    }
}
