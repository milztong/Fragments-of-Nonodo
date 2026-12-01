using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class FfbeSpriteBrowserView : MonoBehaviour
    {
        private static readonly Color Background = Hex("11141D");
        private static readonly Color Panel = Hex("1B2130");
        private static readonly Color PanelLight = Hex("283248");
        private static readonly Color Accent = Hex("D4A84C");
        private static readonly Color Muted = Hex("AAB4C8");

        private GameObject canvasObject;
        private Font font;
        private RectTransform unitContent;
        private InputField searchInput;
        private Dropdown animationDropdown;
        private Text resultText;
        private Text pageText;
        private Text unitTitle;
        private Text unitDetail;
        private Text statusText;
        private Text speedText;
        private RawImage previewImage;

        public event Action ClosePressed;
        public event Action<string> SearchChanged;
        public event Action<int> UnitPressed;
        public event Action<int> AnimationChanged;
        public event Action<int> PageChanged;
        public event Action PlaybackPressed;
        public event Action SpeedPressed;

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            Build();
            Hide();
        }

        public RawImage PreviewImage => previewImage;

        public void Show()
        {
            canvasObject.SetActive(true);
        }

        public void Hide()
        {
            canvasObject.SetActive(false);
        }

        public void RenderUnits(IReadOnlyList<FfbeSpriteUnitGroup> units, int firstIndex, int pageSize, int page, int pageCount)
        {
            foreach (Transform child in unitContent)
            {
                Destroy(child.gameObject);
            }

            int end = Mathf.Min(firstIndex + pageSize, units.Count);
            for (int index = firstIndex; index < end; index++)
            {
                int selectedIndex = index;
                FfbeSpriteUnitGroup unit = units[index];
                Button button = CreateButton(unitContent, unit.DisplayName, PanelLight, 52f, out Text label);
                button.GetComponent<LayoutElement>().minHeight = 45f;
                label.alignment = TextAnchor.MiddleLeft;
                label.fontSize = 18;
                label.color = Color.white;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.raycastTarget = false;
                button.onClick.AddListener(() => UnitPressed?.Invoke(selectedIndex));
            }

            resultText.text = units.Count.ToString("N0") + " Namen";
            pageText.text = $"SEITE {page + 1} / {Mathf.Max(1, pageCount)}";
        }

        public void RenderUnit(
            string displayName,
            string detail,
            IReadOnlyList<string> animationLabels)
        {
            unitTitle.text = displayName.ToUpperInvariant();
            unitDetail.text = detail;
            animationDropdown.ClearOptions();
            animationDropdown.AddOptions(new List<string>(animationLabels));
            animationDropdown.SetValueWithoutNotify(0);
        }

        public void SetStatus(string value)
        {
            statusText.text = value;
        }

        public void SetSpeed(float value)
        {
            speedText.text = $"TEMPO {value:0.0}x";
        }

        private void Build()
        {
            canvasObject = new GameObject("FFBE Sprite Browser Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform root = CreatePanel(canvasObject.transform, "Browser", Background);
            Stretch(root, 0f, 0f, 0f, 0f);
            var rootVertical = root.gameObject.AddComponent<VerticalLayoutGroup>();
            rootVertical.padding = new RectOffset(32, 32, 24, 24);
            rootVertical.spacing = 18f;
            rootVertical.childControlHeight = true;
            rootVertical.childControlWidth = true;
            rootVertical.childForceExpandHeight = false;
            rootVertical.childForceExpandWidth = true;

            RectTransform header = CreatePanel(root, "Header", Panel);
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.padding = new RectOffset(22, 18, 12, 12);
            headerLayout.spacing = 18f;
            headerLayout.childAlignment = TextAnchor.MiddleCenter;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            Text title = CreateText(header, "SPRITE- & ANIMATIONS-BROWSER", 27, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            title.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            resultText = CreateText(header, string.Empty, 17, FontStyle.Bold, Muted, TextAnchor.MiddleRight);
            resultText.gameObject.GetComponent<LayoutElement>().preferredWidth = 180f;
            Button close = CreateButton(header, "SCHLIESSEN", Hex("9D4450"), 170f, out _);
            close.onClick.AddListener(() => ClosePressed?.Invoke());

            RectTransform body = CreatePanel(root, "Body", Background);
            body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var bodyLayout = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            bodyLayout.spacing = 18f;
            bodyLayout.childControlWidth = true;
            bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandWidth = false;
            bodyLayout.childForceExpandHeight = true;
            BuildList(body);
            BuildPreview(body);
        }

        private void BuildList(Transform parent)
        {
            RectTransform panel = CreatePanel(parent, "Unit List", Panel);
            LayoutElement panelSize = panel.gameObject.AddComponent<LayoutElement>();
            panelSize.preferredWidth = 690f;
            panelSize.flexibleWidth = 0.8f;
            var vertical = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(18, 18, 18, 18);
            vertical.spacing = 10f;
            vertical.childControlHeight = true;
            vertical.childControlWidth = true;
            vertical.childForceExpandHeight = false;

            searchInput = CreateInput(panel, "Name oder ID suchen …");
            searchInput.onValueChanged.AddListener(value => SearchChanged?.Invoke(value));

            RectTransform viewport = CreatePanel(panel, "Viewport", Background);
            viewport.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            viewport.gameObject.AddComponent<RectMask2D>();
            unitContent = CreatePanel(viewport, "Content", Color.clear);
            Stretch(unitContent, 0f, 0f, 0f, 0f);
            var list = unitContent.gameObject.AddComponent<VerticalLayoutGroup>();
            list.spacing = 7f;
            list.childControlHeight = true;
            list.childControlWidth = true;
            list.childForceExpandHeight = false;

            RectTransform pages = CreatePanel(panel, "Pages", Color.clear);
            pages.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;
            var pageLayout = pages.gameObject.AddComponent<HorizontalLayoutGroup>();
            pageLayout.spacing = 10f;
            pageLayout.childAlignment = TextAnchor.MiddleCenter;
            pageLayout.childControlHeight = true;
            pageLayout.childControlWidth = true;
            pageLayout.childForceExpandWidth = false;
            Button previous = CreateButton(pages, "◀", PanelLight, 90f, out _);
            previous.onClick.AddListener(() => PageChanged?.Invoke(-1));
            pageText = CreateText(pages, string.Empty, 15, FontStyle.Bold, Muted, TextAnchor.MiddleCenter);
            pageText.gameObject.GetComponent<LayoutElement>().preferredWidth = 220f;
            Button next = CreateButton(pages, "▶", PanelLight, 90f, out _);
            next.onClick.AddListener(() => PageChanged?.Invoke(1));
        }

        private void BuildPreview(Transform parent)
        {
            RectTransform panel = CreatePanel(parent, "Preview", Panel);
            panel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.2f;
            var vertical = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(24, 24, 20, 20);
            vertical.spacing = 10f;
            vertical.childControlHeight = true;
            vertical.childControlWidth = true;
            vertical.childForceExpandHeight = false;
            unitTitle = CreateText(panel, "FIGUR AUSWÄHLEN", 25, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            unitTitle.gameObject.GetComponent<LayoutElement>().preferredHeight = 38f;
            unitDetail = CreateText(panel, string.Empty, 15, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
            unitDetail.gameObject.GetComponent<LayoutElement>().preferredHeight = 28f;

            RectTransform stage = CreatePanel(panel, "Stage", Hex("090B10"));
            stage.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            previewImage = new GameObject("Animated Sprite", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
            previewImage.transform.SetParent(stage, false);
            Stretch((RectTransform)previewImage.transform, 40f, 40f, 40f, 40f);
            previewImage.color = Color.white;
            previewImage.enabled = false;
            previewImage.gameObject.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            statusText = CreateText(panel, "Eine Figur aus der Liste auswählen.", 15, FontStyle.Normal, Muted, TextAnchor.MiddleCenter);
            statusText.gameObject.GetComponent<LayoutElement>().preferredHeight = 30f;
            animationDropdown = CreateDropdown(panel);
            animationDropdown.gameObject.name = "Animation Dropdown";
            animationDropdown.onValueChanged.AddListener(value => AnimationChanged?.Invoke(value));

            RectTransform toolbar = CreatePanel(panel, "Toolbar", Color.clear);
            toolbar.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
            var controls = toolbar.gameObject.AddComponent<HorizontalLayoutGroup>();
            controls.spacing = 12f;
            controls.childAlignment = TextAnchor.MiddleCenter;
            controls.childControlHeight = true;
            controls.childControlWidth = true;
            controls.childForceExpandWidth = false;
            Button play = CreateButton(toolbar, "START / PAUSE", Accent, 230f, out _);
            play.onClick.AddListener(() => PlaybackPressed?.Invoke());
            Button speed = CreateButton(toolbar, string.Empty, PanelLight, 190f, out speedText);
            speed.onClick.AddListener(() => SpeedPressed?.Invoke());
        }

        private InputField CreateInput(Transform parent, string placeholderValue)
        {
            GameObject fieldObject = new GameObject("Search", typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            fieldObject.transform.SetParent(parent, false);
            fieldObject.GetComponent<Image>().color = Background;
            fieldObject.GetComponent<LayoutElement>().preferredHeight = 58f;
            InputField field = fieldObject.GetComponent<InputField>();
            Text text = CreateText(fieldObject.transform, string.Empty, 17, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            Stretch((RectTransform)text.transform, 16f, 8f, 16f, 8f);
            Text placeholder = CreateText(fieldObject.transform, placeholderValue, 17, FontStyle.Italic, Muted, TextAnchor.MiddleLeft);
            Stretch((RectTransform)placeholder.transform, 16f, 8f, 16f, 8f);
            field.textComponent = text;
            field.placeholder = placeholder;
            return field;
        }

        private Dropdown CreateDropdown(Transform parent)
        {
            GameObject dropdownObject = new GameObject("Animation Dropdown", typeof(RectTransform), typeof(Image), typeof(Dropdown), typeof(LayoutElement));
            dropdownObject.transform.SetParent(parent, false);
            dropdownObject.GetComponent<Image>().color = PanelLight;
            dropdownObject.GetComponent<LayoutElement>().preferredHeight = 58f;
            Dropdown dropdown = dropdownObject.GetComponent<Dropdown>();
            Text caption = CreateText(dropdownObject.transform, string.Empty, 17, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            Stretch((RectTransform)caption.transform, 18f, 8f, 50f, 8f);
            dropdown.captionText = caption;
            RectTransform template = CreatePanel(dropdownObject.transform, "Template", PanelLight);
            template.anchorMin = new Vector2(0f, 0f);
            template.anchorMax = new Vector2(1f, 0f);
            template.pivot = new Vector2(0.5f, 1f);
            template.sizeDelta = new Vector2(0f, 320f);
            template.gameObject.SetActive(false);
            var scroll = template.gameObject.AddComponent<ScrollRect>();
            RectTransform viewport = CreatePanel(template, "Viewport", Panel);
            Stretch(viewport, 0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RectTransform content = CreatePanel(viewport, "Content", Color.clear);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 44f);
            Toggle item = new GameObject("Item", typeof(RectTransform), typeof(Toggle)).GetComponent<Toggle>();
            item.transform.SetParent(content, false);
            RectTransform itemRect = (RectTransform)item.transform;
            itemRect.anchorMin = new Vector2(0f, 0.5f);
            itemRect.anchorMax = new Vector2(1f, 0.5f);
            itemRect.sizeDelta = new Vector2(0f, 44f);
            Image itemBackground = item.gameObject.AddComponent<Image>();
            itemBackground.color = PanelLight;
            Text itemText = CreateText(item.transform, "Animation", 15, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            Stretch((RectTransform)itemText.transform, 14f, 4f, 8f, 4f);
            dropdown.template = template;
            dropdown.itemText = itemText;
            scroll.viewport = viewport;
            scroll.content = content;
            return dropdown;
        }

        private Button CreateButton(Transform parent, string label, Color color, float width, out Text text)
        {
            GameObject buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.GetComponent<Image>().color = color;
            LayoutElement layout = buttonObject.GetComponent<LayoutElement>();
            layout.preferredHeight = 50f;
            if (width > 0f)
            {
                layout.preferredWidth = width;
            }
            text = CreateText(buttonObject.transform, label, 15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch((RectTransform)text.transform, 10f, 4f, 10f, 4f);
            return buttonObject.GetComponent<Button>();
        }

        private Text CreateText(Transform parent, string value, int size, FontStyle style, Color color, TextAnchor anchor)
        {
            GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            gameObject.GetComponent<Image>().color = color;
            return gameObject.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }
}
