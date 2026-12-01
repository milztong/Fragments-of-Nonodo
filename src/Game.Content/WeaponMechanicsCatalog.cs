using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Content;

public static class WeaponMechanicsCatalog
{
    public const string SwordPrecisionEffectId = "weapon.sword.precision";
    public const string GreatswordCrushingEffectId = "weapon.greatsword.crushing";
    public const string StaffLifeStealEffectId = "weapon.staff.life-steal";
    public const string PowerBuildEffectId = "weapon.build.power";
    public const string CriticalBuildEffectId = "weapon.build.critical";
    public const string BleedBuildEffectId = "weapon.build.bleed";
    public const string PoisonBuildEffectId = "weapon.build.poison";
    public const string LifeDrainBuildEffectId = "weapon.build.life-drain";
    public const string PowerForcefulSynergyId = "weapon.synergy.power-forceful";
    public const string CriticalPrecisionSynergyId = "weapon.synergy.critical-precision";
    public const string BleedMultiHitSynergyId = "weapon.synergy.bleed-multi-hit";
    public const string PoisonToxicSynergyId = "weapon.synergy.poison-toxic";
    public const string LifeDrainVampiricSynergyId = "weapon.synergy.life-drain-vampiric";

    public static WeaponCombatProfile CreateProfile(CampaignWeaponSnapshot weapon)
    {
        if (weapon is null)
        {
            throw new ArgumentNullException(nameof(weapon));
        }

        var effects = new List<WeaponEffectDefinition>();
        var synergies = new List<WeaponCardSynergyDefinition>();
        AddBuildEffect(effects, weapon.BuildId, PowerBudget(weapon.Rarity));
        AddBuildSynergy(synergies, weapon.BuildId);

        var classId = new WeaponClassId(weapon.WeaponClassId);
        if (classId == WeaponClassIds.OneHandedSword)
        {
            effects.Add(new WeaponEffectDefinition(
                SwordPrecisionEffectId,
                WeaponEffectType.BonusDamage,
                WeaponEffectTrigger.LightHit,
                1));
        }
        else if (classId == WeaponClassIds.Greatsword)
        {
            effects.Add(new WeaponEffectDefinition(
                GreatswordCrushingEffectId,
                WeaponEffectType.BonusDamage,
                WeaponEffectTrigger.HeavyHit,
                1));
        }
        else if (classId == WeaponClassIds.Staff)
        {
            effects.Add(new WeaponEffectDefinition(
                StaffLifeStealEffectId,
                WeaponEffectType.LifeSteal,
                WeaponEffectTrigger.ClassHit,
                100));
        }
        else
        {
            throw new InvalidOperationException(
                $"Weapon class '{weapon.WeaponClassId}' has no combat mechanics profile.");
        }

        var result = new WeaponCombatProfile(
            weapon.InstanceId,
            weapon.DisplayName,
            effects,
            synergies);
        if (PowerCost(result) > checked(PowerBudget(weapon.Rarity) + 1))
        {
            throw new InvalidOperationException(
                $"Weapon '{weapon.InstanceId}' exceeds its rarity power budget.");
        }

        return result;
    }

    private static void AddBuildSynergy(
        ICollection<WeaponCardSynergyDefinition> synergies,
        string buildId)
    {
        switch (buildId)
        {
            case WeaponBuildIds.Power:
                synergies.Add(new WeaponCardSynergyDefinition(
                    PowerForcefulSynergyId,
                    CardTags.Forceful,
                    PowerBuildEffectId,
                    1));
                break;
            case WeaponBuildIds.Critical:
                synergies.Add(new WeaponCardSynergyDefinition(
                    CriticalPrecisionSynergyId,
                    CardTags.Precision,
                    CriticalBuildEffectId,
                    2));
                break;
            case WeaponBuildIds.Bleed:
                synergies.Add(new WeaponCardSynergyDefinition(
                    BleedMultiHitSynergyId,
                    CardTags.MultiHit,
                    BleedBuildEffectId,
                    1));
                break;
            case WeaponBuildIds.Poison:
                synergies.Add(new WeaponCardSynergyDefinition(
                    PoisonToxicSynergyId,
                    CardTags.Toxic,
                    PoisonBuildEffectId,
                    1));
                break;
            case WeaponBuildIds.LifeDrain:
                synergies.Add(new WeaponCardSynergyDefinition(
                    LifeDrainVampiricSynergyId,
                    CardTags.Vampiric,
                    LifeDrainBuildEffectId,
                    25));
                break;
            default:
                throw new InvalidOperationException(
                    $"Weapon build '{buildId}' has no card synergy profile.");
        }
    }

    private static void AddBuildEffect(
        ICollection<WeaponEffectDefinition> effects,
        string buildId,
        int power)
    {
        switch (buildId)
        {
            case WeaponBuildIds.Power:
                effects.Add(new WeaponEffectDefinition(
                    PowerBuildEffectId,
                    WeaponEffectType.BonusDamage,
                    WeaponEffectTrigger.EveryHit,
                    power));
                break;
            case WeaponBuildIds.Critical:
                effects.Add(new WeaponEffectDefinition(
                    CriticalBuildEffectId,
                    WeaponEffectType.CriticalDamage,
                    WeaponEffectTrigger.EveryHit,
                    checked(power * 2),
                    3));
                break;
            case WeaponBuildIds.Bleed:
                effects.Add(new WeaponEffectDefinition(
                    BleedBuildEffectId,
                    WeaponEffectType.ApplyBleed,
                    WeaponEffectTrigger.EveryHit,
                    power));
                break;
            case WeaponBuildIds.Poison:
                effects.Add(new WeaponEffectDefinition(
                    PoisonBuildEffectId,
                    WeaponEffectType.ApplyPoison,
                    WeaponEffectTrigger.EveryHit,
                    power));
                break;
            case WeaponBuildIds.LifeDrain:
                effects.Add(new WeaponEffectDefinition(
                    LifeDrainBuildEffectId,
                    WeaponEffectType.LifeSteal,
                    WeaponEffectTrigger.EveryHit,
                    Math.Min(100, checked(power * 25))));
                break;
            default:
                throw new InvalidOperationException(
                    $"Weapon build '{buildId}' has no combat mechanics profile.");
        }
    }

    public static WeaponCombatProfile CreateDefaultProfile(CharacterId characterId)
    {
        CharacterDefinition character = CharacterRoster.GetRequired(characterId);
        bool usesMagic = character.PresentationFamily == CharacterPresentationFamily.Magic;
        return CreateProfile(new CampaignWeaponSnapshot(
            "default." + characterId.ToString().ToLowerInvariant() + "-weapon",
            character.DefaultWeaponClassId.Value,
            usesMagic ? "default.obsidian-staff" : "default.training-sword",
            usesMagic ? "Obsidianstab" : "Trainingsschwert"));
    }

    public static int PowerBudget(CampaignWeaponRarity rarity)
    {
        return rarity switch
        {
            CampaignWeaponRarity.Common => 1,
            CampaignWeaponRarity.Rare => 2,
            CampaignWeaponRarity.Epic => 3,
            CampaignWeaponRarity.Legendary => 4,
            _ => throw new ArgumentOutOfRangeException(nameof(rarity))
        };
    }

    private static int PowerCost(WeaponCombatProfile profile)
    {
        int cost = 0;
        foreach (WeaponEffectDefinition effect in profile.Effects)
        {
            if (effect.Id == PowerBuildEffectId || effect.Id == BleedBuildEffectId ||
                effect.Id == PoisonBuildEffectId)
            {
                cost = checked(cost + effect.Amount);
            }
            else if (effect.Id == CriticalBuildEffectId)
            {
                cost = checked(cost + (effect.Amount / 2));
            }
            else if (effect.Id == LifeDrainBuildEffectId)
            {
                cost = checked(cost + (effect.Amount / 25));
            }
            else
            {
                cost = checked(cost + 1);
            }
        }

        return cost;
    }
}
