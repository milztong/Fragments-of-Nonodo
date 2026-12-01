using System;
using System.Collections.Generic;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Mobile landscape view. It owns Unity UI objects and reports user intent only;
    /// it never mutates match state or evaluates combat rules.
    /// </summary>
    internal sealed class BattleScreenView : MonoBehaviour
    {
        private static readonly Color Background = FromHex("111522");
        private static readonly Color Panel = FromHex("1B2334");
        private static readonly Color PanelLight = FromHex("273249");
        private static readonly Color Attack = FromHex("B94B4B");
        private static readonly Color Defense = FromHex("3978B7");
        private static readonly Color Player = FromHex("36A4D9");
        private static readonly Color Enemy = FromHex("8D5BD1");
        private static readonly Color Gold = FromHex("F2B84B");
        private static readonly Color Muted = FromHex("8D98AB");
        private static readonly Color White = FromHex("F4F7FC");

        private readonly List<SlotWidgets> playerAttackSlots = new List<SlotWidgets>();
        private readonly List<SlotWidgets> playerDefenseSlots = new List<SlotWidgets>();
        private readonly List<SlotWidgets> enemyAttackSlots = new List<SlotWidgets>();
        private readonly List<SlotWidgets> enemyDefenseSlots = new List<SlotWidgets>();

        private Font font;
        private BattleScreenLayoutAsset layout;
        private RectTransform safeArea;
        private RectTransform opponentPanel;
        private RectTransform battleStage;
        private RectTransform playerPlanPanel;
        private RectTransform actionTray;
        private RectTransform footerPanel;
        private RectTransform enemyAttackRow;
        private RectTransform enemyDefenseRow;
        private BattleScreenPresentationMode presentationMode;
        private bool hasPresentationMode;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private HealthWidgets playerHealth;
        private HealthWidgets enemyHealth;
        private Text roundText;
        private Text phaseText;
        private Text initiativeText;
        private Text cursorText;
        private Text hintText;
        private Text attackOwnerText;
        private Text attackTitleText;
        private Text attackDetailText;
        private Text defenseOwnerText;
        private Text defenseTitleText;
        private Text defenseDetailText;
        private Text outcomeText;
        private Text stageMessageText;
        private Text logText;
        private Image attackCard;
        private Image defenseCard;
        private RectTransform attackChoiceContent;
        private RectTransform defenseChoiceContent;
        private Button confirmButton;
        private Text confirmButtonText;
        private Button nextRoundButton;
        private Button restartButton;
        private Button continueButton;
        private Button animationLabButton;
        private Button spriteBrowserButton;
        private Text playerFighterNameText;
        private Text enemyFighterNameText;
        private Text playerWeaponTitleText;
        private Text playerWeaponDetailText;
        private Text enemyWeaponTitleText;
        private Text enemyWeaponDetailText;

        public event Action<AttackChoice> AttackChoiceSelected;
        public event Action<DefenseChoice> DefenseChoiceSelected;
        public event Action<int> AttackSlotPressed;
        public event Action<int> DefenseSlotPressed;
        public event Action ConfirmPressed;
        public event Action NextRoundPressed;
        public event Action RestartPressed;
        public event Action ContinuePressed;
        public event Action AnimationLabPressed;
        public event Action SpriteBrowserPressed;

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            layout = BattleScreenLayoutCatalog.LoadDefault();
            EnsureEventSystem();
            BuildScreen();
            ApplyPresentationMode(BattleScreenPresentationMode.Planning);
            ApplySafeArea(true);
        }

        private void Update()
        {
            ApplySafeArea(false);
        }

        public void Render(BattleScreenModel model)
        {
            ApplyPresentationMode(
                model.CanEdit
                    ? BattleScreenPresentationMode.Planning
                    : BattleScreenPresentationMode.Resolution);
            roundText.text = model.RoundText;
            phaseText.text = model.PhaseText;
            initiativeText.text = model.InitiativeText;
            cursorText.text = model.CursorText;
            hintText.text = model.HintText;
            playerWeaponTitleText.text = model.PlayerWeaponTitle;
            playerWeaponDetailText.text = model.PlayerWeaponDetail;
            enemyWeaponTitleText.text = model.EnemyWeaponTitle;
            enemyWeaponDetailText.text = model.EnemyWeaponDetail;

            RenderHealth(playerHealth, model.PlayerHealth, BattleRules.StartingHealth);
            RenderHealth(enemyHealth, model.EnemyHealth, BattleRules.StartingHealth);
            RenderSlots(playerAttackSlots, model.PlayerAttackSlots, model.CanEdit, Attack);
            RenderSlots(playerDefenseSlots, model.PlayerDefenseSlots, model.CanEdit, Defense);
            RenderHiddenSlots(enemyAttackSlots, model.EnemyAttackCursor, model.IsResolving, Attack);
            RenderHiddenSlots(enemyDefenseSlots, model.EnemyDefenseCursor, model.IsResolving, Defense);
            RenderAttackChoices(model.AttackChoices, model.CanEdit);
            RenderDefenseChoices(model.DefenseChoices, model.CanEdit);
            RenderComparison(model.Comparison, model.IsResolving);

            logText.text = model.RecentLog.Count == 0
                ? string.Empty
                : string.Join("\n", model.RecentLog);

            confirmButton.gameObject.SetActive(model.CanEdit);
            confirmButton.interactable = model.CanConfirm;
            confirmButtonText.text = model.CanConfirm ? "PLAN BESTÄTIGEN" : "ALLE 10 FELDER BELEGEN";
            nextRoundButton.gameObject.SetActive(model.ShowNextRound);
            restartButton.gameObject.SetActive(model.ShowRestart);
            continueButton.gameObject.SetActive(model.ShowContinue);
            animationLabButton.interactable = !model.IsResolving;
            spriteBrowserButton.interactable = !model.IsResolving;
        }

        public void ConfigureFighters(
            CharacterId playerCharacterId,
            CharacterId enemyCharacterId,
            string encounterName)
        {
            string playerLabel = CharacterLabel(playerCharacterId);
            string enemyCharacterIdLabel = CharacterLabel(enemyCharacterId);
            string enemyDisplayLabel = string.IsNullOrWhiteSpace(encounterName)
                ? enemyCharacterIdLabel
                : encounterName.ToUpperInvariant();
            playerHealth.Name.text = playerLabel;
            enemyHealth.Name.text = enemyDisplayLabel;
            playerFighterNameText.text = playerLabel;
            enemyFighterNameText.text = enemyDisplayLabel;
        }

        private void BuildScreen()
        {
            GameObject canvasObject = new GameObject("Mobile Battle Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = layout.referenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = layout.screenMatch;

            Image backdrop = CreateImage(canvasObject.transform, "Backdrop", Background);
            Stretch(backdrop.rectTransform);

            safeArea = CreateRect(canvasObject.transform, "Safe Area");
            var vertical = safeArea.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(
                layout.safeHorizontalPadding,
                layout.safeHorizontalPadding,
                layout.safeVerticalPadding,
                layout.safeVerticalPadding);
            vertical.spacing = layout.rootSpacing;
            vertical.childAlignment = TextAnchor.UpperCenter;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;

            BuildOpponentPanel();
            BuildStagePanel();
            BuildPlayerPlanPanel();
            BuildChoicePanel();
            BuildFooter();
        }

        private void BuildOpponentPanel()
        {
            RectTransform panel = CreatePanel(
                safeArea,
                "Opponent",
                Panel,
                layout.resolutionOpponentHeight);
            opponentPanel = panel;
            VerticalLayoutGroup vertical = AddVerticalLayout(panel, 8, 7f);
            vertical.childForceExpandHeight = false;

            enemyHealth = CreateHealthRow(panel, "LASSWELL", Enemy);
            enemyAttackSlots.AddRange(CreateSlotRow(
                panel,
                "ANGRIFF",
                false,
                null,
                out enemyAttackRow));
            enemyDefenseSlots.AddRange(CreateSlotRow(
                panel,
                "VERTEIDIGUNG",
                false,
                null,
                out enemyDefenseRow));
        }

        private void BuildStagePanel()
        {
            RectTransform stage = CreatePanel(safeArea, "Battle Stage", FromHex("151D2B"), -1f, 1f);
            battleStage = stage;
            var horizontal = stage.gameObject.AddComponent<HorizontalLayoutGroup>();
            horizontal.padding = new RectOffset(18, 18, 14, 14);
            horizontal.spacing = 14f;
            horizontal.childAlignment = TextAnchor.MiddleCenter;
            horizontal.childControlWidth = true;
            horizontal.childControlHeight = true;
            horizontal.childForceExpandHeight = true;
            horizontal.childForceExpandWidth = false;

            enemyFighterNameText = BuildFighterPlaceholder(
                stage,
                "LASSWELL",
                "●\n╱│╲\n╱ ╲",
                Enemy,
                out enemyWeaponTitleText,
                out enemyWeaponDetailText);
            BuildComparisonArea(stage);
            playerFighterNameText = BuildFighterPlaceholder(
                stage,
                "RAIN",
                "●\n╱│╲\n╱ ╲",
                Player,
                out playerWeaponTitleText,
                out playerWeaponDetailText);
        }

        private Text BuildFighterPlaceholder(
            Transform parent,
            string name,
            string figure,
            Color color,
            out Text weaponTitle,
            out Text weaponDetail)
        {
            RectTransform fighter = CreatePanel(parent, name, new Color(color.r, color.g, color.b, 0.13f), -1f);
            LayoutElement layout = fighter.gameObject.GetComponent<LayoutElement>();
            layout.preferredWidth = this.layout.fighterWidth;
            layout.flexibleWidth = 0f;
            VerticalLayoutGroup vertical = AddVerticalLayout(fighter, 8, 2f);
            vertical.childAlignment = TextAnchor.MiddleCenter;
            vertical.childForceExpandHeight = false;

            Text nameText = CreateText(
                fighter,
                name,
                18,
                FontStyle.Bold,
                color,
                TextAnchor.MiddleCenter,
                42f);
            CreateText(fighter, figure, 42, FontStyle.Normal, White, TextAnchor.MiddleCenter, 130f);
            weaponTitle = CreateText(
                fighter,
                "WAFFE",
                13,
                FontStyle.Bold,
                Gold,
                TextAnchor.MiddleCenter,
                22f);
            weaponTitle.gameObject.name = name + " Weapon Title";
            weaponDetail = CreateText(
                fighter,
                string.Empty,
                11,
                FontStyle.Bold,
                Muted,
                TextAnchor.UpperCenter,
                48f);
            weaponDetail.gameObject.name = name + " Weapon Detail";
            return nameText;
        }

        private void BuildComparisonArea(Transform parent)
        {
            RectTransform area = CreateRect(parent, "Comparison Area");
            LayoutElement layout = area.gameObject.AddComponent<LayoutElement>();
            layout.flexibleWidth = 1f;
            layout.minWidth = this.layout.comparisonMinWidth;
            var vertical = area.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.spacing = 8f;
            vertical.childAlignment = TextAnchor.MiddleCenter;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;

            initiativeText = CreateText(area, string.Empty, 24, FontStyle.Bold, Gold, TextAnchor.MiddleCenter, 32f);
            cursorText = CreateText(area, string.Empty, 14, FontStyle.Normal, Muted, TextAnchor.MiddleCenter, 22f);

            RectTransform cards = CreateRect(area, "Revealed Cards");
            LayoutElement cardsLayout = cards.gameObject.AddComponent<LayoutElement>();
            cardsLayout.preferredHeight = 120f;
            var cardsRow = cards.gameObject.AddComponent<HorizontalLayoutGroup>();
            cardsRow.spacing = 12f;
            cardsRow.childAlignment = TextAnchor.MiddleCenter;
            cardsRow.childControlWidth = true;
            cardsRow.childControlHeight = true;
            cardsRow.childForceExpandWidth = true;
            cardsRow.childForceExpandHeight = true;

            attackCard = CreateComparisonCard(cards, Attack, out attackOwnerText, out attackTitleText, out attackDetailText);
            defenseCard = CreateComparisonCard(cards, Defense, out defenseOwnerText, out defenseTitleText, out defenseDetailText);

            stageMessageText = CreateText(area, "Im Kampf werden hier die Aktionen aufgedeckt.", 17,
                FontStyle.Italic, Muted, TextAnchor.MiddleCenter, 32f);
            outcomeText = CreateText(area, string.Empty, 22, FontStyle.Bold, Gold, TextAnchor.MiddleCenter, 34f);
            logText = CreateText(area, string.Empty, 13, FontStyle.Normal, Muted, TextAnchor.UpperCenter, 54f);
        }

        private void BuildPlayerPlanPanel()
        {
            RectTransform panel = CreatePanel(
                safeArea,
                "Player Plan",
                Panel,
                layout.planningPlayerHeight);
            playerPlanPanel = panel;
            VerticalLayoutGroup vertical = AddVerticalLayout(panel, 8, 7f);
            vertical.childForceExpandHeight = false;

            playerHealth = CreateHealthRow(panel, "RAIN", Player);
            playerAttackSlots.AddRange(CreateSlotRow(
                panel,
                "ANGRIFF",
                true,
                index => AttackSlotPressed?.Invoke(index),
                out _));
            playerDefenseSlots.AddRange(CreateSlotRow(
                panel,
                "VERTEIDIGUNG",
                true,
                index => DefenseSlotPressed?.Invoke(index),
                out _));
        }

        private void BuildChoicePanel()
        {
            RectTransform tray = CreatePanel(
                safeArea,
                "Action Tray",
                FromHex("141B29"),
                layout.planningTrayHeight);
            actionTray = tray;
            var horizontal = tray.gameObject.AddComponent<HorizontalLayoutGroup>();
            horizontal.padding = new RectOffset(10, 10, 9, 9);
            horizontal.spacing = 12f;
            horizontal.childAlignment = TextAnchor.UpperCenter;
            horizontal.childControlWidth = true;
            horizontal.childControlHeight = true;
            horizontal.childForceExpandHeight = true;
            horizontal.childForceExpandWidth = false;

            RectTransform attackArea = CreateChoiceArea(tray, "ANGRIFF & HANDKARTEN", 2f, out attackChoiceContent);
            attackArea.gameObject.GetComponent<LayoutElement>().minWidth =
                layout.attackAreaMinWidth;
            RectTransform defenseArea = CreateChoiceArea(tray, "VERTEIDIGUNG", 1f, out defenseChoiceContent);
            defenseArea.gameObject.GetComponent<LayoutElement>().minWidth =
                layout.defenseAreaMinWidth;
        }

        private RectTransform CreateChoiceArea(Transform parent, string heading, float flexibleWidth, out RectTransform content)
        {
            RectTransform area = CreateRect(parent, heading);
            LayoutElement areaLayout = area.gameObject.AddComponent<LayoutElement>();
            areaLayout.flexibleWidth = flexibleWidth;
            VerticalLayoutGroup vertical = AddVerticalLayout(area, 0, 4f);
            vertical.childForceExpandHeight = false;

            CreateText(area, heading, 15, FontStyle.Bold, Muted, TextAnchor.MiddleLeft, 24f);

            GameObject scrollObject = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
            scrollRectTransform.SetParent(area, false);
            scrollObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.18f);
            LayoutElement scrollLayout = scrollObject.AddComponent<LayoutElement>();
            scrollLayout.preferredHeight = 126f;
            scrollLayout.flexibleHeight = 1f;

            RectTransform viewport = CreateRect(scrollRectTransform, "Viewport");
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = CreateRect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.sizeDelta = Vector2.zero;
            var row = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(6, 6, 6, 6);
            row.spacing = 8f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = false;
            row.childControlHeight = true;
            row.childForceExpandHeight = true;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 35f;
            return area;
        }

        private void BuildFooter()
        {
            RectTransform footer = CreatePanel(
                safeArea,
                "Footer",
                Panel,
                layout.footerHeight);
            footerPanel = footer;
            var horizontal = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
            horizontal.padding = new RectOffset(14, 14, 8, 8);
            horizontal.spacing = 10f;
            horizontal.childAlignment = TextAnchor.MiddleCenter;
            horizontal.childControlHeight = true;
            horizontal.childControlWidth = true;
            horizontal.childForceExpandHeight = true;
            horizontal.childForceExpandWidth = false;

            RectTransform status = CreateRect(footer, "Status");
            LayoutElement statusLayout = status.gameObject.AddComponent<LayoutElement>();
            statusLayout.flexibleWidth = 1f;
            var statusVertical = status.gameObject.AddComponent<VerticalLayoutGroup>();
            statusVertical.spacing = 1f;
            statusVertical.childControlHeight = true;
            statusVertical.childControlWidth = true;
            statusVertical.childForceExpandHeight = false;
            roundText = CreateText(status, string.Empty, 14, FontStyle.Bold, Player, TextAnchor.MiddleLeft, 21f);
            phaseText = CreateText(status, string.Empty, 12, FontStyle.Bold, Muted, TextAnchor.MiddleLeft, 19f);

            hintText = CreateText(footer, string.Empty, 15, FontStyle.Normal, White, TextAnchor.MiddleCenter, -1f);
            hintText.gameObject.GetComponent<LayoutElement>().flexibleWidth = 2.2f;

            animationLabButton = CreateButton(footer, "ANIMATION LAB", PanelLight, 220f, out _);
            animationLabButton.onClick.AddListener(() => AnimationLabPressed?.Invoke());
            spriteBrowserButton = CreateButton(footer, "SPRITES", PanelLight, 160f, out _);
            spriteBrowserButton.onClick.AddListener(() => SpriteBrowserPressed?.Invoke());
            continueButton = CreateButton(footer, "FORTSETZEN", Defense, 220f, out _);
            continueButton.onClick.AddListener(() => ContinuePressed?.Invoke());
            confirmButton = CreateButton(footer, "Confirm", Gold, 340f, out confirmButtonText);
            confirmButton.onClick.AddListener(() => ConfirmPressed?.Invoke());
            nextRoundButton = CreateButton(footer, "NÄCHSTE RUNDE", Player, 300f, out _);
            nextRoundButton.onClick.AddListener(() => NextRoundPressed?.Invoke());
            restartButton = CreateButton(footer, "MATCH NEU STARTEN", Enemy, 300f, out _);
            restartButton.onClick.AddListener(() => RestartPressed?.Invoke());
        }

        private HealthWidgets CreateHealthRow(Transform parent, string fighterName, Color color)
        {
            RectTransform row = CreateRect(parent, fighterName + " HUD");
            LayoutElement rowLayout = row.gameObject.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = 32f;
            var horizontal = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            horizontal.spacing = 10f;
            horizontal.childAlignment = TextAnchor.MiddleCenter;
            horizontal.childControlHeight = true;
            horizontal.childControlWidth = true;
            horizontal.childForceExpandHeight = true;
            horizontal.childForceExpandWidth = false;

            Text name = CreateText(row, fighterName, 18, FontStyle.Bold, color, TextAnchor.MiddleLeft, -1f);
            name.gameObject.GetComponent<LayoutElement>().preferredWidth = 210f;

            RectTransform bar = CreatePanel(row, "Health Bar", FromHex("0D111B"), -1f);
            LayoutElement barLayout = bar.gameObject.GetComponent<LayoutElement>();
            barLayout.flexibleWidth = 1f;
            barLayout.preferredHeight = 18f;
            RectTransform fill = CreateImage(bar, "Fill", color).rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(2f, 2f);
            fill.offsetMax = new Vector2(-2f, -2f);

            Text value = CreateText(row, string.Empty, 15, FontStyle.Bold, White, TextAnchor.MiddleRight, -1f);
            value.gameObject.GetComponent<LayoutElement>().preferredWidth = 110f;
            return new HealthWidgets(name, fill, value);
        }

        private IReadOnlyList<SlotWidgets> CreateSlotRow(
            Transform parent,
            string label,
            bool interactive,
            Action<int> pressed,
            out RectTransform row)
        {
            row = CreateRect(parent, label + " Row");
            LayoutElement rowLayout = row.gameObject.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = layout.slotRowHeight;
            var horizontal = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            horizontal.spacing = 7f;
            horizontal.childAlignment = TextAnchor.MiddleCenter;
            horizontal.childControlHeight = true;
            horizontal.childControlWidth = true;
            horizontal.childForceExpandHeight = true;
            horizontal.childForceExpandWidth = true;

            Text rowLabel = CreateText(row, label, 13, FontStyle.Bold,
                label == "ANGRIFF" ? Attack : Defense, TextAnchor.MiddleLeft, -1f);
            rowLabel.gameObject.GetComponent<LayoutElement>().preferredWidth = 150f;
            rowLabel.gameObject.GetComponent<LayoutElement>().flexibleWidth = 0f;

            var widgets = new List<SlotWidgets>();
            for (int index = 0; index < BattleRules.SlotsPerQueue; index++)
            {
                int captured = index;
                Button button = CreateButton(row, string.Empty, PanelLight, -1f, out Text title);
                LayoutElement buttonLayout = button.gameObject.GetComponent<LayoutElement>();
                buttonLayout.flexibleWidth = 1f;

                Text detail = CreateText(button.transform, string.Empty, 11, FontStyle.Normal, Muted,
                    TextAnchor.LowerCenter, -1f);
                RectTransform detailRect = detail.rectTransform;
                detailRect.anchorMin = new Vector2(0f, 0f);
                detailRect.anchorMax = new Vector2(1f, 0.45f);
                detailRect.offsetMin = new Vector2(3f, 1f);
                detailRect.offsetMax = new Vector2(-3f, 1f);

                RectTransform titleRect = title.rectTransform;
                titleRect.anchorMin = new Vector2(0f, 0.38f);
                titleRect.anchorMax = Vector2.one;
                titleRect.offsetMin = new Vector2(3f, 0f);
                titleRect.offsetMax = new Vector2(-3f, -1f);
                title.fontSize = 13;

                button.interactable = interactive;
                if (interactive && pressed != null)
                {
                    button.onClick.AddListener(() => pressed(captured));
                }

                widgets.Add(new SlotWidgets(button, button.GetComponent<Image>(), title, detail));
            }

            return widgets;
        }

        private Image CreateComparisonCard(
            Transform parent,
            Color color,
            out Text owner,
            out Text title,
            out Text detail)
        {
            Image card = CreateImage(parent, "Card", new Color(color.r, color.g, color.b, 0.3f));
            LayoutElement layout = card.gameObject.AddComponent<LayoutElement>();
            layout.flexibleWidth = 1f;
            var vertical = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(8, 8, 6, 6);
            vertical.spacing = 1f;
            vertical.childAlignment = TextAnchor.MiddleCenter;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;

            owner = CreateText(card.transform, string.Empty, 12, FontStyle.Bold, Muted, TextAnchor.MiddleCenter, 20f);
            title = CreateText(card.transform, string.Empty, 20, FontStyle.Bold, White, TextAnchor.MiddleCenter, 48f);
            detail = CreateText(card.transform, string.Empty, 13, FontStyle.Normal, White, TextAnchor.MiddleCenter, 22f);
            return card;
        }

        private void RenderHealth(HealthWidgets widgets, int health, int maximum)
        {
            float ratio = maximum <= 0 ? 0f : Mathf.Clamp01((float)health / maximum);
            widgets.Fill.anchorMax = new Vector2(ratio, 1f);
            widgets.Value.text = health + " / " + maximum + " LP";
        }

        private static void RenderSlots(
            IReadOnlyList<SlotWidgets> widgets,
            IReadOnlyList<ActionSlotModel> models,
            bool canEdit,
            Color categoryColor)
        {
            for (int index = 0; index < widgets.Count; index++)
            {
                SlotWidgets widget = widgets[index];
                ActionSlotModel model = models[index];
                widget.Title.text = model.Title;
                widget.Detail.text = model.Detail;
                widget.Button.interactable = canEdit;
                widget.Background.color = model.IsActive
                    ? Gold
                    : model.IsEmpty
                        ? new Color(0.12f, 0.15f, 0.22f, 1f)
                        : new Color(categoryColor.r, categoryColor.g, categoryColor.b, 0.55f);
                widget.Title.color = model.IsActive ? Background : White;
                widget.Detail.color = model.IsActive ? Background : Muted;
            }
        }

        private static void RenderHiddenSlots(
            IReadOnlyList<SlotWidgets> widgets,
            int activeCursor,
            bool resolving,
            Color categoryColor)
        {
            for (int index = 0; index < widgets.Count; index++)
            {
                bool active = resolving && index == activeCursor;
                widgets[index].Title.text = (index + 1) + " · VERDECKT";
                widgets[index].Detail.text = index < activeCursor ? "verbraucht" : "?";
                widgets[index].Background.color = active
                    ? Gold
                    : new Color(categoryColor.r, categoryColor.g, categoryColor.b, 0.24f);
                widgets[index].Title.color = active ? Background : White;
                widgets[index].Detail.color = active ? Background : Muted;
            }
        }

        private void RenderAttackChoices(IReadOnlyList<AttackChoiceModel> choices, bool canEdit)
        {
            ClearChildren(attackChoiceContent);
            foreach (AttackChoiceModel choice in choices)
            {
                AttackChoiceModel captured = choice;
                Color color = choice.IsSelected ? Gold : choice.IsAssigned ? Player : Attack;
                Button button = CreateChoiceButton(attackChoiceContent, choice.Title, choice.Detail, color);
                button.interactable = canEdit;
                button.onClick.AddListener(() => AttackChoiceSelected?.Invoke(captured.Choice));
            }
        }

        private void RenderDefenseChoices(IReadOnlyList<DefenseChoiceModel> choices, bool canEdit)
        {
            ClearChildren(defenseChoiceContent);
            foreach (DefenseChoiceModel choice in choices)
            {
                DefenseChoiceModel captured = choice;
                Button button = CreateChoiceButton(
                    defenseChoiceContent,
                    choice.Title,
                    choice.Detail,
                    choice.IsSelected ? Gold : choice.IsAssigned ? Player : Defense);
                button.interactable = canEdit;
                button.onClick.AddListener(() => DefenseChoiceSelected?.Invoke(captured.Choice));
            }
        }

        private Button CreateChoiceButton(Transform parent, string title, string detail, Color color)
        {
            Button button = CreateButton(
                parent,
                title,
                color,
                layout.choiceWidth,
                out Text titleText);
            LayoutElement buttonLayout = button.gameObject.GetComponent<LayoutElement>();
            buttonLayout.preferredHeight = layout.choiceHeight;
            buttonLayout.minHeight = 80f;
            titleText.alignment = TextAnchor.UpperCenter;
            titleText.fontSize = 15;
            titleText.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            titleText.rectTransform.offsetMin = new Vector2(5f, 0f);

            Text detailText = CreateText(button.transform, detail, 11, FontStyle.Normal, White,
                TextAnchor.LowerCenter, -1f);
            detailText.rectTransform.anchorMin = Vector2.zero;
            detailText.rectTransform.anchorMax = new Vector2(1f, 0.42f);
            detailText.rectTransform.offsetMin = new Vector2(5f, 4f);
            detailText.rectTransform.offsetMax = new Vector2(-5f, 0f);
            return button;
        }

        private void RenderComparison(ComparisonViewModel comparison, bool resolving)
        {
            bool hasComparison = comparison != null;
            attackCard.gameObject.SetActive(hasComparison);
            defenseCard.gameObject.SetActive(hasComparison);
            outcomeText.gameObject.SetActive(hasComparison);
            stageMessageText.gameObject.SetActive(!hasComparison);

            if (!hasComparison)
            {
                stageMessageText.text = resolving
                    ? "Die Kampfbühne wird geöffnet …"
                    : "Plane deine zehn Felder. Hier erscheint anschließend der Kampf.";
                return;
            }

            attackOwnerText.text = comparison.AttackOwner;
            attackTitleText.text = comparison.AttackTitle;
            attackDetailText.text = comparison.AttackDetail;
            defenseOwnerText.text = comparison.DefenseOwner;
            defenseTitleText.text = comparison.DefenseTitle;
            defenseDetailText.text = comparison.DefenseDetail;
            outcomeText.text = comparison.Outcome;
            outcomeText.color = comparison.WasCountered ? Gold : White;
        }

        private Button CreateButton(Transform parent, string label, Color color, float width, out Text text)
        {
            GameObject buttonObject = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Image image = buttonObject.GetComponent<Image>();
            image.color = color;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.88f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.75f);
            button.colors = colors;

            LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
            if (width > 0f)
            {
                layout.preferredWidth = width;
                layout.minWidth = Mathf.Min(width, 110f);
            }

            text = CreateText(rect, label, 14, FontStyle.Bold, White, TextAnchor.MiddleCenter, -1f);
            Stretch(text.rectTransform, 5f);
            return button;
        }

        private Text CreateText(
            Transform parent,
            string content,
            int size,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            float preferredHeight)
        {
            GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            LayoutElement layout = textObject.AddComponent<LayoutElement>();
            if (preferredHeight > 0f)
            {
                layout.preferredHeight = preferredHeight;
            }

            return text;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Color color, float height, float flexibleHeight = 0f)
        {
            Image image = CreateImage(parent, name, color);
            LayoutElement layout = image.gameObject.AddComponent<LayoutElement>();
            if (height > 0f)
            {
                layout.preferredHeight = height;
            }

            layout.flexibleHeight = flexibleHeight;
            return image.rectTransform;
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

        private static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

        private static VerticalLayoutGroup AddVerticalLayout(RectTransform target, int padding, float spacing)
        {
            var layout = target.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            return layout;
        }

        internal BattleScreenPresentationMode PresentationMode => presentationMode;

        internal void ApplyPresentationMode(BattleScreenPresentationMode mode)
        {
            if (hasPresentationMode && presentationMode == mode)
            {
                return;
            }

            presentationMode = mode;
            hasPresentationMode = true;
            bool planning = mode == BattleScreenPresentationMode.Planning;

            enemyAttackRow.gameObject.SetActive(!planning);
            enemyDefenseRow.gameObject.SetActive(!planning);
            battleStage.gameObject.SetActive(!planning);
            playerPlanPanel.gameObject.SetActive(planning);
            actionTray.gameObject.SetActive(planning);
            footerPanel.gameObject.SetActive(true);

            LayoutElement opponentLayout = opponentPanel.GetComponent<LayoutElement>();
            opponentLayout.preferredHeight = planning
                ? layout.planningOpponentHeight
                : layout.resolutionOpponentHeight;
            LayoutRebuilder.MarkLayoutForRebuild(safeArea);
        }

        private void ApplySafeArea(bool force)
        {
            Rect current = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            if (!force && current == lastSafeArea && screenSize == lastScreenSize)
            {
                return;
            }

            lastSafeArea = current;
            lastScreenSize = screenSize;
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            safeArea.anchorMin = new Vector2(current.xMin / Screen.width, current.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(current.xMax / Screen.width, current.yMax / Screen.height);
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
        }

        private static void ClearChildren(Transform parent)
        {
            while (parent.childCount > 0)
            {
                Transform child = parent.GetChild(0);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var eventSystemObject = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(eventSystemObject);
        }

        private static Color FromHex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }

        private static string CharacterLabel(CharacterId characterId)
        {
            return CharacterRoster.DisplayName(characterId).ToUpperInvariant();
        }

        private sealed class SlotWidgets
        {
            public SlotWidgets(Button button, Image background, Text title, Text detail)
            {
                Button = button;
                Background = background;
                Title = title;
                Detail = detail;
            }

            public Button Button { get; }
            public Image Background { get; }
            public Text Title { get; }
            public Text Detail { get; }
        }

        private sealed class HealthWidgets
        {
            public HealthWidgets(Text name, RectTransform fill, Text value)
            {
                Name = name;
                Fill = fill;
                Value = value;
            }

            public Text Name { get; }
            public RectTransform Fill { get; }
            public Text Value { get; }
        }
    }
}
