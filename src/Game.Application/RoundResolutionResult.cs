using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public sealed class RoundResolutionResult
{
    public RoundResolutionResult(
        IReadOnlyList<ResolutionStep> steps,
        MatchPhase resultingPhase)
    {
        Steps = steps ?? throw new ArgumentNullException(nameof(steps));
        Events = steps.SelectMany(step => step.Events).ToArray();
        ResultingPhase = resultingPhase;
    }

    public IReadOnlyList<ResolutionStep> Steps { get; }
    public IReadOnlyList<CombatEvent> Events { get; }
    public MatchPhase ResultingPhase { get; }
}
