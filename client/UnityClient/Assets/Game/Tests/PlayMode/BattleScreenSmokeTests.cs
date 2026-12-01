using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Application;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StickCardRoguelike.UnityClient.PlayModeTests
{
    public sealed class BattleScreenSmokeTests
    {
        [UnityTest]
        public IEnumerator BattleScreen_ShowsEncounterIdentity()
        {
            var host = new GameObject("Boss Phase Banner Test");
            BattleScreenView view = host.AddComponent<BattleScreenView>();
            yield return null;

            view.ConfigureFighters(
                CharacterId.Rain,
                CharacterId.Rain,
                "Verfluchter Schwertkämpfer");
            Assert.That(
                Resources.FindObjectsOfTypeAll<Text>().Any(item =>
                    item.gameObject.scene.IsValid() &&
                    item.gameObject.activeInHierarchy &&
                    item.text == "VERFLUCHTER SCHWERTKÄMPFER"),
                Is.True);

            Object.Destroy(host);
        }

        [UnityTest]
        public IEnumerator CombatAnimationDirector_PlaysBossPhaseTransformationOnCombatStage()
        {
            var host = new GameObject("Boss Phase Transformation Test");
            CombatAnimationDirector director = host.AddComponent<CombatAnimationDirector>();
            director.ConfigureFighters(CharacterId.Rain, CharacterId.Lasswell);
            director.SetPlaybackSpeed(3f);

            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            EncounterDefinition boss = catalog.GetRequiredEncounter(PrototypeEncounterIds.BossBattle);
            EncounterPhaseTransition transition = EncounterPhaseTransitionCatalog.Create(
                boss,
                boss.GetPhase(50));

            yield return director.BeginSequence(BattleRules.StartingHealth, 50);
            yield return director.PlayPhaseTransition(transition);

            GameObject overlay = GameObject.Find("Combat Animation Screen");
            Assert.That(overlay, Is.Not.Null);
            Assert.That(overlay.activeInHierarchy, Is.True);
            Assert.That(GameObject.Find("Encounter Phase Veil"), Is.Not.Null);
            Assert.That(GameObject.Find("Phase Aura"), Is.Not.Null);
            Assert.That(
                Resources.FindObjectsOfTypeAll<Text>().Any(item =>
                    item.gameObject.scene.IsValid() &&
                    item.gameObject.activeInHierarchy &&
                    item.text == "PHASENWECHSEL"),
                Is.True);
            Assert.That(
                Resources.FindObjectsOfTypeAll<Text>().Any(item =>
                    item.gameObject.scene.IsValid() &&
                    item.gameObject.activeInHierarchy &&
                    item.text == "ENTFESSELTE FINSTERNIS"),
                Is.True);

            yield return director.EndSequence();
            Assert.That(overlay.activeInHierarchy, Is.False);

            yield return director.BeginSequence(BattleRules.StartingHealth, 50);
            Assert.That(
                Resources.FindObjectsOfTypeAll<Image>()
                    .Where(item => item.name == "Phase Aura" && item.gameObject.activeInHierarchy)
                    .Max(item => item.color.a),
                Is.GreaterThan(0.1f));

            CombatBeat bossAttack = CreateCounterSequence().Beats
                .First(item => item.Choreography.Attacker == PlayerId.PlayerTwo);
            yield return director.Play(bossAttack, null);
            Assert.That(
                Resources.FindObjectsOfTypeAll<Text>().Any(item =>
                    item.gameObject.scene.IsValid() &&
                    item.gameObject.name == "Combat Action Text" &&
                    item.text.StartsWith("Finsterer Kollaps", StringComparison.Ordinal)),
                Is.True);

            yield return director.EndSequence();
            Object.Destroy(host);
        }

        [UnityTest]
        public IEnumerator BattleScreen_CreatesMobileCanvasAndTouchControls()
        {
            BattlePrototypeController existing = Object.FindFirstObjectByType<BattlePrototypeController>();
            GameObject host = existing == null ? new GameObject("Battle Screen Smoke Test") : existing.gameObject;
            if (existing == null)
            {
                host.AddComponent<BattlePrototypeController>();
            }

            yield return null;

            BattleScreenView battleView = host.GetComponent<BattleScreenView>();
            battleView.ApplyPresentationMode(BattleScreenPresentationMode.Planning);
            Canvas.ForceUpdateCanvases();

            GameObject canvas = GameObject.Find("Mobile Battle Canvas");
            Assert.That(canvas, Is.Not.Null);
            Assert.That(GameObject.Find("Player Plan"), Is.Not.Null);
            Assert.That(GameObject.Find("Action Tray"), Is.Not.Null);
            GameObject battleStage = FindLoadedGameObject("Battle Stage");
            GameObject enemyAttackRow = FindLoadedGameObject("Opponent")
                .transform.Find("ANGRIFF Row").gameObject;
            Assert.That(battleStage, Is.Not.Null);
            Assert.That(battleStage.activeSelf, Is.False);
            Assert.That(enemyAttackRow.activeSelf, Is.False);
            Assert.That(
                canvas.GetComponent<CanvasScaler>().referenceResolution,
                Is.EqualTo(new Vector2(1280f, 720f)));
            Assert.That(
                GameObject.Find("Player Plan").transform.Find("ANGRIFF Row")
                    .GetComponent<LayoutElement>().preferredHeight,
                Is.GreaterThanOrEqualTo(64f));
            Assert.That(GameObject.Find("ANIMATION LAB Button"), Is.Not.Null);
            Text weaponTitle = FindLoadedGameObject("RAIN Weapon Title").GetComponent<Text>();
            Text weaponDetail = FindLoadedGameObject("RAIN Weapon Detail").GetComponent<Text>();
            Assert.That(weaponTitle.text, Does.StartWith("WAFFE · "));
            Assert.That(weaponDetail.text, Does.Contain("SCHADEN"));
            Assert.That(weaponDetail.text, Does.Contain("SYNERGIE WUCHT"));
            Assert.That(
                Resources.FindObjectsOfTypeAll<Text>().Any(item =>
                    item.gameObject.scene.IsValid() &&
                    item.gameObject.activeInHierarchy &&
                    (item.text.Contains("PRÄZISION") ||
                     item.text.Contains("WUCHT") ||
                     item.text.Contains("MEHRSCHLAG") ||
                     item.text.Contains("TOXISCH") ||
                     item.text.Contains("VAMPIRISCH") ||
                     item.text.Contains("ERHOLUNG"))),
                Is.True);
            Assert.That(
                Resources.FindObjectsOfTypeAll<GameObject>()
                    .Any(item => item.name == "FORTSETZEN Button"),
                Is.True);

            Assert.That(battleView.PresentationMode, Is.EqualTo(BattleScreenPresentationMode.Planning));
            battleView.ApplyPresentationMode(BattleScreenPresentationMode.Resolution);
            Assert.That(battleStage.activeSelf, Is.True);
            Assert.That(GameObject.Find("Player Plan"), Is.Null);
            Assert.That(GameObject.Find("Action Tray"), Is.Null);
            battleView.ApplyPresentationMode(BattleScreenPresentationMode.Planning);

            if (existing == null)
            {
                Object.Destroy(host);
            }
        }

        [UnityTest]
        public IEnumerator BattleScreen_PlanningLayoutFitsSmallLandscapeReference()
        {
            BattleScreenView existingView = Object.FindFirstObjectByType<BattleScreenView>();
            if (existingView != null)
            {
                Object.Destroy(existingView.gameObject);
                yield return null;
            }

            int previousWidth = Screen.width;
            int previousHeight = Screen.height;
            Screen.SetResolution(1280, 720, false);
            yield return null;
            yield return null;

            var host = new GameObject("Small Landscape Planning Test");
            BattleScreenView view = host.AddComponent<BattleScreenView>();
            yield return null;
            Canvas.ForceUpdateCanvases();

            RectTransform safeArea = host.transform
                .Find("Mobile Battle Canvas/Safe Area")
                .GetComponent<RectTransform>();
            string[] visiblePanels = { "Opponent", "Player Plan", "Action Tray", "Footer" };
            foreach (string panelName in visiblePanels)
            {
                RectTransform panel = safeArea.Find(panelName).GetComponent<RectTransform>();
                Assert.That(panel.gameObject.activeInHierarchy, Is.True, panelName);
                Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                    safeArea,
                    panel);
                Assert.That(
                    bounds.min.y,
                    Is.GreaterThanOrEqualTo(safeArea.rect.yMin - 1f),
                    panelName + " extends below the safe area.");
                Assert.That(
                    bounds.max.y,
                    Is.LessThanOrEqualTo(safeArea.rect.yMax + 1f),
                    panelName + " extends above the safe area.");
                Assert.That(
                    bounds.min.x,
                    Is.GreaterThanOrEqualTo(safeArea.rect.xMin - 1f),
                    panelName + " extends left of the safe area.");
                Assert.That(
                    bounds.max.x,
                    Is.LessThanOrEqualTo(safeArea.rect.xMax + 1f),
                    panelName + " extends right of the safe area.");
            }

            Assert.That(safeArea.Find("Battle Stage").gameObject.activeSelf, Is.False);
            RectTransform attackRow = safeArea
                .Find("Player Plan/ANGRIFF Row")
                .GetComponent<RectTransform>();
            RectTransform defenseRow = safeArea
                .Find("Player Plan/VERTEIDIGUNG Row")
                .GetComponent<RectTransform>();
            Assert.That(attackRow.rect.height, Is.GreaterThanOrEqualTo(64f));
            Assert.That(defenseRow.rect.height, Is.GreaterThanOrEqualTo(64f));
            Assert.That(attackRow.childCount, Is.EqualTo(6));
            Assert.That(defenseRow.childCount, Is.EqualTo(6));

            RectTransform tray = safeArea.Find("Action Tray").GetComponent<RectTransform>();
            for (int index = 0; index < tray.childCount; index++)
            {
                RectTransform area = tray.GetChild(index).GetComponent<RectTransform>();
                Bounds areaBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                    tray,
                    area);
                Assert.That(areaBounds.min.x, Is.GreaterThanOrEqualTo(tray.rect.xMin - 1f));
                Assert.That(areaBounds.max.x, Is.LessThanOrEqualTo(tray.rect.xMax + 1f));
            }
            Assert.That(view.PresentationMode, Is.EqualTo(BattleScreenPresentationMode.Planning));

            Object.Destroy(host);
            Screen.SetResolution(previousWidth, previousHeight, false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BattleScreen_AppliesConfiguredWeaponLoadoutToSpriteActor()
        {
            BattlePrototypeController existing = Object.FindFirstObjectByType<BattlePrototypeController>();
            if (existing != null)
            {
                Object.Destroy(existing.gameObject);
                yield return null;
            }

            var host = new GameObject("Configured Weapon Loadout Test");
            host.SetActive(false);
            BattlePrototypeController controller = host.AddComponent<BattlePrototypeController>();
            controller.ConfigureWeaponLoadout(new WeaponVisualLoadout(
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.Greatsword),
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.OneHandedSword)));
            host.SetActive(true);
            yield return null;

            CombatPresentationController presentation = host.GetComponent<CombatPresentationController>();
            Assert.That(presentation, Is.Not.Null);
            presentation.Play(CreateCounterSequence());
            yield return null;

            Assert.That(
                Resources.FindObjectsOfTypeAll<SpriteRenderer>().Any(item =>
                    item.gameObject.scene.IsValid() &&
                    item.gameObject.activeInHierarchy &&
                    item.name == "Weapon Sprite" &&
                    Mathf.Approximately(item.color.r, 0.72f) &&
                    Mathf.Approximately(item.color.g, 0.82f)),
                Is.True,
                "The configured greatsword should be attached to the player's hand socket.");

            presentation.StopSequence();
            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpriteDuelPlayer_PlaysBossPhaseWithAuraAndEyePulse()
        {
            var host = new GameObject("Boss Phase Sprite Test");
            DuelSpritePreviewPlayer player = host.AddComponent<DuelSpritePreviewPlayer>();
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.BossTransformation);

            player.Play(
                preview.Sequence,
                preview.AttackerCharacterId,
                preview.DefenderCharacterId,
                preview.PhaseTransition);
            DuelV2Cue phaseCue = new DuelV2TimelineCompiler()
                .Compile(preview.Sequence, preview.PhaseTransition)
                .Cues.Single(cue => cue.Kind == DuelV2MotionKind.PhaseTransition);
            yield return new WaitForSecondsRealtime(
                phaseCue.StartTime +
                preview.PhaseTransition.Profile.FocusDuration * 0.5f);

            SpriteRenderer aura = host.GetComponentsInChildren<SpriteRenderer>(true)
                .Single(item => item.name == "Duel Phase Aura");
            SpriteRenderer eye = host.GetComponentsInChildren<SpriteRenderer>(true)
                .Single(item => item.name == "Duel Phase Eye");
            Assert.That(player.IsPlaying, Is.True);
            Assert.That(aura.gameObject.activeInHierarchy, Is.True);
            Assert.That(eye.gameObject.activeInHierarchy, Is.True);
            Assert.That(aura.color.a, Is.GreaterThan(0f));
            Assert.That(eye.color.a, Is.GreaterThan(0f));

            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CombatPresentation_KeepsUnleashedAuraDuringBossSignatureCombo()
        {
            var host = new GameObject("Boss Signature Combo Test");
            CombatPresentationController presentation =
                host.AddComponent<CombatPresentationController>();
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.BossCombo);
            presentation.ConfigureFighters(
                preview.AttackerCharacterId,
                preview.DefenderCharacterId);
            presentation.ConfigureEnemyPhase(preview.EnemyPhase);
            presentation.Play(preview.Sequence);
            yield return null;

            SpriteRenderer aura = host.GetComponentsInChildren<SpriteRenderer>(true)
                .Single(item => item.name == "Duel Phase Aura");
            SpriteRenderer eye = host.GetComponentsInChildren<SpriteRenderer>(true)
                .Single(item => item.name == "Duel Phase Eye");
            Assert.That(presentation.IsPlaying, Is.True);
            Assert.That(aura.gameObject.activeInHierarchy, Is.True);
            Assert.That(eye.gameObject.activeInHierarchy, Is.True);
            Assert.That(aura.color.a, Is.GreaterThan(0f));
            Assert.That(eye.color.a, Is.GreaterThan(0f));

            presentation.StopSequence();
            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpriteDuelPlayer_PresentsShieldAndHealingEffectCues()
        {
            var host = new GameObject("Sprite Duel Effect Integration Test");
            DuelSpritePreviewPlayer player = host.AddComponent<DuelSpritePreviewPlayer>();
            yield return null;

            CombatPreview shield = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Shield);
            player.Play(
                shield.Sequence,
                shield.AttackerCharacterId,
                shield.DefenderCharacterId);
            SpriteRenderer shieldSegment = host.GetComponentsInChildren<SpriteRenderer>(true)
                .Single(item => item.name == "Duel Shield Segment 1");
            bool sawShield = false;
            while (player.IsPlaying)
            {
                sawShield |= shieldSegment.gameObject.activeInHierarchy &&
                    shieldSegment.color.a > 0f;
                yield return null;
            }

            CombatPreview healing = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Healing);
            player.Play(
                healing.Sequence,
                healing.AttackerCharacterId,
                healing.DefenderCharacterId);
            SpriteRenderer recovery = host.GetComponentsInChildren<SpriteRenderer>(true)
                .Single(item => item.name == "Duel Recovery Aura");
            bool sawHealing = false;
            while (player.IsPlaying)
            {
                sawHealing |= recovery.gameObject.activeInHierarchy &&
                    recovery.color.a > 0f;
                yield return null;
            }

            Assert.That(sawShield, Is.True);
            Assert.That(sawHealing, Is.True);

            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BattleScreen_ContinueRestoresSavedMatchAndUnlocksPlanning()
        {
            CampaignPrototypeController existingCampaign =
                Object.FindFirstObjectByType<CampaignPrototypeController>();
            if (existingCampaign != null)
            {
                Object.Destroy(existingCampaign.gameObject);
                yield return null;
            }

            BattlePrototypeController existing = Object.FindFirstObjectByType<BattlePrototypeController>();
            if (existing != null)
            {
                Object.Destroy(existing.gameObject);
                yield return null;
            }

            string directory = Path.Combine(
                Path.GetTempPath(),
                "stick-card-continue-tests-" + Guid.NewGuid().ToString("N"));
            var store = new UnityMatchArchiveStore(directory);
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            GameContentCatalog catalog = UnityGameContentLoader.LoadPrototype();
            const string matchId = "local-mobile-battle";
            service.CreateMatch(new CreateMatchRequest(
                matchId,
                catalog.Version,
                CharacterId.Rain,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "saved-p1"),
                CharacterId.Lasswell,
                catalog.CreateDeck(PrototypeDeckIds.Standard, "saved-p2"),
                PlayerId.PlayerOne));
            store.Save("continue", service.CreateArchive(matchId));

            var host = new GameObject("Continue Integration Test");
            host.SetActive(false);
            BattlePrototypeController controller = host.AddComponent<BattlePrototypeController>();
            controller.ConfigureArchiveStore(store);
            host.SetActive(true);
            yield return null;

            GameObject continueButton = FindLoadedGameObject("FORTSETZEN Button");
            GameObject restartButton = FindLoadedGameObject("MATCH NEU STARTEN Button");
            GameObject confirmButton = FindLoadedGameObject("Confirm Button");
            Assert.That(continueButton.activeInHierarchy, Is.True);
            Assert.That(restartButton.activeInHierarchy, Is.True);
            Assert.That(confirmButton.activeInHierarchy, Is.False);

            continueButton.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(continueButton.activeInHierarchy, Is.False);
            Assert.That(restartButton.activeInHierarchy, Is.False);
            Assert.That(confirmButton.activeInHierarchy, Is.True);

            Object.Destroy(host);
            yield return null;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        [UnityTest]
        public IEnumerator CombatAnimationLab_OpensPreviewAndCanCloseWithoutChangingTheMatch()
        {
            var host = new GameObject("Animation Lab Smoke Test");
            CombatAnimationLabController lab = host.AddComponent<CombatAnimationLabController>();

            lab.Open();
            yield return null;

            GameObject labCanvas = GameObject.Find("Combat Animation Lab");
            Assert.That(labCanvas, Is.Not.Null);
            Assert.That(labCanvas.activeInHierarchy, Is.True);
            GameObject selectionPanel = GameObject.Find("Lab Selection Panel");
            Assert.That(selectionPanel, Is.Not.Null);
            Assert.That(selectionPanel.GetComponent<CanvasGroup>().alpha, Is.Zero);
            Assert.That(GameObject.Find("Duel Sprite Preview Surface"), Is.Not.Null);
            Assert.That(GameObject.Find("Duel Sprite World Arena"), Is.Not.Null);
            Assert.That(GameObject.Find("Duel Sprite Player One"), Is.Not.Null);
            Assert.That(GameObject.Find("Duel Sprite Player Two"), Is.Not.Null);
            RectTransform previewFrame = GameObject.Find("Duel Sprite Preview Frame")
                .GetComponent<RectTransform>();
            Assert.That(previewFrame.anchorMin.x, Is.Zero.Within(0.001f));
            Assert.That(previewFrame.anchorMax.x, Is.EqualTo(1f).Within(0.001f));

            lab.Close();
            Assert.That(labCanvas.activeInHierarchy, Is.False);
            Object.Destroy(host);
        }

        [UnityTest]
        public IEnumerator CombatAnimationDirector_PlaysCounterSequenceAndClosesOverlay()
        {
            var host = new GameObject("Animation Director Smoke Test");
            CombatAnimationDirector director = host.AddComponent<CombatAnimationDirector>();
            CombatBeat beat = CreateCounterSequence().Beats[0];
            var comparison = new ComparisonViewModel(
                "Spieler 1 · A1",
                "Light",
                "Leicht · 1 Schaden",
                "Spieler 2 · V1",
                "Parieren",
                "kontert Leicht",
                "GEKONTERT",
                true);

            yield return director.BeginSequence();
            GameObject overlay = GameObject.Find("Combat Animation Screen");
            Assert.That(overlay, Is.Not.Null);
            Assert.That(overlay.activeInHierarchy, Is.True);
            Assert.That(GameObject.Find("Weapon Socket"), Is.Not.Null);
            Assert.That(GameObject.Find("Combat Camera Stage"), Is.Not.Null);
            Assert.That(GameObject.Find("Arena Far Parallax"), Is.Not.Null);
            Assert.That(GameObject.Find("Arena Near Parallax"), Is.Not.Null);
            Assert.That(GameObject.Find("Combat VFX Layer"), Is.Not.Null);
            Assert.That(GameObject.Find("Impact Burst Core"), Is.Not.Null);
            GameObject audio = GameObject.Find("Combat Audio");
            Assert.That(audio, Is.Not.Null);
            Assert.That(audio.GetComponents<AudioSource>(), Has.Length.EqualTo(3));
            Assert.That(GameObject.Find("Combat HUD"), Is.Not.Null);
            Assert.That(GameObject.Find("Player One Health Fill"), Is.Not.Null);
            Assert.That(GameObject.Find("Player Two Health Fill"), Is.Not.Null);
            GameObject exchange = FindLoadedGameObject("Combat Exchange");
            Assert.That(exchange.activeSelf, Is.False);

            yield return director.Play(beat, comparison);
            Assert.That(FindLoadedGameObject("Player One HUD").activeSelf, Is.False);
            Assert.That(FindLoadedGameObject("Player Two HUD").activeSelf, Is.False);
            Assert.That(exchange.activeSelf, Is.False);
            Assert.That(FindLoadedGameObject("Combat Headline").activeSelf, Is.False);
            yield return director.EndSequence();

            Assert.That(overlay.activeInHierarchy, Is.False);
            Object.Destroy(host);
        }

        [UnityTest]
        public IEnumerator CombatAnimationDirector_TapControlsPauseAndChangePresentationSpeed()
        {
            var host = new GameObject("Combat Playback Controls Test");
            CombatAnimationDirector director = host.AddComponent<CombatAnimationDirector>();
            director.SetPlaybackSpeed(3f);

            yield return director.BeginSequence();
            director.SetPlaybackSpeed(1f);
            GameObject panel = FindLoadedGameObject("Combat Controls Panel");
            Button touchSurface = FindLoadedGameObject("Combat Controls Touch Surface")
                .GetComponent<Button>();
            Button pauseButton = FindLoadedGameObject("Combat Pause Button")
                .GetComponent<Button>();
            Button speedButton = FindLoadedGameObject("Combat Speed Button")
                .GetComponent<Button>();

            Assert.That(panel.activeSelf, Is.False);
            touchSurface.onClick.Invoke();
            Assert.That(panel.activeSelf, Is.True);

            pauseButton.onClick.Invoke();
            Assert.That(director.IsPaused, Is.True);
            Assert.That(panel.activeSelf, Is.True);
            Assert.That(
                pauseButton.GetComponentInChildren<Text>().text,
                Is.EqualTo("FORTSETZEN"));

            speedButton.onClick.Invoke();
            Assert.That(director.PlaybackSpeed, Is.EqualTo(1.5f));
            pauseButton.onClick.Invoke();
            Assert.That(director.IsPaused, Is.False);

            yield return director.EndSequence();
            Assert.That(director.IsPaused, Is.False);
            Assert.That(panel.activeSelf, Is.False);
            Object.Destroy(host);
        }

        [UnityTest]
        public IEnumerator CombatAnimationDirector_ControlsFitSafeAreaAndProjectedSmallLandscape()
        {
            var host = new GameObject("Small Landscape Combat Controls Test");
            CombatAnimationDirector director = host.AddComponent<CombatAnimationDirector>();
            director.SetPlaybackSpeed(3f);
            yield return director.BeginSequence();
            Canvas.ForceUpdateCanvases();

            RectTransform safeArea = host.transform
                .Find("Combat Animation Screen/Combat Safe Area")
                .GetComponent<RectTransform>();
            RectTransform touchSurface = safeArea
                .Find("Combat Controls Touch Surface")
                .GetComponent<RectTransform>();
            RectTransform panel = safeArea
                .Find("Combat Controls Panel")
                .GetComponent<RectTransform>();
            Button pauseButton = panel.Find("Combat Pause Button").GetComponent<Button>();
            Button speedButton = panel.Find("Combat Speed Button").GetComponent<Button>();
            CombatPresentationStyleAsset style =
                Resources.Load<CombatPresentationStyleAsset>(
                    CombatPresentationStyleCatalog.ResourcePath);
            CombatLayoutProfile landscape = style.responsiveLayout.Resolve(
                new Vector2Int(1280, 720));
            float targetWidthScale = 1280f / landscape.referenceResolution.x;
            float targetHeightScale = 720f / landscape.referenceResolution.y;
            Assert.That(targetWidthScale, Is.EqualTo(targetHeightScale).Within(0.0001f));
            float targetScale = targetWidthScale;

            Assert.That(panel.gameObject.activeSelf, Is.False);
            touchSurface.GetComponent<Button>().onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            AssertContainedWithin(safeArea, touchSurface, "combat touch surface");
            AssertContainedWithin(safeArea, panel, "combat controls panel");
            Assert.That(
                pauseButton.GetComponent<RectTransform>().rect.height * targetScale,
                Is.GreaterThanOrEqualTo(48f));
            Assert.That(
                speedButton.GetComponent<RectTransform>().rect.height * targetScale,
                Is.GreaterThanOrEqualTo(48f));
            Assert.That(
                pauseButton.GetComponentInChildren<Text>().fontSize * targetScale,
                Is.GreaterThanOrEqualTo(14f));
            Assert.That(
                speedButton.GetComponentInChildren<Text>().fontSize * targetScale,
                Is.GreaterThanOrEqualTo(14f));

            yield return director.EndSequence();
            Object.Destroy(host);
        }

        [UnityTest]
        public IEnumerator CombatAnimationDirector_PlaysCompleteComboWithoutResettingTheScreen()
        {
            var host = new GameObject("Full Combo Animation Test");
            CombatAnimationDirector director = host.AddComponent<CombatAnimationDirector>();
            CombatSequence sequence = CreateSequence(
                AttackType.Light,
                DefenseType.Parry,
                AttackType.Heavy,
                DefenseType.Block);
            Assert.That(sequence.Beats, Has.Count.EqualTo(5));

            yield return director.BeginSequence();
            GameObject overlay = GameObject.Find("Combat Animation Screen");
            foreach (CombatBeat beat in sequence.Beats)
            {
                Assert.That(overlay.activeInHierarchy, Is.True);
                yield return director.Play(beat, null);
            }

            yield return director.EndSequence();
            Assert.That(overlay.activeInHierarchy, Is.False);
            Object.Destroy(host);
        }

        [UnityTest]
        public IEnumerator CombatAnimationDirector_PlaysDarkMageProjectileCombo()
        {
            var host = new GameObject("Dark Mage Animation Test");
            CombatAnimationDirector director = host.AddComponent<CombatAnimationDirector>();
            director.ConfigureFighters(CharacterId.Rain, CharacterId.Fina);
            CombatSequence sequence = CreateCounterSequence();
            Assert.That(sequence.Beats, Has.Count.EqualTo(6));

            yield return director.BeginSequence();
            Assert.That(GameObject.Find("Mage Staff"), Is.Not.Null);
            Assert.That(
                Resources.FindObjectsOfTypeAll<GameObject>()
                    .Any(item => item.name == "Spell Projectile"),
                Is.True);
            for (int index = 1; index < sequence.Beats.Count; index++)
            {
                Assert.That(sequence.Beats[index].Choreography.Attacker, Is.EqualTo(PlayerId.PlayerTwo));
                yield return director.Play(sequence.Beats[index], null);
            }

            yield return director.EndSequence();
            Object.Destroy(host);
        }

        [UnityTest]
        public IEnumerator CombatAnimationDirector_PlaysHealingAndShieldCardEffects()
        {
            var host = new GameObject("Card Effect Animation Test");
            CombatAnimationDirector director = host.AddComponent<CombatAnimationDirector>();
            director.ConfigureFighters(CharacterId.Rain, CharacterId.Lasswell);
            director.SetPlaybackSpeed(3f);
            CombatPreview healing = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Healing);
            CombatPreview shield = CombatPreviewScenarioFactory.Create(
                CharacterId.Rain,
                CombatPreviewScenario.Shield);

            yield return director.BeginSequence(
                healing.InitialPlayerOneHealth,
                healing.InitialPlayerTwoHealth);
            Assert.That(GameObject.Find("Card Effect VFX Layer"), Is.Not.Null);
            Assert.That(
                Resources.FindObjectsOfTypeAll<GameObject>()
                    .Any(item => item.name == "Shield Segment 1"),
                Is.True);
            Assert.That(
                Resources.FindObjectsOfTypeAll<GameObject>()
                    .Any(item => item.name == "Recovery Aura"),
                Is.True);

            yield return director.Play(healing.Sequence.Beats[0], null);
            Assert.That(
                Resources.FindObjectsOfTypeAll<Text>().Any(item =>
                    item.gameObject.scene.IsValid() &&
                    item.text == "82 / 100 LP"),
                Is.True);
            yield return director.Play(shield.Sequence.Beats[0], null);
            yield return director.EndSequence();

            Object.Destroy(host);
        }

        private static CombatSequence CreateCounterSequence()
        {
            return CreateSequence(
                AttackType.Light,
                DefenseType.Parry,
                AttackType.Heavy,
                DefenseType.Parry);
        }

        private static CombatSequence CreateSequence(
            AttackType playerOneAttack,
            DefenseType playerOneDefense,
            AttackType playerTwoAttack,
            DefenseType playerTwoDefense)
        {
            var service = new MatchApplicationService(
                new InMemoryMatchRepository(),
                new CombatResolver());
            const string matchId = "animation-director-test";
            service.CreateMatch(new CreateMatchRequest(
                matchId,
                PrototypeGameContent.Version,
                CharacterId.Rain,
                CreateDeck("p1"),
                CharacterId.Lasswell,
                CreateDeck("p2"),
                PlayerId.PlayerOne));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerOne,
                CreatePlan(playerOneAttack, playerOneDefense));
            service.SubmitPlan(
                matchId,
                PlayerId.PlayerTwo,
                CreatePlan(playerTwoAttack, playerTwoDefense));

            return CombatSequenceCompiler.Compile(service.ResolveCurrentRound(matchId).Steps);
        }

        private static CardInstance[] CreateDeck(string prefix)
        {
            return UnityGameContentLoader.LoadPrototype()
                .CreateDeck(PrototypeDeckIds.Standard, prefix)
                .ToArray();
        }

        private static PlayerPlanSubmission CreatePlan(AttackType attack, DefenseType defense)
        {
            return new PlayerPlanSubmission(
                Enumerable.Repeat(AttackSelection.Basic(attack), BattleRules.SlotsPerQueue).ToArray(),
                Enumerable.Repeat(defense, BattleRules.SlotsPerQueue).ToArray());
        }

        private static GameObject FindLoadedGameObject(string name)
        {
            return Resources.FindObjectsOfTypeAll<GameObject>()
                .Single(item => item.name == name && item.scene.IsValid());
        }

        private static void AssertContainedWithin(
            RectTransform parent,
            RectTransform child,
            string description)
        {
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, child);
            Assert.That(
                bounds.min.x,
                Is.GreaterThanOrEqualTo(parent.rect.xMin - 1f),
                description + " extends left of the safe area.");
            Assert.That(
                bounds.max.x,
                Is.LessThanOrEqualTo(parent.rect.xMax + 1f),
                description + " extends right of the safe area.");
            Assert.That(
                bounds.min.y,
                Is.GreaterThanOrEqualTo(parent.rect.yMin - 1f),
                description + " extends below the safe area.");
            Assert.That(
                bounds.max.y,
                Is.LessThanOrEqualTo(parent.rect.yMax + 1f),
                description + " extends above the safe area.");
        }
    }
}
