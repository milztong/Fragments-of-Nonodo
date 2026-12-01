using System;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatMotionSlot
    {
        Light,
        Heavy,
        Class,
        ComboEven,
        ComboOdd,
        Finisher
    }

    [CreateAssetMenu(
        fileName = "CombatMotionLibrary",
        menuName = "Stick Card Roguelike/Animation/Combat Motion Library")]
    public sealed class CombatMotionLibraryAsset : ScriptableObject
    {
        [SerializeField] internal CombatExtendedTimingAssetData sharedTiming =
            new CombatExtendedTimingAssetData();
        [SerializeField] internal CombatMotionAssetEntry[] motions =
            Array.Empty<CombatMotionAssetEntry>();

        internal int Count => motions == null ? 0 : motions.Length;

        internal bool TryResolve(
            string animationProfileId,
            CombatBeat beat,
            out CombatMotionProfile profile)
        {
            if (string.IsNullOrWhiteSpace(animationProfileId) || beat == null)
            {
                profile = null;
                return false;
            }

            CombatMotionSlot slot = SlotFor(beat);
            if (motions != null)
            {
                if (beat.HasComboSignature)
                {
                    foreach (CombatMotionAssetEntry entry in motions)
                    {
                        if (entry != null && entry.MatchesSignature(
                            animationProfileId,
                            beat.ComboSignatureId,
                            beat.ComboIndex) &&
                            entry.TryCreate(
                                sharedTiming,
                                beat.PhraseRole,
                                beat.Choreography.AttackType,
                                out profile))
                        {
                            return true;
                        }
                    }
                }

                foreach (CombatMotionAssetEntry entry in motions)
                {
                    if (entry != null && entry.Matches(animationProfileId, slot) &&
                        entry.TryCreate(
                            sharedTiming,
                            CombatPhraseRole.None,
                            beat.Choreography.AttackType,
                            out profile))
                    {
                        return true;
                    }
                }
            }

            profile = null;
            return false;
        }

        private static CombatMotionSlot SlotFor(CombatBeat beat)
        {
            if (beat.Variant == AnimationVariant.ComboFinisher)
            {
                return CombatMotionSlot.Finisher;
            }

            if (beat.Variant == AnimationVariant.ComboFollowUp)
            {
                return beat.ComboIndex % 2 == 0
                    ? CombatMotionSlot.ComboEven
                    : CombatMotionSlot.ComboOdd;
            }

            switch (beat.Choreography.AttackType)
            {
                case AttackType.Heavy:
                    return CombatMotionSlot.Heavy;
                case AttackType.Class:
                    return CombatMotionSlot.Class;
                default:
                    return CombatMotionSlot.Light;
            }
        }
    }

    internal static class CombatMotionLibraryCatalog
    {
        internal const string ResourcePath =
            "CombatAnimation/DefaultCombatMotionLibrary";
        internal const string BossProfileId = "boss.unleashed";

        internal static bool TryResolve(
            string animationProfileId,
            CombatBeat beat,
            out CombatMotionProfile profile)
        {
            CombatMotionLibraryAsset library =
                Resources.Load<CombatMotionLibraryAsset>(ResourcePath);
            if (library == null)
            {
                profile = null;
                return false;
            }

            return library.TryResolve(animationProfileId, beat, out profile);
        }
    }

    [Serializable]
    internal sealed class CombatExtendedTimingAssetData
    {
        [Min(0f)] [SerializeField] internal float engagement = 0.18f;
        [Min(0f)] [SerializeField] internal float chainedEngagement = 0.035f;
        [Min(0f)] [SerializeField] internal float contact = 0.14f;
        [Min(0f)] [SerializeField] internal float counterContact = 0.24f;
        [Min(0f)] [SerializeField] internal float counterReaction = 0.48f;
        [Min(0f)] [SerializeField] internal float blockedReaction = 0.34f;
        [Min(0f)] [SerializeField] internal float settle = 0.12f;
        [Min(0f)] [SerializeField] internal float chainedSettle = 0.035f;

        internal bool IsValid()
        {
            return IsDuration(engagement) && IsDuration(chainedEngagement) &&
                IsDuration(contact) && IsDuration(counterContact) &&
                IsDuration(counterReaction) && IsDuration(blockedReaction) &&
                IsDuration(settle) && IsDuration(chainedSettle);
        }

        private static bool IsDuration(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }
    }

    [Serializable]
    internal sealed class CombatMotionAssetEntry
    {
        [SerializeField] internal string animationProfileId;
        [SerializeField] internal CombatMotionSlot slot;
        [SerializeField] internal string comboSignatureId;
        [Min(0)] [SerializeField] internal int comboStep;
        [SerializeField] internal string displayName;
        [SerializeField] internal CombatMotion motion;
        [SerializeField] internal CombatPoseFamily poseFamily = CombatPoseFamily.Automatic;
        [Min(0f)] [SerializeField] internal float anticipation;
        [Min(0f)] [SerializeField] internal float strike;
        [Min(0f)] [SerializeField] internal float hitStop;
        [Min(0f)] [SerializeField] internal float hitReaction;
        [Min(0f)] [SerializeField] internal float recovery;
        [Min(0f)] [SerializeField] internal float lungeDistance;
        [Min(0f)] [SerializeField] internal float stageTravel;
        [Min(0f)] [SerializeField] internal float impactStrength;
        [Min(1)] [SerializeField] internal int lightAttackSwingCount = 1;
        [SerializeField] internal bool overrideExtendedTiming;
        [SerializeField] internal CombatExtendedTimingAssetData extendedTiming =
            new CombatExtendedTimingAssetData();

        internal bool Matches(string profileId, CombatMotionSlot requestedSlot)
        {
            return string.Equals(animationProfileId, profileId, StringComparison.Ordinal) &&
                string.IsNullOrEmpty(comboSignatureId) &&
                slot == requestedSlot;
        }

        internal bool MatchesSignature(
            string profileId,
            string requestedSignatureId,
            int requestedStep)
        {
            return string.Equals(animationProfileId, profileId, StringComparison.Ordinal) &&
                !string.IsNullOrWhiteSpace(comboSignatureId) &&
                string.Equals(
                    comboSignatureId,
                    requestedSignatureId,
                    StringComparison.Ordinal) &&
                comboStep == requestedStep;
        }

        internal bool TryCreate(
            CombatExtendedTimingAssetData defaults,
            out CombatMotionProfile profile)
        {
            return TryCreate(
                defaults,
                CombatPhraseRole.None,
                AttackType.Heavy,
                out profile);
        }

        internal bool TryCreate(
            CombatExtendedTimingAssetData defaults,
            CombatPhraseRole phraseRole,
            AttackType attackType,
            out CombatMotionProfile profile)
        {
            CombatExtendedTimingAssetData timing = overrideExtendedTiming
                ? extendedTiming
                : defaults;
            if (string.IsNullOrWhiteSpace(animationProfileId) ||
                string.IsNullOrWhiteSpace(displayName) || timing == null ||
                !timing.IsValid() || !IsFiniteNonNegative(anticipation) ||
                !IsFiniteNonNegative(strike) || !IsFiniteNonNegative(hitStop) ||
                !IsFiniteNonNegative(hitReaction) || !IsFiniteNonNegative(recovery) ||
                !IsFiniteNonNegative(lungeDistance) || !IsFiniteNonNegative(stageTravel) ||
                !IsFiniteNonNegative(impactStrength))
            {
                profile = null;
                return false;
            }

            profile = new CombatMotionProfile(
                displayName,
                motion,
                new CombatAnimationTimeline(
                    timing.engagement,
                    timing.chainedEngagement,
                    anticipation,
                    strike,
                    hitStop,
                    timing.contact,
                    timing.counterContact,
                    hitReaction,
                    timing.counterReaction,
                    timing.blockedReaction,
                    recovery,
                    timing.settle,
                    timing.chainedSettle),
                lungeDistance,
                stageTravel,
                impactStrength,
                CombatPoseProfileCatalog.Resolve(poseFamily, motion),
                phraseRole,
                attackType == AttackType.Light
                    ? Mathf.Max(1, lightAttackSwingCount)
                    : 1);
            return true;
        }

        private static bool IsFiniteNonNegative(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }
    }
}
