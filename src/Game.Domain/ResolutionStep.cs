using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public sealed class ResolutionStep
{
    internal ResolutionStep(IReadOnlyList<CombatEvent> events)
    {
        if (events is null)
        {
            throw new ArgumentNullException(nameof(events));
        }

        CombatEvent[] copy = events.ToArray();
        if (copy.Length == 0 || copy.Any(item => item is null))
        {
            throw new ArgumentException(
                "A resolution step requires at least one valid event.",
                nameof(events));
        }

        Events = new ReadOnlyCollection<CombatEvent>(copy);
    }

    public IReadOnlyList<CombatEvent> Events { get; }

    public ResolutionStepSnapshot CreateSnapshot()
    {
        return new ResolutionStepSnapshot(Events.Select(CombatEventSnapshot.Capture));
    }

    public static ResolutionStep Restore(ResolutionStepSnapshot snapshot)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        return new ResolutionStep(snapshot.Events.Select(item => item.Restore()).ToArray());
    }
}
