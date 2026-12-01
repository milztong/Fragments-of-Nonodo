using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal static class BattlePrototypeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreatePrototype()
        {
            if (Object.FindFirstObjectByType<CampaignPrototypeController>() != null ||
                Object.FindFirstObjectByType<BattlePrototypeController>() != null)
            {
                return;
            }

            var gameObject = new GameObject("Campaign Prototype");
            Object.DontDestroyOnLoad(gameObject);
            gameObject.AddComponent<CampaignPrototypeController>();
        }
    }
}
