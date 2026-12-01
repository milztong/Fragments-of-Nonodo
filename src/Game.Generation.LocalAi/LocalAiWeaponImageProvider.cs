using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using StickCardRoguelike.Content;

namespace StickCardRoguelike.Generation.LocalAi;

/// <summary>
/// HTTP adapter for the loopback-only Python image worker. The worker is an
/// infrastructure detail; the generation workflow continues to depend only on
/// IWeaponImageProvider.
/// </summary>
public sealed class LocalAiWeaponImageProvider : IWeaponImageProvider
{
    public const string GenerationPath = "v1/weapons/generate";
    public const string ProviderHeader = "X-Weapon-Provider";
    public const string ModelHeader = "X-Weapon-Model";
    public const string RequestIdHeader = "X-Weapon-Request-Id";

    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();
    private readonly HttpClient httpClient;

    public LocalAiWeaponImageProvider(HttpClient httpClient)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ValidateBaseAddress(httpClient.BaseAddress);
    }

    public async Task<GeneratedWeaponImage> GenerateAsync(
        WeaponGenerationRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(
            WeaponGenerationRequestDto.From(request),
            SerializerOptions);

        using var message = new HttpRequestMessage(HttpMethod.Post, GenerationPath)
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
                $"Local AI worker returned HTTP {(int)response.StatusCode}.");
        }

        string? mediaType = response.Content.Headers.ContentType?.MediaType;
        if (!string.Equals(mediaType, "image/png", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Local AI worker returned an unsupported media type.");
        }

        long? contentLength = response.Content.Headers.ContentLength;
        if (contentLength is <= 0 or > GeneratedWeaponImage.MaximumImageBytes)
        {
            throw new InvalidOperationException("Local AI worker returned an invalid image size.");
        }

        string provider = RequiredHeader(response, ProviderHeader);
        string model = RequiredHeader(response, ModelHeader);
        string providerRequestId = RequiredHeader(response, RequestIdHeader);
        byte[] bytes = await response.Content
            .ReadAsByteArrayAsync(cancellationToken)
            .ConfigureAwait(false);

        return new GeneratedWeaponImage(bytes, provider, model, providerRequestId);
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
                "The local AI worker must use an absolute loopback HTTP base address.",
                nameof(baseAddress));
        }
    }

    private static string RequiredHeader(HttpResponseMessage response, string name)
    {
        if (!response.Headers.TryGetValues(name, out IEnumerable<string>? values))
        {
            throw new InvalidOperationException($"Local AI worker omitted the {name} header.");
        }

        string[] entries = values.ToArray();
        if (entries.Length != 1 || string.IsNullOrWhiteSpace(entries[0]))
        {
            throw new InvalidOperationException($"Local AI worker returned an invalid {name} header.");
        }

        return entries[0];
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private sealed class WeaponGenerationRequestDto
    {
        public int FormatVersion { get; init; }
        public string RequestId { get; init; } = string.Empty;
        public string WeaponClassId { get; init; } = string.Empty;
        public WeaponRigProfile RigProfile { get; init; }
        public string ShapeDescription { get; init; } = string.Empty;
        public string Theme { get; init; } = string.Empty;
        public string Material { get; init; } = string.Empty;
        public WeaponVisualRarity Rarity { get; init; }
        public IReadOnlyList<string> ColorPalette { get; init; } = Array.Empty<string>();
        public WeaponCanvasDto Canvas { get; init; } = new();
        public NormalizedAreaDto AllowedBounds { get; init; } = new();
        public NormalizedAreaDto GripArea { get; init; } = new();
        public WeaponOutlineStyle OutlineStyle { get; init; }
        public WeaponLightDirection LightDirection { get; init; }
        public int? VariationSeed { get; init; }

        public static WeaponGenerationRequestDto From(WeaponGenerationRequest request)
        {
            return new WeaponGenerationRequestDto
            {
                FormatVersion = request.FormatVersion,
                RequestId = request.RequestId,
                WeaponClassId = request.WeaponClassId.Value,
                RigProfile = request.RigProfile,
                ShapeDescription = request.ShapeDescription,
                Theme = request.Theme,
                Material = request.Material,
                Rarity = request.Rarity,
                ColorPalette = request.ColorPalette,
                Canvas = new WeaponCanvasDto
                {
                    Width = request.Canvas.Width,
                    Height = request.Canvas.Height,
                    Orientation = request.Canvas.Orientation
                },
                AllowedBounds = NormalizedAreaDto.From(request.AllowedBounds),
                GripArea = NormalizedAreaDto.From(request.GripArea),
                OutlineStyle = request.OutlineStyle,
                LightDirection = request.LightDirection,
                VariationSeed = request.VariationSeed
            };
        }
    }

    private sealed class WeaponCanvasDto
    {
        public int Width { get; init; }
        public int Height { get; init; }
        public WeaponImageOrientation Orientation { get; init; }
    }

    private sealed class NormalizedAreaDto
    {
        public double X { get; init; }
        public double Y { get; init; }
        public double Width { get; init; }
        public double Height { get; init; }

        public static NormalizedAreaDto From(NormalizedArea area)
        {
            return new NormalizedAreaDto
            {
                X = area.X,
                Y = area.Y,
                Width = area.Width,
                Height = area.Height
            };
        }
    }
}
