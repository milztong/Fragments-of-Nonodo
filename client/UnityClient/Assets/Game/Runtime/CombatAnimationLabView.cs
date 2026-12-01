using System;
using System.Collections.Generic;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Touch-friendly controls for previewing combat animations. This view reports intent
    /// only; scenario creation and playback are coordinated by CombatAnimationLabController.
    /// </summary>
    internal sealed class CombatAnimationLabView : MonoBehaviour
    {
        private static readonly Color Panel = FromHex("182033");
        private static readonly Color PanelLight = FromHex("283650");
        private static readonly Color Selected = FromHex("F2B84B");
        private static readonly Color Player = FromHex("36A4D9");
        private static readonly Color Enemy = FromHex("8D5BD1");
        private static readonly Color White = FromHex("F4F7FC");
        private static readonly Color Muted = FromHex("93A0B6");

        private readonly Dictionary<CombatPreviewScenario, ButtonWidget> scenarioButtons =
            new Dictionary<CombatPreviewScenario, ButtonWidget>();

        private GameObject canvasObject;
        private Text statusText;
        private Text speedText;
        private Button replayButton;
        private CanvasGroup selectionGroup;
        private Text characterNameText;
        private CharacterId displayedCharacterId = CharacterId.Rain;
        private GameObject spriteDuelPreviewFrame;
        private RawImage spriteDuelPreviewSurface;

        public event Action ClosePressed;
        public event Action ReplayPressed;
        public event Action SpeedPressed;
        public event Action<CharacterId> CharacterSelected;
        public event Action<CombatPreviewScenario> ScenarioSelected;

        private void Awake()
        {
            Build();
            Hide();
        }

        public void Show()
        {
            canvasObject.SetActive(true);
        }

        public void Hide()
        {
            if (canvasObject != null)
            {
                canvasObject.SetActive(false);
            }
        }

        public void SetSpriteDuelPreview(Texture texture, bool visible)
        {
            if (spriteDuelPreviewSurface != null)
            {
                spriteDuelPreviewSurface.texture = texture;
            }

            if (spriteDuelPreviewFrame != null)
            {
                spriteDuelPreviewFrame.SetActive(visible);
            }
        }

        public void Render(
            CharacterId selectedCharacterId,
            CombatPreviewScenario selectedScenario,
            float speed,
            bool isPlaying)
        {
            displayedCharacterId = selectedCharacterId;
            characterNameText.text = CharacterRoster.DisplayName(selectedCharacterId).ToUpperInvariant();

            foreach (KeyValuePair<CombatPreviewScenario, ButtonWidget> entry in scenarioButtons)
            {
                entry.Value.SetSelected(entry.Key == selectedScenario);
            }

            statusText.text = isPlaying
                ? "VORSCHAU LÄUFT"
                : "BEREIT · Szenario wählen oder erneut abspielen";
            statusText.color = isPlaying ? Selected : Muted;
            speedText.text = "TEMPO  " + speed.ToString("0.0").Replace('.', ',') + "×";
            replayButton.interactable = !isPlaying;
            selectionGroup.alpha = isPlaying ? 0f : 1f;
            selectionGroup.interactable = !isPlaying;
            selectionGroup.blocksRaycasts = !isPlaying;
        }

        private void Build()
        {
            canvasObject = new GameObject("Combat Animation Lab", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Image inputShield = CreateImage(canvasObject.transform, "Lab Input Shield", new Color(0f, 0f, 0f, 0.02f));
            Stretch(inputShield.rectTransform);
            inputShield.raycastTarget = true;

            BuildDuelPreviewSurface();
            BuildHeader();
            BuildSelectionPanel();
            BuildToolbar();
        }

        private void BuildDuelPreviewSurface()
        {
            RectTransform frame = CreatePanel(
                canvasObject.transform,
                "Duel Sprite Preview Frame",
                new Color(0.035f, 0.04f, 0.055f, 1f));
            frame.anchorMin = new Vector2(0f, 0.105f);
            frame.anchorMax = new Vector2(1f, 0.9f);
            frame.offsetMin = Vector2.zero;
            frame.offsetMax = Vector2.zero;
            spriteDuelPreviewFrame = frame.gameObject;

            GameObject surfaceObject = new GameObject(
                "Duel Sprite Preview Surface",
                typeof(RectTransform),
                typeof(RawImage),
                typeof(AspectRatioFitter));
            surfaceObject.transform.SetParent(frame, false);
            spriteDuelPreviewSurface = surfaceObject.GetComponent<RawImage>();
            spriteDuelPreviewSurface.color = Color.white;
            spriteDuelPreviewSurface.raycastTarget = false;
            AspectRatioFitter fitter = surfaceObject.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1536f / 720f;
            Stretch(surfaceObject.GetComponent<RectTransform>());
            spriteDuelPreviewFrame.SetActive(false);
        }

        private void BuildHeader()
        {
            RectTransform header = CreatePanel(canvasObject.transform, "Lab Header", Panel);
            header.anchorMin = new Vector2(0f, 0.9f);
            header.anchorMax = Vector2.one;
            header.offsetMin = Vector2.zero;
            header.offsetMax = Vector2.zero;

            Text title = CreateText(header, "COMBAT ANIMATION LAB", 28, FontStyle.Bold, White, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = new Vector2(0.025f, 0f);
            title.rectTransform.anchorMax = new Vector2(0.48f, 1f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            statusText = CreateText(header, string.Empty, 17, FontStyle.Bold, Muted, TextAnchor.MiddleRight);
            statusText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            statusText.rectTransform.anchorMax = new Vector2(0.97f, 1f);
            statusText.rectTransform.offsetMin = Vector2.zero;
            statusText.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildSelectionPanel()
        {
            RectTransform panel = CreatePanel(canvasObject.transform, "Lab Selection Panel", new Color(
                Panel.r, Panel.g, Panel.b, 0.94f));
            selectionGroup = panel.gameObject.AddComponent<CanvasGroup>();
            panel.anchorMin = new Vector2(0.018f, 0.13f);
            panel.anchorMax = new Vector2(0.245f, 0.875f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 18, 18);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreateLabel(panel, "KÄMPFER");
            BuildCharacterSelector(panel);
            CreateSpacer(panel, 10f);
            CreateLabel(panel, "SZENARIO");
            RectTransform scenarioGrid = CreateRect(panel, "Scenario Grid");
            var grid = scenarioGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(185f, 42f);
            grid.spacing = new Vector2(6f, 6f);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            scenarioGrid.gameObject.AddComponent<LayoutElement>().preferredHeight = 378f;
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.LightAttack, "LEICHT");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.HeavyAttack, "SCHWER");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.Greatsword, "GROSSSCHWERT");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.ClassAttack, "KLASSE");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.Counter, "KONTER");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.FiveHitCombo, "5ER-KOMBO");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.RainTripleCut, "KARTE: 3-SCHNITT");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.BonusDamage, "BONUS");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.Healing, "HEILUNG");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.LifeSteal, "KARTENRAUB");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.Shield, "SCHILD");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.Critical, "BUILD: KRIT");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.Bleed, "BUILD: BLUT");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.Poison, "BUILD: GIFT");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.LifeDrain, "BUILD: RAUB");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.BossTransformation, "BOSS-PHASE");
            AddScenarioButton(scenarioGrid, CombatPreviewScenario.BossCombo, "BOSS-KOMBO");
        }

        private void BuildToolbar()
        {
            RectTransform toolbar = CreatePanel(canvasObject.transform, "Lab Toolbar", Panel);
            toolbar.anchorMin = new Vector2(0f, 0f);
            toolbar.anchorMax = new Vector2(1f, 0.105f);
            toolbar.offsetMin = Vector2.zero;
            toolbar.offsetMax = Vector2.zero;

            var row = toolbar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(40, 40, 15, 15);
            row.spacing = 16f;
            row.childAlignment = TextAnchor.MiddleRight;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;

            RectTransform hint = CreateRect(toolbar, "Lab Hint");
            hint.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text hintText = CreateText(hint,
                "Vorschauen verwenden dieselben Regeln und Animationen wie der echte Kampf.",
                16, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
            Stretch(hintText.rectTransform);

            Button speedButton = CreateButton(toolbar, "Lab Speed Button", PanelLight, 210f, out speedText);
            speedButton.onClick.AddListener(() => SpeedPressed?.Invoke());
            replayButton = CreateButton(toolbar, "Lab Replay Button", Selected, 280f, out _);
            replayButton.GetComponentInChildren<Text>().text = "ERNEUT ABSPIELEN";
            replayButton.onClick.AddListener(() => ReplayPressed?.Invoke());
            Button closeButton = CreateButton(toolbar, "Lab Close Button", FromHex("A4414B"), 190f, out _);
            closeButton.GetComponentInChildren<Text>().text = "SCHLIESSEN";
            closeButton.onClick.AddListener(() => ClosePressed?.Invoke());
        }

        private void BuildCharacterSelector(Transform parent)
        {
            RectTransform row = CreateRect(parent, "Character Selector");
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 43f;

            Button previous = CreateButton(row, "Previous Character", PanelLight, 48f, out Text previousText);
            previousText.text = "‹";
            previous.onClick.AddListener(() => SelectRelativeCharacter(-1));

            RectTransform namePanel = CreatePanel(row, "Selected Character", Player);
            LayoutElement nameLayout = namePanel.gameObject.AddComponent<LayoutElement>();
            nameLayout.flexibleWidth = 1f;
            nameLayout.preferredHeight = 43f;
            characterNameText = CreateText(
                namePanel,
                CharacterRoster.DisplayName(displayedCharacterId).ToUpperInvariant(),
                16,
                FontStyle.Bold,
                White,
                TextAnchor.MiddleCenter);
            Stretch(characterNameText.rectTransform);

            Button next = CreateButton(row, "Next Character", PanelLight, 48f, out Text nextText);
            nextText.text = "›";
            next.onClick.AddListener(() => SelectRelativeCharacter(1));
        }

        private void SelectRelativeCharacter(int offset)
        {
            IReadOnlyList<CharacterDefinition> roster = CharacterRoster.All;
            int currentIndex = 0;
            for (int index = 0; index < roster.Count; index++)
            {
                if (roster[index].Id == displayedCharacterId)
                {
                    currentIndex = index;
                    break;
                }
            }

            int nextIndex = (currentIndex + offset + roster.Count) % roster.Count;
            CharacterSelected?.Invoke(roster[nextIndex].Id);
        }

        private void AddScenarioButton(Transform parent, CombatPreviewScenario scenario, string label)
        {
            Button button = CreateButton(parent, "Lab " + label, PanelLight, -1f, out Text text);
            text.text = label;
            text.fontSize = 14;
            button.onClick.AddListener(() => ScenarioSelected?.Invoke(scenario));
            scenarioButtons.Add(scenario, new ButtonWidget(button, button.GetComponent<Image>(), text));
        }

        private static void CreateLabel(Transform parent, string label)
        {
            Text text = CreateText(parent, label, 14, FontStyle.Bold, Muted, TextAnchor.MiddleLeft);
            LayoutElement layout = text.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 24f;
        }

        private static void CreateSpacer(Transform parent, float height)
        {
            RectTransform spacer = CreateRect(parent, "Spacer");
            spacer.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            Color color,
            float width,
            out Text text)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button),
                typeof(LayoutElement));
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.GetComponent<Image>();
            image.color = color;
            Button button = buttonObject.GetComponent<Button>();
            LayoutElement layout = buttonObject.GetComponent<LayoutElement>();
            layout.preferredHeight = 43f;
            if (width > 0f)
            {
                layout.preferredWidth = width;
            }

            text = CreateText(buttonObject.transform, string.Empty, 16, FontStyle.Bold, White, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            return button;
        }

        private static Text CreateText(
            Transform parent,
            string content,
            int size,
            FontStyle style,
            Color color,
            TextAnchor alignment)
        {
            GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            return CreateImage(parent, name, color).rectTransform;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Color FromHex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }

        private sealed class ButtonWidget
        {
            private readonly Button button;
            private readonly Image background;
            private readonly Text text;

            public ButtonWidget(Button button, Image background, Text text)
            {
                this.button = button;
                this.background = background;
                this.text = text;
            }

            public void SetSelected(bool selected)
            {
                background.color = selected ? Selected : PanelLight;
                text.color = selected ? Panel : White;
                button.transform.localScale = selected ? Vector3.one * 1.025f : Vector3.one;
            }
        }
    }
}
