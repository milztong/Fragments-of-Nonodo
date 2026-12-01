using System.IO;
using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class UnityGameContentLoaderTests
    {
        [Test]
        public void LoadPrototype_ProvidesValidatedRuntimeDeck()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();

            var deck = catalog.CreateDeck(PrototypeDeckIds.Standard, "test");

            Assert.That(catalog.Version, Is.EqualTo(PrototypeGameContent.Version));
            Assert.That(deck, Has.Count.EqualTo(20));
            Assert.That(deck[0].Definition.Id, Is.EqualTo(PrototypeCardIds.StandardLightAttack));
            Assert.That(deck[0].Definition.AttackType, Is.EqualTo(AttackType.Light));
            Assert.That(deck[0].Definition.Damage, Is.EqualTo(BattleRules.StandardCardDamage));
            Assert.That(
                catalog.Cards.GetRequired(PrototypeCardIds.ShieldBlock).PlayArea,
                Is.EqualTo(CardPlayArea.Defense));
            Assert.That(
                catalog.Cards.GetRequired(PrototypeCardIds.LifeStealStrike).Effects[1].Type,
                Is.EqualTo(CardEffectType.LifeSteal));
            Assert.That(
                catalog.Cards.GetRequired(PrototypeCardIds.StandardLightAttack).Tags,
                Does.Contain(CardTags.Precision));
            Assert.That(
                catalog.Cards.GetRequired(PrototypeCardIds.PoisonStrike).Tags,
                Does.Contain(CardTags.Toxic));
            Assert.That(catalog.Campaigns, Has.Count.EqualTo(1));
            Assert.That(catalog.Encounters, Has.Count.EqualTo(4));
            Assert.That(
                catalog.GetRequiredEncounter(PrototypeEncounterIds.EliteBattle).PlanStyle,
                Is.EqualTo(EnemyPlanStyle.Combo));
            Assert.That(
                catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun).Nodes,
                Has.Count.EqualTo(5));
            CampaignNodeDefinition rewardNode = catalog
                .GetRequiredCampaign(PrototypeCampaignIds.FirstRun)
                .GetRequiredNode("reward-1");
            Assert.That(rewardNode.Rewards, Has.Count.EqualTo(3));
            Assert.That(rewardNode.WeaponRewards, Has.Count.EqualTo(1));
            Assert.That(
                rewardNode.WeaponRewards[0].WeaponClassId,
                Is.EqualTo(WeaponClassIds.Greatsword.Value));
            Assert.That(
                rewardNode.WeaponRewards[0].Rarity,
                Is.EqualTo(CampaignWeaponRarity.Rare));
        }

        [Test]
        public void LoadPrototype_ProvidesCompleteRainDeckAndThreeClipRecipes()
        {
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();

            CardInstance[] deck = catalog
                .CreateDeck(PrototypeDeckIds.Rain, "rain-test")
                .ToArray();
            CardAnimationRecipe[] recipes = catalog.CardAnimationRecipes.All
                .Where(recipe => recipe.CharacterId == CharacterId.Rain)
                .ToArray();

            Assert.That(deck, Has.Length.EqualTo(20));
            Assert.That(
                deck.Select(card => card.Definition.Id).Distinct().ToArray(),
                Has.Length.EqualTo(20));
            Assert.That(deck.Count(card => card.Definition.PlayArea == CardPlayArea.Attack), Is.EqualTo(14));
            Assert.That(deck.Count(card => card.Definition.PlayArea == CardPlayArea.Defense), Is.EqualTo(6));
            Assert.That(recipes, Has.Length.EqualTo(20));
            Assert.That(recipes.All(recipe => recipe.Clips.Count == 3), Is.True);
            Assert.That(
                recipes.Count(recipe => recipe.Status == CardAnimationRecipeStatus.PreviewApproved),
                Is.EqualTo(2));
        }

        [Test]
        public void RainAnimationRecipes_ReferenceExistingPrototypeSourceClips()
        {
            GameContentCatalog content = UnityGameContentLoader.LoadPrototype();
            string path = Path.Combine(
                UnityEngine.Application.streamingAssetsPath,
                "FFBEPreview",
                "catalog.json");
            FfbeSpriteCatalog sources = JsonUtility.FromJson<FfbeSpriteCatalog>(
                File.ReadAllText(path));

            Assert.DoesNotThrow(() => FfbeCardAnimationRecipeValidator.Validate(
                content.CardAnimationRecipes,
                sources));
        }

        [Test]
        public void LoadPrototype_ReplacesOnlyTheGeneratedWeaponRewardSlot()
        {
            var generated = new CampaignWeaponReward(
                PrototypeCampaignIds.WeaponRewardSlot,
                WeaponClassIds.OneHandedSword.Value,
                "generated.sunblade",
                "Sunblade",
                CampaignWeaponRarity.Epic);

            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype(generated);

            CampaignNodeDefinition rewardNode = catalog
                .GetRequiredCampaign(PrototypeCampaignIds.FirstRun)
                .GetRequiredNode(PrototypeCampaignIds.FirstRewardNode);
            Assert.That(
                catalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun).ContentVariantId,
                Is.EqualTo("generated.sunblade"));
            Assert.That(rewardNode.CardRewards, Has.Count.EqualTo(2));
            Assert.That(rewardNode.WeaponRewards, Has.Count.EqualTo(1));
            Assert.That(
                rewardNode.WeaponRewards[0].VisualAssetId,
                Is.EqualTo("generated.sunblade"));
            Assert.That(
                rewardNode.WeaponRewards[0].Rarity,
                Is.EqualTo(CampaignWeaponRarity.Epic));
        }

        [Test]
        public void Parse_RejectsUnknownEffectType()
        {
            const string json = "{\"version\":\"prototype-0.7\",\"cards\":[{\"id\":\"card\",\"displayName\":\"Card\",\"playArea\":\"Attack\",\"attackType\":\"Light\",\"effects\":[{\"type\":\"Unknown\",\"amount\":2}]}],\"decks\":[{\"id\":\"deck\",\"entries\":[{\"cardDefinitionId\":\"card\",\"copies\":1}]}],\"encounters\":[],\"campaigns\":[]}";

            Assert.Throws<System.InvalidOperationException>(() =>
                UnityGameContentLoader.Parse(json));
        }

        [Test]
        public void Parse_RejectsUnsupportedContentVersion()
        {
            const string json = "{\"version\":\"prototype-99\",\"cards\":[{\"id\":\"card\",\"displayName\":\"Card\",\"playArea\":\"Attack\",\"attackType\":\"Light\",\"effects\":[{\"type\":\"DirectDamage\",\"amount\":2}]}],\"decks\":[{\"id\":\"deck\",\"entries\":[{\"cardDefinitionId\":\"card\",\"copies\":1}]}],\"encounters\":[],\"campaigns\":[]}";

            Assert.Throws<System.InvalidOperationException>(() =>
                UnityGameContentLoader.Parse(json));
        }

        [Test]
        public void WeaponClassCatalog_LoadsVersionedDefinitionsFromResources()
        {
            WeaponClassCatalog catalog = UnityWeaponClassCatalogLoader.LoadPrototype();

            Assert.That(catalog.Version, Is.EqualTo(1));
            Assert.That(catalog.All, Has.Count.EqualTo(3));
            Assert.That(
                catalog.GetRequired(WeaponClassIds.Greatsword).RigProfile,
                Is.EqualTo(WeaponRigProfile.HeavyBlade));
            Assert.That(
                catalog.GetRequired(WeaponClassIds.Staff)
                    .Supports(CharacterId.Fina),
                Is.True);
            foreach (WeaponClassDefinition builtIn in WeaponClassCatalog.BuiltIn.All)
            {
                WeaponClassDefinition external = catalog.GetRequired(builtIn.Id);
                Assert.That(external.RigProfile, Is.EqualTo(builtIn.RigProfile));
                Assert.That(external.AnimationProfileId, Is.EqualTo(builtIn.AnimationProfileId));
                Assert.That(
                    external.GenerationShapeDescription,
                    Is.EqualTo(builtIn.GenerationShapeDescription));
            }
        }

        [Test]
        public void WeaponClassCatalog_ExternalClassCanReuseAnExistingRig()
        {
            const string json = "{\"formatVersion\":1,\"catalogVersion\":2," +
                "\"classes\":[{\"id\":\"weapon.rapier\",\"displayName\":\"Rapier\"," +
                "\"rigProfile\":\"Blade\",\"animationProfileId\":" +
                "\"animation.sword-one-handed\",\"generationShapeDescription\":" +
                "\"Exactly one complete narrow rapier pointing upward.\"," +
                "\"compatibleCharacterIds\":[\"Swordsman\"]}]}";

            WeaponClassCatalog catalog = UnityWeaponClassCatalogLoader.Parse(json);
            WeaponClassDefinition rapier = catalog.GetRequired(new WeaponClassId("weapon.rapier"));

            Assert.That(catalog.Version, Is.EqualTo(2));
            Assert.That(rapier.RigProfile, Is.EqualTo(WeaponRigProfile.Blade));
            Assert.That(rapier.AnimationProfileId, Is.EqualTo("animation.sword-one-handed"));
        }

        [Test]
        public void WeaponClassCatalog_RejectsUnknownRigProfileAtomically()
        {
            const string json = "{\"formatVersion\":1,\"catalogVersion\":2," +
                "\"classes\":[{\"id\":\"weapon.axe\",\"displayName\":\"Axe\"," +
                "\"rigProfile\":\"Axe\",\"animationProfileId\":\"animation.axe\"," +
                "\"generationShapeDescription\":\"Exactly one axe.\"," +
                "\"compatibleCharacterIds\":[\"Swordsman\"]}]}";

            Assert.Throws<System.InvalidOperationException>(() =>
                UnityWeaponClassCatalogLoader.Parse(json));
        }

        [Test]
        public void WeaponClassCatalog_RejectsUnknownAnimationProfileAtomically()
        {
            const string json = "{\"formatVersion\":1,\"catalogVersion\":2," +
                "\"classes\":[{\"id\":\"weapon.axe\",\"displayName\":\"Axe\"," +
                "\"rigProfile\":\"Blade\",\"animationProfileId\":\"animation.axe\"," +
                "\"generationShapeDescription\":\"Exactly one axe.\"," +
                "\"compatibleCharacterIds\":[\"Swordsman\"]}]}";

            System.InvalidOperationException exception =
                Assert.Throws<System.InvalidOperationException>(() =>
                    UnityWeaponClassCatalogLoader.Parse(json));
            Assert.That(exception.Message, Does.Contain("not installed"));
        }

        [Test]
        public void WeaponClassCatalog_RejectsAnimationProfileForTheWrongRig()
        {
            const string json = "{\"formatVersion\":1,\"catalogVersion\":2," +
                "\"classes\":[{\"id\":\"weapon.odd-staff\",\"displayName\":\"Odd Staff\"," +
                "\"rigProfile\":\"FocusStaff\",\"animationProfileId\":" +
                "\"animation.sword-one-handed\",\"generationShapeDescription\":" +
                "\"Exactly one magic staff.\",\"compatibleCharacterIds\":[\"DarkMage\"]}]}";

            System.InvalidOperationException exception =
                Assert.Throws<System.InvalidOperationException>(() =>
                    UnityWeaponClassCatalogLoader.Parse(json));
            Assert.That(exception.Message, Does.Contain("incompatible rig"));
        }
    }
}
