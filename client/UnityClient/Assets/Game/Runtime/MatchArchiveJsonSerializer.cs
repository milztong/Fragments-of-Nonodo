using System;
using System.Linq;
using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal static class MatchArchiveJsonSerializer
    {
        public static string Serialize(MatchArchive archive, bool prettyPrint = false)
        {
            if (archive == null)
            {
                throw new ArgumentNullException(nameof(archive));
            }

            return JsonUtility.ToJson(ToDto(archive), prettyPrint);
        }

        public static MatchArchive Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Match archive JSON cannot be empty.", nameof(json));
            }

            ArchiveDto dto = JsonUtility.FromJson<ArchiveDto>(json);
            if (dto == null || dto.match == null || dto.replay == null)
            {
                throw new InvalidOperationException("Match archive JSON is incomplete.");
            }

            return new MatchArchive(
                dto.formatVersion,
                dto.matchId,
                FromDto(dto.match),
                dto.replay.Select(FromDto).ToArray());
        }

        private static ArchiveDto ToDto(MatchArchive archive)
        {
            return new ArchiveDto
            {
                formatVersion = archive.FormatVersion,
                matchId = archive.MatchId,
                match = ToDto(archive.Match),
                replay = archive.Replay.Select(ToDto).ToArray()
            };
        }

        private static MatchDto ToDto(MatchSnapshot snapshot)
        {
            return new MatchDto
            {
                formatVersion = snapshot.FormatVersion,
                contentVersion = snapshot.ContentVersion.Value,
                roundNumber = snapshot.RoundNumber,
                phase = snapshot.Phase.ToString(),
                activeAttacker = snapshot.ActiveAttacker.ToString(),
                roundStartingAttacker = snapshot.RoundStartingAttacker.ToString(),
                playerOne = ToDto(snapshot.PlayerOne),
                playerTwo = ToDto(snapshot.PlayerTwo)
            };
        }

        private static PlayerDto ToDto(PlayerStateSnapshot snapshot)
        {
            return new PlayerDto
            {
                id = snapshot.Id.ToString(),
                characterId = snapshot.CharacterId.ToString(),
                health = snapshot.Health,
                attackCursor = snapshot.AttackCursor,
                defenseCursor = snapshot.DefenseCursor,
                cards = ToDto(snapshot.Cards),
                hasPlan = snapshot.Plan != null,
                plan = snapshot.Plan == null ? null : ToDto(snapshot.Plan),
                weapon = ToDto(snapshot.EquippedWeapon),
                successfulWeaponHits = snapshot.SuccessfulWeaponHits,
                statuses = snapshot.StatusEffects.Select(status => new StatusDto
                {
                    type = status.Type.ToString(),
                    stacks = status.Stacks
                }).ToArray()
            };
        }

        private static WeaponProfileDto ToDto(WeaponCombatProfile profile)
        {
            return new WeaponProfileDto
            {
                weaponInstanceId = profile.WeaponInstanceId,
                displayName = profile.DisplayName,
                effects = profile.Effects.Select(effect => new WeaponEffectDto
                {
                    id = effect.Id,
                    type = effect.Type.ToString(),
                    trigger = effect.Trigger.ToString(),
                    amount = effect.Amount,
                    activationInterval = effect.ActivationInterval
                }).ToArray(),
                cardSynergies = profile.CardSynergies.Select(synergy => new WeaponSynergyDto
                {
                    id = synergy.Id,
                    requiredCardTag = synergy.RequiredCardTag.Value,
                    targetEffectId = synergy.TargetEffectId,
                    bonusAmount = synergy.BonusAmount
                }).ToArray()
            };
        }

        private static DeckDto ToDto(PlayerDeckSnapshot snapshot)
        {
            return new DeckDto
            {
                drawPile = snapshot.DrawPile.Select(ToDto).ToArray(),
                hand = snapshot.Hand.Select(ToDto).ToArray(),
                discardPile = snapshot.DiscardPile.Select(ToDto).ToArray(),
                shuffleState = snapshot.ShuffleState
            };
        }

        private static CardDto ToDto(CardInstanceSnapshot snapshot)
        {
            return new CardDto
            {
                instanceId = snapshot.InstanceId,
                definitionId = snapshot.DefinitionId
            };
        }

        private static PlanDto ToDto(PlayerPlanSnapshot snapshot)
        {
            return new PlanDto
            {
                attacks = snapshot.Attacks.Select(ToDto).ToArray(),
                defenses = snapshot.Defenses.Select(ToDto).ToArray()
            };
        }

        private static PlannedAttackDto ToDto(AttackMoveSnapshot snapshot)
        {
            return new PlannedAttackDto
            {
                source = snapshot.Source.ToString(),
                attackType = snapshot.AttackType.ToString(),
                cardInstanceId = snapshot.CardInstanceId
            };
        }

        private static PlannedDefenseDto ToDto(DefenseMoveSnapshot snapshot)
        {
            return new PlannedDefenseDto
            {
                source = snapshot.Source.ToString(),
                defenseType = snapshot.DefenseType.ToString(),
                cardInstanceId = snapshot.CardInstanceId
            };
        }

        private static RecordedStepDto ToDto(RecordedResolutionStep recorded)
        {
            return new RecordedStepDto
            {
                roundNumber = recorded.RoundNumber,
                events = recorded.Step.Events.Select(ToDto).ToArray()
            };
        }

        private static EventDto ToDto(CombatEventSnapshot snapshot)
        {
            var dto = new EventDto();
            switch (snapshot)
            {
                case AttackRevealedSnapshot value:
                    dto.type = nameof(AttackRevealed);
                    dto.playerId = value.PlayerId.ToString();
                    dto.position = value.Position;
                    dto.attack = ToDto(value.Attack);
                    break;
                case DefenseRevealedSnapshot value:
                    dto.type = nameof(DefenseRevealed);
                    dto.playerId = value.PlayerId.ToString();
                    dto.position = value.Position;
                    dto.defense = ToDto(value.Defense);
                    break;
                case AttackCounteredSnapshot value:
                    dto.type = nameof(AttackCountered);
                    dto.attackerId = value.AttackerId.ToString();
                    dto.defenderId = value.DefenderId.ToString();
                    break;
                case AttackBlockedSnapshot value:
                    dto.type = nameof(AttackBlocked);
                    dto.attackerId = value.AttackerId.ToString();
                    dto.defenderId = value.DefenderId.ToString();
                    dto.cardInstanceId = value.CardInstanceId;
                    break;
                case DamageDealtSnapshot value:
                    dto.type = nameof(DamageDealt);
                    dto.sourceId = value.SourceId.ToString();
                    dto.targetId = value.TargetId.ToString();
                    dto.amount = value.Amount;
                    dto.remainingHealth = value.RemainingHealth;
                    break;
                case HealthRestoredSnapshot value:
                    dto.type = nameof(HealthRestored);
                    dto.sourceId = value.SourceId.ToString();
                    dto.targetId = value.TargetId.ToString();
                    dto.amount = value.Amount;
                    dto.remainingHealth = value.RemainingHealth;
                    break;
                case CardEffectAppliedSnapshot value:
                    dto.type = nameof(CardEffectApplied);
                    dto.sourceId = value.SourceId.ToString();
                    dto.targetId = value.TargetId.ToString();
                    dto.cardInstanceId = value.CardInstanceId;
                    dto.effectType = value.EffectType.ToString();
                    dto.amount = value.Amount;
                    break;
                case WeaponEffectAppliedSnapshot value:
                    dto.type = nameof(WeaponEffectApplied);
                    dto.sourceId = value.SourceId.ToString();
                    dto.targetId = value.TargetId.ToString();
                    dto.weaponInstanceId = value.WeaponInstanceId;
                    dto.weaponDisplayName = value.WeaponDisplayName;
                    dto.weaponEffectId = value.EffectId;
                    dto.weaponEffectType = value.EffectType.ToString();
                    dto.amount = value.Amount;
                    break;
                case StatusEffectAppliedSnapshot value:
                    dto.type = nameof(StatusEffectApplied);
                    dto.sourceId = value.SourceId.ToString();
                    dto.targetId = value.TargetId.ToString();
                    dto.statusType = value.StatusType.ToString();
                    dto.addedStacks = value.AddedStacks;
                    dto.totalStacks = value.TotalStacks;
                    break;
                case StatusEffectTriggeredSnapshot value:
                    dto.type = nameof(StatusEffectTriggered);
                    dto.sourceId = value.SourceId.ToString();
                    dto.targetId = value.TargetId.ToString();
                    dto.statusType = value.StatusType.ToString();
                    dto.amount = value.Damage;
                    dto.remainingHealth = value.RemainingHealth;
                    dto.remainingStacks = value.RemainingStacks;
                    break;
                case InitiativeChangedSnapshot value:
                    dto.type = nameof(InitiativeChanged);
                    dto.previousAttackerId = value.PreviousAttackerId.ToString();
                    dto.newAttackerId = value.NewAttackerId.ToString();
                    break;
                case CardDiscardedSnapshot value:
                    dto.type = nameof(CardDiscarded);
                    dto.playerId = value.PlayerId.ToString();
                    dto.cardInstanceId = value.CardInstanceId;
                    break;
                case RoundEndedSnapshot value:
                    dto.type = nameof(RoundEnded);
                    dto.roundEndReason = value.Reason.ToString();
                    break;
                case MatchEndedSnapshot value:
                    dto.type = nameof(MatchEnded);
                    dto.winnerId = value.WinnerId.HasValue
                        ? value.WinnerId.Value.ToString()
                        : string.Empty;
                    break;
                default:
                    throw new NotSupportedException(
                        "Unsupported replay event snapshot '" + snapshot.GetType().Name + "'.");
            }

            return dto;
        }

        private static RecordedAttackDto ToDto(RecordedAttack attack)
        {
            return new RecordedAttackDto
            {
                attackType = attack.Type.ToString(),
                effects = attack.Effects.Select(effect => new EffectDto
                {
                    type = effect.Type.ToString(),
                    amount = effect.Amount
                }).ToArray(),
                source = attack.Source.ToString(),
                displayName = attack.DisplayName,
                cardInstanceId = attack.CardInstanceId,
                cardDefinitionId = attack.CardDefinitionId
            };
        }

        private static RecordedDefenseDto ToDto(RecordedDefense defense)
        {
            return new RecordedDefenseDto
            {
                defenseType = defense.Type.ToString(),
                effects = defense.Effects.Select(effect => new EffectDto
                {
                    type = effect.Type.ToString(),
                    amount = effect.Amount
                }).ToArray(),
                source = defense.Source.ToString(),
                displayName = defense.DisplayName,
                cardInstanceId = defense.CardInstanceId,
                cardDefinitionId = defense.CardDefinitionId
            };
        }

        private static MatchSnapshot FromDto(MatchDto dto)
        {
            if (dto.playerOne == null || dto.playerTwo == null)
            {
                throw new InvalidOperationException("Match archive is missing a player.");
            }

            bool legacyWithoutWeapons = dto.formatVersion == 5;
            bool legacyWithoutBuildState = dto.formatVersion == 5 || dto.formatVersion == 6;
            if (!legacyWithoutBuildState && dto.formatVersion != MatchSnapshot.CurrentFormatVersion)
            {
                throw new NotSupportedException(
                    "Match snapshot format " + dto.formatVersion + " is not supported.");
            }

            return new MatchSnapshot(
                MatchSnapshot.CurrentFormatVersion,
                dto.contentVersion,
                dto.roundNumber,
                ParseEnum<MatchPhase>(dto.phase, "match phase"),
                ParseEnum<PlayerId>(dto.activeAttacker, "active attacker"),
                ParseEnum<PlayerId>(dto.roundStartingAttacker, "round starting attacker"),
                FromDto(dto.playerOne, legacyWithoutWeapons, legacyWithoutBuildState),
                FromDto(dto.playerTwo, legacyWithoutWeapons, legacyWithoutBuildState));
        }

        private static PlayerStateSnapshot FromDto(
            PlayerDto dto,
            bool legacyWithoutWeapons,
            bool legacyWithoutBuildState)
        {
            if (dto == null || dto.cards == null)
            {
                throw new InvalidOperationException("Player snapshot is incomplete.");
            }

            CharacterId characterId = CharacterIdCodec.ParseRequired(
                dto.characterId,
                "character id");
            return new PlayerStateSnapshot(
                ParseEnum<PlayerId>(dto.id, "player id"),
                characterId,
                dto.health,
                dto.attackCursor,
                dto.defenseCursor,
                FromDto(dto.cards),
                HasSerializedPlan(dto) ? FromDto(dto.plan) : null,
                legacyWithoutWeapons || dto.weapon == null
                    ? WeaponCombatProfile.Neutral
                    : FromDto(dto.weapon),
                legacyWithoutBuildState ? 0 : dto.successfulWeaponHits,
                legacyWithoutBuildState || dto.statuses == null
                    ? Array.Empty<StatusEffectSnapshot>()
                    : dto.statuses.Select(status => status == null
                        ? throw new InvalidOperationException(
                            "Player status collection contains a null item.")
                        : new StatusEffectSnapshot(
                            ParseEnum<StatusEffectType>(status.type, "status type"),
                            status.stacks)).ToArray());
        }

        private static WeaponCombatProfile FromDto(WeaponProfileDto dto)
        {
            if (dto.effects == null)
            {
                throw new InvalidOperationException("Weapon combat profile is incomplete.");
            }

            WeaponEffectDefinition[] effects = dto.effects.Select(effect => effect == null
                ? throw new InvalidOperationException(
                    "Weapon combat profile contains a null effect.")
                : new WeaponEffectDefinition(
                    effect.id,
                    ParseEnum<WeaponEffectType>(effect.type, "weapon effect type"),
                    ParseEnum<WeaponEffectTrigger>(effect.trigger, "weapon effect trigger"),
                    effect.amount,
                    effect.activationInterval <= 0 ? 1 : effect.activationInterval)).ToArray();
            WeaponCardSynergyDefinition[] synergies = (dto.cardSynergies ??
                Array.Empty<WeaponSynergyDto>()).Select(synergy => synergy == null
                    ? throw new InvalidOperationException(
                        "Weapon combat profile contains a null card synergy.")
                    : new WeaponCardSynergyDefinition(
                        synergy.id,
                        new CardTag(synergy.requiredCardTag),
                        synergy.targetEffectId,
                        synergy.bonusAmount)).ToArray();

            return new WeaponCombatProfile(
                dto.weaponInstanceId,
                dto.displayName,
                effects,
                synergies);
        }

        private static bool HasSerializedPlan(PlayerDto dto)
        {
            return dto.hasPlan ||
                (dto.plan != null &&
                    dto.plan.attacks != null &&
                    dto.plan.attacks.Length > 0);
        }

        private static PlayerDeckSnapshot FromDto(DeckDto dto)
        {
            if (dto.drawPile == null || dto.hand == null || dto.discardPile == null)
            {
                throw new InvalidOperationException("Deck snapshot is incomplete.");
            }

            return new PlayerDeckSnapshot(
                dto.drawPile.Select(FromDto).ToArray(),
                dto.hand.Select(FromDto).ToArray(),
                dto.discardPile.Select(FromDto).ToArray(),
                dto.shuffleState);
        }

        private static CardInstanceSnapshot FromDto(CardDto dto)
        {
            if (dto == null)
            {
                throw new InvalidOperationException("Card snapshot cannot be null.");
            }

            return new CardInstanceSnapshot(dto.instanceId, dto.definitionId);
        }

        private static PlayerPlanSnapshot FromDto(PlanDto dto)
        {
            if (dto == null || dto.attacks == null || dto.defenses == null)
            {
                throw new InvalidOperationException("Plan snapshot is incomplete.");
            }

            return new PlayerPlanSnapshot(
                dto.attacks.Select(FromDto).ToArray(),
                dto.defenses.Select(FromDto).ToArray());
        }

        private static AttackMoveSnapshot FromDto(PlannedAttackDto dto)
        {
            if (dto == null)
            {
                throw new InvalidOperationException("Planned attack cannot be null.");
            }

            return new AttackMoveSnapshot(
                ParseEnum<ActionSource>(dto.source, "action source"),
                ParseEnum<AttackType>(dto.attackType, "attack type"),
                EmptyToNull(dto.cardInstanceId));
        }

        private static DefenseMoveSnapshot FromDto(PlannedDefenseDto dto)
        {
            if (dto == null)
            {
                throw new InvalidOperationException("Planned defense cannot be null.");
            }

            return new DefenseMoveSnapshot(
                ParseEnum<ActionSource>(dto.source, "action source"),
                ParseEnum<DefenseType>(dto.defenseType, "defense type"),
                EmptyToNull(dto.cardInstanceId));
        }

        private static RecordedResolutionStep FromDto(RecordedStepDto dto)
        {
            if (dto == null || dto.events == null)
            {
                throw new InvalidOperationException("Recorded resolution step is incomplete.");
            }

            return new RecordedResolutionStep(
                dto.roundNumber,
                new ResolutionStepSnapshot(dto.events.Select(FromDto).ToArray()));
        }

        private static CombatEventSnapshot FromDto(EventDto dto)
        {
            if (dto == null)
            {
                throw new InvalidOperationException("Replay event cannot be null.");
            }

            switch (dto.type)
            {
                case nameof(AttackRevealed):
                    return new AttackRevealedSnapshot(
                        ParseEnum<PlayerId>(dto.playerId, "player id"),
                        dto.position,
                        FromDto(dto.attack));
                case nameof(DefenseRevealed):
                    return new DefenseRevealedSnapshot(
                        ParseEnum<PlayerId>(dto.playerId, "player id"),
                        dto.position,
                        FromDto(dto.defense));
                case nameof(AttackCountered):
                    return new AttackCounteredSnapshot(
                        ParseEnum<PlayerId>(dto.attackerId, "attacker id"),
                        ParseEnum<PlayerId>(dto.defenderId, "defender id"));
                case nameof(AttackBlocked):
                    return new AttackBlockedSnapshot(
                        ParseEnum<PlayerId>(dto.attackerId, "attacker id"),
                        ParseEnum<PlayerId>(dto.defenderId, "defender id"),
                        dto.cardInstanceId);
                case nameof(DamageDealt):
                    return new DamageDealtSnapshot(
                        ParseEnum<PlayerId>(dto.sourceId, "source id"),
                        ParseEnum<PlayerId>(dto.targetId, "target id"),
                        dto.amount,
                        dto.remainingHealth);
                case nameof(HealthRestored):
                    return new HealthRestoredSnapshot(
                        ParseEnum<PlayerId>(dto.sourceId, "source id"),
                        ParseEnum<PlayerId>(dto.targetId, "target id"),
                        dto.amount,
                        dto.remainingHealth);
                case nameof(CardEffectApplied):
                    return new CardEffectAppliedSnapshot(
                        ParseEnum<PlayerId>(dto.sourceId, "source id"),
                        ParseEnum<PlayerId>(dto.targetId, "target id"),
                        dto.cardInstanceId,
                        ParseEnum<CardEffectType>(dto.effectType, "effect type"),
                        dto.amount);
                case nameof(WeaponEffectApplied):
                    return new WeaponEffectAppliedSnapshot(
                        ParseEnum<PlayerId>(dto.sourceId, "source id"),
                        ParseEnum<PlayerId>(dto.targetId, "target id"),
                        dto.weaponInstanceId,
                        dto.weaponDisplayName,
                        dto.weaponEffectId,
                        ParseEnum<WeaponEffectType>(
                            dto.weaponEffectType,
                            "weapon effect type"),
                        dto.amount);
                case nameof(StatusEffectApplied):
                    return new StatusEffectAppliedSnapshot(
                        ParseEnum<PlayerId>(dto.sourceId, "source id"),
                        ParseEnum<PlayerId>(dto.targetId, "target id"),
                        ParseEnum<StatusEffectType>(dto.statusType, "status type"),
                        dto.addedStacks,
                        dto.totalStacks);
                case nameof(StatusEffectTriggered):
                    return new StatusEffectTriggeredSnapshot(
                        ParseEnum<PlayerId>(dto.sourceId, "source id"),
                        ParseEnum<PlayerId>(dto.targetId, "target id"),
                        ParseEnum<StatusEffectType>(dto.statusType, "status type"),
                        dto.amount,
                        dto.remainingHealth,
                        dto.remainingStacks);
                case nameof(InitiativeChanged):
                    return new InitiativeChangedSnapshot(
                        ParseEnum<PlayerId>(dto.previousAttackerId, "previous attacker id"),
                        ParseEnum<PlayerId>(dto.newAttackerId, "new attacker id"));
                case nameof(CardDiscarded):
                    return new CardDiscardedSnapshot(
                        ParseEnum<PlayerId>(dto.playerId, "player id"),
                        dto.cardInstanceId);
                case nameof(RoundEnded):
                    return new RoundEndedSnapshot(
                        ParseEnum<RoundEndReason>(dto.roundEndReason, "round end reason"));
                case nameof(MatchEnded):
                    return string.IsNullOrEmpty(dto.winnerId)
                        ? MatchEndedSnapshot.Draw()
                        : new MatchEndedSnapshot(
                            ParseEnum<PlayerId>(dto.winnerId, "winner id"));
                default:
                    throw new NotSupportedException(
                        "Replay event type '" + dto.type + "' is not supported.");
            }
        }

        private static RecordedAttack FromDto(RecordedAttackDto dto)
        {
            if (dto == null || dto.effects == null)
            {
                throw new InvalidOperationException("Recorded attack is incomplete.");
            }

            return new RecordedAttack(
                ParseEnum<AttackType>(dto.attackType, "attack type"),
                dto.effects.Select(effect => new CardEffectSnapshot(
                    ParseEnum<CardEffectType>(effect.type, "effect type"),
                    effect.amount)).ToArray(),
                ParseEnum<ActionSource>(dto.source, "action source"),
                dto.displayName,
                EmptyToNull(dto.cardInstanceId),
                EmptyToNull(dto.cardDefinitionId));
        }

        private static RecordedDefense FromDto(RecordedDefenseDto dto)
        {
            if (dto == null || dto.effects == null)
            {
                throw new InvalidOperationException("Recorded defense is incomplete.");
            }

            return new RecordedDefense(
                ParseEnum<DefenseType>(dto.defenseType, "defense type"),
                dto.effects.Select(effect => new CardEffectSnapshot(
                    ParseEnum<CardEffectType>(effect.type, "effect type"),
                    effect.amount)).ToArray(),
                ParseEnum<ActionSource>(dto.source, "action source"),
                dto.displayName,
                EmptyToNull(dto.cardInstanceId),
                EmptyToNull(dto.cardDefinitionId));
        }

        private static string EmptyToNull(string value)
        {
            return string.IsNullOrEmpty(value) ? null : value;
        }

        private static T ParseEnum<T>(string value, string fieldName) where T : struct, Enum
        {
            if (!Enum.TryParse(value, true, out T parsed) || !Enum.IsDefined(typeof(T), parsed))
            {
                throw new InvalidOperationException(
                    "Unknown " + fieldName + " value '" + value + "'.");
            }

            return parsed;
        }

        [Serializable]
        private sealed class ArchiveDto
        {
            public int formatVersion;
            public string matchId;
            public MatchDto match;
            public RecordedStepDto[] replay;
        }

        [Serializable]
        private sealed class MatchDto
        {
            public int formatVersion;
            public string contentVersion;
            public int roundNumber;
            public string phase;
            public string activeAttacker;
            public string roundStartingAttacker;
            public PlayerDto playerOne;
            public PlayerDto playerTwo;
        }

        [Serializable]
        private sealed class PlayerDto
        {
            public string id;
            public string characterId;
            public int health;
            public int attackCursor;
            public int defenseCursor;
            public DeckDto cards;
            public bool hasPlan;
            public PlanDto plan;
            public WeaponProfileDto weapon;
            public int successfulWeaponHits;
            public StatusDto[] statuses;
        }

        [Serializable]
        private sealed class StatusDto
        {
            public string type;
            public int stacks;
        }

        [Serializable]
        private sealed class WeaponProfileDto
        {
            public string weaponInstanceId;
            public string displayName;
            public WeaponEffectDto[] effects;
            public WeaponSynergyDto[] cardSynergies;
        }

        [Serializable]
        private sealed class WeaponEffectDto
        {
            public string id;
            public string type;
            public string trigger;
            public int amount;
            public int activationInterval;
        }

        [Serializable]
        private sealed class WeaponSynergyDto
        {
            public string id;
            public string requiredCardTag;
            public string targetEffectId;
            public int bonusAmount;
        }

        [Serializable]
        private sealed class DeckDto
        {
            public CardDto[] drawPile;
            public CardDto[] hand;
            public CardDto[] discardPile;
            public int shuffleState;
        }

        [Serializable]
        private sealed class CardDto
        {
            public string instanceId;
            public string definitionId;
        }

        [Serializable]
        private sealed class PlanDto
        {
            public PlannedAttackDto[] attacks;
            public PlannedDefenseDto[] defenses;
        }

        [Serializable]
        private sealed class PlannedAttackDto
        {
            public string source;
            public string attackType;
            public string cardInstanceId;
        }

        [Serializable]
        private sealed class PlannedDefenseDto
        {
            public string source;
            public string defenseType;
            public string cardInstanceId;
        }

        [Serializable]
        private sealed class RecordedStepDto
        {
            public int roundNumber;
            public EventDto[] events;
        }

        [Serializable]
        private sealed class EventDto
        {
            public string type;
            public string playerId;
            public int position;
            public RecordedAttackDto attack;
            public RecordedDefenseDto defense;
            public string attackerId;
            public string defenderId;
            public string sourceId;
            public string targetId;
            public int amount;
            public int remainingHealth;
            public string cardInstanceId;
            public string effectType;
            public string weaponInstanceId;
            public string weaponDisplayName;
            public string weaponEffectId;
            public string weaponEffectType;
            public string statusType;
            public int addedStacks;
            public int totalStacks;
            public int remainingStacks;
            public string previousAttackerId;
            public string newAttackerId;
            public string roundEndReason;
            public string winnerId;
        }

        [Serializable]
        private sealed class RecordedAttackDto
        {
            public string attackType;
            public EffectDto[] effects;
            public string source;
            public string displayName;
            public string cardInstanceId;
            public string cardDefinitionId;
        }

        [Serializable]
        private sealed class RecordedDefenseDto
        {
            public string defenseType;
            public EffectDto[] effects;
            public string source;
            public string displayName;
            public string cardInstanceId;
            public string cardDefinitionId;
        }

        [Serializable]
        private sealed class EffectDto
        {
            public string type;
            public int amount;
        }
    }
}
