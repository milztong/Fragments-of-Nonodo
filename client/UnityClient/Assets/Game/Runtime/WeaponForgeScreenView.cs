using System;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class WeaponForgeScreenView : MonoBehaviour
    {
        private static readonly Color Background = Hex("0A0E18");
        private static readonly Color Panel = Hex("182234");
        private static readonly Color Accent = Hex("36A4D9");
        private static readonly Color Gold = Hex("D6A941");
        private static readonly Color Muted = Hex("59677D");
        private static readonly Color White = Hex("F4F7FC");

        private Canvas canvas;
        private RectTransform safeArea;
        private Button classButton;
        private Button styleButton;
        private Button buildButton;
        private Button generateButton;
        private Button confirmButton;
        private Button closeButton;
        private Text classLabel;
        private Text styleLabel;
        private Text buildLabel;
        private Text statusLabel;
        private Text sourceLabel;
        private Text progressIndicator;
        private Image preview;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private bool hasPreview;
        private bool generationProgressActive;
        private float generationStartedAt;

        public event Action ClassPressed;
        public event Action StylePressed;
        public event Action BuildPressed;
        public event Action GeneratePressed;
        public event Action ConfirmPressed;
        public event Action ClosePressed;

        private void Awake()
        {
            BuildCanvas();
            ApplySafeArea(true);
            SetVisible(false);
        }

        private void Update()
        {
            ApplySafeArea(false);
            if (generationProgressActive)
            {
                UpdateGenerationProgress(Time.unscaledTime - generationStartedAt);
            }
        }

        public void SetVisible(bool visible)
        {
            canvas.gameObject.SetActive(visible);
        }

        public void SetSelection(
            string weaponClass,
            string style,
            string build,
            string buildDescription)
        {
            classLabel.text = "WAFFENKLASSE\n" + weaponClass;
            styleLabel.text = "STIL\n" + style;
            buildLabel.text = "BUILD · " + build + "\n" + buildDescription;
        }

        public void ClearPreview(string message)
        {
            hasPreview = false;
            preview.sprite = null;
            preview.color = Color.clear;
            sourceLabel.text = "NOCH KEINE VORSCHAU";
            statusLabel.text = message;
            confirmButton.interactable = false;
        }

        public void ShowPreview(Sprite sprite, string source, string message)
        {
            hasPreview = sprite != null;
            preview.sprite = sprite;
            preview.color = sprite == null ? Color.clear : Color.white;
            sourceLabel.text = source;
            statusLabel.text = message;
            confirmButton.interactable = hasPreview;
        }

        public void ShowStatus(string message)
        {
            statusLabel.text = message;
        }

        public void BeginGenerationProgress()
        {
            ClearPreview(string.Empty);
            generationProgressActive = true;
            generationStartedAt = Time.unscaledTime;
            sourceLabel.text = "LOKALE GENERIERUNG";
            progressIndicator.gameObject.SetActive(true);
            UpdateGenerationProgress(0f);
            SetBusy(true);
            closeButton.interactable = true;
        }

        public void EndGenerationProgress()
        {
            generationProgressActive = false;
            progressIndicator.gameObject.SetActive(false);
            progressIndicator.rectTransform.localRotation = Quaternion.identity;
            SetBusy(false);
        }

        public void SetBusy(bool busy)
        {
            classButton.interactable = !busy;
            styleButton.interactable = !busy;
            buildButton.interactable = !busy;
            generateButton.interactable = !busy;
            closeButton.interactable = !busy;
            confirmButton.interactable = !busy && hasPreview;
        }

        private void BuildCanvas()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameObject canvasObject = new GameObject(
                "Weapon Forge Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 320;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Image background = Create<Image>(canvasObject.transform, "Forge Background");
            background.color = Background;
            Stretch(background.rectTransform);

            safeArea = CreateRect(canvasObject.transform, "Forge Safe Area");
            RectTransform panel = CreateRect(safeArea, "Forge Panel");
            panel.anchorMin = new Vector2(0.07f, 0.07f);
            panel.anchorMax = new Vector2(0.93f, 0.93f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            panel.gameObject.AddComponent<Image>().color = Panel;

            Text title = CreateText(panel, font, "KI-WAFFENSCHMIEDE", 42, FontStyle.Bold, Gold);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.86f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.97f);
            StretchOffsets(title.rectTransform);

            RectTransform controls = CreateRect(panel, "Forge Controls");
            controls.anchorMin = new Vector2(0.05f, 0.12f);
            controls.anchorMax = new Vector2(0.46f, 0.84f);
            StretchOffsets(controls);
            var controlsLayout = controls.gameObject.AddComponent<VerticalLayoutGroup>();
            controlsLayout.spacing = 12f;
            controlsLayout.childAlignment = TextAnchor.MiddleCenter;
            controlsLayout.childControlWidth = true;
            controlsLayout.childControlHeight = true;
            controlsLayout.childForceExpandWidth = true;
            controlsLayout.childForceExpandHeight = false;

            classButton = CreateButton(controls, font, "Weapon Class", Muted, 78f, () => ClassPressed?.Invoke());
            classLabel = classButton.GetComponentInChildren<Text>();
            styleButton = CreateButton(controls, font, "Style", Muted, 78f, () => StylePressed?.Invoke());
            styleLabel = styleButton.GetComponentInChildren<Text>();
            buildButton = CreateButton(controls, font, "Build", Muted, 92f, () => BuildPressed?.Invoke());
            buildLabel = buildButton.GetComponentInChildren<Text>();
            generateButton = CreateButton(controls, font, "GENERIEREN", Accent, 72f, () => GeneratePressed?.Invoke());
            confirmButton = CreateButton(controls, font, "ÜBERNEHMEN", Gold, 72f, () => ConfirmPressed?.Invoke());
            closeButton = CreateButton(controls, font, "ZURÜCK", Muted, 60f, () => ClosePressed?.Invoke());

            statusLabel = CreateText(controls, font, string.Empty, 20, FontStyle.Normal, White);
            statusLabel.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;

            RectTransform previewPanel = CreateRect(panel, "Preview Panel");
            previewPanel.anchorMin = new Vector2(0.52f, 0.15f);
            previewPanel.anchorMax = new Vector2(0.94f, 0.83f);
            StretchOffsets(previewPanel);
            previewPanel.gameObject.AddComponent<Image>().color = Hex("0E1523");

            preview = Create<Image>(previewPanel, "Weapon Preview");
            preview.rectTransform.anchorMin = new Vector2(0.16f, 0.12f);
            preview.rectTransform.anchorMax = new Vector2(0.84f, 0.92f);
            StretchOffsets(preview.rectTransform);
            preview.preserveAspect = true;
            preview.color = Color.clear;

            progressIndicator = CreateText(previewPanel, font, "▲", 72, FontStyle.Bold, Gold);
            progressIndicator.gameObject.name = "Forge Progress Indicator";
            progressIndicator.rectTransform.anchorMin = new Vector2(0.40f, 0.42f);
            progressIndicator.rectTransform.anchorMax = new Vector2(0.60f, 0.62f);
            StretchOffsets(progressIndicator.rectTransform);
            progressIndicator.gameObject.SetActive(false);

            sourceLabel = CreateText(previewPanel, font, "NOCH KEINE VORSCHAU", 18, FontStyle.Bold, Accent);
            sourceLabel.rectTransform.anchorMin = new Vector2(0.04f, 0.01f);
            sourceLabel.rectTransform.anchorMax = new Vector2(0.96f, 0.10f);
            StretchOffsets(sourceLabel.rectTransform);

            confirmButton.interactable = false;
        }

        private void UpdateGenerationProgress(float elapsedSeconds)
        {
            statusLabel.text = WeaponForgeProgressPresentation.StatusAt(elapsedSeconds);
            progressIndicator.rectTransform.localRotation = Quaternion.Euler(
                0f,
                0f,
                WeaponForgeProgressPresentation.IndicatorAngleAt(elapsedSeconds));
            Color color = Gold;
            color.a = WeaponForgeProgressPresentation.IndicatorAlphaAt(elapsedSeconds);
            progressIndicator.color = color;
        }

        private void ApplySafeArea(bool force)
        {
            Rect current = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (!force && current == lastSafeArea && size == lastScreenSize)
            {
                return;
            }

            lastSafeArea = current;
            lastScreenSize = size;
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            safeArea.anchorMin = new Vector2(current.xMin / Screen.width, current.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(current.xMax / Screen.width, current.yMax / Screen.height);
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
        }

        private static Button CreateButton(
            Transform parent,
            Font font,
            string label,
            Color color,
            float height,
            Action pressed)
        {
            Button button = Create<Button>(parent, label + " Button");
            Image image = button.gameObject.AddComponent<Image>();
            image.color = color;
            button.targetGraphic = image;
            button.onClick.AddListener(() => pressed());
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

            Text text = CreateText(button.transform, font, label, 22, FontStyle.Bold, White);
            Stretch(text.rectTransform);
            return button;
        }

        private static Text CreateText(
            Transform parent,
            Font font,
            string value,
            int size,
            FontStyle style,
            Color color)
        {
            Text text = Create<Text>(parent, "Label");
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

        private static T Create<T>(Transform parent, string name) where T : Component
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(T));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<T>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            StretchOffsets(rect);
        }

        private static void StretchOffsets(RectTransform rect)
        {
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}
