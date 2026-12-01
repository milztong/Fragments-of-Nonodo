using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Full-screen, HUD-free surface for the resolved duel. It only displays the texture
    /// produced by the sprite sequence player and owns no combat or animation decisions.
    /// </summary>
    internal sealed class DuelSpriteStageView : MonoBehaviour
    {
        private GameObject root;
        private RawImage surface;

        private void Awake()
        {
            Build();
            Hide();
        }

        public void Show(Texture texture)
        {
            surface.texture = texture;
            root.SetActive(true);
        }

        public void Hide()
        {
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        private void Build()
        {
            root = new GameObject(
                "Combat Sprite Stage",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler));
            root.transform.SetParent(transform, false);

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GameObject backgroundObject = new GameObject(
                "Combat Sprite Stage Background",
                typeof(RectTransform),
                typeof(Image));
            backgroundObject.transform.SetParent(root.transform, false);
            Image background = backgroundObject.GetComponent<Image>();
            background.color = new Color(0.075f, 0.085f, 0.115f, 1f);
            background.raycastTarget = false;
            Stretch(background.rectTransform);

            GameObject surfaceObject = new GameObject(
                "Combat Sprite Stage Surface",
                typeof(RectTransform),
                typeof(RawImage),
                typeof(AspectRatioFitter));
            surfaceObject.transform.SetParent(root.transform, false);
            surface = surfaceObject.GetComponent<RawImage>();
            surface.color = Color.white;
            surface.raycastTarget = false;
            AspectRatioFitter fitter = surfaceObject.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1536f / 720f;
            Stretch(surface.rectTransform);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
