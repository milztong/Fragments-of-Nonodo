using System;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using StickCardRoguelike.Generation;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class UnityCampaignGenerationClientTests
    {
        [Test]
        public void Generator_UsesTimeoutThatAllowsForAColdLocalModelStart()
        {
            Assert.That(
                UnityCampaignBlueprintGenerator.DefaultGenerationTimeout,
                Is.EqualTo(TimeSpan.FromSeconds(150)));
        }

        [TestCase("https://127.0.0.1:8766/")]
        [TestCase("http://example.com:8766/")]
        [TestCase("not-a-uri")]
        public void Generator_RejectsAddressesOutsidePlainHttpLoopback(string address)
        {
            Assert.That(
                () => new UnityCampaignBlueprintGenerator(address),
                Throws.TypeOf<ArgumentException>());
        }

        [TestCase("application/json")]
        [TestCase("Application/Json; charset=utf-8")]
        [TestCase(" application/json ; charset=UTF-8")]
        public void JsonContentTypePolicy_AcceptsWorkerResponses(string contentType)
        {
            Assert.That(UnityCampaignDraftProvider.IsJsonContentType(contentType), Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("text/html")]
        [TestCase("application/problem+json")]
        public void JsonContentTypePolicy_RejectsUnexpectedResponses(string contentType)
        {
            Assert.That(UnityCampaignDraftProvider.IsJsonContentType(contentType), Is.False);
        }

        [Test]
        public void Serialize_GenerationRequestContainsOnlyTrustedContentReferences()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            var request = new CampaignGenerationRequest(
                "request-17",
                "Ruinen \"Nacht\" \\ Klinge",
                CampaignLength.Short,
                CampaignDifficulty.Standard,
                17);

            string json = CampaignWorkerJson.Serialize(catalog, request, null, null);

            StringAssert.Contains("\"theme\":\"Ruinen \\\"Nacht\\\" \\\\ Klinge\"", json);
            StringAssert.Contains("\"languageCode\":\"de\"", json);
            StringAssert.Contains("\"id\":\"prototype.encounter.opening\"", json);
            StringAssert.Contains("\"allowedKinds\":[\"Battle\"]", json);
            StringAssert.Contains("\"allowedKinds\":[\"EliteBattle\"]", json);
            StringAssert.Contains("\"allowedKinds\":[\"BossBattle\"]", json);
            StringAssert.Contains("\"templateId\":\"prototype.campaign.first-run/reward-1-a\"", json);
            StringAssert.Contains("\"invalidDraft\":null", json);
            StringAssert.Contains("\"issues\":null", json);
            StringAssert.DoesNotContain("\"damage\"", json);
            StringAssert.DoesNotContain("\"health\"", json);
        }

        [Test]
        public void Serialize_RepairRequestIncludesInvalidDraftAndIssues()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            var request = new CampaignGenerationRequest(
                "repair-9",
                "Verlorener Turm",
                CampaignLength.Short,
                CampaignDifficulty.Standard,
                9);
            var draft = new GeneratedCampaignDraft(
                new[]
                {
                    new GeneratedCampaignNodeDraft(
                        "node-1",
                        "Falscher Wächter",
                        "Ein falscher Wächter steht im Nebel.",
                        CampaignNodeKind.Battle,
                        "prototype.encounter.boss",
                        Array.Empty<string>())
                },
                new[] { "node-1" },
                "test",
                "test-model",
                "test-request");

            string json = CampaignWorkerJson.Serialize(
                catalog,
                request,
                draft,
                new[] { CampaignDraftIssue.UnsupportedEncounterKind });

            StringAssert.Contains("\"invalidDraft\":{\"nodes\":[", json);
            StringAssert.Contains("\"encounterId\":\"prototype.encounter.boss\"", json);
            StringAssert.Contains("\"description\":\"Ein falscher Wächter steht im Nebel.\"", json);
            StringAssert.Contains("\"issues\":[\"UnsupportedEncounterKind\"]", json);
        }
    }
}
