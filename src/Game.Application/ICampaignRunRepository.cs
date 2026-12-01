using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public interface ICampaignRunRepository
{
    void Add(string runId, CampaignRun run);

    CampaignRun Get(string runId);

    void Save(string runId, CampaignRun run);
}
