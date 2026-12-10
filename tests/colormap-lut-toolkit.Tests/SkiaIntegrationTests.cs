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

    private static void AssertClose(Rgb expected, SKColor actual)
    {
        Assert.InRange(Math.Abs(Rgb.ToByte(expected.R) - actual.Red), 0, 3);
        Assert.InRange(Math.Abs(Rgb.ToByte(expected.G) - actual.Green), 0, 3);
        Assert.InRange(Math.Abs(Rgb.ToByte(expected.B) - actual.Blue), 0, 3);
    }
}
