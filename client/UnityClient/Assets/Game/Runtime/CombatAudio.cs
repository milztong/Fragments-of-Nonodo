using System;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatSound
    {
        BladeWindup,
        BladeSwing,
        MagicCharge,
        MagicRelease,
        Impact,
        Counter,
        Finisher,
        Awakening
    }

    internal sealed class CombatAudioProfile
    {
        public CombatAudioProfile(
            CombatSound anticipation,
            CombatSound strike,
            CombatSound impact,
            float pitch,
            float impactVolume)
        {
            Anticipation = anticipation;
            Strike = strike;
            Impact = impact;
            Pitch = pitch;
            ImpactVolume = impactVolume;
        }

        public CombatSound Anticipation { get; }
        public CombatSound Strike { get; }
        public CombatSound Impact { get; }
        public float Pitch { get; }
        public float ImpactVolume { get; }
    }

    /// <summary>
    /// Selects sound intent from presentation data. Final sound assets can replace the
    /// generated clips without changing combat timing or the animation director.
    /// </summary>
    internal static class CombatAudioCatalog
    {
        public static CombatAudioProfile Resolve(
            CombatBeat beat,
            CombatMotionProfile motion,
            CombatAudioSettingsAsset settings = null)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            if (motion == null)
            {
                throw new ArgumentNullException(nameof(motion));
            }

            settings = settings ?? CombatAudioSettingsCatalog.LoadDefault();
            CombatAudioRoutingSettings routing = settings.routing ??
                new CombatAudioRoutingSettings();
            CombatAudioTuningSettings tuning = settings.tuning ??
                new CombatAudioTuningSettings();
            CombatSound anticipation = motion.UsesProjectile
                ? routing.magicAnticipation
                : routing.bladeAnticipation;
            CombatSound strike = motion.UsesProjectile
                ? routing.magicStrike
                : routing.bladeStrike;
            CombatSound impact = beat.Choreography.Outcome != CombatOutcome.Hit
                ? routing.counterImpact
                : beat.Variant == AnimationVariant.ComboFinisher
                    ? routing.finisherImpact
                    : routing.regularImpact;

            float pitch = beat.Choreography.AttackType == StickCardRoguelike.Domain.AttackType.Light
                ? tuning.lightAttackPitch
                : beat.Choreography.AttackType == StickCardRoguelike.Domain.AttackType.Heavy
                    ? tuning.heavyAttackPitch
                    : tuning.classAttackPitch;
            if (beat.Variant == AnimationVariant.ComboFollowUp)
            {
                pitch += beat.ComboIndex % 2 == 0
                    ? tuning.evenComboPitchOffset
                    : tuning.oddComboPitchOffset;
            }

            float minimumVolume = Mathf.Min(
                tuning.impactVolumeRange.x,
                tuning.impactVolumeRange.y);
            float maximumVolume = Mathf.Max(
                tuning.impactVolumeRange.x,
                tuning.impactVolumeRange.y);
            float volume = Mathf.Clamp(
                tuning.impactVolumeBase +
                motion.ImpactStrength * tuning.impactStrengthVolumeScale,
                minimumVolume,
                maximumVolume);
            return new CombatAudioProfile(anticipation, strike, impact, pitch, volume);
        }
    }

    /// <summary>
    /// Small reusable AudioSource pool. The generated clips are prototype placeholders and
    /// form an asset boundary, not permanent sound design.
    /// </summary>
    internal sealed class CombatAudioDirector
    {
        private readonly AudioSource[] sources;
        private readonly CombatAudioSettingsAsset settings;
        private readonly int[] variationIndices =
            new int[Enum.GetValues(typeof(CombatSound)).Length];
        private int nextSource;
        private float playbackSpeed = 1f;
        private bool paused;

        public CombatAudioDirector(
            Transform parent,
            CombatAudioSettingsAsset settings = null)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            this.settings = settings ?? CombatAudioSettingsCatalog.LoadDefault();
            CombatAudioMixSettings mix = this.settings.mix ?? new CombatAudioMixSettings();
            sources = new AudioSource[Mathf.Clamp(mix.sourceCount, 1, 8)];

            var root = new GameObject("Combat Audio");
            root.transform.SetParent(parent, false);
            if (UnityEngine.Object.FindFirstObjectByType<AudioListener>() == null)
            {
                root.AddComponent<AudioListener>();
            }

            for (int index = 0; index < sources.Length; index++)
            {
                AudioSource source = root.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.ignoreListenerPause = true;
                sources[index] = source;
            }

            foreach (CombatSound sound in Enum.GetValues(typeof(CombatSound)))
            {
                if (this.settings.IsEnabled(sound))
                {
                    this.settings.ResolveClip(sound, 0);
                }
            }
        }

        public int PoolSize => sources.Length;

        public void SetPlaybackSpeed(float speed)
        {
            playbackSpeed = Mathf.Clamp(speed, 0.5f, 2f);
        }

        public void SetPaused(bool value)
        {
            if (paused == value)
            {
                return;
            }

            paused = value;
            foreach (AudioSource source in sources)
            {
                if (paused)
                {
                    source.Pause();
                }
                else
                {
                    source.UnPause();
                }
            }
        }

        public void PlayAnticipation(CombatAudioProfile profile)
        {
            CombatAudioMixSettings mix = settings.mix ?? new CombatAudioMixSettings();
            Play(
                profile.Anticipation,
                mix.anticipationVolume,
                profile.Pitch * mix.anticipationPitchScale);
        }

        public void PlayStrike(CombatAudioProfile profile)
        {
            CombatAudioMixSettings mix = settings.mix ?? new CombatAudioMixSettings();
            Play(profile.Strike, mix.strikeVolume, profile.Pitch);
        }

        public void PlayImpact(CombatAudioProfile profile)
        {
            Play(profile.Impact, profile.ImpactVolume, profile.Pitch);
        }

        public void PlayPhaseTransition()
        {
            CombatAudioRoutingSettings routing = settings.routing ??
                new CombatAudioRoutingSettings();
            CombatAudioMixSettings mix = settings.mix ?? new CombatAudioMixSettings();
            Play(
                routing.phaseTransition,
                mix.phaseTransitionVolume,
                mix.phaseTransitionPitch);
        }

        public void StopAll()
        {
            foreach (AudioSource source in sources)
            {
                source.Stop();
            }

            paused = false;
        }

        private void Play(CombatSound sound, float volume, float pitch)
        {
            if (!settings.IsEnabled(sound))
            {
                return;
            }

            int soundIndex = (int)sound;
            AudioClip clip = settings.ResolveClip(sound, variationIndices[soundIndex]++);
            if (clip == null)
            {
                return;
            }

            CombatAudioMixSettings mix = settings.mix ?? new CombatAudioMixSettings();
            AudioSource source = sources[nextSource];
            nextSource = (nextSource + 1) % sources.Length;
            source.Stop();
            float minimumPitch = Mathf.Min(mix.pitchRange.x, mix.pitchRange.y);
            float maximumPitch = Mathf.Max(mix.pitchRange.x, mix.pitchRange.y);
            source.pitch = Mathf.Clamp(
                (pitch + settings.PitchOffset(sound)) *
                Mathf.Lerp(1f, playbackSpeed, mix.playbackSpeedPitchInfluence),
                minimumPitch,
                maximumPitch);
            source.PlayOneShot(
                clip,
                Mathf.Clamp01(volume * mix.masterVolume * settings.VolumeScale(sound)));
        }
    }

    internal static class CombatAudioClipLibrary
    {
        private const int SampleRate = 22050;
        private static readonly AudioClip[] Clips =
            new AudioClip[Enum.GetValues(typeof(CombatSound)).Length];

        public static AudioClip Get(CombatSound sound)
        {
            int index = (int)sound;
            if (Clips[index] == null)
            {
                Clips[index] = Create(sound);
            }

            return Clips[index];
        }

        private static AudioClip Create(CombatSound sound)
        {
            float duration = Duration(sound);
            int sampleCount = Mathf.CeilToInt(SampleRate * duration);
            var samples = new float[sampleCount];
            for (int index = 0; index < sampleCount; index++)
            {
                float time = index / (float)SampleRate;
                float normalized = index / (float)(sampleCount - 1);
                samples[index] = Sample(sound, time, normalized) * 0.72f;
            }

            AudioClip clip = AudioClip.Create("Generated " + sound, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Duration(CombatSound sound)
        {
            switch (sound)
            {
                case CombatSound.MagicCharge:
                    return 0.42f;
                case CombatSound.Finisher:
                    return 0.48f;
                case CombatSound.Counter:
                    return 0.3f;
                case CombatSound.Awakening:
                    return 0.78f;
                default:
                    return 0.18f;
            }
        }

        private static float Sample(CombatSound sound, float time, float normalized)
        {
            float attack = Mathf.Clamp01(normalized * 18f);
            float decay = 1f - normalized;
            float envelope = attack * decay * decay;
            float noise = PseudoNoise(time * SampleRate);

            switch (sound)
            {
                case CombatSound.BladeWindup:
                    return Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 520f, normalized) * time) *
                        envelope * 0.34f;
                case CombatSound.BladeSwing:
                    return (noise * 0.58f + Mathf.Sin(2f * Mathf.PI * 760f * time) * 0.22f) *
                        envelope;
                case CombatSound.MagicCharge:
                    return (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 390f, normalized) * time) * 0.52f +
                        Mathf.Sin(2f * Mathf.PI * 73f * time) * 0.24f) *
                        Mathf.Sin(normalized * Mathf.PI) * 0.72f;
                case CombatSound.MagicRelease:
                    return (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(620f, 160f, normalized) * time) * 0.55f +
                        noise * 0.22f) * envelope;
                case CombatSound.Counter:
                    return (Mathf.Sin(2f * Mathf.PI * 980f * time) * 0.54f +
                        Mathf.Sin(2f * Mathf.PI * 1470f * time) * 0.28f) * envelope;
                case CombatSound.Finisher:
                    return (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 42f, normalized) * time) * 0.7f +
                        noise * 0.28f) * Mathf.Pow(decay, 1.35f);
                case CombatSound.Awakening:
                    return (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(62f, 138f, normalized) * time) * 0.62f +
                        Mathf.Sin(2f * Mathf.PI * 31f * time) * 0.24f +
                        noise * 0.16f) * Mathf.Sin(normalized * Mathf.PI);
                default:
                    return (Mathf.Sin(2f * Mathf.PI * 82f * time) * 0.62f + noise * 0.34f) * envelope;
            }
        }

        private static float PseudoNoise(float sample)
        {
            float value = Mathf.Sin(sample * 12.9898f + 78.233f) * 43758.5453f;
            return (value - Mathf.Floor(value)) * 2f - 1f;
        }
    }
}
