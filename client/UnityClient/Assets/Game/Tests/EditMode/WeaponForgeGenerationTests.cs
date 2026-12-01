using System;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class WeaponForgeGenerationTests
    {
        [Test]
        public void RequestJson_UsesSharedVersionedWorkerContract()
        {
            string json = WeaponForgeRequestJson.Create(
                "forge-test-request",
                WeaponClassIds.Greatsword,
                WeaponForgeCatalog.Styles[1],
                42);
            RequestDto request = JsonUtility.FromJson<RequestDto>(json);

            Assert.That(request.formatVersion, Is.EqualTo(WeaponGenerationRequest.CurrentFormatVersion));
            Assert.That(request.requestId, Is.EqualTo("forge-test-request"));
            Assert.That(request.weaponClassId, Is.EqualTo(WeaponClassIds.Greatsword.Value));
            Assert.That(request.rigProfile, Is.EqualTo(WeaponRigProfile.HeavyBlade.ToString()));
            Assert.That(request.rarity, Is.EqualTo(WeaponVisualRarity.Rare.ToString()));
            Assert.That(request.canvas.width, Is.EqualTo(512));
            Assert.That(request.canvas.height, Is.EqualTo(1024));
            Assert.That(request.colorPalette, Has.Length.EqualTo(3));
            Assert.That(request.variationSeed, Is.EqualTo(42));
        }

        [Test]
        public void ForgeCatalog_OffersOnlyCurrentSwordsmanWeaponClasses()
        {
            foreach (WeaponClassId id in WeaponForgeCatalog.WeaponClasses)
            {
                Assert.That(
                    RuntimeWeaponClassCatalog.Current.GetRequired(id).Supports(
                        StickCardRoguelike.Domain.CharacterId.Rain),
                    Is.True);
            }
        }

        [Test]
        public void ForgeCatalog_OffersEveryAllowedWeaponBuildExactlyOnce()
        {
            string[] ids = Array.ConvertAll(WeaponForgeCatalog.Builds, build => build.Id);

            Assert.That(ids, Is.EquivalentTo(new[]
            {
                WeaponBuildIds.Power,
                WeaponBuildIds.Critical,
                WeaponBuildIds.Bleed,
                WeaponBuildIds.Poison,
                WeaponBuildIds.LifeDrain
            }));
            Assert.That(ids, Is.Unique);
        }

        [Test]
        public void ForgeDraft_PreservesSelectedBuildOutsideTheAiRequest()
        {
            WeaponForgeGenerationResult generated = WeaponForgeGenerationResult.Completed(
                new byte[] { 1 },
                "local-test",
                "model-test",
                "request-1",
                1,
                1);

            WeaponForgeDraft draft = WeaponForgeDraft.Create(
                WeaponClassIds.OneHandedSword,
                WeaponForgeCatalog.Styles[0],
                WeaponForgeCatalog.Builds[2],
                generated);

            Assert.That(draft.BuildId, Is.EqualTo(WeaponBuildIds.Bleed));
            Assert.That(draft.ManifestJson, Does.Not.Contain(WeaponBuildIds.Bleed));
        }

        [Test]
        public void ProgressPresentation_RotatesHonestMessagesWithoutFakePercentage()
        {
            string first = WeaponForgeProgressPresentation.StatusAt(0f);
            string second = WeaponForgeProgressPresentation.StatusAt(
                WeaponForgeProgressPresentation.MessageDurationSeconds);

            Assert.That(first, Does.Contain("lokale KI"));
            Assert.That(second, Does.Contain("automatisch verworfen"));
            Assert.That(first, Does.Not.Contain("%"));
            Assert.That(
                WeaponForgeProgressPresentation.IndicatorAngleAt(2f),
                Is.LessThan(0f));
            Assert.That(
                WeaponForgeProgressPresentation.IndicatorAlphaAt(float.NaN),
                Is.InRange(0.45f, 1f));
        }

        [Test]
        public void GenerationResult_PreservesSelectedCandidateProvenance()
        {
            WeaponForgeGenerationResult result = WeaponForgeGenerationResult.Completed(
                new byte[] { 1, 2, 3 },
                "local-diffusers-lora",
                "weapon-lora-v1",
                "forge-test-request:8123",
                8123,
                3);

            Assert.That(result.Success, Is.True);
            Assert.That(result.ProviderRequestId, Is.EqualTo("forge-test-request:8123"));
            Assert.That(result.SelectedSeed, Is.EqualTo(8123));
            Assert.That(result.AttemptCount, Is.EqualTo(3));
        }

        [Serializable]
        private sealed class RequestDto
        {
            public int formatVersion;
            public string requestId;
            public string weaponClassId;
            public string rigProfile;
            public string rarity;
            public string[] colorPalette;
            public CanvasDto canvas;
            public int variationSeed;
        }

        [Serializable]
        private sealed class CanvasDto
        {
            public int width;
            public int height;
        }
    }
}
