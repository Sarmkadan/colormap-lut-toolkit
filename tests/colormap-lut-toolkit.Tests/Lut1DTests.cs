using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class Lut1DTests
{
    [Theory]
    [InlineData(256)]
    [InlineData(4096)]
    public void ToLut_EndpointsMatchMap(int size)
    {
        var lut = Colormaps.Viridis.ToLut(size);
        Assert.Equal(size, lut.Size);
        Assert.Equal(Colormaps.Viridis.MapArgb(0), lut.Entries[0]);
        Assert.Equal(Colormaps.Viridis.MapArgb(1), lut.Entries[^1]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(70000)]
    public void Constructor_InvalidSize_Throws(int size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Lut1D(Colormaps.Viridis, size));
    }

    [Fact]
    public void ToByteLut_ProducesRgbaBytes()
    {
        var bytes = Colormaps.Viridis.ToByteLut();
        Assert.Equal(256 * 4, bytes.Length);
        var first = Colormaps.Viridis.Map(0);
        Assert.Equal(Rgb.ToByte(first.R), bytes[0]);
        Assert.Equal(Rgb.ToByte(first.G), bytes[1]);
        Assert.Equal(Rgb.ToByte(first.B), bytes[2]);
        Assert.Equal(255, bytes[3]);
    }

    [Fact]
    public void SpanMap_MatchesScalarLookupForEveryLength()
    {
        var lut = Colormaps.Inferno.ToLut(256);
        var rng = new Random(1234);
        for (var n = 0; n < 70; n++)
        {
            var values = Enumerable.Range(0, n).Select(_ => (float)((rng.NextDouble() * 1.4) - 0.2)).ToArray();
            var dest = new uint[n];
            lut.Map(values, dest);
            for (var i = 0; i < n; i++)
            {
                Assert.Equal(lut.Map(values[i]), dest[i]);
            }
        }
    }

    [Fact]
    public void SpanMap_CustomRange_RescalesValues()
    {
        var lut = Colormaps.Viridis.ToLut(256);
        float[] values = [-10f, 0f, 10f, 1000f];
        var dest = new uint[4];
        lut.Map(values, dest, -10f, 10f);
        Assert.Equal(lut.Entries[0], dest[0]);
        Assert.Equal(lut.Map(0.5), dest[1]);
        Assert.Equal(lut.Entries[^1], dest[2]);
        Assert.Equal(lut.Entries[^1], dest[3]);
    }

    [Fact]
    public void SpanMap_NaNAndInfinities_AreHandledInVectorAndScalarPaths()
    {
        var lut = new Lut1D(Colormaps.Viridis, 256) { NanColor = 0x00FF00FFu };
        var values = new float[37];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = (i % 3) switch { 0 => float.NaN, 1 => float.PositiveInfinity, _ => float.NegativeInfinity };
        }

        var dest = new uint[values.Length];
        lut.Map(values, dest);
        for (var i = 0; i < values.Length; i++)
        {
            var expected = (i % 3) switch { 0 => 0x00FF00FFu, 1 => lut.Entries[^1], _ => lut.Entries[0] };
            Assert.Equal(expected, dest[i]);
        }
    }

    [Fact]
    public void SpanMap_InvalidArguments_Throw()
    {
        var lut = Colormaps.Viridis.ToLut();
        Assert.Throws<ArgumentException>(() => lut.Map(new float[4], new uint[3]));
        Assert.Throws<ArgumentException>(() => lut.Map(new float[4], new uint[4], 1f, 1f));
        Assert.Throws<ArgumentException>(() => lut.Map(new float[4], new uint[4], 0f, float.NaN));
    }

    [Fact]
    public void ColormapSpanMap_UsesHighResolutionLut()
    {
        float[] values = [0f, 0.5f, 1f];
        var dest = new uint[3];
        Colormaps.Turbo.Map(values, dest);
        Assert.Equal(4096, Colormaps.Turbo.Lut.Size);
        Assert.Equal(Colormaps.Turbo.MapArgb(0), dest[0]);
        Assert.Equal(Colormaps.Turbo.MapArgb(1), dest[2]);
    }
}
