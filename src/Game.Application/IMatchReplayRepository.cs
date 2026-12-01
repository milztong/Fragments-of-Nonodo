using System.Collections.Generic;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public interface IMatchReplayRepository
{
    void Create(string matchId);

    void Append(string matchId, int roundNumber, ResolutionStep step);

    IReadOnlyList<RecordedResolutionStep> Get(string matchId);

    void Restore(string matchId, IReadOnlyList<RecordedResolutionStep> replay);
}
