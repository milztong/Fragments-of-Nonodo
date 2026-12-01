using System;
using System.Collections.Generic;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CampaignRouteProgressTests
    {
        [Test]
        public void Build_LeavesBothRoutesAvailableBeforeAChoice()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint blueprint = CreateDiamondBlueprint(catalog);
            CampaignRun run = StartRun(catalog, blueprint);
            run.SelectNode("start");
            run.RegisterBattleVictory();

            IReadOnlyDictionary<string, CampaignRouteNodeState> result =
                CampaignRouteProgress.Build(blueprint, run);

            Assert.That(result["start"], Is.EqualTo(CampaignRouteNodeState.Completed));
            Assert.That(result["safe"], Is.EqualTo(CampaignRouteNodeState.Available));
            Assert.That(result["risky"], Is.EqualTo(CampaignRouteNodeState.Available));
            Assert.That(result["merge"], Is.EqualTo(CampaignRouteNodeState.Locked));
        }

        [Test]
        public void Build_MarksOnlyTheUnchosenExclusiveRouteAsAbandoned()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint blueprint = CreateDiamondBlueprint(catalog);
            CampaignRun run = StartRun(catalog, blueprint);
            run.SelectNode("start");
            run.RegisterBattleVictory();
            run.SelectNode("safe");
            run.RegisterBattleVictory();

            IReadOnlyDictionary<string, CampaignRouteNodeState> result =
                CampaignRouteProgress.Build(blueprint, run);

            Assert.That(result["safe"], Is.EqualTo(CampaignRouteNodeState.Completed));
            Assert.That(result["risky"], Is.EqualTo(CampaignRouteNodeState.Abandoned));
            Assert.That(result["merge"], Is.EqualTo(CampaignRouteNodeState.Available));
            Assert.That(result["boss"], Is.EqualTo(CampaignRouteNodeState.Locked));
        }

        [Test]
        public void Build_RecognizesAChoiceAsSoonAsItsNodeBecomesActive()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint blueprint = CreateDiamondBlueprint(catalog);
            CampaignRun run = StartRun(catalog, blueprint);
            run.SelectNode("start");
            run.RegisterBattleVictory();
            run.SelectNode("risky");

            IReadOnlyDictionary<string, CampaignRouteNodeState> result =
                CampaignRouteProgress.Build(blueprint, run);

            Assert.That(result["risky"], Is.EqualTo(CampaignRouteNodeState.Active));
            Assert.That(result["safe"], Is.EqualTo(CampaignRouteNodeState.Abandoned));
            Assert.That(result["merge"], Is.EqualTo(CampaignRouteNodeState.Locked));
        }

        [Test]
        public void Build_DimsADeepUnchosenRouteButPreservesItsSharedDestination()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint blueprint = CreateDeepDiamondBlueprint(catalog);
            CampaignRun run = StartRun(catalog, blueprint);
            run.SelectNode("start");
            run.RegisterBattleVictory();
            run.SelectNode("left");
            run.RegisterBattleVictory();

            IReadOnlyDictionary<string, CampaignRouteNodeState> result =
                CampaignRouteProgress.Build(blueprint, run);

            Assert.That(result["left-deep"], Is.EqualTo(CampaignRouteNodeState.Available));
            Assert.That(result["right"], Is.EqualTo(CampaignRouteNodeState.Abandoned));
            Assert.That(result["right-deep"], Is.EqualTo(CampaignRouteNodeState.Abandoned));
            Assert.That(result["boss"], Is.EqualTo(CampaignRouteNodeState.Locked));
        }

        private static CampaignBlueprint CreateDiamondBlueprint(GameContentCatalog catalog)
        {
            CampaignBlueprint fallback = catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun);
            CampaignNodeDefinition battle = fallback.GetRequiredNode("battle-1");
            CampaignNodeDefinition elite = fallback.GetRequiredNode("elite-1");
            CampaignNodeDefinition reward = fallback.GetRequiredNode("reward-1");
            CampaignNodeDefinition boss = fallback.GetRequiredNode("boss-1");
            return new CampaignBlueprint(
                "route-progress-diamond",
                catalog.Version,
                new[]
                {
                    Battle("start", battle.EncounterId, new[] { "safe", "risky" }),
                    Battle("safe", battle.EncounterId, new[] { "merge" }),
                    Battle("risky", elite.EncounterId, new[] { "merge" }),
                    new CampaignNodeDefinition(
                        "merge",
                        "Merge",
                        "Merge",
                        CampaignNodeKind.Reward,
                        null,
                        new[] { "boss" },
                        reward.Rewards),
                    new CampaignNodeDefinition(
                        "boss",
                        "Boss",
                        "Boss",
                        CampaignNodeKind.BossBattle,
                        boss.EncounterId,
                        Array.Empty<string>())
                },
                new[] { "start" });
        }

        private static CampaignBlueprint CreateDeepDiamondBlueprint(GameContentCatalog catalog)
        {
            CampaignBlueprint fallback = catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun);
            string battleEncounter = fallback.GetRequiredNode("battle-1").EncounterId;
            string bossEncounter = fallback.GetRequiredNode("boss-1").EncounterId;
            return new CampaignBlueprint(
                "route-progress-deep-diamond",
                catalog.Version,
                new[]
                {
                    Battle("start", battleEncounter, new[] { "left", "right" }),
                    Battle("left", battleEncounter, new[] { "left-deep" }),
                    Battle("left-deep", battleEncounter, new[] { "boss" }),
                    Battle("right", battleEncounter, new[] { "right-deep" }),
                    Battle("right-deep", battleEncounter, new[] { "boss" }),
                    new CampaignNodeDefinition(
                        "boss",
                        "Boss",
                        "Boss",
                        CampaignNodeKind.BossBattle,
                        bossEncounter,
                        Array.Empty<string>())
                },
                new[] { "start" });
        }

        private static CampaignNodeDefinition Battle(
            string id,
            string encounterId,
            IReadOnlyList<string> nextNodeIds)
        {
            return new CampaignNodeDefinition(
                id,
                id,
                id,
                CampaignNodeKind.Battle,
                encounterId,
                nextNodeIds);
        }

        private static CampaignRun StartRun(
            GameContentCatalog catalog,
            CampaignBlueprint blueprint)
        {
            return CampaignRun.Start(
                "route-progress-run",
                blueprint,
                catalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "route-progress-card"),
                new[]
                {
                    new CampaignWeaponSnapshot(
                        "route-progress-weapon",
                        WeaponClassIds.OneHandedSword.Value,
                        "default.training-sword",
                        "Trainingsschwert")
                },
                "route-progress-weapon");
        }
    }
}
