using System;
using System.Linq;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal static class UnityGameContentLoader
    {
        private const string PrototypeResourcePath = "Content/prototype-content";

        public static GameContentCatalog LoadPrototype(
            CampaignWeaponReward weaponRewardOverride = null,
            CampaignBlueprint additionalCampaign = null)
        {
            TextAsset contentAsset = Resources.Load<TextAsset>(PrototypeResourcePath);
            if (contentAsset == null)
            {
                throw new InvalidOperationException(
                    "Prototype content is missing at Resources/" + PrototypeResourcePath + ".json.");
            }

            return Parse(contentAsset.text, weaponRewardOverride, additionalCampaign);
        }

        internal static GameContentCatalog Parse(
            string json,
            CampaignWeaponReward weaponRewardOverride = null,
            CampaignBlueprint additionalCampaign = null)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Content JSON cannot be empty.", nameof(json));
            }

            SerializedGameContent serialized = JsonUtility.FromJson<SerializedGameContent>(json);
            if (serialized == null ||
                serialized.cards == null ||
                serialized.decks == null ||
                serialized.encounters == null ||
                serialized.campaigns == null)
            {
                throw new InvalidOperationException(
                    "Content JSON is missing cards, decks, encounters or campaigns.");
            }

            var contentVersion = new ContentVersion(serialized.version);
            CardDefinition[] cards = serialized.cards.Select(CreateCard).ToArray();
            CardAnimationRecipe[] cardAnimationRecipes = serialized.cards
                .Where(HasCardAnimationRecipe)
                .Select(CreateCardAnimationRecipe)
                .ToArray();
            DeckDefinition[] decks = serialized.decks.Select(CreateDeck).ToArray();
            EncounterDefinition[] encounters = serialized.encounters
                .Select(CreateEncounter)
                .ToArray();
            CampaignBlueprint[] campaigns = serialized.campaigns
                .Select(campaign => CreateCampaign(campaign, contentVersion))
                .ToArray();
            if (weaponRewardOverride != null)
            {
                campaigns = campaigns.Select(campaign =>
                    string.Equals(
                        campaign.Id,
                        PrototypeCampaignIds.FirstRun,
                        StringComparison.Ordinal)
                        ? campaign.ReplaceReward(
                            PrototypeCampaignIds.FirstRewardNode,
                            PrototypeCampaignIds.WeaponRewardSlot,
                            weaponRewardOverride)
                        : campaign).ToArray();
            }
            if (additionalCampaign != null)
            {
                if (!additionalCampaign.ContentVersion.Equals(contentVersion))
                {
                    throw new InvalidOperationException(
                        "The additional campaign uses a different content version.");
                }

                campaigns = campaigns
                    .Where(campaign => !string.Equals(
                        campaign.Id,
                        additionalCampaign.Id,
                        StringComparison.Ordinal))
                    .Concat(new[] { additionalCampaign })
                    .ToArray();
            }
            var catalog = new GameContentCatalog(
                contentVersion,
                cards,
                decks,
                campaigns,
                encounters,
                RuntimeWeaponClassCatalog.Current,
                new CardAnimationRecipeCatalog(cardAnimationRecipes));
            if (!catalog.Version.Equals(PrototypeGameContent.Version))
            {
                throw new InvalidOperationException(
                    "Unsupported prototype content version '" + catalog.Version.Value + "'.");
            }

            return catalog;
        }

        private static CardDefinition CreateCard(SerializedCard serialized)
        {
            if (serialized == null || serialized.effects == null)
            {
                throw new InvalidOperationException("A serialized card is missing its effect list.");
            }

            if (!Enum.TryParse(serialized.playArea, true, out CardPlayArea playArea) ||
                !Enum.IsDefined(typeof(CardPlayArea), playArea))
            {
                throw new InvalidOperationException(
                    "Card '" + serialized.id + "' has unknown play area '" + serialized.playArea + "'.");
            }

            CardEffectDefinition[] effects = serialized.effects.Select(CreateEffect).ToArray();
            CardTag[] tags = (serialized.tags ?? Array.Empty<string>())
                .Select(tag => new CardTag(tag))
                .ToArray();
            if (playArea == CardPlayArea.Attack)
            {
                if (!Enum.TryParse(serialized.attackType, true, out AttackType attackType) ||
                    !Enum.IsDefined(typeof(AttackType), attackType))
                {
                    throw new InvalidOperationException(
                        "Card '" + serialized.id + "' has unknown attack type '" +
                        serialized.attackType + "'.");
                }

                return new CardDefinition(
                    serialized.id,
                    serialized.displayName,
                    attackType,
                    effects,
                    tags);
            }

            if (!Enum.TryParse(serialized.defenseType, true, out DefenseType defenseType) ||
                !Enum.IsDefined(typeof(DefenseType), defenseType))
            {
                throw new InvalidOperationException(
                    "Card '" + serialized.id + "' has unknown defense type '" +
                    serialized.defenseType + "'.");
            }

            return CardDefinition.Defense(
                serialized.id,
                serialized.displayName,
                defenseType,
                effects);
        }

        private static CardEffectDefinition CreateEffect(SerializedCardEffect serialized)
        {
            if (serialized == null ||
                !Enum.TryParse(serialized.type, true, out CardEffectType effectType) ||
                !Enum.IsDefined(typeof(CardEffectType), effectType))
            {
                throw new InvalidOperationException(
                    "A serialized card contains unknown effect type '" + serialized?.type + "'.");
            }

            switch (effectType)
            {
                case CardEffectType.DirectDamage:
                    return CardEffectDefinition.DirectDamage(serialized.amount);
                case CardEffectType.BonusDamage:
                    return CardEffectDefinition.BonusDamage(serialized.amount);
                case CardEffectType.LifeSteal:
                    return CardEffectDefinition.LifeSteal(serialized.amount);
                case CardEffectType.Healing:
                    return CardEffectDefinition.Healing(serialized.amount);
                case CardEffectType.Shield:
                    if (serialized.amount != 1)
                    {
                        throw new InvalidOperationException("A shield effect amount must be exactly one.");
                    }

                    return CardEffectDefinition.Shield();
                default:
                    throw new InvalidOperationException("Unsupported card effect type '" + effectType + "'.");
            }
        }

        private static CardAnimationRecipe CreateCardAnimationRecipe(SerializedCard serialized)
        {
            SerializedCardAnimationRecipe recipe = serialized.animationRecipe;
            if (recipe.clips == null)
            {
                throw new InvalidOperationException(
                    "Card '" + serialized.id + "' has an incomplete animation recipe.");
            }

            if (!CharacterIdCodec.TryParse(recipe.characterId, out CharacterId characterId))
            {
                throw new InvalidOperationException(
                    "Card '" + serialized.id + "' has unknown animation character '" +
                    recipe.characterId + "'.");
            }

            if (!Enum.TryParse(
                    recipe.status,
                    true,
                    out CardAnimationRecipeStatus status) ||
                !Enum.IsDefined(typeof(CardAnimationRecipeStatus), status))
            {
                throw new InvalidOperationException(
                    "Card '" + serialized.id + "' has unknown animation recipe status '" +
                    recipe.status + "'.");
            }

            return new CardAnimationRecipe(
                serialized.id,
                characterId,
                status,
                recipe.clips.Select(clip => new CardAnimationClipReference(
                    clip.sourceUnitId,
                    clip.sourceFormName,
                    clip.animationKey)),
                recipe.contactTimes,
                recipe.contactSpacing > 0f ? recipe.contactSpacing : (float?)null);
        }

        private static bool HasCardAnimationRecipe(SerializedCard serialized)
        {
            SerializedCardAnimationRecipe recipe = serialized.animationRecipe;
            return recipe != null &&
                (!string.IsNullOrWhiteSpace(recipe.characterId) ||
                    !string.IsNullOrWhiteSpace(recipe.status) ||
                    recipe.clips != null);
        }

        private static DeckDefinition CreateDeck(SerializedDeck serialized)
        {
            if (serialized == null || serialized.entries == null)
            {
                throw new InvalidOperationException("A serialized deck is missing its entries.");
            }

            return new DeckDefinition(
                serialized.id,
                serialized.entries
                    .Select(entry => new DeckCardEntry(entry.cardDefinitionId, entry.copies))
                    .ToArray());
        }

        private static EncounterDefinition CreateEncounter(SerializedEncounter serialized)
        {
            if (serialized == null || serialized.phases == null)
            {
                throw new InvalidOperationException("A serialized encounter is incomplete.");
            }

            if (!CharacterIdCodec.TryParse(
                serialized.enemyCharacterId,
                out CharacterId enemyCharacterId))
            {
                throw new InvalidOperationException(
                    "Encounter '" + serialized.id + "' has unknown enemy class '" +
                    serialized.enemyCharacterId + "'.");
            }

            return new EncounterDefinition(
                serialized.id,
                serialized.displayName,
                enemyCharacterId,
                serialized.enemyDeckId,
                serialized.phases.Select(CreateEncounterPhase).ToArray());
        }

        private static EncounterPhaseDefinition CreateEncounterPhase(
            SerializedEncounterPhase serialized)
        {
            if (serialized == null ||
                !Enum.TryParse(serialized.planStyle, true, out EnemyPlanStyle planStyle) ||
                !Enum.IsDefined(typeof(EnemyPlanStyle), planStyle))
            {
                throw new InvalidOperationException(
                    "An encounter phase has unknown plan style '" + serialized?.planStyle + "'.");
            }

            return new EncounterPhaseDefinition(
                serialized.id,
                serialized.displayName,
                serialized.activatesAtOrBelowHealth,
                planStyle);
        }

        private static CampaignBlueprint CreateCampaign(
            SerializedCampaign serialized,
            ContentVersion contentVersion)
        {
            if (serialized == null || serialized.nodes == null || serialized.entryNodeIds == null)
            {
                throw new InvalidOperationException("A serialized campaign is incomplete.");
            }

            return new CampaignBlueprint(
                serialized.id,
                contentVersion,
                serialized.nodes.Select(CreateCampaignNode).ToArray(),
                serialized.entryNodeIds);
        }

        private static CampaignNodeDefinition CreateCampaignNode(SerializedCampaignNode serialized)
        {
            if (serialized == null || serialized.nextNodeIds == null || serialized.rewards == null)
            {
                throw new InvalidOperationException("A serialized campaign node is incomplete.");
            }

            if (!Enum.TryParse(serialized.kind, true, out CampaignNodeKind kind) ||
                !Enum.IsDefined(typeof(CampaignNodeKind), kind))
            {
                throw new InvalidOperationException(
                    "Campaign node '" + serialized.id + "' has unknown kind '" + serialized.kind + "'.");
            }

            return new CampaignNodeDefinition(
                serialized.id,
                serialized.displayName,
                string.IsNullOrWhiteSpace(serialized.description)
                    ? serialized.displayName
                    : serialized.description,
                kind,
                string.IsNullOrWhiteSpace(serialized.encounterId) ? null : serialized.encounterId,
                serialized.nextNodeIds,
                serialized.rewards.Select(CreateCampaignReward).ToArray());
        }

        private static CampaignRewardDefinition CreateCampaignReward(
            SerializedCampaignReward serialized)
        {
            if (serialized == null ||
                !Enum.TryParse(serialized.kind, true, out CampaignRewardKind kind) ||
                !Enum.IsDefined(typeof(CampaignRewardKind), kind))
            {
                throw new InvalidOperationException(
                    "A campaign reward has unknown kind '" + serialized?.kind + "'.");
            }

            switch (kind)
            {
                case CampaignRewardKind.Card:
                    return new CampaignCardReward(serialized.id, serialized.cardDefinitionId);
                case CampaignRewardKind.Weapon:
                    if (!Enum.TryParse(
                            serialized.rarity,
                            true,
                            out CampaignWeaponRarity rarity) ||
                        !Enum.IsDefined(typeof(CampaignWeaponRarity), rarity))
                    {
                        throw new InvalidOperationException(
                            "Campaign weapon reward '" + serialized.id +
                            "' has unknown rarity '" + serialized.rarity + "'.");
                    }

                    return new CampaignWeaponReward(
                        serialized.id,
                        serialized.weaponClassId,
                        serialized.visualAssetId,
                        serialized.displayName,
                        rarity,
                        string.IsNullOrWhiteSpace(serialized.buildId)
                            ? WeaponBuildIds.Power
                            : serialized.buildId);
                default:
                    throw new InvalidOperationException(
                        "Unsupported campaign reward kind '" + kind + "'.");
            }
        }

        [Serializable]
        private sealed class SerializedGameContent
        {
            public string version;
            public SerializedCard[] cards;
            public SerializedDeck[] decks;
            public SerializedEncounter[] encounters;
            public SerializedCampaign[] campaigns;
        }

        [Serializable]
        private sealed class SerializedCard
        {
            public string id;
            public string displayName;
            public string playArea;
            public string attackType;
            public string defenseType;
            public string[] tags;
            public SerializedCardEffect[] effects;
            public SerializedCardAnimationRecipe animationRecipe;
        }

        [Serializable]
        private sealed class SerializedCardAnimationRecipe
        {
            public string characterId;
            public string status;
            public SerializedCardAnimationClip[] clips;
            public float[] contactTimes;
            public float contactSpacing;
        }

        [Serializable]
        private sealed class SerializedCardAnimationClip
        {
            public string sourceUnitId;
            public string sourceFormName;
            public string animationKey;
        }

        [Serializable]
        private sealed class SerializedCardEffect
        {
            public string type;
            public int amount;
        }

        [Serializable]
        private sealed class SerializedDeck
        {
            public string id;
            public SerializedDeckEntry[] entries;
        }

        [Serializable]
        private sealed class SerializedDeckEntry
        {
            public string cardDefinitionId;
            public int copies;
        }

        [Serializable]
        private sealed class SerializedEncounter
        {
            public string id;
            public string displayName;
            public string enemyCharacterId;
            public string enemyDeckId;
            public SerializedEncounterPhase[] phases;
        }

        [Serializable]
        private sealed class SerializedEncounterPhase
        {
            public string id;
            public string displayName;
            public int activatesAtOrBelowHealth;
            public string planStyle;
        }

        [Serializable]
        private sealed class SerializedCampaign
        {
            public string id;
            public string[] entryNodeIds;
            public SerializedCampaignNode[] nodes;
        }

        [Serializable]
        private sealed class SerializedCampaignNode
        {
            public string id;
            public string displayName;
            public string description;
            public string kind;
            public string encounterId;
            public string[] nextNodeIds;
            public SerializedCampaignReward[] rewards;
        }

        [Serializable]
        private sealed class SerializedCampaignReward
        {
            public string id;
            public string kind;
            public string cardDefinitionId;
            public string weaponClassId;
            public string visualAssetId;
            public string displayName;
            public string rarity;
            public string buildId;
        }
    }

    internal static class RuntimeCardAnimationRecipeCatalog
    {
        public static CardAnimationRecipeCatalog Current { get; } =
            UnityGameContentLoader.LoadPrototype().CardAnimationRecipes;
    }
}
