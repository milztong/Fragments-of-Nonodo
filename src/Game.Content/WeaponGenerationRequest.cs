using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StickCardRoguelike.Content;

public enum WeaponVisualRarity
{
    Common,
    Rare,
    Epic,
    Legendary
}

public enum WeaponImageOrientation
{
    Portrait
}

public enum WeaponOutlineStyle
{
    Clean,
    Ink,
    Energy
}

public enum WeaponLightDirection
{
    UpperLeft,
    UpperRight,
    Front
}

public sealed class WeaponCanvas
{
    public const int MinimumDimension = 256;
    public const int MaximumDimension = 2048;
    public const long MaximumPixelCount = 4_194_304;

    public WeaponCanvas(
        int width,
        int height,
        WeaponImageOrientation orientation = WeaponImageOrientation.Portrait)
    {
        if (!Enum.IsDefined(typeof(WeaponImageOrientation), orientation))
        {
            throw new ArgumentOutOfRangeException(nameof(orientation));
        }

        if (width < MinimumDimension || width > MaximumDimension ||
            height < MinimumDimension || height > MaximumDimension ||
            (long)width * height > MaximumPixelCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(width),
                "Weapon canvas dimensions exceed the supported generation budget.");
        }

        if (orientation == WeaponImageOrientation.Portrait && height <= width)
        {
            throw new ArgumentException(
                "The current weapon rig requires a portrait canvas.",
                nameof(height));
        }

        Width = width;
        Height = height;
        Orientation = orientation;
    }

    public int Width { get; }
    public int Height { get; }
    public WeaponImageOrientation Orientation { get; }
}

/// <summary>
/// A normalized bottom-left-origin area. It contains no Unity types so generation can
/// run on a server without referencing the game client.
/// </summary>
public sealed class NormalizedArea
{
    public NormalizedArea(double x, double y, double width, double height)
    {
        if (!IsFinite(x) || !IsFinite(y) || !IsFinite(width) || !IsFinite(height) ||
            x < 0d || y < 0d || width <= 0d || height <= 0d ||
            x + width > 1d || y + height > 1d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(width),
                "A normalized area must be finite and fit inside the unit canvas.");
        }

        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public double X { get; }
    public double Y { get; }
    public double Width { get; }
    public double Height { get; }
    public double Right => X + Width;
    public double Top => Y + Height;

    public bool Contains(NormalizedArea other)
    {
        if (other is null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        return other.X >= X && other.Y >= Y &&
            other.Right <= Right && other.Top <= Top;
    }

    private static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }
}

/// <summary>
/// Provider-neutral, presentation-only input for one generated weapon image.
/// No property in this contract is allowed to influence cards, damage or combat rules.
/// </summary>
public sealed class WeaponGenerationRequest
{
    public const int CurrentFormatVersion = 2;
    public const int MaximumTextLength = 80;
    public const int MinimumPaletteColors = 2;
    public const int MaximumPaletteColors = 6;
    public const double MinimumCanvasMargin = 0.02d;
    public const double MaximumGripTop = 0.35d;

    public WeaponGenerationRequest(
        string requestId,
        WeaponClassDefinition weaponClass,
        string theme,
        string material,
        WeaponVisualRarity rarity,
        IEnumerable<string> colorPalette,
        WeaponCanvas canvas,
        NormalizedArea allowedBounds,
        NormalizedArea gripArea,
        WeaponOutlineStyle outlineStyle,
        WeaponLightDirection lightDirection,
        int? variationSeed = null)
    {
        RequestId = RequireText(requestId, nameof(requestId));
        Theme = RequireText(theme, nameof(theme));
        Material = RequireText(material, nameof(material));
        if (weaponClass is null)
        {
            throw new ArgumentNullException(nameof(weaponClass));
        }
        RequireEnum(rarity, nameof(rarity));
        RequireEnum(outlineStyle, nameof(outlineStyle));
        RequireEnum(lightDirection, nameof(lightDirection));
        Canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        AllowedBounds = allowedBounds ?? throw new ArgumentNullException(nameof(allowedBounds));
        GripArea = gripArea ?? throw new ArgumentNullException(nameof(gripArea));

        if (AllowedBounds.X < MinimumCanvasMargin ||
            AllowedBounds.Y < MinimumCanvasMargin ||
            AllowedBounds.Right > 1d - MinimumCanvasMargin ||
            AllowedBounds.Top > 1d - MinimumCanvasMargin)
        {
            throw new ArgumentException(
                "Allowed weapon bounds must leave a transparent canvas margin.",
                nameof(allowedBounds));
        }

        if (!AllowedBounds.Contains(GripArea) || GripArea.Top > MaximumGripTop)
        {
            throw new ArgumentException(
                "The grip area must be inside the weapon bounds and within the lower 35 percent.",
                nameof(gripArea));
        }

        if (variationSeed < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(variationSeed));
        }

        WeaponClassId = weaponClass.Id;
        RigProfile = weaponClass.RigProfile;
        ShapeDescription = weaponClass.GenerationShapeDescription;
        Rarity = rarity;
        ColorPalette = CopyPalette(colorPalette);
        OutlineStyle = outlineStyle;
        LightDirection = lightDirection;
        VariationSeed = variationSeed;
    }

    public int FormatVersion => CurrentFormatVersion;
    public string RequestId { get; }
    public WeaponClassId WeaponClassId { get; }
    public WeaponRigProfile RigProfile { get; }
    public string ShapeDescription { get; }
    public string Theme { get; }
    public string Material { get; }
    public WeaponVisualRarity Rarity { get; }
    public IReadOnlyList<string> ColorPalette { get; }
    public WeaponCanvas Canvas { get; }
    public NormalizedArea AllowedBounds { get; }
    public NormalizedArea GripArea { get; }
    public WeaponOutlineStyle OutlineStyle { get; }
    public WeaponLightDirection LightDirection { get; }
    public int? VariationSeed { get; }

    private static IReadOnlyList<string> CopyPalette(IEnumerable<string> palette)
    {
        if (palette is null)
        {
            throw new ArgumentNullException(nameof(palette));
        }

        string[] colors = palette.Select(NormalizeColor).ToArray();
        if (colors.Length < MinimumPaletteColors || colors.Length > MaximumPaletteColors)
        {
            throw new ArgumentException(
                "A weapon palette requires between two and six colors.",
                nameof(palette));
        }

        if (colors.Distinct(StringComparer.Ordinal).Count() != colors.Length)
        {
            throw new ArgumentException(
                "A weapon palette cannot contain duplicate colors.",
                nameof(palette));
        }

        return new ReadOnlyCollection<string>(colors);
    }

    private static string NormalizeColor(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Weapon palette colors are required.", nameof(value));
        }

        string hexadecimal = value[0] == '#' ? value.Substring(1) : value;
        if (hexadecimal.Length != 6 || hexadecimal.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new ArgumentException(
                "Weapon palette colors must use six-digit hexadecimal RGB values.",
                nameof(value));
        }

        return "#" + hexadecimal.ToUpperInvariant();
    }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumTextLength ||
            value.Any(char.IsControl))
        {
            throw new ArgumentException(
                "Generation text must contain between one and 80 visible characters.",
                parameterName);
        }

        return value.Trim();
    }

    private static void RequireEnum<T>(T value, string parameterName)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(typeof(T), value))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}
