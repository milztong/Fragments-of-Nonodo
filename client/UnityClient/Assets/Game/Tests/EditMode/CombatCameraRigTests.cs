using NUnit.Framework;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CombatCameraRigTests
    {
        [Test]
        public void SetShot_AppliesFocusZoomAndParallaxWithoutMovingGameActors()
        {
            var root = new GameObject("Camera Rig Test Root");
            RectTransform stage = CreateRect(root.transform, "Stage");
            RectTransform far = CreateRect(root.transform, "Far");
            RectTransform near = CreateRect(root.transform, "Near");
            var camera = new CombatCameraRig(stage, far, near);

            camera.SetShot(400f, 1.2f, 2f, 10f);
            camera.SetShake(new Vector2(12f, -4f));

            Assert.That(stage.anchoredPosition.x, Is.EqualTo(-68f).Within(0.01f));
            Assert.That(stage.anchoredPosition.y, Is.EqualTo(6f).Within(0.01f));
            Assert.That(stage.localScale.x, Is.EqualTo(1.2f).Within(0.001f));
            Assert.That(far.anchoredPosition.x, Is.EqualTo(-6.4f).Within(0.01f));
            Assert.That(near.anchoredPosition.x, Is.EqualTo(-25.6f).Within(0.01f));

            camera.Reset();
            Assert.That(stage.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(stage.localScale, Is.EqualTo(Vector3.one));
            Object.DestroyImmediate(root);
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }
    }
}
