using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using StickCardRoguelike.Generation;
using Xunit;

namespace Game.Generation.Tests;

public sealed class CampaignGenerationWorkflowTests
{
    [Fact]
    public async Task TemplateProviderProducesValidatedGeneratedCampaign()
    {
        TestContent content = TestContent.Create();
        var workflow = new CampaignGenerationWorkflow(
            new TemplateCampaignDraftProvider(content.Fallback),
            new CampaignDraftCompiler(content.Catalog),
            content.Fallback,
            TimeSpan.FromSeconds(2));

        CampaignGenerationResult result = await workflow.GenerateAsync(CreateRequest());

        Assert.Equal(CampaignGenerationSource.Generated, result.Source);
        Assert.Equal(CampaignGenerationFailureCode.None, result.FailureCode);
        Assert.Equal(1, result.ProviderAttempts);
        Assert.Equal("generated.campaign-request-001", result.Blueprint.Id);
        Assert.Equal("campaign.campaign-request-001.seed-42", result.Blueprint.ContentVariantId);
        Assert.Equal("deterministic-template", result.Provider);
        Assert.Equal(content.Fallback.Nodes.Select(node => node.Id), result.Blueprint.Nodes.Select(node => node.Id));
    }

    [Fact]
    public async Task InvalidInitialDraftGetsOneRepairAttempt()
    {
        TestContent content = TestContent.Create();
        var provider = new FakeProvider(
            content.CreateDraft(encounterOverride: "encounter.unknown"),
            content.CreateDraft());
        var workflow = CreateWorkflow(content, provider);

        CampaignGenerationResult result = await workflow.GenerateAsync(CreateRequest());

        Assert.Equal(CampaignGenerationSource.Repaired, result.Source);
        Assert.Equal(CampaignGenerationFailureCode.None, result.FailureCode);
        Assert.Equal(2, result.ProviderAttempts);
        Assert.Equal(1, provider.GenerateCalls);
        Assert.Equal(1, provider.RepairCalls);
        Assert.Contains(CampaignDraftIssue.UnknownEncounter, provider.RepairIssues!);
    }

    [Fact]
    public async Task TwoInvalidDraftsUseGuaranteedFallback()
    {
        TestContent content = TestContent.Create();
        GeneratedCampaignDraft invalid = content.CreateDraft(
            rewardTemplateOverride: "missing/reward");
        var provider = new FakeProvider(invalid, invalid);

        CampaignGenerationResult result = await CreateWorkflow(content, provider)
            .GenerateAsync(CreateRequest());

        Assert.True(result.UsedFallback);
        Assert.Same(content.Fallback, result.Blueprint);
        Assert.Equal(CampaignGenerationFailureCode.InvalidOutput, result.FailureCode);
        Assert.Equal(2, result.ProviderAttempts);
    }

    [Fact]
    public async Task ProviderFailureDoesNotLeakAndUsesFallback()
    {
        TestContent content = TestContent.Create();
        var provider = new FakeProvider(content.CreateDraft(), content.CreateDraft())
        {
            GenerateException = new InvalidOperationException("secret provider details")
        };

        CampaignGenerationResult result = await CreateWorkflow(content, provider)
            .GenerateAsync(CreateRequest());

        Assert.True(result.UsedFallback);
        Assert.Equal(CampaignGenerationFailureCode.ProviderFailure, result.FailureCode);
        Assert.Null(result.Provider);
        Assert.Equal(1, result.ProviderAttempts);
        Assert.Equal(0, provider.RepairCalls);
    }

    [Fact]
    public async Task ProviderTimeoutUsesFallback()
    {
        TestContent content = TestContent.Create();
        var provider = new FakeProvider(content.CreateDraft(), content.CreateDraft())
        {
            WaitForCancellation = true
        };
        var workflow = CreateWorkflow(content, provider, TimeSpan.FromMilliseconds(20));

        CampaignGenerationResult result = await workflow.GenerateAsync(CreateRequest());

        Assert.True(result.UsedFallback);
        Assert.Equal(CampaignGenerationFailureCode.ProviderTimeout, result.FailureCode);
    }

    [Fact]
    public async Task CallerCancellationIsPropagatedInsteadOfStartingFallback()
    {
        TestContent content = TestContent.Create();
        var provider = new FakeProvider(content.CreateDraft(), content.CreateDraft())
        {
            WaitForCancellation = true
        };
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            CreateWorkflow(content, provider).GenerateAsync(CreateRequest(), cancellation.Token));
    }

    [Fact]
    public void CompilerCopiesTrustedRewardMechanicsFromTemplate()
    {
        TestContent content = TestContent.Create();
        CampaignDraftValidationResult validation = new CampaignDraftCompiler(content.Catalog)
            .Compile(CreateRequest(), content.CreateDraft());

        Assert.True(validation.IsValid);
        CampaignNodeDefinition rewards = validation.Blueprint!.GetRequiredNode("reward-1");
        Assert.Equal(2, rewards.CardRewards.Count);
        CampaignCardReward card = rewards.CardRewards.First();
        CampaignWeaponReward weapon = rewards.WeaponRewards.Single();
        Assert.Equal("card.light", card.CardDefinitionId);
        Assert.Equal(WeaponClassIds.OneHandedSword.Value, weapon.WeaponClassId);
        Assert.Equal("visual.sword", weapon.VisualAssetId);
        Assert.Equal(CampaignWeaponRarity.Rare, weapon.Rarity);
        Assert.Equal(WeaponBuildIds.Power, weapon.BuildId);
    }

    [Fact]
    public void CompilerAcceptsControlledBranchThatMergesBeforeBoss()
    {
        TestContent content = TestContent.Create();
        GeneratedCampaignDraft linear = content.CreateDraft();
        var edges = new Dictionary<string, string[]>
        {
            ["battle-1"] = new[] { "battle-2", "elite-1" },
            ["battle-2"] = new[] { "reward-1" },
            ["elite-1"] = new[] { "reward-1" },
            ["reward-1"] = new[] { "boss-1" },
            ["boss-1"] = Array.Empty<string>()
        };
        var branching = new GeneratedCampaignDraft(
            linear.Nodes.Select(node => new GeneratedCampaignNodeDraft(
                node.Id,
                node.DisplayName,
                node.Description,
                node.Kind,
                node.EncounterId,
                edges[node.Id],
                node.Rewards)),
            linear.EntryNodeIds,
            linear.Provider,
            linear.Model,
            linear.ProviderRequestId);

        CampaignDraftValidationResult validation = new CampaignDraftCompiler(content.Catalog)
            .Compile(CreateRequest(), branching);

        Assert.True(validation.IsValid);
        Assert.Equal(
            new[] { "battle-2", "elite-1" },
            validation.Blueprint!.GetRequiredNode("battle-1").NextNodeIds);
    }

    [Fact]
    public void CompilerRejectsRewardThatExistsOnOnlyOneOptionalPath()
    {
        TestContent content = TestContent.Create();
        GeneratedCampaignDraft linear = content.CreateDraft();
        var edges = new Dictionary<string, string[]>
        {
            ["battle-1"] = new[] { "reward-1", "battle-2" },
            ["reward-1"] = new[] { "elite-1" },
            ["battle-2"] = new[] { "elite-1" },
            ["elite-1"] = new[] { "boss-1" },
            ["boss-1"] = Array.Empty<string>()
        };
        var draft = new GeneratedCampaignDraft(
            linear.Nodes.Select(node => new GeneratedCampaignNodeDraft(
                node.Id,
                node.DisplayName,
                node.Description,
                node.Kind,
                node.EncounterId,
                edges[node.Id],
                node.Rewards)),
            linear.EntryNodeIds,
            linear.Provider,
            linear.Model,
            linear.ProviderRequestId);

        CampaignDraftValidationResult validation = new CampaignDraftCompiler(content.Catalog)
            .Compile(CreateRequest(), draft);

        Assert.False(validation.IsValid);
        Assert.Contains(CampaignDraftIssue.InvalidCompositionBudget, validation.Issues);
    }

    [Fact]
    public void CompilerRejectsTooManyRewardNodesForRequestedLength()
    {
        TestContent content = TestContent.Create();
        GeneratedCampaignDraft linear = content.CreateDraft();
        string rewardTemplate = CampaignDraftCompiler.RewardTemplateId(
            content.Fallback.Id,
            "reward-a");
        GeneratedCampaignNodeDraft[] nodes = linear.Nodes
            .Select(node => node.Id == "battle-2"
                ? new GeneratedCampaignNodeDraft(
                    node.Id,
                    node.DisplayName,
                    node.Description,
                    CampaignNodeKind.Reward,
                    null,
                    node.NextNodeIds,
                    new[]
                    {
                        new GeneratedCampaignRewardDraft("extra-a", rewardTemplate),
                        new GeneratedCampaignRewardDraft("extra-b", rewardTemplate),
                        new GeneratedCampaignRewardDraft("extra-c", rewardTemplate)
                    })
                : node)
            .ToArray();
        var draft = new GeneratedCampaignDraft(
            nodes,
            linear.EntryNodeIds,
            linear.Provider,
            linear.Model,
            linear.ProviderRequestId);

        CampaignDraftValidationResult validation = new CampaignDraftCompiler(content.Catalog)
            .Compile(CreateRequest(), draft);

        Assert.False(validation.IsValid);
        Assert.Contains(CampaignDraftIssue.InvalidCompositionBudget, validation.Issues);
    }

    [Theory]
    [InlineData(CampaignLength.Short, 4, 6, 1)]
    [InlineData(CampaignLength.Standard, 7, 9, 2)]
    [InlineData(CampaignLength.Long, 10, 12, 3)]
    public void CompositionBudgetIsExplicitForEveryCampaignLength(
        CampaignLength length,
        int minimumNodes,
        int maximumNodes,
        int rewardNodes)
    {
        CampaignCompositionBudget budget = CampaignCompositionBudget.For(length);

        Assert.Equal(minimumNodes, budget.MinimumNodes);
        Assert.Equal(maximumNodes, budget.MaximumNodes);
        Assert.Equal(rewardNodes, budget.RewardNodes);
        Assert.Equal(rewardNodes, budget.MaximumEliteBattles);
        Assert.Equal(rewardNodes, budget.MaximumAutomaticEliteRewards);
    }

    [Fact]
    public void CompilerCopiesOneTrustedEliteVictoryReward()
    {
        TestContent content = TestContent.Create();
        GeneratedCampaignDraft linear = content.CreateDraft();
        GeneratedCampaignNodeDraft[] nodes = linear.Nodes
            .Select(node => node.Id == "elite-1"
                ? new GeneratedCampaignNodeDraft(
                    node.Id,
                    node.DisplayName,
                    node.Description,
                    node.Kind,
                    node.EncounterId,
                    node.NextNodeIds,
                    new[]
                    {
                        new GeneratedCampaignRewardDraft(
                            "elite-victory",
                            CampaignDraftCompiler.RewardTemplateId(
                                content.Fallback.Id,
                                "reward-a"))
                    })
                : node)
            .ToArray();
        var draft = new GeneratedCampaignDraft(
            nodes,
            linear.EntryNodeIds,
            linear.Provider,
            linear.Model,
            linear.ProviderRequestId);

        CampaignDraftValidationResult validation = new CampaignDraftCompiler(content.Catalog)
            .Compile(CreateRequest(), draft);

        Assert.True(validation.IsValid);
        CampaignCardReward reward = Assert.IsType<CampaignCardReward>(
            Assert.Single(validation.Blueprint!.GetRequiredNode("elite-1").Rewards));
        Assert.Equal("card.light", reward.CardDefinitionId);
    }

    [Fact]
    public void CompilerRejectsEncounterInAnUnapprovedNodeRole()
    {
        TestContent content = TestContent.Create();
        GeneratedCampaignDraft draft = content.CreateDraft(
            firstNodeKindOverride: CampaignNodeKind.EliteBattle);

        CampaignDraftValidationResult validation = new CampaignDraftCompiler(content.Catalog)
            .Compile(CreateRequest(), draft);

        Assert.False(validation.IsValid);
        Assert.Contains(CampaignDraftIssue.UnsupportedEncounterKind, validation.Issues);
    }

    [Fact]
    public void CompilerRejectsRepeatedDisplayNames()
    {
        TestContent content = TestContent.Create();
        GeneratedCampaignDraft draft = content.CreateDraft(displayNameOverride: "Same Place");

        CampaignDraftValidationResult validation = new CampaignDraftCompiler(content.Catalog)
            .Compile(CreateRequest(), draft);

        Assert.False(validation.IsValid);
        Assert.Contains(CampaignDraftIssue.DuplicateDisplayName, validation.Issues);
    }

    [Fact]
    public void CompilerRejectsCopiedEncounterDisplayNames()
    {
        TestContent content = TestContent.Create();
        GeneratedCampaignDraft draft = content.CreateDraft(
            firstDisplayNameOverride: " opening enemy! ");

        CampaignDraftValidationResult validation = new CampaignDraftCompiler(content.Catalog)
            .Compile(CreateRequest(), draft);

        Assert.False(validation.IsValid);
        Assert.Contains(CampaignDraftIssue.UnoriginalDisplayName, validation.Issues);
    }

    [Fact]
    public void RequestRejectsUnboundedOrInvalidInput()
    {
        Assert.Throws<ArgumentException>(() => new CampaignGenerationRequest(
            "Invalid ID",
            "Theme",
            CampaignLength.Short,
            CampaignDifficulty.Standard,
            1));
        Assert.Throws<ArgumentException>(() => new CampaignGenerationRequest(
            "valid-id",
            new string('x', CampaignGenerationRequest.MaximumThemeLength + 1),
            CampaignLength.Short,
            CampaignDifficulty.Standard,
            1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CampaignGenerationRequest(
            "valid-id",
            "Theme",
            CampaignLength.Short,
            CampaignDifficulty.Standard,
            -1));
    }

    private static CampaignGenerationRequest CreateRequest()
    {
        return new CampaignGenerationRequest(
            "campaign-request-001",
            "Ruins beneath a dark moon",
            CampaignLength.Short,
            CampaignDifficulty.Standard,
            42);
    }

    private static CampaignGenerationWorkflow CreateWorkflow(
        TestContent content,
        ICampaignDraftProvider provider,
        TimeSpan? timeout = null)
    {
        return new CampaignGenerationWorkflow(
            provider,
            new CampaignDraftCompiler(content.Catalog),
            content.Fallback,
            timeout ?? TimeSpan.FromSeconds(2));
    }

    private sealed class FakeProvider : ICampaignDraftProvider
    {
        private readonly GeneratedCampaignDraft initial;
        private readonly GeneratedCampaignDraft repaired;

        public FakeProvider(
            GeneratedCampaignDraft initial,
            GeneratedCampaignDraft repaired)
        {
            this.initial = initial;
            this.repaired = repaired;
        }

        public int GenerateCalls { get; private set; }
        public int RepairCalls { get; private set; }
        public IReadOnlyList<CampaignDraftIssue>? RepairIssues { get; private set; }
        public Exception? GenerateException { get; set; }
        public bool WaitForCancellation { get; set; }

        public async Task<GeneratedCampaignDraft> GenerateAsync(
            CampaignGenerationRequest request,
            CancellationToken cancellationToken)
        {
            GenerateCalls++;
            if (GenerateException is not null)
            {
                throw GenerateException;
            }

            if (WaitForCancellation)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return initial;
        }

        public Task<GeneratedCampaignDraft> RepairAsync(
            CampaignGenerationRequest request,
            GeneratedCampaignDraft invalidDraft,
            IReadOnlyList<CampaignDraftIssue> issues,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RepairCalls++;
            RepairIssues = issues;
            return Task.FromResult(repaired);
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
            var version = new ContentVersion("campaign-generation-test");
            var card = new CardDefinition("card.light", "Light Strike", AttackType.Light, 2);
            var deck = new DeckDefinition(
                "deck.test",
                new[] { new DeckCardEntry(card.Id, 10) });
            EncounterDefinition[] encounters =
            {
                new EncounterDefinition(
                    "encounter.opening",
                    "Opening Enemy",
                    CharacterId.Lasswell,
                    deck.Id,
                    EnemyPlanStyle.Training),
                new EncounterDefinition(
                    "encounter.second",
                    "Second Enemy",
                    CharacterId.Lasswell,
                    deck.Id,
                    EnemyPlanStyle.Adaptive),
                new EncounterDefinition(
                    "encounter.elite",
                    "Elite Enemy",
                    CharacterId.Rain,
                    deck.Id,
                    EnemyPlanStyle.Combo),
                new EncounterDefinition(
                    "encounter.boss",
                    "Boss Enemy",
                    CharacterId.Lasswell,
                    deck.Id,
                    EnemyPlanStyle.Combo)
            };
            var fallback = new CampaignBlueprint(
                "campaign.fallback",
                version,
                new[]
                {
                    new CampaignNodeDefinition(
                        "battle-1",
                        "Opening",
                        CampaignNodeKind.Battle,
                        "encounter.opening",
                        new[] { "reward-1" }),
                    new CampaignNodeDefinition(
                        "reward-1",
                        "Reward",
                        CampaignNodeKind.Reward,
                        null,
                        new[] { "battle-2" },
                        new CampaignRewardDefinition[]
                        {
                            new CampaignCardReward("reward-a", card.Id),
                            new CampaignCardReward("reward-b", card.Id),
                            new CampaignWeaponReward(
                                "reward-c",
                                WeaponClassIds.OneHandedSword.Value,
                                "visual.sword",
                                "Silver Sword",
                                CampaignWeaponRarity.Rare)
                        }),
                    new CampaignNodeDefinition(
                        "battle-2",
                        "Crossroads",
                        CampaignNodeKind.Battle,
                        "encounter.second",
                        new[] { "elite-1" }),
                    new CampaignNodeDefinition(
                        "elite-1",
                        "Guardian",
                        CampaignNodeKind.EliteBattle,
                        "encounter.elite",
                        new[] { "boss-1" }),
                    new CampaignNodeDefinition(
                        "boss-1",
                        "Final Gate",
                        CampaignNodeKind.BossBattle,
                        "encounter.boss",
                        Array.Empty<string>())
                },
                new[] { "battle-1" });
            var catalog = new GameContentCatalog(
                version,
                new[] { card },
                new[] { deck },
                new[] { fallback },
                encounters);
            return new TestContent(catalog, fallback);
        }

        public GeneratedCampaignDraft CreateDraft(
            string? encounterOverride = null,
            string? rewardTemplateOverride = null,
            CampaignNodeKind? firstNodeKindOverride = null,
            string? displayNameOverride = null,
            string? firstDisplayNameOverride = null)
        {
            GeneratedCampaignNodeDraft[] nodes = Fallback.Nodes
                .Select((node, nodeIndex) => new GeneratedCampaignNodeDraft(
                    node.Id,
                    nodeIndex == 0 && firstDisplayNameOverride is not null
                        ? firstDisplayNameOverride
                        : displayNameOverride ?? node.DisplayName,
                    nodeIndex == 0 && firstNodeKindOverride.HasValue
                        ? firstNodeKindOverride.Value
                        : node.Kind,
                    nodeIndex == 0 && encounterOverride is not null
                        ? encounterOverride
                        : node.EncounterId,
                    node.NextNodeIds,
                    node.Rewards.Select((reward, rewardIndex) =>
                        new GeneratedCampaignRewardDraft(
                            reward.Id,
                            rewardTemplateOverride is not null && rewardIndex == 0
                                ? rewardTemplateOverride
                                : CampaignDraftCompiler.RewardTemplateId(
                                    Fallback.Id,
                                    reward.Id)))))
                .ToArray();
            return new GeneratedCampaignDraft(
                nodes,
                Fallback.EntryNodeIds,
                "fake-provider",
                "fake-model",
                "provider-request-1");
        }
    }
}
