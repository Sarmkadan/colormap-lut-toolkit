# colormap-lut-toolkit

Scientifically correct colormaps for .NET - viridis, cividis, turbo, diverging and cyclic maps - with perceptual-uniformity checks and colour-vision-deficiency (CVD) simulation. For anyone rendering heatmaps, spectrograms or depth maps.

## What

- **Built-in maps:** `viridis`, `plasma`, `magma`, `inferno`, `cividis`, `turbo`, `coolwarm`, `bwr-ok` (diverging), `phase-cyclic` (constant-lightness hue wheel), `gray`.
- **Custom maps** from control points, interpolated in OKLab with chroma-reducing gamut mapping.
- **LUTs:** `Lut1D` with 256, 4096 or any size up to 65536 entries; RGBA8 byte tables for GPU textures.
- **Bulk mapping:** `Map(ReadOnlySpan<float>, Span<uint>)` with a `System.Numerics.Vector<T>` path, value range rescaling and NaN handling.
- **Colour spaces:** sRGB, linear RGB, CIE XYZ, OKLab, CAM02-UCS (CIECAM02 with matplotlib/colorspacious viewing conditions).
- **CVD simulation:** protan, deutan, tritan via the Machado et al. (2009) matrices, with adjustable severity.
- **Uniformity analysis:** lightness monotonicity (sequential and diverging criteria), delta-E' step statistics, cyclic endpoint closure. The `samples` argument is limited to 3 to `UniformityAnalyzer.MaxSamples` (65536); larger values throw `ArgumentOutOfRangeException`.
- **SkiaSharp:** `ToSkiaShader()` and `ToSkiaBitmap()` in the `ColormapLutToolkit.Skia` package.

## Why

Rainbow maps like `jet` invent edges that are not in the data and become unreadable for about 8% of men. The good maps exist, but in .NET they are usually copied as hard-coded tables without any way to check them. This library gives you the maps plus the tools to verify them: how lightness behaves, how even the steps are, and what a protanope actually sees.

## Install

```bash
dotnet add package ColormapLutToolkit
dotnet add package ColormapLutToolkit.Skia   # optional SkiaSharp integration
```

Targets .NET 10. The core package has no dependencies.

## Quick start

```csharp
using ColormapLutToolkit;

Rgb c = Colormaps.Viridis.Map(0.42);
uint argb = Colormaps.Turbo.MapArgb(0.9);           // 0xAARRGGBB

// Bulk: a spectrogram frame in dB to pixels
float[] db = GetFrame();
uint[] pixels = new uint[db.Length];
Colormaps.Magma.Map(db, pixels, min: -90f, max: 0f);

// GPU texture
byte[] rgba = Colormaps.Cividis.ToByteLut(256);

// Custom map in OKLab
var ice = ControlPointColormap.FromHex("ice", ColormapKind.Sequential, "#04082e", "#3a6fb0", "#e8f6ff");

// Lookup by name (suffix _r reverses)
var map = ColormapRegistry.Default.Get("viridis_r");

// Check it
var report = UniformityAnalyzer.Analyze(ice);
Console.WriteLine($"{report.IsLightnessMonotonic} {report.DeltaECoefficientOfVariation:F2}");

// What does a deuteranope see?
var seen = CvdSimulator.Simulate(Colormaps.Turbo, CvdType.Deutan);
```

SkiaSharp:

```csharp
using ColormapLutToolkit.Skia;

using var shader = Colormaps.Viridis.ToSkiaShader(new SKRect(0, 0, 512, 32));
using var paint = new SKPaint { Shader = shader };
canvas.DrawRect(0, 0, 512, 32, paint);
```

## Sample

`samples/SwatchSheet` renders every built-in map with protan/deutan/tritan simulations and uniformity stats into a PNG:

```bash
dotnet run --project samples/SwatchSheet -- swatches.png
```

## Accuracy notes

- `viridis` and `plasma` use 6th-degree polynomial fits of the matplotlib tables (max error about 1-2%); `turbo` uses Google's official polynomial approximation.
- `magma`, `inferno` and `cividis` are control-point approximations interpolated in OKLab (17 points for magma and inferno).
- CVD severities between 0 and 1 blend linearly between identity and the full dichromat matrix rather than using Machado's per-severity tables.

## Roadmap

- Exact 256-entry tables for the matplotlib maps alongside the polynomial fits
- Machado per-severity matrices (0.1 steps) and Brettel/Vienot tritan model
- More maps: CET/Crameri (batlow, roma, vik), twilight, Kindlmann
- Diverging maps with explicit centre value (`TwoSlopeNorm`-style mapping)
- Map optimiser that equalises delta-E' steps of custom maps
- AVX2 gather path and linear interpolation between LUT entries
- Log and symmetric-log value normalisation

## License

MIT - see [LICENSE](LICENSE).
