using System.Collections.Generic;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class BattleScreenModel
    {
        public BattleScreenModel(
            string roundText,
            string phaseText,
            string initiativeText,
            string cursorText,
            string hintText,
            string playerWeaponTitle,
            string playerWeaponDetail,
            string enemyWeaponTitle,
            string enemyWeaponDetail,
            int playerHealth,
            int enemyHealth,
            IReadOnlyList<ActionSlotModel> playerAttackSlots,
            IReadOnlyList<ActionSlotModel> playerDefenseSlots,
            int enemyAttackCursor,
            int enemyDefenseCursor,
            IReadOnlyList<AttackChoiceModel> attackChoices,
            IReadOnlyList<DefenseChoiceModel> defenseChoices,
            ComparisonViewModel comparison,
            IReadOnlyList<string> recentLog,
            bool canEdit,
            bool canConfirm,
            bool isResolving,
            bool showNextRound,
            bool showRestart,
            bool showContinue)
        {
            RoundText = roundText;
            PhaseText = phaseText;
            InitiativeText = initiativeText;
            CursorText = cursorText;
            HintText = hintText;
            PlayerWeaponTitle = playerWeaponTitle;
            PlayerWeaponDetail = playerWeaponDetail;
            EnemyWeaponTitle = enemyWeaponTitle;
            EnemyWeaponDetail = enemyWeaponDetail;
            PlayerHealth = playerHealth;
            EnemyHealth = enemyHealth;
            PlayerAttackSlots = playerAttackSlots;
            PlayerDefenseSlots = playerDefenseSlots;
            EnemyAttackCursor = enemyAttackCursor;
            EnemyDefenseCursor = enemyDefenseCursor;
            AttackChoices = attackChoices;
            DefenseChoices = defenseChoices;
            Comparison = comparison;
            RecentLog = recentLog;
            CanEdit = canEdit;
            CanConfirm = canConfirm;
            IsResolving = isResolving;
            ShowNextRound = showNextRound;
            ShowRestart = showRestart;
            ShowContinue = showContinue;
        }

        public string RoundText { get; }
        public string PhaseText { get; }
        public string InitiativeText { get; }
        public string CursorText { get; }
        public string HintText { get; }
        public string PlayerWeaponTitle { get; }
        public string PlayerWeaponDetail { get; }
        public string EnemyWeaponTitle { get; }
        public string EnemyWeaponDetail { get; }
        public int PlayerHealth { get; }
        public int EnemyHealth { get; }
        public IReadOnlyList<ActionSlotModel> PlayerAttackSlots { get; }
        public IReadOnlyList<ActionSlotModel> PlayerDefenseSlots { get; }
        public int EnemyAttackCursor { get; }
        public int EnemyDefenseCursor { get; }
        public IReadOnlyList<AttackChoiceModel> AttackChoices { get; }
        public IReadOnlyList<DefenseChoiceModel> DefenseChoices { get; }
        public ComparisonViewModel Comparison { get; }
        public IReadOnlyList<string> RecentLog { get; }
        public bool CanEdit { get; }
        public bool CanConfirm { get; }
        public bool IsResolving { get; }
        public bool ShowNextRound { get; }
        public bool ShowRestart { get; }
        public bool ShowContinue { get; }
    }

    internal sealed class ActionSlotModel
    {
        public ActionSlotModel(string title, string detail, bool isEmpty, bool isActive)
        {
            Title = title;
            Detail = detail;
            IsEmpty = isEmpty;
            IsActive = isActive;
        }

        public string Title { get; }
        public string Detail { get; }
        public bool IsEmpty { get; }
        public bool IsActive { get; }
    }

    internal sealed class AttackChoiceModel
    {
        private AttackChoiceModel(AttackChoice choice, string title, string detail, bool isSelected, bool isAssigned)
        {
            Choice = choice;
            Title = title;
            Detail = detail;
            IsSelected = isSelected;
            IsAssigned = isAssigned;
        }

        public AttackChoice Choice { get; }
        public string Title { get; }
        public string Detail { get; }
        public bool IsSelected { get; }
        public bool IsAssigned { get; }

        public static AttackChoiceModel Basic(AttackType type, bool selected)
        {
            return new AttackChoiceModel(
                AttackChoice.Basic(type),
                BattleText.AttackLabel(type),
                "Basis · " + BattleRules.BaseAttackDamage + " Schaden",
                selected,
                false);
        }

        public static AttackChoiceModel Card(CardInstance card, bool selected, bool assigned)
        {
            string tags = CardTagText.Describe(card.Definition.Tags);
            return new AttackChoiceModel(
                AttackChoice.Card(card.InstanceId),
                card.Definition.DisplayName,
                BattleText.AttackLabel(card.Definition.AttackType.Value) + " · " +
                    card.Definition.Damage + " Schaden" +
                    (string.IsNullOrEmpty(tags) ? string.Empty : " · " + tags),
                selected,
                assigned);
        }

        public static AttackChoiceModel Clear(bool selected)
        {
            return new AttackChoiceModel(AttackChoice.Clear(), "Leeren", "Angriffsfeld", selected, false);
        }
    }

    internal sealed class DefenseChoiceModel
    {
        private DefenseChoiceModel(
            DefenseChoice choice,
            string title,
            string detail,
            bool isSelected,
            bool isAssigned)
        {
            Choice = choice;
            Title = title;
            Detail = detail;
            IsSelected = isSelected;
            IsAssigned = isAssigned;
        }

        public DefenseChoice Choice { get; }
        public string Title { get; }
        public string Detail { get; }
        public bool IsSelected { get; }
        public bool IsAssigned { get; }

        public static DefenseChoiceModel Action(DefenseType type, bool selected)
        {
            return new DefenseChoiceModel(
                DefenseChoice.Action(type),
                BattleText.DefenseLabel(type),
                BattleText.CounteredAttackLabel(type),
                selected,
                false);
        }

        public static DefenseChoiceModel Card(CardInstance card, bool selected, bool assigned)
        {
            return new DefenseChoiceModel(
                DefenseChoice.Card(card.InstanceId),
                card.Definition.DisplayName,
                BattleText.DefenseLabel(card.Definition.DefenseType.Value) + " · blockt 1 Angriff",
                selected,
                assigned);
        }

        public static DefenseChoiceModel Clear(bool selected)
        {
            return new DefenseChoiceModel(
                DefenseChoice.Clear(),
                "Leeren",
                "Verteidigungsfeld",
                selected,
                false);
        }
    }

    internal sealed class ComparisonViewModel
    {
        public ComparisonViewModel(
            string attackOwner,
            string attackTitle,
            string attackDetail,
            string defenseOwner,
            string defenseTitle,
            string defenseDetail,
            string outcome,
            bool wasCountered)
        {
            AttackOwner = attackOwner;
            AttackTitle = attackTitle;
            AttackDetail = attackDetail;
            DefenseOwner = defenseOwner;
            DefenseTitle = defenseTitle;
            DefenseDetail = defenseDetail;
            Outcome = outcome;
            WasCountered = wasCountered;
        }

        public string AttackOwner { get; }
        public string AttackTitle { get; }
        public string AttackDetail { get; }
        public string DefenseOwner { get; }
        public string DefenseTitle { get; }
        public string DefenseDetail { get; }
        public string Outcome { get; }
        public bool WasCountered { get; }
    }
}
