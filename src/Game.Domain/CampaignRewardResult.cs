using System;

namespace StickCardRoguelike.Domain;

public sealed class CampaignRewardResult
{
    private CampaignRewardResult(
        CampaignRewardKind kind,
        CardInstanceSnapshot? card,
        CampaignWeaponSnapshot? weapon)
    {
        Kind = kind;
        Card = card;
        Weapon = weapon;
    }

    public CampaignRewardKind Kind { get; }
    public CardInstanceSnapshot? Card { get; }
    public CampaignWeaponSnapshot? Weapon { get; }

    public static CampaignRewardResult ForCard(CardInstanceSnapshot card)
    {
        return new CampaignRewardResult(
            CampaignRewardKind.Card,
            card ?? throw new ArgumentNullException(nameof(card)),
            null);
    }

    public static CampaignRewardResult ForWeapon(CampaignWeaponSnapshot weapon)
    {
        return new CampaignRewardResult(
            CampaignRewardKind.Weapon,
            null,
            weapon ?? throw new ArgumentNullException(nameof(weapon)));
    }
}
