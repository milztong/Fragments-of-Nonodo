using NUnit.Framework;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatDirectionSettingsAssetTests
    {
        [Test]
        public void DefaultProfile_LoadsShippedCameraActorProjectileAndImpactValues()
        {
            CombatDirectionSettingsAsset settings =
                Resources.Load<CombatDirectionSettingsAsset>(
                    CombatDirectionSettingsCatalog.ResourcePath);

            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.camera.engagementFocusBlend, Is.EqualTo(0.42f));
            Assert.That(settings.actors.chainedHitRetreat, Is.EqualTo(0.72f));
            Assert.That(settings.projectile.burstArcHeight, Is.EqualTo(90f));
            Assert.That(settings.impact.shakeCycles, Is.EqualTo(8f));
        }

        [Test]
        public void Profile_CalculatesCameraZoomFromEditableValues()
        {
            CombatDirectionSettingsAsset settings =
                ScriptableObject.CreateInstance<CombatDirectionSettingsAsset>();
            settings.camera.anticipationZoomBase = 1f;
            settings.camera.anticipationStrengthScale = 0.1f;
            settings.camera.anticipationZoomMin = 0.9f;
            settings.camera.anticipationZoomMax = 1.5f;
            settings.camera.impactZoomBase = 1.1f;
            settings.camera.impactStrengthScale = 0.2f;
            settings.camera.impactZoomMin = 1f;
            settings.camera.impactZoomMax = 2f;

            Assert.That(settings.AnticipationZoom(2f), Is.EqualTo(1.2f));
            Assert.That(settings.ImpactZoom(2f), Is.EqualTo(1.5f));

            Object.DestroyImmediate(settings);
        }
    }
}
