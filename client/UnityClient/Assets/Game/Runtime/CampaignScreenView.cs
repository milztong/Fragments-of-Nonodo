using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class CampaignNodeViewModel
    {
        public CampaignNodeViewModel(
            string id,
            string title,
            string detail,
            CampaignNodeKind kind,
            IReadOnlyList<string> nextNodeIds,
            CampaignRouteNodeState state,
            bool selected)
        {
            Id = id;
            Title = title;
            Detail = detail;
            Kind = kind;
            NextNodeIds = nextNodeIds ?? throw new ArgumentNullException(nameof(nextNodeIds));
            State = state;
            Selected = selected;
        }

        public string Id { get; }
        public string Title { get; }
        public string Detail { get; }
        public CampaignNodeKind Kind { get; }
        public IReadOnlyList<string> NextNodeIds { get; }
        public CampaignRouteNodeState State { get; }
        public bool Available => State == CampaignRouteNodeState.Available;
        public bool Completed => State == CampaignRouteNodeState.Completed;
        public bool Abandoned => State == CampaignRouteNodeState.Abandoned;
        public bool Selected { get; }
    }

    internal sealed class CampaignNodePreviewViewModel
    {
        public CampaignNodePreviewViewModel(
            string id,
            string title,
            string typeLabel,
            string description,
            string rewardHint,
            string actionLabel,
            CampaignNodeKind kind,
            CampaignRouteNodeState state)
        {
            Id = id;
            Title = title;
            TypeLabel = typeLabel;
            Description = description;
            RewardHint = rewardHint;
            ActionLabel = actionLabel;
            Kind = kind;
            State = state;
        }

        public string Id { get; }
        public string Title { get; }
        public string TypeLabel { get; }
        public string Description { get; }
        public string RewardHint { get; }
        public string ActionLabel { get; }
        public CampaignNodeKind Kind { get; }
        public CampaignRouteNodeState State { get; }
        public bool CanEnter => State == CampaignRouteNodeState.Available;
    }

    internal sealed class CampaignRewardViewModel
    {
        public CampaignRewardViewModel(
            string id,
            string title,
            string detail,
            CampaignRewardKind kind)
        {
            Id = id;
            Title = title;
            Detail = detail;
            Kind = kind;
        }

        public string Id { get; }
        public string Title { get; }
        public string Detail { get; }
        public CampaignRewardKind Kind { get; }
    }

    internal sealed class CampaignWeaponViewModel
    {
        public CampaignWeaponViewModel(
            string instanceId,
            string displayName,
            string rarityLabel,
            bool equipped)
        {
            InstanceId = instanceId;
            DisplayName = displayName;
            RarityLabel = rarityLabel;
            Equipped = equipped;
        }

        public string InstanceId { get; }
        public string DisplayName { get; }
        public string RarityLabel { get; }
        public bool Equipped { get; }
    }

    internal sealed class CampaignGenerationSelection
    {
        public CampaignGenerationSelection(
            string theme,
            CampaignLength length,
            CampaignDifficulty difficulty)
        {
            Theme = theme;
            Length = length;
            Difficulty = difficulty;
        }

        public string Theme { get; }
        public CampaignLength Length { get; }
        public CampaignDifficulty Difficulty { get; }
    }

    internal sealed class CampaignScreenView : MonoBehaviour
    {
        private sealed class RouteTransitionVisual
        {
            public RouteTransitionVisual(
                Graphic graphic,
                Color startColor,
                Color endColor,
                CampaignRouteNodeState state,
                bool scale)
            {
                Graphic = graphic;
                StartColor = startColor;
                EndColor = endColor;
                State = state;
                Scale = scale;
            }

            public Graphic Graphic { get; }
            public Color StartColor { get; }
            public Color EndColor { get; }
            public CampaignRouteNodeState State { get; }
            public bool Scale { get; }
        }

        private sealed class RouteMapPresentation
        {
            public RouteMapPresentation(
                IReadOnlyList<RouteTransitionVisual> transitions,
                RectTransform focusTarget)
            {
                Transitions = transitions;
                FocusTarget = focusTarget;
            }

            public IReadOnlyList<RouteTransitionVisual> Transitions { get; }
            public RectTransform FocusTarget { get; }
        }

        private static readonly Color Background = Hex("101522");
        private static readonly Color Panel = Hex("1C2638");
        private static readonly Color Accent = Hex("36A4D9");
        private static readonly Color Reward = Hex("D6A941");
        private static readonly Color Muted = Hex("637087");
        private static readonly Color ChosenRoute = Hex("45D6A1");
        private static readonly Color AbandonedRoute = Hex("4A3B48");
        private static readonly Color AbandonedLabel = Hex("B3849A");
        private static readonly Color White = Hex("F4F7FC");

        private Font font;
        private Canvas canvas;
        private RectTransform safeArea;
        private RectTransform viewport;
        private RectTransform content;
        private ScrollRect scroll;
        private CampaignRewardAudioPlayer rewardAudio;
        private Coroutine rewardRevealAnimation;
        private Coroutine routeTransitionAnimation;
        private Dictionary<string, CampaignRouteNodeState> lastRouteStates;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        public event Action NewRunPressed;
        public event Action AiRunPressed;
        public event Action<CampaignGenerationSelection> AiGenerationPressed;
        public event Action AiGenerationCancelled;
        public event Action ContinuePressed;
        public event Action ForgePressed;
        public event Action<string> NodePreviewPressed;
        public event Action<string> NodeEnterPressed;
        public event Action<string> RewardPressed;
        public event Action<string> WeaponPressed;
        public event Action VictoryRewardContinuePressed;

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvas();
            rewardAudio = new CampaignRewardAudioPlayer(transform);
            ApplySafeArea(true);
        }

        private void Update()
        {
            ApplySafeArea(false);
        }

        public void ShowStart(bool canContinue, string message = null)
        {
            lastRouteStates = null;
            BeginScreen("STICK CARD ROGUELIKE", "PROTOTYPE RUN");
            AddText(
                string.IsNullOrWhiteSpace(message)
                    ? "Plane fünf Angriffe und fünf Verteidigungen. Besiege den Boss."
                    : message,
                24,
                FontStyle.Normal,
                White,
                100f);
            if (canContinue)
            {
                AddButton("FORTSETZEN", Accent, () => ContinuePressed?.Invoke());
            }

            AddButton("NEUER RUN", Reward, () => NewRunPressed?.Invoke());
            AddButton("KI-KAMPAGNE", Accent, () => AiRunPressed?.Invoke());
            AddButton("KI-WAFFENSCHMIEDE", Muted, () => ForgePressed?.Invoke());
        }

        public void ShowCampaignSetup(
            CampaignGenerationSelection initialSelection,
            string message = null)
        {
            if (initialSelection == null)
            {
                throw new ArgumentNullException(nameof(initialSelection));
            }

            BeginScreen("KI-KAMPAGNE", "ROUTE ERSTELLEN");
            AddText(
                string.IsNullOrWhiteSpace(message)
                    ? "Beschreibe die Stimmung deiner Kampagne. Regeln und Kampfwerte bleiben unverändert."
                    : message,
                20,
                FontStyle.Normal,
                string.IsNullOrWhiteSpace(message) ? White : Reward,
                62f);
            InputField themeInput = AddInputField(
                "Campaign Theme",
                initialSelection.Theme,
                "Zum Beispiel: Mondruinen mit dunkler Magie");
            CampaignLength selectedLength = initialSelection.Length;
            CampaignDifficulty selectedDifficulty = initialSelection.Difficulty;
            Button lengthButton = null;
            Button difficultyButton = null;
            lengthButton = AddButton(
                LengthLabel(selectedLength),
                Muted,
                () =>
                {
                    selectedLength = NextLength(selectedLength);
                    SetButtonLabel(lengthButton, LengthLabel(selectedLength));
                },
                82f,
                "Campaign Length");
            difficultyButton = AddButton(
                DifficultyLabel(selectedDifficulty),
                Muted,
                () =>
                {
                    selectedDifficulty = NextDifficulty(selectedDifficulty);
                    SetButtonLabel(difficultyButton, DifficultyLabel(selectedDifficulty));
                },
                82f,
                "Campaign Difficulty");
            AddButton(
                "GENERIEREN",
                Accent,
                () => AiGenerationPressed?.Invoke(new CampaignGenerationSelection(
                    themeInput.text,
                    selectedLength,
                    selectedDifficulty)));
            AddButton("ZURÜCK", Muted, () => AiGenerationCancelled?.Invoke(), 66f);
        }

        public void ShowCampaignGeneration(CampaignGenerationSelection selection)
        {
            if (selection == null)
            {
                throw new ArgumentNullException(nameof(selection));
            }

            BeginScreen("KI-KAMPAGNE", "LOKALE GENERIERUNG");
            AddText(
                "Die Route wird aus geprüften Kämpfen und Belohnungen zusammengestellt …",
                25,
                FontStyle.Normal,
                White,
                110f);
            AddText(
                "Falls das lokale Modell nicht erreichbar ist, startet automatisch die Standardkampagne.",
                20,
                FontStyle.Normal,
                Accent,
                90f);
            AddText(
                "THEMA · " + selection.Theme + "\n" +
                "LÄNGE · " + LengthName(selection.Length) + "   " +
                "SCHWIERIGKEIT · " + DifficultyName(selection.Difficulty),
                18,
                FontStyle.Bold,
                Muted,
                72f);
        }

        public void ShowMap(
            string status,
            IReadOnlyList<CampaignNodeViewModel> nodes,
            IReadOnlyList<CampaignWeaponViewModel> weapons,
            CampaignNodePreviewViewModel preview)
        {
            Dictionary<string, CampaignRouteNodeState> currentStates = nodes.ToDictionary(
                node => node.Id,
                node => node.State,
                StringComparer.Ordinal);
            IReadOnlyDictionary<string, CampaignRouteNodeState> previousStates =
                ResolvePreviousRouteStates(nodes, currentStates);
            BeginScreen("KAMPAGNENKARTE", status);
            AddText("WAFFENARSENAL", 22, FontStyle.Bold, Reward, 38f);
            foreach (CampaignWeaponViewModel weapon in weapons)
            {
                CampaignWeaponViewModel captured = weapon;
                AddButton(
                    (weapon.Equipped ? "AUSGERÜSTET · " : "AUSRÜSTEN · ") +
                    weapon.DisplayName + "\n" + weapon.RarityLabel,
                    weapon.Equipped ? Reward : Muted,
                    () => WeaponPressed?.Invoke(captured.InstanceId),
                    60f);
            }

            AddText("KNOTENVORSCHAU", 22, FontStyle.Bold, Accent, 38f);
            if (preview == null)
            {
                AddText(
                    "Wähle einen Routenknoten, um seine Details anzusehen.",
                    20,
                    FontStyle.Normal,
                    White,
                    54f);
            }
            else
            {
                AddNodePreview(preview);
                Button enterButton = AddButton(
                    PreviewActionLabel(preview),
                    preview.CanEnter ? Reward : Muted,
                    () => NodeEnterPressed?.Invoke(preview.Id),
                    64f,
                    "Enter Campaign Node");
                enterButton.interactable = preview.CanEnter;
            }

            AddText("ROUTE", 22, FontStyle.Bold, Accent, 38f);
            AddRouteLegend();
            RouteMapPresentation route = AddRouteMap(nodes, previousStates);
            lastRouteStates = currentStates;
            if (route.Transitions.Count > 0)
            {
                routeTransitionAnimation = StartCoroutine(AnimateRouteTransition(route));
            }
        }

        private IReadOnlyDictionary<string, CampaignRouteNodeState> ResolvePreviousRouteStates(
            IReadOnlyList<CampaignNodeViewModel> nodes,
            IReadOnlyDictionary<string, CampaignRouteNodeState> currentStates)
        {
            bool initialRoute = nodes.All(node =>
                node.State == CampaignRouteNodeState.Locked ||
                node.State == CampaignRouteNodeState.Available);
            bool sameGraph = lastRouteStates != null &&
                lastRouteStates.Count == currentStates.Count &&
                currentStates.Keys.All(lastRouteStates.ContainsKey);
            return sameGraph && !initialRoute
                ? lastRouteStates
                : null;
        }

        private void AddRouteLegend()
        {
            Image legend = CreateObject<Image>(content, "Campaign Route Legend");
            legend.color = new Color(Background.r, Background.g, Background.b, 0.42f);
            LayoutElement layout = legend.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 78f;
            layout.preferredWidth = 760f;
            var grid = legend.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(18, 18, 9, 9);
            grid.cellSize = new Vector2(345f, 25f);
            grid.spacing = new Vector2(12f, 8f);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            AddLegendItem(legend.transform, "● VERFÜGBAR", Accent, "Available Route Legend");
            AddLegendItem(legend.transform, "✓ GEWÄHLTER WEG", ChosenRoute, "Chosen Route Legend");
            AddLegendItem(legend.transform, "○ GESPERRT", Muted, "Locked Route Legend");
            AddLegendItem(legend.transform, "╳ AUFGEGEBEN", AbandonedLabel, "Abandoned Route Legend");
        }

        private void AddLegendItem(
            Transform parent,
            string value,
            Color color,
            string objectName)
        {
            Text item = CreateObject<Text>(parent, objectName);
            item.font = font;
            item.text = value;
            item.fontSize = 16;
            item.fontStyle = FontStyle.Bold;
            item.color = color;
            item.alignment = TextAnchor.MiddleCenter;
            item.horizontalOverflow = HorizontalWrapMode.Overflow;
            item.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static string PreviewActionLabel(CampaignNodePreviewViewModel preview)
        {
            switch (preview.State)
            {
                case CampaignRouteNodeState.Available: return preview.ActionLabel;
                case CampaignRouteNodeState.Active: return "KNOTEN AKTIV";
                case CampaignRouteNodeState.Completed: return "BEREITS ABGESCHLOSSEN";
                case CampaignRouteNodeState.Abandoned: return "ROUTE AUFGEGEBEN";
                default: return "NOCH NICHT VERFÜGBAR";
            }
        }

        private RouteMapPresentation AddRouteMap(
            IReadOnlyList<CampaignNodeViewModel> nodes,
            IReadOnlyDictionary<string, CampaignRouteNodeState> previousStates)
        {
            IReadOnlyDictionary<string, CampaignRoutePlacement> placements =
                CampaignRouteLayout.Build(nodes);
            IReadOnlyDictionary<string, CampaignNodeViewModel> nodesById =
                nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
            int layerCount = placements.Values.Max(item => item.Depth) + 1;
            float mapHeight = Math.Max(360f, 108f * layerCount);
            Image map = CreateObject<Image>(content, "Campaign Route Map");
            map.color = new Color(Background.r, Background.g, Background.b, 0.58f);
            LayoutElement mapLayout = map.gameObject.AddComponent<LayoutElement>();
            mapLayout.preferredHeight = mapHeight;
            mapLayout.preferredWidth = 760f;
            var transitions = new List<RouteTransitionVisual>();

            foreach (CampaignNodeViewModel node in nodes)
            {
                CampaignRoutePlacement from = placements[node.Id];
                foreach (string nextId in node.NextNodeIds)
                {
                    CampaignNodeViewModel target = nodesById[nextId];
                    Color finalColor = RouteConnectionColor(node.State, target.State);
                    bool changed = HasRouteStateChanged(previousStates, node) ||
                        HasRouteStateChanged(previousStates, target);
                    Color startColor = changed
                        ? RouteConnectionColor(
                            previousStates[node.Id],
                            previousStates[target.Id])
                        : finalColor;
                    AddRouteConnection(
                        map.rectTransform,
                        from,
                        placements[nextId],
                        finalColor,
                        RouteConnectionName(node, target),
                        changed
                            ? line =>
                            {
                                Color initial = WithAlpha(startColor, 0.72f);
                                Color final = WithAlpha(finalColor, 0.72f);
                                line.color = initial;
                                transitions.Add(new RouteTransitionVisual(
                                    line,
                                    initial,
                                    final,
                                    target.State,
                                    false));
                            }
                            : (Action<Image>)null);
                }
            }

            RectTransform focusTarget = null;
            foreach (CampaignNodeViewModel node in nodes)
            {
                CampaignNodeViewModel captured = node;
                CampaignRoutePlacement placement = placements[node.Id];
                Button button = CreateObject<Button>(map.transform, node.Title + " Button");
                Image image = button.gameObject.AddComponent<Image>();
                Color finalColor = node.Selected ? NodeColor(node.Kind) : RouteColor(node.State);
                image.color = finalColor;
                if (node.Completed)
                {
                    Outline chosenGlow = button.gameObject.AddComponent<Outline>();
                    chosenGlow.effectColor = new Color(
                        ChosenRoute.r,
                        ChosenRoute.g,
                        ChosenRoute.b,
                        0.78f);
                    chosenGlow.effectDistance = new Vector2(4f, -4f);
                }
                button.targetGraphic = image;
                button.onClick.AddListener(() => NodePreviewPressed?.Invoke(captured.Id));
                RectTransform rect = button.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(placement.X, placement.Y);
                rect.anchorMax = new Vector2(placement.X, placement.Y);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(230f, 68f);

                Text label = CreateObject<Text>(button.transform, "Label");
                label.font = font;
                label.text = NodeStatePrefix(node) + node.Title + "\n" + node.Detail;
                label.fontSize = 17;
                label.fontStyle = FontStyle.Bold;
                label.color = node.Abandoned ? AbandonedLabel : White;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                Stretch(label.rectTransform);

                if (HasRouteStateChanged(previousStates, node))
                {
                    Color initial = RouteColor(previousStates[node.Id]);
                    image.color = initial;
                    image.rectTransform.localScale = Vector3.one * 0.92f;
                    transitions.Add(new RouteTransitionVisual(
                        image,
                        initial,
                        finalColor,
                        node.State,
                        true));
                    if (focusTarget == null && node.Available)
                    {
                        focusTarget = rect;
                    }
                }
            }

            return new RouteMapPresentation(transitions, focusTarget);
        }

        private static void AddRouteConnection(
            RectTransform map,
            CampaignRoutePlacement from,
            CampaignRoutePlacement to,
            Color color,
            string connectionName,
            Action<Image> onSegmentCreated)
        {
            float middleY = (from.Y + to.Y) * 0.5f;
            Image first = AddRouteSegment(
                map, from.X, from.Y, from.X, middleY, color, connectionName);
            Image second = AddRouteSegment(
                map, from.X, middleY, to.X, middleY, color, connectionName);
            Image third = AddRouteSegment(
                map, to.X, middleY, to.X, to.Y, color, connectionName);
            onSegmentCreated?.Invoke(first);
            onSegmentCreated?.Invoke(second);
            onSegmentCreated?.Invoke(third);
        }

        private static Image AddRouteSegment(
            RectTransform map,
            float x1,
            float y1,
            float x2,
            float y2,
            Color color,
            string connectionName)
        {
            Image line = CreateObject<Image>(map, connectionName);
            line.color = new Color(color.r, color.g, color.b, 0.72f);
            const float thickness = 3f;
            line.rectTransform.anchorMin = new Vector2(Math.Min(x1, x2), Math.Min(y1, y2));
            line.rectTransform.anchorMax = new Vector2(Math.Max(x1, x2), Math.Max(y1, y2));
            line.rectTransform.offsetMin = x1 == x2
                ? new Vector2(-thickness, 0f)
                : new Vector2(0f, -thickness);
            line.rectTransform.offsetMax = x1 == x2
                ? new Vector2(thickness, 0f)
                : new Vector2(0f, thickness);
            return line;
        }

        private static bool HasRouteStateChanged(
            IReadOnlyDictionary<string, CampaignRouteNodeState> previousStates,
            CampaignNodeViewModel node)
        {
            return previousStates != null &&
                previousStates.TryGetValue(node.Id, out CampaignRouteNodeState previous) &&
                previous != node.State;
        }

        private static Color RouteColor(CampaignRouteNodeState state)
        {
            switch (state)
            {
                case CampaignRouteNodeState.Available: return Accent;
                case CampaignRouteNodeState.Active: return ChosenRoute;
                case CampaignRouteNodeState.Completed: return ChosenRoute;
                case CampaignRouteNodeState.Abandoned: return AbandonedRoute;
                default: return Muted;
            }
        }

        private static Color RouteConnectionColor(
            CampaignRouteNodeState source,
            CampaignRouteNodeState target)
        {
            if (source == CampaignRouteNodeState.Abandoned ||
                target == CampaignRouteNodeState.Abandoned)
            {
                return AbandonedRoute;
            }

            return RouteColor(target);
        }

        private static string RouteConnectionName(
            CampaignNodeViewModel source,
            CampaignNodeViewModel target)
        {
            return source.Abandoned || target.Abandoned
                ? "Abandoned Route Connection"
                : target.Completed || target.State == CampaignRouteNodeState.Active
                    ? "Chosen Route Connection"
                    : "Route Connection";
        }

        private System.Collections.IEnumerator AnimateRouteTransition(
            RouteMapPresentation route)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            float startScrollY = content.anchoredPosition.y;
            float targetScrollY = route.FocusTarget == null
                ? startScrollY
                : CalculateFocusedScrollY(route.FocusTarget);
            const float duration = 0.82f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                foreach (RouteTransitionVisual visual in route.Transitions)
                {
                    if (visual.Graphic == null)
                    {
                        continue;
                    }

                    float localProgress = Mathf.Clamp01(
                        (progress - RouteTransitionDelay(visual.State)) / 0.7f);
                    float localEased = 1f - Mathf.Pow(1f - localProgress, 3f);
                    visual.Graphic.color = Color.Lerp(
                        visual.StartColor,
                        visual.EndColor,
                        localEased);
                    if (visual.Scale)
                    {
                        float pulse = Mathf.Sin(localProgress * Mathf.PI) * 0.07f;
                        visual.Graphic.rectTransform.localScale = Vector3.one *
                            (Mathf.Lerp(0.92f, 1f, localEased) + pulse);
                    }
                }

                content.anchoredPosition = new Vector2(
                    content.anchoredPosition.x,
                    Mathf.Lerp(startScrollY, targetScrollY, eased));
                yield return null;
            }

            foreach (RouteTransitionVisual visual in route.Transitions)
            {
                if (visual.Graphic != null)
                {
                    visual.Graphic.color = visual.EndColor;
                    visual.Graphic.rectTransform.localScale = Vector3.one;
                }
            }

            routeTransitionAnimation = null;
        }

        private float CalculateFocusedScrollY(RectTransform target)
        {
            Vector3 targetWorld = target.TransformPoint(target.rect.center);
            Vector3 viewportWorld = viewport.TransformPoint(viewport.rect.center);
            float targetY = content.InverseTransformPoint(targetWorld).y;
            float viewportY = content.InverseTransformPoint(viewportWorld).y;
            float desired = content.anchoredPosition.y + viewportY - targetY;
            float maximum = Mathf.Max(0f, content.rect.height - viewport.rect.height);
            return Mathf.Clamp(desired, 0f, maximum);
        }

        private static float RouteTransitionDelay(CampaignRouteNodeState state)
        {
            switch (state)
            {
                case CampaignRouteNodeState.Completed: return 0f;
                case CampaignRouteNodeState.Abandoned: return 0.12f;
                case CampaignRouteNodeState.Available: return 0.24f;
                default: return 0f;
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        private static string NodeStatePrefix(CampaignNodeViewModel node)
        {
            if (node.Selected)
            {
                return "▶ ";
            }

            if (node.Completed)
            {
                return "✓ ";
            }

            if (node.State == CampaignRouteNodeState.Active)
            {
                return "● ";
            }

            return node.Abandoned ? "╳ " : string.Empty;
        }

        private void AddNodePreview(CampaignNodePreviewViewModel preview)
        {
            Color accent = NodeColor(preview.Kind);
            Image card = CreateObject<Image>(content, "Node Preview Card");
            card.color = Color.Lerp(Panel, accent, 0.16f);
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
            LayoutElement layout = card.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 188f;
            layout.preferredWidth = 760f;

            Image stripe = CreateObject<Image>(card.transform, "Node Type Accent");
            stripe.color = accent;
            stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
            stripe.rectTransform.anchorMax = new Vector2(0.014f, 1f);
            stripe.rectTransform.offsetMin = Vector2.zero;
            stripe.rectTransform.offsetMax = Vector2.zero;

            Text title = CreateObject<Text>(card.transform, "Node Preview Title");
            title.font = font;
            title.text = preview.Title;
            title.fontSize = 27;
            title.fontStyle = FontStyle.Bold;
            title.color = accent;
            title.alignment = TextAnchor.MiddleLeft;
            title.rectTransform.anchorMin = new Vector2(0.055f, 0.66f);
            title.rectTransform.anchorMax = new Vector2(0.73f, 0.94f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            Text detail = CreateObject<Text>(card.transform, "Node Preview Detail");
            detail.font = font;
            detail.text = preview.TypeLabel + "\n" + preview.Description + "\n" + preview.RewardHint;
            detail.fontSize = 18;
            detail.fontStyle = FontStyle.Normal;
            detail.color = White;
            detail.alignment = TextAnchor.UpperLeft;
            detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            detail.verticalOverflow = VerticalWrapMode.Truncate;
            detail.rectTransform.anchorMin = new Vector2(0.055f, 0.08f);
            detail.rectTransform.anchorMax = new Vector2(0.73f, 0.68f);
            detail.rectTransform.offsetMin = Vector2.zero;
            detail.rectTransform.offsetMax = Vector2.zero;

            RectTransform emblem = CreateRect(card.transform, "Node Preview Emblem");
            emblem.anchorMin = new Vector2(0.76f, 0.08f);
            emblem.anchorMax = new Vector2(0.96f, 0.92f);
            emblem.offsetMin = Vector2.zero;
            emblem.offsetMax = Vector2.zero;
            if (preview.Kind == CampaignNodeKind.Reward)
            {
                BuildRewardEmblem(emblem, accent);
            }
            else
            {
                BuildEnemySilhouette(emblem, accent, preview.Kind == CampaignNodeKind.BossBattle);
            }
        }

        private void BuildEnemySilhouette(RectTransform parent, Color accent, bool boss)
        {
            Color shadow = new Color(0.025f, 0.035f, 0.055f, 0.94f);
            AddEmblemPart(parent, "Head", new Vector2(0.5f, 0.79f), new Vector2(34f, 34f), 0f, shadow);
            AddEmblemPart(parent, "Body", new Vector2(0.5f, 0.51f), new Vector2(11f, 70f), 0f, shadow);
            AddEmblemPart(parent, "Arms", new Vector2(0.5f, 0.57f), new Vector2(82f, 9f), -8f, shadow);
            AddEmblemPart(parent, "Left Leg", new Vector2(0.42f, 0.23f), new Vector2(62f, 10f), 58f, shadow);
            AddEmblemPart(parent, "Right Leg", new Vector2(0.58f, 0.23f), new Vector2(62f, 10f), -58f, shadow);
            AddEmblemPart(parent, "Weapon", new Vector2(0.73f, 0.58f), new Vector2(92f, 7f), 63f, accent);

            if (boss)
            {
                Text crown = CreateObject<Text>(parent, "Boss Crown");
                crown.font = font;
                crown.text = "♛";
                crown.fontSize = 34;
                crown.fontStyle = FontStyle.Bold;
                crown.color = accent;
                crown.alignment = TextAnchor.MiddleCenter;
                crown.rectTransform.anchorMin = new Vector2(0.32f, 0.82f);
                crown.rectTransform.anchorMax = new Vector2(0.68f, 1f);
                crown.rectTransform.offsetMin = Vector2.zero;
                crown.rectTransform.offsetMax = Vector2.zero;
            }
        }

        private void BuildRewardEmblem(RectTransform parent, Color accent)
        {
            Color shadow = new Color(0.025f, 0.035f, 0.055f, 0.94f);
            AddEmblemPart(parent, "Chest", new Vector2(0.5f, 0.39f), new Vector2(112f, 64f), 0f, shadow);
            AddEmblemPart(parent, "Chest Lid", new Vector2(0.5f, 0.61f), new Vector2(120f, 22f), 0f, accent);
            AddEmblemPart(parent, "Chest Lock", new Vector2(0.5f, 0.42f), new Vector2(17f, 24f), 0f, accent);
            Text sparkle = CreateObject<Text>(parent, "Reward Sparkle");
            sparkle.font = font;
            sparkle.text = "✦";
            sparkle.fontSize = 42;
            sparkle.color = accent;
            sparkle.alignment = TextAnchor.MiddleCenter;
            sparkle.rectTransform.anchorMin = new Vector2(0.55f, 0.67f);
            sparkle.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            sparkle.rectTransform.offsetMin = Vector2.zero;
            sparkle.rectTransform.offsetMax = Vector2.zero;
        }

        private static void AddEmblemPart(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 size,
            float rotation,
            Color color)
        {
            Image part = CreateObject<Image>(parent, name);
            part.color = color;
            part.rectTransform.anchorMin = anchor;
            part.rectTransform.anchorMax = anchor;
            part.rectTransform.anchoredPosition = Vector2.zero;
            part.rectTransform.sizeDelta = size;
            part.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotation);
        }

        private static Color NodeColor(CampaignNodeKind kind)
        {
            switch (kind)
            {
                case CampaignNodeKind.Battle: return Accent;
                case CampaignNodeKind.Reward: return Reward;
                case CampaignNodeKind.EliteBattle: return Hex("9B6DDB");
                case CampaignNodeKind.BossBattle: return Hex("D95362");
                default: return Muted;
            }
        }

        public void ShowRewards(
            string status,
            IReadOnlyList<CampaignRewardViewModel> rewards)
        {
            BeginScreen("BELOHNUNG WÄHLEN", status);
            AddText("Wähle eine Belohnung für deinen Run.", 23, FontStyle.Normal, White, 60f);
            foreach (CampaignRewardViewModel reward in rewards)
            {
                CampaignRewardViewModel captured = reward;
                AddButton(
                    reward.Title + "\n" + reward.Detail,
                    Reward,
                    () => RewardPressed?.Invoke(captured.Id),
                    96f);
            }
        }

        public void ShowVictoryReward(
            string status,
            CampaignRewardViewModel reward)
        {
            if (reward == null)
            {
                throw new ArgumentNullException(nameof(reward));
            }

            BeginScreen("ELITE-SIEG", status);
            AddText(
                "RISIKO BELOHNT",
                24,
                FontStyle.Bold,
                Reward,
                54f);
            RectTransform rewardCard = AddVictoryRewardCard(reward);
            AddText(
                "Die Zusatzbelohnung wurde deinem Run automatisch hinzugefügt.",
                19,
                FontStyle.Normal,
                Accent,
                62f);
            AddButton(
                "WEITER ZUR ROUTE",
                Reward,
                () => VictoryRewardContinuePressed?.Invoke(),
                72f,
                "Continue Victory Reward");
            rewardAudio.Play(reward.Kind);
            rewardRevealAnimation = StartCoroutine(AnimateVictoryReward(rewardCard));
        }

        private RectTransform AddVictoryRewardCard(CampaignRewardViewModel reward)
        {
            Color accent = reward.Kind == CampaignRewardKind.Weapon
                ? Hex("9B6DDB")
                : Reward;
            Image card = CreateObject<Image>(content, "Victory Reward Card");
            card.color = Color.Lerp(Panel, accent, 0.2f);
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.95f);
            outline.effectDistance = new Vector2(4f, -4f);
            CanvasGroup group = card.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            LayoutElement layout = card.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 176f;
            layout.preferredWidth = 760f;

            Text symbol = CreateObject<Text>(card.transform, "Victory Reward Symbol");
            symbol.font = font;
            symbol.text = reward.Kind == CampaignRewardKind.Weapon ? "⚔" : "▣";
            symbol.fontSize = 72;
            symbol.fontStyle = FontStyle.Bold;
            symbol.color = accent;
            symbol.alignment = TextAnchor.MiddleCenter;
            symbol.rectTransform.anchorMin = new Vector2(0.04f, 0.12f);
            symbol.rectTransform.anchorMax = new Vector2(0.25f, 0.88f);
            symbol.rectTransform.offsetMin = Vector2.zero;
            symbol.rectTransform.offsetMax = Vector2.zero;

            Text text = CreateObject<Text>(card.transform, "Victory Reward Detail");
            text.font = font;
            text.text = reward.Title + "\n" + reward.Detail;
            text.fontSize = 28;
            text.fontStyle = FontStyle.Bold;
            text.color = White;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.rectTransform.anchorMin = new Vector2(0.29f, 0.12f);
            text.rectTransform.anchorMax = new Vector2(0.96f, 0.88f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            return card.rectTransform;
        }

        private System.Collections.IEnumerator AnimateVictoryReward(RectTransform card)
        {
            const float duration = 0.58f;
            CanvasGroup group = card.GetComponent<CanvasGroup>();
            Outline outline = card.GetComponent<Outline>();
            Color glow = outline.effectColor;
            card.localScale = Vector3.one * 0.72f;
            float elapsed = 0f;
            while (elapsed < duration && card != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                float overshoot = Mathf.Sin(progress * Mathf.PI) * 0.09f;
                card.localScale = Vector3.one * (Mathf.Lerp(0.72f, 1f, eased) + overshoot);
                group.alpha = Mathf.Clamp01(progress * 2.8f);
                float pulse = 0.55f + Mathf.Sin(progress * Mathf.PI) * 0.45f;
                outline.effectColor = new Color(glow.r, glow.g, glow.b, pulse);
                yield return null;
            }

            if (card != null)
            {
                card.localScale = Vector3.one;
                group.alpha = 1f;
                outline.effectColor = glow;
            }

            rewardRevealAnimation = null;
        }

        public void ShowFinished(CampaignRunSummaryViewModel summary, string status)
        {
            if (summary == null)
            {
                throw new ArgumentNullException(nameof(summary));
            }

            BeginScreen(summary.Victory ? "RUN ABGESCHLOSSEN" : "RUN BEENDET", status);
            AddText(
                summary.Victory
                    ? "Der Boss wurde besiegt. Dein Weg ist vollendet."
                    : "Der Kampf ist verloren. Das war dein Weg.",
                28,
                FontStyle.Bold,
                summary.Victory ? Reward : White,
                90f);
            AddRunSummaryStats(summary);
            AddText("DEIN WEG", 22, FontStyle.Bold, Accent, 42f);
            foreach (CampaignRunSummaryStepViewModel step in summary.Steps)
            {
                AddRunSummaryStep(step);
            }

            AddButton("NEUER RUN", Accent, () => NewRunPressed?.Invoke());
        }

        private void AddRunSummaryStats(CampaignRunSummaryViewModel summary)
        {
            Image stats = CreateObject<Image>(content, "Run Summary Stats");
            stats.color = new Color(Background.r, Background.g, Background.b, 0.56f);
            LayoutElement layout = stats.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 156f;
            layout.preferredWidth = 760f;
            var grid = stats.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(14, 14, 12, 12);
            grid.cellSize = new Vector2(352f, 58f);
            grid.spacing = new Vector2(14f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.MiddleCenter;

            AddRunSummaryStat(
                stats.transform,
                "Run Summary Progress",
                "ABGESCHLOSSEN\n" + summary.CompletedNodeCount + " KNOTEN");
            AddRunSummaryStat(
                stats.transform,
                "Run Summary Deck",
                "DECK\n" + CountLabel(summary.DeckSize, "KARTE", "KARTEN"));
            AddRunSummaryStat(
                stats.transform,
                "Run Summary Arsenal",
                "ARSENAL\n" + CountLabel(summary.WeaponCount, "WAFFE", "WAFFEN"));
            AddRunSummaryStat(
                stats.transform,
                "Run Summary Weapon",
                "AUSGERÜSTET\n" + summary.EquippedWeaponName.ToUpperInvariant());
        }

        private static string CountLabel(int count, string singular, string plural)
        {
            return count + " " + (count == 1 ? singular : plural);
        }

        private void AddRunSummaryStat(Transform parent, string objectName, string value)
        {
            Text stat = CreateObject<Text>(parent, objectName);
            stat.font = font;
            stat.text = value;
            stat.fontSize = 18;
            stat.fontStyle = FontStyle.Bold;
            stat.color = White;
            stat.alignment = TextAnchor.MiddleCenter;
            stat.horizontalOverflow = HorizontalWrapMode.Wrap;
            stat.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void AddRunSummaryStep(CampaignRunSummaryStepViewModel step)
        {
            Color stateColor = step.Completed ? ChosenRoute : Hex("D95362");
            Image row = CreateObject<Image>(content, "Run Summary Step");
            row.color = Color.Lerp(Panel, stateColor, step.Completed ? 0.15f : 0.24f);
            Outline outline = row.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(
                stateColor.r,
                stateColor.g,
                stateColor.b,
                0.72f);
            outline.effectDistance = new Vector2(2f, -2f);
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 72f;
            layout.preferredWidth = 760f;

            Text text = CreateObject<Text>(row.transform, "Run Summary Step Label");
            text.font = font;
            text.text = (step.Completed ? "✓ " : "╳ ") + step.Title + "\n" +
                RunSummaryNodeTypeLabel(step.Kind) + " · " +
                (step.Completed ? "ABGESCHLOSSEN" : "NICHT GESCHAFFT");
            text.fontSize = 20;
            text.fontStyle = FontStyle.Bold;
            text.color = step.Completed ? White : stateColor;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(24f, 8f);
            text.rectTransform.offsetMax = new Vector2(-24f, -8f);
        }

        private static string RunSummaryNodeTypeLabel(CampaignNodeKind kind)
        {
            switch (kind)
            {
                case CampaignNodeKind.Battle: return "KAMPF";
                case CampaignNodeKind.Reward: return "BELOHNUNG";
                case CampaignNodeKind.EliteBattle: return "ELITEKAMPF";
                case CampaignNodeKind.BossBattle: return "BOSSKAMPF";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public void SetVisible(bool visible)
        {
            canvas.gameObject.SetActive(visible);
        }

        private void BeginScreen(string title, string subtitle)
        {
            if (rewardRevealAnimation != null)
            {
                StopCoroutine(rewardRevealAnimation);
                rewardRevealAnimation = null;
            }
            if (routeTransitionAnimation != null)
            {
                StopCoroutine(routeTransitionAnimation);
                routeTransitionAnimation = null;
            }

            SetVisible(true);
            ClearContent();
            AddText(title, 44, FontStyle.Bold, Reward, 78f);
            AddText(subtitle, 20, FontStyle.Bold, Accent, 48f);
        }

        private void BuildCanvas()
        {
            GameObject canvasObject = new GameObject(
                "Campaign Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Image background = CreateObject<Image>(canvasObject.transform, "Campaign Background");
            background.color = Background;
            Stretch(background.rectTransform);

            safeArea = CreateRect(canvasObject.transform, "Campaign Safe Area");
            RectTransform panel = CreateRect(safeArea, "Campaign Panel");
            panel.anchorMin = new Vector2(0.12f, 0.08f);
            panel.anchorMax = new Vector2(0.88f, 0.92f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = Panel;

            viewport = CreateRect(panel, "Campaign Viewport");
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = CreateRect(viewport, "Campaign Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 36, 36);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 36f;
        }

        private Text AddText(
            string value,
            int size,
            FontStyle style,
            Color color,
            float height)
        {
            Text text = CreateObject<Text>(content, "Campaign Text");
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            LayoutElement layout = text.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            return text;
        }

        private InputField AddInputField(
            string name,
            string value,
            string placeholderValue)
        {
            InputField input = CreateObject<InputField>(content, name + " Input");
            Image image = input.gameObject.AddComponent<Image>();
            image.color = Background;
            input.targetGraphic = image;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = CampaignGenerationRequest.MaximumThemeLength;

            Text text = CreateObject<Text>(input.transform, "Text");
            text.font = font;
            text.fontSize = 22;
            text.color = White;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(24f, 8f);
            text.rectTransform.offsetMax = new Vector2(-24f, -8f);

            Text placeholder = CreateObject<Text>(input.transform, "Placeholder");
            placeholder.font = font;
            placeholder.fontSize = 20;
            placeholder.fontStyle = FontStyle.Italic;
            placeholder.color = Muted;
            placeholder.alignment = TextAnchor.MiddleLeft;
            placeholder.text = placeholderValue;
            placeholder.rectTransform.anchorMin = Vector2.zero;
            placeholder.rectTransform.anchorMax = Vector2.one;
            placeholder.rectTransform.offsetMin = new Vector2(24f, 8f);
            placeholder.rectTransform.offsetMax = new Vector2(-24f, -8f);

            input.textComponent = text;
            input.placeholder = placeholder;
            input.text = value ?? string.Empty;
            LayoutElement layout = input.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 72f;
            layout.preferredWidth = 760f;
            return input;
        }

        private Button AddButton(
            string label,
            Color color,
            Action pressed,
            float height = 76f,
            string objectName = null)
        {
            Button button = CreateObject<Button>(
                content,
                (objectName ?? label.Split('\n')[0]) + " Button");
            Image image = button.gameObject.AddComponent<Image>();
            image.color = color;
            button.targetGraphic = image;
            button.onClick.AddListener(() => pressed());
            LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.preferredWidth = 760f;

            Text text = CreateObject<Text>(button.transform, "Label");
            text.font = font;
            text.text = label;
            text.fontSize = 22;
            text.fontStyle = FontStyle.Bold;
            text.color = White;
            text.alignment = TextAnchor.MiddleCenter;
            Stretch(text.rectTransform);
            return button;
        }

        private static void SetButtonLabel(Button button, string value)
        {
            button.GetComponentInChildren<Text>().text = value;
        }

        private static CampaignLength NextLength(CampaignLength current)
        {
            switch (current)
            {
                case CampaignLength.Short: return CampaignLength.Standard;
                case CampaignLength.Standard: return CampaignLength.Long;
                default: return CampaignLength.Short;
            }
        }

        private static CampaignDifficulty NextDifficulty(CampaignDifficulty current)
        {
            switch (current)
            {
                case CampaignDifficulty.Relaxed: return CampaignDifficulty.Standard;
                case CampaignDifficulty.Standard: return CampaignDifficulty.Brutal;
                default: return CampaignDifficulty.Relaxed;
            }
        }

        private static string LengthLabel(CampaignLength value)
        {
            return "LÄNGE\n" + LengthName(value);
        }

        private static string DifficultyLabel(CampaignDifficulty value)
        {
            return "SCHWIERIGKEIT\n" + DifficultyName(value);
        }

        private static string LengthName(CampaignLength value)
        {
            switch (value)
            {
                case CampaignLength.Short: return "KURZ";
                case CampaignLength.Standard: return "MITTEL";
                case CampaignLength.Long: return "LANG";
                default: return value.ToString().ToUpperInvariant();
            }
        }

        private static string DifficultyName(CampaignDifficulty value)
        {
            switch (value)
            {
                case CampaignDifficulty.Relaxed: return "ENTSPANNT";
                case CampaignDifficulty.Standard: return "STANDARD";
                case CampaignDifficulty.Brutal: return "BRUTAL";
                default: return value.ToString().ToUpperInvariant();
            }
        }

        private void ClearContent()
        {
            for (int index = content.childCount - 1; index >= 0; index--)
            {
                GameObject child = content.GetChild(index).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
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

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var eventSystem = new GameObject(
                "Campaign Event System",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(eventSystem);
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

        private static T CreateObject<T>(Transform parent, string name) where T : Component
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(T));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<T>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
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
