namespace ColormapLutToolkit;

/// <summary>
/// A colour in the OKLab perceptual colour space (Ottosson, 2020).
/// </summary>
/// <param name="L">Perceived lightness, roughly [0, 1].</param>
/// <param name="A">Green-red opponent axis.</param>
/// <param name="B">Blue-yellow opponent axis.</param>
public readonly record struct OkLab(double L, double A, double B)
{
    /// <summary>
    /// Gets the chroma (distance from the neutral axis).
    /// </summary>
    public double Chroma => Math.Sqrt((A * A) + (B * B));

    /// <summary>
    /// Gets the hue angle in radians, in (-pi, pi].
    /// </summary>
    public double Hue => Math.Atan2(B, A);

    /// <summary>
    /// Creates an OKLab colour from lightness, chroma and hue (radians).
    /// </summary>
    public static OkLab FromLch(double l, double chroma, double hue) => new(l, chroma * Math.Cos(hue), chroma * Math.Sin(hue));

    /// <summary>
    /// Linear interpolation between two OKLab colours.
    /// </summary>
    public static OkLab Lerp(OkLab a, OkLab b, double t) =>
        new(a.L + ((b.L - a.L) * t), a.A + ((b.A - a.A) * t), a.B + ((b.B - a.B) * t));

    /// <summary>
    /// Euclidean distance between two OKLab colours (delta-E OK).
    /// </summary>
    public static double Distance(OkLab a, OkLab b)
    {
        double dl = a.L - b.L, da = a.A - b.A, db = a.B - b.B;
        return Math.Sqrt((dl * dl) + (da * da) + (db * db));
    }
}
