using System;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class WeaponForgeController : MonoBehaviour
    {
        private GeneratedWeaponVariantRegistry registry;
        private Action<string> closed;
        private WeaponForgeScreenView view;
        private LocalWeaponForgeClient client;
        private WeaponForgeDraft draft;
        private WeaponVisualImportResult previewImport;
        private Coroutine generationCoroutine;
        private int classIndex;
        private int styleIndex;
        private int buildIndex;
        private int generationVersion;
        private bool configured;
        private bool busy;

        public void Configure(
            GeneratedWeaponVariantRegistry weaponRegistry,
            Action<string> onClosed)
        {
            if (configured)
            {
                throw new InvalidOperationException("The weapon forge is already configured.");
            }

            registry = weaponRegistry ?? throw new ArgumentNullException(nameof(weaponRegistry));
            closed = onClosed ?? throw new ArgumentNullException(nameof(onClosed));
            client = new LocalWeaponForgeClient();
            view = gameObject.AddComponent<WeaponForgeScreenView>();
            view.ClassPressed += SelectNextClass;
            view.StylePressed += SelectNextStyle;
            view.BuildPressed += SelectNextBuild;
            view.GeneratePressed += Generate;
            view.ConfirmPressed += Confirm;
            view.ClosePressed += Close;
            configured = true;
        }

        public void Show()
        {
            EnsureConfigured();
            UpdateSelection();
            if (draft == null)
            {
                view.ClearPreview(
                    "Wähle Klasse und Stil. Die Erzeugung läuft nur auf deinem lokalen KI-Dienst.");
            }

            view.SetVisible(true);
        }

        public void Hide()
        {
            CancelGeneration();
            if (view != null)
            {
                view.SetVisible(false);
            }
        }

        private void SelectNextClass()
        {
            if (busy)
            {
                return;
            }

            classIndex = (classIndex + 1) % WeaponForgeCatalog.WeaponClasses.Length;
            DiscardDraft();
            UpdateSelection();
            view.ClearPreview("Klasse geändert. Erzeuge eine neue Vorschau.");
        }

        private void SelectNextStyle()
        {
            if (busy)
            {
                return;
            }

            styleIndex = (styleIndex + 1) % WeaponForgeCatalog.Styles.Length;
            DiscardDraft();
            UpdateSelection();
            view.ClearPreview("Stil geändert. Erzeuge eine neue Vorschau.");
        }

        private void SelectNextBuild()
        {
            if (busy)
            {
                return;
            }

            buildIndex = (buildIndex + 1) % WeaponForgeCatalog.Builds.Length;
            DiscardDraft();
            UpdateSelection();
            view.ClearPreview("Build geändert. Erzeuge eine neue Vorschau.");
        }

        private void Generate()
        {
            if (busy)
            {
                return;
            }

            DiscardDraft();
            busy = true;
            int requestVersion = ++generationVersion;
            view.BeginGenerationProgress();
            generationCoroutine = StartCoroutine(client.Generate(
                WeaponForgeCatalog.WeaponClasses[classIndex],
                WeaponForgeCatalog.Styles[styleIndex],
                result => GenerationCompleted(requestVersion, result)));
        }

        private void GenerationCompleted(int requestVersion, WeaponForgeGenerationResult result)
        {
            if (requestVersion != generationVersion)
            {
                return;
            }

            generationCoroutine = null;
            busy = false;
            view.EndGenerationProgress();
            if (!result.Success)
            {
                view.ClearPreview(
                    result.Diagnostic +
                    " Starte den Worker und versuche es erneut.");
                return;
            }

            WeaponClassId weaponClassId = WeaponForgeCatalog.WeaponClasses[classIndex];
            WeaponForgeStyle style = WeaponForgeCatalog.Styles[styleIndex];
            WeaponForgeBuild build = WeaponForgeCatalog.Builds[buildIndex];
            draft = WeaponForgeDraft.Create(weaponClassId, style, build, result);
            previewImport = WeaponVisualAssetImporter.Import(
                draft.ManifestJson,
                draft.PngBytes,
                WeaponVisualCatalog.ForWeaponClass(weaponClassId));
            if (previewImport.Status != WeaponVisualImportStatus.Imported)
            {
                string diagnostic = previewImport.Diagnostic;
                DiscardDraft();
                view.ClearPreview("Die Vorschau wurde abgelehnt: " + diagnostic);
                return;
            }

            view.ShowPreview(
                previewImport.Visual.Sprite,
                "LOKAL · " + draft.Provider.ToUpperInvariant() + " · " + draft.Model +
                    " · " + build.DisplayName + " · KANDIDAT " + result.AttemptCount,
                "Gefällt sie dir? Erst „Übernehmen“ speichert sie dauerhaft.");
        }

        private void Confirm()
        {
            if (busy || draft == null)
            {
                return;
            }

            busy = true;
            view.SetBusy(true);
            try
            {
                if (!registry.TryStoreAndRegister(
                    draft.PackageId,
                    WeaponForgeDraft.ManifestFileName,
                    draft.ManifestJson,
                    draft.PngBytes,
                    CampaignWeaponRarity.Rare,
                    draft.BuildId,
                    out GeneratedWeaponVariant variant,
                    out string diagnostic))
                {
                    view.ShowStatus("Die Waffe konnte nicht gespeichert werden: " + diagnostic);
                    return;
                }

                string message = variant.DisplayName +
                    " wurde mit dem Build " + BuildDisplayName(variant.BuildId) +
                    " registriert und kann im nächsten neuen Run erscheinen.";
                DiscardDraft();
                view.SetVisible(false);
                closed(message);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                view.ShowStatus("Die Waffe konnte nicht gespeichert werden.");
            }
            finally
            {
                busy = false;
                if (view != null)
                {
                    view.SetBusy(false);
                }
            }
        }

        private void Close()
        {
            if (busy && generationCoroutine == null)
            {
                return;
            }

            CancelGeneration();
            DiscardDraft();
            view.SetVisible(false);
            closed(null);
        }

        private void UpdateSelection()
        {
            WeaponClassDefinition weaponClass = RuntimeWeaponClassCatalog.Current.GetRequired(
                WeaponForgeCatalog.WeaponClasses[classIndex]);
            view.SetSelection(
                GermanWeaponClassName(weaponClass.Id),
                WeaponForgeCatalog.Styles[styleIndex].DisplayName,
                WeaponForgeCatalog.Builds[buildIndex].DisplayName,
                WeaponForgeCatalog.Builds[buildIndex].Description);
        }

        private void DiscardDraft()
        {
            previewImport?.Dispose();
            previewImport = null;
            draft = null;
        }

        private void CancelGeneration()
        {
            if (generationCoroutine == null)
            {
                return;
            }

            generationVersion++;
            StopCoroutine(generationCoroutine);
            generationCoroutine = null;
            busy = false;
            view.EndGenerationProgress();
        }

        private void OnDestroy()
        {
            generationVersion++;
            StopAllCoroutines();
            generationCoroutine = null;
            busy = false;
            DiscardDraft();
            if (view != null)
            {
                view.ClassPressed -= SelectNextClass;
                view.StylePressed -= SelectNextStyle;
                view.BuildPressed -= SelectNextBuild;
                view.GeneratePressed -= Generate;
                view.ConfirmPressed -= Confirm;
                view.ClosePressed -= Close;
            }
        }

        private void EnsureConfigured()
        {
            if (!configured)
            {
                throw new InvalidOperationException("The weapon forge is not configured.");
            }
        }

        private static string GermanWeaponClassName(WeaponClassId id)
        {
            return id == WeaponClassIds.Greatsword ? "GROSSSCHWERT" : "EINHANDSCHWERT";
        }

        private static string BuildDisplayName(string buildId)
        {
            foreach (WeaponForgeBuild build in WeaponForgeCatalog.Builds)
            {
                if (string.Equals(build.Id, buildId, StringComparison.Ordinal))
                {
                    return build.DisplayName;
                }
            }

            throw new InvalidOperationException("Weapon build is not available in the forge.");
        }
    }
}
