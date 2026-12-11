using ColormapLutToolkit;
using ColormapLutToolkit.Skia;
using SkiaSharp;

namespace ColormapLutToolkit.Tests;

public class SwatchSheetRendererTests
{
    // Layout constants mirror SwatchSheetRenderer; text pixels are never compared.
    private const int Padding = 16;
    private const int LabelWidth = 260;
    private const int ColumnWidth = 256;
    private const int ColumnGap = 12;
    private const int HeaderHeight = 28;
    private const int RowHeight = 36;
    private const int RowPitch = RowHeight + 8;
    private const int ImageWidth = (Padding * 2) + LabelWidth + (4 * ColumnWidth) + (3 * ColumnGap);

    private static readonly CvdType?[] Variants = [null, CvdType.Protan, CvdType.Deutan, CvdType.Tritan];

    [Fact]
    public void Render_DefaultMaps_HasLayoutDimensions()
    {
        using var image = SwatchSheetRenderer.Render();

        Assert.Equal(ImageWidth, image.Width);
        Assert.Equal((Padding * 2) + HeaderHeight + (Colormaps.All.Count * RowPitch), image.Height);
    }

    [Fact]
    public void Render_ExplicitMaps_HeightFollowsRowCount()
    {
        using var image = SwatchSheetRenderer.Render([Colormaps.Viridis, Colormaps.Magma]);

        Assert.Equal(ImageWidth, image.Width);
        Assert.Equal((Padding * 2) + HeaderHeight + (2 * RowPitch), image.Height);
    }

    [Fact]
    public void Render_SwatchPixels_MatchMapAndCvdSimulation()
    {
        var maps = Colormaps.All;
        using var image = SwatchSheetRenderer.Render(maps);
        using var bitmap = SKBitmap.FromImage(image);

        for (var row = 0; row < maps.Count; row++)
        {
            var map = maps[row];
            var top = Padding + HeaderHeight + (row * RowPitch);
            for (var v = 0; v < Variants.Length; v++)
            {
                var expectedMap = Variants[v] is { } type ? CvdSimulator.Simulate(map, type) : map;
                var left = Padding + LabelWidth + (v * (ColumnWidth + ColumnGap));

                foreach (var x in new[] { left + 1, left + 128, left + 254 })
                {
                    // Pixel centre lies at (x + 0.5 - left) / width along the swatch.
                    var t = (x + 0.5 - left) / ColumnWidth;
                    var actual = bitmap.GetPixel(x, top + (RowHeight / 2));
                    AssertClose(expectedMap.Map(t), actual, $"{map.Name} variant={Variants[v]?.ToString() ?? "Normal"} t={t:F3}");
                }
            }
        }
    }

    private static void AssertClose(Rgb expected, SKColor actual, string context)
    {
        var diff = (
            R: Math.Abs(Rgb.ToByte(expected.R) - actual.Red),
            G: Math.Abs(Rgb.ToByte(expected.G) - actual.Green),
            B: Math.Abs(Rgb.ToByte(expected.B) - actual.Blue));
        Assert.True(diff.R <= 3 && diff.G <= 3 && diff.B <= 3,
            $"{context}: expected {Rgb.ToByte(expected.R)},{Rgb.ToByte(expected.G)},{Rgb.ToByte(expected.B)} got {actual.Red},{actual.Green},{actual.Blue}");
    }
}
