using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using StickCardRoguelike.Content;
using StickCardRoguelike.Generation;
using StickCardRoguelike.Generation.LocalAi;
using Xunit;

namespace Game.Generation.Tests;

public sealed class LocalAiWeaponImageProviderTests
{
    [Fact]
    public async Task GenerateAsync_MapsSharedRequestAndReturnsVersionedPng()
    {
        var handler = new RecordingHandler(request =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(new byte[] { 0x89, 0x50, 0x4E, 0x47 })
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            response.Headers.Add(LocalAiWeaponImageProvider.ProviderHeader, "local-ai-worker");
            response.Headers.Add(LocalAiWeaponImageProvider.ModelHeader, "procedural-placeholder-v1");
            response.Headers.Add(LocalAiWeaponImageProvider.RequestIdHeader, "weapon-request-001");
            return response;
        });
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://127.0.0.1:8765/")
        };
        var provider = new LocalAiWeaponImageProvider(client);

        GeneratedWeaponImage result = await provider.GenerateAsync(CreateRequest(), default);

        Assert.Equal("local-ai-worker", result.Provider);
        Assert.Equal("procedural-placeholder-v1", result.Model);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, result.Bytes.ToArray());
        Assert.Equal("http://127.0.0.1:8765/v1/weapons/generate", handler.RequestUri?.AbsoluteUri);

        using JsonDocument json = JsonDocument.Parse(handler.RequestBody!);
        JsonElement root = json.RootElement;
        Assert.Equal(2, root.GetProperty("formatVersion").GetInt32());
        Assert.Equal("weapon.one-handed-sword", root.GetProperty("weaponClassId").GetString());
        Assert.Equal("Blade", root.GetProperty("rigProfile").GetString());
        Assert.Contains("arming sword", root.GetProperty("shapeDescription").GetString());
        Assert.Equal("Rare", root.GetProperty("rarity").GetString());
        Assert.Equal(512, root.GetProperty("canvas").GetProperty("width").GetInt32());
        Assert.Equal(42, root.GetProperty("variationSeed").GetInt32());
    }

    [Fact]
    public void Constructor_RejectsRemoteOrTlsEndpoints()
    {
        using var remoteClient = new HttpClient { BaseAddress = new Uri("http://example.com/") };
        using var tlsClient = new HttpClient { BaseAddress = new Uri("https://127.0.0.1:8765/") };

        Assert.Throws<ArgumentException>(() => new LocalAiWeaponImageProvider(remoteClient));
        Assert.Throws<ArgumentException>(() => new LocalAiWeaponImageProvider(tlsClient));
    }

    [Fact]
    public async Task GenerateAsync_RejectsUnexpectedContentTypeBeforeReadingResult()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("not an image", Encoding.UTF8, "application/json")
        });
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:8765/")
        };
        var provider = new LocalAiWeaponImageProvider(client);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            provider.GenerateAsync(CreateRequest(), default));
    }

    private static WeaponGenerationRequest CreateRequest()
    {
        return new WeaponGenerationRequest(
            "weapon-request-001",
            WeaponClassCatalog.BuiltIn.GetRequired(WeaponClassIds.OneHandedSword),
            "Solar knight",
            "Polished steel and amber",
            WeaponVisualRarity.Rare,
            new[] { "#F5F2DC", "#F2B84B", "#334455" },
            new WeaponCanvas(512, 1024),
            new NormalizedArea(0.08d, 0.03d, 0.84d, 0.94d),
            new NormalizedArea(0.42d, 0.03d, 0.16d, 0.1d),
            WeaponOutlineStyle.Clean,
            WeaponLightDirection.UpperLeft,
            42);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> createResponse;

        public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> createResponse)
        {
            this.createResponse = createResponse;
        }

        public Uri? RequestUri { get; private set; }
        public byte[]? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            RequestBody = request.Content is null
                ? Array.Empty<byte>()
                : await request.Content.ReadAsByteArrayAsync(cancellationToken);
            return createResponse(request);
        }
    }
}
