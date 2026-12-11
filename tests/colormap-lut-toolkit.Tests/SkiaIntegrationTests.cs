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
    public void ToSkiaShader_RepeatTileMode_RepeatsHorizontally()
    {
        using var bitmap = new SKBitmap(300, 4);
        using (var canvas = new SKCanvas(bitmap))
        using (var shader = Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(100, 0), 256, SKShaderTileMode.Repeat))
        using (var paint = new SKPaint { Shader = shader })
        {
            canvas.DrawRect(0, 0, 300, 4, paint);
        }

        // Period is 100 px: x = 50 and x = 150 and x = 250 all sample t = 0.505; x = 199 samples t = 0.995.
        AssertClose(Colormaps.Viridis.Map(50.5 / 100), bitmap.GetPixel(50, 2));
        AssertClose(Colormaps.Viridis.Map(50.5 / 100), bitmap.GetPixel(150, 2));
        AssertClose(Colormaps.Viridis.Map(50.5 / 100), bitmap.GetPixel(250, 2));
        AssertClose(Colormaps.Viridis.Map(99.5 / 100), bitmap.GetPixel(99, 2));
        AssertClose(Colormaps.Viridis.Map(99.5 / 100), bitmap.GetPixel(199, 2));
    }

    [Fact]
    public void ToSkiaShader_RepeatTileMode_RepeatsVertically()
    {
        using var bitmap = new SKBitmap(4, 300);
        using (var canvas = new SKCanvas(bitmap))
        using (var shader = Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(0, 100), 256, SKShaderTileMode.Repeat))
        using (var paint = new SKPaint { Shader = shader })
        {
            canvas.DrawRect(0, 0, 4, 300, paint);
        }

        // Period is 100 px along y: y = 50, 150 and 250 all sample t = 0.505; y = 199 samples t = 0.995.
        AssertClose(Colormaps.Viridis.Map(50.5 / 100), bitmap.GetPixel(1, 50));
        AssertClose(Colormaps.Viridis.Map(50.5 / 100), bitmap.GetPixel(1, 150));
        AssertClose(Colormaps.Viridis.Map(50.5 / 100), bitmap.GetPixel(1, 250));
        AssertClose(Colormaps.Viridis.Map(99.5 / 100), bitmap.GetPixel(1, 199));
    }

    [Fact]
    public void ToSkiaBitmap_NonZeroRange_MapsRelativeToMinAndMax()
    {
        float[] values = [10f, 20f, 15f, 12.5f];
        using var bitmap = Colormaps.Viridis.ToSkiaBitmap(values, 2, 10f, 20f);

        AssertClose(Colormaps.Viridis.Map(0), bitmap.GetPixel(0, 0));
        AssertClose(Colormaps.Viridis.Map(1), bitmap.GetPixel(1, 0));
        AssertClose(Colormaps.Viridis.Map(0.5), bitmap.GetPixel(0, 1));
        AssertClose(Colormaps.Viridis.Map(0.25), bitmap.GetPixel(1, 1));
    }

    [Theory]
    [InlineData(1025)]
    [InlineData(int.MaxValue)]
    public void ToSkiaShader_StopsAboveLimit_ThrowsArgumentOutOfRange(int stops)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(1, 0), stops));
        Assert.Equal("stops", ex.ParamName);
    }

    [Fact]
    public void ToSkiaShader_StopsAtLimit_Succeeds()
    {
        using var shader = Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(1, 0), 1024);
        Assert.NotNull(shader);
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
