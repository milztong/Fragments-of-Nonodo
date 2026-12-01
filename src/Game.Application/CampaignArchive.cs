using System;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public sealed class CampaignArchive
{
    public const int CurrentFormatVersion = 1;

    public CampaignArchive(
        int formatVersion,
        CampaignRunSnapshot run,
        MatchArchive? activeMatch,
        CampaignBlueprint? generatedBlueprint = null)
    {
        if (formatVersion != CurrentFormatVersion)
        {
            throw new NotSupportedException(
                $"Campaign archive format {formatVersion} is not supported.");
        }

        FormatVersion = formatVersion;
        Run = run ?? throw new ArgumentNullException(nameof(run));
        ActiveMatch = activeMatch;
        GeneratedBlueprint = generatedBlueprint;

        if (generatedBlueprint is not null &&
            (!string.Equals(generatedBlueprint.Id, run.BlueprintId, StringComparison.Ordinal) ||
             !generatedBlueprint.ContentVersion.Equals(run.ContentVersion) ||
             !string.Equals(
                 generatedBlueprint.ContentVariantId,
                 run.ContentVariantId,
                 StringComparison.Ordinal)))
        {
            throw new ArgumentException(
                "The generated blueprint must match the archived campaign run.",
                nameof(generatedBlueprint));
        }

        bool requiresMatch = run.Phase == CampaignRunPhase.Battle;
        if (requiresMatch != (activeMatch is not null))
        {
            throw new ArgumentException(
                "A battle-phase campaign archive requires exactly one active match.",
                nameof(activeMatch));
        }

        if (activeMatch is not null &&
            !activeMatch.Match.ContentVersion.Equals(run.ContentVersion))
        {
            throw new ArgumentException(
                "Campaign and active match must use the same content version.",
                nameof(activeMatch));
        }
    }

    public int FormatVersion { get; }
    public CampaignRunSnapshot Run { get; }
    public MatchArchive? ActiveMatch { get; }
    public CampaignBlueprint? GeneratedBlueprint { get; }
}
