using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public sealed class CreateCampaignRunRequest
{
    public CreateCampaignRunRequest(
        string runId,
        CampaignBlueprint blueprint,
        IEnumerable<CardInstanceSnapshot> startingDeck,
        IEnumerable<CampaignWeaponSnapshot> startingWeapons,
        string equippedWeaponInstanceId)
    {
        if (string.IsNullOrWhiteSpace(runId))
        {
            throw new ArgumentException("A campaign run id is required.", nameof(runId));
        }

        RunId = runId;
        Blueprint = blueprint ?? throw new ArgumentNullException(nameof(blueprint));
        StartingDeck = startingDeck ?? throw new ArgumentNullException(nameof(startingDeck));
        StartingWeapons = startingWeapons ?? throw new ArgumentNullException(nameof(startingWeapons));
        if (string.IsNullOrWhiteSpace(equippedWeaponInstanceId))
        {
            throw new ArgumentException(
                "An equipped campaign weapon is required.",
                nameof(equippedWeaponInstanceId));
        }

        EquippedWeaponInstanceId = equippedWeaponInstanceId;
    }

    public string RunId { get; }
    public CampaignBlueprint Blueprint { get; }
    public IEnumerable<CardInstanceSnapshot> StartingDeck { get; }
    public IEnumerable<CampaignWeaponSnapshot> StartingWeapons { get; }
    public string EquippedWeaponInstanceId { get; }
}
