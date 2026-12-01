using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CampaignRewardAudioTests
    {
        [Test]
        public void ClipLibrary_GeneratesReusableNonSilentCardCue()
        {
            AssertReusableNonSilentCue(CampaignRewardSound.CardReveal);
        }

        [Test]
        public void ClipLibrary_GeneratesReusableNonSilentWeaponCue()
        {
            AssertReusableNonSilentCue(CampaignRewardSound.WeaponReveal);
        }

        private static void AssertReusableNonSilentCue(CampaignRewardSound sound)
        {
            AudioClip first = CampaignRewardAudioClipLibrary.Get(sound);
            AudioClip second = CampaignRewardAudioClipLibrary.Get(sound);
            var samples = new float[first.samples];

            Assert.That(first, Is.SameAs(second));
            Assert.That(first.GetData(samples, 0), Is.True);
            Assert.That(samples.Any(sample => Mathf.Abs(sample) > 0.001f), Is.True);
        }

        [Test]
        public void Player_CreatesOneReusableSourceAndAcceptsBothRewardKinds()
        {
            var root = new GameObject("Campaign Reward Audio Test");
            var player = new CampaignRewardAudioPlayer(root.transform);

            Assert.That(player.Source, Is.Not.Null);
            Assert.That(
                root.transform.Find("Campaign Reward Audio").GetComponents<AudioSource>(),
                Has.Length.EqualTo(1));
            Assert.DoesNotThrow(() => player.Play(CampaignRewardKind.Card));
            Assert.DoesNotThrow(() => player.Play(CampaignRewardKind.Weapon));
            Object.DestroyImmediate(root);
        }
    }
}
