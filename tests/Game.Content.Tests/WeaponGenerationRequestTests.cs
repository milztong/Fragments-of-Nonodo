using StickCardRoguelike.Content;
using Xunit;

namespace Game.Content.Tests;

public sealed class WeaponGenerationRequestTests
{
    [Fact]
    public void ValidRequestNormalizesAndCopiesProviderNeutralInput()
    {
        string[] sourcePalette = { "f5f2dc", "#f2b84b", "334455" };

        WeaponGenerationRequest request = CreateRequest(sourcePalette);
        sourcePalette[0] = "000000";

        Assert.Equal(WeaponGenerationRequest.CurrentFormatVersion, request.FormatVersion);
        Assert.Equal("weapon-request-001", request.RequestId);
        Assert.Equal(WeaponClassIds.OneHandedSword, request.WeaponClassId);
        Assert.Equal(WeaponRigProfile.Blade, request.RigProfile);
        Assert.Contains("arming sword", request.ShapeDescription);
        Assert.Equal(WeaponVisualRarity.Rare, request.Rarity);
        Assert.Equal(new[] { "#F5F2DC", "#F2B84B", "#334455" }, request.ColorPalette);
        Assert.Equal(512, request.Canvas.Width);
        Assert.Equal(1024, request.Canvas.Height);
        Assert.Equal(42, request.VariationSeed);
    }

    [Fact]
    public void CanvasRejectsUnsupportedSizeAndLandscapeOutput()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponCanvas(128, 256));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponCanvas(1024, 2049));
        Assert.Throws<ArgumentException>(() => new WeaponCanvas(1024, 512));
        Assert.Throws<ArgumentException>(() => new WeaponCanvas(2048, 2048));
    }

    [Fact]
    public void NormalizedAreaRejectsNonFiniteAndOutOfCanvasValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NormalizedArea(double.NaN, 0.1d, 0.5d, 0.5d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NormalizedArea(0.8d, 0.1d, 0.3d, 0.5d));
    }

    [Fact]
    public void RequestRejectsPaletteDuplicatesAfterNormalization()
    {
        Assert.Throws<ArgumentException>(() => CreateRequest(new[]
        {
            "#AABBCC",
            "aabbcc"
        }));
    }

    [Fact]
    public void RequestRejectsBoundsWithoutTransparentMargin()
    {
        Assert.Throws<ArgumentException>(() => CreateRequest(
            new[] { "#AABBCC", "#112233" },
            allowedBounds: new NormalizedArea(0d, 0.03d, 0.92d, 0.94d)));
    }

    [Fact]
    public void RequestRejectsGripOutsideLowerWeaponArea()
    {
        Assert.Throws<ArgumentException>(() => CreateRequest(
            new[] { "#AABBCC", "#112233" },
            gripArea: new NormalizedArea(0.42d, 0.3d, 0.16d, 0.1d)));
    }

    [Fact]
    public void RequestRejectsNegativeSeed()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateRequest(
            new[] { "#AABBCC", "#112233" },
            variationSeed: -1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Weapon.Axe")]
    [InlineData("weapon..axe")]
    [InlineData("weapon_axe")]
    public void WeaponClassIdRejectsUnstableFormats(string value)
    {
        Assert.False(WeaponClassId.TryCreate(value, out _));
        Assert.Throws<ArgumentException>(() => new WeaponClassId(value));
    }

    [Fact]
    public void CatalogSeparatesStableClassIdentityFromReusableRigProfile()
    {
        WeaponClassDefinition sword = WeaponClassCatalog.BuiltIn.GetRequired(
            WeaponClassIds.OneHandedSword);
        WeaponClassDefinition greatsword = WeaponClassCatalog.BuiltIn.GetRequired(
            WeaponClassIds.Greatsword);

        Assert.Equal(WeaponRigProfile.Blade, sword.RigProfile);
        Assert.Equal(WeaponRigProfile.HeavyBlade, greatsword.RigProfile);
        Assert.True(greatsword.Supports(StickCardRoguelike.Domain.CharacterId.Rain));
        Assert.False(WeaponClassCatalog.BuiltIn.TryGet(
            new WeaponClassId("weapon.future-axe"),
            out _));
    }

    [Fact]
    public void CatalogCanBeExtendedWithADataDefinedWeaponClass()
    {
        var rapier = new WeaponClassDefinition(
            new WeaponClassId("weapon.rapier"),
            "Rapier",
            WeaponRigProfile.Blade,
            "animation.sword-one-handed",
            "Exactly one complete narrow rapier pointing upward.",
            new[] { StickCardRoguelike.Domain.CharacterId.Rain });
        var catalog = new WeaponClassCatalog(2, WeaponClassCatalog.BuiltIn.All.Append(rapier));

        Assert.Equal(2, catalog.Version);
        Assert.Same(rapier, catalog.GetRequired(rapier.Id));
        Assert.Equal(WeaponRigProfile.Blade, catalog.GetRequired(rapier.Id).RigProfile);
    }

    private static WeaponGenerationRequest CreateRequest(
        IEnumerable<string> palette,
        NormalizedArea? allowedBounds = null,
        NormalizedArea? gripArea = null,
        WeaponClassDefinition? weaponClass = null,
        int? variationSeed = 42)
    {
        return new WeaponGenerationRequest(
            "weapon-request-001",
            weaponClass ?? WeaponClassCatalog.BuiltIn.GetRequired(WeaponClassIds.OneHandedSword),
            "Solar knight",
            "Polished steel and amber",
            WeaponVisualRarity.Rare,
            palette,
            new WeaponCanvas(512, 1024),
            allowedBounds ?? new NormalizedArea(0.08d, 0.03d, 0.84d, 0.94d),
            gripArea ?? new NormalizedArea(0.42d, 0.03d, 0.16d, 0.1d),
            WeaponOutlineStyle.Clean,
            WeaponLightDirection.UpperLeft,
            variationSeed);
    }
}
