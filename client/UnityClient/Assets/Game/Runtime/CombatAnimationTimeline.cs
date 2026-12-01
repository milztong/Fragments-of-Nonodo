using System;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal readonly struct CombatSwingFrame
    {
        public CombatSwingFrame(
            int swingIndex,
            float localProgress,
            float poseProgress,
            float trailIntensity)
        {
            SwingIndex = swingIndex;
            LocalProgress = localProgress;
            PoseProgress = poseProgress;
            TrailIntensity = trailIntensity;
        }

        public int SwingIndex { get; }
        public float LocalProgress { get; }
        public float PoseProgress { get; }
        public float TrailIntensity { get; }
    }

    /// <summary>
    /// Splits one rule-level strike into presentation-only weapon swings. Odd swings
    /// reverse the pose direction so consecutive cuts remain continuous.
    /// </summary>
    internal static class CombatSwingTimeline
    {
        public static CombatSwingFrame Sample(float progress, int swingCount)
        {
            if (swingCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(swingCount));
            }

            float clamped = Mathf.Clamp01(progress);
            float scaled = clamped * swingCount;
            int swingIndex = Mathf.Min(Mathf.FloorToInt(scaled), swingCount - 1);
            float localProgress = clamped >= 1f ? 1f : scaled - swingIndex;
            float poseProgress = swingIndex % 2 == 0
                ? localProgress
                : 1f - localProgress;
            float trailIntensity = clamped <= 0f
                ? 0f
                : swingCount == 1
                    ? Mathf.Clamp01(localProgress * 1.5f)
                    : Mathf.Clamp01(0.18f + Mathf.Sin(localProgress * Mathf.PI) * 1.1f);

            return new CombatSwingFrame(
                swingIndex,
                localProgress,
                poseProgress,
                trailIntensity);
        }
    }

    internal readonly struct CombatDuelFrame
    {
        public CombatDuelFrame(
            CombatSwingFrame swing,
            float defenderReaction,
            float contactPulse,
            float reactionDirection)
        {
            Swing = swing;
            DefenderReaction = defenderReaction;
            ContactPulse = contactPulse;
            ReactionDirection = reactionDirection;
        }

        public CombatSwingFrame Swing { get; }
        public float DefenderReaction { get; }
        public float ContactPulse { get; }
        public float ReactionDirection { get; }
    }

    /// <summary>
    /// Samples both actors from one shared clock. A rule-level light attack may contain several
    /// visual cuts, but the defender receives a matching reaction for every cut instead of only
    /// reacting after the complete attack has finished.
    /// </summary>
    internal static class CombatDuelTimeline
    {
        private const float ContactStart = 0.42f;

        public static CombatDuelFrame Sample(float progress, int swingCount)
        {
            CombatSwingFrame swing = CombatSwingTimeline.Sample(progress, swingCount);
            float reactionProgress = Mathf.Clamp01(
                (swing.LocalProgress - ContactStart) / (1f - ContactStart));
            float defenderReaction = Mathf.Sin(reactionProgress * Mathf.PI);
            float contactPulse = Mathf.Sin(
                Mathf.Clamp01(reactionProgress * 1.65f) * Mathf.PI);
            float reactionDirection = swing.SwingIndex % 2 == 0 ? 1f : -1f;

            return new CombatDuelFrame(
                swing,
                defenderReaction,
                contactPulse,
                reactionDirection);
        }
    }

    /// <summary>
    /// Stable presentation phases shared by every combat animation backend.
    /// The rule layer only produces combat beats; this timeline decides how long
    /// their visual phases take.
    /// </summary>
    internal enum CombatAnimationPhase
    {
        Engagement,
        Anticipation,
        Strike,
        HitStop,
        Contact,
        Reaction,
        Recovery,
        Settle
    }

    internal readonly struct CombatAnimationTimingContext
    {
        public CombatAnimationTimingContext(
            CombatOutcome outcome,
            bool continuesFromPrevious,
            bool continuesIntoNext)
        {
            Outcome = outcome;
            ContinuesFromPrevious = continuesFromPrevious;
            ContinuesIntoNext = continuesIntoNext;
        }

        public CombatOutcome Outcome { get; }
        public bool ContinuesFromPrevious { get; }
        public bool ContinuesIntoNext { get; }

        public static CombatAnimationTimingContext From(CombatBeat beat)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            return new CombatAnimationTimingContext(
                beat.Choreography.Outcome,
                beat.ContinuesFromPrevious,
                beat.ContinuesIntoNext);
        }
    }

    /// <summary>
    /// Immutable timing contract for one combat motion. Defaults preserve the
    /// current pacing, while the full constructor lets future weapon profiles or
    /// animation backends override every phase independently.
    /// </summary>
    internal sealed class CombatAnimationTimeline
    {
        private const float DefaultEngagementDuration = 0.18f;
        private const float DefaultChainedEngagementDuration = 0.035f;
        private const float DefaultContactDuration = 0.14f;
        private const float DefaultCounterContactDuration = 0.24f;
        private const float DefaultCounterReactionDuration = 0.48f;
        private const float DefaultBlockedReactionDuration = 0.34f;
        private const float DefaultSettleDuration = 0.12f;
        private const float DefaultChainedSettleDuration = 0.035f;

        public CombatAnimationTimeline(
            float anticipationDuration,
            float strikeDuration,
            float hitReactionDuration,
            float recoveryDuration,
            float hitStopDuration)
            : this(
                DefaultEngagementDuration,
                DefaultChainedEngagementDuration,
                anticipationDuration,
                strikeDuration,
                hitStopDuration,
                DefaultContactDuration,
                DefaultCounterContactDuration,
                hitReactionDuration,
                DefaultCounterReactionDuration,
                DefaultBlockedReactionDuration,
                recoveryDuration,
                DefaultSettleDuration,
                DefaultChainedSettleDuration)
        {
        }

        public CombatAnimationTimeline(
            float engagementDuration,
            float chainedEngagementDuration,
            float anticipationDuration,
            float strikeDuration,
            float hitStopDuration,
            float contactDuration,
            float counterContactDuration,
            float hitReactionDuration,
            float counterReactionDuration,
            float blockedReactionDuration,
            float recoveryDuration,
            float settleDuration,
            float chainedSettleDuration)
        {
            EngagementDuration = ValidateDuration(engagementDuration, nameof(engagementDuration));
            ChainedEngagementDuration = ValidateDuration(
                chainedEngagementDuration,
                nameof(chainedEngagementDuration));
            AnticipationDuration = ValidateDuration(
                anticipationDuration,
                nameof(anticipationDuration));
            StrikeDuration = ValidateDuration(strikeDuration, nameof(strikeDuration));
            HitStopDuration = ValidateDuration(hitStopDuration, nameof(hitStopDuration));
            ContactDuration = ValidateDuration(contactDuration, nameof(contactDuration));
            CounterContactDuration = ValidateDuration(
                counterContactDuration,
                nameof(counterContactDuration));
            HitReactionDuration = ValidateDuration(
                hitReactionDuration,
                nameof(hitReactionDuration));
            CounterReactionDuration = ValidateDuration(
                counterReactionDuration,
                nameof(counterReactionDuration));
            BlockedReactionDuration = ValidateDuration(
                blockedReactionDuration,
                nameof(blockedReactionDuration));
            RecoveryDuration = ValidateDuration(recoveryDuration, nameof(recoveryDuration));
            SettleDuration = ValidateDuration(settleDuration, nameof(settleDuration));
            ChainedSettleDuration = ValidateDuration(
                chainedSettleDuration,
                nameof(chainedSettleDuration));
        }

        public float EngagementDuration { get; }
        public float ChainedEngagementDuration { get; }
        public float AnticipationDuration { get; }
        public float StrikeDuration { get; }
        public float HitStopDuration { get; }
        public float ContactDuration { get; }
        public float CounterContactDuration { get; }
        public float HitReactionDuration { get; }
        public float CounterReactionDuration { get; }
        public float BlockedReactionDuration { get; }
        public float RecoveryDuration { get; }
        public float SettleDuration { get; }
        public float ChainedSettleDuration { get; }

        public float ResolveDuration(
            CombatAnimationPhase phase,
            CombatAnimationTimingContext context)
        {
            switch (phase)
            {
                case CombatAnimationPhase.Engagement:
                    return context.ContinuesFromPrevious
                        ? ChainedEngagementDuration
                        : EngagementDuration;
                case CombatAnimationPhase.Anticipation:
                    return AnticipationDuration;
                case CombatAnimationPhase.Strike:
                    return StrikeDuration;
                case CombatAnimationPhase.HitStop:
                    return HitStopDuration;
                case CombatAnimationPhase.Contact:
                    return context.Outcome == CombatOutcome.Counter
                        ? CounterContactDuration
                        : ContactDuration;
                case CombatAnimationPhase.Reaction:
                    return ResolveReactionDuration(context.Outcome);
                case CombatAnimationPhase.Recovery:
                    return RecoveryDuration;
                case CombatAnimationPhase.Settle:
                    return context.ContinuesIntoNext
                        ? ChainedSettleDuration
                        : SettleDuration;
                default:
                    throw new ArgumentOutOfRangeException(nameof(phase), phase, null);
            }
        }

        public float ResolveTotalDuration(CombatAnimationTimingContext context)
        {
            return ResolveDuration(CombatAnimationPhase.Engagement, context) +
                ResolveDuration(CombatAnimationPhase.Anticipation, context) +
                ResolveDuration(CombatAnimationPhase.Strike, context) +
                ResolveDuration(CombatAnimationPhase.HitStop, context) +
                ResolveDuration(CombatAnimationPhase.Contact, context) +
                ResolveDuration(CombatAnimationPhase.Reaction, context) +
                ResolveDuration(CombatAnimationPhase.Recovery, context) +
                ResolveDuration(CombatAnimationPhase.Settle, context);
        }

        private float ResolveReactionDuration(CombatOutcome outcome)
        {
            switch (outcome)
            {
                case CombatOutcome.Hit:
                    return HitReactionDuration;
                case CombatOutcome.Counter:
                    return CounterReactionDuration;
                case CombatOutcome.Blocked:
                    return BlockedReactionDuration;
                default:
                    throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null);
            }
        }

        private static float ValidateDuration(float duration, string parameterName)
        {
            if (float.IsNaN(duration) || float.IsInfinity(duration) || duration < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    duration,
                    "Animation durations must be finite and non-negative.");
            }

            return duration;
        }
    }
}
