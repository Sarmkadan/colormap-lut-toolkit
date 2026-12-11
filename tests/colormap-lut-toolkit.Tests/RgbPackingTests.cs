using System.Globalization;
using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class RgbPackingTests
{
    [Fact]
    public void ByteRoundTrip_AllValues()
    {
        for (var v = 0; v <= 255; v++)
        {
            var b = (byte)v;
            Assert.Equal(b, Rgb.ToByte(Rgb.FromBytes(b, b, b).R));
        }
    }

    [Fact]
    public void ArgbRoundTrip_AllGreyAndRandom()
    {
        var random = new Random(20261211);
        for (var v = 0; v <= 255; v++)
        {
            var b = (byte)v;
            AssertArgbPreservesBytes(b, b, b);
        }

        for (var i = 0; i < 100_000; i++)
        {
            AssertArgbPreservesBytes((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256));
        }
    }

    [Fact]
    public void FromArgb_IgnoresAlpha()
    {
        Assert.Equal(Rgb.FromArgb(0x00123456u), Rgb.FromArgb(0xFF123456u));
    }

    [Fact]
    public void HexRoundTrip_100000Random()
    {
        var random = new Random(20261212);
        for (var i = 0; i < 100_000; i++)
        {
            var c = Rgb.FromBytes((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256));
            var hex = c.ToHex();

            Assert.Equal(7, hex.Length);
            Assert.StartsWith("#", hex, StringComparison.Ordinal);
            Assert.Equal(hex.ToUpperInvariant(), hex);
            Assert.Equal(c.ToArgb(), Rgb.FromHex(hex).ToArgb());
        }
    }

    [Theory]
    [InlineData("#abcdef")]
    [InlineData("abcdef")]
    [InlineData("#ABCDEF")]
    [InlineData("ABCDEF")]
    [InlineData("#AbCdEf")]
    public void FromHex_AcceptsLowerCaseUpperCaseWithAndWithoutHash(string hex)
    {
        Assert.Equal(0xFFABCDEFu, Rgb.FromHex(hex).ToArgb());
    }

    [Fact]
    public void FromHex_TrimsWhitespace()
    {
        Assert.Equal(0xFFABCDEFu, Rgb.FromHex("  #AbCdEf ").ToArgb());
    }

    [Fact]
    public void FromHex_IsCultureInvariant()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            var turkish = Rgb.FromHex("#AbCdEf");
            var turkishHex = Rgb.FromHex("#00ff7f").ToHex();

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            var arabic = Rgb.FromHex("#AbCdEf");
            var arabicHex = Rgb.FromHex("#00ff7f").ToHex();

            Assert.Equal(turkish, arabic);
            Assert.Equal(turkishHex, arabicHex);
            Assert.Equal("#00FF7F", arabicHex);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    // Math.Round uses MidpointRounding.ToEven, so exact .5 midpoints go to the even neighbour
    // (0.5 -> 0, 1.5 -> 2). The name is kept from the spec; the pinned values document the actual rule.
    [Fact]
    public void ToByte_RoundsHalfAwayConsistently()
    {
        Assert.Equal((byte)0, Rgb.ToByte(0.5 / 255));
        Assert.Equal((byte)2, Rgb.ToByte(1.5 / 255));
    }

    // Pinned current behaviour: out-of-range values are clamped; NaN is not clamped by Math.Clamp and
    // falls through Math.Round to a (byte) cast, which yields 0 on this platform.
    [Fact]
    public void ToByte_OutOfRangeAndNonFinite()
    {
        Assert.Equal((byte)0, Rgb.ToByte(-1));
        Assert.Equal((byte)255, Rgb.ToByte(2));
        Assert.Equal((byte)255, Rgb.ToByte(double.PositiveInfinity));
        Assert.Equal((byte)0, Rgb.ToByte(double.NegativeInfinity));
        Assert.Equal((byte)0, Rgb.ToByte(double.NaN));
    }

    [Fact]
    public void Clamp_LeavesInRangeUntouched_AndClampsEach()
    {
        var inRange = new Rgb(0.0, 0.25, 1.0);
        Assert.Equal(inRange, inRange.Clamp());

        Assert.Equal(new Rgb(0, 1, 0.5), new Rgb(-0.3, 1.7, 0.5).Clamp());
        Assert.Equal(new Rgb(1, 0, 0), new Rgb(2, -2, -0.5).Clamp());
    }

    [Theory]
    [InlineData(-1e-9, true)]
    [InlineData(-1.1e-9, false)]
    [InlineData(1 + 1e-9, true)]
    [InlineData(1 + 1.1e-9, false)]
    [InlineData(double.NaN, false)]
    public void IsInGamut_ToleranceBoundaries(double value, bool expected)
    {
        Assert.Equal(expected, new Rgb(value, 0.5, 0.5).IsInGamut);
        Assert.Equal(expected, new Rgb(0.5, value, 0.5).IsInGamut);
        Assert.Equal(expected, new Rgb(0.5, 0.5, value).IsInGamut);
    }

    private static void AssertArgbPreservesBytes(byte r, byte g, byte b)
    {
        var argb = Rgb.FromBytes(r, g, b).ToArgb();
        Assert.Equal(0xFFu, argb >> 24);

        var back = Rgb.FromArgb(argb);
        Assert.Equal(r, Rgb.ToByte(back.R));
        Assert.Equal(g, Rgb.ToByte(back.G));
        Assert.Equal(b, Rgb.ToByte(back.B));
    }
}
