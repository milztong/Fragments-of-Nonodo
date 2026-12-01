using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Application.Tests;

public sealed class CampaignApplicationServiceTests
{
    [Fact]
    public void ServicePersistsEveryCampaignTransition()
    {
        var repository = new InMemoryCampaignRunRepository();
        var service = new CampaignApplicationService(repository);
        CampaignBlueprint blueprint = CreateBlueprint();
        service.CreateRun(new CreateCampaignRunRequest(
            "run-1",
            blueprint,
            StartingDeck(),
            StartingWeapons(),
            "weapon-sword"));

        service.SelectNode("run-1", "battle");
        service.RegisterBattleVictory("run-1");
        service.SelectNode("run-1", "reward");
        CampaignRewardResult reward = service.ChooseReward(
            "run-1",
            "reward-a",
            "reward-001");

        Assert.Equal("card.light", reward.Card!.DefinitionId);
        Assert.Equal(4, repository.SaveCount);
        Assert.Equal(CampaignRunPhase.Map, service.GetRun("run-1").Phase);
    }

    [Fact]
    public void ServiceRestoresSnapshotThroughSuppliedCatalogBoundary()
    {
        CampaignBlueprint blueprint = CreateBlueprint();
        var originalRepository = new InMemoryCampaignRunRepository();
        var originalService = new CampaignApplicationService(originalRepository);
        CampaignRun original = originalService.CreateRun(new CreateCampaignRunRequest(
            "run-1",
            blueprint,
            StartingDeck(),
            StartingWeapons(),
            "weapon-sword"));
        originalService.SelectNode("run-1", "battle");
        CampaignRunSnapshot snapshot = original.CreateSnapshot();

        var restoredService = new CampaignApplicationService(
            new InMemoryCampaignRunRepository());
        CampaignRun restored = restoredService.RestoreRun(
            snapshot,
            value => CampaignRun.Restore(value, blueprint));

        Assert.Equal(CampaignRunPhase.Battle, restored.Phase);
        Assert.Equal("battle", restored.CurrentNodeId);
        Assert.Equal("run-1", restoredService.GetRun("run-1").RunId);
    }

    [Fact]
    public void ServicePersistsEquippedWeapon()
    {
        var repository = new InMemoryCampaignRunRepository();
        var service = new CampaignApplicationService(repository);
        service.CreateRun(new CreateCampaignRunRequest(
            "run-1",
            CreateBlueprint(),
            StartingDeck(),
            StartingWeapons(),
            "weapon-sword"));

        service.EquipWeapon("run-1", "weapon-greatsword");

        Assert.Equal("weapon-greatsword", service.GetRun("run-1").EquippedWeaponInstanceId);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public void ServicePersistsAutomaticEliteVictoryReward()
    {
        var repository = new InMemoryCampaignRunRepository();
        var service = new CampaignApplicationService(repository);
        var blueprint = new CampaignBlueprint(
            "campaign.elite-bonus",
            new ContentVersion("content"),
            new[]
            {
                new CampaignNodeDefinition(
                    "elite",
                    "Elite",
                    CampaignNodeKind.EliteBattle,
                    "elite-encounter",
                    new[] { "boss" },
                    new CampaignRewardDefinition[]
                    {
                        new CampaignCardReward("elite-bonus", "card.light")
                    }),
                new CampaignNodeDefinition(
                    "boss",
                    "Boss",
                    CampaignNodeKind.BossBattle,
                    "boss-encounter",
                    Array.Empty<string>())
            },
            new[] { "elite" });
        service.CreateRun(new CreateCampaignRunRequest(
            "run-1",
            blueprint,
            StartingDeck(),
            StartingWeapons(),
            "weapon-sword"));
        service.SelectNode("run-1", "elite");

        CampaignRewardResult? result = service.RegisterBattleVictory("run-1");

        Assert.NotNull(result);
        Assert.Equal("run-1:elite:victory-reward", result!.Card!.InstanceId);
        Assert.Equal(2, service.GetRun("run-1").Deck.Count);
        Assert.Equal(2, repository.SaveCount);
    }

    private static CampaignBlueprint CreateBlueprint()
    {
        return new CampaignBlueprint(
            "campaign",
            new ContentVersion("content"),
            new[]
            {
                new CampaignNodeDefinition(
                    "battle",
                    "Battle",
                    CampaignNodeKind.Battle,
                    "encounter",
                    new[] { "reward" }),
                new CampaignNodeDefinition(
                    "reward",
                    "Reward",
                    CampaignNodeKind.Reward,
                    null,
                    new[] { "boss" },
                    new[]
                    {
                        new CampaignCardReward("reward-a", "card.light"),
                        new CampaignCardReward("reward-b", "card.light"),
                        new CampaignCardReward("reward-c", "card.light")
                    }),
                new CampaignNodeDefinition(
                    "boss",
                    "Boss",
                    CampaignNodeKind.BossBattle,
                    "boss-encounter",
                    Array.Empty<string>())
            },
            new[] { "battle" });
    }

    private static CardInstanceSnapshot[] StartingDeck()
    {
        return new[] { new CardInstanceSnapshot("starter-001", "card.light") };
    }

    private static CampaignWeaponSnapshot[] StartingWeapons()
    {
        return new[]
        {
            new CampaignWeaponSnapshot(
                "weapon-sword",
                "weapon.one-handed-sword",
                "visual.sword",
                "Sword"),
            new CampaignWeaponSnapshot(
                "weapon-greatsword",
                "weapon.greatsword",
                "visual.greatsword",
                "Greatsword")
        };
    }
}
