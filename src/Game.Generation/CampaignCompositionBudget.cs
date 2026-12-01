using System;
using System.Linq;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Generation;

/// <summary>
/// Authoritative structural limits for generated campaigns. The provider may choose
/// presentation and allowlisted content, but it cannot increase progression rewards.
/// </summary>
public sealed class CampaignCompositionBudget
{
    private CampaignCompositionBudget(
        int minimumNodes,
        int maximumNodes,
        int rewardNodes,
        int maximumEliteBattles,
        int maximumAutomaticEliteRewards)
    {
        MinimumNodes = minimumNodes;
        MaximumNodes = maximumNodes;
        RewardNodes = rewardNodes;
        MaximumEliteBattles = maximumEliteBattles;
        MaximumAutomaticEliteRewards = maximumAutomaticEliteRewards;
    }

    public int MinimumNodes { get; }
    public int MaximumNodes { get; }
    public int RewardNodes { get; }
    public int MaximumEliteBattles { get; }
    public int MaximumAutomaticEliteRewards { get; }

    public static CampaignCompositionBudget For(CampaignLength length)
    {
        return length switch
        {
            CampaignLength.Short => new CampaignCompositionBudget(4, 6, 1, 1, 1),
            CampaignLength.Standard => new CampaignCompositionBudget(7, 9, 2, 2, 2),
            CampaignLength.Long => new CampaignCompositionBudget(
                10,
                GeneratedCampaignDraft.MaximumNodes,
                3,
                3,
                3),
            _ => throw new ArgumentOutOfRangeException(nameof(length))
        };
    }

    public bool AcceptsDraft(GeneratedCampaignDraft draft)
    {
        if (draft is null)
        {
            throw new ArgumentNullException(nameof(draft));
        }

        int rewardNodes = draft.Nodes.Count(node => node.Kind == CampaignNodeKind.Reward);
        int eliteBattles = draft.Nodes.Count(node => node.Kind == CampaignNodeKind.EliteBattle);
        int automaticEliteRewards = draft.Nodes
            .Where(node => node.Kind == CampaignNodeKind.EliteBattle)
            .Sum(node => node.Rewards.Count);
        return draft.Nodes.Count >= MinimumNodes &&
            draft.Nodes.Count <= MaximumNodes &&
            rewardNodes == RewardNodes &&
            eliteBattles <= MaximumEliteBattles &&
            automaticEliteRewards <= MaximumAutomaticEliteRewards;
    }

    public bool AcceptsBlueprint(CampaignBlueprint blueprint)
    {
        if (blueprint is null)
        {
            throw new ArgumentNullException(nameof(blueprint));
        }

        if (blueprint.Nodes.Count(node => node.Kind == CampaignNodeKind.Reward) != RewardNodes ||
            blueprint.Nodes.Count(node => node.Kind == CampaignNodeKind.EliteBattle) >
                MaximumEliteBattles ||
            blueprint.Nodes
                .Where(node => node.Kind == CampaignNodeKind.EliteBattle)
                .Sum(node => node.Rewards.Count) > MaximumAutomaticEliteRewards)
        {
            return false;
        }

        return blueprint.EntryNodeIds.All(entryNodeId =>
            EveryPathFits(blueprint, entryNodeId, 0, 0));
    }

    private bool EveryPathFits(
        CampaignBlueprint blueprint,
        string nodeId,
        int rewardNodes,
        int automaticEliteRewards)
    {
        CampaignNodeDefinition node = blueprint.GetRequiredNode(nodeId);
        int nextRewardNodes = rewardNodes +
            (node.Kind == CampaignNodeKind.Reward ? 1 : 0);
        int nextAutomaticRewards = automaticEliteRewards +
            (node.Kind == CampaignNodeKind.EliteBattle ? node.Rewards.Count : 0);
        if (nextRewardNodes > RewardNodes ||
            nextAutomaticRewards > MaximumAutomaticEliteRewards)
        {
            return false;
        }

        if (node.NextNodeIds.Count == 0)
        {
            return nextRewardNodes == RewardNodes;
        }

        return node.NextNodeIds.All(nextNodeId => EveryPathFits(
            blueprint,
            nextNodeId,
            nextRewardNodes,
            nextAutomaticRewards));
    }
}
