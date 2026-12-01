using System;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Read-only cinematic HUD. It visualizes already resolved events at animation time and
    /// never writes health, cursor or initiative back into the match.
    /// </summary>
    internal sealed class CombatHudView
    {
        private readonly CombatPresentationStyleAsset style;
        private readonly HealthWidget playerOne;
        private readonly HealthWidget playerTwo;
        private readonly Text exchangeText;
        private readonly Text comboText;
        private readonly Text statusText;

        private int maximumHealth = BattleRules.StartingHealth;
        private int playerOneHealth;
        private int playerTwoHealth;
        private int beatStartPlayerOneHealth;
        private int beatStartPlayerTwoHealth;
        private int recoveryStartPlayerOneHealth;
        private int recoveryStartPlayerTwoHealth;
        private int statusStartPlayerOneHealth;
        private int statusStartPlayerTwoHealth;
        private DamageDealt pendingDamage;
        private CombatEffectCue activeRestoration;
        private StatusEffectTriggered activeStatusTrigger;

        public CombatHudView(
            Transform parent,
            CombatPresentationStyleAsset style = null,
            CombatLayoutProfile layout = null)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            this.style = style ?? CombatPresentationStyleCatalog.LoadDefault();
            CombatLayoutProfile activeLayout = layout ?? this.style.responsiveLayout.Resolve(
                new Vector2Int(Screen.width, Screen.height));
            RectTransform root = CreateRect(parent, "Combat HUD");
            Stretch(root);
            playerTwo = CreateHealthWidget(
                root,
                "Player Two",
                activeLayout.enemyPanelAnchorMin,
                activeLayout.enemyPanelAnchorMax,
                this.style.arena.enemy,
                false,
                activeLayout);
            playerOne = CreateHealthWidget(
                root,
                "Player One",
                activeLayout.playerPanelAnchorMin,
                activeLayout.playerPanelAnchorMax,
                this.style.arena.player,
                true,
                activeLayout);

            exchangeText = CreateText(
                root,
                "Combat Exchange",
                this.style.hud.exchangeFontSize,
                FontStyle.Bold,
                this.style.arena.white,
                TextAnchor.MiddleCenter);
            exchangeText.rectTransform.anchorMin = activeLayout.exchangeAnchorMin;
            exchangeText.rectTransform.anchorMax = activeLayout.exchangeAnchorMax;
            exchangeText.rectTransform.offsetMin = Vector2.zero;
            exchangeText.rectTransform.offsetMax = Vector2.zero;

            comboText = CreateText(
                root,
                "Combat Combo",
                this.style.hud.comboFontSize,
                FontStyle.Bold,
                this.style.arena.gold,
                TextAnchor.MiddleCenter);
            comboText.rectTransform.anchorMin = activeLayout.comboAnchorMin;
            comboText.rectTransform.anchorMax = activeLayout.comboAnchorMax;
            comboText.rectTransform.offsetMin = Vector2.zero;
            comboText.rectTransform.offsetMax = Vector2.zero;

            statusText = CreateText(
                root,
                "Combat Status",
                this.style.hud.statusFontSize,
                FontStyle.Bold,
                this.style.arena.muted,
                TextAnchor.MiddleCenter);
            statusText.rectTransform.anchorMin = activeLayout.statusAnchorMin;
            statusText.rectTransform.anchorMax = activeLayout.statusAnchorMax;
            statusText.rectTransform.offsetMin = Vector2.zero;
            statusText.rectTransform.offsetMax = Vector2.zero;
            SetHealthVisible(false);
            SetContextVisible(false);
        }

        internal void ApplyLayout(CombatLayoutProfile layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            ApplyAnchors(
                playerTwo.Name.transform.parent.GetComponent<RectTransform>(),
                layout.enemyPanelAnchorMin,
                layout.enemyPanelAnchorMax);
            ApplyAnchors(
                playerOne.Name.transform.parent.GetComponent<RectTransform>(),
                layout.playerPanelAnchorMin,
                layout.playerPanelAnchorMax);
            ApplyHealthWidgetLayout(playerTwo, layout);
            ApplyHealthWidgetLayout(playerOne, layout);
            ApplyAnchors(exchangeText.rectTransform, layout.exchangeAnchorMin, layout.exchangeAnchorMax);
            ApplyAnchors(comboText.rectTransform, layout.comboAnchorMin, layout.comboAnchorMax);
            ApplyAnchors(statusText.rectTransform, layout.statusAnchorMin, layout.statusAnchorMax);
        }

        public int PlayerOneHealth => playerOneHealth;
        public int PlayerTwoHealth => playerTwoHealth;
        public string CurrentExchange => exchangeText.text;
        public string CurrentCombo => comboText.text;
        public bool HealthVisible => playerOne.Root.activeSelf || playerTwo.Root.activeSelf;
        public bool ContextVisible => exchangeText.gameObject.activeSelf ||
            comboText.gameObject.activeSelf || statusText.gameObject.activeSelf;

        public void Begin(
            int initialPlayerOneHealth,
            int initialPlayerTwoHealth,
            int maxHealth,
            CharacterId playerOneCharacterId,
            CharacterId playerTwoCharacterId,
            WeaponCombatProfile playerOneWeapon = null,
            WeaponCombatProfile playerTwoWeapon = null)
        {
            maximumHealth = Mathf.Max(1, maxHealth);
            playerOneHealth = Mathf.Clamp(initialPlayerOneHealth, 0, maximumHealth);
            playerTwoHealth = Mathf.Clamp(initialPlayerTwoHealth, 0, maximumHealth);
            playerOne.Name.text = CharacterLabel(playerOneCharacterId);
            playerTwo.Name.text = CharacterLabel(playerTwoCharacterId);
            playerOne.Weapon.text = HudWeaponText(playerOneWeapon ?? WeaponCombatProfile.Neutral);
            playerTwo.Weapon.text = HudWeaponText(playerTwoWeapon ?? WeaponCombatProfile.Neutral);
            pendingDamage = null;
            activeRestoration = null;
            activeStatusTrigger = null;
            exchangeText.text = string.Empty;
            comboText.text = string.Empty;
            statusText.text = string.Empty;
            RenderHealth();
            SetHealthVisible(style.hud.showIntroHealth);
            SetContextVisible(false);
        }

        public void ShowBeat(CombatBeat beat)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            pendingDamage = LastAttackDamage(beat.Step.Events);
            activeRestoration = null;
            activeStatusTrigger = null;
            beatStartPlayerOneHealth = playerOneHealth;
            beatStartPlayerTwoHealth = playerTwoHealth;
            exchangeText.text = string.Empty;
            comboText.text = string.Empty;
            statusText.text = string.Empty;
            SetHealthVisible(style.hud.showPersistentHealth);
            SetContextVisible(false);
        }

        public void BeginImpact(CombatOutcome outcome)
        {
            SetContextVisible(false);
            SetHealthVisible(
                style.hud.showPersistentHealth ||
                style.hud.showHealthOnValueChange && pendingDamage != null);
        }

        public void SetImpactProgress(float progress)
        {
            if (pendingDamage == null)
            {
                return;
            }

            float eased = 1f - (1f - progress) * (1f - progress);
            if (pendingDamage.TargetId == PlayerId.PlayerOne)
            {
                playerOneHealth = Mathf.RoundToInt(Mathf.Lerp(
                    beatStartPlayerOneHealth,
                    pendingDamage.RemainingHealth,
                    eased));
            }
            else
            {
                playerTwoHealth = Mathf.RoundToInt(Mathf.Lerp(
                    beatStartPlayerTwoHealth,
                    pendingDamage.RemainingHealth,
                    eased));
            }

            RenderHealth();
        }

        public void CommitBeat()
        {
            if (pendingDamage != null)
            {
                if (pendingDamage.TargetId == PlayerId.PlayerOne)
                {
                    playerOneHealth = pendingDamage.RemainingHealth;
                }
                else
                {
                    playerTwoHealth = pendingDamage.RemainingHealth;
                }
            }

            RenderHealth();
            pendingDamage = null;
            SetHealthVisible(style.hud.showPersistentHealth);
        }

        public void BeginRestoration(CombatEffectCue restoration)
        {
            if (restoration == null)
            {
                throw new ArgumentNullException(nameof(restoration));
            }

            if (!restoration.RemainingHealth.HasValue)
            {
                throw new ArgumentException(
                    "A restoration cue requires the resolved remaining health.",
                    nameof(restoration));
            }

            activeRestoration = restoration;
            recoveryStartPlayerOneHealth = playerOneHealth;
            recoveryStartPlayerTwoHealth = playerTwoHealth;
            SetHealthVisible(
                style.hud.showPersistentHealth || style.hud.showHealthOnValueChange);
        }

        public void SetRestorationProgress(float progress)
        {
            if (activeRestoration == null)
            {
                return;
            }

            float eased = 1f - (1f - progress) * (1f - progress);
            if (activeRestoration.Target == PlayerId.PlayerOne)
            {
                playerOneHealth = Mathf.RoundToInt(Mathf.Lerp(
                    recoveryStartPlayerOneHealth,
                    activeRestoration.RemainingHealth.Value,
                    eased));
            }
            else
            {
                playerTwoHealth = Mathf.RoundToInt(Mathf.Lerp(
                    recoveryStartPlayerTwoHealth,
                    activeRestoration.RemainingHealth.Value,
                    eased));
            }

            RenderHealth();
        }

        public void CommitRestoration()
        {
            if (activeRestoration != null)
            {
                if (activeRestoration.Target == PlayerId.PlayerOne)
                {
                    playerOneHealth = activeRestoration.RemainingHealth.Value;
                }
                else
                {
                    playerTwoHealth = activeRestoration.RemainingHealth.Value;
                }
            }

            RenderHealth();
            activeRestoration = null;
            SetHealthVisible(style.hud.showPersistentHealth);
        }

        public void BeginStatusDamage(StatusEffectTriggered trigger)
        {
            activeStatusTrigger = trigger ?? throw new ArgumentNullException(nameof(trigger));
            statusStartPlayerOneHealth = playerOneHealth;
            statusStartPlayerTwoHealth = playerTwoHealth;
            SetHealthVisible(
                style.hud.showPersistentHealth || style.hud.showHealthOnValueChange);
        }

        public void SetStatusDamageProgress(float progress)
        {
            if (activeStatusTrigger == null)
            {
                return;
            }

            float eased = 1f - (1f - progress) * (1f - progress);
            if (activeStatusTrigger.TargetId == PlayerId.PlayerOne)
            {
                playerOneHealth = Mathf.RoundToInt(Mathf.Lerp(
                    statusStartPlayerOneHealth,
                    activeStatusTrigger.RemainingHealth,
                    eased));
            }
            else
            {
                playerTwoHealth = Mathf.RoundToInt(Mathf.Lerp(
                    statusStartPlayerTwoHealth,
                    activeStatusTrigger.RemainingHealth,
                    eased));
            }

            RenderHealth();
        }

        public void CommitStatusDamage()
        {
            if (activeStatusTrigger != null)
            {
                if (activeStatusTrigger.TargetId == PlayerId.PlayerOne)
                {
                    playerOneHealth = activeStatusTrigger.RemainingHealth;
                }
                else
                {
                    playerTwoHealth = activeStatusTrigger.RemainingHealth;
                }
            }

            RenderHealth();
            activeStatusTrigger = null;
            SetHealthVisible(style.hud.showPersistentHealth);
        }

        public void ShowRoundEnd()
        {
            comboText.text = string.Empty;
            statusText.text = "RUNDE BEENDET";
            statusText.color = style.arena.muted;
            SetHealthVisible(style.hud.showRoundEndHealth);
            SetContextVisible(style.hud.showRoundEndLabel);
        }

        private void RenderHealth()
        {
            RenderHealth(playerOne, playerOneHealth, maximumHealth);
            RenderHealth(playerTwo, playerTwoHealth, maximumHealth);
        }

        private static DamageDealt LastAttackDamage(System.Collections.Generic.IReadOnlyList<CombatEvent> events)
        {
            DamageDealt result = null;
            foreach (CombatEvent combatEvent in events)
            {
                if (combatEvent is StatusEffectTriggered)
                {
                    break;
                }

                DamageDealt damage = combatEvent as DamageDealt;
                if (damage != null)
                {
                    result = damage;
                }
            }

            return result;
        }

        private static void RenderHealth(HealthWidget widget, int health, int maximum)
        {
            float ratio = Mathf.Clamp01(health / (float)maximum);
            if (widget.FillFromRight)
            {
                widget.Fill.anchorMin = new Vector2(1f - ratio, 0f);
                widget.Fill.anchorMax = Vector2.one;
            }
            else
            {
                widget.Fill.anchorMin = Vector2.zero;
                widget.Fill.anchorMax = new Vector2(ratio, 1f);
            }

            widget.Fill.offsetMin = Vector2.zero;
            widget.Fill.offsetMax = Vector2.zero;
            widget.Value.text = health + " / " + maximum + " LP";
        }

        private HealthWidget CreateHealthWidget(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            bool fillFromRight,
            CombatLayoutProfile layout)
        {
            Image panel = CreateImage(parent, name + " HUD", style.hud.panel);
            panel.rectTransform.anchorMin = anchorMin;
            panel.rectTransform.anchorMax = anchorMax;
            panel.rectTransform.offsetMin = Vector2.zero;
            panel.rectTransform.offsetMax = Vector2.zero;

            Text className = CreateText(
                panel.transform,
                name + " Name",
                style.hud.nameFontSize,
                FontStyle.Bold,
                color,
                fillFromRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            className.rectTransform.anchorMin = layout.nameAnchorMin;
            className.rectTransform.anchorMax = layout.nameAnchorMax;
            className.rectTransform.offsetMin = Vector2.zero;
            className.rectTransform.offsetMax = Vector2.zero;

            Text weapon = CreateText(
                panel.transform,
                name + " Weapon",
                style.hud.weaponFontSize,
                FontStyle.Bold,
                style.arena.muted,
                fillFromRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            weapon.rectTransform.anchorMin = layout.weaponAnchorMin;
            weapon.rectTransform.anchorMax = layout.weaponAnchorMax;
            weapon.rectTransform.offsetMin = Vector2.zero;
            weapon.rectTransform.offsetMax = Vector2.zero;
            weapon.gameObject.SetActive(style.hud.showWeaponText);

            Image track = CreateImage(panel.transform, name + " Health Track", style.hud.track);
            track.rectTransform.anchorMin = layout.healthAnchorMin;
            track.rectTransform.anchorMax = layout.healthAnchorMax;
            track.rectTransform.offsetMin = Vector2.zero;
            track.rectTransform.offsetMax = Vector2.zero;

            Image fill = CreateImage(track.transform, name + " Health Fill", color);
            Text value = CreateText(
                track.transform,
                name + " Health Value",
                style.hud.healthFontSize,
                FontStyle.Bold,
                style.arena.white,
                TextAnchor.MiddleCenter);
            Stretch(value.rectTransform);
            return new HealthWidget(
                panel.gameObject,
                className,
                weapon,
                fill.rectTransform,
                value,
                fillFromRight);
        }

        private void SetHealthVisible(bool visible)
        {
            playerOne.Root.SetActive(visible);
            playerTwo.Root.SetActive(visible);
        }

        private void SetContextVisible(bool visible)
        {
            exchangeText.gameObject.SetActive(visible);
            comboText.gameObject.SetActive(visible);
            statusText.gameObject.SetActive(visible);
        }

        private static void ApplyHealthWidgetLayout(
            HealthWidget widget,
            CombatLayoutProfile layout)
        {
            ApplyAnchors(widget.Name.rectTransform, layout.nameAnchorMin, layout.nameAnchorMax);
            ApplyAnchors(widget.Weapon.rectTransform, layout.weaponAnchorMin, layout.weaponAnchorMax);
            ApplyAnchors(
                widget.Fill.parent.GetComponent<RectTransform>(),
                layout.healthAnchorMin,
                layout.healthAnchorMax);
        }

        private static void ApplyAnchors(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static string HudWeaponText(WeaponCombatProfile profile)
        {
            return profile.DisplayName.ToUpperInvariant() + " · " + WeaponCombatText.Describe(profile);
        }

        private static string CharacterLabel(CharacterId characterId)
        {
            return CharacterRoster.DisplayName(characterId).ToUpperInvariant();
        }

        private static Text CreateText(
            Transform parent,
            string name,
            int size,
            FontStyle style,
            Color color,
            TextAnchor alignment)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            gameObject.transform.SetParent(parent, false);
            Text text = gameObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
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

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private sealed class HealthWidget
        {
            public HealthWidget(
                GameObject root,
                Text name,
                Text weapon,
                RectTransform fill,
                Text value,
                bool fillFromRight)
            {
                Root = root;
                Name = name;
                Weapon = weapon;
                Fill = fill;
                Value = value;
                FillFromRight = fillFromRight;
            }

            public GameObject Root { get; }
            public Text Name { get; }
            public Text Weapon { get; }
            public RectTransform Fill { get; }
            public Text Value { get; }
            public bool FillFromRight { get; }
        }
    }
}
