using System;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class WeaponVisualTests
    {
        [Test]
        public void Catalog_MapsClassesAndAllPrototypeWeaponClasses()
        {
            Assert.That(
                WeaponVisualCatalog.ForCharacter(CharacterId.Rain).WeaponClassId,
                Is.EqualTo(WeaponClassIds.OneHandedSword));
            Assert.That(
                WeaponVisualCatalog.ForCharacter(CharacterId.Fina).WeaponClassId,
                Is.EqualTo(WeaponClassIds.Staff));
            Assert.That(
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.Greatsword).WeaponClassId,
                Is.EqualTo(WeaponClassIds.Greatsword));
        }

        [Test]
        public void Renderer_ReusesObjectsWhenSwitchingWeaponClasses()
        {
            var root = new GameObject("Weapon Renderer Test", typeof(RectTransform));
            var renderer = new WeaponVisualRenderer(
                root.GetComponent<RectTransform>(),
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.OneHandedSword));
            Transform visualRoot = root.transform.Find("Weapon Visual Root");

            Assert.That(visualRoot.Find("Weapon").gameObject.activeSelf, Is.True);
            Assert.That(visualRoot.Find("Mage Staff").gameObject.activeSelf, Is.False);

            WeaponVisualSpec greatsword = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.Greatsword);
            renderer.Equip(greatsword);
            Assert.That(renderer.EquippedWeaponId, Is.EqualTo(greatsword.Id));
            Assert.That(renderer.EquippedWeaponClassId, Is.EqualTo(WeaponClassIds.Greatsword));
            Assert.That(visualRoot.Find("Weapon").GetComponent<Image>().rectTransform.sizeDelta.x,
                Is.EqualTo(34f));

            renderer.Equip(WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.Staff));
            Assert.That(visualRoot.Find("Weapon").gameObject.activeSelf, Is.False);
            Assert.That(visualRoot.Find("Mage Staff").gameObject.activeSelf, Is.True);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void GeneratedSprite_UsesValidatedAssetWithoutChangingTheSocket()
        {
            var root = new GameObject("Generated Weapon Test", typeof(RectTransform));
            var texture = new Texture2D(64, 128, TextureFormat.RGBA32, false);
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, 64f, 128f),
                new Vector2(0.5f, 0.05f));
            var generated = new WeaponVisualSpec(
                "generated.test-sword",
                "Generated Test Sword",
                WeaponClassCatalog.BuiltIn.GetRequired(WeaponClassIds.OneHandedSword),
                new Vector2(64f, 180f),
                new Vector2(0.5f, 0.05f),
                Color.white,
                Color.yellow,
                Color.cyan,
                sprite);
            var renderer = new WeaponVisualRenderer(root.GetComponent<RectTransform>(), generated);
            Transform generatedObject = root.transform.Find(
                "Weapon Visual Root/Generated Weapon Sprite");

            Assert.That(renderer.EquippedWeaponId, Is.EqualTo("generated.test-sword"));
            Assert.That(generatedObject.gameObject.activeSelf, Is.True);
            Assert.That(generatedObject.GetComponent<Image>().sprite, Is.SameAs(sprite));

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }

        [Test]
        public void GeneratedSprite_RejectsLandscapeAssets()
        {
            var landscapeTexture = new Texture2D(128, 64, TextureFormat.RGBA32, false);
            Sprite landscape = Sprite.Create(
                landscapeTexture,
                new Rect(0f, 0f, 128f, 64f),
                new Vector2(0.5f, 0.05f));

            Assert.Throws<ArgumentException>(() => new WeaponVisualSpec(
                "generated.invalid",
                "Invalid",
                WeaponClassCatalog.BuiltIn.GetRequired(WeaponClassIds.OneHandedSword),
                new Vector2(64f, 180f),
                new Vector2(0.5f, 0.05f),
                Color.white,
                Color.yellow,
                Color.cyan,
                landscape));

            Object.DestroyImmediate(landscape);
            Object.DestroyImmediate(landscapeTexture);
        }

        [Test]
        public void VisualSpec_RejectsNonFiniteRigValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponVisualSpec(
                "generated.invalid-size",
                "Invalid Size",
                WeaponClassCatalog.BuiltIn.GetRequired(WeaponClassIds.OneHandedSword),
                new Vector2(float.NaN, 180f),
                new Vector2(0.5f, 0.05f),
                Color.white,
                Color.yellow,
                Color.cyan));

            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponVisualSpec(
                "generated.invalid-grip",
                "Invalid Grip",
                WeaponClassCatalog.BuiltIn.GetRequired(WeaponClassIds.OneHandedSword),
                new Vector2(64f, 180f),
                new Vector2(float.PositiveInfinity, 0.05f),
                Color.white,
                Color.yellow,
                Color.cyan));
        }
    }
}
