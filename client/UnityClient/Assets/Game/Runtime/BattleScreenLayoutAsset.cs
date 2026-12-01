using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    [CreateAssetMenu(
        fileName = "BattleScreenLayout",
        menuName = "Stick Card Roguelike/UI/Battle Screen Layout")]
    public sealed class BattleScreenLayoutAsset : ScriptableObject
    {
        [Header("Smallest supported landscape reference")]
        [SerializeField] internal Vector2 referenceResolution = new Vector2(1280f, 720f);
        [Range(0f, 1f)] [SerializeField] internal float screenMatch = 0.5f;
        [Min(0)] [SerializeField] internal int safeHorizontalPadding = 16;
        [Min(0)] [SerializeField] internal int safeVerticalPadding = 12;
        [Min(0f)] [SerializeField] internal float rootSpacing = 6f;

        [Header("Planning focus")]
        [Min(1f)] [SerializeField] internal float planningOpponentHeight = 56f;
        [Min(1f)] [SerializeField] internal float planningPlayerHeight = 260f;
        [Min(1f)] [SerializeField] internal float planningTrayHeight = 294f;
        [Min(1f)] [SerializeField] internal float footerHeight = 68f;
        [Min(1f)] [SerializeField] internal float slotRowHeight = 80f;

        [Header("Resolution")]
        [Min(1f)] [SerializeField] internal float resolutionOpponentHeight = 230f;
        [Min(1f)] [SerializeField] internal float fighterWidth = 210f;
        [Min(1f)] [SerializeField] internal float comparisonMinWidth = 520f;

        [Header("Action tray")]
        [Min(1f)] [SerializeField] internal float attackAreaMinWidth = 660f;
        [Min(1f)] [SerializeField] internal float defenseAreaMinWidth = 360f;
        [Min(1f)] [SerializeField] internal float choiceWidth = 160f;
        [Min(1f)] [SerializeField] internal float choiceHeight = 106f;
    }

    internal static class BattleScreenLayoutCatalog
    {
        internal const string ResourcePath = "UI/DefaultBattleScreenLayout";
        private static BattleScreenLayoutAsset fallback;

        internal static BattleScreenLayoutAsset LoadDefault()
        {
            BattleScreenLayoutAsset asset =
                Resources.Load<BattleScreenLayoutAsset>(ResourcePath);
            if (asset != null)
            {
                return asset;
            }

            if (fallback == null)
            {
                fallback = ScriptableObject.CreateInstance<BattleScreenLayoutAsset>();
                fallback.name = "Fallback Battle Screen Layout";
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }

            return fallback;
        }
    }

    internal enum BattleScreenPresentationMode
    {
        Planning,
        Resolution
    }
}
