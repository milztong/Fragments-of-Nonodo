using System;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public sealed class CampaignApplicationService
{
    private readonly ICampaignRunRepository repository;

    public CampaignApplicationService(ICampaignRunRepository repository)
    {
        this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public CampaignRun CreateRun(CreateCampaignRunRequest request)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        CampaignRun run = CampaignRun.Start(
            request.RunId,
            request.Blueprint,
            request.StartingDeck,
            request.StartingWeapons,
            request.EquippedWeaponInstanceId);
        repository.Add(request.RunId, run);
        return run;
    }

    public CampaignNodeDefinition SelectNode(string runId, string nodeId)
    {
        CampaignRun run = GetRun(runId);
        CampaignNodeDefinition node = run.SelectNode(nodeId);
        repository.Save(runId, run);
        return node;
    }

    public CampaignRewardResult? RegisterBattleVictory(string runId)
    {
        CampaignRun run = GetRun(runId);
        string? rewardInstanceId = run.GetCurrentNode().Rewards.Count == 0
            ? null
            : string.Concat(run.RunId, ":", run.CurrentNodeId, ":victory-reward");
        CampaignRewardResult? reward = run.RegisterBattleVictory(rewardInstanceId);
        repository.Save(runId, run);
        return reward;
    }

    public void RegisterBattleDefeat(string runId)
    {
        CampaignRun run = GetRun(runId);
        run.RegisterBattleDefeat();
        repository.Save(runId, run);
    }

    public CampaignRewardResult ChooseReward(
        string runId,
        string rewardId,
        string rewardInstanceId)
    {
        CampaignRun run = GetRun(runId);
        CampaignRewardResult reward = run.ChooseReward(rewardId, rewardInstanceId);
        repository.Save(runId, run);
        return reward;
    }

    public void EquipWeapon(string runId, string weaponInstanceId)
    {
        CampaignRun run = GetRun(runId);
        run.EquipWeapon(weaponInstanceId);
        repository.Save(runId, run);
    }

    public CampaignRun GetRun(string runId)
    {
        ValidateRunId(runId);
        return repository.Get(runId);
    }

    public CampaignRunSnapshot CreateSnapshot(string runId)
    {
        return GetRun(runId).CreateSnapshot();
    }

    public CampaignRun RestoreRun(
        CampaignRunSnapshot snapshot,
        Func<CampaignRunSnapshot, CampaignRun> restorer)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        if (restorer is null)
        {
            throw new ArgumentNullException(nameof(restorer));
        }

        CampaignRun run = restorer(snapshot)
            ?? throw new InvalidOperationException("The campaign restorer returned null.");
        if (!string.Equals(run.RunId, snapshot.RunId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The restored campaign run id does not match its snapshot.");
        }

        repository.Add(run.RunId, run);
        return run;
    }

    private static void ValidateRunId(string runId)
    {
        if (string.IsNullOrWhiteSpace(runId))
        {
            throw new ArgumentException("A campaign run id is required.", nameof(runId));
        }
    }
}
