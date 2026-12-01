using System;
using System.IO;
using NUnit.Framework;
using StickCardRoguelike.Application;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CampaignArchivePersistenceTests
    {
        [Test]
        public void CampaignArchiveRoundTripPreservesActiveBattle()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint blueprint = catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun);
            CampaignRun run = CampaignRun.Start(
                "run-1",
                blueprint,
                catalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "run-card"),
                StartingWeapons(),
                "weapon-greatsword");
            run.SelectNode("battle-1");
            MatchArchive match = CreateMatchArchive(catalog);
            var original = new CampaignArchive(
                CampaignArchive.CurrentFormatVersion,
                run.CreateSnapshot(),
                match);

            string json = CampaignArchiveJsonSerializer.Serialize(original, true);
            CampaignArchive restored = CampaignArchiveJsonSerializer.Deserialize(json);
            CampaignRun restoredRun = catalog.RestoreCampaignRun(restored.Run);

            Assert.That(restoredRun.Phase, Is.EqualTo(CampaignRunPhase.Battle));
            Assert.That(restoredRun.CurrentNodeId, Is.EqualTo("battle-1"));
            Assert.That(restored.ActiveMatch.MatchId, Is.EqualTo(match.MatchId));
            Assert.That(restoredRun.EquippedWeaponInstanceId, Is.EqualTo("weapon-greatsword"));
            Assert.That(
                restoredRun.EquippedWeapon.Rarity,
                Is.EqualTo(CampaignWeaponRarity.Rare));
            Assert.That(restoredRun.EquippedWeapon.BuildId, Is.EqualTo(WeaponBuildIds.Bleed));
            Assert.That(restoredRun.Weapons, Has.Count.EqualTo(2));
        }

        [Test]
        public void CampaignStoreSavesAndLoadsMapState()
        {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-campaign-tests-" + Guid.NewGuid().ToString("N"));

            try
            {
                GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
                CampaignRun run = CampaignRun.Start(
                    "run-1",
                    catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun),
                    catalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "run-card"),
                    StartingWeapons(),
                    "weapon-sword");
                var archive = new CampaignArchive(
                    CampaignArchive.CurrentFormatVersion,
                    run.CreateSnapshot(),
                    null);
                var store = new UnityCampaignArchiveStore(directory);

                store.Save("continue", archive);
                CampaignArchive restored = store.Load("continue");

                Assert.That(store.HasSave("continue"), Is.True);
                Assert.That(restored.Run.Phase, Is.EqualTo(CampaignRunPhase.Map));
                Assert.That(restored.ActiveMatch, Is.Null);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        [Test]
        public void LegacySnapshotWithoutLoadoutMigratesToTrainingSword()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignRun run = CampaignRun.Start(
                "legacy-run",
                catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun),
                catalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "legacy-card"),
                StartingWeapons(),
                "weapon-greatsword");
            var archive = new CampaignArchive(
                CampaignArchive.CurrentFormatVersion,
                run.CreateSnapshot(),
                null);
            string currentJson = CampaignArchiveJsonSerializer.Serialize(archive, true);
            string legacyJson = currentJson.Replace(
                "\"formatVersion\": 5",
                "\"formatVersion\": 1");

            CampaignArchive migrated = CampaignArchiveJsonSerializer.Deserialize(legacyJson);

            Assert.That(
                migrated.Run.FormatVersion,
                Is.EqualTo(CampaignRunSnapshot.CurrentFormatVersion));
            Assert.That(migrated.Run.Weapons, Has.Count.EqualTo(1));
            Assert.That(
                migrated.Run.EquippedWeapon.WeaponClassId,
                Is.EqualTo(WeaponClassIds.OneHandedSword.Value));
            Assert.That(
                migrated.Run.EquippedWeapon.Rarity,
                Is.EqualTo(CampaignWeaponRarity.Common));
        }

        [Test]
        public void VersionTwoWeaponInventoryMigratesToCommonRarity()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignRun run = CampaignRun.Start(
                "v2-run",
                catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun),
                catalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "v2-card"),
                StartingWeapons(),
                "weapon-greatsword");
            string currentJson = CampaignArchiveJsonSerializer.Serialize(
                new CampaignArchive(
                    CampaignArchive.CurrentFormatVersion,
                    run.CreateSnapshot(),
                    null),
                true);
            string versionTwoJson = currentJson.Replace(
                "\"formatVersion\": 5",
                "\"formatVersion\": 2");

            CampaignArchive migrated = CampaignArchiveJsonSerializer.Deserialize(versionTwoJson);

            Assert.That(
                migrated.Run.EquippedWeapon.Rarity,
                Is.EqualTo(CampaignWeaponRarity.Common));
        }

        [Test]
        public void VersionFourWeaponWithoutBuildMigratesToPower()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignRun run = CampaignRun.Start(
                "v4-run",
                catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun),
                catalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "v4-card"),
                StartingWeapons(),
                "weapon-greatsword");
            string currentJson = CampaignArchiveJsonSerializer.Serialize(
                new CampaignArchive(
                    CampaignArchive.CurrentFormatVersion,
                    run.CreateSnapshot(),
                    null),
                true);
            string versionFourJson = currentJson
                .Replace("\"formatVersion\": 5", "\"formatVersion\": 4")
                .Replace("\"buildId\": \"bleed\"", "\"buildId\": \"\"");

            CampaignArchive migrated = CampaignArchiveJsonSerializer.Deserialize(versionFourJson);

            Assert.That(migrated.Run.EquippedWeapon.BuildId, Is.EqualTo(WeaponBuildIds.Power));
        }

        [Test]
        public void GeneratedContentVariantRoundTripRestoresOnlyMatchingBlueprint()
        {
            var generatedReward = new CampaignWeaponReward(
                PrototypeCampaignIds.WeaponRewardSlot,
                WeaponClassIds.OneHandedSword.Value,
                "generated.sunblade",
                "Sunblade",
                CampaignWeaponRarity.Epic);
            GameContentCatalog generatedCatalog = UnityGameContentLoader.LoadPrototype(
                generatedReward);
            CampaignRun run = CampaignRun.Start(
                "generated-run",
                generatedCatalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun),
                generatedCatalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "generated-card"),
                StartingWeapons(),
                "weapon-sword");
            string json = CampaignArchiveJsonSerializer.Serialize(
                new CampaignArchive(
                    CampaignArchive.CurrentFormatVersion,
                    run.CreateSnapshot(),
                    null),
                true);

            CampaignArchive restored = CampaignArchiveJsonSerializer.Deserialize(json);

            Assert.That(restored.Run.ContentVariantId, Is.EqualTo("generated.sunblade"));
            Assert.DoesNotThrow(() => generatedCatalog.RestoreCampaignRun(restored.Run));
            GameContentCatalog defaultCatalog = UnityGameContentLoader.LoadPrototype();
            Assert.Throws<InvalidOperationException>(() =>
                defaultCatalog.RestoreCampaignRun(restored.Run));
        }

        [Test]
        public void GeneratedCampaignBlueprintRoundTripCanRestoreTheRun()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint fallback = catalog.GetRequiredCampaign(
                PrototypeCampaignIds.FirstRun);
            var generated = new CampaignBlueprint(
                "generated.persistence-test",
                catalog.Version,
                fallback.Nodes,
                fallback.EntryNodeIds,
                "campaign.persistence-test");
            GameContentCatalog generatedCatalog = UnityGameContentLoader.LoadPrototype(
                null,
                generated);
            CampaignRun run = CampaignRun.Start(
                "generated-campaign-run",
                generated,
                generatedCatalog.CreateCampaignDeck(
                    PrototypeDeckIds.Standard,
                    "generated-campaign-card"),
                StartingWeapons(),
                "weapon-sword");
            var archive = new CampaignArchive(
                CampaignArchive.CurrentFormatVersion,
                run.CreateSnapshot(),
                null,
                generated);

            CampaignArchive restored = CampaignArchiveJsonSerializer.Deserialize(
                CampaignArchiveJsonSerializer.Serialize(archive, true));
            GameContentCatalog restoredCatalog = UnityGameContentLoader.LoadPrototype(
                null,
                restored.GeneratedBlueprint);
            CampaignRun restoredRun = restoredCatalog.RestoreCampaignRun(restored.Run);

            Assert.That(restored.GeneratedBlueprint, Is.Not.Null);
            Assert.That(restored.GeneratedBlueprint.Id, Is.EqualTo(generated.Id));
            Assert.That(restored.GeneratedBlueprint.Nodes, Has.Count.EqualTo(5));
            Assert.That(
                restored.GeneratedBlueprint.GetRequiredNode("battle-1").Description,
                Is.EqualTo(fallback.GetRequiredNode("battle-1").Description));
            Assert.That(restoredRun.BlueprintId, Is.EqualTo(generated.Id));
        }

        private static MatchArchive CreateMatchArchive(GameContentCatalog catalog)
        {
            const string matchId = "run-1:battle-1";
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            service.CreateMatch(new CreateMatchRequest(
                matchId,
                catalog.Version,
                CharacterId.Rain,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "p1"),
                CharacterId.Lasswell,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "p2"),
                PlayerId.PlayerOne));
            return service.CreateArchive(matchId);
        }

        private static CampaignWeaponSnapshot[] StartingWeapons()
        {
            return new[]
            {
                new CampaignWeaponSnapshot(
                    "weapon-sword",
                    WeaponClassIds.OneHandedSword.Value,
                    "default.training-sword",
                    "Trainingsschwert"),
                new CampaignWeaponSnapshot(
                    "weapon-greatsword",
                    WeaponClassIds.Greatsword.Value,
                    "default.prototype-greatsword",
                    "Prototyp-Grossschwert",
                    CampaignWeaponRarity.Rare,
                    WeaponBuildIds.Bleed)
            };
        }
    }
}
