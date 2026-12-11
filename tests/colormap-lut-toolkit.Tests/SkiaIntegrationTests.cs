using ColormapLutToolkit;
using ColormapLutToolkit.Skia;
using SkiaSharp;

namespace ColormapLutToolkit.Tests;

public class SkiaIntegrationTests
{
    [Fact]
    public void ToSkiaShader_RendersGradientMatchingColormap()
    {
        using var bitmap = new SKBitmap(256, 4);
        using (var canvas = new SKCanvas(bitmap))
        using (var shader = Colormaps.Viridis.ToSkiaShader(SKRect.Create(0, 0, 256, 4)))
        using (var paint = new SKPaint { Shader = shader })
        {
            canvas.DrawRect(0, 0, 256, 4, paint);
        }

        AssertClose(Colormaps.Viridis.Map(0.5 / 256), bitmap.GetPixel(0, 2));
        AssertClose(Colormaps.Viridis.Map(128.5 / 256), bitmap.GetPixel(128, 2));
        AssertClose(Colormaps.Viridis.Map(255.5 / 256), bitmap.GetPixel(255, 2));
    }

    [Fact]
    public void ToSkiaBitmap_WritesMappedPixels()
    {
        float[] values = [0f, 1f, 0.5f, float.NaN];
        using var bitmap = Colormaps.Magma.ToSkiaBitmap(values, 2);
        Assert.Equal(2, bitmap.Height);
        Assert.Equal(new SKColor(Colormaps.Magma.Lut.Map(0)), bitmap.GetPixel(0, 0));
        Assert.Equal(new SKColor(Colormaps.Magma.Lut.Map(1)), bitmap.GetPixel(1, 0));
        Assert.Equal(0, bitmap.GetPixel(1, 1).Alpha);
    }

    [Fact]
    public void ToSkiaBitmap_RaggedInput_Throws()
    {
        Assert.Throws<ArgumentException>(() => Colormaps.Magma.ToSkiaBitmap(new float[5], 2));
    }

    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(2f, 1f)]
    [InlineData(float.NaN, 1f)]
    [InlineData(0f, float.PositiveInfinity)]
    public void ToSkiaBitmap_InvalidRange_ThrowsArgumentException(float min, float max)
    {
        float[] values = [0.5f];
        var ex = Assert.Throws<ArgumentException>(() => Colormaps.Magma.ToSkiaBitmap(values, 1, min, max));
        Assert.Equal("max", ex.ParamName);
    }

    [Fact]
    public void ToSkiaBitmap_DoesNotAllocateManagedPixelBuffer()
    {
        var values = new float[512 * 512];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = i / (float)values.Length;
        }

        // Warm up so one-time setup (LUT construction, JIT) is not measured.
        Colormaps.Viridis.ToSkiaBitmap(values, 512).Dispose();

        var before = GC.GetAllocatedBytesForCurrentThread();
        using var bitmap = Colormaps.Viridis.ToSkiaBitmap(values, 512);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(allocated < 512 * 512, $"Allocated {allocated} managed bytes.");
    }

    [Fact]
    public void ToSkiaBitmap_LargeImage_MatchesLut()
    {
        const int width = 300;
        const int height = 200;
        var values = new float[width * height];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = i / (float)values.Length;
        }

        using var bitmap = Colormaps.Viridis.ToSkiaBitmap(values, width);
        Assert.Equal(height, bitmap.Height);

        (int x, int y)[] points = [(0, 0), (299, 0), (150, 100), (7, 199), (288, 57)];
        foreach (var (x, y) in points)
        {
            var value = values[y * width + x];
            Assert.Equal(new SKColor(Colormaps.Viridis.Lut.Map(value)), bitmap.GetPixel(x, y));
        }
    }

    private static void AssertClose(Rgb expected, SKColor actual)
    {
        Assert.InRange(Math.Abs(Rgb.ToByte(expected.R) - actual.Red), 0, 3);
        Assert.InRange(Math.Abs(Rgb.ToByte(expected.G) - actual.Green), 0, 3);
        Assert.InRange(Math.Abs(Rgb.ToByte(expected.B) - actual.Blue), 0, 3);
    }
}
