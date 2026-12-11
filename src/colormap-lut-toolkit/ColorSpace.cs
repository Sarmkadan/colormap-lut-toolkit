namespace ColormapLutToolkit;

/// <summary>
/// Conversions between sRGB, linear RGB, CIE XYZ (D65) and OKLab.
/// </summary>
public static class ColorSpace
{
    /// <summary>
    /// Converts one gamma-encoded sRGB channel to linear light (IEC 61966-2-1).
    /// </summary>
    public static double SrgbToLinear(double c)
    {
        var a = Math.Abs(c);
        var v = a <= 0.04045 ? a / 12.92 : Math.Pow((a + 0.055) / 1.055, 2.4);
        return Math.CopySign(v, c);
    }

    /// <summary>
    /// Converts one linear-light channel to gamma-encoded sRGB.
    /// </summary>
    public static double LinearToSrgb(double c)
    {
        var a = Math.Abs(c);
        var v = a <= 0.0031308 ? a * 12.92 : (1.055 * Math.Pow(a, 1 / 2.4)) - 0.055;
        return Math.CopySign(v, c);
    }

    /// <summary>
    /// Converts an sRGB colour to linear RGB.
    /// </summary>
    public static Rgb ToLinear(Rgb c) => new(SrgbToLinear(c.R), SrgbToLinear(c.G), SrgbToLinear(c.B));

    /// <summary>
    /// Converts a linear RGB colour to sRGB.
    /// </summary>
    public static Rgb FromLinear(Rgb c) => new(LinearToSrgb(c.R), LinearToSrgb(c.G), LinearToSrgb(c.B));

    /// <summary>
    /// Converts sRGB to CIE XYZ (D65) scaled so that white has Y = 100.
    /// </summary>
    public static (double X, double Y, double Z) ToXyz(Rgb c)
    {
        var l = ToLinear(c);
        var x = (0.4123907992659595 * l.R) + (0.357584339383878 * l.G) + (0.1804807884018343 * l.B);
        var y = (0.21263900587151036 * l.R) + (0.715168678767756 * l.G) + (0.07219231536073371 * l.B);
        var z = (0.01933081871559185 * l.R) + (0.11919477979462598 * l.G) + (0.9505321522496606 * l.B);
        return (x * 100, y * 100, z * 100);
    }

    /// <summary>
    /// Gets the relative luminance (Y in [0, 1]) of an sRGB colour.
    /// </summary>
    public static double RelativeLuminance(Rgb c) => ToXyz(c).Y / 100.0;

    /// <summary>
    /// Converts an sRGB colour to OKLab.
    /// </summary>
    public static OkLab ToOkLab(Rgb c) => LinearToOkLab(ToLinear(c));

    /// <summary>
    /// Converts a linear RGB colour to OKLab.
    /// </summary>
    public static OkLab LinearToOkLab(Rgb lin)
    {
        var l = (0.4122214708 * lin.R) + (0.5363325363 * lin.G) + (0.0514459929 * lin.B);
        var m = (0.2119034982 * lin.R) + (0.6806995451 * lin.G) + (0.1073969566 * lin.B);
        var s = (0.0883024619 * lin.R) + (0.2817188376 * lin.G) + (0.6299787005 * lin.B);
        l = Math.Cbrt(l);
        m = Math.Cbrt(m);
        s = Math.Cbrt(s);
        return new OkLab(
            (0.2104542553 * l) + (0.7936177850 * m) - (0.0040720468 * s),
            (1.9779984951 * l) - (2.4285922050 * m) + (0.4505937099 * s),
            (0.0259040371 * l) + (0.7827717662 * m) - (0.8086757660 * s));
    }

    /// <summary>
    /// Converts an OKLab colour to linear RGB (may be out of gamut).
    /// </summary>
    public static Rgb OkLabToLinear(OkLab c)
    {
        // Exact inverses of the forward matrices above, to 12 d.p. Ottosson's published 10-digit inverse
        // is only accurate to about 5e-8 (its implicit L coefficients are 1), which breaks 1e-9 round-trips.
        var l = (0.999999998451 * c.L) + (0.396337792174 * c.A) + (0.215803758061 * c.B);
        var m = (1.000000008882 * c.L) - (0.105561342324 * c.A) - (0.063854174772 * c.B);
        var s = (1.000000054672 * c.L) - (0.089484182095 * c.A) - (1.291485537864 * c.B);
        l = l * l * l;
        m = m * m * m;
        s = s * s * s;
        return new Rgb(
            (4.076741661348 * l) - (3.307711590408 * m) + (0.230969928729 * s),
            (-1.268438004092 * l) + (2.609757400663 * m) - (0.341319396310 * s),
            (-0.004196086542 * l) - (0.703418614459 * m) + (1.707614700931 * s));
    }

    /// <summary>
    /// Converts an OKLab colour to sRGB (may be out of gamut; call <see cref="Rgb.Clamp"/> if needed).
    /// </summary>
    public static Rgb FromOkLab(OkLab c) => FromLinear(OkLabToLinear(c));

    /// <summary>
    /// Converts an OKLab colour to sRGB, reducing chroma at constant lightness and hue until it fits the gamut.
    /// </summary>
    public static Rgb FromOkLabGamutMapped(OkLab c)
    {
        var rgb = FromOkLab(c);
        if (rgb.IsInGamut)
        {
            return rgb;
        }

        double lo = 0, hi = 1;
        for (var i = 0; i < 24; i++)
        {
            var mid = (lo + hi) / 2;
            var candidate = FromOkLab(new OkLab(c.L, c.A * mid, c.B * mid));
            if (candidate.IsInGamut)
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }

        return FromOkLab(new OkLab(c.L, c.A * lo, c.B * lo)).Clamp();
    }
}
