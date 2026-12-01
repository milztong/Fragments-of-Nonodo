using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Generation.LocalAi;

/// <summary>
/// Loopback-only adapter for local campaign text generation. It sends only a
/// bounded request and a catalog of trusted content references to the worker.
/// The returned draft remains untrusted and must pass CampaignDraftCompiler.
/// </summary>
public sealed class LocalAiCampaignDraftProvider : ICampaignDraftProvider
{
    public const string GenerationPath = "v1/campaigns/generate";
    public const string RepairPath = "v1/campaigns/repair";
    public const int MaximumResponseBytes = 128 * 1024;

    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();
    private readonly HttpClient httpClient;
    private readonly AllowedContentDto allowedContent;

    public LocalAiCampaignDraftProvider(HttpClient httpClient, GameContentCatalog catalog)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ValidateBaseAddress(httpClient.BaseAddress);
        allowedContent = AllowedContentDto.From(
            catalog ?? throw new ArgumentNullException(nameof(catalog)));
    }

    public Task<GeneratedCampaignDraft> GenerateAsync(
        CampaignGenerationRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        return PostAsync(
            GenerationPath,
            CampaignWorkerRequestDto.Create(request, allowedContent),
            cancellationToken);
    }

    public Task<GeneratedCampaignDraft> RepairAsync(
        CampaignGenerationRequest request,
        GeneratedCampaignDraft invalidDraft,
        IReadOnlyList<CampaignDraftIssue> issues,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (invalidDraft is null)
        {
            throw new ArgumentNullException(nameof(invalidDraft));
        }

        if (issues is null || issues.Count == 0)
        {
            throw new ArgumentException("A repair request requires validation issues.", nameof(issues));
        }

        return PostAsync(
            RepairPath,
            CampaignWorkerRequestDto.Create(request, allowedContent, invalidDraft, issues),
            cancellationToken);
    }

    private async Task<GeneratedCampaignDraft> PostAsync(
        string path,
        CampaignWorkerRequestDto request,
        CancellationToken cancellationToken)
    {
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(request, SerializerOptions);
        using var message = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new ByteArrayContent(payload)
        };
        message.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json")
        {
            CharSet = "utf-8"
        };

        using HttpResponseMessage response = await httpClient
            .SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Local campaign AI worker returned HTTP {(int)response.StatusCode}.");
        }

        string? mediaType = response.Content.Headers.ContentType?.MediaType;
        if (!string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Local campaign AI worker returned an unsupported media type.");
        }

        if (response.Content.Headers.ContentLength is > MaximumResponseBytes)
        {
            throw new InvalidOperationException("Local campaign AI worker response is too large.");
        }

        byte[] body = await response.Content
            .ReadAsByteArrayAsync(cancellationToken)
            .ConfigureAwait(false);
        if (body.Length == 0 || body.Length > MaximumResponseBytes)
        {
            throw new InvalidOperationException("Local campaign AI worker response has an invalid size.");
        }

        CampaignDraftResponseDto? draft;
        try
        {
            draft = JsonSerializer.Deserialize<CampaignDraftResponseDto>(body, SerializerOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                "Local campaign AI worker returned malformed JSON.",
                exception);
        }

        return (draft ?? throw new InvalidOperationException(
            "Local campaign AI worker returned an empty draft."))
            .ToDraft();
    }

    private static void ValidateBaseAddress(Uri? baseAddress)
    {
        if (baseAddress is null ||
            !baseAddress.IsAbsoluteUri ||
            !baseAddress.IsLoopback ||
            !string.Equals(baseAddress.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(baseAddress.UserInfo) ||
            !string.IsNullOrEmpty(baseAddress.Query) ||
            !string.IsNullOrEmpty(baseAddress.Fragment))
        {
            throw new ArgumentException(
                "The local campaign AI worker must use an absolute loopback HTTP base address.",
                nameof(baseAddress));
        }
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private sealed class CampaignWorkerRequestDto
    {
        public int FormatVersion { get; init; }
        public string RequestId { get; init; } = string.Empty;
        public string Theme { get; init; } = string.Empty;
        public string LanguageCode { get; init; } = string.Empty;
        public CampaignLength Length { get; init; }
        public CampaignDifficulty Difficulty { get; init; }
        public int Seed { get; init; }
        public AllowedContentDto AllowedContent { get; init; } = new();
        public CampaignDraftBodyDto? InvalidDraft { get; init; }
        public IReadOnlyList<CampaignDraftIssue>? Issues { get; init; }

        public static CampaignWorkerRequestDto Create(
            CampaignGenerationRequest request,
            AllowedContentDto allowedContent,
            GeneratedCampaignDraft? invalidDraft = null,
            IReadOnlyList<CampaignDraftIssue>? issues = null)
        {
            return new CampaignWorkerRequestDto
            {
                FormatVersion = request.FormatVersion,
                RequestId = request.RequestId,
                Theme = request.Theme,
                LanguageCode = request.LanguageCode,
                Length = request.Length,
                Difficulty = request.Difficulty,
                Seed = request.Seed,
                AllowedContent = allowedContent,
                InvalidDraft = invalidDraft is null
                    ? null
                    : CampaignDraftBodyDto.From(invalidDraft),
                Issues = issues
            };
        }
    }

    private sealed class AllowedContentDto
    {
        public IReadOnlyList<AllowedEncounterDto> Encounters { get; init; } =
            Array.Empty<AllowedEncounterDto>();
        public IReadOnlyList<AllowedRewardDto> RewardTemplates { get; init; } =
            Array.Empty<AllowedRewardDto>();

        public static AllowedContentDto From(GameContentCatalog catalog)
        {
            var kindsByEncounter = catalog.Campaigns
                .SelectMany(campaign => campaign.Nodes)
                .Where(node => node.IsBattle)
                .GroupBy(node => node.EncounterId!, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => (IReadOnlyList<CampaignNodeKind>)group
                        .Select(node => node.Kind)
                        .Distinct()
                        .OrderBy(kind => kind)
                        .ToArray(),
                    StringComparer.Ordinal);

            AllowedEncounterDto[] encounters = catalog.Encounters
                .Select(encounter => new AllowedEncounterDto
                {
                    Id = encounter.Id,
                    DisplayName = encounter.DisplayName,
                    AllowedKinds = kindsByEncounter.TryGetValue(
                        encounter.Id,
                        out IReadOnlyList<CampaignNodeKind>? kinds)
                        ? kinds
                        : new[] { CampaignNodeKind.Battle }
                })
                .ToArray();
            AllowedRewardDto[] rewards = catalog.Campaigns
                .SelectMany(campaign => campaign.Nodes.SelectMany(node => node.Rewards)
                    .Select(reward => new AllowedRewardDto
                    {
                        TemplateId = CampaignDraftCompiler.RewardTemplateId(
                            campaign.Id,
                            reward.Id),
                        Kind = reward.Kind
                    }))
                .GroupBy(reward => reward.TemplateId, StringComparer.Ordinal)
                .Select(group => group.Single())
                .ToArray();

            if (encounters.Length == 0 || rewards.Length < CampaignRules.RewardChoiceCount)
            {
                throw new ArgumentException(
                    "The campaign AI catalog requires encounters and at least three reward templates.",
                    nameof(catalog));
            }

            return new AllowedContentDto
            {
                Encounters = encounters,
                RewardTemplates = rewards
            };
        }
    }

    private sealed class AllowedEncounterDto
    {
        public string Id { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public IReadOnlyList<CampaignNodeKind> AllowedKinds { get; init; } =
            Array.Empty<CampaignNodeKind>();
    }

    private sealed class AllowedRewardDto
    {
        public string TemplateId { get; init; } = string.Empty;
        public CampaignRewardKind Kind { get; init; }
    }

    private sealed class CampaignDraftResponseDto
    {
        public int FormatVersion { get; init; }
        public string Provider { get; init; } = string.Empty;
        public string Model { get; init; } = string.Empty;
        public string ProviderRequestId { get; init; } = string.Empty;
        public IReadOnlyList<CampaignNodeDto> Nodes { get; init; } =
            Array.Empty<CampaignNodeDto>();
        public IReadOnlyList<string> EntryNodeIds { get; init; } = Array.Empty<string>();

        public GeneratedCampaignDraft ToDraft()
        {
            if (FormatVersion != CampaignGenerationRequest.CurrentFormatVersion)
            {
                throw new InvalidOperationException(
                    "Local campaign AI worker returned an unsupported format version.");
            }

            return new GeneratedCampaignDraft(
                Nodes.Select(node => node.ToDraft()),
                EntryNodeIds,
                Provider,
                Model,
                ProviderRequestId);
        }
    }

    private sealed class CampaignDraftBodyDto
    {
        public IReadOnlyList<CampaignNodeDto> Nodes { get; init; } =
            Array.Empty<CampaignNodeDto>();
        public IReadOnlyList<string> EntryNodeIds { get; init; } = Array.Empty<string>();

        public static CampaignDraftBodyDto From(GeneratedCampaignDraft draft)
        {
            return new CampaignDraftBodyDto
            {
                Nodes = draft.Nodes.Select(CampaignNodeDto.From).ToArray(),
                EntryNodeIds = draft.EntryNodeIds
            };
        }
    }

    private sealed class CampaignNodeDto
    {
        public string Id { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public CampaignNodeKind Kind { get; init; }
        public string? EncounterId { get; init; }
        public IReadOnlyList<string> NextNodeIds { get; init; } = Array.Empty<string>();
        public IReadOnlyList<CampaignRewardDto> Rewards { get; init; } =
            Array.Empty<CampaignRewardDto>();

        public GeneratedCampaignNodeDraft ToDraft()
        {
            return new GeneratedCampaignNodeDraft(
                Id,
                DisplayName,
                Description,
                Kind,
                EncounterId,
                NextNodeIds,
                Rewards.Select(reward => reward.ToDraft()));
        }

        public static CampaignNodeDto From(GeneratedCampaignNodeDraft draft)
        {
            return new CampaignNodeDto
            {
                Id = draft.Id,
                DisplayName = draft.DisplayName,
                Description = draft.Description,
                Kind = draft.Kind,
                EncounterId = draft.EncounterId,
                NextNodeIds = draft.NextNodeIds,
                Rewards = draft.Rewards.Select(CampaignRewardDto.From).ToArray()
            };
        }
    }

    private sealed class CampaignRewardDto
    {
        public string Id { get; init; } = string.Empty;
        public string TemplateId { get; init; } = string.Empty;

        public GeneratedCampaignRewardDraft ToDraft()
        {
            return new GeneratedCampaignRewardDraft(Id, TemplateId);
        }

        public static CampaignRewardDto From(GeneratedCampaignRewardDraft draft)
        {
            return new CampaignRewardDto
            {
                Id = draft.Id,
                TemplateId = draft.TemplateId
            };
        }
    }
}
