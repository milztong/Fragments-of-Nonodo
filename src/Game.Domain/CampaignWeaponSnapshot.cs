using System;

namespace StickCardRoguelike.Domain;

public enum CampaignWeaponRarity
{
    Common,
    Rare,
    Epic,
    Legendary
}

public static class WeaponBuildIds
{
    public const string Power = "power";
    public const string Critical = "critical";
    public const string Bleed = "bleed";
    public const string Poison = "poison";
    public const string LifeDrain = "life-drain";

    public static bool IsKnown(string value)
    {
        return value == Power || value == Critical || value == Bleed ||
            value == Poison || value == LifeDrain;
    }
}

public sealed class CampaignWeaponSnapshot
{
    private const int MaximumTextLength = 128;

    public CampaignWeaponSnapshot(
        string instanceId,
        string weaponClassId,
        string visualAssetId,
        string displayName,
        CampaignWeaponRarity rarity = CampaignWeaponRarity.Common,
        string buildId = WeaponBuildIds.Power)
    {
        if (!Enum.IsDefined(typeof(CampaignWeaponRarity), rarity))
        {
            throw new ArgumentOutOfRangeException(nameof(rarity));
        }

        InstanceId = RequireText(instanceId, nameof(instanceId));
        WeaponClassId = RequireText(weaponClassId, nameof(weaponClassId));
        VisualAssetId = RequireText(visualAssetId, nameof(visualAssetId));
        DisplayName = RequireText(displayName, nameof(displayName));
        Rarity = rarity;
        BuildId = RequireText(buildId, nameof(buildId));
        if (!WeaponBuildIds.IsKnown(BuildId))
        {
            throw new ArgumentException("Campaign weapon build is unknown.", nameof(buildId));
        }
    }

    public string InstanceId { get; }
    public string WeaponClassId { get; }
    public string VisualAssetId { get; }
    public string DisplayName { get; }
    public CampaignWeaponRarity Rarity { get; }
    public string BuildId { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.Length > MaximumTextLength ||
            HasControlCharacter(value))
        {
            throw new ArgumentException("Campaign weapon text is invalid.", parameterName);
        }

        return value.Trim();
    }

    private static bool HasControlCharacter(string value)
    {
        foreach (char character in value)
        {
            if (char.IsControl(character))
            {
                return true;
            }
        }

        return false;
    }
}
