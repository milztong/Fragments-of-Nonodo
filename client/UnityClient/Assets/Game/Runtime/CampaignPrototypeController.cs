using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StickCardRoguelike.Application;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using StickCardRoguelike.Generation;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class CampaignPrototypeController : MonoBehaviour
    {
        private const string RunId = "prototype-run";
        private const string ContinueSlotId = "continue";
        private const string DefaultCampaignTheme = "Mondbeschienene Ruinen mit dunkler Magie";

        private GameContentCatalog contentCatalog;
        private CampaignBlueprint blueprint;
        private CampaignBlueprint generatedBlueprint;
        private CampaignApplicationService service;
        private CampaignRun run;
        private UnityCampaignArchiveStore archiveStore;
        private GeneratedWeaponVariantRegistry generatedWeaponVariants;
        private CampaignScreenView view;
        private WeaponForgeController forgeController;
        private GameObject battleHost;
        private BattlePrototypeController battleController;
        private ICampaignBlueprintGenerator campaignGenerator;
        private CancellationTokenSource campaignGenerationCancellation;
        private string selectedNodeId;

        private void Awake()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            archiveStore = archiveStore ?? new UnityCampaignArchiveStore();
            campaignGenerator = campaignGenerator ?? new UnityCampaignBlueprintGenerator();
            generatedWeaponVariants = GeneratedWeaponVariantRegistry.OpenDefault();
            foreach (string diagnostic in generatedWeaponVariants.Diagnostics)
            {
                Debug.LogWarning(diagnostic);
            }

            UseLatestVariantContent();
            view = gameObject.AddComponent<CampaignScreenView>();
            view.NewRunPressed += StartNewRun;
            view.AiRunPressed += OpenAiCampaignSetup;
            view.AiGenerationPressed += StartAiRun;
            view.AiGenerationCancelled += CloseAiCampaignSetup;
            view.ContinuePressed += ContinueRun;
            view.ForgePressed += OpenForge;
            view.NodePreviewPressed += PreviewNode;
            view.NodeEnterPressed += SelectNode;
            view.RewardPressed += ChooseReward;
            view.WeaponPressed += EquipWeapon;
            view.VictoryRewardContinuePressed += ContinueAfterVictoryReward;
            ShowStartScreen();
        }

        internal void ConfigureArchiveStore(UnityCampaignArchiveStore store)
        {
            if (view != null)
            {
                throw new InvalidOperationException(
                    "The archive store must be configured before the controller awakens.");
            }

            archiveStore = store ?? throw new ArgumentNullException(nameof(store));
        }

        internal void ConfigureCampaignGenerator(ICampaignBlueprintGenerator generator)
        {
            if (view != null)
            {
                throw new InvalidOperationException(
                    "The campaign generator must be configured before the controller awakens.");
            }

            campaignGenerator = generator ?? throw new ArgumentNullException(nameof(generator));
        }

        private void OnDestroy()
        {
            if (view != null)
            {
                view.NewRunPressed -= StartNewRun;
                view.AiRunPressed -= OpenAiCampaignSetup;
                view.AiGenerationPressed -= StartAiRun;
                view.AiGenerationCancelled -= CloseAiCampaignSetup;
                view.ContinuePressed -= ContinueRun;
                view.ForgePressed -= OpenForge;
                view.NodePreviewPressed -= PreviewNode;
                view.NodeEnterPressed -= SelectNode;
                view.RewardPressed -= ChooseReward;
                view.WeaponPressed -= EquipWeapon;
                view.VictoryRewardContinuePressed -= ContinueAfterVictoryReward;
            }

            DetachBattle();
            campaignGenerationCancellation?.Cancel();
            campaignGenerationCancellation?.Dispose();
            generatedWeaponVariants?.Dispose();
        }

        private void OpenForge()
        {
            if (forgeController == null)
            {
                forgeController = gameObject.AddComponent<WeaponForgeController>();
                forgeController.Configure(generatedWeaponVariants, CloseForge);
            }

            view.SetVisible(false);
            forgeController.Show();
        }

        private void CloseForge(string message)
        {
            forgeController.Hide();
            ShowStartScreen(message);
        }

        private void ShowStartScreen(string message = null)
        {
            bool hasStoredRun = archiveStore.HasSave(ContinueSlotId);
            bool canContinue = hasStoredRun && HasCompatibleSave();
            if (string.IsNullOrWhiteSpace(message) && hasStoredRun && !canContinue)
            {
                message = "Der alte Test-Spielstand passt nicht mehr zu dieser Version. " +
                    "Starte einen neuen Run.";
            }

            view.ShowStart(canContinue, message);
        }

        private void StartNewRun()
        {
            DetachBattle();
            UseLatestVariantContent();
            StartRun(blueprint);
        }

        private void OpenAiCampaignSetup()
        {
            view.ShowCampaignSetup(new CampaignGenerationSelection(
                DefaultCampaignTheme,
                CampaignLength.Short,
                CampaignDifficulty.Standard));
        }

        private void CloseAiCampaignSetup()
        {
            ShowStartScreen();
        }

        private async void StartAiRun(CampaignGenerationSelection selection)
        {
            CampaignGenerationRequest request;
            int seed = UnityEngine.Random.Range(0, int.MaxValue);
            try
            {
                request = new CampaignGenerationRequest(
                    "local-campaign-" + seed.ToString(CultureInfo.InvariantCulture),
                    selection.Theme,
                    selection.Length,
                    selection.Difficulty,
                    seed);
            }
            catch (ArgumentException)
            {
                view.ShowCampaignSetup(
                    selection,
                    "Bitte gib ein sichtbares Kampagnenthema ein.");
                return;
            }

            DetachBattle();
            UseLatestVariantContent();
            view.ShowCampaignGeneration(selection);
            campaignGenerationCancellation?.Cancel();
            campaignGenerationCancellation?.Dispose();
            campaignGenerationCancellation = new CancellationTokenSource();

            try
            {
                CampaignGenerationResult result = await campaignGenerator.GenerateAsync(
                    contentCatalog,
                    blueprint,
                    request,
                    campaignGenerationCancellation.Token);
                if (this == null)
                {
                    return;
                }

                if (result.UsedFallback)
                {
                    Debug.LogWarning(
                        "Campaign AI used the validated fallback: " + result.FailureCode + ".");
                    generatedBlueprint = null;
                    StartRun(result.Blueprint);
                    return;
                }

                generatedBlueprint = result.Blueprint;
                string weaponVariantId = generatedWeaponVariants.LatestVariant?.VisualAssetId;
                contentCatalog = CreateContentCatalog(weaponVariantId, generatedBlueprint);
                blueprint = contentCatalog.GetRequiredCampaign(generatedBlueprint.Id);
                StartRun(blueprint);
            }
            catch (OperationCanceledException)
            {
                if (this != null)
                {
                    ShowStartScreen("Die Kampagnengenerierung wurde abgebrochen.");
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (this != null)
                {
                    generatedBlueprint = null;
                    UseLatestVariantContent();
                    StartRun(blueprint);
                }
            }
        }

        private void StartRun(CampaignBlueprint selectedBlueprint)
        {
            selectedNodeId = null;
            service = new CampaignApplicationService(new InMemoryCampaignRunRepository());
            run = service.CreateRun(new CreateCampaignRunRequest(
                RunId,
                selectedBlueprint,
                contentCatalog.CreateCampaignDeck(
                    PrototypeDeckIds.Rain,
                    "campaign-card"),
                CreateStartingWeapons(),
                "campaign-weapon-sword"));
            SaveCampaign(null);
            RenderCurrentPhase();
        }

        private void ContinueRun()
        {
            try
            {
                CampaignArchive archive = archiveStore.Load(ContinueSlotId);
                generatedBlueprint = archive.GeneratedBlueprint;
                string weaponVariantId = generatedBlueprint == null
                    ? archive.Run.ContentVariantId
                    : FindInstalledWeaponVariant(generatedBlueprint);
                contentCatalog = CreateContentCatalog(weaponVariantId, generatedBlueprint);
                blueprint = contentCatalog.GetRequiredCampaign(archive.Run.BlueprintId);
                service = new CampaignApplicationService(new InMemoryCampaignRunRepository());
                run = service.RestoreRun(archive.Run, contentCatalog.RestoreCampaignRun);
                selectedNodeId = null;

                if (run.Phase == CampaignRunPhase.Battle)
                {
                    if (archive.ActiveMatch.Match.Phase == MatchPhase.MatchEnded)
                    {
                        CompleteBattle(DetermineWinner(archive.ActiveMatch));
                    }
                    else
                    {
                        LaunchBattle(archive.ActiveMatch);
                    }

                    return;
                }

                RenderCurrentPhase();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                view.ShowStart(false, "Der Kampagnenstand konnte nicht geladen werden.");
            }
        }

        private bool HasCompatibleSave()
        {
            try
            {
                CampaignArchive archive = archiveStore.Load(ContinueSlotId);
                string weaponVariantId = archive.GeneratedBlueprint == null
                    ? archive.Run.ContentVariantId
                    : FindInstalledWeaponVariant(archive.GeneratedBlueprint);
                GameContentCatalog savedCatalog = CreateContentCatalog(
                    weaponVariantId,
                    archive.GeneratedBlueprint);
                savedCatalog.RestoreCampaignRun(archive.Run);
                if (archive.ActiveMatch != null)
                {
                    savedCatalog.RestoreMatch(archive.ActiveMatch.Match);
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void UseLatestVariantContent()
        {
            UseContentVariant(generatedWeaponVariants.LatestVariant?.VisualAssetId);
        }

        private void UseContentVariant(string visualAssetId)
        {
            contentCatalog = CreateContentCatalog(visualAssetId);
            blueprint = contentCatalog.GetRequiredCampaign(PrototypeCampaignIds.FirstRun);
            generatedBlueprint = null;
        }

        private GameContentCatalog CreateContentCatalog(
            string visualAssetId,
            CampaignBlueprint additionalCampaign = null)
        {
            if (string.IsNullOrWhiteSpace(visualAssetId))
            {
                return UnityGameContentLoader.LoadPrototype(null, additionalCampaign);
            }

            if (!generatedWeaponVariants.TryGetVariant(
                visualAssetId,
                out GeneratedWeaponVariant variant))
            {
                throw new InvalidOperationException(
                    "Generated campaign weapon variant '" + visualAssetId +
                    "' is not installed.");
            }

            return UnityGameContentLoader.LoadPrototype(
                variant.CreateReward(PrototypeCampaignIds.WeaponRewardSlot),
                additionalCampaign);
        }

        private string FindInstalledWeaponVariant(CampaignBlueprint campaign)
        {
            return campaign.Nodes
                .SelectMany(node => node.WeaponRewards)
                .Select(reward => reward.VisualAssetId)
                .FirstOrDefault(visualAssetId =>
                    generatedWeaponVariants.TryGetVariant(visualAssetId, out _));
        }

        private void SelectNode(string nodeId)
        {
            CampaignNodeDefinition node = service.SelectNode(run.RunId, nodeId);
            if (node.Kind == CampaignNodeKind.Reward)
            {
                SaveCampaign(null);
                RenderRewards(node);
                return;
            }

            LaunchBattle(null);
        }

        private void PreviewNode(string nodeId)
        {
            blueprint.GetRequiredNode(nodeId);
            selectedNodeId = nodeId;
            RenderMap();
        }

        private void ChooseReward(string rewardId)
        {
            string instanceId = string.Concat(
                run.RunId,
                "-reward-",
                (run.Deck.Count + run.Weapons.Count + 1)
                    .ToString("D3", CultureInfo.InvariantCulture));
            service.ChooseReward(run.RunId, rewardId, instanceId);
            selectedNodeId = null;
            SaveCampaign(null);
            RenderCurrentPhase();
        }

        private void EquipWeapon(string weaponInstanceId)
        {
            service.EquipWeapon(run.RunId, weaponInstanceId);
            SaveCampaign(null);
            RenderMap();
        }

        private void LaunchBattle(MatchArchive archive)
        {
            view.SetVisible(false);
            CampaignNodeDefinition node = run.GetCurrentNode();
            EncounterDefinition encounter = contentCatalog.GetRequiredEncounter(node.EncounterId);
            battleHost = new GameObject("Campaign Battle");
            battleHost.transform.SetParent(transform, false);
            battleHost.SetActive(false);
            battleController = battleHost.AddComponent<BattlePrototypeController>();
            battleController.ConfigureCampaignBattle(
                contentCatalog,
                run.RunId + ":" + node.Id,
                encounter,
                run.Deck,
                archive);
            WeaponVisualSpec playerWeapon = ResolveWeaponVisual(run.EquippedWeapon);
            battleController.ConfigureWeaponLoadout(new WeaponVisualLoadout(
                playerWeapon,
                WeaponVisualCatalog.ForCharacter(encounter.EnemyCharacterId)));
            battleController.ConfigureWeaponMechanics(
                WeaponMechanicsCatalog.CreateProfile(run.EquippedWeapon),
                WeaponMechanicsCatalog.CreateDefaultProfile(encounter.EnemyCharacterId));
            battleController.ArchiveChanged += SaveActiveBattle;
            battleController.CampaignBattleFinished += CompleteBattle;
            battleHost.SetActive(true);
        }

        private void SaveActiveBattle(MatchArchive archive)
        {
            SaveCampaign(archive);
        }

        private void CompleteBattle(PlayerId winner)
        {
            DetachBattle();
            CampaignRewardResult victoryReward = null;
            if (winner == PlayerId.PlayerOne)
            {
                victoryReward = service.RegisterBattleVictory(run.RunId);
            }
            else
            {
                service.RegisterBattleDefeat(run.RunId);
            }

            selectedNodeId = null;
            SaveCampaign(null);
            if (victoryReward != null)
            {
                view.ShowVictoryReward(
                    CreateStatus(),
                    CreateRewardViewModel(victoryReward));
                return;
            }

            RenderCurrentPhase();
        }

        private void ContinueAfterVictoryReward()
        {
            RenderCurrentPhase();
        }

        private void RenderCurrentPhase()
        {
            switch (run.Phase)
            {
                case CampaignRunPhase.Map:
                    RenderMap();
                    break;
                case CampaignRunPhase.Reward:
                    RenderRewards(run.GetCurrentNode());
                    break;
                case CampaignRunPhase.Completed:
                    view.ShowFinished(
                        CampaignRunSummaryProjection.Build(blueprint, run),
                        CreateStatus());
                    break;
                case CampaignRunPhase.Failed:
                    view.ShowFinished(
                        CampaignRunSummaryProjection.Build(blueprint, run),
                        CreateStatus());
                    break;
                case CampaignRunPhase.Battle:
                    throw new InvalidOperationException(
                        "Battle phase requires an active match archive.");
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void RenderMap()
        {
            IReadOnlyDictionary<string, CampaignRouteNodeState> routeProgress =
                CampaignRouteProgress.Build(blueprint, run);
            var branchChoices = new HashSet<string>(
                blueprint.Nodes
                    .Where(parent => parent.NextNodeIds.Count > 1)
                    .SelectMany(parent => parent.NextNodeIds),
                StringComparer.Ordinal);
            CampaignNodeViewModel[] nodes = blueprint.Nodes.Select(node =>
            {
                CampaignRouteNodeState state = routeProgress[node.Id];
                return new CampaignNodeViewModel(
                    node.Id,
                    NodeTitle(node),
                    RouteLabel(node, branchChoices.Contains(node.Id)) + " · " +
                        RouteStateLabel(state),
                    node.Kind,
                    node.NextNodeIds,
                    state,
                    string.Equals(selectedNodeId, node.Id, StringComparison.Ordinal));
            }).ToArray();
            CampaignWeaponViewModel[] weapons = run.Weapons
                .Select(weapon => new CampaignWeaponViewModel(
                    weapon.InstanceId,
                    weapon.DisplayName,
                    RarityLabel(weapon.Rarity) + " · " +
                        WeaponCombatText.Describe(
                            WeaponMechanicsCatalog.CreateProfile(weapon)),
                    string.Equals(
                        weapon.InstanceId,
                        run.EquippedWeaponInstanceId,
                        StringComparison.Ordinal)))
                .ToArray();
            CampaignNodePreviewViewModel preview = string.IsNullOrWhiteSpace(selectedNodeId)
                ? null
                : CreateNodePreview(
                    blueprint.GetRequiredNode(selectedNodeId),
                    routeProgress[selectedNodeId],
                    branchChoices.Contains(selectedNodeId));
            view.ShowMap(CreateStatus(), nodes, weapons, preview);
        }

        private static string RouteStateLabel(CampaignRouteNodeState state)
        {
            switch (state)
            {
                case CampaignRouteNodeState.Available: return "VERFÜGBAR";
                case CampaignRouteNodeState.Active: return "AKTIV";
                case CampaignRouteNodeState.Completed: return "GEWÄHLTER WEG";
                case CampaignRouteNodeState.Abandoned: return "AUFGEGEBEN";
                default: return "GESPERRT";
            }
        }

        private static CampaignNodePreviewViewModel CreateNodePreview(
            CampaignNodeDefinition node,
            CampaignRouteNodeState state,
            bool branchChoice)
        {
            return new CampaignNodePreviewViewModel(
                node.Id,
                NodeTitle(node),
                NodeTypeLabel(node.Kind) + " · " + RouteLabel(node, branchChoice),
                node.Description,
                RewardHint(node),
                NodeActionLabel(node, branchChoice),
                node.Kind,
                state);
        }

        private static string NodeActionLabel(
            CampaignNodeDefinition node,
            bool branchChoice)
        {
            if (node.Kind == CampaignNodeKind.Reward)
            {
                return "BELOHNUNGEN ANSEHEN";
            }

            if (branchChoice && node.Kind == CampaignNodeKind.Battle)
            {
                return "SICHERE ROUTE WÄHLEN";
            }

            if (branchChoice && node.Kind == CampaignNodeKind.EliteBattle)
            {
                return "RISIKOROUTE WÄHLEN";
            }

            return "KAMPF STARTEN";
        }

        private static string RouteLabel(CampaignNodeDefinition node, bool branchChoice)
        {
            if (branchChoice && node.Kind == CampaignNodeKind.Battle)
            {
                return "SICHERE ROUTE";
            }

            if (branchChoice && node.Kind == CampaignNodeKind.EliteBattle)
            {
                return "RISIKOROUTE";
            }

            return node.Kind == CampaignNodeKind.Reward ? "GEMEINSAMES ZIEL" : "HAUPTROUTE";
        }

        private static string NodeTypeLabel(CampaignNodeKind kind)
        {
            switch (kind)
            {
                case CampaignNodeKind.Battle: return "TYP · KAMPF";
                case CampaignNodeKind.Reward: return "TYP · BELOHNUNG";
                case CampaignNodeKind.EliteBattle: return "TYP · ELITEKAMPF";
                case CampaignNodeKind.BossBattle: return "TYP · BOSSKAMPF";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static string RewardHint(CampaignNodeDefinition node)
        {
            if (node.Kind == CampaignNodeKind.EliteBattle && node.Rewards.Count > 0)
            {
                string bonus = node.Rewards.Single().Kind == CampaignRewardKind.Card
                    ? "KARTE"
                    : "WAFFE";
                return "SIEGBONUS · " + bonus + " AUTOMATISCH";
            }

            if (node.Kind != CampaignNodeKind.Reward)
            {
                return "BELOHNUNG · FORTSCHRITT AUF DER ROUTE";
            }

            string categories = string.Join(
                ", ",
                node.Rewards
                    .Select(reward => reward.Kind == CampaignRewardKind.Card
                        ? "KARTEN"
                        : "WAFFEN")
                    .Distinct()
                    .OrderBy(value => value));
            return "MÖGLICHE BELOHNUNGEN · " + categories;
        }

        private void RenderRewards(CampaignNodeDefinition node)
        {
            CampaignRewardViewModel[] rewards = node.Rewards
                .Select(CreateRewardViewModel)
                .ToArray();
            view.ShowRewards(CreateStatus(), rewards);
        }

        private CampaignRewardViewModel CreateRewardViewModel(
            CampaignRewardDefinition reward)
        {
            if (reward is CampaignCardReward cardReward)
            {
                return CreateCardRewardViewModel(
                    reward.Id,
                    contentCatalog.Cards.GetRequired(cardReward.CardDefinitionId));
            }

            var weaponReward = (CampaignWeaponReward)reward;
            return CreateWeaponRewardViewModel(
                reward.Id,
                weaponReward.DisplayName,
                weaponReward.WeaponClassId,
                weaponReward.Rarity,
                weaponReward.BuildId);
        }

        private CampaignRewardViewModel CreateRewardViewModel(
            CampaignRewardResult reward)
        {
            if (reward.Kind == CampaignRewardKind.Card)
            {
                return CreateCardRewardViewModel(
                    reward.Card.InstanceId,
                    contentCatalog.Cards.GetRequired(reward.Card.DefinitionId));
            }

            return CreateWeaponRewardViewModel(
                reward.Weapon.InstanceId,
                reward.Weapon.DisplayName,
                reward.Weapon.WeaponClassId,
                reward.Weapon.Rarity,
                reward.Weapon.BuildId);
        }

        private static CampaignRewardViewModel CreateCardRewardViewModel(
            string id,
            CardDefinition card)
        {
            return new CampaignRewardViewModel(
                id,
                card.DisplayName,
                card.PlayArea == CardPlayArea.Attack
                    ? "KARTE · " + BattleText.AttackLabel(card.AttackType.Value) +
                        " · " + card.Damage + " Schaden"
                    : "KARTE · " + BattleText.DefenseLabel(
                        card.DefenseType.Value) + " · blockt 1 Angriff",
                CampaignRewardKind.Card);
        }

        private CampaignRewardViewModel CreateWeaponRewardViewModel(
            string id,
            string displayName,
            string weaponClassId,
            CampaignWeaponRarity rarity,
            string buildId)
        {
            WeaponClassDefinition weaponClass = contentCatalog.WeaponClasses.GetRequired(
                new WeaponClassId(weaponClassId));
            WeaponCombatProfile weaponProfile = WeaponMechanicsCatalog.CreateProfile(
                new CampaignWeaponSnapshot(
                    id,
                    weaponClassId,
                    "reward-preview",
                    displayName,
                    rarity,
                    buildId));
            return new CampaignRewardViewModel(
                id,
                displayName,
                RarityLabel(rarity) + " · WAFFE · " +
                    weaponClass.DisplayName + " · " +
                    WeaponCombatText.Describe(weaponProfile) +
                    " · dauerhaft für diesen Run",
                CampaignRewardKind.Weapon);
        }

        private string CreateStatus()
        {
            return "DECK " + run.Deck.Count +
                " · WAFFE " + run.EquippedWeapon.DisplayName.ToUpperInvariant() +
                " · " + (generatedBlueprint == null ? "STANDARD" : "KI-ROUTE") +
                " · FORTSCHRITT " + run.CompletedNodeIds.Count + "/" + blueprint.Nodes.Count;
        }

        private static CampaignWeaponSnapshot[] CreateStartingWeapons()
        {
            WeaponVisualSpec sword = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.OneHandedSword);
            return new[]
            {
                ToCampaignWeapon("campaign-weapon-sword", sword)
            };
        }

        private static CampaignWeaponSnapshot ToCampaignWeapon(
            string instanceId,
            WeaponVisualSpec visual)
        {
            return new CampaignWeaponSnapshot(
                instanceId,
                visual.WeaponClassId.Value,
                visual.Id,
                visual.DisplayName,
                CampaignWeaponRarity.Common);
        }

        private WeaponVisualSpec ResolveWeaponVisual(CampaignWeaponSnapshot weapon)
        {
            if (generatedWeaponVariants != null &&
                generatedWeaponVariants.TryResolve(weapon.VisualAssetId, out WeaponVisualSpec visual))
            {
                return visual;
            }

            var weaponClassId = new WeaponClassId(weapon.WeaponClassId);
            WeaponVisualSpec fallback = WeaponVisualCatalog.ForWeaponClass(weaponClassId);
            if (!string.Equals(fallback.Id, weapon.VisualAssetId, StringComparison.Ordinal))
            {
                Debug.LogWarning(
                    "Weapon visual '" + weapon.VisualAssetId +
                    "' is not loaded; using '" + fallback.Id + "'.");
            }

            return fallback;
        }

        private void SaveCampaign(MatchArchive activeMatch)
        {
            archiveStore.Save(
                ContinueSlotId,
                new CampaignArchive(
                    CampaignArchive.CurrentFormatVersion,
                    service.CreateSnapshot(run.RunId),
                    activeMatch,
                    generatedBlueprint));
        }

        private void DetachBattle()
        {
            if (battleController != null)
            {
                battleController.ArchiveChanged -= SaveActiveBattle;
                battleController.CampaignBattleFinished -= CompleteBattle;
            }

            if (battleHost != null)
            {
                Destroy(battleHost);
            }

            battleController = null;
            battleHost = null;
        }

        private static PlayerId DetermineWinner(MatchArchive archive)
        {
            return archive.Match.PlayerOne.Health > 0
                ? PlayerId.PlayerOne
                : PlayerId.PlayerTwo;
        }

        private static string NodeTitle(CampaignNodeDefinition node)
        {
            switch (node.Kind)
            {
                case CampaignNodeKind.Battle:
                    return "⚔ " + node.DisplayName;
                case CampaignNodeKind.Reward:
                    return "✦ " + node.DisplayName;
                case CampaignNodeKind.EliteBattle:
                    return "◆ " + node.DisplayName;
                case CampaignNodeKind.BossBattle:
                    return "☠ " + node.DisplayName;
                default:
                    return node.DisplayName;
            }
        }

        private static string RarityLabel(CampaignWeaponRarity rarity)
        {
            switch (rarity)
            {
                case CampaignWeaponRarity.Common:
                    return "GEWÖHNLICH";
                case CampaignWeaponRarity.Rare:
                    return "SELTEN";
                case CampaignWeaponRarity.Epic:
                    return "EPISCH";
                case CampaignWeaponRarity.Legendary:
                    return "LEGENDÄR";
                default:
                    throw new ArgumentOutOfRangeException(nameof(rarity));
            }
        }
    }
}
