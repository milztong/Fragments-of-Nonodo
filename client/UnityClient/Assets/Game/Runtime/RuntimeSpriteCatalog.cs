using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Shared procedural sprites for presentation systems. Keeping these primitives
    /// outside an actor rig prevents VFX and weapons from depending on its implementation.
    /// </summary>
    internal static class RuntimeSpriteCatalog
    {
        private static Sprite circle;
        private static Sprite taperedCapsule;

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                {
                    circle = CreateCircle();
                }

                return circle;
            }
        }

        public static Sprite TaperedCapsule
        {
            get
            {
                if (taperedCapsule == null)
                {
                    taperedCapsule = CreateTaperedCapsule();
                }

                return taperedCapsule;
            }
        }

        private static Sprite CreateCircle()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Runtime Circle",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(radius - distance);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                size);
            sprite.name = "Runtime Circle Sprite";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite CreateTaperedCapsule()
        {
            const int width = 64;
            const int height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Runtime Tapered Capsule",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[width * height];
            float centerX = (width - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float vertical = y / (height - 1f);
                float halfWidth = Mathf.Lerp(width * 0.34f, width * 0.47f, vertical);
                float capScale = ResolveCapScale(vertical);
                float visibleHalfWidth = Mathf.Max(0.01f, halfWidth * capScale);
                for (int x = 0; x < width; x++)
                {
                    float edgeDistance = visibleHalfWidth - Mathf.Abs(x - centerX);
                    float alpha = Mathf.Clamp01(edgeDistance + 0.75f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                height);
            sprite.name = "Runtime Tapered Capsule Sprite";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static float ResolveCapScale(float vertical)
        {
            const float capHeight = 0.15f;
            if (vertical < capHeight)
            {
                float value = vertical / capHeight - 1f;
                return Mathf.Sqrt(Mathf.Max(0f, 1f - value * value));
            }

            if (vertical > 1f - capHeight)
            {
                float value = (vertical - (1f - capHeight)) / capHeight;
                return Mathf.Sqrt(Mathf.Max(0f, 1f - value * value));
            }

            return 1f;
        }
    }
}
