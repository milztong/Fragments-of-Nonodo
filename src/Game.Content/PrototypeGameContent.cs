using System;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Content;

public static class PrototypeCardIds
{
    public const string StandardLightAttack = "core.attack.light.standard";
    public const string BonusStrike = "core.attack.light.bonus";
    public const string HealingStrike = "core.attack.light.healing";
    public const string LifeStealStrike = "core.attack.light.life-steal";
    public const string PoisonStrike = "core.attack.light.poison";
    public const string ShieldBlock = "core.defense.block.shield";
}

public static class PrototypeDeckIds
{
    public const string Standard = "prototype.deck.standard";
    public const string Rain = "character.rain.deck.v0.1";
}

public static class PrototypeCampaignIds
{
    public const string FirstRun = "prototype.campaign.first-run";
    public const string FirstRewardNode = "reward-1";
    public const string WeaponRewardSlot = "reward-1-c";
}

public static class PrototypeEncounterIds
{
    public const string OpeningBattle = "prototype.encounter.opening";
    public const string SecondBattle = "prototype.encounter.second";
    public const string EliteBattle = "prototype.encounter.elite";
    public const string BossBattle = "prototype.encounter.boss";
}

public static class PrototypeGameContent
{
    public const string VersionValue = "prototype-0.8";

    public static ContentVersion Version { get; } = new ContentVersion(VersionValue);
}

public static class PrototypeEncounterContent
{
    public static EncounterDefinition[] Create()
    {
        return new[]
        {
            new EncounterDefinition(
                PrototypeEncounterIds.OpeningBattle,
                "Dunkler Lehrling",
                CharacterId.Fina,
                PrototypeDeckIds.Standard,
                EnemyPlanStyle.Training),
            new EncounterDefinition(
                PrototypeEncounterIds.SecondBattle,
                "Schattenstratege",
                CharacterId.Sakura,
                PrototypeDeckIds.Standard,
                EnemyPlanStyle.Adaptive),
            new EncounterDefinition(
                PrototypeEncounterIds.EliteBattle,
                "Verfluchter Schwertkämpfer",
                CharacterId.Lasswell,
                PrototypeDeckIds.Standard,
                EnemyPlanStyle.Combo),
            new EncounterDefinition(
                PrototypeEncounterIds.BossBattle,
                "Meister der Finsternis",
                CharacterId.Sol,
                PrototypeDeckIds.Standard,
                new[]
                {
                    new EncounterPhaseDefinition(
                        "veil",
                        "Der Schleier",
                        BattleRules.StartingHealth,
                        EnemyPlanStyle.Adaptive),
                    new EncounterPhaseDefinition(
                        "unleashed",
                        "Entfesselte Finsternis",
                        50,
                        EnemyPlanStyle.Combo)
                })
        };
    }
}

public static class PrototypeCampaignContent
{
    public static CampaignBlueprint Create()
    {
        var nodes = new[]
        {
            new CampaignNodeDefinition(
                "battle-1",
                "Dunkler Lehrling",
                CampaignNodeKind.Battle,
                PrototypeEncounterIds.OpeningBattle,
                new[] { "reward-1" }),
            new CampaignNodeDefinition(
                PrototypeCampaignIds.FirstRewardNode,
                "Beutewahl",
                CampaignNodeKind.Reward,
                null,
                new[] { "battle-2" },
                new CampaignRewardDefinition[]
                {
                    new CampaignCardReward("reward-1-a", PrototypeCardIds.StandardLightAttack),
                    new CampaignCardReward("reward-1-b", PrototypeCardIds.StandardLightAttack),
                    new CampaignWeaponReward(
                        PrototypeCampaignIds.WeaponRewardSlot,
                        WeaponClassIds.Greatsword.Value,
                        "default.prototype-greatsword",
                        "Runen-Grossschwert",
                        CampaignWeaponRarity.Rare,
                        WeaponBuildIds.Critical)
                }),
            new CampaignNodeDefinition(
                "battle-2",
                "Schattenstratege",
                CampaignNodeKind.Battle,
                PrototypeEncounterIds.SecondBattle,
                new[] { "elite-1" }),
            new CampaignNodeDefinition(
                "elite-1",
                "Verfluchter Schwertkämpfer",
                CampaignNodeKind.EliteBattle,
                PrototypeEncounterIds.EliteBattle,
                new[] { "boss-1" }),
            new CampaignNodeDefinition(
                "boss-1",
                "Meister der Finsternis",
                CampaignNodeKind.BossBattle,
                PrototypeEncounterIds.BossBattle,
                Array.Empty<string>())
        };

        return new CampaignBlueprint(
            PrototypeCampaignIds.FirstRun,
            PrototypeGameContent.Version,
            nodes,
            new[] { "battle-1" });
    }
}
