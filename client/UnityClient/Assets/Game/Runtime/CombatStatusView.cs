using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class CombatStatusState
    {
        public static readonly CombatStatusState Empty = new CombatStatusState(0, 0);

        public CombatStatusState(int bleedStacks, int poisonStacks)
        {
            if (bleedStacks < 0 || bleedStacks > BattleRules.MaximumStatusStacks)
            {
                throw new ArgumentOutOfRangeException(nameof(bleedStacks));
            }

            if (poisonStacks < 0 || poisonStacks > BattleRules.MaximumStatusStacks)
            {
                throw new ArgumentOutOfRangeException(nameof(poisonStacks));
            }

            BleedStacks = bleedStacks;
            PoisonStacks = poisonStacks;
        }

        public int BleedStacks { get; }
        public int PoisonStacks { get; }

        public static CombatStatusState From(IReadOnlyDictionary<StatusEffectType, int> statuses)
        {
            if (statuses == null)
            {
                throw new ArgumentNullException(nameof(statuses));
            }

            statuses.TryGetValue(StatusEffectType.Bleed, out int bleed);
            statuses.TryGetValue(StatusEffectType.Poison, out int poison);
            return new CombatStatusState(bleed, poison);
        }
    }

    /// <summary>
    /// Presentation-only projection of resolved status events. It owns no gameplay state and
    /// can be rebuilt from the match state plus its immutable event stream at any time.
    /// </summary>
    internal sealed class CombatStatusView
    {
        private readonly CombatPresentationStyleAsset style;
        private readonly StatusWidget playerOne;
        private readonly StatusWidget playerTwo;

        public CombatStatusView(
            Transform playerOneAnchor,
            Transform playerTwoAnchor,
            CombatPresentationStyleAsset style = null)
        {
            if (playerOneAnchor == null)
            {
                throw new ArgumentNullException(nameof(playerOneAnchor));
            }

            if (playerTwoAnchor == null)
            {
                throw new ArgumentNullException(nameof(playerTwoAnchor));
            }

            this.style = style ?? CombatPresentationStyleCatalog.LoadDefault();
            playerOne = CreateWidget(playerOneAnchor, "Player One Status");
            playerTwo = CreateWidget(playerTwoAnchor, "Player Two Status");
            Begin(CombatStatusState.Empty, CombatStatusState.Empty);
        }

        public int PlayerOneBleed => playerOne.BleedStacks;
        public int PlayerOnePoison => playerOne.PoisonStacks;
        public int PlayerTwoBleed => playerTwo.BleedStacks;
        public int PlayerTwoPoison => playerTwo.PoisonStacks;
        public bool IsVisible => playerOne.BleedPanel.gameObject.activeSelf ||
            playerOne.PoisonPanel.gameObject.activeSelf ||
            playerTwo.BleedPanel.gameObject.activeSelf ||
            playerTwo.PoisonPanel.gameObject.activeSelf;

        public void Begin(CombatStatusState firstPlayer, CombatStatusState secondPlayer)
        {
            if (firstPlayer == null)
            {
                throw new ArgumentNullException(nameof(firstPlayer));
            }

            if (secondPlayer == null)
            {
                throw new ArgumentNullException(nameof(secondPlayer));
            }

            SetState(playerOne, firstPlayer);
            SetState(playerTwo, secondPlayer);
        }

        public void ApplyApplications(IReadOnlyList<CombatEvent> events)
        {
            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            foreach (CombatEvent combatEvent in events)
            {
                StatusEffectApplied applied = combatEvent as StatusEffectApplied;
                if (applied == null)
                {
                    continue;
                }

                StatusWidget widget = Widget(applied.TargetId);
                SetStacks(widget, applied.StatusType, applied.TotalStacks);
            }
        }

        public void SetTriggerProgress(StatusEffectTriggered trigger, float progress)
        {
            if (trigger == null)
            {
                throw new ArgumentNullException(nameof(trigger));
            }

            RectTransform badge = Badge(Widget(trigger.TargetId), trigger.StatusType);
            badge.localScale = Vector3.one * (1f + Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI) * 0.28f);
        }

        public void CommitTrigger(StatusEffectTriggered trigger)
        {
            if (trigger == null)
            {
                throw new ArgumentNullException(nameof(trigger));
            }

            StatusWidget widget = Widget(trigger.TargetId);
            SetStacks(widget, trigger.StatusType, trigger.RemainingStacks);
            Badge(widget, trigger.StatusType).localScale = Vector3.one;
        }

        public void HideAll()
        {
            playerOne.BleedPanel.gameObject.SetActive(false);
            playerOne.PoisonPanel.gameObject.SetActive(false);
            playerTwo.BleedPanel.gameObject.SetActive(false);
            playerTwo.PoisonPanel.gameObject.SetActive(false);
        }

        public void ShowCurrent()
        {
            SetBadgeVisibility(playerOne);
            SetBadgeVisibility(playerTwo);
        }

        private static void SetBadgeVisibility(StatusWidget widget)
        {
            widget.BleedPanel.gameObject.SetActive(widget.BleedStacks > 0);
            widget.PoisonPanel.gameObject.SetActive(widget.PoisonStacks > 0);
        }

        private StatusWidget Widget(PlayerId player)
        {
            return player == PlayerId.PlayerOne ? playerOne : playerTwo;
        }

        private static RectTransform Badge(StatusWidget widget, StatusEffectType type)
        {
            return type == StatusEffectType.Bleed
                ? widget.BleedPanel.rectTransform
                : widget.PoisonPanel.rectTransform;
        }

        private static void SetState(StatusWidget widget, CombatStatusState state)
        {
            SetStacks(widget, StatusEffectType.Bleed, state.BleedStacks);
            SetStacks(widget, StatusEffectType.Poison, state.PoisonStacks);
        }

        private static void SetStacks(StatusWidget widget, StatusEffectType type, int stacks)
        {
            if (stacks < 0 || stacks > BattleRules.MaximumStatusStacks)
            {
                throw new ArgumentOutOfRangeException(nameof(stacks));
            }

            bool bleed = type == StatusEffectType.Bleed;
            Image panel = bleed ? widget.BleedPanel : widget.PoisonPanel;
            Text label = bleed ? widget.BleedLabel : widget.PoisonLabel;
            if (bleed)
            {
                widget.BleedStacks = stacks;
            }
            else
            {
                widget.PoisonStacks = stacks;
            }

            label.text = (bleed ? "BLUT" : "GIFT") + "  ×" + stacks;
            panel.gameObject.SetActive(stacks > 0);
            panel.rectTransform.localScale = Vector3.one;
        }

        private StatusWidget CreateWidget(Transform parent, string name)
        {
            RectTransform root = CreateRect(parent, name);
            root.sizeDelta = style.status.widgetSize;

            Image bleedPanel = CreateBadge(
                root,
                "Bleed Status",
                new Vector2(-style.status.badgeOffset, 0f),
                style.status.bleedPanel);
            Text bleedLabel = CreateLabel(
                bleedPanel.transform,
                "Bleed Value",
                style.status.bleedText);
            Image poisonPanel = CreateBadge(
                root,
                "Poison Status",
                new Vector2(style.status.badgeOffset, 0f),
                style.status.poisonPanel);
            Text poisonLabel = CreateLabel(
                poisonPanel.transform,
                "Poison Value",
                style.status.poisonText);
            return new StatusWidget(bleedPanel, bleedLabel, poisonPanel, poisonLabel);
        }

        private Image CreateBadge(
            Transform parent,
            string name,
            Vector2 position,
            Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = style.status.badgeSize;
            image.rectTransform.anchoredPosition = position;
            return image;
        }

        private Text CreateLabel(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            gameObject.transform.SetParent(parent, false);
            Text text = gameObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = style.status.fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            return text;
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

        private sealed class StatusWidget
        {
            public StatusWidget(Image bleedPanel, Text bleedLabel, Image poisonPanel, Text poisonLabel)
            {
                BleedPanel = bleedPanel;
                BleedLabel = bleedLabel;
                PoisonPanel = poisonPanel;
                PoisonLabel = poisonLabel;
            }

            public Image BleedPanel { get; }
            public Text BleedLabel { get; }
            public Image PoisonPanel { get; }
            public Text PoisonLabel { get; }
            public int BleedStacks { get; set; }
            public int PoisonStacks { get; set; }
        }
    }
}
