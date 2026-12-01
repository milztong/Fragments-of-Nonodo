using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Domain;

public sealed class CampaignRunSnapshot
{
    public const int CurrentFormatVersion = 5;

    public CampaignRunSnapshot(
        int formatVersion,
        string runId,
        string blueprintId,
        string contentVersion,
        CampaignRunPhase phase,
        string? currentNodeId,
        IEnumerable<string> completedNodeIds,
        IEnumerable<string> availableNodeIds,
        IEnumerable<CardInstanceSnapshot> deck,
        IEnumerable<CampaignWeaponSnapshot> weapons,
        string equippedWeaponInstanceId,
        string? contentVariantId = null)
    {
        if (formatVersion != CurrentFormatVersion)
        {
            throw new NotSupportedException(
                $"Campaign snapshot format {formatVersion} is not supported.");
        }

        FormatVersion = formatVersion;
        RunId = RequireText(runId, nameof(runId));
        BlueprintId = RequireText(blueprintId, nameof(blueprintId));
        ContentVersion = new ContentVersion(contentVersion);
        if (!Enum.IsDefined(typeof(CampaignRunPhase), phase))
        {
            throw new ArgumentOutOfRangeException(nameof(phase));
        }

        Phase = phase;
        CurrentNodeId = string.IsNullOrWhiteSpace(currentNodeId) ? null : currentNodeId;
        CompletedNodeIds = CopyIds(completedNodeIds, nameof(completedNodeIds));
        AvailableNodeIds = CopyIds(availableNodeIds, nameof(availableNodeIds));
        Deck = CopyDeck(deck);
        Weapons = CopyWeapons(weapons);
        EquippedWeaponInstanceId = RequireText(
            equippedWeaponInstanceId,
            nameof(equippedWeaponInstanceId));
        ContentVariantId = string.IsNullOrWhiteSpace(contentVariantId)
            ? null
            : RequireText(contentVariantId, nameof(contentVariantId));
        if (!Weapons.Any(weapon => string.Equals(
            weapon.InstanceId,
            EquippedWeaponInstanceId,
            StringComparison.Ordinal)))
        {
            throw new ArgumentException(
                "The equipped campaign weapon must exist in the inventory.",
                nameof(equippedWeaponInstanceId));
        }
    }

    public int FormatVersion { get; }
    public string RunId { get; }
    public string BlueprintId { get; }
    public ContentVersion ContentVersion { get; }
    public CampaignRunPhase Phase { get; }
    public string? CurrentNodeId { get; }
    public IReadOnlyList<string> CompletedNodeIds { get; }
    public IReadOnlyList<string> AvailableNodeIds { get; }
    public IReadOnlyList<CardInstanceSnapshot> Deck { get; }
    public IReadOnlyList<CampaignWeaponSnapshot> Weapons { get; }
    public string EquippedWeaponInstanceId { get; }
    public string? ContentVariantId { get; }

    public CampaignWeaponSnapshot EquippedWeapon => Weapons.Single(weapon => string.Equals(
        weapon.InstanceId,
        EquippedWeaponInstanceId,
        StringComparison.Ordinal));

    private static IReadOnlyList<string> CopyIds(IEnumerable<string> ids, string parameterName)
    {
        if (ids is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        string[] copy = ids.ToArray();
        if (copy.Any(string.IsNullOrWhiteSpace) ||
            copy.Distinct(StringComparer.Ordinal).Count() != copy.Length)
        {
            throw new ArgumentException("Snapshot node ids must be non-empty and unique.", parameterName);
        }

        return new ReadOnlyCollection<string>(copy);
    }

    private static IReadOnlyList<CardInstanceSnapshot> CopyDeck(
        IEnumerable<CardInstanceSnapshot> cards)
    {
        if (cards is null)
        {
            throw new ArgumentNullException(nameof(cards));
        }

        CardInstanceSnapshot[] copy = cards.ToArray();
        if (copy.Length == 0 || copy.Any(card => card is null))
        {
            throw new ArgumentException("A campaign snapshot requires a valid deck.", nameof(cards));
        }

        if (copy.Select(card => card.InstanceId).Distinct(StringComparer.Ordinal).Count() != copy.Length)
        {
            throw new ArgumentException("Snapshot card instance ids must be unique.", nameof(cards));
        }

        return new ReadOnlyCollection<CardInstanceSnapshot>(copy);
    }

    private static IReadOnlyList<CampaignWeaponSnapshot> CopyWeapons(
        IEnumerable<CampaignWeaponSnapshot> weapons)
    {
        if (weapons is null)
        {
            throw new ArgumentNullException(nameof(weapons));
        }

        CampaignWeaponSnapshot[] copy = weapons.ToArray();
        if (copy.Length == 0 || copy.Any(weapon => weapon is null))
        {
            throw new ArgumentException(
                "A campaign snapshot requires a valid weapon inventory.",
                nameof(weapons));
        }

        if (copy.Select(weapon => weapon.InstanceId)
            .Distinct(StringComparer.Ordinal)
            .Count() != copy.Length)
        {
            throw new ArgumentException(
                "Campaign weapon instance ids must be unique.",
                nameof(weapons));
        }

        return new ReadOnlyCollection<CampaignWeaponSnapshot>(copy);
    }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}
