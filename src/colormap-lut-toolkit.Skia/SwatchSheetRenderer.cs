using System.Globalization;
using SkiaSharp;

namespace ColormapLutToolkit.Skia;

/// <summary>
/// Renders colormaps as a swatch sheet: one row per map, with normal-vision and protan/deutan/tritan
/// simulated columns and a uniformity summary under each name.
/// </summary>
public static class SwatchSheetRenderer
{
    private const int LabelWidth = 260;
    private const int SwatchWidth = 512;
    private const int ColumnGap = 12;
    private const int RowHeight = 36;
    private const int Padding = 16;

    /// <summary>
    /// Renders the sheet into a new in-memory image. Each row is 36 px tall and each swatch column is 256 px wide.
    /// </summary>
    /// <param name="maps">Maps to draw as rows, in order. Null means <see cref="Colormaps.All"/>.</param>
    /// <returns>The rendered image. The caller owns it and must dispose it. Nothing is written to disk.</returns>
    public static SKImage Render(IReadOnlyList<Colormap>? maps = null)
    {
        maps ??= Colormaps.All;
        CvdType?[] variants = [null, CvdType.Protan, CvdType.Deutan, CvdType.Tritan];

        var width = (Padding * 2) + LabelWidth + (variants.Length * (SwatchWidth / 2)) + ((variants.Length - 1) * ColumnGap);
        var height = (Padding * 2) + 28 + (maps.Count * (RowHeight + 8));

        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        using var font = new SKFont(SKTypeface.Default, 13);
        using var smallFont = new SKFont(SKTypeface.Default, 10);
        using var textPaint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var greyPaint = new SKPaint { Color = new SKColor(0xFF666666), IsAntialias = true };

        var x0 = Padding + LabelWidth;
        for (var v = 0; v < variants.Length; v++)
        {
            var title = variants[v]?.ToString() ?? "Normal vision";
            canvas.DrawText(title, x0 + (v * ((SwatchWidth / 2) + ColumnGap)), Padding + 14, SKTextAlign.Left, font, textPaint);
        }

        var y = Padding + 28;
        foreach (var map in maps)
        {
            var report = UniformityAnalyzer.Analyze(map);
            canvas.DrawText(map.Name, Padding, y + 15, SKTextAlign.Left, font, textPaint);
            var stats = string.Create(
                CultureInfo.InvariantCulture,
                $"{map.Kind}, J' {report.LightnessRange:F0}, dE cv {report.DeltaECoefficientOfVariation:F2}{(report.IsLightnessMonotonic ? ", monotonic" : string.Empty)}");
            canvas.DrawText(stats, Padding, y + 30, SKTextAlign.Left, smallFont, greyPaint);

            for (var v = 0; v < variants.Length; v++)
            {
                var shown = variants[v] is { } type ? CvdSimulator.Simulate(map, type) : map;
                var rect = SKRect.Create(x0 + (v * ((SwatchWidth / 2) + ColumnGap)), y, SwatchWidth / 2, RowHeight);
                using var shader = shown.ToSkiaShader(rect);
                using var paint = new SKPaint { Shader = shader };
                canvas.DrawRect(rect, paint);
            }

            y += RowHeight + 8;
        }

        return surface.Snapshot();
    }
}
