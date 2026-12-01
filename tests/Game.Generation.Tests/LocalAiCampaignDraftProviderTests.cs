using System.Net;
using System.Net.Http;
using System.Text;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using StickCardRoguelike.Generation;
using StickCardRoguelike.Generation.LocalAi;
using Xunit;

namespace Game.Generation.Tests;

public sealed class LocalAiCampaignDraftProviderTests
{
    [Fact]
    public async Task GenerateSendsTrustedCatalogAndParsesDraft()
    {
        TestContent content = TestContent.Create();
        var handler = new RecordingHandler(CreateResponse());
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://127.0.0.1:8766/")
        };
        var provider = new LocalAiCampaignDraftProvider(client, content.Catalog);

        GeneratedCampaignDraft result = await provider.GenerateAsync(CreateRequest(), default);

        Assert.Equal(HttpMethod.Post, handler.RequestMethod);
        Assert.Equal("/v1/campaigns/generate", handler.RequestPath);
        Assert.Contains("\"encounter.opening\"", handler.RequestBody);
        Assert.Contains("\"campaign.fallback/reward-a\"", handler.RequestBody);
        Assert.Contains("\"languageCode\":\"de\"", handler.RequestBody);
        Assert.Contains("\"invalidDraft\":null", handler.RequestBody);
        Assert.Equal("local-ai-worker", result.Provider);
        Assert.Equal(5, result.Nodes.Count);
    }

    [Fact]
    public async Task RepairSendsInvalidDraftAndIssues()
    {
        TestContent content = TestContent.Create();
        var handler = new RecordingHandler(CreateResponse());
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:8766/")
        };
        var provider = new LocalAiCampaignDraftProvider(client, content.Catalog);

        await provider.RepairAsync(
            CreateRequest(),
            content.CreateDraft(),
            new[] { CampaignDraftIssue.InvalidGraph },
            default);

        Assert.Equal("/v1/campaigns/repair", handler.RequestPath);
        Assert.Contains("\"issues\":[\"InvalidGraph\"]", handler.RequestBody);
        Assert.Contains("\"invalidDraft\":{", handler.RequestBody);
    }

    [Fact]
    public void RemoteWorkerAddressIsRejected()
    {
        using var client = new HttpClient { BaseAddress = new Uri("https://example.com/") };
        Assert.Throws<ArgumentException>(() =>
            new LocalAiCampaignDraftProvider(client, TestContent.Create().Catalog));
    }

    [Fact]
    public async Task InvalidResponseVersionIsRejected()
    {
        TestContent content = TestContent.Create();
        using var client = new HttpClient(new RecordingHandler(
            CreateResponse().Replace("\"formatVersion\":2", "\"formatVersion\":99")))
        {
            BaseAddress = new Uri("http://127.0.0.1:8766/")
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new LocalAiCampaignDraftProvider(client, content.Catalog)
                .GenerateAsync(CreateRequest(), default));
    }

    private static CampaignGenerationRequest CreateRequest()
    {
        return new CampaignGenerationRequest(
            "campaign-request-001",
            "Dark ruins",
            CampaignLength.Short,
            CampaignDifficulty.Standard,
            42);
    }

    private static string CreateResponse()
    {
        return string.Concat(
            "{\"formatVersion\":2,\"provider\":\"local-ai-worker\",\"model\":\"test-model\",",
            "\"providerRequestId\":\"provider-1\",\"nodes\":[",
            "{\"id\":\"battle-1\",\"displayName\":\"Opening\",\"description\":\"A shadow blocks the old road.\",\"kind\":\"Battle\",",
            "\"encounterId\":\"encounter.opening\",\"nextNodeIds\":[\"reward-1\"],\"rewards\":[]},",
            "{\"id\":\"reward-1\",\"displayName\":\"Reward\",\"description\":\"Three relics wait in a silent shrine.\",\"kind\":\"Reward\",",
            "\"encounterId\":null,\"nextNodeIds\":[\"battle-2\"],\"rewards\":[",
            "{\"id\":\"reward-a\",\"templateId\":\"campaign.fallback/reward-a\"},",
            "{\"id\":\"reward-b\",\"templateId\":\"campaign.fallback/reward-b\"},",
            "{\"id\":\"reward-c\",\"templateId\":\"campaign.fallback/reward-c\"}]},",
            "{\"id\":\"battle-2\",\"displayName\":\"Crossroads\",\"description\":\"Cold mist coils around the crossroads.\",\"kind\":\"Battle\",",
            "\"encounterId\":\"encounter.second\",\"nextNodeIds\":[\"elite-1\"],\"rewards\":[]},",
            "{\"id\":\"elite-1\",\"displayName\":\"Guardian\",\"description\":\"An infamous guardian steps from the dark.\",\"kind\":\"EliteBattle\",",
            "\"encounterId\":\"encounter.elite\",\"nextNodeIds\":[\"boss-1\"],\"rewards\":[]},",
            "{\"id\":\"boss-1\",\"displayName\":\"Final Enemy\",\"description\":\"The final enemy waits beneath a broken crown.\",\"kind\":\"BossBattle\",",
            "\"encounterId\":\"encounter.boss\",\"nextNodeIds\":[],\"rewards\":[]}],",
            "\"entryNodeIds\":[\"battle-1\"]}");
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly string responseBody;

        public RecordingHandler(string responseBody)
        {
            this.responseBody = responseBody;
        }

        public HttpMethod? RequestMethod { get; private set; }
        public string? RequestPath { get; private set; }
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestMethod = request.Method;
            RequestPath = request.RequestUri!.AbsolutePath;
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class TestContent
    {
        private TestContent(GameContentCatalog catalog, CampaignBlueprint fallback)
        {
            Catalog = catalog;
            Fallback = fallback;
        }

        public GameContentCatalog Catalog { get; }
        public CampaignBlueprint Fallback { get; }

        public static TestContent Create()
        {
            var version = new ContentVersion("local-campaign-ai-test");
            var card = new CardDefinition("card.light", "Light Strike", AttackType.Light, 2);
            var deck = new DeckDefinition("deck.test", new[] { new DeckCardEntry(card.Id, 10) });
            EncounterDefinition[] encounters =
            {
                new("encounter.opening", "Opening", CharacterId.Lasswell, deck.Id, EnemyPlanStyle.Training),
                new("encounter.second", "Crossroads", CharacterId.Lasswell, deck.Id, EnemyPlanStyle.Adaptive),
                new("encounter.elite", "Guardian", CharacterId.Rain, deck.Id, EnemyPlanStyle.Combo),
                new("encounter.boss", "Final Enemy", CharacterId.Lasswell, deck.Id, EnemyPlanStyle.Combo)
            };
            var fallback = new CampaignBlueprint(
                "campaign.fallback",
                version,
                new[]
                {
                    new CampaignNodeDefinition("battle-1", "Opening", CampaignNodeKind.Battle, "encounter.opening", new[] { "reward-1" }),
                    new CampaignNodeDefinition("reward-1", "Reward", CampaignNodeKind.Reward, null, new[] { "battle-2" }, new CampaignRewardDefinition[]
                    {
                        new CampaignCardReward("reward-a", card.Id),
                        new CampaignCardReward("reward-b", card.Id),
                        new CampaignWeaponReward("reward-c", WeaponClassIds.OneHandedSword.Value, "visual.sword", "Silver Sword")
                    }),
                    new CampaignNodeDefinition("battle-2", "Crossroads", CampaignNodeKind.Battle, "encounter.second", new[] { "elite-1" }),
                    new CampaignNodeDefinition("elite-1", "Guardian", CampaignNodeKind.EliteBattle, "encounter.elite", new[] { "boss-1" }),
                    new CampaignNodeDefinition("boss-1", "Final Enemy", CampaignNodeKind.BossBattle, "encounter.boss", Array.Empty<string>())
                },
                new[] { "battle-1" });
            return new TestContent(
                new GameContentCatalog(version, new[] { card }, new[] { deck }, new[] { fallback }, encounters),
                fallback);
        }

        public GeneratedCampaignDraft CreateDraft()
        {
            return new GeneratedCampaignDraft(
                Fallback.Nodes.Select(node => new GeneratedCampaignNodeDraft(
                    node.Id,
                    node.DisplayName,
                    node.Kind,
                    node.EncounterId,
                    node.NextNodeIds,
                    node.Rewards.Select(reward => new GeneratedCampaignRewardDraft(
                        reward.Id,
                        CampaignDraftCompiler.RewardTemplateId(Fallback.Id, reward.Id))))),
                Fallback.EntryNodeIds,
                "test",
                "test",
                "test-1");
        }
    }
}
