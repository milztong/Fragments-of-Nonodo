using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Generation;

/// <summary>
/// Deterministic provider used before a local language model is connected. It exercises
/// the exact provider contract while copying only trusted template references.
/// </summary>
public sealed class TemplateCampaignDraftProvider : ICampaignDraftProvider
{
    private readonly CampaignBlueprint template;

    public TemplateCampaignDraftProvider(CampaignBlueprint template)
    {
        this.template = template ?? throw new ArgumentNullException(nameof(template));
    }

    public Task<GeneratedCampaignDraft> GenerateAsync(
        CampaignGenerationRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        return Task.FromResult(CreateDraft(request, "generate"));
    }

    public Task<GeneratedCampaignDraft> RepairAsync(
        CampaignGenerationRequest request,
        GeneratedCampaignDraft invalidDraft,
        IReadOnlyList<CampaignDraftIssue> issues,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        _ = invalidDraft ?? throw new ArgumentNullException(nameof(invalidDraft));
        _ = issues ?? throw new ArgumentNullException(nameof(issues));
        return Task.FromResult(CreateDraft(request, "repair"));
    }

    private GeneratedCampaignDraft CreateDraft(
        CampaignGenerationRequest request,
        string operation)
    {
        GeneratedCampaignNodeDraft[] nodes = template.Nodes
            .Select((node, index) => new GeneratedCampaignNodeDraft(
                node.Id,
                string.Concat(node.DisplayName, " Route ", index + 1),
                node.Description,
                node.Kind,
                node.EncounterId,
                node.NextNodeIds,
                node.Rewards.Select(reward => new GeneratedCampaignRewardDraft(
                    reward.Id,
                    CampaignDraftCompiler.RewardTemplateId(template.Id, reward.Id)))))
            .ToArray();
        return new GeneratedCampaignDraft(
            nodes,
            template.EntryNodeIds,
            "deterministic-template",
            "campaign-template-v1",
            string.Concat(request.RequestId, ":", request.Seed, ":", operation));
    }
}
