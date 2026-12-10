using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class ColorSpaceTests
{
    [Theory]
    [InlineData(0.0)]
    [InlineData(0.02)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void SrgbLinear_RoundTrip_IsIdentity(double v)
    {
        Assert.Equal(v, ColorSpace.LinearToSrgb(ColorSpace.SrgbToLinear(v)), 12);
    }

    [Fact]
    public void SrgbToLinear_MidGrey_MatchesStandard()
    {
        Assert.Equal(0.21404, ColorSpace.SrgbToLinear(0.5), 4);
    }

    [Fact]
    public void ToOkLab_White_HasUnitLightnessAndNoChroma()
    {
        var lab = ColorSpace.ToOkLab(new Rgb(1, 1, 1));
        Assert.Equal(1.0, lab.L, 3);
        Assert.True(lab.Chroma < 1e-3);
    }

    [Fact]
    public void ToOkLab_Red_MatchesReferenceValues()
    {
        var lab = ColorSpace.ToOkLab(new Rgb(1, 0, 0));
        Assert.Equal(0.62796, lab.L, 3);
        Assert.Equal(0.22486, lab.A, 3);
        Assert.Equal(0.12585, lab.B, 3);
    }

    [Fact]
    public void OkLab_RoundTrip_PreservesColour()
    {
        var c = new Rgb(0.2, 0.6, 0.9);
        var back = ColorSpace.FromOkLab(ColorSpace.ToOkLab(c));
        Assert.Equal(c.R, back.R, 6);
        Assert.Equal(c.G, back.G, 6);
        Assert.Equal(c.B, back.B, 6);
    }

    [Fact]
    public void FromOkLabGamutMapped_OutOfGamut_ReturnsInGamutWithSameLightness()
    {
        var wild = OkLab.FromLch(0.7, 0.4, 2.0);
        Assert.False(ColorSpace.FromOkLab(wild).IsInGamut);
        var mapped = ColorSpace.FromOkLabGamutMapped(wild);
        Assert.True(mapped.IsInGamut);
        Assert.Equal(0.7, ColorSpace.ToOkLab(mapped).L, 2);
    }

    [Fact]
    public void Cam02Ucs_WhiteAndBlack_HaveExpectedLightness()
    {
        var white = Cam02Ucs.FromRgb(new Rgb(1, 1, 1));
        var black = Cam02Ucs.FromRgb(new Rgb(0, 0, 0));
        Assert.Equal(100.0, white.J, 0);
        Assert.True(Math.Abs(white.A) < 2 && Math.Abs(white.B) < 2);
        Assert.True(black.J < 1);
    }

    [Fact]
    public void Cam02Ucs_GreyRamp_IsMonotonicInLightness()
    {
        var previous = -1.0;
        for (var i = 0; i <= 10; i++)
        {
            var j = Cam02Ucs.FromRgb(new Rgb(i / 10.0, i / 10.0, i / 10.0)).J;
            Assert.True(j > previous);
            previous = j;
        }
    }

    [Fact]
    public void Cam02Ucs_DeltaE_IsZeroForSameColourAndPositiveOtherwise()
    {
        var a = Cam02Ucs.FromRgb(Rgb.FromHex("#336699"));
        var b = Cam02Ucs.FromRgb(Rgb.FromHex("#336698"));
        Assert.Equal(0, Cam02Ucs.DeltaE(a, a));
        Assert.InRange(Cam02Ucs.DeltaE(a, b), 0.01, 2);
    }

    [Theory]
    [InlineData("#440154")]
    [InlineData("fde725")]
    [InlineData("  #00FF7f ")]
    public void Rgb_HexRoundTrip_Works(string hex)
    {
        var expected = "#" + hex.Trim().TrimStart('#').ToUpperInvariant();
        Assert.Equal(expected, Rgb.FromHex(hex).ToHex());
    }

    [Theory]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData("")]
    public void Rgb_FromHex_InvalidInput_Throws(string hex)
    {
        Assert.Throws<FormatException>(() => Rgb.FromHex(hex));
    }

    [Fact]
    public void Rgb_ToArgb_PacksOpaqueAarrggbb()
    {
        Assert.Equal(0xFF336699u, Rgb.FromHex("#336699").ToArgb());
        Assert.Equal(Rgb.FromHex("#336699"), Rgb.FromArgb(0xFF336699u));
    }
}
