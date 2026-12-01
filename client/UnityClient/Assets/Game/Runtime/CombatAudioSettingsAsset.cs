using System;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    [CreateAssetMenu(
        fileName = "CombatAudioSettings",
        menuName = "Stick Card Roguelike/Animation/Combat Audio Settings")]
    public sealed class CombatAudioSettingsAsset : ScriptableObject
    {
        [SerializeField] internal CombatAudioRoutingSettings routing =
            new CombatAudioRoutingSettings();
        [SerializeField] internal CombatAudioTuningSettings tuning =
            new CombatAudioTuningSettings();
        [SerializeField] internal CombatAudioMixSettings mix =
            new CombatAudioMixSettings();
        [SerializeField] internal CombatSoundAssetEntry[] sounds =
            Array.Empty<CombatSoundAssetEntry>();

        internal bool IsEnabled(CombatSound sound)
        {
            CombatSoundAssetEntry entry = Find(sound);
            return entry == null || entry.enabled;
        }

        internal AudioClip ResolveClip(CombatSound sound, int variationIndex)
        {
            CombatSoundAssetEntry entry = Find(sound);
            if (entry != null && !entry.enabled)
            {
                return null;
            }

            AudioClip clip = entry?.ResolveClip(variationIndex);
            return clip != null ? clip : CombatAudioClipLibrary.Get(sound);
        }

        internal float VolumeScale(CombatSound sound)
        {
            CombatSoundAssetEntry entry = Find(sound);
            return entry == null ? 1f : Mathf.Max(0f, entry.volumeScale);
        }

        internal float PitchOffset(CombatSound sound)
        {
            CombatSoundAssetEntry entry = Find(sound);
            return entry == null ? 0f : entry.pitchOffset;
        }

        internal int ImportedClipCount(CombatSound sound)
        {
            CombatSoundAssetEntry entry = Find(sound);
            return entry == null ? 0 : entry.ImportedClipCount;
        }

        private CombatSoundAssetEntry Find(CombatSound sound)
        {
            if (sounds == null)
            {
                return null;
            }

            foreach (CombatSoundAssetEntry entry in sounds)
            {
                if (entry != null && entry.sound == sound)
                {
                    return entry;
                }
            }

            return null;
        }
    }

    internal static class CombatAudioSettingsCatalog
    {
        internal const string ResourcePath = "CombatAnimation/DefaultCombatAudioSettings";
        private static CombatAudioSettingsAsset fallback;

        internal static CombatAudioSettingsAsset LoadDefault()
        {
            CombatAudioSettingsAsset asset =
                Resources.Load<CombatAudioSettingsAsset>(ResourcePath);
            if (asset != null)
            {
                return asset;
            }

            if (fallback == null)
            {
                fallback = ScriptableObject.CreateInstance<CombatAudioSettingsAsset>();
                fallback.name = "Fallback Combat Audio Settings";
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }

            return fallback;
        }
    }

    [Serializable]
    internal sealed class CombatAudioRoutingSettings
    {
        [SerializeField] internal CombatSound bladeAnticipation = CombatSound.BladeWindup;
        [SerializeField] internal CombatSound bladeStrike = CombatSound.BladeSwing;
        [SerializeField] internal CombatSound magicAnticipation = CombatSound.MagicCharge;
        [SerializeField] internal CombatSound magicStrike = CombatSound.MagicRelease;
        [SerializeField] internal CombatSound regularImpact = CombatSound.Impact;
        [SerializeField] internal CombatSound counterImpact = CombatSound.Counter;
        [SerializeField] internal CombatSound finisherImpact = CombatSound.Finisher;
        [SerializeField] internal CombatSound phaseTransition = CombatSound.Awakening;
    }

    [Serializable]
    internal sealed class CombatAudioTuningSettings
    {
        [SerializeField] internal float lightAttackPitch = 1.08f;
        [SerializeField] internal float heavyAttackPitch = 0.88f;
        [SerializeField] internal float classAttackPitch = 0.98f;
        [SerializeField] internal float evenComboPitchOffset = 0.06f;
        [SerializeField] internal float oddComboPitchOffset = -0.03f;
        [SerializeField] internal float impactVolumeBase = 0.34f;
        [SerializeField] internal float impactStrengthVolumeScale = 0.16f;
        [SerializeField] internal Vector2 impactVolumeRange = new Vector2(0.42f, 0.62f);
    }

    [Serializable]
    internal sealed class CombatAudioMixSettings
    {
        [Range(1, 8)] [SerializeField] internal int sourceCount = 3;
        [Range(0f, 1f)] [SerializeField] internal float masterVolume = 1f;
        [Range(0f, 1f)] [SerializeField] internal float anticipationVolume = 0.2f;
        [Range(0f, 1f)] [SerializeField] internal float strikeVolume = 0.32f;
        [Range(0f, 1f)] [SerializeField] internal float phaseTransitionVolume = 0.58f;
        [SerializeField] internal float anticipationPitchScale = 0.94f;
        [SerializeField] internal float phaseTransitionPitch = 0.84f;
        [Range(0f, 1f)] [SerializeField] internal float playbackSpeedPitchInfluence = 0.35f;
        [SerializeField] internal Vector2 pitchRange = new Vector2(0.55f, 1.8f);
    }

    [Serializable]
    internal sealed class CombatSoundAssetEntry
    {
        [SerializeField] internal CombatSound sound;
        [SerializeField] internal bool enabled = true;
        [Min(0f)] [SerializeField] internal float volumeScale = 1f;
        [Range(-1f, 1f)] [SerializeField] internal float pitchOffset;
        [SerializeField] internal AudioClip[] clips = Array.Empty<AudioClip>();

        internal int ImportedClipCount
        {
            get
            {
                if (clips == null)
                {
                    return 0;
                }

                int count = 0;
                foreach (AudioClip clip in clips)
                {
                    if (clip != null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        internal AudioClip ResolveClip(int variationIndex)
        {
            int importedCount = ImportedClipCount;
            if (importedCount == 0)
            {
                return null;
            }

            int target = Mathf.Abs(variationIndex) % importedCount;
            int current = 0;
            foreach (AudioClip clip in clips)
            {
                if (clip == null)
                {
                    continue;
                }

                if (current == target)
                {
                    return clip;
                }

                current++;
            }

            return null;
        }
    }
}
