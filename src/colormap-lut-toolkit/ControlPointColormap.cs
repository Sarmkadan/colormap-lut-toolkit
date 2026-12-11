namespace ColormapLutToolkit;

/// <summary>
/// A colormap defined by control points and interpolated piecewise-linearly in OKLab.
/// </summary>
public sealed class ControlPointColormap : Colormap
{
    private readonly double[] _positions;
    private readonly OkLab[] _colors;

    /// <summary>
    /// Creates a colormap from colours evenly spaced over [0, 1].
    /// </summary>
    public ControlPointColormap(string name, ColormapKind kind, IReadOnlyList<Rgb> colors)
        : this(name, kind, EvenlySpaced(colors))
    {
    }

    /// <summary>
    /// Creates a colormap from explicit (position, colour) control points. Positions must start at 0, end at 1 and be strictly increasing.
    /// </summary>
    public ControlPointColormap(string name, ColormapKind kind, IReadOnlyList<(double Position, Rgb Color)> points)
        : base(name, kind)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 2)
        {
            throw new ArgumentException("At least two control points are required.", nameof(points));
        }

        _positions = new double[points.Count];
        _colors = new OkLab[points.Count];
        for (var i = 0; i < points.Count; i++)
        {
            var (pos, color) = points[i];
            if (!double.IsFinite(pos) || (i > 0 && pos <= _positions[i - 1]))
            {
                throw new ArgumentException("Control point positions must be finite and strictly increasing.", nameof(points));
            }

            if (!double.IsFinite(color.R) || !double.IsFinite(color.G) || !double.IsFinite(color.B))
            {
                throw new ArgumentException("Control point colours must be finite.", nameof(points));
            }

            _positions[i] = pos;
            _colors[i] = ColorSpace.ToOkLab(color.Clamp());
        }

        if (Math.Abs(_positions[0]) > 1e-12 || Math.Abs(_positions[^1] - 1) > 1e-12)
        {
            throw new ArgumentException("Control points must span exactly [0, 1].", nameof(points));
        }

        // Snap the endpoints so Evaluate's binary search always lands on them exactly for t = 0 and t = 1.
        _positions[0] = 0.0;
        _positions[^1] = 1.0;
        for (var i = 1; i < _positions.Length; i++)
        {
            if (_positions[i] <= _positions[i - 1])
            {
                throw new ArgumentException("Control points must span exactly [0, 1].", nameof(points));
            }
        }
    }

    /// <summary>
    /// Gets the number of control points.
    /// </summary>
    public int ControlPointCount => _positions.Length;

    /// <summary>
    /// Creates a colormap from hex strings evenly spaced over [0, 1].
    /// </summary>
    public static ControlPointColormap FromHex(string name, ColormapKind kind, params string[] hexColors)
    {
        ArgumentNullException.ThrowIfNull(hexColors);
        return new ControlPointColormap(name, kind, hexColors.Select(Rgb.FromHex).ToArray());
    }

    /// <inheritdoc />
    protected override Rgb Evaluate(double t)
    {
        var idx = Array.BinarySearch(_positions, t);
        if (idx >= 0)
        {
            return ColorSpace.FromOkLabGamutMapped(_colors[idx]);
        }

        var hi = ~idx;
        var lo = hi - 1;
        var local = (t - _positions[lo]) / (_positions[hi] - _positions[lo]);
        return ColorSpace.FromOkLabGamutMapped(OkLab.Lerp(_colors[lo], _colors[hi], local));
    }

    private static (double, Rgb)[] EvenlySpaced(IReadOnlyList<Rgb> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        if (colors.Count < 2)
        {
            throw new ArgumentException("At least two colours are required.", nameof(colors));
        }

        var points = new (double, Rgb)[colors.Count];
        for (var i = 0; i < colors.Count; i++)
        {
            points[i] = (i == colors.Count - 1 ? 1.0 : i / (double)(colors.Count - 1), colors[i]);
        }

        return points;
    }
}
