using System;
using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CampaignRunSummaryTests
    {
        [Test]
        public void Build_ProjectsACompletedRunInTravelOrder()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint blueprint = CreateBlueprint(catalog, "summary-completed");
            CampaignRun run = StartRun(catalog, blueprint);
            run.SelectNode("opening");
            run.RegisterBattleVictory();
            run.SelectNode("boss");
            run.RegisterBattleVictory();

            CampaignRunSummaryViewModel result =
                CampaignRunSummaryProjection.Build(blueprint, run);

            Assert.That(result.Victory, Is.True);
            Assert.That(result.CompletedNodeCount, Is.EqualTo(2));
            Assert.That(result.DeckSize, Is.EqualTo(run.Deck.Count));
            Assert.That(result.WeaponCount, Is.EqualTo(1));
            Assert.That(result.EquippedWeaponName, Is.EqualTo("Trainingsschwert"));
            Assert.That(
                result.Steps.Select(step => step.Title),
                Is.EqualTo(new[] { "Erste Prüfung", "Letzter Wächter" }));
            Assert.That(result.Steps.All(step => step.Completed), Is.True);
        }

        [Test]
        public void Build_AppendsTheFailedBattleAfterCompletedSteps()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint blueprint = CreateBlueprint(catalog, "summary-failed");
            CampaignRun run = StartRun(catalog, blueprint);
            run.SelectNode("opening");
            run.RegisterBattleVictory();
            run.SelectNode("boss");
            run.RegisterBattleDefeat();

            CampaignRunSummaryViewModel result =
                CampaignRunSummaryProjection.Build(blueprint, run);

            Assert.That(result.Victory, Is.False);
            Assert.That(result.CompletedNodeCount, Is.EqualTo(1));
            Assert.That(result.Steps.Count, Is.EqualTo(2));
            Assert.That(result.Steps[0].Title, Is.EqualTo("Erste Prüfung"));
            Assert.That(result.Steps[0].Completed, Is.True);
            Assert.That(result.Steps[1].Title, Is.EqualTo("Letzter Wächter"));
            Assert.That(result.Steps[1].Kind, Is.EqualTo(CampaignNodeKind.BossBattle));
            Assert.That(result.Steps[1].Completed, Is.False);
        }

        [Test]
        public void Build_RejectsAnActiveRunAndAnUnrelatedBlueprint()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint blueprint = CreateBlueprint(catalog, "summary-source");
            CampaignRun run = StartRun(catalog, blueprint);

            Assert.That(
                () => CampaignRunSummaryProjection.Build(blueprint, run),
                Throws.InvalidOperationException.With.Message.EqualTo(
                    "A campaign summary requires a finished run."));

            run.SelectNode("opening");
            run.RegisterBattleDefeat();
            CampaignBlueprint unrelated = CreateBlueprint(catalog, "summary-unrelated");

            Assert.That(
                () => CampaignRunSummaryProjection.Build(unrelated, run),
                Throws.InvalidOperationException.With.Message.EqualTo(
                    "Campaign run and summary blueprint ids do not match."));
        }

        private static CampaignBlueprint CreateBlueprint(
            GameContentCatalog catalog,
            string id)
        {
            CampaignBlueprint fallback = catalog.GetRequiredCampaign(
                PrototypeCampaignIds.FirstRun);
            return new CampaignBlueprint(
                id,
                catalog.Version,
                new[]
                {
                    new CampaignNodeDefinition(
                        "opening",
                        "Erste Prüfung",
                        "Der erste Kampf des Weges.",
                        CampaignNodeKind.Battle,
                        fallback.GetRequiredNode("battle-1").EncounterId,
                        new[] { "boss" }),
                    new CampaignNodeDefinition(
                        "boss",
                        "Letzter Wächter",
                        "Der letzte Kampf des Weges.",
                        CampaignNodeKind.BossBattle,
                        fallback.GetRequiredNode("boss-1").EncounterId,
                        Array.Empty<string>())
                },
                new[] { "opening" });
        }

        private static CampaignRun StartRun(
            GameContentCatalog catalog,
            CampaignBlueprint blueprint)
        {
            return CampaignRun.Start(
                "summary-run",
                blueprint,
                catalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "summary-card"),
                new[]
                {
                    new CampaignWeaponSnapshot(
                        "summary-weapon",
                        WeaponClassIds.OneHandedSword.Value,
                        "default.training-sword",
                        "Trainingsschwert")
                },
                "summary-weapon");
        }
    }
}
