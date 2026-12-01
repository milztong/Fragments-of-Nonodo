using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal enum AnimationVariant
    {
        Standard,
        ComboOpener,
        ComboFollowUp,
        ComboFinisher,
        CounterReversal
    }

    internal sealed class CombatBeat
    {
        public CombatBeat(
            ResolutionStep step,
            CombatChoreography choreography,
            AnimationVariant variant,
            int comboIndex,
            int comboLength,
            string comboSignatureId = null,
            CombatPhraseRole phraseRole = CombatPhraseRole.None,
            CombatPhraseRole nextPhraseRole = CombatPhraseRole.None)
        {
            Step = step ?? throw new ArgumentNullException(nameof(step));
            Choreography = choreography ?? throw new ArgumentNullException(nameof(choreography));
            Variant = variant;
            ComboIndex = comboIndex;
            ComboLength = comboLength;
            ComboSignatureId = comboSignatureId ?? string.Empty;
            PhraseRole = phraseRole;
            NextPhraseRole = nextPhraseRole;
        }

        public ResolutionStep Step { get; }
        public CombatChoreography Choreography { get; }
        public AnimationVariant Variant { get; }
        public int ComboIndex { get; }
        public int ComboLength { get; }
        public string ComboSignatureId { get; }
        public CombatPhraseRole PhraseRole { get; }
        public CombatPhraseRole NextPhraseRole { get; }
        public bool HasComboSignature => !string.IsNullOrEmpty(ComboSignatureId);
        public bool ContinuesFromPrevious => ComboIndex > 1;
        public bool ContinuesIntoNext => ComboIndex > 0 && ComboIndex < ComboLength;
    }

    internal sealed class CombatSequence
    {
        public CombatSequence(IReadOnlyList<CombatBeat> beats)
        {
            Beats = beats ?? throw new ArgumentNullException(nameof(beats));
        }

        public IReadOnlyList<CombatBeat> Beats { get; }
    }

    internal static class CombatSequenceCompiler
    {
        public static CombatSequence Compile(IReadOnlyList<ResolutionStep> steps)
        {
            if (steps == null)
            {
                throw new ArgumentNullException(nameof(steps));
            }

            var resolved = steps
                .Where(step => step.Events.OfType<AttackRevealed>().Any() &&
                    step.Events.OfType<DefenseRevealed>().Any())
                .Select(step => new ResolvedBeat(step, CombatChoreographyFactory.Create(step.Events)))
                .ToArray();
            var beats = new List<CombatBeat>(resolved.Length);

            int index = 0;
            while (index < resolved.Length)
            {
                ResolvedBeat current = resolved[index];
                if (current.Choreography.Outcome != CombatOutcome.Hit)
                {
                    beats.Add(new CombatBeat(
                        current.Step,
                        current.Choreography,
                        current.Choreography.Outcome == CombatOutcome.Counter
                            ? AnimationVariant.CounterReversal
                            : AnimationVariant.Standard,
                        0,
                        0));
                    index++;
                    continue;
                }

                int chainStart = index;
                PlayerId attacker = current.Choreography.Attacker;
                while (index < resolved.Length &&
                    resolved[index].Choreography.Outcome == CombatOutcome.Hit &&
                    resolved[index].Choreography.Attacker == attacker)
                {
                    index++;
                }

                int chainLength = index - chainStart;
                AttackType[] attackPattern = resolved
                    .Skip(chainStart)
                    .Take(chainLength)
                    .Select(item => item.Choreography.AttackType)
                    .ToArray();
                CombatComboSignatureCatalog.TryResolve(
                    attackPattern,
                    out CombatComboSignatureMatch signature);
                for (int chainOffset = 0; chainOffset < chainLength; chainOffset++)
                {
                    ResolvedBeat item = resolved[chainStart + chainOffset];
                    beats.Add(new CombatBeat(
                        item.Step,
                        item.Choreography,
                        SelectVariant(chainOffset, chainLength),
                        chainLength > 1 ? chainOffset + 1 : 0,
                        chainLength > 1 ? chainLength : 0,
                        signature == null ? null : signature.Id,
                        signature == null
                            ? CombatPhraseRole.None
                            : signature.Roles[chainOffset],
                        signature == null || chainOffset + 1 >= chainLength
                            ? CombatPhraseRole.None
                            : signature.Roles[chainOffset + 1]));
                }
            }

            return new CombatSequence(beats.AsReadOnly());
        }

        private static AnimationVariant SelectVariant(int zeroBasedIndex, int chainLength)
        {
            if (chainLength <= 1)
            {
                return AnimationVariant.Standard;
            }

            if (zeroBasedIndex == 0)
            {
                return AnimationVariant.ComboOpener;
            }

            if (zeroBasedIndex == chainLength - 1 && chainLength >= 3)
            {
                return AnimationVariant.ComboFinisher;
            }

            return AnimationVariant.ComboFollowUp;
        }

        private sealed class ResolvedBeat
        {
            public ResolvedBeat(ResolutionStep step, CombatChoreography choreography)
            {
                Step = step;
                Choreography = choreography;
            }

            public ResolutionStep Step { get; }
            public CombatChoreography Choreography { get; }
        }
    }
}
