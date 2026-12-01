using System;
using System.Collections.Generic;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal enum DuelV2Pose
    {
        Offstage,
        Guard,
        Pressure,
        HitStagger,
        Recoiling,
        CounterReady,
        Airborne,
        Grounded
    }

    internal enum DuelV2MotionKind
    {
        Entrance,
        PhaseTransition,
        Exchange,
        Settle
    }

    internal readonly struct DuelV2Contact
    {
        public DuelV2Contact(float normalizedTime, bool resolvesRuleOutcome)
        {
            if (normalizedTime < 0f || normalizedTime > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(normalizedTime));
            }

            NormalizedTime = normalizedTime;
            ResolvesRuleOutcome = resolvesRuleOutcome;
        }

        public float NormalizedTime { get; }
        public bool ResolvesRuleOutcome { get; }
    }

    internal sealed class DuelV2MotionTemplate
    {
        public DuelV2MotionTemplate(
            string id,
            float duration,
            float attackerRootOffset,
            float defenderRootOffset,
            DuelV2Pose attackerExitPose,
            DuelV2Pose defenderExitPose,
            IReadOnlyList<DuelV2Contact> contacts)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A duel motion id is required.", nameof(id));
            }

            if (duration <= 0f || float.IsNaN(duration) || float.IsInfinity(duration))
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }

            Id = id;
            Duration = duration;
            AttackerRootOffset = attackerRootOffset;
            DefenderRootOffset = defenderRootOffset;
            AttackerExitPose = attackerExitPose;
            DefenderExitPose = defenderExitPose;
            Contacts = contacts ?? throw new ArgumentNullException(nameof(contacts));
        }

        public string Id { get; }
        public float Duration { get; }
        public float AttackerRootOffset { get; }
        public float DefenderRootOffset { get; }
        public DuelV2Pose AttackerExitPose { get; }
        public DuelV2Pose DefenderExitPose { get; }
        public IReadOnlyList<DuelV2Contact> Contacts { get; }
    }

    internal interface IDuelV2MotionLibrary
    {
        DuelV2MotionTemplate Resolve(
            CombatBeat beat,
            DuelV2Pose attackerPose,
            DuelV2Pose defenderPose,
            bool unleashedBossAttack);
    }

    /// <summary>
    /// Temporary code-backed catalog for the first vertical slice. Its contract mirrors the
    /// future ScriptableObject motion library, so authored paired clips can replace the values
    /// without changing the sequence compiler or combat rules.
    /// </summary>
    internal sealed class DefaultDuelV2MotionLibrary : IDuelV2MotionLibrary
    {
        private static readonly DuelV2Contact[] TripleHitContacts =
        {
            new DuelV2Contact(0.36f, false),
            new DuelV2Contact(0.61f, false),
            new DuelV2Contact(0.84f, true)
        };

        private static readonly DuelV2Contact[] SingleHitContact =
        {
            new DuelV2Contact(0.68f, true)
        };

        private static readonly DuelV2Contact[] CounterContact =
        {
            new DuelV2Contact(0.52f, true)
        };

        private static readonly DuelV2Contact[] BossVolleyContacts =
        {
            new DuelV2Contact(0.3f, false),
            new DuelV2Contact(0.56f, false),
            new DuelV2Contact(0.82f, true)
        };

        private static readonly DuelV2Contact[] BossPulseContacts =
        {
            new DuelV2Contact(0.38f, false),
            new DuelV2Contact(0.68f, true)
        };

        public DuelV2MotionTemplate Resolve(
            CombatBeat beat,
            DuelV2Pose attackerPose,
            DuelV2Pose defenderPose,
            bool unleashedBossAttack)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            CombatChoreography choreography = beat.Choreography;
            if (choreography.Outcome == CombatOutcome.Counter)
            {
                return new DuelV2MotionTemplate(
                    "duel.counter." + choreography.DefenseType.ToString().ToLowerInvariant(),
                    0.42f,
                    -0.22f,
                    -0.08f,
                    DuelV2Pose.Recoiling,
                    DuelV2Pose.CounterReady,
                    CounterContact);
            }

            if (choreography.Outcome == CombatOutcome.Blocked)
            {
                return new DuelV2MotionTemplate(
                    "duel.blocked",
                    0.48f,
                    -0.18f,
                    0f,
                    DuelV2Pose.Recoiling,
                    DuelV2Pose.Guard,
                    SingleHitContact);
            }

            if (unleashedBossAttack)
            {
                return ResolveUnleashedBoss(beat);
            }

            bool followsCounter = attackerPose == DuelV2Pose.CounterReady;
            bool continuesPressure = attackerPose == DuelV2Pose.Pressure;
            string entrySuffix = followsCounter
                ? ".counter-followup"
                : continuesPressure
                    ? ".chain"
                    : ".opener";

            if (choreography.AttackType == AttackType.Light)
            {
                return new DuelV2MotionTemplate(
                    "duel.light.triple" + entrySuffix,
                    beat.ContinuesFromPrevious ? 0.4f : 0.52f,
                    continuesPressure ? 0.28f : 0.46f,
                    continuesPressure ? 0.18f : 0.24f,
                    DuelV2Pose.Pressure,
                    DuelV2Pose.HitStagger,
                    TripleHitContacts);
            }

            string attackId = choreography.AttackType == AttackType.Heavy
                ? "duel.heavy"
                : "duel.class";
            return new DuelV2MotionTemplate(
                attackId + entrySuffix,
                choreography.AttackType == AttackType.Heavy ? 0.76f : 0.66f,
                0.52f,
                0.3f,
                DuelV2Pose.Pressure,
                DuelV2Pose.HitStagger,
                SingleHitContact);
        }

        private static DuelV2MotionTemplate ResolveUnleashedBoss(CombatBeat beat)
        {
            if (beat.Variant == AnimationVariant.ComboFinisher)
            {
                return new DuelV2MotionTemplate(
                    "duel.boss.world-eclipse",
                    0.86f,
                    0.12f,
                    0.62f,
                    DuelV2Pose.Pressure,
                    DuelV2Pose.Grounded,
                    SingleHitContact);
            }

            if (beat.ComboIndex == 3)
            {
                return new DuelV2MotionTemplate(
                    "duel.boss.starless-lance",
                    0.64f,
                    0.38f,
                    0.34f,
                    DuelV2Pose.Pressure,
                    DuelV2Pose.HitStagger,
                    SingleHitContact);
            }

            if (beat.ComboIndex > 1 && beat.ComboIndex % 2 == 0)
            {
                return new DuelV2MotionTemplate(
                    "duel.boss.rift-pulse",
                    0.48f,
                    -0.08f,
                    0.28f,
                    DuelV2Pose.Pressure,
                    DuelV2Pose.HitStagger,
                    BossPulseContacts);
            }

            return new DuelV2MotionTemplate(
                "duel.boss.abyss-volley",
                0.56f,
                0.18f,
                0.24f,
                DuelV2Pose.Pressure,
                DuelV2Pose.HitStagger,
                BossVolleyContacts);
        }
    }

    internal sealed class DuelV2Cue
    {
        public DuelV2Cue(
            DuelV2MotionKind kind,
            string motionId,
            float startTime,
            float duration,
            CombatBeat sourceBeat,
            PlayerId? attacker,
            PlayerId? defender,
            DuelV2Pose playerOneEntryPose,
            DuelV2Pose playerTwoEntryPose,
            DuelV2Pose playerOneExitPose,
            DuelV2Pose playerTwoExitPose,
            float playerOneStartX,
            float playerTwoStartX,
            float playerOneEndX,
            float playerTwoEndX,
            IReadOnlyList<DuelV2Contact> contacts,
            EncounterPhaseTransition sourcePhaseTransition = null,
            CardAnimationRecipe cardAnimationRecipe = null)
        {
            Kind = kind;
            MotionId = motionId ?? throw new ArgumentNullException(nameof(motionId));
            StartTime = startTime;
            Duration = duration;
            SourceBeat = sourceBeat;
            Attacker = attacker;
            Defender = defender;
            PlayerOneEntryPose = playerOneEntryPose;
            PlayerTwoEntryPose = playerTwoEntryPose;
            PlayerOneExitPose = playerOneExitPose;
            PlayerTwoExitPose = playerTwoExitPose;
            PlayerOneStartX = playerOneStartX;
            PlayerTwoStartX = playerTwoStartX;
            PlayerOneEndX = playerOneEndX;
            PlayerTwoEndX = playerTwoEndX;
            Contacts = contacts ?? throw new ArgumentNullException(nameof(contacts));
            SourcePhaseTransition = sourcePhaseTransition;
            CardAnimationRecipe = cardAnimationRecipe;
        }

        public DuelV2MotionKind Kind { get; }
        public string MotionId { get; }
        public float StartTime { get; }
        public float Duration { get; }
        public CombatBeat SourceBeat { get; }
        public PlayerId? Attacker { get; }
        public PlayerId? Defender { get; }
        public DuelV2Pose PlayerOneEntryPose { get; }
        public DuelV2Pose PlayerTwoEntryPose { get; }
        public DuelV2Pose PlayerOneExitPose { get; }
        public DuelV2Pose PlayerTwoExitPose { get; }
        public float PlayerOneStartX { get; }
        public float PlayerTwoStartX { get; }
        public float PlayerOneEndX { get; }
        public float PlayerTwoEndX { get; }
        public IReadOnlyList<DuelV2Contact> Contacts { get; }
        public EncounterPhaseTransition SourcePhaseTransition { get; }
        public CardAnimationRecipe CardAnimationRecipe { get; }
        public float EndTime => StartTime + Duration;
    }

    internal sealed class DuelV2Timeline
    {
        public DuelV2Timeline(IReadOnlyList<DuelV2Cue> cues)
        {
            Cues = cues ?? throw new ArgumentNullException(nameof(cues));
        }

        public IReadOnlyList<DuelV2Cue> Cues { get; }
        public float Duration => Cues.Count == 0 ? 0f : Cues[Cues.Count - 1].EndTime;
    }

    /// <summary>
    /// Converts the complete resolved round into one continuous two-actor performance. Positions
    /// and poses are carried from cue to cue; there is deliberately no per-beat home or idle reset.
    /// </summary>
    internal sealed class DuelV2TimelineCompiler
    {
        private const float StageLimit = 3.25f;
        private const float MinimumSpacing = 1.55f;
        private readonly IDuelV2MotionLibrary motionLibrary;
        private readonly CardAnimationRecipeCatalog cardAnimationRecipes;

        public DuelV2TimelineCompiler(
            IDuelV2MotionLibrary motionLibrary = null,
            CardAnimationRecipeCatalog cardAnimationRecipes = null)
        {
            this.motionLibrary = motionLibrary ?? new DefaultDuelV2MotionLibrary();
            this.cardAnimationRecipes = cardAnimationRecipes ?? CardAnimationRecipeCatalog.Empty;
        }

        public DuelV2Timeline Compile(
            CombatSequence sequence,
            EncounterPhaseTransition phaseTransition = null,
            EncounterPhaseTransition enemyPhase = null)
        {
            if (sequence == null)
            {
                throw new ArgumentNullException(nameof(sequence));
            }

            var cues = new List<DuelV2Cue>(sequence.Beats.Count + 2);
            float time = 0f;
            float playerOneX = 4.5f;
            float playerTwoX = -4.5f;
            DuelV2Pose playerOnePose = DuelV2Pose.Offstage;
            DuelV2Pose playerTwoPose = DuelV2Pose.Offstage;

            cues.Add(new DuelV2Cue(
                DuelV2MotionKind.Entrance,
                "duel.entrance.guard",
                time,
                0.58f,
                null,
                null,
                null,
                playerOnePose,
                playerTwoPose,
                DuelV2Pose.Guard,
                DuelV2Pose.Guard,
                playerOneX,
                playerTwoX,
                2f,
                -2f,
                Array.Empty<DuelV2Contact>()));
            time += 0.58f;
            playerOneX = 2f;
            playerTwoX = -2f;
            playerOnePose = DuelV2Pose.Guard;
            playerTwoPose = DuelV2Pose.Guard;

            if (phaseTransition != null)
            {
                float duration = phaseTransition.Profile.FocusDuration +
                    phaseTransition.Profile.SurgeDuration +
                    phaseTransition.Profile.RevealDuration;
                cues.Add(new DuelV2Cue(
                    DuelV2MotionKind.PhaseTransition,
                    "duel.phase.dark-awakening",
                    time,
                    duration,
                    null,
                    PlayerId.PlayerTwo,
                    PlayerId.PlayerOne,
                    playerOnePose,
                    playerTwoPose,
                    DuelV2Pose.Guard,
                    DuelV2Pose.CounterReady,
                    playerOneX,
                    playerTwoX,
                    playerOneX,
                    playerTwoX,
                    Array.Empty<DuelV2Contact>(),
                    phaseTransition));
                time += duration;
                playerOnePose = DuelV2Pose.Guard;
                playerTwoPose = DuelV2Pose.CounterReady;
            }

            foreach (CombatBeat beat in sequence.Beats)
            {
                PlayerId attacker = beat.Choreography.Attacker;
                PlayerId defender = beat.Choreography.Defender;
                DuelV2Pose attackerPose = Pose(attacker, playerOnePose, playerTwoPose);
                DuelV2Pose defenderPose = Pose(defender, playerOnePose, playerTwoPose);
                DuelV2MotionTemplate template = motionLibrary.Resolve(
                    beat,
                    attackerPose,
                    defenderPose,
                    attacker == PlayerId.PlayerTwo &&
                    (phaseTransition != null || enemyPhase != null));
                float attackerX = Position(attacker, playerOneX, playerTwoX);
                float defenderX = Position(defender, playerOneX, playerTwoX);
                float attackDirection = Math.Sign(defenderX - attackerX);
                if (attackDirection == 0f)
                {
                    attackDirection = attacker == PlayerId.PlayerOne ? -1f : 1f;
                }

                float attackerEndX = attackerX +
                    attackDirection * template.AttackerRootOffset;
                float defenderEndX = defenderX +
                    attackDirection * template.DefenderRootOffset;
                KeepOrdered(
                    attackDirection,
                    ref attackerEndX,
                    ref defenderEndX);
                KeepOnStage(ref attackerEndX, ref defenderEndX);

                float playerOneEndX = attacker == PlayerId.PlayerOne
                    ? attackerEndX
                    : defenderEndX;
                float playerTwoEndX = attacker == PlayerId.PlayerTwo
                    ? attackerEndX
                    : defenderEndX;
                DuelV2Pose playerOneExitPose = attacker == PlayerId.PlayerOne
                    ? template.AttackerExitPose
                    : template.DefenderExitPose;
                DuelV2Pose playerTwoExitPose = attacker == PlayerId.PlayerTwo
                    ? template.AttackerExitPose
                    : template.DefenderExitPose;
                CardAnimationRecipe cardAnimationRecipe = null;
                if (!string.IsNullOrEmpty(beat.Choreography.CardDefinitionId))
                {
                    cardAnimationRecipes.TryGet(
                        beat.Choreography.CardDefinitionId,
                        out cardAnimationRecipe);
                }

                cues.Add(new DuelV2Cue(
                    DuelV2MotionKind.Exchange,
                    template.Id,
                    time,
                    template.Duration,
                    beat,
                    attacker,
                    defender,
                    playerOnePose,
                    playerTwoPose,
                    playerOneExitPose,
                    playerTwoExitPose,
                    playerOneX,
                    playerTwoX,
                    playerOneEndX,
                    playerTwoEndX,
                    ResolveContacts(template, cardAnimationRecipe),
                    cardAnimationRecipe: cardAnimationRecipe));

                time += template.Duration;
                playerOneX = playerOneEndX;
                playerTwoX = playerTwoEndX;
                playerOnePose = playerOneExitPose;
                playerTwoPose = playerTwoExitPose;
            }

            cues.Add(new DuelV2Cue(
                DuelV2MotionKind.Settle,
                "duel.settle.hold",
                time,
                0.24f,
                null,
                null,
                null,
                playerOnePose,
                playerTwoPose,
                playerOnePose,
                playerTwoPose,
                playerOneX,
                playerTwoX,
                playerOneX,
                playerTwoX,
                Array.Empty<DuelV2Contact>()));

            return new DuelV2Timeline(cues.AsReadOnly());
        }

        private static IReadOnlyList<DuelV2Contact> ResolveContacts(
            DuelV2MotionTemplate template,
            CardAnimationRecipe cardAnimationRecipe)
        {
            if (cardAnimationRecipe == null || cardAnimationRecipe.ContactTimes.Count == 0)
            {
                return template.Contacts;
            }

            var contacts = new DuelV2Contact[cardAnimationRecipe.ContactTimes.Count];
            for (int index = 0; index < contacts.Length; index++)
            {
                contacts[index] = new DuelV2Contact(
                    cardAnimationRecipe.ContactTimes[index],
                    resolvesRuleOutcome: index == contacts.Length - 1);
            }

            return contacts;
        }

        private static DuelV2Pose Pose(
            PlayerId player,
            DuelV2Pose playerOne,
            DuelV2Pose playerTwo)
        {
            return player == PlayerId.PlayerOne ? playerOne : playerTwo;
        }

        private static float Position(PlayerId player, float playerOne, float playerTwo)
        {
            return player == PlayerId.PlayerOne ? playerOne : playerTwo;
        }

        private static void KeepOrdered(
            float attackDirection,
            ref float attackerX,
            ref float defenderX)
        {
            float signedSpacing = (defenderX - attackerX) * attackDirection;
            if (signedSpacing >= MinimumSpacing)
            {
                return;
            }

            defenderX += attackDirection * (MinimumSpacing - signedSpacing);
        }

        private static void KeepOnStage(ref float firstX, ref float secondX)
        {
            float minimum = Math.Min(firstX, secondX);
            float maximum = Math.Max(firstX, secondX);
            float correction = minimum < -StageLimit
                ? -StageLimit - minimum
                : maximum > StageLimit
                    ? StageLimit - maximum
                    : 0f;
            firstX += correction;
            secondX += correction;
        }
    }
}
