using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;

namespace Game.Application.Tests;

internal sealed class InMemoryCampaignRunRepository : ICampaignRunRepository
{
    private readonly Dictionary<string, CampaignRun> runs = new(StringComparer.Ordinal);

    public int SaveCount { get; private set; }

    public void Add(string runId, CampaignRun run)
    {
        if (!runs.TryAdd(runId, run))
        {
            throw new InvalidOperationException($"Campaign run '{runId}' already exists.");
        }
    }

    public CampaignRun Get(string runId)
    {
        return runs.TryGetValue(runId, out CampaignRun? run)
            ? run
            : throw new KeyNotFoundException($"Campaign run '{runId}' does not exist.");
    }

    public void Save(string runId, CampaignRun run)
    {
        if (!runs.ContainsKey(runId))
        {
            throw new KeyNotFoundException($"Campaign run '{runId}' does not exist.");
        }

        runs[runId] = run;
        SaveCount++;
    }
}
