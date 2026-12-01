using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class GeneratedWeaponVariant
    {
        public GeneratedWeaponVariant(
            string visualAssetId,
            string displayName,
            string weaponClassId,
            CampaignWeaponRarity rarity,
            string buildId,
            string packageId,
            string manifestFileName)
        {
            if (!WeaponBuildIds.IsKnown(buildId))
            {
                throw new ArgumentException("Generated weapon build is unknown.", nameof(buildId));
            }

            VisualAssetId = visualAssetId;
            DisplayName = displayName;
            WeaponClassId = weaponClassId;
            Rarity = rarity;
            BuildId = buildId;
            PackageId = packageId;
            ManifestFileName = manifestFileName;
        }

        public string VisualAssetId { get; }
        public string DisplayName { get; }
        public string WeaponClassId { get; }
        public CampaignWeaponRarity Rarity { get; }
        public string BuildId { get; }
        public string PackageId { get; }
        public string ManifestFileName { get; }

        public CampaignWeaponReward CreateReward(string rewardId)
        {
            return new CampaignWeaponReward(
                rewardId,
                WeaponClassId,
                VisualAssetId,
                DisplayName,
                Rarity,
                BuildId);
        }
    }

    /// <summary>
    /// Owns validated runtime sprites and persists only stable package references. Package
    /// contents remain untrusted and are revalidated every time the registry is opened.
    /// </summary>
    internal sealed class GeneratedWeaponVariantRegistry : IDisposable
    {
        private const int CurrentFormatVersion = 2;
        private const string CatalogSlotId = "generated-weapon-variants";
        private readonly string packagesRoot;
        private readonly UnityJsonSlotStore slots;
        private readonly Dictionary<string, WeaponVisualImportResult> imports =
            new Dictionary<string, WeaponVisualImportResult>(StringComparer.Ordinal);
        private readonly Dictionary<string, GeneratedWeaponVariant> variants =
            new Dictionary<string, GeneratedWeaponVariant>(StringComparer.Ordinal);
        private readonly List<string> order = new List<string>();
        private readonly List<string> diagnostics = new List<string>();
        private bool disposed;

        private GeneratedWeaponVariantRegistry(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
            {
                throw new ArgumentException(
                    "A generated weapon root directory is required.",
                    nameof(rootDirectory));
            }

            string root = Path.GetFullPath(rootDirectory);
            packagesRoot = Path.Combine(root, "packages");
            slots = new UnityJsonSlotStore(Path.Combine(root, "catalog"));
        }

        public IReadOnlyList<GeneratedWeaponVariant> Variants =>
            new ReadOnlyCollection<GeneratedWeaponVariant>(
                order.Select(id => variants[id]).ToArray());

        public IReadOnlyList<string> Diagnostics =>
            new ReadOnlyCollection<string>(diagnostics.ToArray());

        public GeneratedWeaponVariant LatestVariant =>
            order.Count == 0 ? null : variants[order[order.Count - 1]];

        public static GeneratedWeaponVariantRegistry OpenDefault()
        {
            return Open(Path.Combine(
                UnityEngine.Application.persistentDataPath,
                "GeneratedWeapons"));
        }

        internal static GeneratedWeaponVariantRegistry Open(string rootDirectory)
        {
            var registry = new GeneratedWeaponVariantRegistry(rootDirectory);
            registry.RestoreCatalog();
            return registry;
        }

        public bool TryRegisterPackage(
            string packageId,
            string manifestFileName,
            CampaignWeaponRarity rarity,
            out GeneratedWeaponVariant variant,
            out string diagnostic)
        {
            return TryRegisterPackage(
                packageId,
                manifestFileName,
                rarity,
                WeaponBuildIds.Power,
                out variant,
                out diagnostic);
        }

        public bool TryRegisterPackage(
            string packageId,
            string manifestFileName,
            CampaignWeaponRarity rarity,
            string buildId,
            out GeneratedWeaponVariant variant,
            out string diagnostic)
        {
            ThrowIfDisposed();
            variant = null;
            diagnostic = string.Empty;
            if (!IsSafeIdentifier(packageId) || !IsSafeManifestFileName(manifestFileName))
            {
                diagnostic = "Generated weapon package reference is unsafe.";
                return false;
            }

            if (!Enum.IsDefined(typeof(CampaignWeaponRarity), rarity))
            {
                diagnostic = "Generated weapon rarity is unknown.";
                return false;
            }

            if (!WeaponBuildIds.IsKnown(buildId))
            {
                diagnostic = "Generated weapon build is unknown.";
                return false;
            }

            if (!TryImport(
                    packageId,
                    manifestFileName,
                    rarity,
                    buildId,
                    out GeneratedWeaponVariant importedVariant,
                    out WeaponVisualImportResult importedAsset,
                    out diagnostic))
            {
                return false;
            }

            CatalogRecordDto[] prospective = order
                .Where(id => !string.Equals(
                    id,
                    importedVariant.VisualAssetId,
                    StringComparison.Ordinal))
                .Select(id => ToDto(variants[id]))
                .Concat(new[] { ToDto(importedVariant) })
                .ToArray();
            try
            {
                SaveCatalog(prospective);
            }
            catch
            {
                importedAsset.Dispose();
                throw;
            }

            Install(importedVariant, importedAsset);
            variant = importedVariant;
            return true;
        }

        public bool TryStoreAndRegister(
            string packageId,
            string manifestFileName,
            string manifestJson,
            byte[] imageBytes,
            CampaignWeaponRarity rarity,
            out GeneratedWeaponVariant variant,
            out string diagnostic)
        {
            return TryStoreAndRegister(
                packageId,
                manifestFileName,
                manifestJson,
                imageBytes,
                rarity,
                WeaponBuildIds.Power,
                out variant,
                out diagnostic);
        }

        public bool TryStoreAndRegister(
            string packageId,
            string manifestFileName,
            string manifestJson,
            byte[] imageBytes,
            CampaignWeaponRarity rarity,
            string buildId,
            out GeneratedWeaponVariant variant,
            out string diagnostic)
        {
            ThrowIfDisposed();
            variant = null;
            diagnostic = string.Empty;
            if (!IsSafeIdentifier(packageId) || !IsSafeManifestFileName(manifestFileName))
            {
                diagnostic = "Generated weapon package reference is unsafe.";
                return false;
            }

            if (!WeaponBuildIds.IsKnown(buildId))
            {
                diagnostic = "Generated weapon build is unknown.";
                return false;
            }

            WeaponVisualAssetManifest manifest;
            try
            {
                manifest = JsonUtility.FromJson<WeaponVisualAssetManifest>(manifestJson);
            }
            catch (ArgumentException exception)
            {
                diagnostic = "Generated weapon manifest is invalid: " + exception.Message;
                return false;
            }

            if (manifest == null ||
                !WeaponVisualAssetImporter.IsSafeFileName(manifest.imageFileName) ||
                !WeaponClassId.TryCreate(manifest.weaponClassId, out WeaponClassId weaponClassId) ||
                !RuntimeWeaponClassCatalog.Current.TryGet(
                    weaponClassId,
                    out WeaponClassDefinition weaponClass) ||
                !weaponClass.Supports(CharacterId.Rain))
            {
                diagnostic = "Generated weapon manifest is not compatible with Rain.";
                return false;
            }

            WeaponVisualSpec fallback = WeaponVisualCatalog.ForWeaponClass(weaponClassId);
            using (WeaponVisualImportResult validation = WeaponVisualAssetImporter.Import(
                manifestJson,
                imageBytes,
                fallback))
            {
                if (validation.Status != WeaponVisualImportStatus.Imported)
                {
                    diagnostic = validation.Diagnostic;
                    return false;
                }
            }

            string packageDirectory = Path.Combine(packagesRoot, packageId);
            string stagingDirectory = Path.Combine(
                packagesRoot,
                "." + packageId + "-" + Guid.NewGuid().ToString("N") + ".pending");
            if (Directory.Exists(packageDirectory))
            {
                diagnostic = "Generated weapon package already exists.";
                return false;
            }

            try
            {
                Directory.CreateDirectory(packagesRoot);
                Directory.CreateDirectory(stagingDirectory);
                File.WriteAllText(
                    Path.Combine(stagingDirectory, manifestFileName),
                    manifestJson);
                File.WriteAllBytes(
                    Path.Combine(stagingDirectory, manifest.imageFileName),
                    imageBytes);
                Directory.Move(stagingDirectory, packageDirectory);
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                TryDeleteDirectory(stagingDirectory);
                diagnostic = "Generated weapon package could not be saved: " + exception.Message;
                return false;
            }

            try
            {
                bool registered = TryRegisterPackage(
                    packageId,
                    manifestFileName,
                    rarity,
                    buildId,
                    out variant,
                    out diagnostic);
                if (!registered)
                {
                    TryDeleteDirectory(packageDirectory);
                }

                return registered;
            }
            catch
            {
                TryDeleteDirectory(packageDirectory);
                throw;
            }
        }

        public bool TryResolve(string visualAssetId, out WeaponVisualSpec visual)
        {
            ThrowIfDisposed();
            if (!string.IsNullOrWhiteSpace(visualAssetId) &&
                imports.TryGetValue(visualAssetId, out WeaponVisualImportResult imported))
            {
                visual = imported.Visual;
                return true;
            }

            visual = null;
            return false;
        }

        public bool TryGetVariant(
            string visualAssetId,
            out GeneratedWeaponVariant variant)
        {
            ThrowIfDisposed();
            if (!string.IsNullOrWhiteSpace(visualAssetId) &&
                variants.TryGetValue(visualAssetId, out GeneratedWeaponVariant found))
            {
                variant = found;
                return true;
            }

            variant = null;
            return false;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            foreach (WeaponVisualImportResult imported in imports.Values)
            {
                imported.Dispose();
            }

            imports.Clear();
            variants.Clear();
            order.Clear();
        }

        private void RestoreCatalog()
        {
            if (!slots.HasSlot(CatalogSlotId))
            {
                return;
            }

            CatalogDto catalog;
            try
            {
                catalog = slots.Load(CatalogSlotId, DeserializeCatalog);
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is InvalidOperationException ||
                exception is NotSupportedException)
            {
                diagnostics.Add("Generated weapon catalog could not be loaded: " + exception.Message);
                return;
            }

            foreach (CatalogRecordDto record in catalog.records)
            {
                string diagnostic = "invalid catalog record";
                if (record == null ||
                    !Enum.TryParse(record.rarity, true, out CampaignWeaponRarity rarity) ||
                    !Enum.IsDefined(typeof(CampaignWeaponRarity), rarity))
                {
                    diagnostics.Add(
                        "Generated weapon package '" + record?.packageId +
                        "' was skipped: " + diagnostic);
                    continue;
                }

                string buildId = catalog.formatVersion == 1 ||
                    string.IsNullOrWhiteSpace(record.buildId)
                        ? WeaponBuildIds.Power
                        : record.buildId;
                if (!WeaponBuildIds.IsKnown(buildId))
                {
                    diagnostics.Add(
                        "Generated weapon package '" + record.packageId +
                        "' was skipped: unknown weapon build.");
                    continue;
                }

                if (!TryImport(
                    record.packageId,
                    record.manifestFileName,
                    rarity,
                    buildId,
                    out GeneratedWeaponVariant variant,
                    out WeaponVisualImportResult imported,
                    out diagnostic))
                {
                    diagnostics.Add(
                        "Generated weapon package '" + record.packageId +
                        "' was skipped: " + diagnostic);
                    continue;
                }

                if (!string.Equals(record.visualAssetId, variant.VisualAssetId, StringComparison.Ordinal) ||
                    !string.Equals(record.weaponClassId, variant.WeaponClassId, StringComparison.Ordinal) ||
                    !string.Equals(record.displayName, variant.DisplayName, StringComparison.Ordinal))
                {
                    imported.Dispose();
                    diagnostics.Add(
                        "Generated weapon package '" + record.packageId +
                        "' no longer matches its catalog record.");
                    continue;
                }

                Install(variant, imported);
            }
        }

        private bool TryImport(
            string packageId,
            string manifestFileName,
            CampaignWeaponRarity rarity,
            string buildId,
            out GeneratedWeaponVariant variant,
            out WeaponVisualImportResult imported,
            out string diagnostic)
        {
            variant = null;
            imported = null;
            diagnostic = string.Empty;
            if (!IsSafeIdentifier(packageId) || !IsSafeManifestFileName(manifestFileName))
            {
                diagnostic = "Package or manifest name is unsafe.";
                return false;
            }

            string packageDirectory = Path.Combine(packagesRoot, packageId);
            string manifestPath = Path.Combine(packageDirectory, manifestFileName);
            WeaponVisualAssetManifest manifest;
            try
            {
                if (!File.Exists(manifestPath))
                {
                    diagnostic = "Manifest does not exist.";
                    return false;
                }

                manifest = JsonUtility.FromJson<WeaponVisualAssetManifest>(
                    File.ReadAllText(manifestPath));
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                diagnostic = exception.Message;
                return false;
            }

            if (manifest == null ||
                !WeaponClassId.TryCreate(manifest.weaponClassId, out WeaponClassId weaponClassId) ||
                !RuntimeWeaponClassCatalog.Current.TryGet(
                    weaponClassId,
                    out WeaponClassDefinition weaponClass) ||
                !weaponClass.Supports(CharacterId.Rain))
            {
                diagnostic = "Manifest weapon class is unavailable to Rain.";
                return false;
            }

            imported = WeaponVisualFileLoader.Load(
                packageDirectory,
                manifestFileName,
                WeaponVisualCatalog.ForWeaponClass(weaponClassId));
            if (imported.Status != WeaponVisualImportStatus.Imported)
            {
                diagnostic = imported.Diagnostic;
                imported.Dispose();
                imported = null;
                return false;
            }

            variant = new GeneratedWeaponVariant(
                imported.Visual.Id,
                imported.Visual.DisplayName,
                imported.Visual.WeaponClassId.Value,
                rarity,
                buildId,
                packageId,
                manifestFileName);
            return true;
        }

        private void Install(
            GeneratedWeaponVariant variant,
            WeaponVisualImportResult imported)
        {
            if (imports.TryGetValue(
                variant.VisualAssetId,
                out WeaponVisualImportResult existing))
            {
                existing.Dispose();
                order.Remove(variant.VisualAssetId);
            }

            imports[variant.VisualAssetId] = imported;
            variants[variant.VisualAssetId] = variant;
            order.Add(variant.VisualAssetId);
        }

        private void SaveCatalog(CatalogRecordDto[] records)
        {
            slots.Save(CatalogSlotId, JsonUtility.ToJson(new CatalogDto
            {
                formatVersion = CurrentFormatVersion,
                records = records
            }, true));
        }

        private static CatalogDto DeserializeCatalog(string json)
        {
            CatalogDto catalog = JsonUtility.FromJson<CatalogDto>(json);
            if (catalog == null ||
                (catalog.formatVersion != 1 &&
                    catalog.formatVersion != CurrentFormatVersion) ||
                catalog.records == null)
            {
                throw new InvalidOperationException(
                    "Generated weapon catalog has an unsupported format.");
            }

            return catalog;
        }

        private static CatalogRecordDto ToDto(GeneratedWeaponVariant variant)
        {
            return new CatalogRecordDto
            {
                visualAssetId = variant.VisualAssetId,
                displayName = variant.DisplayName,
                weaponClassId = variant.WeaponClassId,
                rarity = variant.Rarity.ToString(),
                buildId = variant.BuildId,
                packageId = variant.PackageId,
                manifestFileName = variant.ManifestFileName
            };
        }

        private static bool IsSafeIdentifier(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 64)
            {
                return false;
            }

            return value.All(character =>
                char.IsLetterOrDigit(character) || character == '-' || character == '_');
        }

        private static bool IsSafeManifestFileName(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                value.Length <= 128 &&
                value.IndexOfAny(new[] { '/', '\\', ':' }) < 0 &&
                value.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
        }

        private static void TryDeleteDirectory(string directory)
        {
            try
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException)
            {
                Debug.LogWarning(
                    "Generated weapon staging directory could not be cleaned: " +
                    exception.Message);
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(GeneratedWeaponVariantRegistry));
            }
        }

        [Serializable]
        private sealed class CatalogDto
        {
            public int formatVersion;
            public CatalogRecordDto[] records;
        }

        [Serializable]
        private sealed class CatalogRecordDto
        {
            public string visualAssetId;
            public string displayName;
            public string weaponClassId;
            public string rarity;
            public string buildId;
            public string packageId;
            public string manifestFileName;
        }
    }
}
