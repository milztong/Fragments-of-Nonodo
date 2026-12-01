using System;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatLayoutOrientation
    {
        Landscape,
        Portrait
    }

    [Serializable]
    internal sealed class CombatResponsiveLayoutStyle
    {
        [SerializeField] internal bool respectSafeArea = true;
        [Min(0.1f)] [SerializeField] internal float portraitAspectThreshold = 1f;
        [SerializeField] internal CombatLayoutProfile landscape =
            CombatLayoutProfile.CreateLandscape();
        [SerializeField] internal CombatLayoutProfile portrait =
            CombatLayoutProfile.CreatePortrait();

        internal CombatLayoutProfile Resolve(Vector2Int screenSize)
        {
            CombatLayoutOrientation orientation = OrientationFor(screenSize);
            CombatLayoutProfile resolved = orientation == CombatLayoutOrientation.Portrait
                ? portrait
                : landscape;
            return resolved ?? CombatLayoutProfile.CreateLandscape();
        }

        internal CombatLayoutOrientation OrientationFor(Vector2Int screenSize)
        {
            if (screenSize.x <= 0 || screenSize.y <= 0)
            {
                return CombatLayoutOrientation.Landscape;
            }

            float aspect = screenSize.x / (float)screenSize.y;
            return aspect < Mathf.Max(0.1f, portraitAspectThreshold)
                ? CombatLayoutOrientation.Portrait
                : CombatLayoutOrientation.Landscape;
        }

        internal Rect NormalizedSafeArea(Rect safeArea, Vector2Int screenSize)
        {
            if (!respectSafeArea || screenSize.x <= 0 || screenSize.y <= 0)
            {
                return new Rect(0f, 0f, 1f, 1f);
            }

            float xMin = Mathf.Clamp01(safeArea.xMin / screenSize.x);
            float yMin = Mathf.Clamp01(safeArea.yMin / screenSize.y);
            float xMax = Mathf.Clamp01(safeArea.xMax / screenSize.x);
            float yMax = Mathf.Clamp01(safeArea.yMax / screenSize.y);
            return Rect.MinMaxRect(
                Mathf.Min(xMin, xMax),
                Mathf.Min(yMin, yMax),
                Mathf.Max(xMin, xMax),
                Mathf.Max(yMin, yMax));
        }
    }

    [Serializable]
    internal sealed class CombatLayoutProfile
    {
        [SerializeField] internal Vector2 referenceResolution = new Vector2(1920f, 1080f);
        [Range(0f, 1f)] [SerializeField] internal float screenMatch = 0.5f;
        [SerializeField] internal Vector2 horizonAnchorMin = new Vector2(0f, 0.16f);
        [SerializeField] internal Vector2 horizonAnchorMax = new Vector2(1f, 0.62f);
        [SerializeField] internal Vector2 floorAnchorMin = Vector2.zero;
        [SerializeField] internal Vector2 floorAnchorMax = new Vector2(1f, 0.2f);
        [SerializeField] internal Vector2 headlineAnchorMin = new Vector2(0.35f, 0.88f);
        [SerializeField] internal Vector2 headlineAnchorMax = new Vector2(0.65f, 0.97f);
        [SerializeField] internal Vector2 actionAnchorMin = new Vector2(0.3f, 0.8f);
        [SerializeField] internal Vector2 actionAnchorMax = new Vector2(0.7f, 0.875f);
        [SerializeField] internal Vector2 outcomeAnchorMin = new Vector2(0.15f, 0.08f);
        [SerializeField] internal Vector2 outcomeAnchorMax = new Vector2(0.85f, 0.18f);
        [SerializeField] internal Vector2 cameraStageAnchorMin = new Vector2(0f, 0.12f);
        [SerializeField] internal Vector2 cameraStageAnchorMax = new Vector2(1f, 0.8f);
        [SerializeField] internal Vector2 enemyHome = new Vector2(-520f, -245f);
        [SerializeField] internal Vector2 playerHome = new Vector2(520f, -245f);
        [SerializeField] internal Vector2 statusAnchorOffset = new Vector2(0f, 365f);
        [SerializeField] internal Vector2 enemyLabelAnchor = new Vector2(0.23f, 0.06f);
        [SerializeField] internal Vector2 playerLabelAnchor = new Vector2(0.77f, 0.06f);
        [SerializeField] internal Vector2 actorLabelSize = new Vector2(260f, 40f);
        [SerializeField] internal Vector2 enemyPanelAnchorMin = new Vector2(0.025f, 0.865f);
        [SerializeField] internal Vector2 enemyPanelAnchorMax = new Vector2(0.33f, 0.965f);
        [SerializeField] internal Vector2 playerPanelAnchorMin = new Vector2(0.67f, 0.865f);
        [SerializeField] internal Vector2 playerPanelAnchorMax = new Vector2(0.975f, 0.965f);
        [SerializeField] internal Vector2 exchangeAnchorMin = new Vector2(0.3f, 0.735f);
        [SerializeField] internal Vector2 exchangeAnchorMax = new Vector2(0.7f, 0.79f);
        [SerializeField] internal Vector2 comboAnchorMin = new Vector2(0.42f, 0.68f);
        [SerializeField] internal Vector2 comboAnchorMax = new Vector2(0.58f, 0.735f);
        [SerializeField] internal Vector2 statusAnchorMin = new Vector2(0.33f, 0.18f);
        [SerializeField] internal Vector2 statusAnchorMax = new Vector2(0.67f, 0.23f);
        [SerializeField] internal Vector2 nameAnchorMin = new Vector2(0.04f, 0.62f);
        [SerializeField] internal Vector2 nameAnchorMax = new Vector2(0.96f, 0.96f);
        [SerializeField] internal Vector2 weaponAnchorMin = new Vector2(0.04f, 0.37f);
        [SerializeField] internal Vector2 weaponAnchorMax = new Vector2(0.96f, 0.64f);
        [SerializeField] internal Vector2 healthAnchorMin = new Vector2(0.04f, 0.08f);
        [SerializeField] internal Vector2 healthAnchorMax = new Vector2(0.96f, 0.34f);

        internal static CombatLayoutProfile CreateLandscape()
        {
            return new CombatLayoutProfile();
        }

        internal static CombatLayoutProfile CreatePortrait()
        {
            return new CombatLayoutProfile
            {
                referenceResolution = new Vector2(1080f, 1920f),
                horizonAnchorMin = new Vector2(0f, 0.22f),
                horizonAnchorMax = new Vector2(1f, 0.64f),
                floorAnchorMax = new Vector2(1f, 0.26f),
                headlineAnchorMin = new Vector2(0.15f, 0.79f),
                headlineAnchorMax = new Vector2(0.85f, 0.86f),
                actionAnchorMin = new Vector2(0.08f, 0.735f),
                actionAnchorMax = new Vector2(0.92f, 0.795f),
                outcomeAnchorMin = new Vector2(0.08f, 0.12f),
                outcomeAnchorMax = new Vector2(0.92f, 0.19f),
                cameraStageAnchorMin = new Vector2(0.02f, 0.24f),
                cameraStageAnchorMax = new Vector2(0.98f, 0.65f),
                enemyHome = new Vector2(-260f, -190f),
                playerHome = new Vector2(260f, -190f),
                enemyLabelAnchor = new Vector2(0.26f, 0.04f),
                playerLabelAnchor = new Vector2(0.74f, 0.04f),
                actorLabelSize = new Vector2(220f, 40f),
                enemyPanelAnchorMin = new Vector2(0.04f, 0.88f),
                enemyPanelAnchorMax = new Vector2(0.48f, 0.96f),
                playerPanelAnchorMin = new Vector2(0.52f, 0.88f),
                playerPanelAnchorMax = new Vector2(0.96f, 0.96f),
                exchangeAnchorMin = new Vector2(0.15f, 0.68f),
                exchangeAnchorMax = new Vector2(0.85f, 0.73f),
                comboAnchorMin = new Vector2(0.28f, 0.63f),
                comboAnchorMax = new Vector2(0.72f, 0.68f),
                statusAnchorMin = new Vector2(0.12f, 0.2f),
                statusAnchorMax = new Vector2(0.88f, 0.245f)
            };
        }
    }
}
