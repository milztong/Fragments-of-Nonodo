using System;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatActorRigContractTests
    {
        [Test]
        public void StickFigureFactory_CreatesActorThroughTheRigContract()
        {
            var root = new GameObject("Rig Contract Test", typeof(RectTransform));
            try
            {
                var request = new CombatActorRigRequest(
                    root.transform,
                    "Test Rig",
                    CharacterId.Rain,
                    Vector2.zero,
                    true,
                    Color.white,
                    WeaponVisualCatalog.ForCharacter(CharacterId.Rain));

                ICombatActorRig rig = new StickFigureRigFactory().Create(request);

                Assert.That(rig, Is.InstanceOf<StickFigureRig>());
                Assert.That(rig.FacingDirection, Is.EqualTo(1f));
                Assert.That(rig.StagePosition, Is.EqualTo(Vector2.zero));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Request_RejectsMissingParentOrName()
        {
            var root = new GameObject("Rig Request Test");
            try
            {
                Assert.Throws<ArgumentNullException>(() => new CombatActorRigRequest(
                    null,
                    "Rig",
                    CharacterId.Rain,
                    Vector2.zero,
                    true,
                    Color.white,
                    null));
                Assert.Throws<ArgumentException>(() => new CombatActorRigRequest(
                    root.transform,
                    " ",
                    CharacterId.Rain,
                    Vector2.zero,
                    true,
                    Color.white,
                    null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RuntimeSpriteCatalog_ReusesTheGeneratedPrimitive()
        {
            Sprite first = RuntimeSpriteCatalog.Circle;
            Sprite second = RuntimeSpriteCatalog.Circle;
            Sprite firstLimb = RuntimeSpriteCatalog.TaperedCapsule;
            Sprite secondLimb = RuntimeSpriteCatalog.TaperedCapsule;

            Assert.That(second, Is.SameAs(first));
            Assert.That(secondLimb, Is.SameAs(firstLimb));
        }

        [Test]
        public void StickFigureRig_HidesRigControlsBehindAClosedInkSilhouette()
        {
            var root = new GameObject("Rig V2 Test", typeof(RectTransform));
            try
            {
                var request = new CombatActorRigRequest(
                    root.transform,
                    "Swordsman Rig",
                    CharacterId.Rain,
                    Vector2.zero,
                    true,
                    Color.cyan,
                    WeaponVisualCatalog.ForCharacter(CharacterId.Rain),
                    new StickFigureStyle());

                new StickFigureRigFactory().Create(request);

                Transform actor = root.transform.Find("Swordsman Rig");
                Transform head = actor.Find("Head");
                Transform identityHalo = actor.Find("Identity Halo");
                Transform weaponArm = actor.Find("Weapon Upper Arm");
                Transform weaponForearm = weaponArm.Find("Weapon Forearm");

                Assert.That(head.GetComponent<Image>().sprite,
                    Is.SameAs(RuntimeSpriteCatalog.Circle));
                Assert.That(((RectTransform)head).anchorMin.y, Is.Zero);
                Assert.That(((RectTransform)head).anchorMax.y, Is.Zero);
                Assert.That(head.GetComponent<Image>().color.r, Is.LessThan(0.15f));
                Assert.That(identityHalo, Is.Not.Null);
                Assert.That(weaponArm.GetComponent<Image>().sprite,
                    Is.SameAs(RuntimeSpriteCatalog.TaperedCapsule));
                Assert.That(weaponArm.GetComponent<Image>().color.r, Is.LessThan(0.15f));
                Assert.That(((RectTransform)weaponForearm).anchoredPosition.y,
                    Is.EqualTo(4f));
                Assert.That(weaponArm.Find("Weapon Elbow Merge"), Is.Not.Null);
                Assert.That(weaponForearm.Find("Weapon Fist"), Is.Null);
                Assert.That(weaponForearm.Find("Weapon Socket"), Is.Not.Null);
                Assert.That(actor.Find("Front Thigh/Front Knee Merge"), Is.Not.Null);
                Assert.That(actor.Find("Front Thigh/Front Shin/Front Foot"), Is.Not.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void StickFigureStyle_GivesClassesDistinctSharedRigSilhouettes()
        {
            var style = new StickFigureStyle();

            StickFigureSilhouette swordsman = style.Resolve(CharacterId.Rain);
            StickFigureSilhouette darkMage = style.Resolve(CharacterId.Fina);

            Assert.That(swordsman.torsoSize.x, Is.GreaterThan(darkMage.torsoSize.x));
            Assert.That(swordsman.jointSize, Is.GreaterThan(darkMage.jointSize));
            Assert.That(darkMage.torsoSize.y, Is.GreaterThan(swordsman.torsoSize.y));
        }
    }
}
