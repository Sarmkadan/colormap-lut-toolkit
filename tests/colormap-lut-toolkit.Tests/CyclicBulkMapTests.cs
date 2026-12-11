using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class CyclicBulkMapTests
{
    [Fact]
    public void PhaseCyclic_BulkMap_WrapsLikeScalar()
    {
        float[] values = [-0.25f, 0.25f, 1.25f, 2.75f];
        var destination = new uint[values.Length];
        Colormaps.PhaseCyclic.Map(values, destination);

        Assert.Equal(Colormaps.PhaseCyclic.Lut.Map(0.75), destination[0]);
        Assert.Equal(Colormaps.PhaseCyclic.Lut.Map(0.25), destination[1]);
        Assert.Equal(Colormaps.PhaseCyclic.Lut.Map(0.25), destination[2]);
        Assert.Equal(Colormaps.PhaseCyclic.Lut.Map(0.75), destination[3]);
    }

    [Fact]
    public void PhaseCyclic_BulkMap_CustomRange_Wraps()
    {
        float[] values = [3 * MathF.PI / 2, -MathF.PI / 2];
        var destination = new uint[values.Length];
        Colormaps.PhaseCyclic.Map(values, destination, -MathF.PI, MathF.PI);

        Assert.Equal(destination[1], destination[0]);
    }

    [Fact]
    public void PhaseCyclic_BulkMap_Nan_UsesNanColor()
    {
        float[] values = [float.NaN];
        var destination = new uint[1];
        Colormaps.PhaseCyclic.Map(values, destination);

        Assert.Equal(Colormaps.PhaseCyclic.Lut.NanColor, destination[0]);
    }

    [Fact]
    public void Viridis_BulkMap_StillClamps()
    {
        var viridis = Colormaps.Viridis;
        float[] values = [1.25f];
        var destination = new uint[1];
        viridis.Map(values, destination);

        Assert.Equal(viridis.Lut.Entries[viridis.Lut.Size - 1], destination[0]);
    }

    [Fact]
    public void PhaseCyclic_BulkMap_LongSpan_CrossesChunkBoundary()
    {
        // Multiples of 1/16 are exact in both float and double, so the LUT index never sits on a rounding tie.
        var values = new float[1000];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = (i * 0.0625f) - 31f;
        }

        var destination = new uint[values.Length];
        Colormaps.PhaseCyclic.Map(values, destination);

        for (var i = 0; i < values.Length; i++)
        {
            double wrapped = values[i];
            wrapped -= Math.Floor(wrapped);
            Assert.Equal(Colormaps.PhaseCyclic.Lut.Map(wrapped), destination[i]);
        }
    }

    [Fact]
    public void PhaseCyclic_BulkMap_ShortDestination_Throws()
    {
        float[] values = [0.1f, 0.2f];
        var destination = new uint[1];

        Assert.Throws<ArgumentException>(() => Colormaps.PhaseCyclic.Map(values, destination));
    }

    [Fact]
    public void PhaseCyclic_BulkMap_InvalidRange_ThrowsEvenForEmptyInput()
    {
        Assert.Throws<ArgumentException>(() =>
            Colormaps.PhaseCyclic.Map(ReadOnlySpan<float>.Empty, Span<uint>.Empty, 1f, 1f));
        Assert.Throws<ArgumentException>(() =>
            Colormaps.PhaseCyclic.Map(ReadOnlySpan<float>.Empty, Span<uint>.Empty, 0f, float.NaN));
    }
}
