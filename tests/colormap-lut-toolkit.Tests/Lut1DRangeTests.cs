using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class Lut1DRangeTests
{
    [Fact]
    public void FullFloatRange_MapsZeroToMiddle()
    {
        var lut = Colormaps.Viridis.ToLut(256);
        float[] values = [0f, -float.MaxValue, float.MaxValue];
        var dest = new uint[3];
        lut.Map(values, dest, -float.MaxValue, float.MaxValue);
        Assert.Contains(dest[0], new[] { lut.Entries[127], lut.Entries[128] });
        Assert.Equal(lut.Entries[0], dest[1]);
        Assert.Equal(lut.Entries[^1], dest[2]);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(40)]
    public void FullFloatRange_Infinities_ClampToEnds(int length)
    {
        var lut = Colormaps.Viridis.ToLut(256);
        var values = new float[length];
        for (var i = 0; i < length; i++)
        {
            values[i] = i % 2 == 0 ? float.PositiveInfinity : float.NegativeInfinity;
        }

        var dest = new uint[length];
        lut.Map(values, dest, -float.MaxValue, float.MaxValue);
        for (var i = 0; i < length; i++)
        {
            Assert.Equal(i % 2 == 0 ? lut.Entries[^1] : lut.Entries[0], dest[i]);
        }
    }

    [Fact]
    public void SubnormalRange_DoesNotProduceGarbage()
    {
        var lut = Colormaps.Viridis.ToLut(256);
        float[] values = [0f, 1e-42f, 1f, -1f];
        var dest = new uint[4];
        lut.Map(values, dest, 0f, 1e-42f);
        Assert.Equal(lut.Entries[0], dest[0]);
        Assert.Equal(lut.Entries[^1], dest[1]);
        Assert.Equal(lut.Entries[^1], dest[2]);
        Assert.Equal(lut.Entries[0], dest[3]);
    }

    [Fact]
    public void OrdinaryRange_UnchangedResults()
    {
        var lut = Colormaps.Inferno.ToLut(256);
        const float min = -2.5f;
        const float max = 7.25f;
        var rng = new Random(42);
        var values = Enumerable.Range(0, 100).Select(_ => (float)((rng.NextDouble() * 12.0) - 3.5)).ToArray();

        var dest = new uint[values.Length];
        lut.Map(values, dest, min, max);

        var last = lut.Size - 1;
        var scale = last / (max - min);
        var offset = (-min * scale) + 0.5f;
        for (var i = 0; i < values.Length; i++)
        {
            var s = Math.Clamp((values[i] * scale) + offset, 0f, last);
            Assert.Equal(lut.Entries[(int)s], dest[i]);
        }
    }
}
