using System.Globalization;
using ColormapLutToolkit;
using ColormapLutToolkit.Skia;
using SkiaSharp;

// Renders every built-in colormap as a swatch row, followed by protan/deutan/tritan simulations
// and a uniformity summary, into a single PNG.
var output = args.Length > 0 ? args[0] : "swatches.png";

const int labelWidth = 260;
const int swatchWidth = 512;
const int columnGap = 12;
const int rowHeight = 36;
const int padding = 16;
CvdType?[] variants = [null, CvdType.Protan, CvdType.Deutan, CvdType.Tritan];

var maps = Colormaps.All;
var width = (padding * 2) + labelWidth + (variants.Length * (swatchWidth / 2)) + ((variants.Length - 1) * columnGap);
var height = (padding * 2) + 28 + (maps.Count * (rowHeight + 8));

using var surface = SKSurface.Create(new SKImageInfo(width, height));
var canvas = surface.Canvas;
canvas.Clear(SKColors.White);

using var font = new SKFont(SKTypeface.Default, 13);
using var smallFont = new SKFont(SKTypeface.Default, 10);
using var textPaint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
using var greyPaint = new SKPaint { Color = new SKColor(0xFF666666), IsAntialias = true };

var x0 = padding + labelWidth;
for (var v = 0; v < variants.Length; v++)
{
    var title = variants[v]?.ToString() ?? "Normal vision";
    canvas.DrawText(title, x0 + (v * ((swatchWidth / 2) + columnGap)), padding + 14, SKTextAlign.Left, font, textPaint);
}

var y = padding + 28;
foreach (var map in maps)
{
    var report = UniformityAnalyzer.Analyze(map);
    canvas.DrawText(map.Name, padding, y + 15, SKTextAlign.Left, font, textPaint);
    var stats = string.Create(
        CultureInfo.InvariantCulture,
        $"{map.Kind}, J' {report.LightnessRange:F0}, dE cv {report.DeltaECoefficientOfVariation:F2}{(report.IsLightnessMonotonic ? ", monotonic" : string.Empty)}");
    canvas.DrawText(stats, padding, y + 30, SKTextAlign.Left, smallFont, greyPaint);

    for (var v = 0; v < variants.Length; v++)
    {
        var shown = variants[v] is { } type ? CvdSimulator.Simulate(map, type) : map;
        var rect = SKRect.Create(x0 + (v * ((swatchWidth / 2) + columnGap)), y, swatchWidth / 2, rowHeight);
        using var shader = shown.ToSkiaShader(rect);
        using var paint = new SKPaint { Shader = shader };
        canvas.DrawRect(rect, paint);
    }

    y += rowHeight + 8;
}

using var image = surface.Snapshot();
using var data = image.Encode(SKEncodedImageFormat.Png, 100);
using (var stream = File.Create(output))
{
    data.SaveTo(stream);
}

Console.WriteLine($"Wrote {Path.GetFullPath(output)} ({width}x{height})");
