using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public enum CampaignRunPhase
{
    Map,
    Battle,
    Reward,
    Completed,
    Failed
}

public sealed class CampaignRun
{
    private readonly CampaignBlueprint blueprint;
    private readonly List<string> completedNodeIds;
    private readonly List<string> availableNodeIds;
    private readonly List<CardInstanceSnapshot> deck;
    private readonly List<CampaignWeaponSnapshot> weapons;

    private CampaignRun(
        string runId,
        CampaignBlueprint blueprint,
        CampaignRunPhase phase,
        string? currentNodeId,
        IEnumerable<string> completedNodeIds,
        IEnumerable<string> availableNodeIds,
        IEnumerable<CardInstanceSnapshot> deck,
        IEnumerable<CampaignWeaponSnapshot> weapons,
        string equippedWeaponInstanceId)
    {
        RunId = RequireText(runId, nameof(runId));
        this.blueprint = blueprint ?? throw new ArgumentNullException(nameof(blueprint));
        Phase = phase;
        CurrentNodeId = currentNodeId;
        this.completedNodeIds = CopyDistinctIds(completedNodeIds, nameof(completedNodeIds));
        this.availableNodeIds = CopyDistinctIds(availableNodeIds, nameof(availableNodeIds));
        this.deck = CopyDeck(deck);
        this.weapons = CopyWeapons(weapons);
        EquippedWeaponInstanceId = RequireText(
            equippedWeaponInstanceId,
            nameof(equippedWeaponInstanceId));
        CompletedNodeIds = this.completedNodeIds.AsReadOnly();
        AvailableNodeIds = this.availableNodeIds.AsReadOnly();
        Deck = this.deck.AsReadOnly();
        Weapons = this.weapons.AsReadOnly();
        ValidateState();
    }

    public string RunId { get; }
    public string BlueprintId => blueprint.Id;
    public ContentVersion ContentVersion => blueprint.ContentVersion;
    public string? ContentVariantId => blueprint.ContentVariantId;
    public CampaignRunPhase Phase { get; private set; }
    public string? CurrentNodeId { get; private set; }
    public IReadOnlyList<string> CompletedNodeIds { get; }
    public IReadOnlyList<string> AvailableNodeIds { get; }
    public IReadOnlyList<CardInstanceSnapshot> Deck { get; }
    public IReadOnlyList<CampaignWeaponSnapshot> Weapons { get; }
    public string EquippedWeaponInstanceId { get; private set; }
    public CampaignWeaponSnapshot EquippedWeapon => weapons.Single(weapon => string.Equals(
        weapon.InstanceId,
        EquippedWeaponInstanceId,
        StringComparison.Ordinal));

    public static CampaignRun Start(
        string runId,
        CampaignBlueprint blueprint,
        IEnumerable<CardInstanceSnapshot> startingDeck,
        IEnumerable<CampaignWeaponSnapshot> startingWeapons,
        string equippedWeaponInstanceId)
    {
        if (blueprint is null)
        {
            throw new ArgumentNullException(nameof(blueprint));
        }

        return new CampaignRun(
            runId,
            blueprint,
            CampaignRunPhase.Map,
            null,
            Array.Empty<string>(),
            blueprint.EntryNodeIds,
            startingDeck,
            startingWeapons,
            equippedWeaponInstanceId);
    }

    public static CampaignRun Restore(
        CampaignRunSnapshot snapshot,
        CampaignBlueprint blueprint)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        if (blueprint is null)
        {
            throw new ArgumentNullException(nameof(blueprint));
        }

        if (!string.Equals(snapshot.BlueprintId, blueprint.Id, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Campaign snapshot and blueprint ids do not match.");
        }

        if (!snapshot.ContentVersion.Equals(blueprint.ContentVersion))
        {
            throw new InvalidOperationException("Campaign snapshot and blueprint content versions do not match.");
        }

        if (!string.Equals(
            snapshot.ContentVariantId,
            blueprint.ContentVariantId,
            StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Campaign snapshot and blueprint content variants do not match.");
        }

        return new CampaignRun(
            snapshot.RunId,
            blueprint,
            snapshot.Phase,
            snapshot.CurrentNodeId,
            snapshot.CompletedNodeIds,
            snapshot.AvailableNodeIds,
            snapshot.Deck,
            snapshot.Weapons,
            snapshot.EquippedWeaponInstanceId);
    }

    public CampaignNodeDefinition SelectNode(string nodeId)
    {
        RequirePhase(CampaignRunPhase.Map);
        if (!availableNodeIds.Contains(nodeId, StringComparer.Ordinal))
        {
            throw new InvalidOperationException($"Campaign node '{nodeId}' is not available.");
        }

        CampaignNodeDefinition node = blueprint.GetRequiredNode(nodeId);
        availableNodeIds.Clear();
        CurrentNodeId = node.Id;
        Phase = node.IsBattle ? CampaignRunPhase.Battle : CampaignRunPhase.Reward;
        return node;
    }

    public CampaignRewardResult? RegisterBattleVictory(string? rewardInstanceId = null)
    {
        RequirePhase(CampaignRunPhase.Battle);
        CampaignNodeDefinition node = GetCurrentNode();
        CampaignRewardResult? reward = null;
        if (node.Rewards.Count > 0)
        {
            if (string.IsNullOrWhiteSpace(rewardInstanceId))
            {
                throw new ArgumentException(
                    "An elite victory reward instance id is required.",
                    nameof(rewardInstanceId));
            }

            reward = GrantReward(node.Rewards.Single(), rewardInstanceId);
        }

        CompleteCurrentNode();
        return reward;
    }

    public void RegisterBattleDefeat()
    {
        RequirePhase(CampaignRunPhase.Battle);
        Phase = CampaignRunPhase.Failed;
    }

    public CampaignRewardResult ChooseReward(string rewardId, string rewardInstanceId)
    {
        RequirePhase(CampaignRunPhase.Reward);
        CampaignNodeDefinition node = GetCurrentNode();
        CampaignRewardDefinition reward = node.Rewards.SingleOrDefault(
            candidate => string.Equals(candidate.Id, rewardId, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"Reward '{rewardId}' is not available.");

        CampaignRewardResult result = GrantReward(reward, rewardInstanceId);
        CompleteCurrentNode();
        return result;
    }

    private CampaignRewardResult GrantReward(
        CampaignRewardDefinition reward,
        string rewardInstanceId)
    {
        CampaignRewardResult result;
        if (reward is CampaignCardReward cardReward)
        {
            var card = new CardInstanceSnapshot(rewardInstanceId, cardReward.CardDefinitionId);
            if (deck.Any(existing => string.Equals(
                existing.InstanceId,
                card.InstanceId,
                StringComparison.Ordinal)))
            {
                throw new InvalidOperationException(
                    $"Card instance id '{card.InstanceId}' already exists in the campaign deck.");
            }

            deck.Add(card);
            result = CampaignRewardResult.ForCard(card);
        }
        else if (reward is CampaignWeaponReward weaponReward)
        {
            var weapon = new CampaignWeaponSnapshot(
                rewardInstanceId,
                weaponReward.WeaponClassId,
                weaponReward.VisualAssetId,
                weaponReward.DisplayName,
                weaponReward.Rarity,
                weaponReward.BuildId);
            if (weapons.Any(existing => string.Equals(
                existing.InstanceId,
                weapon.InstanceId,
                StringComparison.Ordinal)))
            {
                throw new InvalidOperationException(
                    $"Weapon instance id '{weapon.InstanceId}' already exists in the inventory.");
            }

            weapons.Add(weapon);
            result = CampaignRewardResult.ForWeapon(weapon);
        }
        else
        {
            throw new InvalidOperationException(
                $"Reward '{reward.Id}' has unsupported kind '{reward.Kind}'.");
        }

        return result;
    }

    public void EquipWeapon(string weaponInstanceId)
    {
        RequirePhase(CampaignRunPhase.Map);
        string id = RequireText(weaponInstanceId, nameof(weaponInstanceId));
        if (!weapons.Any(weapon => string.Equals(
            weapon.InstanceId,
            id,
            StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                $"Campaign weapon instance '{id}' does not exist.");
        }

        EquippedWeaponInstanceId = id;
    }

    public CampaignNodeDefinition GetCurrentNode()
    {
        if (CurrentNodeId is null)
        {
            throw new InvalidOperationException("The campaign does not have an active node.");
        }

        return blueprint.GetRequiredNode(CurrentNodeId);
    }

    public CampaignRunSnapshot CreateSnapshot()
    {
        return new CampaignRunSnapshot(
            CampaignRunSnapshot.CurrentFormatVersion,
            RunId,
            BlueprintId,
            ContentVersion.Value,
            Phase,
            CurrentNodeId,
            completedNodeIds,
            availableNodeIds,
            deck,
            weapons,
            EquippedWeaponInstanceId,
            ContentVariantId);
    }

    private void CompleteCurrentNode()
    {
        CampaignNodeDefinition node = GetCurrentNode();
        completedNodeIds.Add(node.Id);
        CurrentNodeId = null;

        if (node.NextNodeIds.Count == 0)
        {
            Phase = CampaignRunPhase.Completed;
            return;
        }

        availableNodeIds.AddRange(node.NextNodeIds);
        Phase = CampaignRunPhase.Map;
    }

    private void ValidateState()
    {
        if (!Enum.IsDefined(typeof(CampaignRunPhase), Phase))
        {
            throw new ArgumentOutOfRangeException(nameof(Phase));
        }

        foreach (string nodeId in completedNodeIds.Concat(availableNodeIds))
        {
            blueprint.GetRequiredNode(nodeId);
        }

        if (completedNodeIds.Intersect(availableNodeIds, StringComparer.Ordinal).Any())
        {
            throw new InvalidOperationException("Completed campaign nodes cannot remain available.");
        }

        bool requiresCurrentNode = Phase == CampaignRunPhase.Battle ||
            Phase == CampaignRunPhase.Reward ||
            Phase == CampaignRunPhase.Failed;
        if (requiresCurrentNode != (CurrentNodeId is not null))
        {
            throw new InvalidOperationException("Campaign phase and current node are inconsistent.");
        }

        if (CurrentNodeId is not null)
        {
            CampaignNodeDefinition current = blueprint.GetRequiredNode(CurrentNodeId);
            if (completedNodeIds.Contains(CurrentNodeId, StringComparer.Ordinal) ||
                availableNodeIds.Contains(CurrentNodeId, StringComparer.Ordinal))
            {
                throw new InvalidOperationException("The current campaign node has an invalid status.");
            }

            if (Phase == CampaignRunPhase.Reward && current.Kind != CampaignNodeKind.Reward)
            {
                throw new InvalidOperationException("Reward phase requires a reward node.");
            }

            if ((Phase == CampaignRunPhase.Battle || Phase == CampaignRunPhase.Failed) && !current.IsBattle)
            {
                throw new InvalidOperationException("Battle phase requires a battle node.");
            }
        }

        if (Phase == CampaignRunPhase.Map && availableNodeIds.Count == 0)
        {
            throw new InvalidOperationException("Map phase requires at least one available node.");
        }

        if ((Phase == CampaignRunPhase.Completed || Phase == CampaignRunPhase.Failed) &&
            availableNodeIds.Count > 0)
        {
            throw new InvalidOperationException("Finished campaigns cannot have available nodes.");
        }

        if (!weapons.Any(weapon => string.Equals(
            weapon.InstanceId,
            EquippedWeaponInstanceId,
            StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                "The equipped campaign weapon does not exist in the inventory.");
        }

        ValidateProgressPath();
    }

    private void ValidateProgressPath()
    {
        IReadOnlyList<string> expectedNodeIds = blueprint.EntryNodeIds;
        foreach (string completedNodeId in completedNodeIds)
        {
            if (!expectedNodeIds.Contains(completedNodeId, StringComparer.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Completed node '{completedNodeId}' does not follow the campaign path.");
            }

            expectedNodeIds = blueprint.GetRequiredNode(completedNodeId).NextNodeIds;
        }

        if (Phase == CampaignRunPhase.Map)
        {
            if (!HaveSameIds(availableNodeIds, expectedNodeIds))
            {
                throw new InvalidOperationException(
                    "Available nodes do not match the next nodes on the campaign path.");
            }

            return;
        }

        if (Phase == CampaignRunPhase.Completed)
        {
            if (completedNodeIds.Count == 0 || expectedNodeIds.Count != 0)
            {
                throw new InvalidOperationException(
                    "A completed campaign must end after a terminal node.");
            }

            return;
        }

        if (CurrentNodeId is null ||
            !expectedNodeIds.Contains(CurrentNodeId, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                "The current node does not follow the campaign path.");
        }
    }

    private static bool HaveSameIds(
        IReadOnlyCollection<string> first,
        IReadOnlyCollection<string> second)
    {
        return first.Count == second.Count &&
            first.All(id => second.Contains(id, StringComparer.Ordinal));
    }

    private void RequirePhase(CampaignRunPhase expected)
    {
        if (Phase != expected)
        {
            throw new InvalidOperationException(
                $"Campaign action requires phase '{expected}', but the run is in '{Phase}'.");
        }
    }

    private static List<string> CopyDistinctIds(IEnumerable<string> ids, string parameterName)
    {
        if (ids is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        string[] copy = ids.ToArray();
        if (copy.Any(string.IsNullOrWhiteSpace) ||
            copy.Distinct(StringComparer.Ordinal).Count() != copy.Length)
        {
            throw new ArgumentException("Campaign node ids must be non-empty and unique.", parameterName);
        }

        return copy.ToList();
    }

    private static List<CardInstanceSnapshot> CopyDeck(IEnumerable<CardInstanceSnapshot> cards)
    {
        if (cards is null)
        {
            throw new ArgumentNullException(nameof(cards));
        }

        CardInstanceSnapshot[] copy = cards.ToArray();
        if (copy.Length == 0 || copy.Any(card => card is null))
        {
            throw new ArgumentException("A campaign requires a non-empty valid deck.", nameof(cards));
        }

        if (copy.Select(card => card.InstanceId).Distinct(StringComparer.Ordinal).Count() != copy.Length)
        {
            throw new ArgumentException("Campaign card instance ids must be unique.", nameof(cards));
        }

        return copy.ToList();
    }

    private static List<CampaignWeaponSnapshot> CopyWeapons(
        IEnumerable<CampaignWeaponSnapshot> items)
    {
        if (items is null)
        {
            throw new ArgumentNullException(nameof(items));
        }

        CampaignWeaponSnapshot[] copy = items.ToArray();
        if (copy.Length == 0 || copy.Any(item => item is null))
        {
            throw new ArgumentException(
                "A campaign requires a non-empty valid weapon inventory.",
                nameof(items));
        }

        if (copy.Select(item => item.InstanceId)
            .Distinct(StringComparer.Ordinal)
            .Count() != copy.Length)
        {
            throw new ArgumentException(
                "Campaign weapon instance ids must be unique.",
                nameof(items));
        }

        return copy.ToList();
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
