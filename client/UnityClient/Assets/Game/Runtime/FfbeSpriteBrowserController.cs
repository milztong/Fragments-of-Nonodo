using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Development-only catalogue and preview for external sprite references. The large source
    /// archive stays outside Unity; a selected animation is decoded into the local cache on demand.
    /// </summary>
    internal sealed class FfbeSpriteBrowserController : MonoBehaviour
    {
        private const int PageSize = 4;
        private static readonly float[] Speeds = { 0.5f, 1f, 1.5f, 2f };

        private readonly List<FfbeSpriteUnitGroup> allGroups = new List<FfbeSpriteUnitGroup>();
        private readonly List<FfbeSpriteUnitGroup> filteredGroups = new List<FfbeSpriteUnitGroup>();
        private readonly List<FfbeCharacterAnimationOption> selectedAnimations = new List<FfbeCharacterAnimationOption>();
        private FfbeSpriteBrowserView view;
        private SpriteSequencePlayer player;
        private FfbeSpriteCatalog catalog;
        private FfbeSpriteUnit selectedUnit;
        private FfbeSpriteUnitGroup selectedGroup;
        private Coroutine loading;
        private int page;
        private int speedIndex = 1;

        private void Awake()
        {
            view = gameObject.AddComponent<FfbeSpriteBrowserView>();
            player = gameObject.AddComponent<SpriteSequencePlayer>();
            player.Bind(view.PreviewImage);
            view.ClosePressed += Close;
            view.SearchChanged += ApplySearch;
            view.UnitPressed += SelectUnit;
            view.AnimationChanged += SelectAnimation;
            view.PageChanged += ChangePage;
            view.PlaybackPressed += player.TogglePlayback;
            view.SpeedPressed += CycleSpeed;
            player.SetSpeed(Speeds[speedIndex]);
            view.SetSpeed(Speeds[speedIndex]);
        }

        private void OnDestroy()
        {
            if (view == null)
            {
                return;
            }

            view.ClosePressed -= Close;
            view.SearchChanged -= ApplySearch;
            view.UnitPressed -= SelectUnit;
            view.AnimationChanged -= SelectAnimation;
            view.PageChanged -= ChangePage;
            view.PlaybackPressed -= player.TogglePlayback;
            view.SpeedPressed -= CycleSpeed;
        }

        public void Open()
        {
            view.Show();
            if (catalog != null)
            {
                return;
            }

            string path = Path.Combine(UnityEngine.Application.streamingAssetsPath, "FFBEPreview", "catalog.json");
            if (!File.Exists(path))
            {
                view.SetStatus("Der Sprite-Katalog fehlt. Bitte den Katalog neu erzeugen.");
                return;
            }

            catalog = JsonUtility.FromJson<FfbeSpriteCatalog>(File.ReadAllText(path));
            allGroups.Clear();
            allGroups.AddRange(FfbeCharacterFamilyResolver.Group(catalog.units));
            ApplySearch(string.Empty);
        }

        public void Close()
        {
            if (loading != null)
            {
                StopCoroutine(loading);
                loading = null;
            }

            view.Hide();
        }

        private void ApplySearch(string query)
        {
            if (catalog?.units == null)
            {
                return;
            }

            string normalized = (query ?? string.Empty).Trim();
            filteredGroups.Clear();
            filteredGroups.AddRange(allGroups.Where(group =>
                string.IsNullOrEmpty(normalized) ||
                group.Name.IndexOf(normalized, StringComparison.OrdinalIgnoreCase) >= 0 ||
                group.Variants.Any(unit =>
                    unit.name.IndexOf(normalized, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    unit.id.IndexOf(normalized, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    unit.series.IndexOf(normalized, StringComparison.OrdinalIgnoreCase) >= 0)));
            page = 0;
            RenderPage();
        }

        private void ChangePage(int offset)
        {
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(filteredGroups.Count / (float)PageSize));
            page = Mathf.Clamp(page + offset, 0, pageCount - 1);
            RenderPage();
        }

        private void RenderPage()
        {
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(filteredGroups.Count / (float)PageSize));
            page = Mathf.Clamp(page, 0, pageCount - 1);
            view.RenderUnits(filteredGroups, page * PageSize, PageSize, page, pageCount);
        }

        private void SelectUnit(int filteredIndex)
        {
            if (filteredIndex < 0 || filteredIndex >= filteredGroups.Count)
            {
                return;
            }

            selectedGroup = filteredGroups[filteredIndex];
            selectedAnimations.Clear();
            for (int variantIndex = 0; variantIndex < selectedGroup.Variants.Count; variantIndex++)
            {
                FfbeSpriteUnit unit = selectedGroup.Variants[variantIndex];
                foreach (FfbeSpriteAnimation animation in unit.animations)
                {
                    string label = selectedGroup.Variants.Count == 1
                        ? AnimationLabel(animation.key)
                        : $"{AnimationLabel(animation.key)}  ·  {unit.name}  ·  Variante {variantIndex + 1}  ·  ID {unit.id}";
                    selectedAnimations.Add(new FfbeCharacterAnimationOption(
                        unit,
                        animation,
                        variantIndex,
                        label));
                }
            }

            selectedAnimations.Sort((left, right) =>
            {
                int animationOrder = string.Compare(
                    left.Animation.key,
                    right.Animation.key,
                    StringComparison.OrdinalIgnoreCase);
                return animationOrder != 0
                    ? animationOrder
                    : left.VariantIndex.CompareTo(right.VariantIndex);
            });
            selectedUnit = selectedGroup.Variants[0];
            string series = string.Join(", ", selectedGroup.Variants
                .Select(unit => unit.series)
                .Distinct(StringComparer.OrdinalIgnoreCase));
            int formCount = selectedGroup.Variants
                .Select(unit => unit.name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
            string detail = selectedGroup.Variants.Count > 1
                ? $"{formCount} Formen  ·  {selectedGroup.Variants.Count} Sprite-Varianten  ·  {series}  ·  {selectedAnimations.Count} Animationen"
                : $"{series}  ·  ID {selectedUnit.id}  ·  {selectedAnimations.Count} Animationen";
            view.RenderUnit(
                selectedGroup.DisplayName,
                detail,
                selectedAnimations.Select(option => option.DisplayName).ToArray());
            SelectAnimation(0);
        }

        private void SelectAnimation(int animationIndex)
        {
            if (animationIndex < 0 || animationIndex >= selectedAnimations.Count)
            {
                return;
            }

            FfbeCharacterAnimationOption option = selectedAnimations[animationIndex];
            selectedUnit = option.Unit;

            if (loading != null)
            {
                StopCoroutine(loading);
            }

            loading = StartCoroutine(PrepareAndPlay(selectedUnit, option.Animation));
        }

        private IEnumerator PrepareAndPlay(FfbeSpriteUnit unit, FfbeSpriteAnimation animation)
        {
            view.SetStatus("Animation wird beim ersten Öffnen vorbereitet …");
            string cache = Path.Combine(UnityEngine.Application.persistentDataPath, "FFBEPreviewCache", unit.id, animation.key);
            string manifestPath = Path.Combine(cache, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                string repository = RepositoryRoot();
                string archive = Path.Combine(repository, "ffbe_asset_dump-main.zip");
                string script = Path.Combine(repository, "scripts", "ffbe_preview", "extract_animation.py");
                string packages = Path.Combine(repository, ".tools", "ffbe-preview");
                if (!File.Exists(archive))
                {
                    view.SetStatus("Das FFBE-Archiv wurde im Projektordner nicht gefunden.");
                    loading = null;
                    yield break;
                }

                Directory.CreateDirectory(cache);
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "python",
                        Arguments = string.Join(" ", Quote(script), Quote(archive), Quote(animation.entry), Quote(cache)),
                        WorkingDirectory = repository,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true
                    }
                };
                process.StartInfo.EnvironmentVariables["PYTHONPATH"] = packages;

                try
                {
                    process.Start();
                }
                catch (Exception exception)
                {
                    view.SetStatus("Vorbereitung konnte nicht gestartet werden: " + exception.Message);
                    loading = null;
                    yield break;
                }

                while (!process.HasExited)
                {
                    yield return null;
                }

                string error = process.StandardError.ReadToEnd();
                if (process.ExitCode != 0 || !File.Exists(manifestPath))
                {
                    view.SetStatus("Animation konnte nicht vorbereitet werden. " + CompactError(error));
                    process.Dispose();
                    loading = null;
                    yield break;
                }

                process.Dispose();
            }

            FfbeFrameManifest manifest = JsonUtility.FromJson<FfbeFrameManifest>(File.ReadAllText(manifestPath));
            var textures = new List<Texture2D>();
            var durations = new List<float>();
            foreach (FfbeFrameInfo frame in manifest.frames)
            {
                byte[] bytes = File.ReadAllBytes(Path.Combine(cache, frame.file));
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    name = unit.name + " " + animation.key,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                texture.LoadImage(bytes, false);
                textures.Add(texture);
                durations.Add(frame.durationMs / 1000f);
                yield return null;
            }

            player.SetSequence(textures, durations);
            if (textures.Count > 0)
            {
                view.PreviewImage.gameObject.GetComponent<UnityEngine.UI.AspectRatioFitter>().aspectRatio =
                    textures[0].width / (float)textures[0].height;
            }

            view.SetStatus($"{AnimationLabel(animation.key)}  ·  {textures.Count} Frames  ·  lokal gespeichert");
            loading = null;
        }

        private void CycleSpeed()
        {
            speedIndex = (speedIndex + 1) % Speeds.Length;
            player.SetSpeed(Speeds[speedIndex]);
            view.SetSpeed(Speeds[speedIndex]);
        }

        private static string RepositoryRoot()
        {
            return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", ".."));
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static string CompactError(string error)
        {
            if (string.IsNullOrWhiteSpace(error))
            {
                return "Keine Fehlerdetails verfügbar.";
            }

            string line = error.Trim().Split('\n').Last().Trim();
            return line.Length <= 160 ? line : line.Substring(0, 160);
        }

        private static string AnimationLabel(string key)
        {
            switch (key)
            {
                case "1idle": return "Idle / Kampfhaltung";
                case "2move": return "Bewegung";
                case "3atk": return "Normaler Angriff";
                case "dead": return "Besiegt";
                case "dying": return "Schwer getroffen";
                case "escape": return "Flucht";
                case "jump": return "Sprung";
                case "limitatk": return "Limit-Angriff";
                case "limitmove": return "Limit-Bewegung";
                case "limitmovebefore": return "Limit-Vorbereitung";
                case "magic": return "Magie wirken";
                case "magicatk": return "Magischer Angriff";
                case "standby": return "Bereit";
                case "super": return "Spezialangriff";
                case "win": return "Sieg";
                case "winbefore": return "Sieg-Übergang";
                default: return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(key.Replace('_', ' '));
            }
        }
    }
}
