namespace ColormapLutToolkit;

/// <summary>
/// Type of colour-vision deficiency.
/// </summary>
public enum CvdType
{
    /// <summary>Missing or anomalous L cones (red).</summary>
    Protan,

    /// <summary>Missing or anomalous M cones (green).</summary>
    Deutan,

    /// <summary>Missing or anomalous S cones (blue).</summary>
    Tritan,
}

/// <summary>
/// Simulates colour-vision deficiency using the Machado, Oliveira and Fernandes (2009) model.
/// Severity 1 uses the published dichromacy matrices (rows renormalised to sum to 1 so neutral greys stay neutral); intermediate severities blend linearly with identity.
/// </summary>
public static class CvdSimulator
{
    private static readonly double[] Protanopia =
        [0.152286, 1.052583, -0.204868, 0.114503, 0.786281, 0.099216, -0.003882, -0.048116, 1.051998];

    private static readonly double[] Deuteranopia =
        [0.367322, 0.860646, -0.227968, 0.280085, 0.672501, 0.047413, -0.011820, 0.042940, 0.968881];

    private static readonly double[] Tritanopia =
        [1.255528, -0.076749, -0.178779, -0.078411, 0.930809, 0.147602, 0.004733, 0.691367, 0.303900];

    /// <summary>
    /// Returns the 3x3 row-major matrix applied in linear RGB for the given deficiency and severity.
    /// </summary>
    public static double[] GetMatrix(CvdType type, double severity = 1.0)
    {
        if (double.IsNaN(severity) || severity < 0 || severity > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(severity), severity, "Severity must be in [0, 1].");
        }

        var full = type switch
        {
            CvdType.Protan => Protanopia,
            CvdType.Deutan => Deuteranopia,
            CvdType.Tritan => Tritanopia,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown deficiency type."),
        };

        var m = new double[9];
        for (var i = 0; i < 9; i++)
        {
            var identity = i % 4 == 0 ? 1.0 : 0.0;
            var rowSum = full[(i / 3) * 3] + full[((i / 3) * 3) + 1] + full[((i / 3) * 3) + 2];
            m[i] = identity + (((full[i] / rowSum) - identity) * severity);
        }

        return m;
    }

    /// <summary>
    /// Simulates how an sRGB colour appears to an observer with the given deficiency.
    /// </summary>
    public static Rgb Simulate(Rgb color, CvdType type, double severity = 1.0) => Apply(color, GetMatrix(type, severity));

    /// <summary>
    /// Returns a colormap that shows <paramref name="source"/> as seen with the given deficiency.
    /// </summary>
    public static Colormap Simulate(Colormap source, CvdType type, double severity = 1.0)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new SimulatedColormap(source, type, GetMatrix(type, severity));
    }

    /// <summary>
    /// Simulates a buffer of packed 0xAARRGGBB colours in place, preserving alpha.
    /// </summary>
    public static void SimulateInPlace(Span<uint> argb, CvdType type, double severity = 1.0)
    {
        var m = GetMatrix(type, severity);
        for (var i = 0; i < argb.Length; i++)
        {
            var alpha = argb[i] & 0xFF000000u;
            argb[i] = (Apply(Rgb.FromArgb(argb[i]), m).ToArgb() & 0x00FFFFFFu) | alpha;
        }
    }

    private static Rgb Apply(Rgb color, double[] m)
    {
        var l = ColorSpace.ToLinear(color.Clamp());
        var r = (m[0] * l.R) + (m[1] * l.G) + (m[2] * l.B);
        var g = (m[3] * l.R) + (m[4] * l.G) + (m[5] * l.B);
        var b = (m[6] * l.R) + (m[7] * l.G) + (m[8] * l.B);
        return ColorSpace.FromLinear(new Rgb(r, g, b).Clamp());
    }

    private sealed class SimulatedColormap(Colormap source, CvdType type, double[] matrix)
        : Colormap($"{source.Name}-{type.ToString().ToUpperInvariant()}", source.Kind)
    {
        protected override Rgb Evaluate(double t) => Apply(source.Map(t), matrix);
    }
}
