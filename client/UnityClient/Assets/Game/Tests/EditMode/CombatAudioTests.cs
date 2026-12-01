using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatAudioTests
    {
        [Test]
        public void Catalog_SelectsClassSpecificAndOutcomeSpecificSounds()
        {
            CombatBeat sword = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.HeavyAttack).Sequence.Beats[0];
            CombatBeat mage = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                CombatPreviewScenario.ClassAttack).Sequence.Beats[0];
            CombatBeat counter = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Counter).Sequence.Beats[0];
            CombatBeat finisher = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                CombatPreviewScenario.FiveHitCombo).Sequence.Beats.Last();

            CombatAudioProfile swordProfile = CombatAudioCatalog.Resolve(
                sword,
                SwordMotionCatalog.Resolve(sword));
            CombatAudioProfile mageProfile = CombatAudioCatalog.Resolve(
                mage,
                DarkMageMotionCatalog.Resolve(mage));
            CombatAudioProfile counterProfile = CombatAudioCatalog.Resolve(
                counter,
                SwordMotionCatalog.Resolve(counter));
            CombatAudioProfile finisherProfile = CombatAudioCatalog.Resolve(
                finisher,
                DarkMageMotionCatalog.Resolve(finisher));

            Assert.That(swordProfile.Strike, Is.EqualTo(CombatSound.BladeSwing));
            Assert.That(mageProfile.Strike, Is.EqualTo(CombatSound.MagicRelease));
            Assert.That(counterProfile.Impact, Is.EqualTo(CombatSound.Counter));
            Assert.That(finisherProfile.Impact, Is.EqualTo(CombatSound.Finisher));
        }

        [Test]
        public void DefaultSettings_LoadRoutingMixAndFallbackClips()
        {
            CombatAudioSettingsAsset settings =
                Resources.Load<CombatAudioSettingsAsset>(
                    CombatAudioSettingsCatalog.ResourcePath);

            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.mix.sourceCount, Is.EqualTo(3));
            Assert.That(settings.routing.phaseTransition, Is.EqualTo(CombatSound.Awakening));
            Assert.That(settings.sounds, Has.Length.EqualTo(8));
            Assert.That(settings.ImportedClipCount(CombatSound.Impact), Is.Zero);
            Assert.That(settings.ResolveClip(CombatSound.Impact, 0), Is.Not.Null);
        }

        [Test]
        public void Catalog_UsesCustomRoutingPitchAndImpactVolumeTuning()
        {
            CombatBeat mage = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                CombatPreviewScenario.ClassAttack).Sequence.Beats[0];
            var settings = ScriptableObject.CreateInstance<CombatAudioSettingsAsset>();
            settings.routing.magicStrike = CombatSound.Finisher;
            settings.tuning.classAttackPitch = 1.31f;
            settings.tuning.impactVolumeBase = 0.73f;
            settings.tuning.impactStrengthVolumeScale = 0f;
            settings.tuning.impactVolumeRange = new Vector2(0.7f, 0.8f);

            CombatAudioProfile profile = CombatAudioCatalog.Resolve(
                mage,
                DarkMageMotionCatalog.Resolve(mage),
                settings);

            Assert.That(profile.Strike, Is.EqualTo(CombatSound.Finisher));
            Assert.That(profile.Pitch, Is.EqualTo(1.31f));
            Assert.That(profile.ImpactVolume, Is.EqualTo(0.73f));
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void Settings_SelectClipVariantsAndCanDisableIndividualCue()
        {
            var first = AudioClip.Create("First Impact", 32, 1, 22050, false);
            var second = AudioClip.Create("Second Impact", 32, 1, 22050, false);
            var settings = ScriptableObject.CreateInstance<CombatAudioSettingsAsset>();
            settings.sounds = new[]
            {
                new CombatSoundAssetEntry
                {
                    sound = CombatSound.Impact,
                    clips = new[] { first, null, second }
                },
                new CombatSoundAssetEntry
                {
                    sound = CombatSound.Counter,
                    enabled = false
                }
            };

            Assert.That(settings.ResolveClip(CombatSound.Impact, 0), Is.SameAs(first));
            Assert.That(settings.ResolveClip(CombatSound.Impact, 1), Is.SameAs(second));
            Assert.That(settings.ResolveClip(CombatSound.Impact, 2), Is.SameAs(first));
            Assert.That(settings.ImportedClipCount(CombatSound.Impact), Is.EqualTo(2));
            Assert.That(settings.ResolveClip(CombatSound.Counter, 0), Is.Null);

            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        [Test]
        public void ClipLibrary_GeneratesReusableNonSilentPlaceholder()
        {
            AudioClip first = CombatAudioClipLibrary.Get(CombatSound.Impact);
            AudioClip second = CombatAudioClipLibrary.Get(CombatSound.Impact);
            var samples = new float[first.samples];

            Assert.That(first, Is.SameAs(second));
            Assert.That(first.GetData(samples, 0), Is.True);
            Assert.That(samples.Any(sample => Mathf.Abs(sample) > 0.001f), Is.True);
        }

        [Test]
        public void ClipLibrary_GeneratesAwakeningCue()
        {
            AudioClip clip = CombatAudioClipLibrary.Get(CombatSound.Awakening);
            var samples = new float[clip.samples];

            Assert.That(clip.GetData(samples, 0), Is.True);
            Assert.That(samples.Any(sample => Mathf.Abs(sample) > 0.001f), Is.True);
        }

        [Test]
        public void Director_CreatesSmallReusableAudioSourcePool()
        {
            var root = new GameObject("Audio Test Root");
            var director = new CombatAudioDirector(root.transform);

            Assert.That(director.PoolSize, Is.EqualTo(3));
            Transform audioRoot = root.transform.Find("Combat Audio");
            Assert.That(audioRoot, Is.Not.Null);
            Assert.That(audioRoot.GetComponents<AudioSource>(), Has.Length.EqualTo(3));

            director.SetPlaybackSpeed(1.5f);
            director.StopAll();
            Object.DestroyImmediate(root);
        }

        [Test]
        public void Director_UsesConfiguredAudioSourcePoolSize()
        {
            var root = new GameObject("Custom Audio Pool Test Root");
            var settings = ScriptableObject.CreateInstance<CombatAudioSettingsAsset>();
            settings.mix.sourceCount = 5;

            var director = new CombatAudioDirector(root.transform, settings);

            Assert.That(director.PoolSize, Is.EqualTo(5));
            Assert.That(
                root.transform.Find("Combat Audio").GetComponents<AudioSource>(),
                Has.Length.EqualTo(5));

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(settings);
        }
    }
}
