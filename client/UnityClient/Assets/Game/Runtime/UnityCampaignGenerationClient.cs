using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using StickCardRoguelike.Generation;
using UnityEngine;
using UnityEngine.Networking;

namespace StickCardRoguelike.UnityClient
{
    internal interface ICampaignBlueprintGenerator
    {
        Task<CampaignGenerationResult> GenerateAsync(
            GameContentCatalog catalog,
            CampaignBlueprint fallback,
            CampaignGenerationRequest request,
            CancellationToken cancellationToken);
    }

    internal sealed class UnityCampaignBlueprintGenerator : ICampaignBlueprintGenerator
    {
        // Ollama can need well over a minute to load a model after a cold start.
        internal static readonly TimeSpan DefaultGenerationTimeout = TimeSpan.FromSeconds(150);
        private readonly string baseAddress;

        public UnityCampaignBlueprintGenerator(string baseAddress = "http://127.0.0.1:8766/")
        {
            if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out Uri uri) ||
                !uri.IsLoopback ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "The campaign worker must use an HTTP loopback address.",
                    nameof(baseAddress));
            }

            this.baseAddress = uri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal)
                ? uri.AbsoluteUri
                : uri.AbsoluteUri + "/";
        }

        public Task<CampaignGenerationResult> GenerateAsync(
            GameContentCatalog catalog,
            CampaignBlueprint fallback,
            CampaignGenerationRequest request,
            CancellationToken cancellationToken)
        {
            var provider = new UnityCampaignDraftProvider(baseAddress, catalog);
            var workflow = new CampaignGenerationWorkflow(
                provider,
                new CampaignDraftCompiler(catalog),
                fallback,
                DefaultGenerationTimeout);
            return workflow.GenerateAsync(request, cancellationToken);
        }
    }

    internal sealed class UnityCampaignDraftProvider : ICampaignDraftProvider
    {
        private const int MaximumResponseBytes = 128 * 1024;
        private readonly string baseAddress;
        private readonly GameContentCatalog catalog;

        public UnityCampaignDraftProvider(string baseAddress, GameContentCatalog catalog)
        {
            this.baseAddress = baseAddress ?? throw new ArgumentNullException(nameof(baseAddress));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public Task<GeneratedCampaignDraft> GenerateAsync(
            CampaignGenerationRequest request,
            CancellationToken cancellationToken)
        {
            return PostAsync(
                "v1/campaigns/generate",
                CampaignWorkerJson.Serialize(catalog, request, null, null),
                cancellationToken);
        }

        public Task<GeneratedCampaignDraft> RepairAsync(
            CampaignGenerationRequest request,
            GeneratedCampaignDraft invalidDraft,
            IReadOnlyList<CampaignDraftIssue> issues,
            CancellationToken cancellationToken)
        {
            return PostAsync(
                "v1/campaigns/repair",
                CampaignWorkerJson.Serialize(catalog, request, invalidDraft, issues),
                cancellationToken);
        }

        private async Task<GeneratedCampaignDraft> PostAsync(
            string path,
            string json,
            CancellationToken cancellationToken)
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            using (var request = new UnityWebRequest(baseAddress + path, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                while (!operation.isDone)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        request.Abort();
                        cancellationToken.ThrowIfCancellationRequested();
                    }

                    await Task.Yield();
                }

                cancellationToken.ThrowIfCancellationRequested();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    throw new InvalidOperationException(
                        "Local campaign worker request failed with HTTP " +
                        request.responseCode + ".");
                }

                string contentType = request.GetResponseHeader("Content-Type");
                if (!IsJsonContentType(contentType))
                {
                    throw new InvalidOperationException(
                        "Local campaign worker returned an unsupported media type.");
                }

                byte[] response = request.downloadHandler.data;
                if (response == null || response.Length == 0 ||
                    response.Length > MaximumResponseBytes)
                {
                    throw new InvalidOperationException(
                        "Local campaign worker response has an invalid size.");
                }

                CampaignResponseDto dto = JsonUtility.FromJson<CampaignResponseDto>(
                    Encoding.UTF8.GetString(response));
                return dto == null ?
                    throw new InvalidOperationException("Local campaign worker returned no draft.") :
                    dto.ToDraft();
            }
        }

        internal static bool IsJsonContentType(string contentType)
        {
            if (string.IsNullOrWhiteSpace(contentType))
            {
                return false;
            }

            int separator = contentType.IndexOf(';');
            string mediaType = separator < 0
                ? contentType
                : contentType.Substring(0, separator);
            return string.Equals(
                mediaType.Trim(),
                "application/json",
                StringComparison.OrdinalIgnoreCase);
        }

        [Serializable]
        private sealed class CampaignResponseDto
        {
            public int formatVersion;
            public string provider;
            public string model;
            public string providerRequestId;
            public CampaignNodeDto[] nodes;
            public string[] entryNodeIds;

            public GeneratedCampaignDraft ToDraft()
            {
                if (formatVersion != CampaignGenerationRequest.CurrentFormatVersion ||
                    nodes == null || entryNodeIds == null)
                {
                    throw new InvalidOperationException(
                        "Local campaign worker returned an unsupported response.");
                }

                return new GeneratedCampaignDraft(
                    nodes.Select(node => node.ToDraft()).ToArray(),
                    entryNodeIds,
                    provider,
                    model,
                    providerRequestId);
            }
        }

        [Serializable]
        private sealed class CampaignNodeDto
        {
            public string id;
            public string displayName;
            public string description;
            public string kind;
            public string encounterId;
            public string[] nextNodeIds;
            public CampaignRewardDto[] rewards;

            public GeneratedCampaignNodeDraft ToDraft()
            {
                if (!Enum.TryParse(kind, true, out CampaignNodeKind parsedKind) ||
                    !Enum.IsDefined(typeof(CampaignNodeKind), parsedKind) ||
                    nextNodeIds == null || rewards == null)
                {
                    throw new InvalidOperationException("Generated campaign node is invalid.");
                }

                return new GeneratedCampaignNodeDraft(
                    id,
                    displayName,
                    description,
                    parsedKind,
                    encounterId,
                    nextNodeIds,
                    rewards.Select(reward => reward.ToDraft()).ToArray());
            }
        }

        [Serializable]
        private sealed class CampaignRewardDto
        {
            public string id;
            public string templateId;

            public GeneratedCampaignRewardDraft ToDraft()
            {
                return new GeneratedCampaignRewardDraft(id, templateId);
            }
        }
    }

    internal static class CampaignWorkerJson
    {
        public static string Serialize(
            GameContentCatalog catalog,
            CampaignGenerationRequest request,
            GeneratedCampaignDraft invalidDraft,
            IReadOnlyList<CampaignDraftIssue> issues)
        {
            if (catalog == null || request == null)
            {
                throw new ArgumentNullException(catalog == null ? nameof(catalog) : nameof(request));
            }

            var builder = new StringBuilder(4096);
            builder.Append('{');
            Property(builder, "formatVersion", request.FormatVersion.ToString(), false);
            Property(builder, "requestId", Quote(request.RequestId));
            Property(builder, "theme", Quote(request.Theme));
            Property(builder, "languageCode", Quote(request.LanguageCode));
            Property(builder, "length", Quote(request.Length.ToString()));
            Property(builder, "difficulty", Quote(request.Difficulty.ToString()));
            Property(builder, "seed", request.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture));
            builder.Append(",\"allowedContent\":{");
            builder.Append("\"encounters\":[");

            var kindsByEncounter = catalog.Campaigns
                .SelectMany(campaign => campaign.Nodes)
                .Where(node => node.IsBattle)
                .GroupBy(node => node.EncounterId, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(node => node.Kind).Distinct().OrderBy(kind => kind).ToArray(),
                    StringComparer.Ordinal);
            bool first = true;
            foreach (EncounterDefinition encounter in catalog.Encounters)
            {
                if (!first) builder.Append(',');
                first = false;
                CampaignNodeKind[] kinds = kindsByEncounter.TryGetValue(encounter.Id, out CampaignNodeKind[] found)
                    ? found
                    : new[] { CampaignNodeKind.Battle };
                builder.Append("{\"id\":").Append(Quote(encounter.Id));
                builder.Append(",\"displayName\":").Append(Quote(encounter.DisplayName));
                builder.Append(",\"allowedKinds\":[");
                AppendStrings(builder, kinds.Select(kind => kind.ToString()));
                builder.Append("]}");
            }

            builder.Append("],\"rewardTemplates\":[");
            first = true;
            var templates = catalog.Campaigns
                .SelectMany(campaign => campaign.Nodes.SelectMany(node => node.Rewards.Select(
                    reward => new
                    {
                        Id = CampaignDraftCompiler.RewardTemplateId(campaign.Id, reward.Id),
                        reward.Kind
                    })))
                .GroupBy(template => template.Id, StringComparer.Ordinal)
                .Select(group => group.First());
            foreach (var template in templates)
            {
                if (!first) builder.Append(',');
                first = false;
                builder.Append("{\"templateId\":").Append(Quote(template.Id));
                builder.Append(",\"kind\":").Append(Quote(template.Kind.ToString())).Append('}');
            }

            builder.Append("]}");
            builder.Append(",\"invalidDraft\":");
            if (invalidDraft == null)
            {
                builder.Append("null");
            }
            else
            {
                AppendDraft(builder, invalidDraft);
            }

            builder.Append(",\"issues\":");
            if (issues == null)
            {
                builder.Append("null");
            }
            else
            {
                builder.Append('[');
                AppendStrings(builder, issues.Select(issue => issue.ToString()));
                builder.Append(']');
            }

            return builder.Append('}').ToString();
        }

        private static void AppendDraft(StringBuilder builder, GeneratedCampaignDraft draft)
        {
            builder.Append("{\"nodes\":[");
            bool firstNode = true;
            foreach (GeneratedCampaignNodeDraft node in draft.Nodes)
            {
                if (!firstNode) builder.Append(',');
                firstNode = false;
                builder.Append("{\"id\":").Append(Quote(node.Id));
                builder.Append(",\"displayName\":").Append(Quote(node.DisplayName));
                builder.Append(",\"description\":").Append(Quote(node.Description));
                builder.Append(",\"kind\":").Append(Quote(node.Kind.ToString()));
                builder.Append(",\"encounterId\":").Append(
                    node.EncounterId == null ? "null" : Quote(node.EncounterId));
                builder.Append(",\"nextNodeIds\":[");
                AppendStrings(builder, node.NextNodeIds);
                builder.Append("],\"rewards\":[");
                bool firstReward = true;
                foreach (GeneratedCampaignRewardDraft reward in node.Rewards)
                {
                    if (!firstReward) builder.Append(',');
                    firstReward = false;
                    builder.Append("{\"id\":").Append(Quote(reward.Id));
                    builder.Append(",\"templateId\":").Append(Quote(reward.TemplateId)).Append('}');
                }

                builder.Append("]}");
            }

            builder.Append("],\"entryNodeIds\":[");
            AppendStrings(builder, draft.EntryNodeIds);
            builder.Append("]}");
        }

        private static void Property(
            StringBuilder builder,
            string name,
            string value,
            bool leadingComma = true)
        {
            if (leadingComma) builder.Append(',');
            builder.Append(Quote(name)).Append(':').Append(value);
        }

        private static void AppendStrings(StringBuilder builder, IEnumerable<string> values)
        {
            bool first = true;
            foreach (string value in values)
            {
                if (!first) builder.Append(',');
                first = false;
                builder.Append(Quote(value));
            }
        }

        private static string Quote(string value)
        {
            if (value == null) return "null";
            var builder = new StringBuilder(value.Length + 2).Append('"');
            foreach (char character in value)
            {
                switch (character)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\b': builder.Append("\\b"); break;
                    case '\f': builder.Append("\\f"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (character < 32)
                        {
                            builder.Append("\\u").Append(((int)character).ToString("x4"));
                        }
                        else
                        {
                            builder.Append(character);
                        }
                        break;
                }
            }

            return builder.Append('"').ToString();
        }
    }
}
