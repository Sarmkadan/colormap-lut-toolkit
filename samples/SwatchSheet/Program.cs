using ColormapLutToolkit.Skia;
using SkiaSharp;

// Renders every built-in colormap as a swatch row, followed by protan/deutan/tritan simulations
// and a uniformity summary, into a single PNG.
var output = args.Length > 0 ? args[0] : "swatches.png";

using var image = SwatchSheetRenderer.Render();
using var data = image.Encode(SKEncodedImageFormat.Png, 100);
using (var stream = File.Create(output))
{
    data.SaveTo(stream);
}

Console.WriteLine($"Wrote {Path.GetFullPath(output)} ({image.Width}x{image.Height})");
