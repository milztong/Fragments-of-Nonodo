using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Domain.Tests;

public sealed class CampaignRunTests
{
    [Fact]
    public void RunTraversesBattleRewardAndBossToCompletion()
    {
        CampaignBlueprint blueprint = CreateBlueprint();
        CampaignRun run = StartRun(blueprint);

        Assert.Equal(CampaignRunPhase.Map, run.Phase);
        Assert.Equal(new[] { "battle-1" }, run.AvailableNodeIds);

        CampaignNodeDefinition battle = run.SelectNode("battle-1");
        Assert.Equal(CampaignNodeKind.Battle, battle.Kind);
        Assert.Equal(CampaignRunPhase.Battle, run.Phase);

        run.RegisterBattleVictory();
        Assert.Equal(new[] { "reward-1" }, run.AvailableNodeIds);

        run.SelectNode("reward-1");
        CampaignRewardResult reward = run.ChooseReward("reward-a", "reward-card-001");
        Assert.Equal(CampaignRewardKind.Card, reward.Kind);
        Assert.Equal("card.light", reward.Card!.DefinitionId);
        Assert.Equal(2, run.Deck.Count);
        Assert.Equal(new[] { "boss-1" }, run.AvailableNodeIds);

        run.SelectNode("boss-1");
        run.RegisterBattleVictory();

        Assert.Equal(CampaignRunPhase.Completed, run.Phase);
        Assert.Null(run.CurrentNodeId);
        Assert.Empty(run.AvailableNodeIds);
        Assert.Equal(new[] { "battle-1", "reward-1", "boss-1" }, run.CompletedNodeIds);
    }

    [Fact]
    public void DefeatEndsRunWithoutUnlockingAnotherNode()
    {
        CampaignRun run = StartRun(CreateBlueprint());
        run.SelectNode("battle-1");

        run.RegisterBattleDefeat();

        Assert.Equal(CampaignRunPhase.Failed, run.Phase);
        Assert.Equal("battle-1", run.CurrentNodeId);
        Assert.Empty(run.AvailableNodeIds);
        Assert.Throws<InvalidOperationException>(() => run.RegisterBattleVictory());
    }

    [Fact]
    public void SnapshotRestoresPendingRewardExactly()
    {
        CampaignBlueprint blueprint = CreateBlueprint();
        CampaignRun original = StartRun(blueprint);
        original.SelectNode("battle-1");
        original.RegisterBattleVictory();
        original.SelectNode("reward-1");

        CampaignRun restored = CampaignRun.Restore(original.CreateSnapshot(), blueprint);

        Assert.Equal(CampaignRunPhase.Reward, restored.Phase);
        Assert.Equal("reward-1", restored.CurrentNodeId);
        Assert.Equal(original.CompletedNodeIds, restored.CompletedNodeIds);
        Assert.Equal(original.Deck.Select(card => card.InstanceId), restored.Deck.Select(card => card.InstanceId));
        restored.ChooseReward("reward-b", "reward-card-002");
        Assert.Equal(CampaignRunPhase.Map, restored.Phase);
    }

    [Fact]
    public void BlueprintRejectsCycles()
    {
        var first = new CampaignNodeDefinition(
            "first",
            "First",
            CampaignNodeKind.Battle,
            "encounter.first",
            new[] { "second" });
        var second = new CampaignNodeDefinition(
            "second",
            "Second",
            CampaignNodeKind.EliteBattle,
            "encounter.second",
            new[] { "first" });

        Assert.Throws<ArgumentException>(() => new CampaignBlueprint(
            "cyclic",
            new ContentVersion("test"),
            new[] { first, second },
            new[] { "first" }));
    }

    [Fact]
    public void SelectingOneBranchMakesSiblingBranchUnavailable()
    {
        var left = new CampaignNodeDefinition(
            "left",
            "Left",
            CampaignNodeKind.Battle,
            "encounter.left",
            new[] { "boss" });
        var right = new CampaignNodeDefinition(
            "right",
            "Right",
            CampaignNodeKind.Battle,
            "encounter.right",
            new[] { "boss" });
        var boss = new CampaignNodeDefinition(
            "boss",
            "Boss",
            CampaignNodeKind.BossBattle,
            "encounter.boss",
            Array.Empty<string>());
        var blueprint = new CampaignBlueprint(
            "branching",
            new ContentVersion("test"),
            new[] { left, right, boss },
            new[] { "left", "right" });
        CampaignRun run = CampaignRun.Start(
            "run",
            blueprint,
            StartingDeck(),
            StartingWeapons(),
            "weapon-sword");

        run.SelectNode("left");
        run.RegisterBattleVictory();

        Assert.Equal(new[] { "boss" }, run.AvailableNodeIds);
        Assert.Throws<InvalidOperationException>(() => run.SelectNode("right"));
    }

    [Fact]
    public void RestoreRejectsSnapshotThatSkipsCampaignPath()
    {
        CampaignBlueprint blueprint = CreateBlueprint();
        var invalidSnapshot = new CampaignRunSnapshot(
            CampaignRunSnapshot.CurrentFormatVersion,
            "run-1",
            blueprint.Id,
            blueprint.ContentVersion.Value,
            CampaignRunPhase.Map,
            null,
            Array.Empty<string>(),
            new[] { "boss-1" },
            StartingDeck(),
            StartingWeapons(),
            "weapon-sword");

        Assert.Throws<InvalidOperationException>(() =>
            CampaignRun.Restore(invalidSnapshot, blueprint));
    }

    [Fact]
    public void EquippedWeaponIsPersistedAndCanOnlyChangeOnMap()
    {
        CampaignRun run = StartRun(CreateBlueprint());

        run.EquipWeapon("weapon-greatsword");
        CampaignRun restored = CampaignRun.Restore(run.CreateSnapshot(), CreateBlueprint());

        Assert.Equal("weapon-greatsword", restored.EquippedWeaponInstanceId);
        Assert.Equal("visual.greatsword", restored.EquippedWeapon.VisualAssetId);

        restored.SelectNode("battle-1");
        Assert.Throws<InvalidOperationException>(() => restored.EquipWeapon("weapon-sword"));
    }

    [Fact]
    public void WeaponRewardIsAddedToRunInventory()
    {
        CampaignRun run = StartRun(CreateBlueprint());
        run.SelectNode("battle-1");
        run.RegisterBattleVictory();
        run.SelectNode("reward-1");

        CampaignRewardResult result = run.ChooseReward(
            "reward-c",
            "weapon-reward-001");

        Assert.Equal(CampaignRewardKind.Weapon, result.Kind);
        Assert.Null(result.Card);
        Assert.Equal("weapon-reward-001", result.Weapon!.InstanceId);
        Assert.Equal("weapon.greatsword", result.Weapon.WeaponClassId);
        Assert.Equal(CampaignWeaponRarity.Rare, result.Weapon.Rarity);
        Assert.Contains(run.Weapons, weapon => weapon.InstanceId == "weapon-reward-001");
        Assert.Equal("weapon-sword", run.EquippedWeaponInstanceId);
    }

    [Fact]
    public void EliteVictoryAutomaticallyGrantsItsBonusReward()
    {
        var blueprint = new CampaignBlueprint(
            "campaign.elite-bonus",
            new ContentVersion("test-content"),
            new[]
            {
                new CampaignNodeDefinition(
                    "elite",
                    "Risky Guardian",
                    CampaignNodeKind.EliteBattle,
                    "encounter.elite",
                    new[] { "boss" },
                    new CampaignRewardDefinition[]
                    {
                        new CampaignCardReward("elite-bonus", "card.light")
                    }),
                new CampaignNodeDefinition(
                    "boss",
                    "Boss",
                    CampaignNodeKind.BossBattle,
                    "encounter.boss",
                    Array.Empty<string>())
            },
            new[] { "elite" });
        CampaignRun run = StartRun(blueprint);
        run.SelectNode("elite");

        CampaignRewardResult? result = run.RegisterBattleVictory("elite-card-001");

        Assert.NotNull(result);
        Assert.Equal("card.light", result!.Card!.DefinitionId);
        Assert.Contains(run.Deck, card => card.InstanceId == "elite-card-001");
        Assert.Equal(new[] { "boss" }, run.AvailableNodeIds);
    }

    [Fact]
    public void EliteVictoryDoesNotAdvanceWithoutARewardInstanceId()
    {
        var elite = new CampaignNodeDefinition(
            "elite",
            "Risky Guardian",
            CampaignNodeKind.EliteBattle,
            "encounter.elite",
            new[] { "boss" },
            new CampaignRewardDefinition[]
            {
                new CampaignCardReward("elite-bonus", "card.light")
            });
        var boss = new CampaignNodeDefinition(
            "boss",
            "Boss",
            CampaignNodeKind.BossBattle,
            "encounter.boss",
            Array.Empty<string>());
        CampaignRun run = StartRun(new CampaignBlueprint(
            "campaign.elite-bonus",
            new ContentVersion("test-content"),
            new[] { elite, boss },
            new[] { "elite" }));
        run.SelectNode("elite");

        Assert.Throws<ArgumentException>(() => run.RegisterBattleVictory());
        Assert.Equal(CampaignRunPhase.Battle, run.Phase);
        Assert.Empty(run.CompletedNodeIds);
    }

    [Fact]
    public void BlueprintRewardReplacementPreservesGraphAndSlotIdentity()
    {
        CampaignBlueprint original = CreateBlueprint();
        var generated = new CampaignWeaponReward(
            "reward-c",
            "weapon.one-handed-sword",
            "generated.sunblade",
            "Sunblade",
            CampaignWeaponRarity.Epic);

        CampaignBlueprint personalized = original.ReplaceReward(
            "reward-1",
            "reward-c",
            generated);

        Assert.NotSame(original, personalized);
        Assert.Equal(original.EntryNodeIds, personalized.EntryNodeIds);
        Assert.Equal(original.Nodes.Select(node => node.Id), personalized.Nodes.Select(node => node.Id));
        CampaignWeaponReward reward = personalized
            .GetRequiredNode("reward-1")
            .WeaponRewards
            .Single();
        Assert.Equal("generated.sunblade", reward.VisualAssetId);
        Assert.Equal(CampaignWeaponRarity.Epic, reward.Rarity);
        Assert.Equal("generated.sunblade", personalized.ContentVariantId);
        CampaignRun personalizedRun = CampaignRun.Start(
            "variant-run",
            personalized,
            StartingDeck(),
            StartingWeapons(),
            "weapon-sword");
        Assert.Equal("generated.sunblade", personalizedRun.CreateSnapshot().ContentVariantId);
        Assert.Equal("visual.greatsword", original
            .GetRequiredNode("reward-1")
            .WeaponRewards
            .Single()
            .VisualAssetId);
        Assert.Throws<InvalidOperationException>(() =>
            CampaignRun.Restore(personalizedRun.CreateSnapshot(), original));
    }

    private static CampaignRun StartRun(CampaignBlueprint blueprint)
    {
        return CampaignRun.Start(
            "run-1",
            blueprint,
            StartingDeck(),
            StartingWeapons(),
            "weapon-sword");
    }

    private static CampaignBlueprint CreateBlueprint()
    {
        return new CampaignBlueprint(
            "campaign.test",
            new ContentVersion("test-content"),
            new[]
            {
                new CampaignNodeDefinition(
                    "battle-1",
                    "Battle",
                    CampaignNodeKind.Battle,
                    "encounter.normal",
                    new[] { "reward-1" }),
                new CampaignNodeDefinition(
                    "reward-1",
                    "Reward",
                    CampaignNodeKind.Reward,
                    null,
                    new[] { "boss-1" },
                    new CampaignRewardDefinition[]
                    {
                        new CampaignCardReward("reward-a", "card.light"),
                        new CampaignCardReward("reward-b", "card.light"),
                        new CampaignWeaponReward(
                            "reward-c",
                            "weapon.greatsword",
                            "visual.greatsword",
                            "Greatsword",
                            CampaignWeaponRarity.Rare)
                    }),
                new CampaignNodeDefinition(
                    "boss-1",
                    "Boss",
                    CampaignNodeKind.BossBattle,
                    "encounter.boss",
                    Array.Empty<string>())
            },
            new[] { "battle-1" });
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
