using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatPresentationStyleAssetTests
    {
        [Test]
        public void DefaultStyle_LoadsArenaHudStatusAndPhaseProfiles()
        {
            CombatPresentationStyleAsset style =
                Resources.Load<CombatPresentationStyleAsset>(
                    CombatPresentationStyleCatalog.ResourcePath);

            Assert.That(style, Is.Not.Null);
            Assert.That(style.arena.headlineFontSize, Is.EqualTo(30));
            Assert.That(
                style.responsiveLayout.landscape.referenceResolution,
                Is.EqualTo(new Vector2(1920f, 1080f)));
            Assert.That(
                style.responsiveLayout.landscape.playerHome,
                Is.EqualTo(new Vector2(520f, -245f)));
            Assert.That(style.hud.comboFontSize, Is.EqualTo(22));
            Assert.That(style.playbackControls.autoHideSeconds, Is.EqualTo(2.5f));
            Assert.That(style.playbackControls.playbackSpeeds, Is.EqualTo(new[] { 0.5f, 1f, 1.5f }));
            Assert.That(style.playbackControls.panelSize, Is.EqualTo(new Vector2(420f, 108f)));
            Assert.That(style.playbackControls.fontSize, Is.EqualTo(24));
            Assert.That(
                style.responsiveLayout.landscape.playerPanelAnchorMin,
                Is.EqualTo(new Vector2(0.67f, 0.865f)));
            Assert.That(
                style.responsiveLayout.portrait.referenceResolution,
                Is.EqualTo(new Vector2(1080f, 1920f)));
            Assert.That(style.status.badgeSize, Is.EqualTo(new Vector2(128f, 38f)));
            Assert.That(style.phaseTransitions.Length, Is.EqualTo(3));
            Assert.That(
                style.TryResolvePhase(EnemyPlanStyle.Combo, out PhaseTransitionProfile phase),
                Is.True);
            Assert.That(phase.FocusZoom, Is.EqualTo(1.22f));
            Assert.That(phase.EyePulseCount, Is.EqualTo(3));
            Assert.That(phase.Motion.FocusCameraTilt, Is.EqualTo(-1.4f));
            Assert.That(phase.Motion.ShakeCycles, Is.EqualTo(12f));
            Assert.That(phase.Motion.RevealZoomPullback, Is.EqualTo(0.035f));
            Assert.That(style.arena.endSequenceDuration, Is.EqualTo(0.42f));
        }

        [Test]
        public void PlaybackControls_StayHiddenUntilTappedAndKeepPauseReachable()
        {
            CombatPresentationStyleAsset style =
                ScriptableObject.CreateInstance<CombatPresentationStyleAsset>();
            style.playbackControls.autoHideSeconds = 0.1f;
            int pausePresses = 0;
            int speedPresses = 0;
            var root = new GameObject("Playback Controls Test", typeof(RectTransform));
            var view = new CombatPlaybackControlsView(
                root.transform,
                style.playbackControls,
                () => pausePresses++,
                () => speedPresses++);

            Button touchSurface = root.transform
                .Find("Combat Controls Touch Surface")
                .GetComponent<Button>();
            Button pauseButton = root.transform
                .Find("Combat Controls Panel/Combat Pause Button")
                .GetComponent<Button>();
            Button speedButton = root.transform
                .Find("Combat Controls Panel/Combat Speed Button")
                .GetComponent<Button>();

            Assert.That(view.IsVisible, Is.False);
            touchSurface.onClick.Invoke();
            Assert.That(view.IsVisible, Is.True);

            view.Render(true, 1.5f);
            Assert.That(pauseButton.GetComponentInChildren<Text>().text, Is.EqualTo("FORTSETZEN"));
            Assert.That(speedButton.GetComponentInChildren<Text>().text, Is.EqualTo("TEMPO 1,5x"));
            pauseButton.onClick.Invoke();
            speedButton.onClick.Invoke();
            Assert.That(pausePresses, Is.EqualTo(1));
            Assert.That(speedPresses, Is.EqualTo(1));

            view.Tick(1f, true);
            Assert.That(view.IsVisible, Is.True);
            view.Tick(1f, false);
            Assert.That(view.IsVisible, Is.False);

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(style);
        }

        [Test]
        public void CustomStyle_IsAppliedToHudAndStatusWidgets()
        {
            CombatPresentationStyleAsset style =
                ScriptableObject.CreateInstance<CombatPresentationStyleAsset>();
            style.arena.player = Color.red;
            style.hud.nameFontSize = 29;
            CombatLayoutProfile customLayout = CombatLayoutProfile.CreateLandscape();
            customLayout.playerPanelAnchorMin = new Vector2(0.55f, 0.75f);
            customLayout.playerPanelAnchorMax = new Vector2(0.95f, 0.9f);
            style.status.bleedPanel = Color.magenta;
            style.status.badgeSize = new Vector2(144f, 42f);
            style.status.fontSize = 19;

            var root = new GameObject("Presentation Style Test", typeof(RectTransform));
            new CombatHudView(root.transform, style, customLayout);
            var playerAnchor = new GameObject("Player Anchor", typeof(RectTransform));
            var enemyAnchor = new GameObject("Enemy Anchor", typeof(RectTransform));
            playerAnchor.transform.SetParent(root.transform, false);
            enemyAnchor.transform.SetParent(root.transform, false);
            new CombatStatusView(playerAnchor.transform, enemyAnchor.transform, style);

            Text playerName = root.transform
                .Find("Combat HUD/Player One HUD/Player One Name")
                .GetComponent<Text>();
            RectTransform playerPanel = playerName.transform.parent.GetComponent<RectTransform>();
            Image bleed = playerAnchor.transform
                .Find("Player One Status/Bleed Status")
                .GetComponent<Image>();
            Text bleedText = bleed.transform.Find("Bleed Value").GetComponent<Text>();

            Assert.That(playerName.color, Is.EqualTo(Color.red));
            Assert.That(playerName.fontSize, Is.EqualTo(29));
            Assert.That(playerPanel.anchorMin, Is.EqualTo(new Vector2(0.55f, 0.75f)));
            Assert.That(playerPanel.anchorMax, Is.EqualTo(new Vector2(0.95f, 0.9f)));
            Assert.That(bleed.color, Is.EqualTo(Color.magenta));
            Assert.That(bleed.rectTransform.sizeDelta, Is.EqualTo(new Vector2(144f, 42f)));
            Assert.That(bleedText.fontSize, Is.EqualTo(19));

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(style);
        }

        [Test]
        public void ResponsiveLayout_SelectsOrientationAndNormalizesSafeArea()
        {
            var responsive = new CombatResponsiveLayoutStyle();

            Assert.That(
                responsive.Resolve(new Vector2Int(2400, 1080)),
                Is.SameAs(responsive.landscape));
            Assert.That(
                responsive.Resolve(new Vector2Int(1080, 2400)),
                Is.SameAs(responsive.portrait));

            Rect normalized = responsive.NormalizedSafeArea(
                new Rect(60f, 100f, 960f, 2200f),
                new Vector2Int(1080, 2400));
            Assert.That(normalized.xMin, Is.EqualTo(60f / 1080f).Within(0.0001f));
            Assert.That(normalized.yMin, Is.EqualTo(100f / 2400f).Within(0.0001f));
            Assert.That(normalized.xMax, Is.EqualTo(1020f / 1080f).Within(0.0001f));
            Assert.That(normalized.yMax, Is.EqualTo(2300f / 2400f).Within(0.0001f));

            Rect landscapeSafeArea = responsive.NormalizedSafeArea(
                new Rect(48f, 24f, 1184f, 672f),
                new Vector2Int(1280, 720));
            Assert.That(landscapeSafeArea.xMin, Is.EqualTo(48f / 1280f).Within(0.0001f));
            Assert.That(landscapeSafeArea.yMin, Is.EqualTo(24f / 720f).Within(0.0001f));
            Assert.That(landscapeSafeArea.xMax, Is.EqualTo(1232f / 1280f).Within(0.0001f));
            Assert.That(landscapeSafeArea.yMax, Is.EqualTo(696f / 720f).Within(0.0001f));
        }
    }
}
