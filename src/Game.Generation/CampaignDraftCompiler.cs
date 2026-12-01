using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Generation;

/// <summary>
/// Converts untrusted provider output into domain content. Generated rewards reference
/// trusted templates, so the provider cannot invent card values or weapon mechanics.
/// </summary>
public sealed class CampaignDraftCompiler
{
    private readonly GameContentCatalog catalog;
    private readonly IReadOnlyDictionary<string, CampaignRewardDefinition> rewardTemplates;
    private readonly IReadOnlyDictionary<string, HashSet<CampaignNodeKind>> encounterKinds;
    private readonly HashSet<string> reservedDisplayNames;

    public CampaignDraftCompiler(GameContentCatalog catalog)
    {
        this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        var kinds = catalog.Encounters.ToDictionary(
            encounter => encounter.Id,
            _ => new HashSet<CampaignNodeKind>(),
            StringComparer.Ordinal);
        foreach (CampaignNodeDefinition node in catalog.Campaigns
            .SelectMany(campaign => campaign.Nodes)
            .Where(node => node.IsBattle))
        {
            kinds[node.EncounterId!].Add(node.Kind);
        }

        foreach (HashSet<CampaignNodeKind> allowedKinds in kinds.Values.Where(set => set.Count == 0))
        {
            allowedKinds.Add(CampaignNodeKind.Battle);
        }

        encounterKinds = kinds;
        reservedDisplayNames = catalog.Encounters
            .Select(encounter => NormalizeDisplayName(encounter.DisplayName))
            .ToHashSet(StringComparer.Ordinal);

        var templates = new Dictionary<string, CampaignRewardDefinition>(StringComparer.Ordinal);
        foreach (CampaignBlueprint campaign in catalog.Campaigns)
        {
            foreach (CampaignRewardDefinition reward in campaign.Nodes.SelectMany(
                node => node.Rewards))
            {
                templates.Add(RewardTemplateId(campaign.Id, reward.Id), reward);
            }
        }

        rewardTemplates = templates;
    }

    public ContentVersion ContentVersion => catalog.Version;

    public static string RewardTemplateId(string campaignId, string rewardId)
    {
        if (string.IsNullOrWhiteSpace(campaignId))
        {
            throw new ArgumentException("A campaign id is required.", nameof(campaignId));
        }

        if (string.IsNullOrWhiteSpace(rewardId))
        {
            throw new ArgumentException("A reward id is required.", nameof(rewardId));
        }

        return string.Concat(campaignId, "/", rewardId);
    }

    public CampaignDraftValidationResult Compile(
        CampaignGenerationRequest request,
        GeneratedCampaignDraft draft)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (draft is null)
        {
            throw new ArgumentNullException(nameof(draft));
        }

        var issues = new List<CampaignDraftIssue>();
        CampaignCompositionBudget budget = CampaignCompositionBudget.For(request.Length);
        if (draft.Nodes.Count < budget.MinimumNodes ||
            draft.Nodes.Count > budget.MaximumNodes)
        {
            issues.Add(CampaignDraftIssue.NodeCountOutOfRange);
        }

        if (!budget.AcceptsDraft(draft))
        {
            issues.Add(CampaignDraftIssue.InvalidCompositionBudget);
        }

        if (draft.EntryNodeIds.Count != 1)
        {
            issues.Add(CampaignDraftIssue.InvalidEntryCount);
        }

        if (draft.Nodes.Count(node => node.Kind == CampaignNodeKind.BossBattle) != 1)
        {
            issues.Add(CampaignDraftIssue.InvalidBossCount);
        }

        string[] normalizedDisplayNames = draft.Nodes
            .Select(node => NormalizeDisplayName(node.DisplayName))
            .ToArray();
        if (normalizedDisplayNames
            .GroupBy(name => name, StringComparer.Ordinal)
            .Any(group => group.Count() > 1))
        {
            issues.Add(CampaignDraftIssue.DuplicateDisplayName);
        }

        if (normalizedDisplayNames.Any(reservedDisplayNames.Contains))
        {
            issues.Add(CampaignDraftIssue.UnoriginalDisplayName);
        }

        foreach (GeneratedCampaignNodeDraft node in draft.Nodes)
        {
            if (!IsGeneratedIdentifier(node.Id) ||
                node.NextNodeIds.Any(id => !IsGeneratedIdentifier(id)) ||
                node.Rewards.Any(reward => !IsGeneratedIdentifier(reward.Id)))
            {
                issues.Add(CampaignDraftIssue.InvalidIdentifier);
            }

            if (string.IsNullOrWhiteSpace(node.DisplayName) ||
                node.DisplayName.Length > CampaignDraftText.MaximumDisplayNameLength)
            {
                issues.Add(CampaignDraftIssue.InvalidDisplayName);
            }

            if (string.IsNullOrWhiteSpace(node.Description) ||
                node.Description.Length > CampaignDraftText.MaximumDescriptionLength)
            {
                issues.Add(CampaignDraftIssue.InvalidDescription);
            }

            if (node.Kind == CampaignNodeKind.Reward)
            {
                if (node.EncounterId is not null ||
                    node.Rewards.Count != CampaignRules.RewardChoiceCount)
                {
                    issues.Add(CampaignDraftIssue.InvalidRewardCount);
                }
            }
            else
            {
                bool validEliteVictoryReward = node.Kind == CampaignNodeKind.EliteBattle &&
                    node.Rewards.Count == CampaignRules.EliteVictoryRewardCount;
                if (node.Rewards.Count != 0 && !validEliteVictoryReward)
                {
                    issues.Add(CampaignDraftIssue.InvalidRewardCount);
                }

                if (node.EncounterId is null ||
                    !encounterKinds.TryGetValue(
                        node.EncounterId,
                        out HashSet<CampaignNodeKind>? allowedKinds))
                {
                    issues.Add(CampaignDraftIssue.UnknownEncounter);
                }
                else if (!allowedKinds.Contains(node.Kind))
                {
                    issues.Add(CampaignDraftIssue.UnsupportedEncounterKind);
                }
            }

            if (node.Rewards.Any(reward => !rewardTemplates.ContainsKey(reward.TemplateId)))
            {
                issues.Add(CampaignDraftIssue.UnknownRewardTemplate);
            }
        }

        if (issues.Count > 0)
        {
            return CampaignDraftValidationResult.Invalid(issues);
        }

        try
        {
            CampaignNodeDefinition[] nodes = draft.Nodes
                .Select(CreateNode)
                .ToArray();
            string blueprintId = "generated." + request.RequestId;
            string variantId = string.Concat(
                "campaign.",
                request.RequestId,
                ".seed-",
                request.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var blueprint = new CampaignBlueprint(
                blueprintId,
                catalog.Version,
                nodes,
                draft.EntryNodeIds,
                variantId);
            if (!budget.AcceptsBlueprint(blueprint))
            {
                return CampaignDraftValidationResult.Invalid(
                    new[] { CampaignDraftIssue.InvalidCompositionBudget });
            }

            return CampaignDraftValidationResult.Valid(blueprint);
        }
        catch (ArgumentException)
        {
            return CampaignDraftValidationResult.Invalid(
                new[] { CampaignDraftIssue.InvalidGraph });
        }
        catch (InvalidOperationException)
        {
            return CampaignDraftValidationResult.Invalid(
                new[] { CampaignDraftIssue.InvalidGraph });
        }
    }

    private CampaignNodeDefinition CreateNode(GeneratedCampaignNodeDraft draft)
    {
        CampaignRewardDefinition[] rewards = draft.Rewards
            .Select(CreateReward)
            .ToArray();
        return new CampaignNodeDefinition(
            draft.Id,
            draft.DisplayName,
            draft.Description,
            draft.Kind,
            draft.EncounterId,
            draft.NextNodeIds,
            rewards);
    }

    private CampaignRewardDefinition CreateReward(GeneratedCampaignRewardDraft draft)
    {
        CampaignRewardDefinition template = rewardTemplates[draft.TemplateId];
        if (template is CampaignCardReward card)
        {
            return new CampaignCardReward(draft.Id, card.CardDefinitionId);
        }

        var weapon = (CampaignWeaponReward)template;
        return new CampaignWeaponReward(
            draft.Id,
            weapon.WeaponClassId,
            weapon.VisualAssetId,
            weapon.DisplayName,
            weapon.Rarity,
            weapon.BuildId);
    }

    private static bool IsGeneratedIdentifier(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 64 ||
            value[0] is < 'a' or > 'z')
        {
            return false;
        }

        bool previousWasSeparator = false;
        foreach (char character in value)
        {
            bool separator = character is '.' or '-';
            bool supported = separator ||
                character is >= 'a' and <= 'z' ||
                character is >= '0' and <= '9';
            if (!supported || (separator && previousWasSeparator))
            {
                return false;
            }

            previousWasSeparator = separator;
        }

        return !previousWasSeparator;
    }

    private static string NormalizeDisplayName(string value)
    {
        return new string(value
            .Where(char.IsLetterOrDigit)
            .Select(char.ToUpperInvariant)
            .ToArray());
    }
}
