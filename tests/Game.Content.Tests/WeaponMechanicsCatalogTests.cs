using System.Linq;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Content.Tests;

public sealed class WeaponMechanicsCatalogTests
{
    [Theory]
    [InlineData(CampaignWeaponRarity.Common, 1)]
    [InlineData(CampaignWeaponRarity.Rare, 2)]
    [InlineData(CampaignWeaponRarity.Epic, 3)]
    [InlineData(CampaignWeaponRarity.Legendary, 4)]
    public void RarityDefinesAFixedPowerBudget(CampaignWeaponRarity rarity, int expected)
    {
        Assert.Equal(expected, WeaponMechanicsCatalog.PowerBudget(rarity));
    }

    [Fact]
    public void RarePowerGreatswordCombinesBuildAndClassDamage()
    {
        WeaponCombatProfile result = WeaponMechanicsCatalog.CreateProfile(new CampaignWeaponSnapshot(
            "greatsword-1",
            WeaponClassIds.Greatsword.Value,
            "visual.greatsword-1",
            "Runenbrecher",
            CampaignWeaponRarity.Rare));

        Assert.Collection(
            result.Effects,
            rarity =>
            {
                Assert.Equal(WeaponMechanicsCatalog.PowerBuildEffectId, rarity.Id);
                Assert.Equal(WeaponEffectTrigger.EveryHit, rarity.Trigger);
                Assert.Equal(2, rarity.Amount);
            },
            passive =>
            {
                Assert.Equal(WeaponMechanicsCatalog.GreatswordCrushingEffectId, passive.Id);
                Assert.Equal(WeaponEffectTrigger.HeavyHit, passive.Trigger);
                Assert.Equal(1, passive.Amount);
            });
    }

    [Fact]
    public void StaffUsesTheSharedLifeStealEffectModel()
    {
        WeaponCombatProfile result = WeaponMechanicsCatalog.CreateProfile(new CampaignWeaponSnapshot(
            "staff-1",
            WeaponClassIds.Staff.Value,
            "visual.staff-1",
            "Seelenstab"));

        WeaponEffectDefinition effect = Assert.Single(
            result.Effects.Where(item => item.Id == WeaponMechanicsCatalog.StaffLifeStealEffectId));
        Assert.Equal(WeaponEffectType.LifeSteal, effect.Type);
        Assert.Equal(WeaponEffectTrigger.ClassHit, effect.Trigger);
        Assert.Equal(100, effect.Amount);
    }

    [Theory]
    [InlineData(WeaponBuildIds.Power, WeaponEffectType.BonusDamage, 1, 1)]
    [InlineData(WeaponBuildIds.Critical, WeaponEffectType.CriticalDamage, 2, 3)]
    [InlineData(WeaponBuildIds.Bleed, WeaponEffectType.ApplyBleed, 1, 1)]
    [InlineData(WeaponBuildIds.Poison, WeaponEffectType.ApplyPoison, 1, 1)]
    [InlineData(WeaponBuildIds.LifeDrain, WeaponEffectType.LifeSteal, 25, 1)]
    public void CommonWeaponsSupportEveryBuild(
        string buildId,
        WeaponEffectType expectedType,
        int expectedAmount,
        int expectedInterval)
    {
        WeaponCombatProfile result = WeaponMechanicsCatalog.CreateProfile(
            new CampaignWeaponSnapshot(
                "sword-" + buildId,
                WeaponClassIds.OneHandedSword.Value,
                "visual." + buildId,
                "Testwaffe",
                CampaignWeaponRarity.Common,
                buildId));

        WeaponEffectDefinition build = result.Effects.Single(effect =>
            effect.Id.StartsWith("weapon.build.", System.StringComparison.Ordinal));
        Assert.Equal(expectedType, build.Type);
        Assert.Equal(expectedAmount, build.Amount);
        Assert.Equal(expectedInterval, build.ActivationInterval);
        WeaponCardSynergyDefinition synergy = Assert.Single(result.CardSynergies);
        Assert.Equal(build.Id, synergy.TargetEffectId);
    }
}
