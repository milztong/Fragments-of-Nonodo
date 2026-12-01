using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Content.Tests;

public sealed class GameContentCatalogTests
{
    [Fact]
    public void PrototypeCatalogBuildsStableStandardDeck()
    {
        GameContentCatalog catalog = CreatePrototypeCatalog();

        IReadOnlyList<CardInstance> deck = catalog.CreateDeck(
            PrototypeDeckIds.Standard,
            "swordsman");

        Assert.Equal(PrototypeGameContent.Version, catalog.Version);
        Assert.Equal(20, deck.Count);
        Assert.Equal("swordsman-001", deck[0].InstanceId);
        Assert.Equal("swordsman-020", deck[19].InstanceId);
        Assert.All(deck, card =>
        {
            Assert.Equal(PrototypeCardIds.StandardLightAttack, card.Definition.Id);
            Assert.Equal(AttackType.Light, card.Definition.AttackType);
            Assert.Equal(BattleRules.StandardCardDamage, card.Definition.Damage);
        });
        Assert.Equal(20, deck.Select(card => card.InstanceId).Distinct().Count());
        CampaignBlueprint campaign = catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun);
        Assert.Equal(5, campaign.Nodes.Count);
        Assert.Equal("battle-1", campaign.EntryNodeIds.Single());
        Assert.Equal(4, catalog.Encounters.Count);
        EncounterDefinition elite = catalog.GetRequiredEncounter(PrototypeEncounterIds.EliteBattle);
        Assert.Equal(CharacterId.Lasswell, elite.EnemyCharacterId);
        Assert.Equal(EnemyPlanStyle.Combo, elite.PlanStyle);
        EncounterDefinition boss = catalog.GetRequiredEncounter(PrototypeEncounterIds.BossBattle);
        Assert.Equal(2, boss.Phases.Count);
        Assert.Equal("veil", boss.GetPhase(51).Id);
        Assert.Equal("unleashed", boss.GetPhase(50).Id);
        Assert.Equal(EnemyPlanStyle.Combo, boss.GetPhase(0).PlanStyle);
    }

    [Fact]
    public void CatalogRejectsDuplicateCardIds()
    {
        var first = new CardDefinition("duplicate", "First", AttackType.Light, 1);
        var second = new CardDefinition("duplicate", "Second", AttackType.Heavy, 2);
        var deck = new DeckDefinition("deck", new[] { new DeckCardEntry("duplicate", 1) });

        Assert.Throws<ArgumentException>(() =>
            new GameContentCatalog(
                new ContentVersion("test"),
                new[] { first, second },
                new[] { deck }));
    }

    [Fact]
    public void CatalogRejectsDeckThatReferencesUnknownCard()
    {
        var card = new CardDefinition("known", "Known", AttackType.Light, 1);
        var deck = new DeckDefinition("deck", new[] { new DeckCardEntry("missing", 1) });

        Assert.Throws<ArgumentException>(() =>
            new GameContentCatalog(
                new ContentVersion("test"),
                new[] { card },
                new[] { deck }));
    }

    [Fact]
    public void DeckDefinitionsRejectDuplicateEntries()
    {
        Assert.Throws<ArgumentException>(() =>
            new DeckDefinition(
                "deck",
                new[]
                {
                    new DeckCardEntry("card", 1),
                    new DeckCardEntry("card", 2)
                }));
    }

    [Fact]
    public void CatalogRestoresSnapshotWithMatchingContentVersion()
    {
        GameContentCatalog catalog = CreatePrototypeCatalog();
        var match = new MatchState(
            catalog.Version,
            CharacterId.Rain,
            catalog.CreateDeck(PrototypeDeckIds.Standard, "p1"),
            CharacterId.Lasswell,
            catalog.CreateDeck(PrototypeDeckIds.Standard, "p2"),
            PlayerId.PlayerOne);

        MatchState restored = catalog.RestoreMatch(match.CreateSnapshot());

        Assert.Equal(catalog.Version, restored.ContentVersion);
        Assert.Equal("p1-001", restored.PlayerOne.Cards.Hand[0].InstanceId);
        Assert.Same(
            catalog.Cards.GetRequired(PrototypeCardIds.StandardLightAttack),
            restored.PlayerOne.Cards.Hand[0].Definition);
    }

    [Fact]
    public void CatalogRejectsSnapshotFromDifferentContentVersion()
    {
        GameContentCatalog catalog = CreatePrototypeCatalog();
        var foreignMatch = new MatchState(
            new ContentVersion("different-content"),
            CharacterId.Rain,
            catalog.CreateDeck(PrototypeDeckIds.Standard, "p1"),
            CharacterId.Lasswell,
            catalog.CreateDeck(PrototypeDeckIds.Standard, "p2"),
            PlayerId.PlayerOne);

        Assert.Throws<InvalidOperationException>(() =>
            catalog.RestoreMatch(foreignMatch.CreateSnapshot()));
    }

    [Fact]
    public void CatalogRestoresCampaignAndValidatesRewardCards()
    {
        GameContentCatalog catalog = CreatePrototypeCatalog();
        CampaignBlueprint blueprint = catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun);
        CampaignRun run = CampaignRun.Start(
            "run-1",
            blueprint,
            catalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "run-card"),
            StartingWeapons(),
            "weapon-sword");
        run.SelectNode("battle-1");

        CampaignRun restored = catalog.RestoreCampaignRun(run.CreateSnapshot());

        Assert.Equal(CampaignRunPhase.Battle, restored.Phase);
        Assert.Equal("battle-1", restored.CurrentNodeId);
        Assert.Equal(20, restored.Deck.Count);
    }

    private static CampaignWeaponSnapshot[] StartingWeapons()
    {
        return new[]
        {
            new CampaignWeaponSnapshot(
                "weapon-sword",
                "weapon.one-handed-sword",
                "default.training-sword",
                "Training Sword")
        };
    }

    [Fact]
    public void CatalogRejectsCampaignThatReferencesUnknownEncounter()
    {
        var standardCard = new CardDefinition("card", "Card", AttackType.Light, 1);
        var standardDeck = new DeckDefinition(
            "deck",
            new[] { new DeckCardEntry("card", 1) });
        var campaign = new CampaignBlueprint(
            "campaign",
            PrototypeGameContent.Version,
            new[]
            {
                new CampaignNodeDefinition(
                    "boss",
                    "Boss",
                    CampaignNodeKind.BossBattle,
                    "missing-encounter",
                    Array.Empty<string>())
            },
            new[] { "boss" });

        Assert.Throws<ArgumentException>(() => new GameContentCatalog(
            PrototypeGameContent.Version,
            new[] { standardCard },
            new[] { standardDeck },
            new[] { campaign }));
    }

    [Fact]
    public void CatalogRejectsCampaignThatRewardsUnknownWeaponClass()
    {
        var standardCard = new CardDefinition("card", "Card", AttackType.Light, 1);
        var standardDeck = new DeckDefinition(
            "deck",
            new[] { new DeckCardEntry("card", 1) });
        var encounter = new EncounterDefinition(
            "encounter",
            "Encounter",
            CharacterId.Lasswell,
            "deck",
            EnemyPlanStyle.Training);
        var campaign = new CampaignBlueprint(
            "campaign",
            PrototypeGameContent.Version,
            new[]
            {
                new CampaignNodeDefinition(
                    "reward",
                    "Reward",
                    CampaignNodeKind.Reward,
                    null,
                    new[] { "boss" },
                    new CampaignRewardDefinition[]
                    {
                        new CampaignCardReward("card-a", "card"),
                        new CampaignCardReward("card-b", "card"),
                        new CampaignWeaponReward(
                            "weapon-c",
                            "weapon.unknown",
                            "visual.unknown",
                            "Unknown")
                    }),
                new CampaignNodeDefinition(
                    "boss",
                    "Boss",
                    CampaignNodeKind.BossBattle,
                    "encounter",
                    Array.Empty<string>())
            },
            new[] { "reward" });

        Assert.Throws<ArgumentException>(() => new GameContentCatalog(
            PrototypeGameContent.Version,
            new[] { standardCard },
            new[] { standardDeck },
            new[] { campaign },
            new[] { encounter }));
    }

    [Fact]
    public void EncounterRejectsUnorderedPhaseThresholds()
    {
        Assert.Throws<ArgumentException>(() => new EncounterDefinition(
            "boss",
            "Boss",
            CharacterId.Lasswell,
            "deck",
            new[]
            {
                new EncounterPhaseDefinition("first", "First", 100, EnemyPlanStyle.Adaptive),
                new EncounterPhaseDefinition("second", "Second", 100, EnemyPlanStyle.Combo)
            }));
    }

    private static GameContentCatalog CreatePrototypeCatalog()
    {
        var standardCard = new CardDefinition(
            PrototypeCardIds.StandardLightAttack,
            "Leichte Karte",
            AttackType.Light,
            new[] { CardEffectDefinition.DirectDamage(BattleRules.StandardCardDamage) });
        var standardDeck = new DeckDefinition(
            PrototypeDeckIds.Standard,
            new[] { new DeckCardEntry(PrototypeCardIds.StandardLightAttack, 20) });
        return new GameContentCatalog(
            PrototypeGameContent.Version,
            new[] { standardCard },
            new[] { standardDeck },
            new[] { PrototypeCampaignContent.Create() },
            PrototypeEncounterContent.Create());
    }
}
