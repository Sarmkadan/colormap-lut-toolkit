using ColormapLutToolkit;
using ColormapLutToolkit.Skia;
using SkiaSharp;

namespace ColormapLutToolkit.Tests;

public class SkiaShaderBehaviourTests
{
    private const int RowWidth = 64;

    [Fact]
    public void ToSkiaShader_StopsBoundaries()
    {
        using (Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(1, 0), 2))
        using (Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(1, 0), 1024))
        {
        }

        var low = Assert.Throws<ArgumentOutOfRangeException>(() =>
            Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(1, 0), 1));
        Assert.Equal("stops", low.ParamName);

        var high = Assert.Throws<ArgumentOutOfRangeException>(() =>
            Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(1, 0), 1025));
        Assert.Equal("stops", high.ParamName);
    }

    [Fact]
    public void ToSkiaShader_NullColormap_Throws()
    {
        Colormap? colormap = null;
        var ex = Assert.Throws<ArgumentNullException>(() =>
            colormap!.ToSkiaShader(new SKPoint(0, 0), new SKPoint(1, 0)));
        Assert.Equal("colormap", ex.ParamName);
    }

    [Fact]
    public void ToSkiaShader_TwoStops_RendersLinearBlendNotMap()
    {
        // With two stops the gradient is a straight RGB interpolation between the map's ends,
        // not a reproduction of the map's curve, so the midpoint is the blend and not Map(0.5).
        using var shader = Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(RowWidth, 0), 2);
        var row = RenderRow(shader);

        var start = Colormaps.Viridis.Map(0);
        var end = Colormaps.Viridis.Map(1);
        AssertColorNear(start, row[0]);
        AssertColorNear(end, row[RowWidth - 1]);
        AssertColorNear(Lerp(start, end, 0.5), row[RowWidth / 2]);
    }

    [Fact]
    public void ToSkiaShader_ClampTile_ExtendsEndColours()
    {
        using var shader = Colormaps.Viridis.ToSkiaShader(new SKPoint(16, 0), new SKPoint(48, 0), 256, SKShaderTileMode.Clamp);
        var row = RenderRow(shader);

        AssertColorNear(Colormaps.Viridis.Map(0), row[0]);
        AssertColorNear(Colormaps.Viridis.Map(1), row[RowWidth - 1]);
    }

    [Fact]
    public void ToSkiaShader_RepeatTile_RepeatsStart()
    {
        // Gradient spans x 0..16, so pixel 16 (centre 16.5) is the first pixel past the end and
        // samples t = 0.5 / 16 of the repeated gradient, i.e. just after the start colour.
        using var shader = Colormaps.Viridis.ToSkiaShader(new SKPoint(0, 0), new SKPoint(16, 0), 256, SKShaderTileMode.Repeat);
        var row = RenderRow(shader);

        AssertColorNear(Colormaps.Viridis.Map(0.5 / 16), row[16]);
        Assert.True(ColorDistance(row[16], Colormaps.Viridis.Map(0)) < ColorDistance(row[16], Colormaps.Viridis.Map(1)));
    }

    [Fact]
    public void ToSkiaShader_RectOverload_SpansLeftToRight()
    {
        using var shader = Colormaps.Viridis.ToSkiaShader(SKRect.Create(0, 0, RowWidth, 1));
        var row = RenderRow(shader);

        AssertColorNear(Colormaps.Viridis.Map(0.5 / RowWidth), row[0]);
        AssertColorNear(Colormaps.Viridis.Map(63.5 / RowWidth), row[RowWidth - 1]);
    }

    [Fact]
    public void ToSkiaBitmap_WidthZero_Throws()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            Colormaps.Viridis.ToSkiaBitmap(new float[4], 0));
        Assert.Equal("width", ex.ParamName);
    }

    [Fact]
    public void ToSkiaBitmap_EmptyValues_Throws()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            Colormaps.Viridis.ToSkiaBitmap(Array.Empty<float>(), 2));
        Assert.Equal("values", ex.ParamName);
    }

    [Fact]
    public void ToSkiaBitmap_RangeAndNaN()
    {
        float[] values = [float.NaN, 0f, 1f];
        using var bitmap = Colormaps.Viridis.ToSkiaBitmap(values, 3, 0f, 1f);

        Assert.Equal(0, bitmap.GetPixel(0, 0).Alpha);
        AssertColorNear(Colormaps.Viridis.Map(0), bitmap.GetPixel(1, 0));
        AssertColorNear(Colormaps.Viridis.Map(1), bitmap.GetPixel(2, 0));
    }

    [Fact]
    public void ToSkiaBitmap_Dimensions()
    {
        float[] values = new float[12];
        using var bitmap = Colormaps.Viridis.ToSkiaBitmap(values, 4);

        Assert.Equal(4, bitmap.Width);
        Assert.Equal(3, bitmap.Height);
        Assert.Equal(SKColorType.Bgra8888, bitmap.ColorType);
        Assert.Equal(SKAlphaType.Unpremul, bitmap.AlphaType);
    }

    /// <summary>Draws the shader across a 64x1 surface and returns the pixel row.</summary>
    private static SKColor[] RenderRow(SKShader shader)
    {
        using var surface = SKSurface.Create(new SKImageInfo(RowWidth, 1));
        using (var paint = new SKPaint { Shader = shader })
        {
            surface.Canvas.DrawRect(0, 0, RowWidth, 1, paint);
        }

        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);
        var row = new SKColor[RowWidth];
        for (var x = 0; x < RowWidth; x++)
        {
            row[x] = bitmap.GetPixel(x, 0);
        }

        return row;
    }

    private static Rgb Lerp(Rgb a, Rgb b, double t) =>
        new(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);

    private static int ColorDistance(SKColor actual, Rgb expected) =>
        Math.Abs(Rgb.ToByte(expected.R) - actual.Red)
        + Math.Abs(Rgb.ToByte(expected.G) - actual.Green)
        + Math.Abs(Rgb.ToByte(expected.B) - actual.Blue);

    private static void AssertColorNear(Rgb expected, SKColor actual, int tolerance = 2)
    {
        Assert.Equal(255, actual.Alpha);
        Assert.InRange(Math.Abs(Rgb.ToByte(expected.R) - actual.Red), 0, tolerance);
        Assert.InRange(Math.Abs(Rgb.ToByte(expected.G) - actual.Green), 0, tolerance);
        Assert.InRange(Math.Abs(Rgb.ToByte(expected.B) - actual.Blue), 0, tolerance);
    }
}
