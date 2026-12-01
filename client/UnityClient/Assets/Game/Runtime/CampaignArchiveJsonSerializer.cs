using System;
using System.Linq;
using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal static class CampaignArchiveJsonSerializer
    {
        public static string Serialize(CampaignArchive archive, bool prettyPrint = false)
        {
            if (archive == null)
            {
                throw new ArgumentNullException(nameof(archive));
            }

            return JsonUtility.ToJson(new ArchiveDto
            {
                formatVersion = archive.FormatVersion,
                run = ToDto(archive.Run),
                generatedBlueprint = archive.GeneratedBlueprint == null
                    ? null
                    : ToDto(archive.GeneratedBlueprint),
                hasActiveMatch = archive.ActiveMatch != null,
                activeMatchJson = archive.ActiveMatch == null
                    ? string.Empty
                    : MatchArchiveJsonSerializer.Serialize(archive.ActiveMatch)
            }, prettyPrint);
        }

        public static CampaignArchive Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Campaign archive JSON cannot be empty.", nameof(json));
            }

            ArchiveDto dto = JsonUtility.FromJson<ArchiveDto>(json);
            if (dto == null || dto.run == null)
            {
                throw new InvalidOperationException("Campaign archive JSON is incomplete.");
            }

            MatchArchive activeMatch = dto.hasActiveMatch
                ? MatchArchiveJsonSerializer.Deserialize(dto.activeMatchJson)
                : null;
            return new CampaignArchive(
                dto.formatVersion,
                FromDto(dto.run),
                activeMatch,
                dto.generatedBlueprint == null ||
                    string.IsNullOrWhiteSpace(dto.generatedBlueprint.id)
                    ? null
                    : FromDto(dto.generatedBlueprint));
        }

        private static CampaignBlueprintDto ToDto(CampaignBlueprint blueprint)
        {
            return new CampaignBlueprintDto
            {
                id = blueprint.Id,
                contentVersion = blueprint.ContentVersion.Value,
                contentVariantId = blueprint.ContentVariantId,
                entryNodeIds = blueprint.EntryNodeIds.ToArray(),
                nodes = blueprint.Nodes.Select(node => new CampaignNodeDto
                {
                    id = node.Id,
                    displayName = node.DisplayName,
                    description = node.Description,
                    kind = node.Kind.ToString(),
                    encounterId = node.EncounterId,
                    nextNodeIds = node.NextNodeIds.ToArray(),
                    rewards = node.Rewards.Select(ToDto).ToArray()
                }).ToArray()
            };
        }

        private static CampaignRewardDto ToDto(CampaignRewardDefinition reward)
        {
            var card = reward as CampaignCardReward;
            var weapon = reward as CampaignWeaponReward;
            return new CampaignRewardDto
            {
                id = reward.Id,
                kind = reward.Kind.ToString(),
                cardDefinitionId = card == null ? null : card.CardDefinitionId,
                weaponClassId = weapon == null ? null : weapon.WeaponClassId,
                visualAssetId = weapon == null ? null : weapon.VisualAssetId,
                displayName = weapon == null ? null : weapon.DisplayName,
                rarity = weapon == null ? null : weapon.Rarity.ToString(),
                buildId = weapon == null ? null : weapon.BuildId
            };
        }

        private static CampaignBlueprint FromDto(CampaignBlueprintDto dto)
        {
            if (dto.nodes == null || dto.entryNodeIds == null)
            {
                throw new InvalidOperationException("Generated campaign blueprint is incomplete.");
            }

            return new CampaignBlueprint(
                dto.id,
                new ContentVersion(dto.contentVersion),
                dto.nodes.Select(FromDto).ToArray(),
                dto.entryNodeIds,
                dto.contentVariantId);
        }

        private static CampaignNodeDefinition FromDto(CampaignNodeDto dto)
        {
            if (dto == null || dto.nextNodeIds == null || dto.rewards == null ||
                !Enum.TryParse(dto.kind, true, out CampaignNodeKind kind) ||
                !Enum.IsDefined(typeof(CampaignNodeKind), kind))
            {
                throw new InvalidOperationException("Generated campaign node is invalid.");
            }

            return new CampaignNodeDefinition(
                dto.id,
                dto.displayName,
                string.IsNullOrWhiteSpace(dto.description) ? dto.displayName : dto.description,
                kind,
                dto.encounterId,
                dto.nextNodeIds,
                dto.rewards.Select(FromDto).ToArray());
        }

        private static CampaignRewardDefinition FromDto(CampaignRewardDto dto)
        {
            if (dto == null ||
                !Enum.TryParse(dto.kind, true, out CampaignRewardKind kind) ||
                !Enum.IsDefined(typeof(CampaignRewardKind), kind))
            {
                throw new InvalidOperationException("Generated campaign reward is invalid.");
            }

            if (kind == CampaignRewardKind.Card)
            {
                return new CampaignCardReward(dto.id, dto.cardDefinitionId);
            }

            if (!Enum.TryParse(dto.rarity, true, out CampaignWeaponRarity rarity) ||
                !Enum.IsDefined(typeof(CampaignWeaponRarity), rarity))
            {
                throw new InvalidOperationException("Generated weapon reward rarity is invalid.");
            }

            return new CampaignWeaponReward(
                dto.id,
                dto.weaponClassId,
                dto.visualAssetId,
                dto.displayName,
                rarity,
                string.IsNullOrWhiteSpace(dto.buildId) ? WeaponBuildIds.Power : dto.buildId);
        }

        private static RunDto ToDto(CampaignRunSnapshot snapshot)
        {
            return new RunDto
            {
                formatVersion = snapshot.FormatVersion,
                runId = snapshot.RunId,
                blueprintId = snapshot.BlueprintId,
                contentVersion = snapshot.ContentVersion.Value,
                contentVariantId = snapshot.ContentVariantId,
                phase = snapshot.Phase.ToString(),
                currentNodeId = snapshot.CurrentNodeId,
                completedNodeIds = snapshot.CompletedNodeIds.ToArray(),
                availableNodeIds = snapshot.AvailableNodeIds.ToArray(),
                deck = snapshot.Deck.Select(card => new CardDto
                {
                    instanceId = card.InstanceId,
                    definitionId = card.DefinitionId
                }).ToArray(),
                weapons = snapshot.Weapons.Select(weapon => new WeaponDto
                {
                    instanceId = weapon.InstanceId,
                    weaponClassId = weapon.WeaponClassId,
                    visualAssetId = weapon.VisualAssetId,
                    displayName = weapon.DisplayName,
                    rarity = weapon.Rarity.ToString(),
                    buildId = weapon.BuildId
                }).ToArray(),
                equippedWeaponInstanceId = snapshot.EquippedWeaponInstanceId
            };
        }

        private static CampaignRunSnapshot FromDto(RunDto dto)
        {
            if (dto.completedNodeIds == null || dto.availableNodeIds == null || dto.deck == null)
            {
                throw new InvalidOperationException("Campaign run snapshot is incomplete.");
            }

            bool isVersionOne = dto.formatVersion == 1;
            bool isVersionTwo = dto.formatVersion == 2;
            bool isVersionThree = dto.formatVersion == 3;
            bool isVersionFour = dto.formatVersion == 4;
            if (!isVersionOne &&
                !isVersionTwo &&
                !isVersionThree &&
                !isVersionFour &&
                dto.formatVersion != CampaignRunSnapshot.CurrentFormatVersion)
            {
                throw new NotSupportedException(
                    "Campaign snapshot format " + dto.formatVersion + " is not supported.");
            }

            CampaignWeaponSnapshot[] weapons;
            string equippedWeaponInstanceId;
            if (isVersionOne)
            {
                WeaponVisualSpec fallback = WeaponVisualCatalog.ForCharacter(CharacterId.Rain);
                equippedWeaponInstanceId = "legacy-starter-weapon";
                weapons = new[]
                {
                    new CampaignWeaponSnapshot(
                        equippedWeaponInstanceId,
                        fallback.WeaponClassId.Value,
                        fallback.Id,
                        fallback.DisplayName,
                        CampaignWeaponRarity.Common)
                };
            }
            else
            {
                if (dto.weapons == null || string.IsNullOrWhiteSpace(dto.equippedWeaponInstanceId))
                {
                    throw new InvalidOperationException(
                        "Campaign weapon inventory is incomplete.");
                }

                weapons = dto.weapons.Select(weapon => weapon == null
                    ? throw new InvalidOperationException(
                        "Campaign weapon inventory contains a null item.")
                    : new CampaignWeaponSnapshot(
                        weapon.instanceId,
                        weapon.weaponClassId,
                        weapon.visualAssetId,
                        weapon.displayName,
                        isVersionTwo
                            ? CampaignWeaponRarity.Common
                            : ParseRarity(weapon.rarity),
                        isVersionTwo || isVersionThree || string.IsNullOrWhiteSpace(weapon.buildId)
                            ? WeaponBuildIds.Power
                            : weapon.buildId)).ToArray();
                equippedWeaponInstanceId = dto.equippedWeaponInstanceId;
            }

            if (!Enum.TryParse(dto.phase, true, out CampaignRunPhase phase) ||
                !Enum.IsDefined(typeof(CampaignRunPhase), phase))
            {
                throw new InvalidOperationException("Unknown campaign phase '" + dto.phase + "'.");
            }

            return new CampaignRunSnapshot(
                CampaignRunSnapshot.CurrentFormatVersion,
                dto.runId,
                dto.blueprintId,
                dto.contentVersion,
                phase,
                string.IsNullOrWhiteSpace(dto.currentNodeId) ? null : dto.currentNodeId,
                dto.completedNodeIds,
                dto.availableNodeIds,
                dto.deck.Select(card => card == null
                    ? throw new InvalidOperationException("Campaign deck contains a null card.")
                    : new CardInstanceSnapshot(card.instanceId, card.definitionId)).ToArray(),
                weapons,
                equippedWeaponInstanceId,
                dto.formatVersion >= 4
                    ? dto.contentVariantId
                    : null);
        }

        private static CampaignWeaponRarity ParseRarity(string value)
        {
            if (!Enum.TryParse(value, true, out CampaignWeaponRarity rarity) ||
                !Enum.IsDefined(typeof(CampaignWeaponRarity), rarity))
            {
                throw new InvalidOperationException(
                    "Unknown campaign weapon rarity '" + value + "'.");
            }

            return rarity;
        }

        [Serializable]
        private sealed class ArchiveDto
        {
            public int formatVersion;
            public RunDto run;
            public CampaignBlueprintDto generatedBlueprint;
            public bool hasActiveMatch;
            public string activeMatchJson;
        }

        [Serializable]
        private sealed class CampaignBlueprintDto
        {
            public string id;
            public string contentVersion;
            public string contentVariantId;
            public string[] entryNodeIds;
            public CampaignNodeDto[] nodes;
        }

        [Serializable]
        private sealed class CampaignNodeDto
        {
            public string id;
            public string displayName;
            public string description;
            public string kind;
            public string encounterId;
            public string[] nextNodeIds;
            public CampaignRewardDto[] rewards;
        }

        [Serializable]
        private sealed class CampaignRewardDto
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

        [Serializable]
        private sealed class RunDto
        {
            public int formatVersion;
            public string runId;
            public string blueprintId;
            public string contentVersion;
            public string contentVariantId;
            public string phase;
            public string currentNodeId;
            public string[] completedNodeIds;
            public string[] availableNodeIds;
            public CardDto[] deck;
            public WeaponDto[] weapons;
            public string equippedWeaponInstanceId;
        }

        [Serializable]
        private sealed class CardDto
        {
            public string instanceId;
            public string definitionId;
        }

        [Serializable]
        private sealed class WeaponDto
        {
            public string instanceId;
            public string weaponClassId;
            public string visualAssetId;
            public string displayName;
            public string rarity;
            public string buildId;
        }
    }
}
