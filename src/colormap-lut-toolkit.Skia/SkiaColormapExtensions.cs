using SkiaSharp;

namespace ColormapLutToolkit.Skia;

/// <summary>
/// SkiaSharp integration for <see cref="Colormap"/> and <see cref="Lut1D"/>.
/// </summary>
public static class SkiaColormapExtensions
{
    /// <summary>
    /// Creates a linear-gradient shader that reproduces the colormap between two points.
    /// </summary>
    /// <param name="colormap">The colormap.</param>
    /// <param name="start">Point where the map value is 0.</param>
    /// <param name="end">Point where the map value is 1.</param>
    /// <param name="stops">Number of gradient stops sampled from the map (2 to 1024).</param>
    /// <param name="tileMode">How to extend the gradient beyond the end points.</param>
    public static SKShader ToSkiaShader(this Colormap colormap, SKPoint start, SKPoint end, int stops = 256, SKShaderTileMode tileMode = SKShaderTileMode.Clamp)
    {
        ArgumentNullException.ThrowIfNull(colormap);
        ArgumentOutOfRangeException.ThrowIfLessThan(stops, 2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stops, 1024);

        var colors = new SKColor[stops];
        var positions = new float[stops];
        var samples = colormap.Sample(stops);
        for (var i = 0; i < stops; i++)
        {
            colors[i] = new SKColor(samples[i].ToArgb());
            positions[i] = i / (float)(stops - 1);
        }

        return SKShader.CreateLinearGradient(start, end, colors, positions, tileMode);
    }

    /// <summary>
    /// Creates a horizontal shader spanning <paramref name="rect"/> from left (0) to right (1).
    /// </summary>
    public static SKShader ToSkiaShader(this Colormap colormap, SKRect rect, int stops = 256) =>
        colormap.ToSkiaShader(new SKPoint(rect.Left, rect.MidY), new SKPoint(rect.Right, rect.MidY), stops);

    /// <summary>
    /// Renders scalar data into a bitmap of the given width using the colormap's SIMD bulk mapping.
    /// </summary>
    /// <param name="colormap">The colormap.</param>
    /// <param name="values">Row-major scalar data; its length must be a multiple of <paramref name="width"/>.</param>
    /// <param name="width">Image width in pixels.</param>
    /// <param name="min">Value mapped to the start of the colormap.</param>
    /// <param name="max">Value mapped to the end of the colormap.</param>
    public static SKBitmap ToSkiaBitmap(this Colormap colormap, ReadOnlySpan<float> values, int width, float min = 0f, float max = 1f)
    {
        ArgumentNullException.ThrowIfNull(colormap);
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        if (values.Length == 0 || values.Length % width != 0)
        {
            throw new ArgumentException("Value count must be a positive multiple of width.", nameof(values));
        }

        if (!float.IsFinite(min) || !float.IsFinite(max) || max <= min)
        {
            throw new ArgumentException("The value range must be finite with max > min.", nameof(max));
        }

        var height = values.Length / width;
        var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        try
        {
            var span = bitmap.GetPixelSpan();
            if (span.Length != (long)values.Length * 4)
            {
                throw new InvalidOperationException($"Could not allocate a {width}x{height} bitmap.");
            }

            if (BitConverter.IsLittleEndian)
            {
                // 0xAARRGGBB as a little-endian uint is the BGRA byte order of Bgra8888.
                colormap.Map(values, System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(span), min, max);
            }
            else
            {
                var argb = new uint[values.Length];
                colormap.Map(values, argb, min, max);
                for (var i = 0; i < argb.Length; i++)
                {
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(i * 4), argb[i]);
                }
            }

            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }
}
