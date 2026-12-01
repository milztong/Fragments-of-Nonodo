using System;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Presentation-only virtual camera for the UI combat stage. It moves and scales the
    /// stage instead of a Unity Camera, which keeps the mobile overlay resolution-independent.
    /// </summary>
    internal sealed class CombatCameraRig
    {
        private readonly RectTransform stage;
        private readonly RectTransform farBackground;
        private readonly RectTransform nearBackground;

        private Vector2 shotPosition;
        private Vector2 shakeOffset;
        private float shotTilt;

        public CombatCameraRig(
            RectTransform stage,
            RectTransform farBackground,
            RectTransform nearBackground)
        {
            this.stage = stage ?? throw new ArgumentNullException(nameof(stage));
            this.farBackground = farBackground ?? throw new ArgumentNullException(nameof(farBackground));
            this.nearBackground = nearBackground ?? throw new ArgumentNullException(nameof(nearBackground));
            Reset();
        }

        public void Reset()
        {
            shotPosition = Vector2.zero;
            shakeOffset = Vector2.zero;
            shotTilt = 0f;
            stage.anchoredPosition = Vector2.zero;
            stage.localScale = Vector3.one;
            stage.localRotation = Quaternion.identity;
            farBackground.anchoredPosition = Vector2.zero;
            nearBackground.anchoredPosition = Vector2.zero;
        }

        public void SetShot(float focusX, float zoom, float tilt = 0f, float verticalOffset = 0f)
        {
            float clampedZoom = Mathf.Clamp(zoom, 0.9f, 1.28f);
            shotPosition = new Vector2(-focusX * 0.2f, verticalOffset);
            shotTilt = Mathf.Clamp(tilt, -2.5f, 2.5f);
            stage.localScale = Vector3.one * clampedZoom;
            ApplyTransforms();
        }

        public void SetShake(Vector2 offset)
        {
            shakeOffset = offset;
            ApplyTransforms();
        }

        private void ApplyTransforms()
        {
            stage.anchoredPosition = shotPosition + shakeOffset;
            stage.localRotation = Quaternion.Euler(0f, 0f, shotTilt + shakeOffset.x * 0.025f);

            // The background follows only a fraction of the stage movement. This small
            // difference is enough to suggest depth without a 3D scene or extra camera.
            farBackground.anchoredPosition = new Vector2(shotPosition.x * 0.08f, 0f);
            nearBackground.anchoredPosition = new Vector2(shotPosition.x * 0.32f, 0f);
        }
    }
}
