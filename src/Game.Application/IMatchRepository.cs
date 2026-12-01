using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public interface IMatchRepository
{
    void Add(string matchId, MatchState match);

    MatchState Get(string matchId);

    void Save(string matchId, MatchState match);
}
