using System;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal enum CampaignRewardSound
    {
        CardReveal,
        WeaponReveal
    }

    /// <summary>
    /// Owns the campaign reward audio boundary. Generated tones are lightweight
    /// prototype placeholders and can later be replaced without touching campaign rules.
    /// </summary>
    internal sealed class CampaignRewardAudioPlayer
    {
        private readonly AudioSource source;

        public CampaignRewardAudioPlayer(Transform parent)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var root = new GameObject("Campaign Reward Audio");
            root.transform.SetParent(parent, false);
            if (UnityEngine.Object.FindFirstObjectByType<AudioListener>() == null)
            {
                root.AddComponent<AudioListener>();
            }

            source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            CampaignRewardAudioClipLibrary.Get(CampaignRewardSound.CardReveal);
            CampaignRewardAudioClipLibrary.Get(CampaignRewardSound.WeaponReveal);
        }

        public AudioSource Source => source;

        public void Play(CampaignRewardKind kind)
        {
            CampaignRewardSound sound = kind == CampaignRewardKind.Weapon
                ? CampaignRewardSound.WeaponReveal
                : CampaignRewardSound.CardReveal;
            source.Stop();
            source.pitch = kind == CampaignRewardKind.Weapon ? 0.94f : 1.04f;
            source.PlayOneShot(CampaignRewardAudioClipLibrary.Get(sound), 0.48f);
        }
    }

    internal static class CampaignRewardAudioClipLibrary
    {
        private const int SampleRate = 22050;
        private static readonly AudioClip[] Clips =
            new AudioClip[Enum.GetValues(typeof(CampaignRewardSound)).Length];

        public static AudioClip Get(CampaignRewardSound sound)
        {
            int index = (int)sound;
            if (Clips[index] == null)
            {
                Clips[index] = Create(sound);
            }

            return Clips[index];
        }

        private static AudioClip Create(CampaignRewardSound sound)
        {
            float duration = sound == CampaignRewardSound.WeaponReveal ? 0.38f : 0.46f;
            int sampleCount = Mathf.CeilToInt(SampleRate * duration);
            var samples = new float[sampleCount];
            for (int index = 0; index < sampleCount; index++)
            {
                float time = index / (float)SampleRate;
                float normalized = index / (float)(sampleCount - 1);
                samples[index] = Sample(sound, time, normalized) * 0.62f;
            }

            AudioClip clip = AudioClip.Create(
                "Generated Campaign " + sound,
                sampleCount,
                1,
                SampleRate,
                false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Sample(
            CampaignRewardSound sound,
            float time,
            float normalized)
        {
            float attack = Mathf.Clamp01(normalized * 28f);
            float decay = Mathf.Pow(1f - normalized, 1.45f);
            float envelope = attack * decay;
            if (sound == CampaignRewardSound.CardReveal)
            {
                float frequency = normalized < 0.34f
                    ? 523.25f
                    : normalized < 0.67f ? 659.25f : 783.99f;
                return (
                    Mathf.Sin(2f * Mathf.PI * frequency * time) * 0.62f +
                    Mathf.Sin(2f * Mathf.PI * frequency * 2f * time) * 0.18f) *
                    envelope;
            }

            float shimmer = Mathf.Sin(2f * Mathf.PI * 1320f * time) * 0.32f;
            float body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 180f, normalized) * time) *
                0.58f;
            float noise = PseudoNoise(time * SampleRate) * 0.12f;
            return (body + shimmer + noise) * envelope;
        }

        private static float PseudoNoise(float sample)
        {
            float value = Mathf.Sin(sample * 12.9898f + 42.731f) * 43758.5453f;
            return (value - Mathf.Floor(value)) * 2f - 1f;
        }
    }
}
