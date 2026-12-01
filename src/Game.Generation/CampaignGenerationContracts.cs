using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Generation;

public enum CampaignGenerationSource
{
    Generated,
    Repaired,
    Fallback
}

public enum CampaignGenerationFailureCode
{
    None,
    ProviderTimeout,
    ProviderFailure,
    InvalidOutput
}

public enum CampaignDraftIssue
{
    NodeCountOutOfRange,
    InvalidEntryCount,
    InvalidIdentifier,
    InvalidDisplayName,
    InvalidDescription,
    DuplicateDisplayName,
    UnoriginalDisplayName,
    InvalidBossCount,
    InvalidRewardCount,
    UnknownEncounter,
    UnsupportedEncounterKind,
    UnknownRewardTemplate,
    InvalidCompositionBudget,
    InvalidGraph
}

public sealed class GeneratedCampaignRewardDraft
{
    public GeneratedCampaignRewardDraft(string id, string templateId)
    {
        Id = CampaignDraftText.RequireIdentifier(id, nameof(id));
        TemplateId = CampaignDraftText.RequireIdentifier(templateId, nameof(templateId));
    }

    public string Id { get; }
    public string TemplateId { get; }
}

public sealed class GeneratedCampaignNodeDraft
{
    public const int MaximumNextNodes = 3;

    public GeneratedCampaignNodeDraft(
        string id,
        string displayName,
        CampaignNodeKind kind,
        string? encounterId,
        IEnumerable<string> nextNodeIds,
        IEnumerable<GeneratedCampaignRewardDraft>? rewards = null)
        : this(id, displayName, displayName, kind, encounterId, nextNodeIds, rewards)
    {
    }

    public GeneratedCampaignNodeDraft(
        string id,
        string displayName,
        string description,
        CampaignNodeKind kind,
        string? encounterId,
        IEnumerable<string> nextNodeIds,
        IEnumerable<GeneratedCampaignRewardDraft>? rewards = null)
    {
        Id = CampaignDraftText.RequireIdentifier(id, nameof(id));
        DisplayName = CampaignDraftText.RequireDisplayName(displayName, nameof(displayName));
        Description = CampaignDraftText.RequireDescription(description, nameof(description));
        if (!Enum.IsDefined(typeof(CampaignNodeKind), kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        Kind = kind;
        EncounterId = string.IsNullOrWhiteSpace(encounterId)
            ? null
            : CampaignDraftText.RequireIdentifier(encounterId, nameof(encounterId));
        NextNodeIds = CopyLimited(
            nextNodeIds,
            MaximumNextNodes,
            nameof(nextNodeIds),
            value => CampaignDraftText.RequireIdentifier(value, nameof(nextNodeIds)));
        Rewards = CopyLimited(
            rewards ?? Array.Empty<GeneratedCampaignRewardDraft>(),
            CampaignRules.RewardChoiceCount,
            nameof(rewards),
            value => value ?? throw new ArgumentException(
                "Campaign reward drafts cannot contain null entries.",
                nameof(rewards)));
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public CampaignNodeKind Kind { get; }
    public string? EncounterId { get; }
    public IReadOnlyList<string> NextNodeIds { get; }
    public IReadOnlyList<GeneratedCampaignRewardDraft> Rewards { get; }

    private static IReadOnlyList<T> CopyLimited<T>(
        IEnumerable<T> values,
        int maximumCount,
        string parameterName,
        Func<T, T> validate)
    {
        if (values is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        T[] copy = values.Select(validate).ToArray();
        if (copy.Length > maximumCount)
        {
            throw new ArgumentException("A generated campaign collection is too large.", parameterName);
        }

        return new ReadOnlyCollection<T>(copy);
    }
}

public sealed class GeneratedCampaignDraft
{
    public const int MaximumNodes = 12;
    public const int MaximumEntryNodes = 1;
    public const int MaximumMetadataLength = 160;

    public GeneratedCampaignDraft(
        IEnumerable<GeneratedCampaignNodeDraft> nodes,
        IEnumerable<string> entryNodeIds,
        string provider,
        string model,
        string providerRequestId)
    {
        if (nodes is null)
        {
            throw new ArgumentNullException(nameof(nodes));
        }

        GeneratedCampaignNodeDraft[] nodeCopy = nodes.ToArray();
        if (nodeCopy.Length == 0 || nodeCopy.Length > MaximumNodes ||
            nodeCopy.Any(node => node is null))
        {
            throw new ArgumentException(
                "A generated campaign draft requires a bounded node collection.",
                nameof(nodes));
        }

        if (entryNodeIds is null)
        {
            throw new ArgumentNullException(nameof(entryNodeIds));
        }

        string[] entryCopy = entryNodeIds
            .Select(value => CampaignDraftText.RequireIdentifier(value, nameof(entryNodeIds)))
            .ToArray();
        if (entryCopy.Length == 0 || entryCopy.Length > MaximumEntryNodes)
        {
            throw new ArgumentException(
                "The current campaign generator requires exactly one entry node.",
                nameof(entryNodeIds));
        }

        Nodes = new ReadOnlyCollection<GeneratedCampaignNodeDraft>(nodeCopy);
        EntryNodeIds = new ReadOnlyCollection<string>(entryCopy);
        Provider = RequireMetadata(provider, nameof(provider));
        Model = RequireMetadata(model, nameof(model));
        ProviderRequestId = RequireMetadata(providerRequestId, nameof(providerRequestId));
    }

    public IReadOnlyList<GeneratedCampaignNodeDraft> Nodes { get; }
    public IReadOnlyList<string> EntryNodeIds { get; }
    public string Provider { get; }
    public string Model { get; }
    public string ProviderRequestId { get; }

    private static string RequireMetadata(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumMetadataLength ||
            value.Any(char.IsControl))
        {
            throw new ArgumentException("Campaign provider metadata is invalid.", parameterName);
        }

        return value.Trim();
    }
}

public sealed class CampaignDraftValidationResult
{
    private CampaignDraftValidationResult(
        CampaignBlueprint? blueprint,
        IEnumerable<CampaignDraftIssue> issues)
    {
        Blueprint = blueprint;
        Issues = new ReadOnlyCollection<CampaignDraftIssue>(issues.Distinct().ToArray());
    }

    public bool IsValid => Blueprint is not null && Issues.Count == 0;
    public CampaignBlueprint? Blueprint { get; }
    public IReadOnlyList<CampaignDraftIssue> Issues { get; }

    public static CampaignDraftValidationResult Valid(CampaignBlueprint blueprint)
    {
        return new CampaignDraftValidationResult(
            blueprint ?? throw new ArgumentNullException(nameof(blueprint)),
            Array.Empty<CampaignDraftIssue>());
    }

    public static CampaignDraftValidationResult Invalid(
        IEnumerable<CampaignDraftIssue> issues)
    {
        if (issues is null)
        {
            throw new ArgumentNullException(nameof(issues));
        }

        CampaignDraftIssue[] copy = issues.Distinct().ToArray();
        if (copy.Length == 0)
        {
            throw new ArgumentException("Invalid validation requires at least one issue.", nameof(issues));
        }

        return new CampaignDraftValidationResult(null, copy);
    }
}

public sealed class CampaignGenerationResult
{
    public CampaignGenerationResult(
        CampaignBlueprint blueprint,
        CampaignGenerationSource source,
        CampaignGenerationFailureCode failureCode,
        int providerAttempts,
        string? provider = null,
        string? model = null,
        string? providerRequestId = null)
    {
        Blueprint = blueprint ?? throw new ArgumentNullException(nameof(blueprint));
        if (!Enum.IsDefined(typeof(CampaignGenerationSource), source))
        {
            throw new ArgumentOutOfRangeException(nameof(source));
        }

        if (!Enum.IsDefined(typeof(CampaignGenerationFailureCode), failureCode))
        {
            throw new ArgumentOutOfRangeException(nameof(failureCode));
        }

        if (providerAttempts < 1 || providerAttempts > 2)
        {
            throw new ArgumentOutOfRangeException(nameof(providerAttempts));
        }

        Source = source;
        FailureCode = failureCode;
        ProviderAttempts = providerAttempts;
        Provider = provider;
        Model = model;
        ProviderRequestId = providerRequestId;
    }

    public CampaignBlueprint Blueprint { get; }
    public CampaignGenerationSource Source { get; }
    public CampaignGenerationFailureCode FailureCode { get; }
    public int ProviderAttempts { get; }
    public string? Provider { get; }
    public string? Model { get; }
    public string? ProviderRequestId { get; }
    public bool UsedFallback => Source == CampaignGenerationSource.Fallback;
}

public interface ICampaignDraftProvider
{
    Task<GeneratedCampaignDraft> GenerateAsync(
        CampaignGenerationRequest request,
        CancellationToken cancellationToken);

    Task<GeneratedCampaignDraft> RepairAsync(
        CampaignGenerationRequest request,
        GeneratedCampaignDraft invalidDraft,
        IReadOnlyList<CampaignDraftIssue> issues,
        CancellationToken cancellationToken);
}

internal static class CampaignDraftText
{
    public const int MaximumIdentifierLength = 96;
    public const int MaximumDisplayNameLength = 80;
    public const int MaximumDescriptionLength = CampaignNodeDefinition.MaximumDescriptionLength;

    public static string RequireIdentifier(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumIdentifierLength ||
            value.Any(char.IsControl))
        {
            throw new ArgumentException("A campaign draft identifier is invalid.", parameterName);
        }

        return value.Trim();
    }

    public static string RequireDisplayName(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumDisplayNameLength ||
            value.Any(char.IsControl))
        {
            throw new ArgumentException("A campaign node name is invalid.", parameterName);
        }

        return value.Trim();
    }

    public static string RequireDescription(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumDescriptionLength ||
            value.Any(char.IsControl))
        {
            throw new ArgumentException("A campaign node description is invalid.", parameterName);
        }

        return value.Trim();
    }
}
