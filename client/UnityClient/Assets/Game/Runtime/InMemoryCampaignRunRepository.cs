using System;
using System.Collections.Generic;
using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class InMemoryCampaignRunRepository : ICampaignRunRepository
    {
        private readonly Dictionary<string, CampaignRun> runs =
            new Dictionary<string, CampaignRun>(StringComparer.Ordinal);

        public void Add(string runId, CampaignRun run)
        {
            if (!runs.TryAdd(runId, run))
            {
                throw new InvalidOperationException(
                    "Campaign run '" + runId + "' already exists.");
            }
        }

        public CampaignRun Get(string runId)
        {
            if (!runs.TryGetValue(runId, out CampaignRun run))
            {
                throw new KeyNotFoundException(
                    "Campaign run '" + runId + "' does not exist.");
            }

            return run;
        }

        public void Save(string runId, CampaignRun run)
        {
            if (!runs.ContainsKey(runId))
            {
                throw new KeyNotFoundException(
                    "Campaign run '" + runId + "' does not exist.");
            }

            runs[runId] = run;
        }
    }
}
