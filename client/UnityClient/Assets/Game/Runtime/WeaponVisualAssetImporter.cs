using System;
using System.IO;
using StickCardRoguelike.Content;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StickCardRoguelike.UnityClient
{
    internal enum WeaponVisualImportStatus
    {
        Imported,
        MissingManifest,
        InvalidManifest,
        MissingImage,
        InvalidImage,
        UnsafePath
    }

    internal sealed class WeaponVisualImportResult : IDisposable
    {
        private readonly Sprite ownedSprite;
        private readonly Texture2D ownedTexture;
        private bool disposed;

        public WeaponVisualImportResult(
            WeaponVisualSpec visual,
            WeaponVisualImportStatus status,
            string diagnostic,
            Sprite ownedSprite = null,
            Texture2D ownedTexture = null)
        {
            Visual = visual ?? throw new ArgumentNullException(nameof(visual));
            Status = status;
            Diagnostic = diagnostic ?? string.Empty;
            this.ownedSprite = ownedSprite;
            this.ownedTexture = ownedTexture;
        }

        public WeaponVisualSpec Visual { get; }
        public WeaponVisualImportStatus Status { get; }
        public string Diagnostic { get; }
        public bool UsedFallback => Status != WeaponVisualImportStatus.Imported;

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            WeaponVisualAssetImporter.DestroyAsset(ownedSprite);
            WeaponVisualAssetImporter.DestroyAsset(ownedTexture);
        }
    }

    [Serializable]
    internal sealed class WeaponVisualAssetManifest
    {
        public int formatVersion;
        public string visualAssetId;
        public string displayName;
        public string weaponClassId;
        public string imageFileName;
        public float displayWidth;
        public float displayHeight;
        public float gripX;
        public float gripY;
        public string primaryColor;
        public string accentColor;
        public string trailColor;
    }

    /// <summary>
    /// Converts untrusted generated output into a validated WeaponVisualSpec. Invalid content
    /// is represented by an explicit fallback result rather than leaking exceptions into combat.
    /// </summary>
    internal static class WeaponVisualAssetImporter
    {
        public const int CurrentFormatVersion = 2;
        private const byte TransparentAlphaThreshold = 8;
        private const byte VisibleAlphaThreshold = 32;
        private const float MinimumTransparentRatio = 0.05f;
        private const float MinimumVisibleRatio = 0.01f;
        private const int MaximumManifestCharacters = 16 * 1024;
        private const int MaximumPngBytes = 8 * 1024 * 1024;
        private const int MaximumTextLength = 80;
        private const int MaximumFileNameLength = 128;

        public static WeaponVisualImportResult Import(
            string manifestJson,
            byte[] imageBytes,
            WeaponVisualSpec fallback)
        {
            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            if (string.IsNullOrWhiteSpace(manifestJson))
            {
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.MissingManifest,
                    "Weapon manifest is missing.");
            }

            if (manifestJson.Length > MaximumManifestCharacters)
            {
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.InvalidManifest,
                    "Weapon manifest is too large.");
            }

            WeaponVisualAssetManifest manifest;
            try
            {
                manifest = JsonUtility.FromJson<WeaponVisualAssetManifest>(manifestJson);
            }
            catch (ArgumentException exception)
            {
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.InvalidManifest,
                    "Weapon manifest JSON is invalid: " + exception.Message);
            }

            string manifestError = ValidateManifest(manifest);
            if (manifestError != null)
            {
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.InvalidManifest,
                    manifestError);
            }

            if (imageBytes == null || imageBytes.Length == 0)
            {
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.MissingImage,
                    "Weapon image is missing.");
            }

            if (!HasPngSignature(imageBytes))
            {
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.InvalidImage,
                    "Weapon image is not a PNG file.");
            }


            if (imageBytes.Length > MaximumPngBytes ||
                !TryReadPngDimensions(imageBytes, out int encodedWidth, out int encodedHeight) ||
                !HasSupportedDimensions(encodedWidth, encodedHeight) ||
                encodedHeight <= encodedWidth)
            {
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.InvalidImage,
                    "Weapon PNG dimensions or file size are outside the supported range.");
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = manifest.visualAssetId + " Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            try
            {
                if (!texture.LoadImage(imageBytes, false))
                {
                    DestroyAsset(texture);
                    return Fallback(
                        fallback,
                        WeaponVisualImportStatus.InvalidImage,
                        "Weapon PNG could not be decoded.");
                }

                string imageError = ValidateTexture(texture);
                if (imageError != null)
                {
                    DestroyAsset(texture);
                    return Fallback(
                        fallback,
                        WeaponVisualImportStatus.InvalidImage,
                        imageError);
                }
            }
            catch (Exception exception) when (
                exception is ArgumentException || exception is UnityException)
            {
                DestroyAsset(texture);
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.InvalidImage,
                    "Weapon PNG validation failed: " + exception.Message);
            }

            WeaponClassDefinition weaponClass = ParseWeaponClass(manifest.weaponClassId);
            Sprite sprite;
            try
            {
                sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(manifest.gripX, manifest.gripY),
                    100f,
                    0,
                    SpriteMeshType.FullRect);
            }
            catch (Exception exception) when (
                exception is ArgumentException || exception is UnityException)
            {
                DestroyAsset(texture);
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.InvalidImage,
                    "Weapon sprite creation failed: " + exception.Message);
            }

            sprite.name = manifest.visualAssetId;
            sprite.hideFlags = HideFlags.HideAndDontSave;

            try
            {
                var visual = new WeaponVisualSpec(
                    manifest.visualAssetId,
                    manifest.displayName,
                    weaponClass,
                    new Vector2(manifest.displayWidth, manifest.displayHeight),
                    new Vector2(manifest.gripX, manifest.gripY),
                    ParseColor(manifest.primaryColor, "primaryColor"),
                    ParseColor(manifest.accentColor, "accentColor"),
                    ParseColor(manifest.trailColor, "trailColor"),
                    sprite);
                return new WeaponVisualImportResult(
                    visual,
                    WeaponVisualImportStatus.Imported,
                    string.Empty,
                    sprite,
                    texture);
            }
            catch (Exception exception) when (
                exception is ArgumentException || exception is ArgumentOutOfRangeException)
            {
                DestroyAsset(sprite);
                DestroyAsset(texture);
                return Fallback(
                    fallback,
                    WeaponVisualImportStatus.InvalidManifest,
                    exception.Message);
            }
        }

        private static string ValidateManifest(WeaponVisualAssetManifest manifest)
        {
            if (manifest == null)
            {
                return "Weapon manifest is empty.";
            }

            if (manifest.formatVersion != CurrentFormatVersion)
            {
                return "Unsupported weapon manifest format version.";
            }

            if (!IsValidText(manifest.visualAssetId) ||
                !IsValidText(manifest.displayName))
            {
                return "Weapon visual id and display name are required.";
            }

            if (!TryParseWeaponClassId(manifest.weaponClassId, out _))
            {
                return "Weapon class is invalid or not installed.";
            }

            if (!IsSafeFileName(manifest.imageFileName))
            {
                return "Weapon image file name is unsafe.";
            }

            if (!TryParseColor(manifest.primaryColor, out _) ||
                !TryParseColor(manifest.accentColor, out _) ||
                !TryParseColor(manifest.trailColor, out _))
            {
                return "Weapon colors must be hexadecimal RGB or RGBA values.";
            }

            try
            {
                new WeaponVisualSpec(
                    manifest.visualAssetId,
                    manifest.displayName,
                    ParseWeaponClass(manifest.weaponClassId),
                    new Vector2(manifest.displayWidth, manifest.displayHeight),
                    new Vector2(manifest.gripX, manifest.gripY),
                    Color.white,
                    Color.white,
                    Color.white);
            }
            catch (Exception exception) when (
                exception is ArgumentException || exception is ArgumentOutOfRangeException)
            {
                return exception.Message;
            }

            return null;
        }

        private static string ValidateTexture(Texture2D texture)
        {
            if (!HasSupportedDimensions(texture.width, texture.height))
            {
                return "Weapon PNG dimensions are outside the supported range.";
            }

            if (texture.height <= texture.width)
            {
                return "Weapon PNG must use portrait orientation.";
            }

            Color32[] pixels = texture.GetPixels32();
            int transparentPixels = 0;
            int visiblePixels = 0;
            int minimumX = texture.width;
            int minimumY = texture.height;
            int maximumX = -1;
            int maximumY = -1;

            for (int index = 0; index < pixels.Length; index++)
            {
                byte alpha = pixels[index].a;
                if (alpha <= TransparentAlphaThreshold)
                {
                    transparentPixels++;
                }

                if (alpha < VisibleAlphaThreshold)
                {
                    continue;
                }

                visiblePixels++;
                int x = index % texture.width;
                int y = index / texture.width;
                minimumX = Math.Min(minimumX, x);
                minimumY = Math.Min(minimumY, y);
                maximumX = Math.Max(maximumX, x);
                maximumY = Math.Max(maximumY, y);
            }

            if (transparentPixels < pixels.Length * MinimumTransparentRatio)
            {
                return "Weapon PNG requires a transparent background.";
            }

            if (visiblePixels < pixels.Length * MinimumVisibleRatio)
            {
                return "Weapon PNG contains no usable visible weapon.";
            }

            if (minimumX == 0 || minimumY == 0 ||
                maximumX == texture.width - 1 || maximumY == texture.height - 1)
            {
                return "Visible weapon pixels must remain inside the canvas bounds.";
            }

            return null;
        }

        private static bool HasPngSignature(byte[] bytes)
        {
            return bytes.Length >= 8 &&
                bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
                bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;
        }

        private static bool TryReadPngDimensions(byte[] bytes, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (bytes.Length < 24 ||
                bytes[12] != 0x49 || bytes[13] != 0x48 ||
                bytes[14] != 0x44 || bytes[15] != 0x52)
            {
                return false;
            }

            uint encodedWidth = ReadBigEndianUInt32(bytes, 16);
            uint encodedHeight = ReadBigEndianUInt32(bytes, 20);
            if (encodedWidth > int.MaxValue || encodedHeight > int.MaxValue)
            {
                return false;
            }

            width = (int)encodedWidth;
            height = (int)encodedHeight;
            return true;
        }

        private static uint ReadBigEndianUInt32(byte[] bytes, int offset)
        {
            return ((uint)bytes[offset] << 24) |
                ((uint)bytes[offset + 1] << 16) |
                ((uint)bytes[offset + 2] << 8) |
                bytes[offset + 3];
        }

        private static bool HasSupportedDimensions(int width, int height)
        {
            return width >= WeaponSpriteValidator.MinimumDimension &&
                height >= WeaponSpriteValidator.MinimumDimension &&
                width <= WeaponSpriteValidator.MaximumDimension &&
                height <= WeaponSpriteValidator.MaximumDimension;
        }

        internal static bool IsSafeFileName(string fileName)
        {
            return !string.IsNullOrWhiteSpace(fileName) &&
                fileName.Length <= MaximumFileNameLength &&
                fileName.IndexOfAny(new[] { '/', '\\', ':' }) < 0 &&
                fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsValidText(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumTextLength)
            {
                return false;
            }

            for (int index = 0; index < value.Length; index++)
            {
                if (char.IsControl(value[index]))
                {
                    return false;
                }
            }

            return true;
        }

        private static WeaponClassDefinition ParseWeaponClass(string value)
        {
            if (!TryParseWeaponClassId(value, out WeaponClassId weaponClassId))
            {
                throw new ArgumentException(
                    "Weapon class is invalid or not installed.",
                    nameof(value));
            }

            return RuntimeWeaponClassCatalog.Current.GetRequired(weaponClassId);
        }

        private static bool TryParseWeaponClassId(string value, out WeaponClassId weaponClassId)
        {
            return WeaponClassId.TryCreate(value, out weaponClassId) &&
                RuntimeWeaponClassCatalog.Current.TryGet(weaponClassId, out _);
        }

        private static Color ParseColor(string value, string fieldName)
        {
            if (!TryParseColor(value, out Color color))
            {
                throw new ArgumentException("Invalid weapon color.", fieldName);
            }

            return color;
        }

        private static bool TryParseColor(string value, out Color color)
        {
            color = Color.clear;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string hexadecimal = value[0] == '#' ? value.Substring(1) : value;
            if (hexadecimal.Length != 6 && hexadecimal.Length != 8)
            {
                return false;
            }

            for (int index = 0; index < hexadecimal.Length; index++)
            {
                if (!Uri.IsHexDigit(hexadecimal[index]))
                {
                    return false;
                }
            }

            return
                ColorUtility.TryParseHtmlString(
                    "#" + hexadecimal,
                    out color);
        }

        private static WeaponVisualImportResult Fallback(
            WeaponVisualSpec fallback,
            WeaponVisualImportStatus status,
            string diagnostic)
        {
            return new WeaponVisualImportResult(fallback, status, diagnostic);
        }

        internal static void DestroyAsset(Object value)
        {
            if (value == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Object.Destroy(value);
            }
            else
            {
                Object.DestroyImmediate(value);
            }
        }
    }

    /// <summary>
    /// File-system adapter for downloaded/generated weapon packages. Paths are constrained to
    /// one caller-supplied package directory before bytes reach the importer.
    /// </summary>
    internal static class WeaponVisualFileLoader
    {
        public static WeaponVisualImportResult Load(
            string packageDirectory,
            string manifestFileName,
            WeaponVisualSpec fallback)
        {
            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            if (string.IsNullOrWhiteSpace(packageDirectory) ||
                string.IsNullOrWhiteSpace(manifestFileName) ||
                manifestFileName.Length > 128 ||
                manifestFileName.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 ||
                !manifestFileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                return new WeaponVisualImportResult(
                    fallback,
                    WeaponVisualImportStatus.UnsafePath,
                    "Weapon manifest path is unsafe.");
            }

            string manifestPath = Path.Combine(packageDirectory, manifestFileName);
            if (!File.Exists(manifestPath))
            {
                return new WeaponVisualImportResult(
                    fallback,
                    WeaponVisualImportStatus.MissingManifest,
                    "Weapon manifest file does not exist.");
            }

            string manifestJson;
            WeaponVisualAssetManifest manifest;
            try
            {
                manifestJson = File.ReadAllText(manifestPath);
                manifest = JsonUtility.FromJson<WeaponVisualAssetManifest>(manifestJson);
            }
            catch (Exception exception) when (
                exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException)
            {
                return new WeaponVisualImportResult(
                    fallback,
                    WeaponVisualImportStatus.InvalidManifest,
                    exception.Message);
            }

            if (manifest == null || string.IsNullOrWhiteSpace(manifest.imageFileName))
            {
                return new WeaponVisualImportResult(
                    fallback,
                    WeaponVisualImportStatus.InvalidManifest,
                    "Weapon manifest does not name an image file.");
            }

            if (!WeaponVisualAssetImporter.IsSafeFileName(manifest.imageFileName))
            {
                return new WeaponVisualImportResult(
                    fallback,
                    WeaponVisualImportStatus.UnsafePath,
                    "Weapon image path is unsafe.");
            }

            string imagePath = Path.Combine(packageDirectory, manifest.imageFileName);
            if (!File.Exists(imagePath))
            {
                return new WeaponVisualImportResult(
                    fallback,
                    WeaponVisualImportStatus.MissingImage,
                    "Weapon image file does not exist.");
            }

            try
            {
                return WeaponVisualAssetImporter.Import(
                    manifestJson,
                    File.ReadAllBytes(imagePath),
                    fallback);
            }
            catch (Exception exception) when (
                exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException)
            {
                return new WeaponVisualImportResult(
                    fallback,
                    WeaponVisualImportStatus.InvalidImage,
                    exception.Message);
            }
        }
    }
}
