using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Minimal, transient controls for the cinematic combat presentation. The view only
    /// reports user intent; playback state remains owned by CombatAnimationDirector.
    /// </summary>
    internal sealed class CombatPlaybackControlsView
    {
        private readonly CombatPlaybackControlStyle style;
        private readonly GameObject panel;
        private readonly Text pauseLabel;
        private readonly Text speedLabel;
        private float hideAfterSeconds;

        public CombatPlaybackControlsView(
            Transform parent,
            CombatPlaybackControlStyle style,
            Action pausePressed,
            Action speedPressed)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            this.style = style ?? throw new ArgumentNullException(nameof(style));
            if (pausePressed == null)
            {
                throw new ArgumentNullException(nameof(pausePressed));
            }

            if (speedPressed == null)
            {
                throw new ArgumentNullException(nameof(speedPressed));
            }

            Button touchSurface = CreateButton(
                parent,
                "Combat Controls Touch Surface",
                Color.clear,
                string.Empty,
                1,
                Color.clear,
                out _);
            Stretch(touchSurface.GetComponent<RectTransform>());
            touchSurface.onClick.AddListener(Toggle);

            panel = new GameObject(
                "Combat Controls Panel",
                typeof(RectTransform),
                typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.one;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = Vector2.one;
            panelRect.anchoredPosition = new Vector2(-style.margin.x, -style.margin.y);
            panelRect.sizeDelta = style.panelSize;
            panel.GetComponent<Image>().color = style.panel;

            float inset = style.buttonGap;
            float buttonWidth = (style.panelSize.x - (inset * 3f)) * 0.5f;
            float buttonHeight = style.panelSize.y - (inset * 2f);
            Button pauseButton = CreateButton(
                panel.transform,
                "Combat Pause Button",
                style.button,
                "PAUSE",
                style.fontSize,
                style.text,
                out pauseLabel);
            ConfigureButtonRect(
                pauseButton.GetComponent<RectTransform>(),
                inset,
                buttonWidth,
                buttonHeight);
            pauseButton.onClick.AddListener(() =>
            {
                KeepVisible();
                pausePressed();
            });

            Button speedButton = CreateButton(
                panel.transform,
                "Combat Speed Button",
                style.button,
                "TEMPO 1x",
                style.fontSize,
                style.text,
                out speedLabel);
            ConfigureButtonRect(
                speedButton.GetComponent<RectTransform>(),
                inset * 2f + buttonWidth,
                buttonWidth,
                buttonHeight);
            speedButton.onClick.AddListener(() =>
            {
                KeepVisible();
                speedPressed();
            });

            panel.SetActive(false);
        }

        public bool IsVisible => panel.activeSelf;

        public void Render(bool paused, float playbackSpeed)
        {
            pauseLabel.text = paused ? "FORTSETZEN" : "PAUSE";
            speedLabel.text = "TEMPO " + FormatSpeed(playbackSpeed);
        }

        public void Tick(float unscaledDeltaTime, bool paused)
        {
            if (!IsVisible || paused || style.autoHideSeconds <= 0f)
            {
                return;
            }

            hideAfterSeconds -= Mathf.Max(0f, unscaledDeltaTime);
            if (hideAfterSeconds <= 0f)
            {
                Hide();
            }
        }

        public void Hide()
        {
            panel.SetActive(false);
            hideAfterSeconds = 0f;
        }

        public void KeepVisible()
        {
            panel.SetActive(true);
            hideAfterSeconds = style.autoHideSeconds;
        }

        private void Toggle()
        {
            if (IsVisible)
            {
                Hide();
            }
            else
            {
                KeepVisible();
            }
        }

        private static string FormatSpeed(float speed)
        {
            return Mathf.Approximately(speed, Mathf.Round(speed))
                ? Mathf.RoundToInt(speed) + "x"
                : speed.ToString("0.0", CultureInfo.GetCultureInfo("de-DE")) + "x";
        }

        private static void ConfigureButtonRect(
            RectTransform rect,
            float left,
            float width,
            float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(left, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            Color background,
            string label,
            int fontSize,
            Color textColor,
            out Text text)
        {
            var buttonObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.GetComponent<Image>();
            image.color = background;
            image.raycastTarget = true;
            Button button = buttonObject.GetComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;

            var textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(buttonObject.transform, false);
            text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = label;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = textColor;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
