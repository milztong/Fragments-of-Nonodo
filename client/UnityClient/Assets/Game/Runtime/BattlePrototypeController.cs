using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Application;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Coordinates the application layer, the editable plan and the battle presentation.
    /// Combat rules stay in the Domain assembly; this component only translates state for the view.
    /// </summary>
    internal sealed class BattlePrototypeController : MonoBehaviour
    {
        private const string StandaloneMatchId = "local-mobile-battle";
        private const string AutosaveSlotId = "continue";

        private readonly List<string> combatLog = new List<string>();

        private MatchApplicationService service;
        private MatchState match;
        private PlayerPlanDraft planDraft;
        private BattleScreenView view;
        private CombatPresentationController presentation;
        private CombatAnimationLabController animationLab;
        private FfbeSpriteBrowserController spriteBrowser;
        private GameContentCatalog contentCatalog;
        private UnityMatchArchiveStore archiveStore;
        private IReadOnlyList<CardInstanceSnapshot> configuredPlayerDeck;
        private MatchArchive configuredArchive;
        private EncounterDefinition configuredEncounter;
        private WeaponVisualLoadout configuredWeaponLoadout;
        private WeaponCombatProfile configuredPlayerWeaponMechanics;
        private WeaponCombatProfile configuredEnemyWeaponMechanics;
        private EncounterPhaseDefinition activeEncounterPhase;
        private string activeMatchId = StandaloneMatchId;
        private bool campaignMode;
        private bool completionSignaled;
        private bool hasPendingContinue;

        public event Action<MatchArchive> ArchiveChanged;
        public event Action<PlayerId> CampaignBattleFinished;

        private void Awake()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            contentCatalog = contentCatalog ?? UnityGameContentLoader.LoadPrototype();
            if (!campaignMode)
            {
                archiveStore = archiveStore ?? new UnityMatchArchiveStore();
                hasPendingContinue = archiveStore.HasSave(AutosaveSlotId);
            }

            view = gameObject.AddComponent<BattleScreenView>();
            presentation = gameObject.AddComponent<CombatPresentationController>();
            animationLab = gameObject.AddComponent<CombatAnimationLabController>();
            spriteBrowser = gameObject.AddComponent<FfbeSpriteBrowserController>();
            SubscribeToView();
            presentation.StepPresented += OnStepPresented;
            presentation.SequenceFinished += OnSequenceFinished;

            if (campaignMode && configuredArchive != null)
            {
                RestoreMatchArchive(configuredArchive, false);
            }
            else
            {
                StartNewMatch(campaignMode);
            }
        }

        internal void ConfigureCampaignBattle(
            GameContentCatalog catalog,
            string matchId,
            EncounterDefinition encounter,
            IEnumerable<CardInstanceSnapshot> playerDeck,
            MatchArchive archive = null)
        {
            if (view != null)
            {
                throw new InvalidOperationException(
                    "Campaign battle configuration must happen before the controller awakens.");
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (string.IsNullOrWhiteSpace(matchId))
            {
                throw new ArgumentException("A campaign match id is required.", nameof(matchId));
            }

            if (encounter == null)
            {
                throw new ArgumentNullException(nameof(encounter));
            }

            if (playerDeck == null)
            {
                throw new ArgumentNullException(nameof(playerDeck));
            }

            CardInstanceSnapshot[] deck = playerDeck.ToArray();
            if (deck.Length == 0 || deck.Any(card => card == null))
            {
                throw new ArgumentException("A campaign battle requires a valid deck.", nameof(playerDeck));
            }

            campaignMode = true;
            contentCatalog = catalog;
            activeMatchId = matchId;
            configuredEncounter = encounter;
            configuredPlayerDeck = deck;
            configuredArchive = archive;
        }

        internal void ConfigureArchiveStore(UnityMatchArchiveStore store)
        {
            if (archiveStore != null)
            {
                throw new InvalidOperationException(
                    "The archive store must be configured before the controller awakens.");
            }

            archiveStore = store ?? throw new ArgumentNullException(nameof(store));
        }

        internal void ConfigureWeaponLoadout(WeaponVisualLoadout loadout)
        {
            if (view != null)
            {
                throw new InvalidOperationException(
                    "The weapon loadout must be configured before the controller awakens.");
            }

            configuredWeaponLoadout = loadout ?? throw new ArgumentNullException(nameof(loadout));
        }

        internal void ConfigureWeaponMechanics(
            WeaponCombatProfile playerWeapon,
            WeaponCombatProfile enemyWeapon)
        {
            if (view != null)
            {
                throw new InvalidOperationException(
                    "Weapon mechanics must be configured before the controller awakens.");
            }

            configuredPlayerWeaponMechanics = playerWeapon ??
                throw new ArgumentNullException(nameof(playerWeapon));
            configuredEnemyWeaponMechanics = enemyWeapon ??
                throw new ArgumentNullException(nameof(enemyWeapon));
        }

        private void OnDestroy()
        {
            if (presentation != null)
            {
                presentation.StepPresented -= OnStepPresented;
                presentation.SequenceFinished -= OnSequenceFinished;
            }

            UnsubscribeFromView();
        }

        private void SubscribeToView()
        {
            view.AttackChoiceSelected += SelectAttackChoice;
            view.DefenseChoiceSelected += SelectDefenseChoice;
            view.AttackSlotPressed += AssignAttackSlot;
            view.DefenseSlotPressed += AssignDefenseSlot;
            view.ConfirmPressed += SubmitPlans;
            view.NextRoundPressed += StartNextRound;
            view.RestartPressed += StartNewMatch;
            view.ContinuePressed += ContinueSavedMatch;
            view.AnimationLabPressed += OpenAnimationLab;
            view.SpriteBrowserPressed += OpenSpriteBrowser;
        }

        private void UnsubscribeFromView()
        {
            if (view == null)
            {
                return;
            }

            view.AttackChoiceSelected -= SelectAttackChoice;
            view.DefenseChoiceSelected -= SelectDefenseChoice;
            view.AttackSlotPressed -= AssignAttackSlot;
            view.DefenseSlotPressed -= AssignDefenseSlot;
            view.ConfirmPressed -= SubmitPlans;
            view.NextRoundPressed -= StartNextRound;
            view.RestartPressed -= StartNewMatch;
            view.ContinuePressed -= ContinueSavedMatch;
            view.AnimationLabPressed -= OpenAnimationLab;
            view.SpriteBrowserPressed -= OpenSpriteBrowser;
        }

        private void OpenAnimationLab()
        {
            animationLab.Open();
        }

        private void OpenSpriteBrowser()
        {
            spriteBrowser.Open();
        }

        private void StartNewMatch()
        {
            StartNewMatch(true);
        }

        private void StartNewMatch(bool saveImmediately)
        {
            if (presentation != null)
            {
                presentation.StopSequence();
                presentation.Clear();
            }

            service = new MatchApplicationService(new InMemoryMatchRepository(), new CombatResolver());
            CharacterId enemyCharacterId = configuredEncounter == null
                ? CharacterId.Lasswell
                : configuredEncounter.EnemyCharacterId;
            string enemyDeckId = configuredEncounter == null
                ? PrototypeDeckIds.Standard
                : configuredEncounter.EnemyDeckId;
            match = service.CreateMatch(new CreateMatchRequest(
                activeMatchId,
                contentCatalog.Version,
                CharacterId.Rain,
                CreatePlayerDeck(),
                enemyCharacterId,
                contentCatalog.CreateDeck(enemyDeckId, activeMatchId + "-enemy"),
                PlayerId.PlayerOne,
                configuredPlayerWeaponMechanics ??
                    WeaponMechanicsCatalog.CreateDefaultProfile(CharacterId.Rain),
                configuredEnemyWeaponMechanics ??
                    WeaponMechanicsCatalog.CreateDefaultProfile(enemyCharacterId)));
            presentation.ConfigureFighters(
                match.PlayerOne.CharacterId,
                match.PlayerTwo.CharacterId);
            ApplyWeaponLoadout();
            ApplyWeaponMechanics();
            view.ConfigureFighters(
                match.PlayerOne.CharacterId,
                match.PlayerTwo.CharacterId,
                configuredEncounter == null ? null : configuredEncounter.DisplayName);

            planDraft = new PlayerPlanDraft(BattleRules.SlotsPerQueue);
            completionSignaled = false;
            activeEncounterPhase = null;
            UpdateEncounterPhase();
            ConfigureEncounterPresentation();
            combatLog.Clear();
            combatLog.Add("Runde 1: Rain hat den Münzwurf gewonnen.");
            if (configuredEncounter != null)
            {
                combatLog.Add(
                    "Gegner: " + configuredEncounter.DisplayName +
                    " · " + activeEncounterPhase.DisplayName + ".");
            }
            if (saveImmediately || !hasPendingContinue)
            {
                hasPendingContinue = false;
                TryAutosave();
            }

            RefreshView();
        }

        private void SelectAttackChoice(AttackChoice choice)
        {
            if (hasPendingContinue || match.Phase != MatchPhase.Planning)
            {
                return;
            }

            planDraft.SelectAttack(choice);
            RefreshView();
        }

        private void SelectDefenseChoice(DefenseChoice choice)
        {
            if (hasPendingContinue || match.Phase != MatchPhase.Planning)
            {
                return;
            }

            planDraft.SelectDefense(choice);
            RefreshView();
        }

        private void AssignAttackSlot(int index)
        {
            if (hasPendingContinue || match.Phase != MatchPhase.Planning)
            {
                return;
            }

            planDraft.ApplySelectedAttack(index);
            RefreshView();
        }

        private void AssignDefenseSlot(int index)
        {
            if (hasPendingContinue || match.Phase != MatchPhase.Planning)
            {
                return;
            }

            planDraft.ApplySelectedDefense(index);
            RefreshView();
        }

        private void SubmitPlans()
        {
            if (hasPendingContinue ||
                match.Phase != MatchPhase.Planning ||
                !planDraft.IsComplete)
            {
                return;
            }

            service.SubmitPlan(activeMatchId, PlayerId.PlayerOne, planDraft.CreateSubmission());
            service.SubmitPlan(activeMatchId, PlayerId.PlayerTwo, CreateEnemyPlan());
            combatLog.Insert(0, "Beide Pläne sind gesetzt. Die Auflösung beginnt.");
            RefreshView();

            int initialPlayerOneHealth = match.PlayerOne.Health;
            int initialPlayerTwoHealth = match.PlayerTwo.Health;
            CombatStatusState initialPlayerOneStatus = CombatStatusState.From(match.PlayerOne.Statuses);
            CombatStatusState initialPlayerTwoStatus = CombatStatusState.From(match.PlayerTwo.Statuses);
            RoundResolutionResult resolvedRound = service.ResolveCurrentRound(activeMatchId);
            hasPendingContinue = false;
            TryAutosave();
            CombatSequence combatSequence = CombatSequenceCompiler.Compile(resolvedRound.Steps);
            EncounterPhaseTransition phaseTransition = PrepareEncounterPhaseTransition();
            presentation.Play(
                combatSequence,
                initialPlayerOneHealth,
                initialPlayerTwoHealth,
                initialPlayerOneStatus,
                initialPlayerTwoStatus,
                phaseTransition);
            RefreshView();
        }

        private void StartNextRound()
        {
            if (match.Phase != MatchPhase.RoundEnded)
            {
                return;
            }

            service.StartNextRound(activeMatchId);
            planDraft = new PlayerPlanDraft(BattleRules.SlotsPerQueue);
            presentation.Clear();
            combatLog.Insert(0, "— Runde " + match.RoundNumber + " —");
            TryAutosave();
            RefreshView();
        }

        private void ContinueSavedMatch()
        {
            if (!hasPendingContinue || presentation.IsPlaying)
            {
                return;
            }

            try
            {
                presentation.StopSequence();
                presentation.Clear();

                RestoreMatchArchive(archiveStore.Load(AutosaveSlotId), true);
            }
            catch (Exception exception)
            {
                hasPendingContinue = false;
                combatLog.Insert(0, "Speicherstand konnte nicht geladen werden.");
                Debug.LogException(exception);
                TryAutosave();
                RefreshView();
            }
        }

        private void ResumeResolvingMatch()
        {
            int initialPlayerOneHealth = match.PlayerOne.Health;
            int initialPlayerTwoHealth = match.PlayerTwo.Health;
            CombatStatusState initialPlayerOneStatus = CombatStatusState.From(match.PlayerOne.Statuses);
            CombatStatusState initialPlayerTwoStatus = CombatStatusState.From(match.PlayerTwo.Statuses);
            RoundResolutionResult remainder = service.ResolveCurrentRound(activeMatchId);
            TryAutosave();
            EncounterPhaseTransition phaseTransition = PrepareEncounterPhaseTransition();
            presentation.Play(
                CombatSequenceCompiler.Compile(remainder.Steps),
                initialPlayerOneHealth,
                initialPlayerTwoHealth,
                initialPlayerOneStatus,
                initialPlayerTwoStatus,
                phaseTransition);
            RefreshView();
        }

        private void RestoreCombatLog(MatchArchive archive)
        {
            combatLog.Clear();
            foreach (RecordedResolutionStep recorded in archive.Replay)
            {
                foreach (CombatEvent combatEvent in recorded.RestoreStep().Events)
                {
                    combatLog.Insert(0, BattleText.Describe(combatEvent));
                }
            }

            combatLog.Insert(0, "Gespeichertes Match fortgesetzt.");
        }

        private void TryAutosave()
        {
            if (service == null || match == null || (!campaignMode && hasPendingContinue))
            {
                return;
            }

            try
            {
                MatchArchive archive = service.CreateArchive(activeMatchId);
                if (campaignMode)
                {
                    ArchiveChanged?.Invoke(archive);
                }
                else
                {
                    archiveStore.Save(AutosaveSlotId, archive);
                }
            }
            catch (Exception exception)
            {
                combatLog.Insert(0, "Automatisches Speichern fehlgeschlagen.");
                Debug.LogException(exception);
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                TryAutosave();
            }
        }

        private void OnApplicationQuit()
        {
            TryAutosave();
        }

        private void OnStepPresented(ResolutionStep step)
        {
            foreach (CombatEvent combatEvent in step.Events)
            {
                combatLog.Insert(0, BattleText.Describe(combatEvent));
            }

            RefreshView();
        }

        private void OnSequenceFinished()
        {
            RefreshView();
            if (!campaignMode ||
                completionSignaled ||
                match == null ||
                match.Phase != MatchPhase.MatchEnded)
            {
                return;
            }

            completionSignaled = true;
            PlayerId winner = match.PlayerOne.Health > 0
                ? PlayerId.PlayerOne
                : PlayerId.PlayerTwo;
            CampaignBattleFinished?.Invoke(winner);
        }

        private void RefreshView()
        {
            if (view == null || match == null || planDraft == null)
            {
                return;
            }

            view.Render(CreateScreenModel());
        }

        private BattleScreenModel CreateScreenModel()
        {
            bool isPresenting = presentation != null && presentation.IsPlaying;
            bool isPlanning = match.Phase == MatchPhase.Planning &&
                !isPresenting &&
                !hasPendingContinue;
            string hint = hasPendingContinue
                ? "Gespeichertes Match fortsetzen oder ein neues Match starten."
                : isPresenting
                    ? "Die vollständige Kampfsequenz wird abgespielt."
                    : isPlanning
                        ? planDraft.Instruction
                        : match.Phase == MatchPhase.Resolving
                            ? "Die Kampfsequenz läuft automatisch."
                            : match.Phase == MatchPhase.RoundEnded
                                ? "Die Angriffskette ist beendet."
                                : "Das Match ist beendet.";

            return new BattleScreenModel(
                roundText: "RUNDE " + match.RoundNumber,
                phaseText: isPresenting ? "KAMPF" : BattleText.PhaseLabel(match.Phase),
                initiativeText: "INITIATIVE: " + BattleText.PlayerName(match.ActiveAttacker).ToUpperInvariant(),
                cursorText: CreateCursorText(),
                hintText: hint,
                playerWeaponTitle: WeaponCombatText.Title(match.PlayerOne.EquippedWeapon),
                playerWeaponDetail: WeaponCombatText.Describe(match.PlayerOne.EquippedWeapon),
                enemyWeaponTitle: WeaponCombatText.Title(match.PlayerTwo.EquippedWeapon),
                enemyWeaponDetail: WeaponCombatText.Describe(match.PlayerTwo.EquippedWeapon),
                playerHealth: match.PlayerOne.Health,
                enemyHealth: match.PlayerTwo.Health,
                playerAttackSlots: planDraft.CreateAttackSlotModels(match.PlayerOne.AttackCursor, match.Phase),
                playerDefenseSlots: planDraft.CreateDefenseSlotModels(match.PlayerOne.DefenseCursor, match.Phase),
                enemyAttackCursor: match.PlayerTwo.AttackCursor,
                enemyDefenseCursor: match.PlayerTwo.DefenseCursor,
                attackChoices: CreateAttackChoices(),
                defenseChoices: CreateDefenseChoices(),
                comparison: presentation.CurrentComparison,
                recentLog: combatLog.Take(5).ToArray(),
                canEdit: isPlanning,
                canConfirm: isPlanning && planDraft.IsComplete,
                isResolving: isPresenting || match.Phase == MatchPhase.Resolving,
                showNextRound: !isPresenting && match.Phase == MatchPhase.RoundEnded,
                showRestart: !campaignMode && !isPresenting &&
                    (hasPendingContinue || match.Phase == MatchPhase.MatchEnded),
                showContinue: !campaignMode && !isPresenting && hasPendingContinue);
        }

        private IReadOnlyList<CardInstance> CreatePlayerDeck()
        {
            if (!campaignMode)
            {
                return contentCatalog.CreateDeck(PrototypeDeckIds.Rain, "rain");
            }

            return configuredPlayerDeck
                .Select(card => new CardInstance(
                    card.InstanceId,
                    contentCatalog.Cards.GetRequired(card.DefinitionId)))
                .ToArray();
        }

        private void ApplyWeaponLoadout()
        {
            WeaponVisualLoadout loadout = configuredWeaponLoadout ??
                WeaponVisualLoadout.ForCharacters(
                    match.PlayerOne.CharacterId,
                    match.PlayerTwo.CharacterId);
            loadout.ValidateFor(
                match.PlayerOne.CharacterId,
                match.PlayerTwo.CharacterId);
            presentation.ConfigureWeapons(
                loadout.PlayerOneWeapon,
                loadout.PlayerTwoWeapon);
        }

        private void ApplyWeaponMechanics()
        {
            presentation.ConfigureWeaponMechanics(
                match.PlayerOne.EquippedWeapon,
                match.PlayerTwo.EquippedWeapon);
        }

        private void RestoreMatchArchive(MatchArchive archive, bool announce)
        {
            if (campaignMode &&
                archive.Match.PlayerTwo.CharacterId != configuredEncounter.EnemyCharacterId)
            {
                throw new InvalidOperationException(
                    "The saved opponent does not match the campaign encounter.");
            }

            var restoredService = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            MatchState restoredMatch = restoredService.RestoreArchive(
                archive,
                contentCatalog.RestoreMatch);

            activeMatchId = archive.MatchId;
            service = restoredService;
            match = restoredMatch;
            planDraft = archive.Match.PlayerOne.Plan == null
                ? new PlayerPlanDraft(BattleRules.SlotsPerQueue)
                : PlayerPlanDraft.FromSnapshot(archive.Match.PlayerOne.Plan);
            presentation.ConfigureFighters(
                match.PlayerOne.CharacterId,
                match.PlayerTwo.CharacterId);
            ApplyWeaponLoadout();
            ApplyWeaponMechanics();
            view.ConfigureFighters(
                match.PlayerOne.CharacterId,
                match.PlayerTwo.CharacterId,
                configuredEncounter == null ? null : configuredEncounter.DisplayName);
            activeEncounterPhase = null;
            UpdateEncounterPhase();
            ConfigureEncounterPresentation();
            RestoreCombatLog(archive);
            if (!announce && combatLog.Count > 0)
            {
                combatLog.RemoveAt(0);
            }

            hasPendingContinue = false;
            completionSignaled = false;

            if (match.Phase == MatchPhase.Resolving)
            {
                ResumeResolvingMatch();
                return;
            }

            RefreshView();
        }

        private IReadOnlyList<AttackChoiceModel> CreateAttackChoices()
        {
            var choices = new List<AttackChoiceModel>
            {
                AttackChoiceModel.Basic(AttackType.Light, planDraft.IsAttackSelected(AttackChoice.Basic(AttackType.Light))),
                AttackChoiceModel.Basic(AttackType.Heavy, planDraft.IsAttackSelected(AttackChoice.Basic(AttackType.Heavy))),
                AttackChoiceModel.Basic(AttackType.Class, planDraft.IsAttackSelected(AttackChoice.Basic(AttackType.Class)))
            };

            foreach (CardInstance card in match.PlayerOne.Cards.Hand)
            {
                if (card.Definition.PlayArea != CardPlayArea.Attack)
                {
                    continue;
                }

                choices.Add(AttackChoiceModel.Card(
                    card,
                    planDraft.IsAttackSelected(AttackChoice.Card(card.InstanceId)),
                    planDraft.IsCardAssigned(card.InstanceId)));
            }

            choices.Add(AttackChoiceModel.Clear(planDraft.IsAttackSelected(AttackChoice.Clear())));
            return choices;
        }

        private IReadOnlyList<DefenseChoiceModel> CreateDefenseChoices()
        {
            var choices = new List<DefenseChoiceModel>
            {
                DefenseChoiceModel.Action(DefenseType.Parry, planDraft.IsDefenseSelected(DefenseChoice.Action(DefenseType.Parry))),
                DefenseChoiceModel.Action(DefenseType.Block, planDraft.IsDefenseSelected(DefenseChoice.Action(DefenseType.Block))),
                DefenseChoiceModel.Action(DefenseType.Dodge, planDraft.IsDefenseSelected(DefenseChoice.Action(DefenseType.Dodge)))
            };

            foreach (CardInstance card in match.PlayerOne.Cards.Hand)
            {
                if (card.Definition.PlayArea != CardPlayArea.Defense)
                {
                    continue;
                }

                choices.Add(DefenseChoiceModel.Card(
                    card,
                    planDraft.IsDefenseSelected(DefenseChoice.Card(card.InstanceId)),
                    planDraft.IsCardAssigned(card.InstanceId)));
            }

            choices.Add(DefenseChoiceModel.Clear(planDraft.IsDefenseSelected(DefenseChoice.Clear())));
            return choices;
        }

        private string CreateCursorText()
        {
            return "DU  A" + (match.PlayerOne.AttackCursor + 1) + "/V" + (match.PlayerOne.DefenseCursor + 1) +
                "   ·   GEGNER  A" + (match.PlayerTwo.AttackCursor + 1) + "/V" +
                (match.PlayerTwo.DefenseCursor + 1);
        }

        private PlayerPlanSubmission CreateEnemyPlan()
        {
            MatchArchive archive = service.CreateArchive(activeMatchId);
            EnemyPlanningContext context = EnemyPlanningContext.FromReplay(
                match.RoundNumber,
                PlayerId.PlayerOne,
                archive.Replay);
            EnemyPlanStyle style = configuredEncounter == null
                ? EnemyPlanStyle.Adaptive
                : configuredEncounter.GetPhase(match.PlayerTwo.Health).PlanStyle;
            return EnemyPlanStrategyFactory.Create(style).CreatePlan(context);
        }

        private void UpdateEncounterPhase()
        {
            if (configuredEncounter == null || match == null)
            {
                return;
            }

            EncounterPhaseDefinition nextPhase = configuredEncounter.GetPhase(
                match.PlayerTwo.Health);
            activeEncounterPhase = nextPhase;
        }

        private EncounterPhaseTransition PrepareEncounterPhaseTransition()
        {
            if (configuredEncounter == null ||
                match == null ||
                match.Phase != MatchPhase.RoundEnded)
            {
                return null;
            }

            EncounterPhaseDefinition nextPhase = configuredEncounter.GetPhase(
                match.PlayerTwo.Health);
            if (activeEncounterPhase == null)
            {
                activeEncounterPhase = nextPhase;
                return null;
            }

            if (string.Equals(activeEncounterPhase.Id, nextPhase.Id, StringComparison.Ordinal))
            {
                return null;
            }

            activeEncounterPhase = nextPhase;
            combatLog.Insert(0, "BOSSPHASE: " + nextPhase.DisplayName + ".");
            ConfigureEncounterPresentation();
            return EncounterPhaseTransitionCatalog.Create(configuredEncounter, nextPhase);
        }

        private void ConfigureEncounterPresentation()
        {
            if (configuredEncounter == null || activeEncounterPhase == null)
            {
                presentation.ConfigureEnemyPhase(null);
                return;
            }

            EncounterPhaseDefinition firstPhase = configuredEncounter.Phases[0];
            bool isInitialPhase = string.Equals(
                firstPhase.Id,
                activeEncounterPhase.Id,
                StringComparison.Ordinal);
            presentation.ConfigureEnemyPhase(
                isInitialPhase
                    ? null
                    : EncounterPhaseTransitionCatalog.Create(
                        configuredEncounter,
                        activeEncounterPhase));
        }

    }
}
