namespace ColormapLutToolkit;

/// <summary>
/// A colormap whose sRGB channels are polynomials in t. Used for compact, high-accuracy fits of published maps.
/// </summary>
public sealed class PolynomialColormap : Colormap
{
    private readonly double[] _r;
    private readonly double[] _g;
    private readonly double[] _b;

    /// <summary>
    /// Creates a polynomial colormap. Coefficients are in ascending order of power (c0 + c1 t + c2 t^2 ...).
    /// </summary>
    public PolynomialColormap(string name, ColormapKind kind, double[] red, double[] green, double[] blue)
        : base(name, kind)
    {
        ArgumentNullException.ThrowIfNull(red);
        ArgumentNullException.ThrowIfNull(green);
        ArgumentNullException.ThrowIfNull(blue);
        if (red.Length == 0 || green.Length == 0 || blue.Length == 0)
        {
            throw new ArgumentException("Every channel needs at least one coefficient.");
        }

        _r = (double[])red.Clone();
        _g = (double[])green.Clone();
        _b = (double[])blue.Clone();
    }

    /// <inheritdoc />
    protected override Rgb Evaluate(double t) => new(Horner(_r, t), Horner(_g, t), Horner(_b, t));

    private static double Horner(double[] c, double t)
    {
        var acc = c[^1];
        for (var i = c.Length - 2; i >= 0; i--)
        {
            acc = (acc * t) + c[i];
        }

        return acc;
    }
}
