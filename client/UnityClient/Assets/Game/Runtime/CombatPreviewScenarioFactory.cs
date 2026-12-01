using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Application;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatPreviewScenario
    {
        LightAttack,
        HeavyAttack,
        Greatsword,
        ClassAttack,
        Counter,
        CounterChain,
        FiveHitCombo,
        BonusDamage,
        Healing,
        LifeSteal,
        Shield,
        Critical,
        Bleed,
        Poison,
        LifeDrain,
        BossTransformation,
        BossCombo,
        RainTripleCut
    }

    internal sealed class CombatPreview
    {
        public CombatPreview(
            CharacterId attackerCharacterId,
            CharacterId defenderCharacterId,
            CombatSequence sequence,
            EncounterPhaseTransition phaseTransition = null,
            EncounterPhaseTransition enemyPhase = null,
            int initialPlayerOneHealth = BattleRules.StartingHealth,
            int initialPlayerTwoHealth = BattleRules.StartingHealth,
            WeaponVisualSpec playerOneWeapon = null,
            WeaponVisualSpec playerTwoWeapon = null,
            WeaponCombatProfile playerOneWeaponMechanics = null,
            WeaponCombatProfile playerTwoWeaponMechanics = null)
        {
            AttackerCharacterId = attackerCharacterId;
            DefenderCharacterId = defenderCharacterId;
            Sequence = sequence ?? throw new ArgumentNullException(nameof(sequence));
            PhaseTransition = phaseTransition;
            EnemyPhase = enemyPhase;
            InitialPlayerOneHealth = initialPlayerOneHealth;
            InitialPlayerTwoHealth = initialPlayerTwoHealth;
            PlayerOneWeapon = playerOneWeapon ?? WeaponVisualCatalog.ForCharacter(attackerCharacterId);
            PlayerTwoWeapon = playerTwoWeapon ?? WeaponVisualCatalog.ForCharacter(defenderCharacterId);
            PlayerOneWeaponMechanics = playerOneWeaponMechanics ??
                WeaponCombatProfile.Neutral;
            PlayerTwoWeaponMechanics = playerTwoWeaponMechanics ??
                WeaponCombatProfile.Neutral;
        }

        public CharacterId AttackerCharacterId { get; }
        public CharacterId DefenderCharacterId { get; }
        public CombatSequence Sequence { get; }
        public EncounterPhaseTransition PhaseTransition { get; }
        public EncounterPhaseTransition EnemyPhase { get; }
        public int InitialPlayerOneHealth { get; }
        public int InitialPlayerTwoHealth { get; }
        public WeaponVisualSpec PlayerOneWeapon { get; }
        public WeaponVisualSpec PlayerTwoWeapon { get; }
        public WeaponCombatProfile PlayerOneWeaponMechanics { get; }
        public WeaponCombatProfile PlayerTwoWeaponMechanics { get; }
    }

    /// <summary>
    /// Creates animation previews from the real application and domain layers. The lab may
    /// select an excerpt, but it never fabricates combat outcomes or duplicates counter rules.
    /// </summary>
    internal static class CombatPreviewScenarioFactory
    {
        private const string RainTripleCutCardId = "rain.light.triple-cut";
        private static readonly GameContentCatalog ContentCatalog = UnityGameContentLoader.LoadPrototype();

        public static CombatPreview Create(
            CharacterId attackerCharacterId,
            CombatPreviewScenario scenario)
        {
            if (scenario == CombatPreviewScenario.BossTransformation)
            {
                return CreateBossTransformation();
            }

            if (scenario == CombatPreviewScenario.BossCombo)
            {
                return CreateBossCombo();
            }

            if (scenario == CombatPreviewScenario.RainTripleCut ||
                scenario == CombatPreviewScenario.BonusDamage ||
                scenario == CombatPreviewScenario.Healing ||
                scenario == CombatPreviewScenario.LifeSteal ||
                scenario == CombatPreviewScenario.Shield)
            {
                return CreateCardEffect(attackerCharacterId, scenario);
            }

            if (scenario == CombatPreviewScenario.Critical ||
                scenario == CombatPreviewScenario.Bleed ||
                scenario == CombatPreviewScenario.Poison ||
                scenario == CombatPreviewScenario.LifeDrain)
            {
                return CreateWeaponBuild(attackerCharacterId, scenario);
            }

            CharacterId defenderCharacterId = attackerCharacterId == CharacterId.Rain
                ? CharacterId.Lasswell
                : CharacterId.Rain;
            AttackType attack = AttackFor(scenario);
            DefenseType defenderDefense = scenario == CombatPreviewScenario.Counter ||
                scenario == CombatPreviewScenario.CounterChain
                ? CounterFor(attack)
                : NonCounterFor(attack);

            CombatSequence resolved = ResolveRound(
                attackerCharacterId,
                defenderCharacterId,
                attack,
                defenderDefense);
            CombatSequence sequence = scenario == CombatPreviewScenario.FiveHitCombo ||
                scenario == CombatPreviewScenario.CounterChain
                ? resolved
                : SelectSingleBeat(resolved);

            return new CombatPreview(
                attackerCharacterId,
                defenderCharacterId,
                sequence,
                playerOneWeapon: scenario == CombatPreviewScenario.Greatsword
                    ? WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.Greatsword)
                    : null);
        }

        private static CombatPreview CreateBossTransformation()
        {
            EncounterDefinition boss = ContentCatalog.GetRequiredEncounter(
                PrototypeEncounterIds.BossBattle);
            EncounterPhaseDefinition phase = boss.GetPhase(50);
            return new CombatPreview(
                CharacterId.Rain,
                boss.EnemyCharacterId,
                new CombatSequence(Array.Empty<CombatBeat>()),
                EncounterPhaseTransitionCatalog.Create(boss, phase));
        }

        private static CombatPreview CreateBossCombo()
        {
            EncounterDefinition boss = ContentCatalog.GetRequiredEncounter(
                PrototypeEncounterIds.BossBattle);
            EncounterPhaseDefinition phase = boss.GetPhase(50);
            EncounterPhaseTransition presentation = EncounterPhaseTransitionCatalog.Create(
                boss,
                phase);
            CombatSequence resolved = ResolveRound(
                CharacterId.Rain,
                boss.EnemyCharacterId,
                AttackType.Light,
                DefenseType.Parry);
            CombatBeat[] bossBeats = resolved.Beats
                .Where(item => item.Choreography.Attacker == PlayerId.PlayerTwo)
                .ToArray();
            return new CombatPreview(
                CharacterId.Rain,
                boss.EnemyCharacterId,
                new CombatSequence(bossBeats),
                null,
                presentation);
        }

        private static CombatPreview CreateCardEffect(
            CharacterId attackerCharacterId,
            CombatPreviewScenario scenario)
        {
            CharacterId defenderCharacterId = attackerCharacterId == CharacterId.Rain
                ? CharacterId.Lasswell
                : CharacterId.Rain;
            bool shieldScenario = scenario == CombatPreviewScenario.Shield;
            string effectCardId = CardIdFor(scenario);
            string playerOneCardId = shieldScenario
                ? PrototypeCardIds.StandardLightAttack
                : effectCardId;
            string playerTwoCardId = shieldScenario
                ? effectCardId
                : PrototypeCardIds.StandardLightAttack;

            var repository = new InMemoryMatchRepository();
            var service = new MatchApplicationService(repository, new CombatResolver());
            const string matchId = "combat-effect-animation-lab";
            MatchState match = service.CreateMatch(new CreateMatchRequest(
                matchId,
                ContentCatalog.Version,
                attackerCharacterId,
                CreatePreviewDeck(playerOneCardId, "effect-attacker"),
                defenderCharacterId,
                CreatePreviewDeck(playerTwoCardId, "effect-defender"),
                PlayerId.PlayerOne));

            int initialPlayerOneHealth = scenario == CombatPreviewScenario.Healing ||
                scenario == CombatPreviewScenario.LifeSteal
                    ? 80
                    : BattleRules.StartingHealth;
            if (initialPlayerOneHealth < BattleRules.StartingHealth)
            {
                match = RestoreWithPlayerOneHealth(match, initialPlayerOneHealth);
                repository.Save(matchId, match);
            }

            string attackCardInstanceId = shieldScenario
                ? null
                : match.PlayerOne.Cards.Hand
                    .First(card => card.Definition.Id == effectCardId)
                    .InstanceId;
            string defenseCardInstanceId = shieldScenario
                ? match.PlayerTwo.Cards.Hand
                    .First(card => card.Definition.Id == effectCardId)
                    .InstanceId
                : null;

            service.SubmitPlan(
                matchId,
                PlayerId.PlayerOne,
                CreatePlan(
                    AttackType.Light,
                    DefenseType.Parry,
                    attackCardInstanceId,
                    null));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerTwo,
                CreatePlan(
                    AttackType.Heavy,
                    DefenseType.Block,
                    null,
                    defenseCardInstanceId));

            CombatSequence sequence = SelectSingleBeat(
                CombatSequenceCompiler.Compile(service.ResolveCurrentRound(matchId).Steps));
            return new CombatPreview(
                attackerCharacterId,
                defenderCharacterId,
                sequence,
                null,
                null,
                initialPlayerOneHealth,
                BattleRules.StartingHealth);
        }

        private static CombatPreview CreateWeaponBuild(
            CharacterId attackerCharacterId,
            CombatPreviewScenario scenario)
        {
            CharacterId defenderCharacterId = attackerCharacterId == CharacterId.Rain
                ? CharacterId.Lasswell
                : CharacterId.Rain;
            WeaponClassId weaponClass =
                CharacterRoster.GetRequired(attackerCharacterId).DefaultWeaponClassId;
            string buildId = BuildIdFor(scenario);
            var weapon = new CampaignWeaponSnapshot(
                "lab-build-" + buildId,
                weaponClass.Value,
                "lab-build-" + buildId,
                BuildDisplayName(scenario),
                CampaignWeaponRarity.Rare,
                buildId);
            var repository = new InMemoryMatchRepository();
            var service = new MatchApplicationService(repository, new CombatResolver());
            const string matchId = "weapon-build-animation-lab";
            WeaponCombatProfile weaponProfile = WeaponMechanicsCatalog.CreateProfile(weapon);
            WeaponCombatProfile defenderWeaponProfile =
                WeaponMechanicsCatalog.CreateDefaultProfile(defenderCharacterId);
            MatchState match = service.CreateMatch(new CreateMatchRequest(
                matchId,
                ContentCatalog.Version,
                attackerCharacterId,
                ContentCatalog.CreateDeck(PrototypeDeckIds.Standard, "build-attacker"),
                defenderCharacterId,
                ContentCatalog.CreateDeck(PrototypeDeckIds.Standard, "build-defender"),
                PlayerId.PlayerOne,
                weaponProfile,
                defenderWeaponProfile));

            int initialPlayerOneHealth = scenario == CombatPreviewScenario.LifeDrain
                ? 80
                : BattleRules.StartingHealth;
            if (initialPlayerOneHealth < BattleRules.StartingHealth)
            {
                match = RestoreWithPlayerOneHealth(match, initialPlayerOneHealth);
                repository.Save(matchId, match);
            }

            AttackType attack = CharacterRoster.GetRequired(attackerCharacterId).PresentationFamily ==
                CharacterPresentationFamily.Blade
                ? AttackType.Heavy
                : AttackType.Light;
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerOne,
                CreatePlan(attack, DefenseType.Parry));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerTwo,
                CreatePlan(AttackType.Heavy, NonCounterFor(attack)));

            CombatSequence resolved = CombatSequenceCompiler.Compile(
                service.ResolveCurrentRound(matchId).Steps);
            CombatSequence sequence = scenario == CombatPreviewScenario.LifeDrain
                ? SelectSingleBeat(resolved)
                : resolved;
            return new CombatPreview(
                attackerCharacterId,
                defenderCharacterId,
                sequence,
                initialPlayerOneHealth: initialPlayerOneHealth,
                playerOneWeapon: WeaponVisualCatalog.ForCharacter(attackerCharacterId),
                playerOneWeaponMechanics: weaponProfile,
                playerTwoWeaponMechanics: defenderWeaponProfile);
        }

        private static CombatSequence ResolveRound(
            CharacterId attackerCharacterId,
            CharacterId defenderCharacterId,
            AttackType attack,
            DefenseType defenderDefense)
        {
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            const string matchId = "combat-animation-lab";
            service.CreateMatch(new CreateMatchRequest(
                matchId,
                ContentCatalog.Version,
                attackerCharacterId,
                ContentCatalog.CreateDeck(PrototypeDeckIds.Standard, "lab-attacker"),
                defenderCharacterId,
                ContentCatalog.CreateDeck(PrototypeDeckIds.Standard, "lab-defender"),
                PlayerId.PlayerOne));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerOne,
                CreatePlan(attack, DefenseType.Parry));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerTwo,
                CreatePlan(AttackType.Heavy, defenderDefense));

            return CombatSequenceCompiler.Compile(service.ResolveCurrentRound(matchId).Steps);
        }

        private static CombatSequence SelectSingleBeat(CombatSequence resolved)
        {
            CombatBeat source = resolved.Beats[0];
            AnimationVariant variant = source.Choreography.Outcome == CombatOutcome.Counter
                ? AnimationVariant.CounterReversal
                : AnimationVariant.Standard;
            return new CombatSequence(new[]
            {
                new CombatBeat(source.Step, source.Choreography, variant, 0, 0)
            });
        }

        private static PlayerPlanSubmission CreatePlan(
            AttackType attack,
            DefenseType defense,
            string attackCardInstanceId = null,
            string defenseCardInstanceId = null)
        {
            AttackSelection[] attacks = Enumerable
                .Repeat(AttackSelection.Basic(attack), BattleRules.SlotsPerQueue)
                .ToArray();
            DefenseSelection[] defenses = Enumerable
                .Repeat(DefenseSelection.Basic(defense), BattleRules.SlotsPerQueue)
                .ToArray();
            if (attackCardInstanceId != null)
            {
                attacks[0] = AttackSelection.Card(attackCardInstanceId);
            }

            if (defenseCardInstanceId != null)
            {
                defenses[0] = DefenseSelection.Card(defenseCardInstanceId);
            }

            return new PlayerPlanSubmission(
                attacks,
                defenses);
        }

        private static IReadOnlyList<CardInstance> CreatePreviewDeck(
            string firstCardDefinitionId,
            string prefix)
        {
            var cards = new List<CardInstance>(BattleRules.InitialHandSize);
            cards.Add(new CardInstance(
                prefix + "-001",
                ContentCatalog.Cards.GetRequired(firstCardDefinitionId)));
            CardDefinition standard = ContentCatalog.Cards.GetRequired(
                PrototypeCardIds.StandardLightAttack);
            for (int index = 1; index < BattleRules.InitialHandSize; index++)
            {
                cards.Add(new CardInstance(
                    prefix + "-" + (index + 1).ToString("D3"),
                    standard));
            }

            return cards.AsReadOnly();
        }

        private static MatchState RestoreWithPlayerOneHealth(MatchState match, int health)
        {
            MatchSnapshot snapshot = match.CreateSnapshot();
            PlayerStateSnapshot player = snapshot.PlayerOne;
            var adjustedPlayer = new PlayerStateSnapshot(
                player.Id,
                player.CharacterId,
                health,
                player.AttackCursor,
                player.DefenseCursor,
                player.Cards,
                player.Plan,
                player.EquippedWeapon,
                player.SuccessfulWeaponHits,
                player.StatusEffects);
            var adjustedMatch = new MatchSnapshot(
                snapshot.FormatVersion,
                snapshot.ContentVersion.Value,
                snapshot.RoundNumber,
                snapshot.Phase,
                snapshot.ActiveAttacker,
                snapshot.RoundStartingAttacker,
                adjustedPlayer,
                snapshot.PlayerTwo);
            return ContentCatalog.RestoreMatch(adjustedMatch);
        }

        private static string CardIdFor(CombatPreviewScenario scenario)
        {
            switch (scenario)
            {
                case CombatPreviewScenario.RainTripleCut:
                    return RainTripleCutCardId;
                case CombatPreviewScenario.BonusDamage:
                    return PrototypeCardIds.BonusStrike;
                case CombatPreviewScenario.Healing:
                    return PrototypeCardIds.HealingStrike;
                case CombatPreviewScenario.LifeSteal:
                    return PrototypeCardIds.LifeStealStrike;
                case CombatPreviewScenario.Shield:
                    return PrototypeCardIds.ShieldBlock;
                default:
                    throw new ArgumentOutOfRangeException(nameof(scenario));
            }
        }

        private static string BuildIdFor(CombatPreviewScenario scenario)
        {
            switch (scenario)
            {
                case CombatPreviewScenario.Critical:
                    return WeaponBuildIds.Critical;
                case CombatPreviewScenario.Bleed:
                    return WeaponBuildIds.Bleed;
                case CombatPreviewScenario.Poison:
                    return WeaponBuildIds.Poison;
                case CombatPreviewScenario.LifeDrain:
                    return WeaponBuildIds.LifeDrain;
                default:
                    throw new ArgumentOutOfRangeException(nameof(scenario));
            }
        }

        private static string BuildDisplayName(CombatPreviewScenario scenario)
        {
            switch (scenario)
            {
                case CombatPreviewScenario.Critical:
                    return "Krit-Klinge";
                case CombatPreviewScenario.Bleed:
                    return "Blutklinge";
                case CombatPreviewScenario.Poison:
                    return "Giftklinge";
                case CombatPreviewScenario.LifeDrain:
                    return "Seelenraeuber";
                default:
                    throw new ArgumentOutOfRangeException(nameof(scenario));
            }
        }

        private static AttackType AttackFor(CombatPreviewScenario scenario)
        {
            switch (scenario)
            {
                case CombatPreviewScenario.HeavyAttack:
                case CombatPreviewScenario.Greatsword:
                    return AttackType.Heavy;
                case CombatPreviewScenario.ClassAttack:
                    return AttackType.Class;
                default:
                    return AttackType.Light;
            }
        }

        private static DefenseType CounterFor(AttackType attack)
        {
            switch (attack)
            {
                case AttackType.Heavy:
                    return DefenseType.Block;
                case AttackType.Class:
                    return DefenseType.Dodge;
                default:
                    return DefenseType.Parry;
            }
        }

        private static DefenseType NonCounterFor(AttackType attack)
        {
            return attack == AttackType.Light ? DefenseType.Block : DefenseType.Parry;
        }
    }
}
