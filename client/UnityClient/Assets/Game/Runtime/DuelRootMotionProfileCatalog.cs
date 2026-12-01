using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Samples authored root-motion progress without owning any combat result. Values may
    /// temporarily overshoot zero or one so an actor can lunge before recoiling, while the
    /// timeline remains authoritative for the final stage positions.
    /// </summary>
    internal sealed class DuelRootMotionProfileCatalog
    {
        private const string ResourcePath =
            "Sprites/Duel/Profiles/duel-root-motion-profiles";

        private IReadOnlyList<MotionProfile> profiles;

        public float Sample(DuelV2Cue cue, PlayerId actor, float normalizedTime)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            float time = Mathf.Clamp01(normalizedTime);
            MotionProfile profile = Resolve(cue.MotionId);
            if (profile == null)
            {
                return SmoothStep(time);
            }

            IReadOnlyList<MotionPoint> curve;
            if (!cue.Attacker.HasValue)
            {
                curve = profile.Neutral;
            }
            else
            {
                curve = cue.Attacker.Value == actor
                    ? profile.Attacker
                    : profile.Defender;
            }

            return curve == null || curve.Count < 2
                ? SmoothStep(time)
                : SampleCurve(curve, time);
        }

        private MotionProfile Resolve(string motionId)
        {
            EnsureLoaded();
            MotionProfile best = null;
            for (int index = 0; index < profiles.Count; index++)
            {
                MotionProfile candidate = profiles[index];
                if (!motionId.StartsWith(candidate.MotionPrefix, StringComparison.Ordinal) ||
                    (best != null && candidate.MotionPrefix.Length <= best.MotionPrefix.Length))
                {
                    continue;
                }

                best = candidate;
            }

            return best;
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
                        if (data == null || string.IsNullOrWhiteSpace(data.motionPrefix))
                        {
                            continue;
                        }

                        loaded.Add(new MotionProfile(
                            data.motionPrefix,
                            Convert(data.attacker),
                            Convert(data.defender),
                            Convert(data.neutral)));
                    }
                }
            }

            profiles = loaded.AsReadOnly();
        }

        private static IReadOnlyList<MotionPoint> Convert(PointData[] source)
        {
            if (source == null || source.Length < 2)
            {
                return Array.Empty<MotionPoint>();
            }

            var points = new List<MotionPoint>(source.Length);
            float previousTime = -1f;
            for (int index = 0; index < source.Length; index++)
            {
                PointData item = source[index];
                if (item == null || !IsFinite(item.time) || !IsFinite(item.value) ||
                    item.time < 0f || item.time > 1f || item.time <= previousTime)
                {
                    return Array.Empty<MotionPoint>();
                }

                points.Add(new MotionPoint(item.time, item.value));
                previousTime = item.time;
            }

            if (Mathf.Abs(points[0].Time) > 0.0001f ||
                Mathf.Abs(points[points.Count - 1].Time - 1f) > 0.0001f)
            {
                return Array.Empty<MotionPoint>();
            }

            return points.AsReadOnly();
        }

        private static float SampleCurve(IReadOnlyList<MotionPoint> points, float time)
        {
            if (time <= points[0].Time)
            {
                return points[0].Value;
            }

            for (int index = 1; index < points.Count; index++)
            {
                MotionPoint right = points[index];
                if (time > right.Time)
                {
                    continue;
                }

                MotionPoint left = points[index - 1];
                float segment = Mathf.InverseLerp(left.Time, right.Time, time);
                float eased = SmoothStep(segment);
                return Mathf.LerpUnclamped(left.Value, right.Value, eased);
            }

            return points[points.Count - 1].Value;
        }

        private static float SmoothStep(float value)
        {
            return value * value * (3f - 2f * value);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private sealed class MotionProfile
        {
            public MotionProfile(
                string motionPrefix,
                IReadOnlyList<MotionPoint> attacker,
                IReadOnlyList<MotionPoint> defender,
                IReadOnlyList<MotionPoint> neutral)
            {
                MotionPrefix = motionPrefix;
                Attacker = attacker;
                Defender = defender;
                Neutral = neutral;
            }

            public string MotionPrefix { get; }
            public IReadOnlyList<MotionPoint> Attacker { get; }
            public IReadOnlyList<MotionPoint> Defender { get; }
            public IReadOnlyList<MotionPoint> Neutral { get; }
        }

        private readonly struct MotionPoint
        {
            public MotionPoint(float time, float value)
            {
                Time = time;
                Value = value;
            }

            public float Time { get; }
            public float Value { get; }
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
            public PointData[] attacker;
            public PointData[] defender;
            public PointData[] neutral;
        }

        [Serializable]
        private sealed class PointData
        {
            public float time;
            public float value;
        }
    }
}
