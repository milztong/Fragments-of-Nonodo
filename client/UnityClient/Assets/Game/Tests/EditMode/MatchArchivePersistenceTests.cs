using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Application;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class MatchArchivePersistenceTests
    {
        [Test]
        public void JsonRoundTripPreservesStateAndReplayEvents()
        {
            MatchArchive original = CreateMidResolutionArchive();

            string json = MatchArchiveJsonSerializer.Serialize(original, true);
            MatchArchive restored = MatchArchiveJsonSerializer.Deserialize(json);

            Assert.That(restored.MatchId, Is.EqualTo(original.MatchId));
            Assert.That(restored.Match.Phase, Is.EqualTo(MatchPhase.Resolving));
            Assert.That(
                restored.Match.RoundStartingAttacker,
                Is.EqualTo(original.Match.RoundStartingAttacker));
            Assert.That(
                restored.Match.PlayerOne.Cards.ShuffleState,
                Is.EqualTo(original.Match.PlayerOne.Cards.ShuffleState));
            Assert.That(restored.Match.PlayerTwo.Health, Is.EqualTo(98));
            Assert.That(restored.Match.PlayerOne.Cards.DiscardPile, Has.Count.EqualTo(1));
            Assert.That(restored.Replay, Has.Count.EqualTo(1));

            ResolutionStep replayed = restored.Replay[0].RestoreStep();
            AttackRevealed attack = replayed.Events.OfType<AttackRevealed>().Single();
            Assert.That(attack.Attack.Source, Is.EqualTo(ActionSource.StandardCard));
            Assert.That(attack.Attack.Damage, Is.EqualTo(BattleRules.StandardCardDamage));
            Assert.That(
                attack.Attack.CardDefinitionId,
                Is.EqualTo(restored.Match.PlayerOne.Cards.DiscardPile.Single().DefinitionId));
            Assert.That(replayed.Events.OfType<CardEffectApplied>().Single().Amount,
                Is.EqualTo(BattleRules.StandardCardDamage));
        }

        [Test]
        public void JsonRoundTripPreservesWeaponMechanicsAndTheirReplayEvents()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            const string matchId = "weapon-mechanics-archive-test";
            WeaponCombatProfile weapon = WeaponMechanicsCatalog.CreateProfile(
                new CampaignWeaponSnapshot(
                    "archive-greatsword",
                    WeaponClassIds.Greatsword.Value,
                    "default.prototype-greatsword",
                    "Archivklinge",
                    CampaignWeaponRarity.Rare));
            MatchState match = service.CreateMatch(new CreateMatchRequest(
                matchId,
                catalog.Version,
                CharacterId.Rain,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "weapon-p1"),
                CharacterId.Lasswell,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "weapon-p2"),
                PlayerId.PlayerOne,
                weapon,
                WeaponCombatProfile.Neutral));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerOne,
                BasicPlan(AttackType.Heavy, DefenseType.Block));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerTwo,
                BasicPlan(AttackType.Light, DefenseType.Dodge));
            service.ResolveNextExchange(matchId);

            MatchArchive restored = MatchArchiveJsonSerializer.Deserialize(
                MatchArchiveJsonSerializer.Serialize(service.CreateArchive(matchId), true));

            Assert.That(restored.Match.PlayerTwo.Health, Is.EqualTo(96));
            Assert.That(
                restored.Match.PlayerOne.EquippedWeapon.WeaponInstanceId,
                Is.EqualTo("archive-greatsword"));
            Assert.That(restored.Match.PlayerOne.EquippedWeapon.Effects, Has.Count.EqualTo(2));
            WeaponCardSynergyDefinition restoredSynergy = restored.Match.PlayerOne
                .EquippedWeapon.CardSynergies.Single();
            Assert.That(restoredSynergy.RequiredCardTag, Is.EqualTo(CardTags.Forceful));
            Assert.That(
                restoredSynergy.TargetEffectId,
                Is.EqualTo(WeaponMechanicsCatalog.PowerBuildEffectId));
            WeaponEffectApplied[] replayEffects = restored.Replay.Single()
                .RestoreStep()
                .Events
                .OfType<WeaponEffectApplied>()
                .ToArray();
            Assert.That(replayEffects, Has.Length.EqualTo(2));
            Assert.That(
                replayEffects.Select(effect => effect.EffectId),
                Does.Contain(WeaponMechanicsCatalog.GreatswordCrushingEffectId));
        }

        [Test]
        public void JsonRoundTripPreservesStatusBuildStateAndReplayEvents()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            const string matchId = "status-build-archive-test";
            var poisonWeapon = new WeaponCombatProfile(
                "poison-weapon",
                "Giftklinge",
                new[]
                {
                    new WeaponEffectDefinition(
                        "test.poison",
                        WeaponEffectType.ApplyPoison,
                        WeaponEffectTrigger.EveryHit,
                        2)
                });
            service.CreateMatch(new CreateMatchRequest(
                matchId,
                catalog.Version,
                CharacterId.Rain,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "status-p1"),
                CharacterId.Lasswell,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "status-p2"),
                PlayerId.PlayerOne,
                poisonWeapon,
                WeaponCombatProfile.Neutral));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerOne,
                BasicPlan(AttackType.Light, DefenseType.Block));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerTwo,
                BasicPlan(AttackType.Heavy, DefenseType.Block));
            service.ResolveNextExchange(matchId);

            MatchArchive restored = MatchArchiveJsonSerializer.Deserialize(
                MatchArchiveJsonSerializer.Serialize(service.CreateArchive(matchId), true));

            Assert.That(restored.Match.PlayerOne.SuccessfulWeaponHits, Is.EqualTo(1));
            Assert.That(restored.Match.PlayerTwo.StatusEffects.Single().Type,
                Is.EqualTo(StatusEffectType.Poison));
            Assert.That(restored.Match.PlayerTwo.StatusEffects.Single().Stacks, Is.EqualTo(2));
            Assert.That(
                restored.Replay.Single().RestoreStep().Events.OfType<StatusEffectApplied>().Count(),
                Is.EqualTo(1));
        }

        [Test]
        public void JsonRoundTripPreservesMissingPlanInPlanningPhase()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            const string matchId = "planning-archive-test";
            service.CreateMatch(new CreateMatchRequest(
                matchId,
                catalog.Version,
                CharacterId.Rain,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "planning-p1"),
                CharacterId.Lasswell,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "planning-p2"),
                PlayerId.PlayerOne));

            string json = MatchArchiveJsonSerializer.Serialize(
                service.CreateArchive(matchId),
                true);
            MatchArchive restored = MatchArchiveJsonSerializer.Deserialize(json);

            Assert.That(restored.Match.Phase, Is.EqualTo(MatchPhase.Planning));
            Assert.That(restored.Match.PlayerOne.Plan, Is.Null);
            Assert.That(restored.Match.PlayerTwo.Plan, Is.Null);
        }

        [Test]
        public void JsonRoundTripPreservesShieldDefenseAndBlockedOutcome()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            const string matchId = "shield-archive-test";
            MatchState match = service.CreateMatch(new CreateMatchRequest(
                matchId,
                catalog.Version,
                CharacterId.Rain,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "shield-p1"),
                CharacterId.Lasswell,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "shield-p2"),
                PlayerId.PlayerOne));
            string shieldId = match.PlayerTwo.Cards.Hand
                .Single(card => card.Definition.PlayArea == CardPlayArea.Defense)
                .InstanceId;

            service.SubmitPlan(
                matchId,
                PlayerId.PlayerOne,
                BasicPlan(AttackType.Light, DefenseType.Block));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerTwo,
                PlanWithDefenseCard(shieldId));
            service.ResolveNextExchange(matchId);

            MatchArchive restored = MatchArchiveJsonSerializer.Deserialize(
                MatchArchiveJsonSerializer.Serialize(service.CreateArchive(matchId), true));
            ResolutionStep replayed = restored.Replay.Single().RestoreStep();

            DefenseRevealed defense = replayed.Events.OfType<DefenseRevealed>().Single();
            Assert.That(defense.Defense.CardInstanceId, Is.EqualTo(shieldId));
            Assert.That(replayed.Events.OfType<AttackBlocked>().Count(), Is.EqualTo(1));
            Assert.That(restored.Match.PlayerTwo.Cards.DiscardPile, Has.Count.EqualTo(1));
        }

        [Test]
        public void FileStoreSavesAndLoadsValidatedSlot()
        {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-save-tests-" + Guid.NewGuid().ToString("N"));

            try
            {
                var store = new UnityMatchArchiveStore(directory);
                MatchArchive archive = CreateMidResolutionArchive();

                Assert.That(store.HasSave("continue_1"), Is.False);

                string path = store.Save("continue_1", archive);
                store.Save("continue_1", archive);
                MatchArchive loaded = store.Load("continue_1");

                Assert.That(File.Exists(path), Is.True);
                Assert.That(File.Exists(path + ".bak"), Is.True);
                Assert.That(store.HasSave("continue_1"), Is.True);
                Assert.That(loaded.MatchId, Is.EqualTo(archive.MatchId));
                Assert.That(loaded.Replay, Has.Count.EqualTo(1));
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
        public void FileStoreRejectsPathTraversalSlot()
        {
            var store = new UnityMatchArchiveStore(Path.GetTempPath());

            Assert.Throws<ArgumentException>(() => store.GetSlotPath("../outside"));
        }

        [Test]
        public void FileStoreLoadsBackupWhenPrimarySaveIsCorrupted()
        {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-save-tests-" + Guid.NewGuid().ToString("N"));

            try
            {
                var store = new UnityMatchArchiveStore(directory);
                MatchArchive archive = CreateMidResolutionArchive();
                string path = store.Save("continue_1", archive);
                store.Save("continue_1", archive);
                File.WriteAllText(path, "{ invalid-json", new System.Text.UTF8Encoding(false));

                MatchArchive loaded = store.Load("continue_1");

                Assert.That(loaded.MatchId, Is.EqualTo(archive.MatchId));
                Assert.That(loaded.Replay, Has.Count.EqualTo(1));
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static MatchArchive CreateMidResolutionArchive()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            MatchState match = service.CreateMatch(new CreateMatchRequest(
                "archive-test",
                catalog.Version,
                CharacterId.Rain,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "p1"),
                CharacterId.Lasswell,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "p2"),
                PlayerId.PlayerOne));
            string cardId = match.PlayerOne.Cards.Hand[0].InstanceId;

            service.SubmitPlan(
                "archive-test",
                PlayerId.PlayerOne,
                PlanWithCard(cardId, DefenseType.Block));
            service.SubmitPlan(
                "archive-test",
                PlayerId.PlayerTwo,
                BasicPlan(AttackType.Heavy, DefenseType.Block));
            service.ResolveNextExchange("archive-test");
            return service.CreateArchive("archive-test");
        }

        private static PlayerPlanSubmission PlanWithCard(
            string cardId,
            DefenseType defense)
        {
            AttackSelection[] attacks = Enumerable.Range(0, BattleRules.SlotsPerQueue)
                .Select(_ => AttackSelection.Basic(AttackType.Heavy))
                .ToArray();
            attacks[0] = AttackSelection.Card(cardId);
            return new PlayerPlanSubmission(
                attacks,
                Enumerable.Repeat(defense, BattleRules.SlotsPerQueue).ToArray());
        }

        private static PlayerPlanSubmission BasicPlan(
            AttackType attack,
            DefenseType defense)
        {
            return new PlayerPlanSubmission(
                Enumerable.Range(0, BattleRules.SlotsPerQueue)
                    .Select(_ => AttackSelection.Basic(attack))
                    .ToArray(),
                Enumerable.Repeat(defense, BattleRules.SlotsPerQueue).ToArray());
        }

        private static PlayerPlanSubmission PlanWithDefenseCard(string cardId)
        {
            DefenseSelection[] defenses = Enumerable
                .Repeat(
                    DefenseSelection.Basic(DefenseType.Block),
                    BattleRules.SlotsPerQueue)
                .ToArray();
            defenses[0] = DefenseSelection.Card(cardId);
            return new PlayerPlanSubmission(
                Enumerable.Repeat(
                    AttackSelection.Basic(AttackType.Light),
                    BattleRules.SlotsPerQueue).ToArray(),
                defenses);
        }
    }
}
