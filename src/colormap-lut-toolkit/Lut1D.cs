using System.Numerics;
using System.Runtime.InteropServices;

namespace ColormapLutToolkit;

/// <summary>
/// A precomputed one-dimensional lookup table of packed 0xAARRGGBB colours.
/// </summary>
public sealed class Lut1D
{
    /// <summary>Smallest supported table size.</summary>
    public const int MinSize = 2;

    /// <summary>Largest supported table size.</summary>
    public const int MaxSize = 65536;

    private readonly uint[] _entries;

    /// <summary>
    /// Builds a LUT by sampling <paramref name="colormap"/> at <paramref name="size"/> evenly spaced points.
    /// </summary>
    public Lut1D(Colormap colormap, int size)
    {
        ArgumentNullException.ThrowIfNull(colormap);
        ArgumentOutOfRangeException.ThrowIfLessThan(size, MinSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, MaxSize);
        _entries = new uint[size];
        var samples = colormap.Sample(size);
        for (var i = 0; i < size; i++)
        {
            _entries[i] = samples[i].ToArgb();
        }

        Name = colormap.Name;
    }

    /// <summary>
    /// Gets the name of the source colormap.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the number of entries.
    /// </summary>
    public int Size => _entries.Length;

    /// <summary>
    /// Gets the entries as packed 0xAARRGGBB values.
    /// </summary>
    public ReadOnlySpan<uint> Entries => _entries;

    /// <summary>
    /// Gets the colour used for NaN inputs in bulk mapping (transparent black by default).
    /// </summary>
    public uint NanColor { get; init; }

    /// <summary>
    /// Looks up a value in [0, 1] using nearest-entry rounding; NaN returns <see cref="NanColor"/>.
    /// </summary>
    public uint Map(double t)
    {
        if (double.IsNaN(t))
        {
            return NanColor;
        }

        var idx = (int)((Math.Clamp(t, 0, 1) * (_entries.Length - 1)) + 0.5);
        return _entries[idx];
    }

    /// <summary>
    /// Maps <paramref name="values"/> in [<paramref name="min"/>, <paramref name="max"/>] to colours. Uses <see cref="Vector{T}"/> for the index computation.
    /// </summary>
    /// <exception cref="ArgumentException">The destination is shorter than the source, or the range is empty or not finite.</exception>
    public void Map(ReadOnlySpan<float> values, Span<uint> destination, float min = 0f, float max = 1f)
    {
        if (destination.Length < values.Length)
        {
            throw new ArgumentException("Destination is shorter than the source span.", nameof(destination));
        }

        if (!float.IsFinite(min) || !float.IsFinite(max) || max <= min)
        {
            throw new ArgumentException("The value range must be finite with max > min.", nameof(max));
        }

        var last = _entries.Length - 1;
        var scale = last / (max - min);
        var offset = (-min * scale) + 0.5f;
        if (!float.IsFinite(max - min) || !float.IsFinite(scale) || !float.IsFinite(offset))
        {
            MapScalarDouble(values, destination, min, max);
            return;
        }

        var i = 0;

        if (Vector.IsHardwareAccelerated && values.Length >= Vector<float>.Count)
        {
            var vScale = new Vector<float>(scale);
            var vOffset = new Vector<float>(offset);
            var vZero = Vector<float>.Zero;
            var vLast = new Vector<float>(last);
            var vNan = new Vector<int>(-1);
            var srcVectors = MemoryMarshal.Cast<float, Vector<float>>(values);
            Span<int> indices = stackalloc int[Vector<int>.Count];
            for (var v = 0; v < srcVectors.Length; v++)
            {
                var x = srcVectors[v];
                var isNumber = Vector.Equals(x, x);
                var scaled = Vector.Min(Vector.Max((x * vScale) + vOffset, vZero), vLast);
                var idx = Vector.ConditionalSelect(isNumber, Vector.ConvertToInt32(scaled), vNan);
                idx.CopyTo(indices);
                var baseIndex = v * Vector<float>.Count;
                for (var k = 0; k < indices.Length; k++)
                {
                    var e = indices[k];
                    destination[baseIndex + k] = e < 0 ? NanColor : _entries[e];
                }
            }

            i = srcVectors.Length * Vector<float>.Count;
        }

        for (; i < values.Length; i++)
        {
            var x = values[i];
            if (float.IsNaN(x))
            {
                destination[i] = NanColor;
                continue;
            }

            var s = Math.Clamp((x * scale) + offset, 0f, last);
            destination[i] = _entries[(int)s];
        }
    }

    private void MapScalarDouble(ReadOnlySpan<float> values, Span<uint> destination, double min, double max)
    {
        var last = _entries.Length - 1;
        var scale = last / ((double)max - min);
        var offset = (-min * scale) + 0.5;
        for (var i = 0; i < values.Length; i++)
        {
            var x = values[i];
            if (float.IsNaN(x))
            {
                destination[i] = NanColor;
                continue;
            }

            var s = Math.Clamp((x * scale) + offset, 0.0, last);
            destination[i] = _entries[(int)s];
        }
    }

    /// <summary>
    /// Returns the table as RGBA8 bytes (4 bytes per entry).
    /// </summary>
    public byte[] ToRgbaBytes()
    {
        var bytes = new byte[_entries.Length * 4];
        for (var i = 0; i < _entries.Length; i++)
        {
            var c = _entries[i];
            bytes[(i * 4) + 0] = (byte)(c >> 16);
            bytes[(i * 4) + 1] = (byte)(c >> 8);
            bytes[(i * 4) + 2] = (byte)c;
            bytes[(i * 4) + 3] = (byte)(c >> 24);
        }

        return bytes;
    }
}
