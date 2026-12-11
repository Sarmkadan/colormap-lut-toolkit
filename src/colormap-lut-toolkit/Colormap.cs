namespace ColormapLutToolkit;

/// <summary>
/// A continuous mapping from a scalar in [0, 1] to an sRGB colour.
/// </summary>
public abstract class Colormap
{
    /// <summary>
    /// Default number of entries used for the cached LUT behind the span-based <see cref="Map(ReadOnlySpan{float}, Span{uint}, float, float)"/>.
    /// </summary>
    public const int DefaultLutSize = 4096;

    private const int BulkChunkSize = 256;

    private Lut1D? _lut;
    private Colormap? _reversed;

    /// <summary>
    /// Initializes a new instance of the <see cref="Colormap"/> class.
    /// </summary>
    protected Colormap(string name, ColormapKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        Kind = kind;
    }

    /// <summary>
    /// Gets the colormap name used for registry lookups.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the kind of the colormap.
    /// </summary>
    public ColormapKind Kind { get; }

    /// <summary>
    /// Gets a cached 4096-entry LUT used by bulk mapping.
    /// </summary>
    /// <remarks>
    /// Built on first access and thread-safe. Concurrent first callers may each build a table, but only one is retained and all callers receive it.
    /// </remarks>
    public Lut1D Lut
    {
        get
        {
            var lut = Volatile.Read(ref _lut);
            if (lut is not null)
            {
                return lut;
            }

            var built = new Lut1D(this, DefaultLutSize);
            return Interlocked.CompareExchange(ref _lut, built, null) ?? built;
        }
    }

    /// <summary>
    /// Maps a value to a colour. Values outside [0, 1] are clamped (or wrapped for cyclic maps); NaN maps to black.
    /// </summary>
    public Rgb Map(double t)
    {
        if (double.IsNaN(t))
        {
            return new Rgb(0, 0, 0);
        }

        if (Kind == ColormapKind.Cyclic && double.IsFinite(t))
        {
            t -= Math.Floor(t);
        }
        else
        {
            t = Math.Clamp(t, 0, 1);
        }

        return Evaluate(t).Clamp();
    }

    /// <summary>
    /// Maps a value to a packed 0xAARRGGBB colour.
    /// </summary>
    public uint MapArgb(double t) => Map(t).ToArgb();

    /// <summary>
    /// Maps a span of values in [<paramref name="min"/>, <paramref name="max"/>] to packed 0xAARRGGBB colours using a SIMD path over the cached LUT.
    /// NaN values map to fully transparent black. Cyclic maps wrap finite values with the same rule as <see cref="Map(double)"/>; non-cyclic maps clamp.
    /// </summary>
    /// <exception cref="ArgumentException">The destination is shorter than the source, or the range is empty or not finite.</exception>
    public void Map(ReadOnlySpan<float> values, Span<uint> destination, float min = 0f, float max = 1f)
    {
        if (Kind != ColormapKind.Cyclic)
        {
            Lut.Map(values, destination, min, max);
            return;
        }

        if (destination.Length < values.Length)
        {
            throw new ArgumentException("Destination is shorter than the source span.", nameof(destination));
        }

        if (!float.IsFinite(min) || !float.IsFinite(max) || max <= min)
        {
            throw new ArgumentException("The value range must be finite with max > min.", nameof(max));
        }

        var lo = (double)min;
        var range = (double)max - lo;
        Span<float> wrapped = stackalloc float[BulkChunkSize];
        for (var offset = 0; offset < values.Length; offset += BulkChunkSize)
        {
            var count = Math.Min(BulkChunkSize, values.Length - offset);
            for (var i = 0; i < count; i++)
            {
                wrapped[i] = WrapCyclic(((double)values[offset + i] - lo) / range);
            }

            Lut.Map(wrapped[..count], destination.Slice(offset, count), 0f, 1f);
        }
    }

    /// <summary>
    /// Builds a LUT with the given number of entries (typically 256 or 4096).
    /// </summary>
    public Lut1D ToLut(int size = 256) => new(this, size);

    /// <summary>
    /// Returns an RGBA8 byte table of <paramref name="size"/> entries (4 bytes per entry, alpha 255), suitable for GPU textures.
    /// </summary>
    public byte[] ToByteLut(int size = 256) => ToLut(size).ToRgbaBytes();

    /// <summary>
    /// Samples the colormap at <paramref name="count"/> evenly spaced points including both ends.
    /// </summary>
    public Rgb[] Sample(int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 2);
        var result = new Rgb[count];
        for (var i = 0; i < count; i++)
        {
            result[i] = Evaluate(i / (double)(count - 1)).Clamp();
        }

        return result;
    }

    /// <summary>
    /// Returns the same map traversed from 1 to 0. Reversing a reversed map returns the original instance.
    /// </summary>
    /// <remarks>
    /// The reversed wrapper is cached per instance, so repeated calls return the same object and share its cached <see cref="Lut"/>. Thread-safe.
    /// </remarks>
    public Colormap Reversed()
    {
        if (this is ReversedColormap reversed)
        {
            return reversed.Inner;
        }

        var cached = Volatile.Read(ref _reversed);
        if (cached is not null)
        {
            return cached;
        }

        Colormap created = new ReversedColormap(this);
        return Interlocked.CompareExchange(ref _reversed, created, null) ?? created;
    }

    /// <summary>
    /// Evaluates the map at <paramref name="t"/>, which is guaranteed to be in [0, 1].
    /// </summary>
    protected abstract Rgb Evaluate(double t);

    private static float WrapCyclic(double t)
    {
        if (double.IsNaN(t))
        {
            return float.NaN;
        }

        if (double.IsFinite(t))
        {
            t -= Math.Floor(t);
        }
        else
        {
            t = Math.Clamp(t, 0, 1);
        }

        return (float)t;
    }

    private sealed class ReversedColormap(Colormap inner)
        : Colormap(inner.Name.EndsWith("_r", StringComparison.Ordinal) ? inner.Name[..^2] : inner.Name + "_r", inner.Kind)
    {
        internal Colormap Inner => inner;

        protected override Rgb Evaluate(double t) => inner.Evaluate(1 - t);
    }
}
