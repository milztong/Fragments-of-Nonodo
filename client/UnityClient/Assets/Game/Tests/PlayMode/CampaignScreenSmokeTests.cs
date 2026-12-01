using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using StickCardRoguelike.Application;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using StickCardRoguelike.Generation;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StickCardRoguelike.UnityClient.PlayModeTests
{
    public sealed class CampaignScreenSmokeTests
    {
        [UnityTest]
        public IEnumerator CampaignScreen_HidesIncompatibleOldSave()
        {
            yield return DestroyRunningPrototype();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-old-campaign-tests-" + Guid.NewGuid().ToString("N"));
            var store = new UnityCampaignArchiveStore(directory);
            var oldSnapshot = new CampaignRunSnapshot(
                CampaignRunSnapshot.CurrentFormatVersion,
                "old-run",
                PrototypeCampaignIds.FirstRun,
                "prototype-0.1",
                CampaignRunPhase.Map,
                null,
                Array.Empty<string>(),
                new[] { "battle-1" },
                new[]
                {
                    new CardInstanceSnapshot("old-card-001", PrototypeCardIds.StandardLightAttack)
                },
                new[]
                {
                    new CampaignWeaponSnapshot(
                        "old-weapon-001",
                        WeaponClassIds.OneHandedSword.Value,
                        "default.training-sword",
                        "Trainingsschwert")
                },
                "old-weapon-001");
            store.Save(
                "continue",
                new CampaignArchive(CampaignArchive.CurrentFormatVersion, oldSnapshot, null));

            GameObject host = CreateCampaignHost(store);
            yield return null;

            Assert.That(
                Resources.FindObjectsOfTypeAll<GameObject>().Any(item =>
                    item.scene.IsValid() &&
                    item.activeInHierarchy &&
                    item.name == "FORTSETZEN Button"),
                Is.False);
            Assert.That(FindActiveGameObject("NEUER RUN Button"), Is.Not.Null);
            Assert.That(
                Resources.FindObjectsOfTypeAll<Text>().Any(item =>
                    item.gameObject.scene.IsValid() &&
                    item.gameObject.activeInHierarchy &&
                    item.text.Contains("passt nicht mehr")),
                Is.True);

            Object.Destroy(host);
            yield return null;
            Directory.Delete(directory, true);
        }

        [UnityTest]
        public IEnumerator CampaignScreen_StartsRunAndLaunchesFirstBattle()
        {
            yield return DestroyRunningPrototype();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-campaign-screen-tests-" + Guid.NewGuid().ToString("N"));
            var store = new UnityCampaignArchiveStore(directory);
            GameObject host = CreateCampaignHost(store);
            yield return null;

            FindActiveGameObject("NEUER RUN Button").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(FindActiveText("KAMPAGNENKARTE"), Is.Not.Null);
            Assert.That(FindActiveGameObject("Campaign Route Map"), Is.Not.Null);
            Assert.That(
                FindActiveGameObject("Campaign Panel").GetComponent<ScrollRect>(),
                Is.Not.Null);
            Assert.That(
                Resources.FindObjectsOfTypeAll<GameObject>().Count(item =>
                    item.scene.IsValid() &&
                    item.activeInHierarchy &&
                    item.name == "Route Connection"),
                Is.GreaterThan(0));
            Assert.That(
                FindActiveText(
                    "⚔ Dunkler Lehrling\nHAUPTROUTE · VERFÜGBAR"),
                Is.Not.Null);
            GameObject lockedBoss = Resources.FindObjectsOfTypeAll<GameObject>()
                .Single(item =>
                    item.scene.IsValid() &&
                    item.activeInHierarchy &&
                    item.name.EndsWith("Meister der Finsternis Button", StringComparison.Ordinal));
            lockedBoss.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(
                FindActiveGameObject("Enter Campaign Node Button")
                    .GetComponent<Button>()
                    .interactable,
                Is.False);
            Assert.That(store.Load("continue").Run.Phase, Is.EqualTo(CampaignRunPhase.Map));

            GameObject firstBattle = Resources.FindObjectsOfTypeAll<GameObject>()
                .Single(item =>
                    item.scene.IsValid() &&
                    item.activeInHierarchy &&
                    item.name.EndsWith("Dunkler Lehrling Button", StringComparison.Ordinal));
            Assert.That(firstBattle.GetComponent<Button>().interactable, Is.True);

            firstBattle.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(GameObject.Find("Mobile Battle Canvas"), Is.Null);
            Assert.That(FindActiveGameObject("Node Preview Card"), Is.Not.Null);
            Assert.That(FindActiveText("⚔ Dunkler Lehrling"), Is.Not.Null);
            Assert.That(
                FindActiveText(
                    "TYP · KAMPF · HAUPTROUTE\n" +
                    "Ein junger Magier bewacht den Eingang in die verdunkelten Ruinen.\n" +
                    "BELOHNUNG · FORTSCHRITT AUF DER ROUTE"),
                Is.Not.Null);
            FindActiveGameObject("Enter Campaign Node Button")
                .GetComponent<Button>()
                .onClick.Invoke();
            yield return null;

            Assert.That(GameObject.Find("Mobile Battle Canvas"), Is.Not.Null);
            Assert.That(store.HasSave("continue"), Is.True);
            Assert.That(store.Load("continue").Run.Phase, Is.EqualTo(CampaignRunPhase.Battle));
            Assert.That(store.Load("continue").ActiveMatch, Is.Not.Null);

            Object.Destroy(host);
            yield return null;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        [UnityTest]
        public IEnumerator CampaignScreen_ShowsEliteVictoryRewardBeforeReturningToRoute()
        {
            yield return DestroyRunningPrototype();

            var host = new GameObject("Campaign Reward Reveal Test");
            CampaignScreenView view = host.AddComponent<CampaignScreenView>();
            yield return null;
            bool continued = false;
            view.VictoryRewardContinuePressed += () => continued = true;

            view.ShowVictoryReward(
                "DECK 6 · FORTSCHRITT 2/5",
                new CampaignRewardViewModel(
                    "elite-bonus",
                    "Bonus-Klinge",
                    "SELTEN · WAFFE · Großschwert",
                    CampaignRewardKind.Weapon));
            yield return null;

            Assert.That(FindActiveText("ELITE-SIEG"), Is.Not.Null);
            Assert.That(FindActiveText("RISIKO BELOHNT"), Is.Not.Null);
            Assert.That(
                FindActiveText("Bonus-Klinge\nSELTEN · WAFFE · Großschwert"),
                Is.Not.Null);
            Assert.That(FindActiveText("⚔"), Is.Not.Null);
            Assert.That(
                FindActiveGameObject("Victory Reward Card").transform.localScale.x,
                Is.GreaterThan(0.7f));
            FindActiveGameObject("Continue Victory Reward Button")
                .GetComponent<Button>()
                .onClick.Invoke();
            Assert.That(continued, Is.True);

            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CampaignScreen_ShowsTheFinishedRunSummary()
        {
            yield return DestroyRunningPrototype();

            var host = new GameObject("Campaign Run Summary Test");
            CampaignScreenView view = host.AddComponent<CampaignScreenView>();
            yield return null;
            bool newRunPressed = false;
            view.NewRunPressed += () => newRunPressed = true;

            view.ShowFinished(
                new CampaignRunSummaryViewModel(
                    false,
                    1,
                    7,
                    1,
                    "Mondklinge",
                    new[]
                    {
                        new CampaignRunSummaryStepViewModel(
                            "Dunkler Lehrling",
                            CampaignNodeKind.Battle,
                            true),
                        new CampaignRunSummaryStepViewModel(
                            "Meister der Finsternis",
                            CampaignNodeKind.BossBattle,
                            false)
                    }),
                "DECK 7 · WAFFE MONDKLINGE");
            yield return null;

            Assert.That(FindActiveText("RUN BEENDET"), Is.Not.Null);
            Assert.That(FindActiveText("ABGESCHLOSSEN\n1 KNOTEN"), Is.Not.Null);
            Assert.That(FindActiveText("DECK\n7 KARTEN"), Is.Not.Null);
            Assert.That(FindActiveText("ARSENAL\n1 WAFFE"), Is.Not.Null);
            Assert.That(FindActiveText("AUSGERÜSTET\nMONDKLINGE"), Is.Not.Null);
            Assert.That(
                FindActiveText("✓ Dunkler Lehrling\nKAMPF · ABGESCHLOSSEN"),
                Is.Not.Null);
            Assert.That(
                FindActiveText(
                    "╳ Meister der Finsternis\nBOSSKAMPF · NICHT GESCHAFFT"),
                Is.Not.Null);
            Assert.That(FindActiveGameObject("Run Summary Stats"), Is.Not.Null);
            FindActiveGameObject("NEUER RUN Button").GetComponent<Button>().onClick.Invoke();
            Assert.That(newRunPressed, Is.True);

            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CampaignScreen_DistinguishesChosenAndAbandonedRoutes()
        {
            yield return DestroyRunningPrototype();

            var host = new GameObject("Campaign Route History Test");
            CampaignScreenView view = host.AddComponent<CampaignScreenView>();
            yield return null;
            CampaignWeaponViewModel[] weapons =
            {
                new CampaignWeaponViewModel("weapon-1", "Klinge Eins", "GEWÖHNLICH", true),
                new CampaignWeaponViewModel("weapon-2", "Klinge Zwei", "SELTEN", false),
                new CampaignWeaponViewModel("weapon-3", "Klinge Drei", "EPISCH", false),
                new CampaignWeaponViewModel("weapon-4", "Klinge Vier", "LEGENDÄR", false)
            };
            view.ShowMap(
                "TESTROUTE",
                new[]
                {
                    RouteNode("start", "Start", new[] { "safe", "risky" },
                        CampaignRouteNodeState.Completed),
                    RouteNode("safe", "Sicher", new[] { "merge" },
                        CampaignRouteNodeState.Available),
                    RouteNode("risky", "Risiko", new[] { "merge" },
                        CampaignRouteNodeState.Available),
                    RouteNode("merge", "Ziel", Array.Empty<string>(),
                        CampaignRouteNodeState.Locked)
                },
                weapons,
                null);
            yield return null;
            Canvas.ForceUpdateCanvases();
            float initialScrollY = FindActiveGameObject("Campaign Content")
                .GetComponent<RectTransform>()
                .anchoredPosition.y;

            view.ShowMap(
                "TESTROUTE",
                new[]
                {
                    RouteNode("start", "Start", new[] { "safe", "risky" },
                        CampaignRouteNodeState.Completed),
                    RouteNode("safe", "Sicher", new[] { "merge" },
                        CampaignRouteNodeState.Completed),
                    RouteNode("risky", "Risiko", new[] { "merge" },
                        CampaignRouteNodeState.Abandoned),
                    RouteNode("merge", "Ziel", Array.Empty<string>(),
                        CampaignRouteNodeState.Available)
                },
                weapons,
                null);
            yield return new WaitForSecondsRealtime(1f);

            Assert.That(FindActiveText("✓ Sicher\nTEST · GEWÄHLTER WEG"), Is.Not.Null);
            Assert.That(FindActiveText("╳ Risiko\nTEST · AUFGEGEBEN"), Is.Not.Null);
            Assert.That(FindActiveText("● VERFÜGBAR"), Is.Not.Null);
            Assert.That(FindActiveText("✓ GEWÄHLTER WEG"), Is.Not.Null);
            Assert.That(FindActiveText("○ GESPERRT"), Is.Not.Null);
            Assert.That(FindActiveText("╳ AUFGEGEBEN"), Is.Not.Null);
            Assert.That(
                Resources.FindObjectsOfTypeAll<GameObject>().Any(item =>
                    item.scene.IsValid() &&
                    item.activeInHierarchy &&
                    item.name == "Chosen Route Connection"),
                Is.True);
            Assert.That(
                FindActiveGameObject("Campaign Content")
                    .GetComponent<RectTransform>()
                    .anchoredPosition.y,
                Is.GreaterThan(initialScrollY));
            Assert.That(
                FindActiveGameObject("Sicher Button").GetComponent<Image>().color,
                Is.Not.EqualTo(
                    FindActiveGameObject("Risiko Button").GetComponent<Image>().color));
            Assert.That(
                Resources.FindObjectsOfTypeAll<GameObject>().Any(item =>
                    item.scene.IsValid() &&
                    item.activeInHierarchy &&
                    item.name == "Abandoned Route Connection"),
                Is.True);

            view.ShowMap(
                "TESTROUTE",
                new[]
                {
                    RouteNode("start", "Start", new[] { "safe", "risky" },
                        CampaignRouteNodeState.Completed),
                    RouteNode("safe", "Sicher", new[] { "merge" },
                        CampaignRouteNodeState.Completed),
                    RouteNode("risky", "Risiko", new[] { "merge" },
                        CampaignRouteNodeState.Abandoned),
                    RouteNode("merge", "Ziel", Array.Empty<string>(),
                        CampaignRouteNodeState.Available)
                },
                weapons,
                new CampaignNodePreviewViewModel(
                    "risky",
                    "Risiko",
                    "TYP · ELITEKAMPF",
                    "Der nicht gewählte Zweig.",
                    "SIEGBONUS · KARTE AUTOMATISCH",
                    "KAMPF STARTEN",
                    CampaignNodeKind.EliteBattle,
                    CampaignRouteNodeState.Abandoned));
            yield return null;

            Assert.That(FindActiveText("ROUTE AUFGEGEBEN"), Is.Not.Null);
            Assert.That(
                FindActiveGameObject("Enter Campaign Node Button")
                    .GetComponent<Button>()
                    .interactable,
                Is.False);
            Assert.That(
                FindActiveGameObject("Sicher Button").transform.localScale,
                Is.EqualTo(Vector3.one));

            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CampaignScreen_GeneratedRunPersistsAndCanContinue()
        {
            yield return DestroyRunningPrototype();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-ai-campaign-tests-" + Guid.NewGuid().ToString("N"));
            var store = new UnityCampaignArchiveStore(directory);
            GameObject host = CreateCampaignHost(store, new SuccessfulCampaignGenerator());
            yield return null;

            FindActiveGameObject("KI-KAMPAGNE Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            FindActiveGameObject("GENERIEREN Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            Assert.That(FindActiveText("KAMPAGNENKARTE"), Is.Not.Null);
            Assert.That(
                Resources.FindObjectsOfTypeAll<Text>().Any(text =>
                    text.gameObject.scene.IsValid() &&
                    text.gameObject.activeInHierarchy &&
                    text.text.Contains("KI-ROUTE")),
                Is.True);
            CampaignArchive archive = store.Load("continue");
            Assert.That(archive.GeneratedBlueprint, Is.Not.Null);
            Assert.That(archive.Run.BlueprintId, Is.EqualTo("generated.ui-test"));
            Assert.That(
                archive.GeneratedBlueprint.GetRequiredNode("battle-1").NextNodeIds,
                Is.EquivalentTo(new[] { "safe-1", "risky-1" }));
            FindActiveGameObject("◆ Verfluchter Aufstieg Button")
                .GetComponent<Button>()
                .onClick.Invoke();
            yield return null;
            Assert.That(
                FindActiveText(
                    "TYP · ELITEKAMPF · RISIKOROUTE\n" +
                    "Ein gefährlicher Elitegegner bewacht den lohnenden Umweg.\n" +
                    "SIEGBONUS · KARTE AUTOMATISCH"),
                Is.Not.Null);
            Assert.That(FindActiveText("NOCH NICHT VERFÜGBAR"), Is.Not.Null);

            Object.Destroy(host);
            yield return null;
            host = CreateCampaignHost(store);
            yield return null;
            FindActiveGameObject("FORTSETZEN Button").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(FindActiveText("KAMPAGNENKARTE"), Is.Not.Null);
            Assert.That(store.Load("continue").GeneratedBlueprint.Id,
                Is.EqualTo("generated.ui-test"));
            Assert.That(
                store.Load("continue").GeneratedBlueprint
                    .GetRequiredNode("battle-1").NextNodeIds,
                Has.Count.EqualTo(2));

            Object.Destroy(host);
            yield return null;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        [UnityTest]
        public IEnumerator CampaignScreen_FailedGenerationStartsValidatedFallback()
        {
            yield return DestroyRunningPrototype();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-ai-fallback-tests-" + Guid.NewGuid().ToString("N"));
            var store = new UnityCampaignArchiveStore(directory);
            GameObject host = CreateCampaignHost(store, new FallbackCampaignGenerator());
            yield return null;

            FindActiveGameObject("KI-KAMPAGNE Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            FindActiveGameObject("GENERIEREN Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            Assert.That(FindActiveText("KAMPAGNENKARTE"), Is.Not.Null);
            CampaignArchive archive = store.Load("continue");
            Assert.That(archive.GeneratedBlueprint, Is.Null);
            Assert.That(archive.Run.BlueprintId, Is.EqualTo(PrototypeCampaignIds.FirstRun));

            Object.Destroy(host);
            yield return null;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        [UnityTest]
        public IEnumerator CampaignScreen_ForwardsSelectedGenerationOptions()
        {
            yield return DestroyRunningPrototype();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-ai-options-tests-" + Guid.NewGuid().ToString("N"));
            var store = new UnityCampaignArchiveStore(directory);
            var generator = new CapturingCampaignGenerator();
            GameObject host = CreateCampaignHost(store, generator);
            yield return null;

            FindActiveGameObject("KI-KAMPAGNE Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            InputField theme = FindActiveGameObject("Campaign Theme Input")
                .GetComponent<InputField>();
            theme.text = "Verlorene Sonnenzitadelle";
            FindActiveGameObject("Campaign Length Button").GetComponent<Button>().onClick.Invoke();
            FindActiveGameObject("Campaign Difficulty Button").GetComponent<Button>().onClick.Invoke();
            FindActiveGameObject("GENERIEREN Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            Assert.That(generator.Request, Is.Not.Null);
            Assert.That(generator.Request.Theme, Is.EqualTo("Verlorene Sonnenzitadelle"));
            Assert.That(generator.Request.Length, Is.EqualTo(CampaignLength.Standard));
            Assert.That(generator.Request.Difficulty, Is.EqualTo(CampaignDifficulty.Brutal));

            Object.Destroy(host);
            yield return null;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        [UnityTest]
        public IEnumerator CampaignScreen_RejectsEmptyThemeBeforeGeneration()
        {
            yield return DestroyRunningPrototype();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-ai-validation-tests-" + Guid.NewGuid().ToString("N"));
            var store = new UnityCampaignArchiveStore(directory);
            var generator = new CapturingCampaignGenerator();
            GameObject host = CreateCampaignHost(store, generator);
            yield return null;

            FindActiveGameObject("KI-KAMPAGNE Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            FindActiveGameObject("Campaign Theme Input").GetComponent<InputField>().text = "   ";
            FindActiveGameObject("GENERIEREN Button").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(generator.Request, Is.Null);
            Assert.That(FindActiveText("Bitte gib ein sichtbares Kampagnenthema ein."), Is.Not.Null);
            Assert.That(FindActiveGameObject("Campaign Theme Input"), Is.Not.Null);
            Assert.That(store.HasSave("continue"), Is.False);

            Object.Destroy(host);
            yield return null;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        [UnityTest]
        public IEnumerator CampaignScreen_OpensWeaponForgeAndReturnsWithoutChangingRun()
        {
            yield return DestroyRunningPrototype();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-forge-screen-tests-" + Guid.NewGuid().ToString("N"));
            var store = new UnityCampaignArchiveStore(directory);
            GameObject host = CreateCampaignHost(store);
            yield return null;

            FindActiveGameObject("KI-WAFFENSCHMIEDE Button")
                .GetComponent<Button>()
                .onClick.Invoke();
            yield return null;

            Assert.That(FindActiveText("KI-WAFFENSCHMIEDE"), Is.Not.Null);
            Assert.That(FindActiveText("WAFFENKLASSE\nEINHANDSCHWERT"), Is.Not.Null);
            Assert.That(FindActiveText("BUILD · KRAFT\n+2 SCHADEN PRO TREFFER"), Is.Not.Null);
            Assert.That(store.HasSave("continue"), Is.False);

            FindActiveGameObject("Weapon Class Button")
                .GetComponent<Button>()
                .onClick.Invoke();
            yield return null;

            Assert.That(FindActiveText("WAFFENKLASSE\nGROSSSCHWERT"), Is.Not.Null);
            FindActiveGameObject("Build Button")
                .GetComponent<Button>()
                .onClick.Invoke();
            yield return null;

            Assert.That(FindActiveText("BUILD · KRIT\nJEDER 3. TREFFER +4"), Is.Not.Null);
            FindActiveGameObject("ZURÜCK Button").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(FindActiveGameObject("NEUER RUN Button"), Is.Not.Null);
            Assert.That(store.HasSave("continue"), Is.False);

            Object.Destroy(host);
            yield return null;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        [UnityTest]
        public IEnumerator CampaignScreen_WeaponRewardCanBeEquippedAndUsed()
        {
            yield return DestroyRunningPrototype();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-weapon-inventory-tests-" + Guid.NewGuid().ToString("N"));
            var store = new UnityCampaignArchiveStore(directory);
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            CampaignBlueprint blueprint = catalog.GetRequiredCampaign(
                PrototypeCampaignIds.FirstRun);
            CampaignRun rewardRun = CampaignRun.Start(
                "prototype-run",
                blueprint,
                catalog.CreateCampaignDeck(PrototypeDeckIds.Standard, "campaign-card"),
                new[]
                {
                    new CampaignWeaponSnapshot(
                        "campaign-weapon-sword",
                        WeaponClassIds.OneHandedSword.Value,
                        "default.training-sword",
                        "Trainingsschwert")
                },
                "campaign-weapon-sword");
            rewardRun.SelectNode("battle-1");
            rewardRun.RegisterBattleVictory();
            rewardRun.SelectNode("reward-1");
            store.Save(
                "continue",
                new CampaignArchive(
                    CampaignArchive.CurrentFormatVersion,
                    rewardRun.CreateSnapshot(),
                    null));
            GameObject host = CreateCampaignHost(store);
            yield return null;

            FindActiveGameObject("FORTSETZEN Button").GetComponent<Button>().onClick.Invoke();
            yield return null;

            FindActiveGameObject("Runen-Grossschwert Button")
                .GetComponent<Button>()
                .onClick.Invoke();
            yield return null;

            CampaignArchive rewardArchive = store.Load("continue");
            Assert.That(rewardArchive.Run.Weapons, Has.Count.EqualTo(2));
            Assert.That(
                rewardArchive.Run.Weapons.Any(weapon =>
                    weapon.DisplayName == "Runen-Grossschwert" &&
                    weapon.VisualAssetId == "default.prototype-greatsword" &&
                    weapon.Rarity == CampaignWeaponRarity.Rare),
                Is.True);

            FindActiveGameObject("AUSRÜSTEN · Runen-Grossschwert Button")
                .GetComponent<Button>()
                .onClick.Invoke();
            yield return null;

            CampaignArchive equippedArchive = store.Load("continue");
            Assert.That(
                equippedArchive.Run.EquippedWeaponInstanceId,
                Is.EqualTo("prototype-run-reward-022"));
            Assert.That(
                equippedArchive.Run.EquippedWeapon.VisualAssetId,
                Is.EqualTo("default.prototype-greatsword"));
            Assert.That(
                FindActiveGameObject("AUSGERÜSTET · Runen-Grossschwert Button"),
                Is.Not.Null);

            GameObject nextBattle = Resources.FindObjectsOfTypeAll<GameObject>()
                .Single(item =>
                    item.scene.IsValid() &&
                    item.activeInHierarchy &&
                    item.name.EndsWith("Schattenstratege Button", StringComparison.Ordinal));
            nextBattle.GetComponent<Button>().onClick.Invoke();
            yield return null;
            FindActiveGameObject("Enter Campaign Node Button")
                .GetComponent<Button>()
                .onClick.Invoke();
            yield return null;

            BattlePrototypeController battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            Assert.That(battle, Is.Not.Null);
            CombatPresentationController presentation = battle.GetComponent<CombatPresentationController>();
            Assert.That(presentation, Is.Not.Null);
            presentation.Play(
                CombatPreviewScenarioFactory.Create(
                    CharacterId.Rain,
                    CombatPreviewScenario.LightAttack).Sequence);
            yield return null;
            Assert.That(
                Resources.FindObjectsOfTypeAll<SpriteRenderer>().Any(item =>
                    item.gameObject.scene.IsValid() &&
                    item.gameObject.activeInHierarchy &&
                    item.name == "Weapon Sprite" &&
                    Mathf.Approximately(item.color.r, 0.72f) &&
                    Mathf.Approximately(item.color.g, 0.82f)),
                Is.True);

            presentation.StopSequence();
            Object.Destroy(host);
            yield return null;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        private static GameObject CreateCampaignHost(UnityCampaignArchiveStore store)
        {
            return CreateCampaignHost(store, null);
        }

        private static GameObject CreateCampaignHost(
            UnityCampaignArchiveStore store,
            ICampaignBlueprintGenerator generator)
        {
            var host = new GameObject("Campaign Screen Smoke Test");
            host.SetActive(false);
            CampaignPrototypeController controller = host.AddComponent<CampaignPrototypeController>();
            controller.ConfigureArchiveStore(store);
            if (generator != null)
            {
                controller.ConfigureCampaignGenerator(generator);
            }
            host.SetActive(true);
            return host;
        }

        private static CampaignNodeViewModel RouteNode(
            string id,
            string title,
            string[] nextNodeIds,
            CampaignRouteNodeState state)
        {
            return new CampaignNodeViewModel(
                id,
                title,
                "TEST · " + (state == CampaignRouteNodeState.Completed
                    ? "GEWÄHLTER WEG"
                    : state == CampaignRouteNodeState.Abandoned
                        ? "AUFGEGEBEN"
                        : "VERFÜGBAR"),
                CampaignNodeKind.Battle,
                nextNodeIds,
                state,
                false);
        }

        private sealed class SuccessfulCampaignGenerator : ICampaignBlueprintGenerator
        {
            public Task<CampaignGenerationResult> GenerateAsync(
                GameContentCatalog catalog,
                CampaignBlueprint fallback,
                CampaignGenerationRequest request,
                CancellationToken cancellationToken)
            {
                CampaignNodeDefinition opening = fallback.GetRequiredNode("battle-1");
                CampaignNodeDefinition second = fallback.GetRequiredNode("battle-2");
                CampaignNodeDefinition elite = fallback.GetRequiredNode("elite-1");
                CampaignNodeDefinition reward = fallback.GetRequiredNode("reward-1");
                CampaignNodeDefinition boss = fallback.GetRequiredNode("boss-1");
                CampaignCardReward bonusTemplate = reward.CardRewards.First();
                CampaignNodeDefinition[] nodes =
                {
                    new CampaignNodeDefinition(
                        opening.Id,
                        opening.DisplayName,
                        opening.Description,
                        opening.Kind,
                        opening.EncounterId,
                        new[] { "safe-1", "risky-1" }),
                    new CampaignNodeDefinition(
                        "safe-1",
                        "Sicherer Durchgang",
                        "Ein berechenbarer Gegner versperrt den direkten Weg.",
                        CampaignNodeKind.Battle,
                        second.EncounterId,
                        new[] { reward.Id }),
                    new CampaignNodeDefinition(
                        "risky-1",
                        "Verfluchter Aufstieg",
                        "Ein gefährlicher Elitegegner bewacht den lohnenden Umweg.",
                        CampaignNodeKind.EliteBattle,
                        elite.EncounterId,
                        new[] { reward.Id },
                        new CampaignRewardDefinition[]
                        {
                            new CampaignCardReward("elite-bonus", bonusTemplate.CardDefinitionId)
                        }),
                    new CampaignNodeDefinition(
                        reward.Id,
                        reward.DisplayName,
                        reward.Description,
                        reward.Kind,
                        reward.EncounterId,
                        new[] { boss.Id },
                        reward.Rewards),
                    new CampaignNodeDefinition(
                        boss.Id,
                        boss.DisplayName,
                        boss.Description,
                        boss.Kind,
                        boss.EncounterId,
                        Array.Empty<string>())
                };
                var generated = new CampaignBlueprint(
                    "generated.ui-test",
                    catalog.Version,
                    nodes,
                    fallback.EntryNodeIds,
                    "campaign.ui-test");
                return Task.FromResult(new CampaignGenerationResult(
                    generated,
                    CampaignGenerationSource.Generated,
                    CampaignGenerationFailureCode.None,
                    1,
                    "test",
                    "test",
                    "test-request"));
            }

        }

        private sealed class FallbackCampaignGenerator : ICampaignBlueprintGenerator
        {
            public Task<CampaignGenerationResult> GenerateAsync(
                GameContentCatalog catalog,
                CampaignBlueprint fallback,
                CampaignGenerationRequest request,
                CancellationToken cancellationToken)
            {
                return Task.FromResult(new CampaignGenerationResult(
                    fallback,
                    CampaignGenerationSource.Fallback,
                    CampaignGenerationFailureCode.ProviderFailure,
                    1));
            }
        }

        private sealed class CapturingCampaignGenerator : ICampaignBlueprintGenerator
        {
            public CampaignGenerationRequest Request { get; private set; }

            public Task<CampaignGenerationResult> GenerateAsync(
                GameContentCatalog catalog,
                CampaignBlueprint fallback,
                CampaignGenerationRequest request,
                CancellationToken cancellationToken)
            {
                Request = request;
                return Task.FromResult(new CampaignGenerationResult(
                    fallback,
                    CampaignGenerationSource.Fallback,
                    CampaignGenerationFailureCode.ProviderFailure,
                    1));
            }
        }

        private static IEnumerator DestroyRunningPrototype()
        {
            CampaignPrototypeController existingCampaign =
                Object.FindFirstObjectByType<CampaignPrototypeController>();
            if (existingCampaign != null)
            {
                Object.Destroy(existingCampaign.gameObject);
            }

            BattlePrototypeController existingBattle =
                Object.FindFirstObjectByType<BattlePrototypeController>();
            if (existingBattle != null)
            {
                Object.Destroy(existingBattle.gameObject);
            }

            yield return null;
        }

        private static GameObject FindActiveGameObject(string name)
        {
            return Resources.FindObjectsOfTypeAll<GameObject>()
                .Single(item => item.scene.IsValid() && item.activeInHierarchy && item.name == name);
        }

        private static Text FindActiveText(string value)
        {
            return Resources.FindObjectsOfTypeAll<Text>()
                .Single(item =>
                    item.gameObject.scene.IsValid() &&
                    item.gameObject.activeInHierarchy &&
                    item.text == value);
        }
    }
}
