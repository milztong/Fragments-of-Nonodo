using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class WeaponCombatTextTests
    {
        [Test]
        public void Describe_DerivesCriticalAndClassEffectsFromResolvedProfile()
        {
            WeaponCombatProfile profile = WeaponMechanicsCatalog.CreateProfile(
                new CampaignWeaponSnapshot(
                    "test-critical-sword",
                    WeaponClassIds.OneHandedSword.Value,
                    "test-critical-sword-visual",
                    "Kritklinge",
                    CampaignWeaponRarity.Rare,
                    WeaponBuildIds.Critical));

            string description = WeaponCombatText.Describe(profile);

            Assert.That(description, Does.Contain("JEDER 3. TREFFER: +4 KRIT-SCHADEN"));
            Assert.That(description, Does.Contain("LEICHTER TREFFER: +1 SCHADEN"));
            Assert.That(description, Does.Contain("SYNERGIE PRÄZISION: +2 KRIT-SCHADEN"));
            Assert.That(WeaponCombatText.Title(profile), Is.EqualTo("WAFFE · KRITKLINGE"));
        }

        [Test]
        public void Describe_NeutralProfileHasExplicitFallback()
        {
            Assert.That(
                WeaponCombatText.Describe(WeaponCombatProfile.Neutral),
                Is.EqualTo("KEINE WAFFENEFFEKTE"));
        }
    }
}
