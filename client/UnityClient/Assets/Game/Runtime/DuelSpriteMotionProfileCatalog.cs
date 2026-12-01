using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class DuelSpritePoseSequence
    {
        public DuelSpritePoseSequence(
            IReadOnlyList<DuelSpritePoseId> poses,
            IReadOnlyList<float> frameWeights = null)
        {
            if (poses == null || poses.Count == 0)
            {
                throw new ArgumentException("A pose sequence requires at least one pose.", nameof(poses));
            }

            if (frameWeights != null && frameWeights.Count != poses.Count)
            {
                throw new ArgumentException(
                    "Frame weights must match the pose count.",
                    nameof(frameWeights));
            }

            var copiedPoses = new DuelSpritePoseId[poses.Count];
            var copiedWeights = new float[poses.Count];
            for (int index = 0; index < poses.Count; index++)
            {
                float weight = frameWeights == null ? 1f : frameWeights[index];
                if (weight <= 0f || float.IsNaN(weight) || float.IsInfinity(weight))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(frameWeights),
                        "Frame weights must be finite and greater than zero.");
                }

                copiedPoses[index] = poses[index];
                copiedWeights[index] = weight;
            }

            Poses = Array.AsReadOnly(copiedPoses);
            FrameWeights = Array.AsReadOnly(copiedWeights);
        }

        public IReadOnlyList<DuelSpritePoseId> Poses { get; }
        public IReadOnlyList<float> FrameWeights { get; }
    }

    /// <summary>
    /// Maps a paired duel motion to authored full-body pose sequences. The player only
    /// consumes pose ids; timing, contacts and combat outcomes remain owned by DuelV2Cue.
    /// </summary>
    internal sealed class DuelSpriteMotionProfileCatalog
    {
        private const string ResourcePath =
            "Sprites/Duel/Profiles/duel-sprite-motion-profiles";

        private IReadOnlyList<MotionProfile> profiles;

        public bool TryResolve(
            DuelV2Cue cue,
            PlayerId actor,
            CharacterId characterId,
            out DuelSpritePoseSequence sequence)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            if (!cue.Attacker.HasValue)
            {
                sequence = null;
                return false;
            }

            MotionProfile profile = Resolve(cue.MotionId, characterId);
            if (profile == null)
            {
                sequence = null;
                return false;
            }

            DuelSpritePoseSequence source = cue.Attacker.Value == actor
                ? profile.Attacker
                : profile.Defender;
            sequence = source;
            return true;
        }

        private MotionProfile Resolve(
            string motionId,
            CharacterId characterId)
        {
            EnsureLoaded();
            MotionProfile best = null;
            for (int index = 0; index < profiles.Count; index++)
            {
                MotionProfile candidate = profiles[index];
                if (!motionId.StartsWith(candidate.MotionPrefix, StringComparison.Ordinal) ||
                    (candidate.CharacterId.HasValue &&
                        candidate.CharacterId.Value != characterId) ||
                    (best != null && !IsBetterMatch(candidate, best)))
                {
                    continue;
                }

                best = candidate;
            }

            return best;
        }

        private static bool IsBetterMatch(
            MotionProfile candidate,
            MotionProfile current)
        {
            if (candidate.MotionPrefix.Length != current.MotionPrefix.Length)
            {
                return candidate.MotionPrefix.Length > current.MotionPrefix.Length;
            }

            return candidate.CharacterId.HasValue && !current.CharacterId.HasValue;
        }

        private void EnsureLoaded()
        {
            if (profiles != null)
            {
                return;
            }

            var loaded = new List<MotionProfile>();
            TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset != null)
            {
                ProfileFile file = JsonUtility.FromJson<ProfileFile>(asset.text);
                if (file != null && file.profiles != null)
                {
                    for (int index = 0; index < file.profiles.Length; index++)
                    {
                        ProfileData data = file.profiles[index];
                        if (data == null || string.IsNullOrWhiteSpace(data.motionPrefix) ||
                            !TryConvert(
                                data.attacker,
                                data.attackerFrameWeights,
                                out DuelSpritePoseSequence attacker) ||
                            !TryConvert(
                                data.defender,
                                data.defenderFrameWeights,
                                out DuelSpritePoseSequence defender) ||
                            attacker.Poses.Count != defender.Poses.Count)
                        {
                            continue;
                        }

                        CharacterId? characterId = null;
                        if (!string.IsNullOrWhiteSpace(data.characterId))
                        {
                            if (!CharacterIdCodec.TryParse(
                                data.characterId,
                                out CharacterId parsedCharacterId))
                            {
                                continue;
                            }

                            characterId = parsedCharacterId;
                        }

                        loaded.Add(new MotionProfile(
                            data.motionPrefix,
                            characterId,
                            attacker,
                            defender));
                    }
                }
            }

            profiles = loaded.AsReadOnly();
        }

        private static bool TryConvert(
            string[] source,
            float[] frameWeights,
            out DuelSpritePoseSequence sequence)
        {
            if (source == null || source.Length < 2)
            {
                sequence = null;
                return false;
            }

            var poses = new DuelSpritePoseId[source.Length];
            for (int index = 0; index < source.Length; index++)
            {
                if (!Enum.TryParse(source[index], true, out poses[index]))
                {
                    sequence = null;
                    return false;
                }
            }

            if (frameWeights != null && frameWeights.Length != 0 &&
                frameWeights.Length != poses.Length)
            {
                sequence = null;
                return false;
            }

            try
            {
                sequence = new DuelSpritePoseSequence(
                    poses,
                    frameWeights == null || frameWeights.Length == 0
                        ? null
                        : frameWeights);
                return true;
            }
            catch (ArgumentException)
            {
                sequence = null;
                return false;
            }
        }

        private sealed class MotionProfile
        {
            public MotionProfile(
                string motionPrefix,
                CharacterId? characterId,
                DuelSpritePoseSequence attacker,
                DuelSpritePoseSequence defender)
            {
                MotionPrefix = motionPrefix;
                CharacterId = characterId;
                Attacker = attacker;
                Defender = defender;
            }

            public string MotionPrefix { get; }
            public CharacterId? CharacterId { get; }
            public DuelSpritePoseSequence Attacker { get; }
            public DuelSpritePoseSequence Defender { get; }
        }

        [Serializable]
        private sealed class ProfileFile
        {
            public ProfileData[] profiles;
        }

        [Serializable]
        private sealed class ProfileData
        {
            public string motionPrefix;
            public string characterId;
            public string[] attacker;
            public string[] defender;
            public float[] attackerFrameWeights;
            public float[] defenderFrameWeights;
        }
    }
}
