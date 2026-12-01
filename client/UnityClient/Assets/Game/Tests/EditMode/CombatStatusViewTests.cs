using NUnit.Framework;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatStatusViewTests
    {
        [Test]
        public void View_ProjectsInitialApplicationsAndTriggersWithoutOwningRules()
        {
            var playerOneAnchor = new GameObject("Player One Anchor", typeof(RectTransform));
            var playerTwoAnchor = new GameObject("Player Two Anchor", typeof(RectTransform));
            var view = new CombatStatusView(playerOneAnchor.transform, playerTwoAnchor.transform);

            view.Begin(
                new CombatStatusState(2, 0),
                new CombatStatusState(0, 3));

            Assert.That(view.PlayerOneBleed, Is.EqualTo(2));
            Assert.That(view.PlayerTwoPoison, Is.EqualTo(3));

            view.ApplyApplications(new CombatEvent[]
            {
                new StatusEffectApplied(
                    PlayerId.PlayerOne,
                    PlayerId.PlayerTwo,
                    StatusEffectType.Bleed,
                    4,
                    4)
            });

            Assert.That(view.PlayerTwoBleed, Is.EqualTo(4));

            var poisonTrigger = new StatusEffectTriggered(
                PlayerId.PlayerOne,
                PlayerId.PlayerTwo,
                StatusEffectType.Poison,
                3,
                94,
                2);
            view.SetTriggerProgress(poisonTrigger, 0.5f);
            view.CommitTrigger(poisonTrigger);

            Assert.That(view.PlayerTwoPoison, Is.EqualTo(2));
            Assert.That(
                playerTwoAnchor.transform.Find("Player Two Status/Poison Status").gameObject.activeSelf,
                Is.True);

            Object.DestroyImmediate(playerOneAnchor);
            Object.DestroyImmediate(playerTwoAnchor);
        }

        [Test]
        public void View_HidesBadgeWhenResolvedStatusHasNoRemainingStacks()
        {
            var playerOneAnchor = new GameObject("Player One Anchor", typeof(RectTransform));
            var playerTwoAnchor = new GameObject("Player Two Anchor", typeof(RectTransform));
            var view = new CombatStatusView(playerOneAnchor.transform, playerTwoAnchor.transform);
            view.Begin(CombatStatusState.Empty, new CombatStatusState(5, 0));
            var bleedTrigger = new StatusEffectTriggered(
                PlayerId.PlayerOne,
                PlayerId.PlayerTwo,
                StatusEffectType.Bleed,
                5,
                90,
                0);

            view.CommitTrigger(bleedTrigger);

            Assert.That(view.PlayerTwoBleed, Is.Zero);
            Assert.That(
                playerTwoAnchor.transform.Find("Player Two Status/Bleed Status").gameObject.activeSelf,
                Is.False);

            Object.DestroyImmediate(playerOneAnchor);
            Object.DestroyImmediate(playerTwoAnchor);
        }

        [Test]
        public void View_CanHidePresentationWithoutLosingStatusProjection()
        {
            var playerOneAnchor = new GameObject("Player One Anchor", typeof(RectTransform));
            var playerTwoAnchor = new GameObject("Player Two Anchor", typeof(RectTransform));
            var view = new CombatStatusView(playerOneAnchor.transform, playerTwoAnchor.transform);
            view.Begin(new CombatStatusState(2, 0), new CombatStatusState(0, 3));

            view.HideAll();

            Assert.That(view.IsVisible, Is.False);
            Assert.That(view.PlayerOneBleed, Is.EqualTo(2));
            Assert.That(view.PlayerTwoPoison, Is.EqualTo(3));

            view.ShowCurrent();

            Assert.That(view.IsVisible, Is.True);
            Object.DestroyImmediate(playerOneAnchor);
            Object.DestroyImmediate(playerTwoAnchor);
        }
    }
}
