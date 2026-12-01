using System;
using System.Collections;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.Networking;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class WeaponForgeStyle
    {
        public WeaponForgeStyle(
            string displayName,
            string weaponName,
            string theme,
            string material,
            string[] palette,
            WeaponOutlineStyle outline,
            string primaryColor,
            string accentColor,
            string trailColor)
        {
            DisplayName = displayName;
            WeaponName = weaponName;
            Theme = theme;
            Material = material;
            Palette = palette;
            Outline = outline;
            PrimaryColor = primaryColor;
            AccentColor = accentColor;
            TrailColor = trailColor;
        }

        public string DisplayName { get; }
        public string WeaponName { get; }
        public string Theme { get; }
        public string Material { get; }
        public string[] Palette { get; }
        public WeaponOutlineStyle Outline { get; }
        public string PrimaryColor { get; }
        public string AccentColor { get; }
        public string TrailColor { get; }
    }

    internal static class WeaponForgeCatalog
    {
        public static readonly WeaponClassId[] WeaponClasses =
        {
            WeaponClassIds.OneHandedSword,
            WeaponClassIds.Greatsword
        };

        public static readonly WeaponForgeStyle[] Styles =
        {
            new WeaponForgeStyle(
                "KÖNIGLICH",
                "Königsklinge",
                "royal knight ceremonial weapon",
                "polished silver and gold",
                new[] { "#E9EFF7", "#D6A941", "#4D77A8" },
                WeaponOutlineStyle.Clean,
                "#E9EFF7",
                "#D6A941",
                "#8BCBFF"),
            new WeaponForgeStyle(
                "ARKAN",
                "Arkanumklinge",
                "arcane runes and restrained magical energy",
                "dark steel and luminous crystal",
                new[] { "#34275B", "#8D5CFF", "#55D9FF" },
                WeaponOutlineStyle.Energy,
                "#8D8BAC",
                "#8D5CFF",
                "#55D9FF"),
            new WeaponForgeStyle(
                "SCHATTEN",
                "Schattenklinge",
                "ominous shadow assassin weapon",
                "blackened steel and crimson enamel",
                new[] { "#171A24", "#8E1F35", "#EB4764" },
                WeaponOutlineStyle.Ink,
                "#3A3E4D",
                "#8E1F35",
                "#EB4764")
        };

        public static readonly WeaponForgeBuild[] Builds =
        {
            new WeaponForgeBuild(WeaponBuildIds.Power, "KRAFT", "+2 SCHADEN PRO TREFFER"),
            new WeaponForgeBuild(WeaponBuildIds.Critical, "KRIT", "JEDER 3. TREFFER +4"),
            new WeaponForgeBuild(WeaponBuildIds.Bleed, "BLUTUNG", "+2 STAPEL PRO TREFFER"),
            new WeaponForgeBuild(WeaponBuildIds.Poison, "GIFT", "+2 STAPEL PRO TREFFER"),
            new WeaponForgeBuild(WeaponBuildIds.LifeDrain, "LEBENSRAUB", "50 % DES SCHADENS")
        };
    }

    internal sealed class WeaponForgeBuild
    {
        public WeaponForgeBuild(string id, string displayName, string description)
        {
            if (!WeaponBuildIds.IsKnown(id))
            {
                throw new ArgumentException("Weapon forge build is unknown.", nameof(id));
            }

            Id = id;
            DisplayName = displayName;
            Description = description;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
    }

    internal sealed class WeaponForgeGenerationResult
    {
        private WeaponForgeGenerationResult(
            byte[] pngBytes,
            string provider,
            string model,
            string providerRequestId,
            int selectedSeed,
            int attemptCount,
            string diagnostic)
        {
            PngBytes = pngBytes;
            Provider = provider;
            Model = model;
            ProviderRequestId = providerRequestId;
            SelectedSeed = selectedSeed;
            AttemptCount = attemptCount;
            Diagnostic = diagnostic;
        }

        public byte[] PngBytes { get; }
        public string Provider { get; }
        public string Model { get; }
        public string ProviderRequestId { get; }
        public int SelectedSeed { get; }
        public int AttemptCount { get; }
        public string Diagnostic { get; }
        public bool Success => PngBytes != null;

        public static WeaponForgeGenerationResult Completed(
            byte[] bytes,
            string provider,
            string model,
            string providerRequestId,
            int selectedSeed,
            int attemptCount) =>
            new WeaponForgeGenerationResult(
                bytes,
                provider,
                model,
                providerRequestId,
                selectedSeed,
                attemptCount,
                string.Empty);

        public static WeaponForgeGenerationResult Failed(string diagnostic) =>
            new WeaponForgeGenerationResult(
                null,
                string.Empty,
                string.Empty,
                string.Empty,
                0,
                0,
                diagnostic);
    }

    internal sealed class LocalWeaponForgeClient
    {
        internal const string Endpoint = "http://127.0.0.1:8765/v1/weapons/generate";
        private const int MaximumImageBytes = 8 * 1024 * 1024;
        private const int MaximumCandidateAttempts = 8;

        public IEnumerator Generate(
            WeaponClassId weaponClassId,
            WeaponForgeStyle style,
            Action<WeaponForgeGenerationResult> completed)
        {
            if (style == null)
            {
                throw new ArgumentNullException(nameof(style));
            }

            if (completed == null)
            {
                throw new ArgumentNullException(nameof(completed));
            }

            string requestId = "forge-" + Guid.NewGuid().ToString("N");
            string json = WeaponForgeRequestJson.Create(
                requestId,
                weaponClassId,
                style,
                Environment.TickCount & int.MaxValue);
            using (var request = new UnityWebRequest(Endpoint, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
                request.uploadHandler.contentType = "application/json";
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 300;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    completed(WeaponForgeGenerationResult.Failed(
                        request.responseCode == 0
                            ? "Der lokale KI-Dienst ist nicht erreichbar."
                            : request.responseCode == 422
                                ? "Der Entwurf enthielt keine einzelne gültige Waffe. " +
                                    "Versuche eine neue Variante."
                            : "Der lokale KI-Dienst meldet Fehler " + request.responseCode + "."));
                    yield break;
                }

                string contentType = request.GetResponseHeader("Content-Type") ?? string.Empty;
                byte[] bytes = request.downloadHandler.data;
                if (!contentType.StartsWith("image/png", StringComparison.OrdinalIgnoreCase) ||
                    bytes == null || bytes.Length == 0 || bytes.Length > MaximumImageBytes)
                {
                    completed(WeaponForgeGenerationResult.Failed(
                        "Der lokale KI-Dienst hat kein gültiges Waffenbild geliefert."));
                    yield break;
                }

                string provider = request.GetResponseHeader("X-Weapon-Provider");
                string model = request.GetResponseHeader("X-Weapon-Model");
                string responseRequestId = request.GetResponseHeader("X-Weapon-Request-Id");
                string selectedSeedHeader = request.GetResponseHeader("X-Weapon-Seed");
                string attemptCountHeader = request.GetResponseHeader("X-Weapon-Attempts");
                if (string.IsNullOrWhiteSpace(provider) ||
                    string.IsNullOrWhiteSpace(model) ||
                    string.IsNullOrWhiteSpace(responseRequestId) ||
                    !int.TryParse(selectedSeedHeader, out int selectedSeed) ||
                    selectedSeed < 0 ||
                    !int.TryParse(attemptCountHeader, out int attemptCount) ||
                    attemptCount < 1 ||
                    attemptCount > MaximumCandidateAttempts)
                {
                    completed(WeaponForgeGenerationResult.Failed(
                        "Der lokale KI-Dienst hat unvollständige Metadaten geliefert."));
                    yield break;
                }

                completed(WeaponForgeGenerationResult.Completed(
                    bytes,
                    provider,
                    model,
                    responseRequestId,
                    selectedSeed,
                    attemptCount));
            }
        }
    }

    internal sealed class WeaponForgeDraft
    {
        public WeaponForgeDraft(
            string packageId,
            string manifestJson,
            byte[] pngBytes,
            string displayName,
            string buildId,
            string provider,
            string model)
        {
            PackageId = packageId;
            ManifestJson = manifestJson;
            PngBytes = pngBytes;
            DisplayName = displayName;
            BuildId = buildId;
            Provider = provider;
            Model = model;
        }

        public const string ManifestFileName = "weapon.json";
        public string PackageId { get; }
        public string ManifestJson { get; }
        public byte[] PngBytes { get; }
        public string DisplayName { get; }
        public string BuildId { get; }
        public string Provider { get; }
        public string Model { get; }

        public static WeaponForgeDraft Create(
            WeaponClassId weaponClassId,
            WeaponForgeStyle style,
            WeaponForgeBuild build,
            WeaponForgeGenerationResult generated)
        {
            if (build == null)
            {
                throw new ArgumentNullException(nameof(build));
            }

            string identity = Guid.NewGuid().ToString("N");
            string classSuffix = weaponClassId == WeaponClassIds.Greatsword
                ? "-Großschwert"
                : "";
            string displayName = style.WeaponName + classSuffix;
            Vector2 displaySize = weaponClassId == WeaponClassIds.Greatsword
                ? new Vector2(38f, 215f)
                : new Vector2(22f, 165f);
            var manifest = new WeaponVisualAssetManifest
            {
                formatVersion = WeaponVisualAssetImporter.CurrentFormatVersion,
                visualAssetId = "generated.forge." + identity,
                displayName = displayName,
                weaponClassId = weaponClassId.Value,
                imageFileName = "weapon.png",
                displayWidth = displaySize.x,
                displayHeight = displaySize.y,
                gripX = 0.5f,
                gripY = 0.08f,
                primaryColor = style.PrimaryColor,
                accentColor = style.AccentColor,
                trailColor = style.TrailColor
            };
            return new WeaponForgeDraft(
                "forge-" + identity,
                JsonUtility.ToJson(manifest, true),
                generated.PngBytes,
                displayName,
                build.Id,
                generated.Provider,
                generated.Model);
        }
    }

    internal static class WeaponForgeRequestJson
    {
        public static string Create(
            string requestId,
            WeaponClassId weaponClassId,
            WeaponForgeStyle style,
            int variationSeed)
        {
            WeaponClassDefinition weaponClass =
                RuntimeWeaponClassCatalog.Current.GetRequired(weaponClassId);
            var request = new WeaponGenerationRequest(
                requestId,
                weaponClass,
                style.Theme,
                style.Material,
                WeaponVisualRarity.Rare,
                style.Palette,
                new WeaponCanvas(512, 1024),
                new NormalizedArea(0.08d, 0.04d, 0.84d, 0.92d),
                new NormalizedArea(0.38d, 0.05d, 0.24d, 0.20d),
                style.Outline,
                WeaponLightDirection.UpperLeft,
                variationSeed);
            return JsonUtility.ToJson(WeaponForgeRequestDto.From(request));
        }

        [Serializable]
        private sealed class WeaponForgeRequestDto
        {
            public int formatVersion;
            public string requestId;
            public string weaponClassId;
            public string rigProfile;
            public string shapeDescription;
            public string theme;
            public string material;
            public string rarity;
            public string[] colorPalette;
            public CanvasDto canvas;
            public AreaDto allowedBounds;
            public AreaDto gripArea;
            public string outlineStyle;
            public string lightDirection;
            public int variationSeed;

            public static WeaponForgeRequestDto From(WeaponGenerationRequest request)
            {
                var palette = new string[request.ColorPalette.Count];
                for (int index = 0; index < palette.Length; index++)
                {
                    palette[index] = request.ColorPalette[index];
                }

                return new WeaponForgeRequestDto
                {
                    formatVersion = request.FormatVersion,
                    requestId = request.RequestId,
                    weaponClassId = request.WeaponClassId.Value,
                    rigProfile = request.RigProfile.ToString(),
                    shapeDescription = request.ShapeDescription,
                    theme = request.Theme,
                    material = request.Material,
                    rarity = request.Rarity.ToString(),
                    colorPalette = palette,
                    canvas = new CanvasDto
                    {
                        width = request.Canvas.Width,
                        height = request.Canvas.Height,
                        orientation = request.Canvas.Orientation.ToString()
                    },
                    allowedBounds = AreaDto.From(request.AllowedBounds),
                    gripArea = AreaDto.From(request.GripArea),
                    outlineStyle = request.OutlineStyle.ToString(),
                    lightDirection = request.LightDirection.ToString(),
                    variationSeed = request.VariationSeed.GetValueOrDefault()
                };
            }
        }

        [Serializable]
        private sealed class CanvasDto
        {
            public int width;
            public int height;
            public string orientation;
        }

        [Serializable]
        private sealed class AreaDto
        {
            public float x;
            public float y;
            public float width;
            public float height;

            public static AreaDto From(NormalizedArea area)
            {
                return new AreaDto
                {
                    x = (float)area.X,
                    y = (float)area.Y,
                    width = (float)area.Width,
                    height = (float)area.Height
                };
            }
        }
    }
}
