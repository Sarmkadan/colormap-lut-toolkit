using System.Text.RegularExpressions;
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

    // Reference values: colorspacious 1.1.2, cspace_convert(rgb, "sRGB1", "CAM02-UCS"), rounded to 4 d.p.
    [Theory]
    [InlineData("#000000", 0.0, 0.0, 0.0)]
    [InlineData("#000004", 0.8474, -1.4512, -7.0366)]
    [InlineData("#1b0c41", 11.7371, 4.2683, -18.7803)]
    [InlineData("#808080", 56.2288, -1.2648, -0.7618)]
    [InlineData("#ff0000", 60.0482, 38.6894, 24.3194)]
    [InlineData("#ffffff", 99.9987, -1.9120, -1.1514)]
    public void Cam02Ucs_MatchesColorspaciousReference(string hex, double j, double a, double b)
    {
        const double tolerance = 0.05;
        var actual = Cam02Ucs.FromRgb(Rgb.FromHex(hex));
        Assert.InRange(actual.J, j - tolerance, j + tolerance);
        Assert.InRange(actual.A, a - tolerance, a + tolerance);
        Assert.InRange(actual.B, b - tolerance, b + tolerance);
    }

    // OKLab reference: Ottosson's published sRGB->OKLab matrices (bottosson.github.io/posts/oklab),
    // evaluated offline in double precision and rounded to 6 d.p. Primaries agree with the CSS Color 4 table.
    [Theory]
    [InlineData("#000000", 0.000000, 0.000000, 0.000000)] // black
    [InlineData("#ffffff", 1.000000, 0.000000, 0.000000)] // white
    [InlineData("#ff0000", 0.627955, 0.224863, 0.125846)] // red
    [InlineData("#00ff00", 0.866440, -0.233888, 0.179498)] // green
    [InlineData("#0000ff", 0.452014, -0.032457, -0.311528)] // blue
    [InlineData("#00ffff", 0.905399, -0.149444, -0.039398)] // cyan
    [InlineData("#ff00ff", 0.701674, 0.274566, -0.169156)] // magenta
    [InlineData("#ffff00", 0.967983, -0.071369, 0.198570)] // yellow
    [InlineData("#808080", 0.599871, 0.000000, 0.000000)] // mid grey 50%
    [InlineData("#404040", 0.371495, 0.000000, 0.000000)] // dark grey 25%
    [InlineData("#bcbcbc", 0.795225, 0.000000, 0.000000)] // light grey 74%
    [InlineData("#000080", 0.271150, -0.019470, -0.186877)] // navy
    [InlineData("#0a1a3a", 0.225252, -0.008663, -0.065134)] // dark blue
    [InlineData("#1b0c41", 0.216572, 0.030584, -0.088439)] // dark indigo
    [InlineData("#ff8000", 0.731895, 0.111859, 0.148359)] // saturated orange
    [InlineData("#7fff00", 0.890263, -0.190507, 0.183924)] // saturated chartreuse
    [InlineData("#ff0080", 0.645349, 0.260101, 0.011223)] // saturated rose
    public void ToOkLab_ReferenceColours_MatchOttosson(string hex, double l, double a, double b)
    {
        const double tolerance = 1e-5;
        var actual = ColorSpace.ToOkLab(Rgb.FromHex(hex));
        Assert.InRange(actual.L, l - tolerance, l + tolerance);
        Assert.InRange(actual.A, a - tolerance, a + tolerance);
        Assert.InRange(actual.B, b - tolerance, b + tolerance);
    }

    // CAM02-UCS reference: colorspacious 1.1.2, cspace_convert(rgb, "sRGB1", "CAM02-UCS") with its default
    // viewing conditions (D65, Yw=100, La=64/pi/5, Yb=20, average surround), rounded to 6 d.p.
    // colorspacious's sRGB->XYZ matrix is less precise than ColorSpace.ToXyz; feeding ToXyz's XYZ
    // into colorspacious matches this implementation to ~1e-4, so the tolerance absorbs that ~0.011 gap.
    [Theory]
    [InlineData("#000000", 0.000000, 0.000000, 0.000000)] // black
    [InlineData("#ffffff", 99.998717, -1.912009, -1.151449)] // white
    [InlineData("#ff0000", 60.048240, 38.689380, 24.319416)] // red
    [InlineData("#00ff00", 87.004219, -32.233348, 30.430599)] // green
    [InlineData("#0000ff", 31.220646, -8.383497, -39.158902)] // blue
    [InlineData("#00ffff", 90.255773, -28.421406, -9.243012)] // cyan
    [InlineData("#ff00ff", 66.678304, 36.458559, -21.109573)] // magenta
    [InlineData("#ffff00", 97.408571, -10.308653, 35.607858)] // yellow
    [InlineData("#808080", 56.228806, -1.264835, -0.761768)] // mid grey 50%
    [InlineData("#404040", 29.054968, -0.844442, -0.508599)] // dark grey 25%
    [InlineData("#bcbcbc", 78.783137, -1.592375, -0.958999)] // light grey 74%
    [InlineData("#000080", 14.380150, -6.077187, -28.919651)] // navy
    [InlineData("#0a1a3a", 12.904820, -3.763271, -16.276539)] // dark blue
    [InlineData("#1b0c41", 11.737119, 4.268282, -18.780335)] // dark indigo
    [InlineData("#ff8000", 72.210075, 19.428951, 28.940031)] // saturated orange
    [InlineData("#7fff00", 89.498055, -27.119483, 32.052786)] // saturated chartreuse
    [InlineData("#ff0080", 61.876239, 41.511992, 2.405652)] // saturated rose
    public void Cam02Ucs_ReferenceColours_MatchColorspacious(string hex, double j, double a, double b)
    {
        const double tolerance = 0.02;
        var actual = Cam02Ucs.FromRgb(Rgb.FromHex(hex));
        Assert.InRange(actual.J, j - tolerance, j + tolerance);
        Assert.InRange(actual.A, a - tolerance, a + tolerance);
        Assert.InRange(actual.B, b - tolerance, b + tolerance);
    }

    [Theory]
    [InlineData(-0.01, -0.01, -0.01)]
    [InlineData(1.01, 1.01, 1.01)]
    [InlineData(-0.01, 1.01, 0.5)]
    [InlineData(1.01, -0.01, -0.01)]
    [InlineData(0.0, 1.01, -0.01)]
    public void SlightlyOutOfRangeSrgb_DoesNotProduceNaN(double r, double g, double b)
    {
        var rgb = new Rgb(r, g, b);
        var lab = ColorSpace.ToOkLab(rgb);
        Assert.True(double.IsFinite(lab.L) && double.IsFinite(lab.A) && double.IsFinite(lab.B));
        var cam = Cam02Ucs.FromRgb(rgb);
        Assert.True(double.IsFinite(cam.J) && double.IsFinite(cam.A) && double.IsFinite(cam.B));
    }

    [Fact]
    public void OkLab_RoundTrip_OnRgbGrid_IsWithin1e9()
    {
        const int steps = 17;
        var maxError = 0.0;
        for (var ir = 0; ir < steps; ir++)
        {
            for (var ig = 0; ig < steps; ig++)
            {
                for (var ib = 0; ib < steps; ib++)
                {
                    var c = new Rgb(ir / 16.0, ig / 16.0, ib / 16.0);
                    var back = ColorSpace.FromOkLab(ColorSpace.ToOkLab(c));
                    maxError = Math.Max(maxError, Math.Max(Math.Abs(c.R - back.R), Math.Max(Math.Abs(c.G - back.G), Math.Abs(c.B - back.B))));
                }
            }
        }

        Assert.True(maxError < 1e-9, $"max round-trip error {maxError:E3}");
    }

    [Fact]
    public void FromOkLabGamutMapped_RandomInputs_AlwaysInGamut()
    {
        var random = new Random(20261211);
        for (var i = 0; i < 10_000; i++)
        {
            var lab = new OkLab(random.NextDouble(), (random.NextDouble() - 0.5), (random.NextDouble() - 0.5));
            var mapped = ColorSpace.FromOkLabGamutMapped(lab);
            Assert.True(mapped.IsInGamut, $"L={lab.L:R} a={lab.A:R} b={lab.B:R} -> {mapped}");
        }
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

    [Theory]
    [InlineData("# 12abc")]
    [InlineData("#  ff00")]
    [InlineData("#12 4ab")]
    [InlineData("##123456")]
    [InlineData("#12345678")]
    [InlineData("#1234")]
    [InlineData("0x1234")]
    public void Rgb_FromHex_InnerWhitespaceOrJunk_Throws(string hex)
    {
        Assert.Throws<FormatException>(() => Rgb.FromHex(hex));
        Assert.False(Rgb.TryFromHex(hex, out _));
    }

    [Theory]
    [InlineData("#abc", 0xFFAABBCCu)]
    [InlineData("F0a", 0xFFFF00AAu)]
    [InlineData(" #000 ", 0xFF000000u)]
    public void Rgb_FromHex_Shorthand_Expands(string hex, uint expected)
    {
        Assert.Equal(expected, Rgb.FromHex(hex).ToArgb());
    }

    [Fact]
    public void Rgb_TryFromHex_Fuzz_AgreesWithRegex()
    {
        const string alphabet = "#0123456789abcdefABCDEFgxX+- \t";
        var pattern = new Regex(@"^[ \t]*#?([0-9a-fA-F]{3}|[0-9a-fA-F]{6})[ \t]*$");
        var random = new Random(20240);
        for (var i = 0; i < 5000; i++)
        {
            var chars = new char[random.Next(0, 10)];
            for (var j = 0; j < chars.Length; j++)
            {
                chars[j] = alphabet[random.Next(alphabet.Length)];
            }

            var s = new string(chars);
            var ok = Rgb.TryFromHex(s, out _);
            Assert.Equal(pattern.IsMatch(s), ok);

            if (!ok)
            {
                Assert.Throws<FormatException>(() => Rgb.FromHex(s));
            }
        }
    }

    [Fact]
    public void Rgb_ToArgb_PacksOpaqueAarrggbb()
    {
        Assert.Equal(0xFF336699u, Rgb.FromHex("#336699").ToArgb());
        Assert.Equal(Rgb.FromHex("#336699"), Rgb.FromArgb(0xFF336699u));
    }
}
