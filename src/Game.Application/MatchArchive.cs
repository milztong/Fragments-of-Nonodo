using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public sealed class RecordedResolutionStep
{
    public RecordedResolutionStep(int roundNumber, ResolutionStepSnapshot step)
    {
        if (roundNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(roundNumber));
        }

        RoundNumber = roundNumber;
        Step = step ?? throw new ArgumentNullException(nameof(step));
    }

    public int RoundNumber { get; }
    public ResolutionStepSnapshot Step { get; }

    public ResolutionStep RestoreStep()
    {
        return ResolutionStep.Restore(Step);
    }
}

public sealed class MatchArchive
{
    public const int CurrentFormatVersion = 1;

    public MatchArchive(
        int formatVersion,
        string matchId,
        MatchSnapshot match,
        IEnumerable<RecordedResolutionStep> replay)
    {
        if (formatVersion != CurrentFormatVersion)
        {
            throw new NotSupportedException(
                $"Match archive format {formatVersion} is not supported.");
        }

        if (string.IsNullOrWhiteSpace(matchId))
        {
            throw new ArgumentException("A match id is required.", nameof(matchId));
        }

        if (replay is null)
        {
            throw new ArgumentNullException(nameof(replay));
        }

        RecordedResolutionStep[] replayCopy = replay.ToArray();
        if (replayCopy.Any(step => step is null))
        {
            throw new ArgumentException("A replay cannot contain null steps.", nameof(replay));
        }

        Match = match ?? throw new ArgumentNullException(nameof(match));
        if (replayCopy.Any(step => step.RoundNumber > Match.RoundNumber))
        {
            throw new ArgumentException(
                "A replay step cannot belong to a future round.",
                nameof(replay));
        }

        FormatVersion = formatVersion;
        MatchId = matchId;
        Replay = new ReadOnlyCollection<RecordedResolutionStep>(replayCopy);
    }

    public int FormatVersion { get; }
    public string MatchId { get; }
    public MatchSnapshot Match { get; }
    public IReadOnlyList<RecordedResolutionStep> Replay { get; }
}
