using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Adds temporary approach movement around authored contact frames without changing the
    /// authoritative start and end positions stored in the duel timeline.
    /// </summary>
    internal sealed class DuelContactSpacingProfileCatalog
    {
        private const string ResourcePath =
            "Sprites/Duel/Profiles/duel-contact-spacing-profiles";

        private IReadOnlyList<ContactProfile> profiles;

        public void Apply(
            DuelV2Cue cue,
            float normalizedTime,
            ref float playerOneX,
            ref float playerTwoX)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            if (cue.Kind != DuelV2MotionKind.Exchange ||
                !cue.Attacker.HasValue ||
                cue.Contacts.Count == 0)
            {
                return;
            }

            ContactProfile profile = Resolve(cue.MotionId);
            float targetSpacing = cue.CardAnimationRecipe?.ContactSpacing ??
                profile.TargetSpacing;
            float firstContact = cue.Contacts[0].NormalizedTime;
            float lastContact = cue.Contacts[cue.Contacts.Count - 1].NormalizedTime;
            float engagement = Engagement(
                Mathf.Clamp01(normalizedTime),
                firstContact,
                lastContact,
                profile.ApproachLead,
                profile.ReleaseTail);
            if (engagement <= 0f)
            {
                return;
            }

            bool playerOneAttacks = cue.Attacker.Value == Domain.PlayerId.PlayerOne;
            float attackerX = playerOneAttacks ? playerOneX : playerTwoX;
            float defenderX = playerOneAttacks ? playerTwoX : playerOneX;
            float direction = Mathf.Sign(defenderX - attackerX);
            if (direction == 0f)
            {
                direction = playerOneAttacks ? -1f : 1f;
            }

            float spacing = Mathf.Abs(defenderX - attackerX);
            float approach = Mathf.Max(0f, spacing - targetSpacing) * engagement;
            attackerX += direction * approach;

            if (playerOneAttacks)
            {
                playerOneX = attackerX;
            }
            else
            {
                playerTwoX = attackerX;
            }
        }

        private ContactProfile Resolve(string motionId)
        {
            EnsureLoaded();
            ContactProfile best = ContactProfile.Default;
            for (int index = 0; index < profiles.Count; index++)
            {
                ContactProfile candidate = profiles[index];
                if (!motionId.StartsWith(candidate.MotionPrefix, StringComparison.Ordinal) ||
                    candidate.MotionPrefix.Length <= best.MotionPrefix.Length)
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

            var loaded = new List<ContactProfile>();
            TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
            ProfileFile file = asset == null ? null : JsonUtility.FromJson<ProfileFile>(asset.text);
            if (file?.profiles != null)
            {
                foreach (ProfileData data in file.profiles)
                {
                    if (data == null || string.IsNullOrWhiteSpace(data.motionPrefix))
                    {
                        continue;
                    }

                    loaded.Add(new ContactProfile(
                        data.motionPrefix,
                        data.targetSpacing,
                        data.approachLead,
                        data.releaseTail));
                }
            }

            profiles = loaded.AsReadOnly();
        }

        private static float Engagement(
            float time,
            float firstContact,
            float lastContact,
            float approachLead,
            float releaseTail)
        {
            float approachStart = Mathf.Max(0f, firstContact - approachLead);
            float releaseEnd = Mathf.Min(1f, lastContact + releaseTail);
            if (time < approachStart || time > releaseEnd)
            {
                return 0f;
            }

            if (time < firstContact)
            {
                return SmoothStep(Mathf.InverseLerp(approachStart, firstContact, time));
            }

            if (time <= lastContact)
            {
                return 1f;
            }

            return 1f - SmoothStep(Mathf.InverseLerp(lastContact, releaseEnd, time));
        }

        private static float SmoothStep(float value)
        {
            return value * value * (3f - 2f * value);
        }

        private readonly struct ContactProfile
        {
            public static readonly ContactProfile Default =
                new ContactProfile(string.Empty, 1.5f, 0.18f, 0.14f);

            public ContactProfile(
                string motionPrefix,
                float targetSpacing,
                float approachLead,
                float releaseTail)
            {
                MotionPrefix = motionPrefix ?? string.Empty;
                TargetSpacing = targetSpacing > 0f ? targetSpacing : Default.TargetSpacing;
                ApproachLead = approachLead > 0f ? approachLead : Default.ApproachLead;
                ReleaseTail = releaseTail > 0f ? releaseTail : Default.ReleaseTail;
            }

            public string MotionPrefix { get; }
            public float TargetSpacing { get; }
            public float ApproachLead { get; }
            public float ReleaseTail { get; }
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
            public float targetSpacing;
            public float approachLead;
            public float releaseTail;
        }
    }
}
