using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal enum DraftChoiceKind
    {
        Basic,
        Card,
        Clear
    }

    internal sealed class AttackChoice : IEquatable<AttackChoice>
    {
        private AttackChoice(DraftChoiceKind kind, AttackType type, string cardInstanceId)
        {
            Kind = kind;
            Type = type;
            CardInstanceId = cardInstanceId;
        }

        public DraftChoiceKind Kind { get; }
        public AttackType Type { get; }
        public string CardInstanceId { get; }

        public static AttackChoice Basic(AttackType type)
        {
            return new AttackChoice(DraftChoiceKind.Basic, type, string.Empty);
        }

        public static AttackChoice Card(string cardInstanceId)
        {
            if (string.IsNullOrWhiteSpace(cardInstanceId))
            {
                throw new ArgumentException("A card choice requires an instance id.", nameof(cardInstanceId));
            }

            return new AttackChoice(DraftChoiceKind.Card, default, cardInstanceId);
        }

        public static AttackChoice Clear()
        {
            return new AttackChoice(DraftChoiceKind.Clear, default, string.Empty);
        }

        public bool Equals(AttackChoice other)
        {
            return other != null &&
                Kind == other.Kind &&
                Type == other.Type &&
                string.Equals(CardInstanceId, other.CardInstanceId, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as AttackChoice);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((int)Kind * 397) ^ ((int)Type * 17) ^ CardInstanceId.GetHashCode();
            }
        }
    }

    internal sealed class DefenseChoice : IEquatable<DefenseChoice>
    {
        private DefenseChoice(DraftChoiceKind kind, DefenseType type, string cardInstanceId)
        {
            Kind = kind;
            Type = type;
            CardInstanceId = cardInstanceId;
        }

        public DraftChoiceKind Kind { get; }
        public DefenseType Type { get; }
        public string CardInstanceId { get; }

        public static DefenseChoice Action(DefenseType type)
        {
            return new DefenseChoice(DraftChoiceKind.Basic, type, string.Empty);
        }

        public static DefenseChoice Card(string cardInstanceId)
        {
            if (string.IsNullOrWhiteSpace(cardInstanceId))
            {
                throw new ArgumentException("A card choice requires an instance id.", nameof(cardInstanceId));
            }

            return new DefenseChoice(DraftChoiceKind.Card, default, cardInstanceId);
        }

        public static DefenseChoice Clear()
        {
            return new DefenseChoice(DraftChoiceKind.Clear, default, string.Empty);
        }

        public bool Equals(DefenseChoice other)
        {
            return other != null &&
                Kind == other.Kind &&
                Type == other.Type &&
                string.Equals(CardInstanceId, other.CardInstanceId, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as DefenseChoice);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((int)Kind * 397) ^ ((int)Type * 17) ^ CardInstanceId.GetHashCode();
            }
        }
    }

    internal sealed class PlayerPlanDraft
    {
        private readonly AttackChoice[] attacks;
        private readonly DefenseChoice[] defenses;
        private AttackChoice selectedAttack;
        private DefenseChoice selectedDefense;

        public PlayerPlanDraft(int slotCount)
        {
            if (slotCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount));
            }

            attacks = new AttackChoice[slotCount];
            defenses = new DefenseChoice[slotCount];
        }

        public bool IsComplete => attacks.All(choice => choice != null) && defenses.All(choice => choice != null);

        public static PlayerPlanDraft FromSnapshot(PlayerPlanSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var draft = new PlayerPlanDraft(snapshot.Attacks.Count);
            for (int index = 0; index < snapshot.Attacks.Count; index++)
            {
                AttackMoveSnapshot attack = snapshot.Attacks[index];
                draft.attacks[index] = attack.Source == ActionSource.StandardCard
                    ? AttackChoice.Card(attack.CardInstanceId)
                    : AttackChoice.Basic(attack.AttackType);
                DefenseMoveSnapshot defense = snapshot.Defenses[index];
                draft.defenses[index] = defense.Source == ActionSource.StandardCard
                    ? DefenseChoice.Card(defense.CardInstanceId)
                    : DefenseChoice.Action(defense.DefenseType);
            }

            return draft;
        }

        public string Instruction
        {
            get
            {
                int missingAttacks = attacks.Count(choice => choice == null);
                int missingDefenses = defenses.Count(choice => choice == null);

                if (selectedAttack != null)
                {
                    return "Angriff gewählt: Tippe auf ein Angriffsfeld. Noch offen: " + missingAttacks + ".";
                }

                if (selectedDefense != null)
                {
                    return "Verteidigung gewählt: Tippe auf ein Verteidigungsfeld. Noch offen: " + missingDefenses + ".";
                }

                if (IsComplete)
                {
                    return "Plan vollständig. Du kannst ihn jetzt bestätigen.";
                }

                return "Wähle unten eine Aktion und danach ein Feld · offen: A" + missingAttacks + " / V" + missingDefenses;
            }
        }

        public void SelectAttack(AttackChoice choice)
        {
            selectedAttack = choice ?? throw new ArgumentNullException(nameof(choice));
            selectedDefense = null;
        }

        public void SelectDefense(DefenseChoice choice)
        {
            selectedDefense = choice ?? throw new ArgumentNullException(nameof(choice));
            selectedAttack = null;
        }

        public void ApplySelectedAttack(int index)
        {
            ValidateIndex(index);
            if (selectedAttack == null)
            {
                return;
            }

            if (selectedAttack.Kind == DraftChoiceKind.Clear)
            {
                attacks[index] = null;
                return;
            }

            if (selectedAttack.Kind == DraftChoiceKind.Card)
            {
                for (int slot = 0; slot < attacks.Length; slot++)
                {
                    AttackChoice existing = attacks[slot];
                    if (existing != null &&
                        existing.Kind == DraftChoiceKind.Card &&
                        string.Equals(existing.CardInstanceId, selectedAttack.CardInstanceId, StringComparison.Ordinal))
                    {
                        attacks[slot] = null;
                    }
                }
            }

            attacks[index] = selectedAttack;
        }

        public void ApplySelectedDefense(int index)
        {
            ValidateIndex(index);
            if (selectedDefense == null)
            {
                return;
            }

            if (selectedDefense.Kind == DraftChoiceKind.Clear)
            {
                defenses[index] = null;
                return;
            }

            if (selectedDefense.Kind == DraftChoiceKind.Card)
            {
                for (int slot = 0; slot < defenses.Length; slot++)
                {
                    DefenseChoice existing = defenses[slot];
                    if (existing != null &&
                        existing.Kind == DraftChoiceKind.Card &&
                        string.Equals(existing.CardInstanceId, selectedDefense.CardInstanceId, StringComparison.Ordinal))
                    {
                        defenses[slot] = null;
                    }
                }
            }

            defenses[index] = selectedDefense;
        }

        public bool IsAttackSelected(AttackChoice choice)
        {
            return selectedAttack != null && selectedAttack.Equals(choice);
        }

        public bool IsDefenseSelected(DefenseChoice choice)
        {
            return selectedDefense != null && selectedDefense.Equals(choice);
        }

        public bool IsCardAssigned(string cardInstanceId)
        {
            return attacks.Any(choice => choice != null &&
                choice.Kind == DraftChoiceKind.Card &&
                string.Equals(choice.CardInstanceId, cardInstanceId, StringComparison.Ordinal)) ||
                defenses.Any(choice => choice != null &&
                    choice.Kind == DraftChoiceKind.Card &&
                    string.Equals(choice.CardInstanceId, cardInstanceId, StringComparison.Ordinal));
        }

        public PlayerPlanSubmission CreateSubmission()
        {
            if (!IsComplete)
            {
                throw new InvalidOperationException("The plan is not complete.");
            }

            AttackSelection[] attackSelections = attacks
                .Select(choice => choice.Kind == DraftChoiceKind.Card
                    ? AttackSelection.Card(choice.CardInstanceId)
                    : AttackSelection.Basic(choice.Type))
                .ToArray();
            DefenseSelection[] defenseSelections = defenses
                .Select(choice => choice.Kind == DraftChoiceKind.Card
                    ? DefenseSelection.Card(choice.CardInstanceId)
                    : DefenseSelection.Basic(choice.Type))
                .ToArray();
            return new PlayerPlanSubmission(attackSelections, defenseSelections);
        }

        public IReadOnlyList<ActionSlotModel> CreateAttackSlotModels(int activeCursor, MatchPhase phase)
        {
            var models = new ActionSlotModel[attacks.Length];
            for (int index = 0; index < attacks.Length; index++)
            {
                AttackChoice choice = attacks[index];
                string title = choice == null
                    ? "LEER"
                    : choice.Kind == DraftChoiceKind.Card
                        ? "KARTE"
                        : BattleText.AttackLabel(choice.Type).ToUpperInvariant();
                string detail = choice == null
                    ? "Aktion wählen"
                    : choice.Kind == DraftChoiceKind.Card
                        ? "Spezialangriff"
                        : BattleRules.BaseAttackDamage + " Schaden";
                models[index] = new ActionSlotModel(
                    (index + 1) + " · " + title,
                    detail,
                    choice == null,
                    phase == MatchPhase.Resolving && index == activeCursor);
            }

            return models;
        }

        public IReadOnlyList<ActionSlotModel> CreateDefenseSlotModels(int activeCursor, MatchPhase phase)
        {
            var models = new ActionSlotModel[defenses.Length];
            for (int index = 0; index < defenses.Length; index++)
            {
                DefenseChoice defense = defenses[index];
                bool isCard = defense != null && defense.Kind == DraftChoiceKind.Card;
                models[index] = new ActionSlotModel(
                    (index + 1) + " · " + (defense != null
                        ? isCard
                            ? "SCHILDKARTE"
                            : BattleText.DefenseLabel(defense.Type).ToUpperInvariant()
                        : "LEER"),
                    defense != null
                        ? isCard
                            ? "blockt 1 Angriff"
                            : BattleText.CounteredAttackLabel(defense.Type)
                        : "Aktion wählen",
                    defense == null,
                    phase == MatchPhase.Resolving && index == activeCursor);
            }

            return models;
        }

        private void ValidateIndex(int index)
        {
            if (index < 0 || index >= attacks.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
