using System;
using System.IO;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class WeaponVisualAssetImporterTests
    {
        private const string ValidManifest = @"{
  ""formatVersion"": 2,
  ""visualAssetId"": ""generated.sunblade"",
  ""displayName"": ""Sunblade"",
  ""weaponClassId"": ""weapon.one-handed-sword"",
  ""imageFileName"": ""sunblade.png"",
  ""displayWidth"": 28,
  ""displayHeight"": 176,
  ""gripX"": 0.5,
  ""gripY"": 0.05,
  ""primaryColor"": ""#F5F2DC"",
  ""accentColor"": ""#F2B84B"",
  ""trailColor"": ""#FFD76AFF""
}";

        [Test]
        public void Import_ValidTransparentPortrait_CreatesOwnedVisualAsset()
        {
            WeaponVisualSpec fallback = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.OneHandedSword);
            byte[] png = CreateWeaponPng(64, 128, true);
            Sprite importedSprite;
            Texture2D importedTexture;

            using (WeaponVisualImportResult result = WeaponVisualAssetImporter.Import(
                ValidManifest,
                png,
                fallback))
            {
                Assert.That(result.Status, Is.EqualTo(WeaponVisualImportStatus.Imported));
                Assert.That(result.UsedFallback, Is.False);
                Assert.That(result.Visual.Id, Is.EqualTo("generated.sunblade"));
                Assert.That(
                    result.Visual.WeaponClassId,
                    Is.EqualTo(WeaponClassIds.OneHandedSword));
                Assert.That(result.Visual.UsesGeneratedSprite, Is.True);
                Assert.That(result.Visual.Sprite.pivot.x, Is.EqualTo(32f).Within(0.01f));
                importedSprite = result.Visual.Sprite;
                importedTexture = result.Visual.Sprite.texture;
            }

            Assert.That(importedSprite == null, Is.True);
            Assert.That(importedTexture == null, Is.True);
        }

        [Test]
        public void Import_OpaqueImage_UsesFallback()
        {
            WeaponVisualSpec fallback = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.OneHandedSword);

            using (WeaponVisualImportResult result = WeaponVisualAssetImporter.Import(
                ValidManifest,
                CreateWeaponPng(64, 128, false),
                fallback))
            {
                Assert.That(result.Status, Is.EqualTo(WeaponVisualImportStatus.InvalidImage));
                Assert.That(result.Visual, Is.SameAs(fallback));
                Assert.That(result.UsedFallback, Is.True);
            }
        }

        [Test]
        public void Import_LandscapeImage_UsesFallbackBeforeDecoding()
        {
            WeaponVisualSpec fallback = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.OneHandedSword);

            using (WeaponVisualImportResult result = WeaponVisualAssetImporter.Import(
                ValidManifest,
                CreateWeaponPng(128, 64, true),
                fallback))
            {
                Assert.That(result.Status, Is.EqualTo(WeaponVisualImportStatus.InvalidImage));
                Assert.That(result.Visual, Is.SameAs(fallback));
            }
        }

        [Test]
        public void Import_UnsafeImageName_RejectsManifest()
        {
            string unsafeManifest = ValidManifest.Replace(
                "sunblade.png",
                "../sunblade.png");

            using (WeaponVisualImportResult result = WeaponVisualAssetImporter.Import(
                unsafeManifest,
                CreateWeaponPng(64, 128, true),
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.OneHandedSword)))
            {
                Assert.That(result.Status, Is.EqualTo(WeaponVisualImportStatus.InvalidManifest));
                Assert.That(result.UsedFallback, Is.True);
            }
        }

        [Test]
        public void Import_UnknownButWellFormedWeaponClass_RejectsManifest()
        {
            string futureClassManifest = ValidManifest.Replace(
                "weapon.one-handed-sword",
                "weapon.future-axe");

            using (WeaponVisualImportResult result = WeaponVisualAssetImporter.Import(
                futureClassManifest,
                CreateWeaponPng(64, 128, true),
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.OneHandedSword)))
            {
                Assert.That(result.Status, Is.EqualTo(WeaponVisualImportStatus.InvalidManifest));
                Assert.That(result.Diagnostic, Does.Contain("not installed"));
            }
        }

        [Test]
        public void FileLoader_MissingFiles_ReturnsExplicitFallbackStates()
        {
            string directory = CreateTemporaryDirectory();
            WeaponVisualSpec fallback = WeaponVisualCatalog.ForWeaponClass(
                WeaponClassIds.OneHandedSword);

            try
            {
                using (WeaponVisualImportResult missingManifest = WeaponVisualFileLoader.Load(
                    directory,
                    "weapon.json",
                    fallback))
                {
                    Assert.That(
                        missingManifest.Status,
                        Is.EqualTo(WeaponVisualImportStatus.MissingManifest));
                }

                File.WriteAllText(Path.Combine(directory, "weapon.json"), ValidManifest);
                using (WeaponVisualImportResult missingImage = WeaponVisualFileLoader.Load(
                    directory,
                    "weapon.json",
                    fallback))
                {
                    Assert.That(
                        missingImage.Status,
                        Is.EqualTo(WeaponVisualImportStatus.MissingImage));
                    Assert.That(missingImage.Visual, Is.SameAs(fallback));
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void FileLoader_ValidPackage_LoadsGeneratedSprite()
        {
            string directory = CreateTemporaryDirectory();

            try
            {
                File.WriteAllText(Path.Combine(directory, "weapon.json"), ValidManifest);
                File.WriteAllBytes(
                    Path.Combine(directory, "sunblade.png"),
                    CreateWeaponPng(64, 128, true));

                using (WeaponVisualImportResult result = WeaponVisualFileLoader.Load(
                    directory,
                    "weapon.json",
                    WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.OneHandedSword)))
                {
                    Assert.That(result.Status, Is.EqualTo(WeaponVisualImportStatus.Imported));
                    Assert.That(result.Visual.UsesGeneratedSprite, Is.True);
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void FileLoader_RejectsPathsOutsideThePackage()
        {
            using (WeaponVisualImportResult result = WeaponVisualFileLoader.Load(
                Path.GetTempPath(),
                "../weapon.json",
                WeaponVisualCatalog.ForWeaponClass(WeaponClassIds.OneHandedSword)))
            {
                Assert.That(result.Status, Is.EqualTo(WeaponVisualImportStatus.UnsafePath));
            }
        }

        [Test]
        public void GeneratedVariantRegistry_PersistsAndReloadsValidatedRewardVisual()
        {
            string root = CreateTemporaryDirectory();
            string packageDirectory = Path.Combine(root, "packages", "sunblade-001");
            Directory.CreateDirectory(packageDirectory);
            File.WriteAllText(Path.Combine(packageDirectory, "weapon.json"), ValidManifest);
            File.WriteAllBytes(
                Path.Combine(packageDirectory, "sunblade.png"),
                CreateWeaponPng(64, 128, true));

            try
            {
                using (GeneratedWeaponVariantRegistry registry =
                    GeneratedWeaponVariantRegistry.Open(root))
                {
                    bool registered = registry.TryRegisterPackage(
                        "sunblade-001",
                        "weapon.json",
                        CampaignWeaponRarity.Epic,
                        WeaponBuildIds.Poison,
                        out GeneratedWeaponVariant variant,
                        out string diagnostic);

                    Assert.That(registered, Is.True, diagnostic);
                    Assert.That(variant.VisualAssetId, Is.EqualTo("generated.sunblade"));
                    Assert.That(variant.Rarity, Is.EqualTo(CampaignWeaponRarity.Epic));
                    Assert.That(variant.BuildId, Is.EqualTo(WeaponBuildIds.Poison));
                    Assert.That(
                        variant.CreateReward(PrototypeCampaignIds.WeaponRewardSlot).Id,
                        Is.EqualTo(PrototypeCampaignIds.WeaponRewardSlot));
                    Assert.That(
                        variant.CreateReward(PrototypeCampaignIds.WeaponRewardSlot).BuildId,
                        Is.EqualTo(WeaponBuildIds.Poison));
                    Assert.That(
                        registry.TryResolve("generated.sunblade", out WeaponVisualSpec visual),
                        Is.True);
                    Assert.That(visual.UsesGeneratedSprite, Is.True);
                }

                using (GeneratedWeaponVariantRegistry restored =
                    GeneratedWeaponVariantRegistry.Open(root))
                {
                    Assert.That(restored.Diagnostics, Is.Empty);
                    Assert.That(restored.Variants, Has.Count.EqualTo(1));
                    Assert.That(
                        restored.LatestVariant.VisualAssetId,
                        Is.EqualTo("generated.sunblade"));
                    Assert.That(
                        restored.LatestVariant.BuildId,
                        Is.EqualTo(WeaponBuildIds.Poison));
                    Assert.That(
                        restored.TryResolve("generated.sunblade", out WeaponVisualSpec visual),
                        Is.True);
                    Assert.That(visual.UsesGeneratedSprite, Is.True);
                }
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void GeneratedVariantRegistry_RejectsInvalidPackageWithoutPersistingIt()
        {
            string root = CreateTemporaryDirectory();
            string packageDirectory = Path.Combine(root, "packages", "opaque-001");
            Directory.CreateDirectory(packageDirectory);
            File.WriteAllText(Path.Combine(packageDirectory, "weapon.json"), ValidManifest);
            File.WriteAllBytes(
                Path.Combine(packageDirectory, "sunblade.png"),
                CreateWeaponPng(64, 128, false));

            try
            {
                using (GeneratedWeaponVariantRegistry registry =
                    GeneratedWeaponVariantRegistry.Open(root))
                {
                    bool registered = registry.TryRegisterPackage(
                        "opaque-001",
                        "weapon.json",
                        CampaignWeaponRarity.Legendary,
                        out _,
                        out string diagnostic);

                    Assert.That(registered, Is.False);
                    Assert.That(diagnostic, Does.Contain("transparent"));
                    Assert.That(registry.Variants, Is.Empty);
                }

                using (GeneratedWeaponVariantRegistry restored =
                    GeneratedWeaponVariantRegistry.Open(root))
                {
                    Assert.That(restored.Variants, Is.Empty);
                }
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void GeneratedVariantRegistry_StoresValidatedDraftOnlyWhenRegistered()
        {
            string root = CreateTemporaryDirectory();

            try
            {
                using (GeneratedWeaponVariantRegistry registry =
                    GeneratedWeaponVariantRegistry.Open(root))
                {
                    bool registered = registry.TryStoreAndRegister(
                        "forge-test-001",
                        "weapon.json",
                        ValidManifest,
                        CreateWeaponPng(64, 128, true),
                        CampaignWeaponRarity.Rare,
                        WeaponBuildIds.LifeDrain,
                        out GeneratedWeaponVariant variant,
                        out string diagnostic);

                    Assert.That(registered, Is.True, diagnostic);
                    Assert.That(variant.VisualAssetId, Is.EqualTo("generated.sunblade"));
                    Assert.That(variant.BuildId, Is.EqualTo(WeaponBuildIds.LifeDrain));
                    Assert.That(
                        File.Exists(Path.Combine(
                            root,
                            "packages",
                            "forge-test-001",
                            "sunblade.png")),
                        Is.True);
                }

                using (GeneratedWeaponVariantRegistry restored =
                    GeneratedWeaponVariantRegistry.Open(root))
                {
                    Assert.That(restored.Variants, Has.Count.EqualTo(1));
                    Assert.That(restored.LatestVariant.Rarity, Is.EqualTo(CampaignWeaponRarity.Rare));
                    Assert.That(restored.LatestVariant.BuildId, Is.EqualTo(WeaponBuildIds.LifeDrain));
                }
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }


        [Test]
        public void GeneratedVariantRegistry_MigratesVersionOneCatalogToPowerBuild()
        {
            string root = CreateTemporaryDirectory();
            string packageDirectory = Path.Combine(root, "packages", "legacy-001");
            Directory.CreateDirectory(packageDirectory);
            File.WriteAllText(Path.Combine(packageDirectory, "weapon.json"), ValidManifest);
            File.WriteAllBytes(
                Path.Combine(packageDirectory, "sunblade.png"),
                CreateWeaponPng(64, 128, true));

            try
            {
                using (GeneratedWeaponVariantRegistry registry =
                    GeneratedWeaponVariantRegistry.Open(root))
                {
                    Assert.That(registry.TryRegisterPackage(
                        "legacy-001",
                        "weapon.json",
                        CampaignWeaponRarity.Rare,
                        WeaponBuildIds.Bleed,
                        out _,
                        out string diagnostic), Is.True, diagnostic);
                }

                string catalogPath = Path.Combine(
                    root,
                    "catalog",
                    "generated-weapon-variants.json");
                string legacyJson = File.ReadAllText(catalogPath)
                    .Replace("\"formatVersion\": 2", "\"formatVersion\": 1")
                    .Replace("\"buildId\": \"bleed\",", string.Empty);
                File.WriteAllText(catalogPath, legacyJson);

                using (GeneratedWeaponVariantRegistry restored =
                    GeneratedWeaponVariantRegistry.Open(root))
                {
                    Assert.That(restored.Diagnostics, Is.Empty);
                    Assert.That(restored.LatestVariant.BuildId, Is.EqualTo(WeaponBuildIds.Power));
                }
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        private static string CreateTemporaryDirectory()
        {
            string path = Path.Combine(
                Path.GetTempPath(),
                "stick-card-weapon-import-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static byte[] CreateWeaponPng(int width, int height, bool transparentBackground)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            Color32 background = transparentBackground
                ? new Color32(0, 0, 0, 0)
                : new Color32(24, 24, 24, 255);

            for (int index = 0; index < pixels.Length; index++)
            {
                pixels[index] = background;
            }

            for (int y = height / 8; y < height * 7 / 8; y++)
            {
                for (int x = width / 3; x < width * 2 / 3; x++)
                {
                    pixels[(y * width) + x] = new Color32(240, 210, 96, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            return png;
        }
    }
}
