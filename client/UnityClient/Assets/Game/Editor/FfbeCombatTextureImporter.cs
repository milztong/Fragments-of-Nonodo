using UnityEditor;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Editor
{
    internal sealed class FfbeCombatTextureImporter : AssetPostprocessor
    {
        private const string CombatSpritePath = "/Resources/FFBECombat/";

        private void OnPreprocessTexture()
        {
            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.Contains(CombatSpritePath))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
        }
    }
}
