using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public enum CampaignNodeKind
{
    Battle,
    Reward,
    EliteBattle,
    BossBattle
}

public enum CampaignRewardKind
{
    Card,
    Weapon
}

public abstract class CampaignRewardDefinition
{
    protected CampaignRewardDefinition(string id, CampaignRewardKind kind)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A reward id is required.", nameof(id));
        }

        if (!Enum.IsDefined(typeof(CampaignRewardKind), kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        Id = id;
        Kind = kind;
    }

    public string Id { get; }
    public CampaignRewardKind Kind { get; }
}

public sealed class CampaignCardReward : CampaignRewardDefinition
{
    public CampaignCardReward(string id, string cardDefinitionId)
        : base(id, CampaignRewardKind.Card)
    {
        CardDefinitionId = RequireText(cardDefinitionId, nameof(cardDefinitionId));
    }

    public string CardDefinitionId { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}

public sealed class CampaignWeaponReward : CampaignRewardDefinition
{
    public CampaignWeaponReward(
        string id,
        string weaponClassId,
        string visualAssetId,
        string displayName,
        CampaignWeaponRarity rarity = CampaignWeaponRarity.Common,
        string buildId = WeaponBuildIds.Power)
        : base(id, CampaignRewardKind.Weapon)
    {
        if (!Enum.IsDefined(typeof(CampaignWeaponRarity), rarity))
        {
            throw new ArgumentOutOfRangeException(nameof(rarity));
        }

        WeaponClassId = RequireText(weaponClassId, nameof(weaponClassId));
        VisualAssetId = RequireText(visualAssetId, nameof(visualAssetId));
        DisplayName = RequireText(displayName, nameof(displayName));
        Rarity = rarity;
        BuildId = RequireText(buildId, nameof(buildId));
        if (!WeaponBuildIds.IsKnown(BuildId))
        {
            throw new ArgumentException("Campaign weapon build is unknown.", nameof(buildId));
        }
    }

    public string WeaponClassId { get; }
    public string VisualAssetId { get; }
    public string DisplayName { get; }
    public CampaignWeaponRarity Rarity { get; }
    public string BuildId { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}

public sealed class CampaignNodeDefinition
{
    public const int MaximumDescriptionLength = 160;

    public CampaignNodeDefinition(
        string id,
        string displayName,
        CampaignNodeKind kind,
        string? encounterId,
        IEnumerable<string> nextNodeIds,
        IEnumerable<CampaignRewardDefinition>? rewards = null)
        : this(id, displayName, displayName, kind, encounterId, nextNodeIds, rewards)
    {
    }

    public CampaignNodeDefinition(
        string id,
        string displayName,
        string description,
        CampaignNodeKind kind,
        string? encounterId,
        IEnumerable<string> nextNodeIds,
        IEnumerable<CampaignRewardDefinition>? rewards = null)
    {
        Id = RequireText(id, nameof(id));
        DisplayName = RequireText(displayName, nameof(displayName));
        Description = RequireDescription(description, nameof(description));
        ValidateKind(kind);
        Kind = kind;
        NextNodeIds = CopyDistinctIds(nextNodeIds, nameof(nextNodeIds));
        Rewards = CopyRewards(rewards ?? Array.Empty<CampaignRewardDefinition>());
        CardRewards = new ReadOnlyCollection<CampaignCardReward>(
            Rewards.OfType<CampaignCardReward>().ToArray());
        WeaponRewards = new ReadOnlyCollection<CampaignWeaponReward>(
            Rewards.OfType<CampaignWeaponReward>().ToArray());

        if (IsBattle)
        {
            EncounterId = RequireText(encounterId, nameof(encounterId));
            bool hasValidEliteVictoryReward = Kind == CampaignNodeKind.EliteBattle &&
                Rewards.Count == CampaignRules.EliteVictoryRewardCount;
            if (Rewards.Count > 0 && !hasValidEliteVictoryReward)
            {
                throw new ArgumentException(
                    "Only elite battles can contain one automatic victory reward.",
                    nameof(rewards));
            }
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(encounterId))
            {
                throw new ArgumentException("Reward nodes cannot reference an encounter.", nameof(encounterId));
            }

            EncounterId = null;
            if (Rewards.Count != CampaignRules.RewardChoiceCount)
            {
                throw new ArgumentException(
                    $"Reward nodes require exactly {CampaignRules.RewardChoiceCount} choices.",
                    nameof(rewards));
            }
        }

        if (Kind == CampaignNodeKind.BossBattle && NextNodeIds.Count > 0)
        {
            throw new ArgumentException("Boss nodes must be terminal.", nameof(nextNodeIds));
        }
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public CampaignNodeKind Kind { get; }
    public string? EncounterId { get; }
    public IReadOnlyList<string> NextNodeIds { get; }
    public IReadOnlyList<CampaignRewardDefinition> Rewards { get; }
    public IReadOnlyList<CampaignCardReward> CardRewards { get; }
    public IReadOnlyList<CampaignWeaponReward> WeaponRewards { get; }
    public bool IsBattle => Kind != CampaignNodeKind.Reward;

    private static IReadOnlyList<string> CopyDistinctIds(
        IEnumerable<string> ids,
        string parameterName)
    {
        if (ids is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        string[] copy = ids.Select(id => RequireText(id, parameterName)).ToArray();
        if (copy.Distinct(StringComparer.Ordinal).Count() != copy.Length)
        {
            throw new ArgumentException("Node ids must be unique within a list.", parameterName);
        }

        return new ReadOnlyCollection<string>(copy);
    }

    private static IReadOnlyList<CampaignRewardDefinition> CopyRewards(
        IEnumerable<CampaignRewardDefinition> rewards)
    {
        CampaignRewardDefinition[] copy = rewards.ToArray();
        if (copy.Any(reward => reward is null))
        {
            throw new ArgumentException("Reward choices cannot contain null entries.", nameof(rewards));
        }

        if (copy.Select(reward => reward.Id).Distinct(StringComparer.Ordinal).Count() != copy.Length)
        {
            throw new ArgumentException("Reward choice ids must be unique.", nameof(rewards));
        }

        return new ReadOnlyCollection<CampaignRewardDefinition>(copy);
    }

    private static void ValidateKind(CampaignNodeKind kind)
    {
        if (!Enum.IsDefined(typeof(CampaignNodeKind), kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    private static string RequireText(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }

    private static string RequireDescription(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumDescriptionLength ||
            value.Any(char.IsControl))
        {
            throw new ArgumentException("A valid campaign node description is required.", parameterName);
        }

        return value.Trim();
    }
}

public sealed class CampaignBlueprint
{
    private readonly IReadOnlyDictionary<string, CampaignNodeDefinition> nodesById;

    public CampaignBlueprint(
        string id,
        ContentVersion contentVersion,
        IEnumerable<CampaignNodeDefinition> nodes,
        IEnumerable<string> entryNodeIds,
        string? contentVariantId = null)
    {
        Id = RequireText(id, nameof(id));
        ContentVersion = contentVersion ?? throw new ArgumentNullException(nameof(contentVersion));
        ContentVariantId = string.IsNullOrWhiteSpace(contentVariantId)
            ? null
            : RequireText(contentVariantId, nameof(contentVariantId));
        if (nodes is null)
        {
            throw new ArgumentNullException(nameof(nodes));
        }

        CampaignNodeDefinition[] nodeCopy = nodes.ToArray();
        if (nodeCopy.Length == 0 || nodeCopy.Any(node => node is null))
        {
            throw new ArgumentException("A campaign requires at least one valid node.", nameof(nodes));
        }

        var index = new Dictionary<string, CampaignNodeDefinition>(StringComparer.Ordinal);
        foreach (CampaignNodeDefinition node in nodeCopy)
        {
            if (!index.TryAdd(node.Id, node))
            {
                throw new ArgumentException($"Campaign node id '{node.Id}' occurs more than once.", nameof(nodes));
            }
        }

        string[] entries = CopyDistinctIds(entryNodeIds, nameof(entryNodeIds));
        if (entries.Length == 0)
        {
            throw new ArgumentException("A campaign requires at least one entry node.", nameof(entryNodeIds));
        }

        foreach (string entry in entries)
        {
            RequireKnownNode(index, entry, nameof(entryNodeIds));
        }

        foreach (CampaignNodeDefinition node in nodeCopy)
        {
            foreach (string nextNodeId in node.NextNodeIds)
            {
                RequireKnownNode(index, nextNodeId, nameof(nodes));
                if (string.Equals(node.Id, nextNodeId, StringComparison.Ordinal))
                {
                    throw new ArgumentException("A campaign node cannot link to itself.", nameof(nodes));
                }
            }

            if (node.NextNodeIds.Count == 0 && node.Kind != CampaignNodeKind.BossBattle)
            {
                throw new ArgumentException(
                    $"Terminal node '{node.Id}' must be a boss battle.",
                    nameof(nodes));
            }
        }

        ValidateReachabilityAndCycles(index, entries);
        Nodes = new ReadOnlyCollection<CampaignNodeDefinition>(nodeCopy);
        EntryNodeIds = new ReadOnlyCollection<string>(entries);
        nodesById = new ReadOnlyDictionary<string, CampaignNodeDefinition>(index);
    }

    public string Id { get; }
    public ContentVersion ContentVersion { get; }
    public string? ContentVariantId { get; }
    public IReadOnlyList<CampaignNodeDefinition> Nodes { get; }
    public IReadOnlyList<string> EntryNodeIds { get; }

    public CampaignNodeDefinition GetRequiredNode(string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            throw new ArgumentException("A campaign node id is required.", nameof(nodeId));
        }

        if (!nodesById.TryGetValue(nodeId, out CampaignNodeDefinition? node))
        {
            throw new KeyNotFoundException($"Campaign node '{nodeId}' does not exist.");
        }

        return node;
    }

    public CampaignBlueprint ReplaceReward(
        string nodeId,
        string rewardId,
        CampaignRewardDefinition replacement)
    {
        if (replacement is null)
        {
            throw new ArgumentNullException(nameof(replacement));
        }

        CampaignNodeDefinition target = GetRequiredNode(nodeId);
        if (target.Kind != CampaignNodeKind.Reward)
        {
            throw new InvalidOperationException(
                $"Campaign node '{nodeId}' is not a reward node.");
        }

        int rewardIndex = target.Rewards
            .Select((reward, index) => new { reward, index })
            .Where(item => string.Equals(
                item.reward.Id,
                rewardId,
                StringComparison.Ordinal))
            .Select(item => item.index)
            .DefaultIfEmpty(-1)
            .Single();
        if (rewardIndex < 0)
        {
            throw new InvalidOperationException(
                $"Reward '{rewardId}' does not exist in node '{nodeId}'.");
        }

        if (!string.Equals(replacement.Id, rewardId, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "A replacement reward must preserve the reward slot id.",
                nameof(replacement));
        }

        CampaignRewardDefinition[] rewards = target.Rewards.ToArray();
        rewards[rewardIndex] = replacement;
        CampaignNodeDefinition replacementNode = new CampaignNodeDefinition(
            target.Id,
            target.DisplayName,
            target.Description,
            target.Kind,
            target.EncounterId,
            target.NextNodeIds,
            rewards);
        CampaignNodeDefinition[] nodes = Nodes
            .Select(node => string.Equals(node.Id, nodeId, StringComparison.Ordinal)
                ? replacementNode
                : node)
            .ToArray();
        string? variantId = replacement is CampaignWeaponReward weaponReward
            ? weaponReward.VisualAssetId
            : ContentVariantId;
        return new CampaignBlueprint(Id, ContentVersion, nodes, EntryNodeIds, variantId);
    }

    private static void ValidateReachabilityAndCycles(
        IReadOnlyDictionary<string, CampaignNodeDefinition> nodes,
        IEnumerable<string> entries)
    {
        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (string entry in entries)
        {
            Visit(entry, nodes, state);
        }

        if (state.Count != nodes.Count)
        {
            string unreachable = nodes.Keys.First(id => !state.ContainsKey(id));
            throw new ArgumentException($"Campaign node '{unreachable}' is unreachable.", nameof(nodes));
        }
    }

    private static void Visit(
        string nodeId,
        IReadOnlyDictionary<string, CampaignNodeDefinition> nodes,
        IDictionary<string, int> state)
    {
        if (state.TryGetValue(nodeId, out int existingState))
        {
            if (existingState == 1)
            {
                throw new ArgumentException("Campaign graphs cannot contain cycles.", nameof(nodes));
            }

            return;
        }

        state[nodeId] = 1;
        foreach (string nextNodeId in nodes[nodeId].NextNodeIds)
        {
            Visit(nextNodeId, nodes, state);
        }

        state[nodeId] = 2;
    }

    private static void RequireKnownNode(
        IReadOnlyDictionary<string, CampaignNodeDefinition> nodes,
        string nodeId,
        string parameterName)
    {
        if (!nodes.ContainsKey(nodeId))
        {
            throw new ArgumentException($"Unknown campaign node '{nodeId}'.", parameterName);
        }
    }

    private static string[] CopyDistinctIds(IEnumerable<string> ids, string parameterName)
    {
        if (ids is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        string[] copy = ids.Select(id => RequireText(id, parameterName)).ToArray();
        if (copy.Distinct(StringComparer.Ordinal).Count() != copy.Length)
        {
            throw new ArgumentException("Campaign node ids must be unique.", parameterName);
        }

        return copy;
    }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}

public static class CampaignRules
{
    public const int RewardChoiceCount = 3;
    public const int EliteVictoryRewardCount = 1;
}
