using NUnit.Framework;
using StickCardRoguelike.Domain;
using System.Linq;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class PlayerPlanDraftTests
    {
        [Test]
        public void Draft_IsCompleteOnlyAfterAllTenSlotsAreFilled()
        {
            var draft = new PlayerPlanDraft(BattleRules.SlotsPerQueue);

            draft.SelectAttack(AttackChoice.Basic(AttackType.Light));
            draft.SelectDefense(DefenseChoice.Action(DefenseType.Parry));
            Assert.That(draft.IsComplete, Is.False);

            for (int index = 0; index < BattleRules.SlotsPerQueue; index++)
            {
                draft.SelectAttack(AttackChoice.Basic(AttackType.Light));
                draft.ApplySelectedAttack(index);
                draft.SelectDefense(DefenseChoice.Action(DefenseType.Parry));
                draft.ApplySelectedDefense(index);
            }

            Assert.That(draft.IsComplete, Is.True);
            Assert.That(draft.CreateSubmission(), Is.Not.Null);
        }

        [Test]
        public void CardChoice_MovesTheCardInsteadOfDuplicatingIt()
        {
            var draft = new PlayerPlanDraft(BattleRules.SlotsPerQueue);
            draft.SelectAttack(AttackChoice.Card("card-01"));

            draft.ApplySelectedAttack(0);
            draft.ApplySelectedAttack(3);

            Assert.That(draft.CreateAttackSlotModels(0, MatchPhase.Planning)[0].IsEmpty, Is.True);
            Assert.That(draft.CreateAttackSlotModels(0, MatchPhase.Planning)[3].IsEmpty, Is.False);
            Assert.That(draft.IsCardAssigned("card-01"), Is.True);
        }

        [Test]
        public void ClearChoices_RemoveExistingAssignments()
        {
            var draft = new PlayerPlanDraft(BattleRules.SlotsPerQueue);
            draft.SelectAttack(AttackChoice.Basic(AttackType.Heavy));
            draft.ApplySelectedAttack(2);
            draft.SelectDefense(DefenseChoice.Action(DefenseType.Block));
            draft.ApplySelectedDefense(2);

            draft.SelectAttack(AttackChoice.Clear());
            draft.ApplySelectedAttack(2);
            draft.SelectDefense(DefenseChoice.Clear());
            draft.ApplySelectedDefense(2);

            Assert.That(draft.CreateAttackSlotModels(0, MatchPhase.Planning)[2].IsEmpty, Is.True);
            Assert.That(draft.CreateDefenseSlotModels(0, MatchPhase.Planning)[2].IsEmpty, Is.True);
        }

        [Test]
        public void Snapshot_RebuildsVisiblePlanIncludingCardAssignment()
        {
            var snapshot = new PlayerPlanSnapshot(
                new[]
                {
                    new AttackMoveSnapshot(ActionSource.StandardCard, AttackType.Light, "card-01"),
                    new AttackMoveSnapshot(ActionSource.Basic, AttackType.Heavy, null),
                    new AttackMoveSnapshot(ActionSource.Basic, AttackType.Class, null),
                    new AttackMoveSnapshot(ActionSource.Basic, AttackType.Light, null),
                    new AttackMoveSnapshot(ActionSource.Basic, AttackType.Heavy, null)
                },
                Enumerable.Repeat(
                    new DefenseMoveSnapshot(ActionSource.Basic, DefenseType.Block, null),
                    BattleRules.SlotsPerQueue));

            PlayerPlanDraft draft = PlayerPlanDraft.FromSnapshot(snapshot);

            Assert.That(draft.IsComplete, Is.True);
            Assert.That(draft.IsCardAssigned("card-01"), Is.True);
            Assert.That(draft.CreateAttackSlotModels(0, MatchPhase.RoundEnded)[0].IsEmpty, Is.False);
            Assert.That(draft.CreateDefenseSlotModels(0, MatchPhase.RoundEnded)[4].IsEmpty, Is.False);
        }

        [Test]
        public void DefenseCardChoice_MovesTheCardInsteadOfDuplicatingIt()
        {
            var draft = new PlayerPlanDraft(BattleRules.SlotsPerQueue);
            draft.SelectDefense(DefenseChoice.Card("shield-01"));

            draft.ApplySelectedDefense(0);
            draft.ApplySelectedDefense(4);

            Assert.That(draft.CreateDefenseSlotModels(0, MatchPhase.Planning)[0].IsEmpty, Is.True);
            Assert.That(draft.CreateDefenseSlotModels(0, MatchPhase.Planning)[4].IsEmpty, Is.False);
            Assert.That(draft.IsCardAssigned("shield-01"), Is.True);
        }
    }
}
