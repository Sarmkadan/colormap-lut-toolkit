namespace ColormapLutToolkit;

/// <summary>
/// A colour in the CAM02-UCS uniform colour space (Luo, Cui and Li, 2006).
/// </summary>
/// <param name="J">Lightness J' (0 for black, about 100 for white).</param>
/// <param name="A">Red-green a' coordinate.</param>
/// <param name="B">Yellow-blue b' coordinate.</param>
public readonly record struct Cam02Ucs(double J, double A, double B)
{
    // Viewing conditions matching colorspacious / matplotlib defaults: sRGB D65 white,
    // Yw = 100, La = 64/pi/5 cd/m2, Yb = 20, average surround.
    private const double La = 64.0 / Math.PI / 5.0;
    private const double Yb = 20.0;
    private const double F = 1.0;
    private const double C = 0.69;
    private const double Nc = 1.0;

    private static readonly double[,] Cat02 =
    {
        { 0.7328, 0.4296, -0.1624 },
        { -0.7036, 1.6975, 0.0061 },
        { 0.0030, 0.0136, 0.9834 },
    };

    private static readonly double[,] Hpe =
    {
        { 0.38971, 0.68898, -0.07868 },
        { -0.22981, 1.18340, 0.04641 },
        { 0.0, 0.0, 1.0 },
    };

    private static readonly double[,] HpeTimesCat02Inverse = Multiply(Hpe, Invert(Cat02));
    private static readonly double Fl;
    private static readonly double N;
    private static readonly double Nbb;
    private static readonly double Z;
    private static readonly double[] DScale;
    private static readonly double Aw;

    static Cam02Ucs()
    {
        var k = 1.0 / ((5 * La) + 1);
        var k4 = k * k * k * k;
        Fl = (0.2 * k4 * 5 * La) + (0.1 * (1 - k4) * (1 - k4) * Math.Cbrt(5 * La));
        N = Yb / 100.0;
        Nbb = 0.725 * Math.Pow(1 / N, 0.2);
        Z = 1.48 + Math.Sqrt(N);
        var d = Math.Clamp(F * (1 - ((1 / 3.6) * Math.Exp((-La - 42) / 92))), 0, 1);

        var white = Apply(Cat02, 95.047, 100.0, 108.883);
        DScale = new double[3];
        for (var i = 0; i < 3; i++)
        {
            DScale[i] = (100.0 * d / white[i]) + 1 - d;
        }

        var (ra, ga, ba) = Adapted(white[0], white[1], white[2]);
        Aw = ((2 * ra) + ga + (ba / 20) - 0.305) * Nbb;
    }

    /// <summary>
    /// Converts an sRGB colour to CAM02-UCS.
    /// </summary>
    public static Cam02Ucs FromRgb(Rgb rgb)
    {
        var (x, y, z) = ColorSpace.ToXyz(rgb);
        var cat = Apply(Cat02, x, y, z);
        var (ra, ga, ba) = Adapted(cat[0], cat[1], cat[2]);

        var a = ra - (12 * ga / 11) + (ba / 11);
        var b = (ra + ga - (2 * ba)) / 9;
        var h = Math.Atan2(b, a);
        var et = 0.25 * (Math.Cos(h + 2) + 3.8);
        var achromatic = ((2 * ra) + ga + (ba / 20) - 0.305) * Nbb;
        var j = achromatic <= 0 ? 0 : 100 * Math.Pow(achromatic / Aw, C * Z);

        var denom = ra + ga + (21.0 / 20.0 * ba);
        var t = denom <= 0 ? 0 : 50000.0 / 13.0 * Nc * Nbb * et * Math.Sqrt((a * a) + (b * b)) / denom;
        var chroma = Math.Pow(t, 0.9) * Math.Sqrt(j / 100) * Math.Pow(1.64 - Math.Pow(0.29, N), 0.73);
        var m = chroma * Math.Pow(Fl, 0.25);

        var jp = 1.7 * j / (1 + (0.007 * j));
        var mp = Math.Log(1 + (0.0228 * m)) / 0.0228;
        return new Cam02Ucs(jp, mp * Math.Cos(h), mp * Math.Sin(h));
    }

    /// <summary>
    /// Euclidean colour difference in CAM02-UCS (delta-E').
    /// </summary>
    public static double DeltaE(Cam02Ucs a, Cam02Ucs b)
    {
        double dj = a.J - b.J, da = a.A - b.A, db = a.B - b.B;
        return Math.Sqrt((dj * dj) + (da * da) + (db * db));
    }

    private static (double R, double G, double B) Adapted(double r, double g, double b)
    {
        var hpe = Apply(HpeTimesCat02Inverse, r * DScale[0], g * DScale[1], b * DScale[2]);
        return (Compress(hpe[0]), Compress(hpe[1]), Compress(hpe[2]));
    }

    private static double Compress(double v)
    {
        var p = Math.Pow(Fl * Math.Abs(v) / 100, 0.42);
        return (Math.Sign(v) * 400 * p / (27.13 + p)) + 0.1;
    }

    private static double[] Apply(double[,] m, double x, double y, double z) =>
    [
        (m[0, 0] * x) + (m[0, 1] * y) + (m[0, 2] * z),
        (m[1, 0] * x) + (m[1, 1] * y) + (m[1, 2] * z),
        (m[2, 0] * x) + (m[2, 1] * y) + (m[2, 2] * z),
    ];

    private static double[,] Multiply(double[,] a, double[,] b)
    {
        var r = new double[3, 3];
        for (var i = 0; i < 3; i++)
        {
            for (var j = 0; j < 3; j++)
            {
                r[i, j] = (a[i, 0] * b[0, j]) + (a[i, 1] * b[1, j]) + (a[i, 2] * b[2, j]);
            }
        }

        return r;
    }

    private static double[,] Invert(double[,] m)
    {
        var det = (m[0, 0] * ((m[1, 1] * m[2, 2]) - (m[1, 2] * m[2, 1])))
            - (m[0, 1] * ((m[1, 0] * m[2, 2]) - (m[1, 2] * m[2, 0])))
            + (m[0, 2] * ((m[1, 0] * m[2, 1]) - (m[1, 1] * m[2, 0])));
        var r = new double[3, 3];
        for (var i = 0; i < 3; i++)
        {
            for (var j = 0; j < 3; j++)
            {
                int r0 = (j + 1) % 3, r1 = (j + 2) % 3, c0 = (i + 1) % 3, c1 = (i + 2) % 3;
                r[i, j] = ((m[r0, c0] * m[r1, c1]) - (m[r0, c1] * m[r1, c0])) / det;
            }
        }

        return r;
    }
}
