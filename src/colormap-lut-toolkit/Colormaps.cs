namespace ColormapLutToolkit;

/// <summary>
/// Built-in colormaps.
/// </summary>
public static class Colormaps
{
    /// <summary>
    /// Viridis (van der Walt and Smith, matplotlib default). Polynomial fit of the published table.
    /// </summary>
    public static Colormap Viridis { get; } = new PolynomialColormap(
        "viridis",
        ColormapKind.Sequential,
        [0.2777273272234177, 0.1050930431085774, -0.3308618287255563, -4.634230498983486, 6.228269936347081, 4.776384997670288, -5.435455855934631],
        [0.005407344544966578, 1.404613529898575, 0.214847559468213, -5.799100973351585, 14.17993336680509, -13.74514537774601, 4.645852612178535],
        [0.3340998053353061, 1.384590162594685, 0.09509516302823659, -19.33244095627987, 56.69055260068105, -65.35303263337234, 26.3124352495832]);

    /// <summary>
    /// Plasma (matplotlib). Polynomial fit of the published table.
    /// </summary>
    public static Colormap Plasma { get; } = new PolynomialColormap(
        "plasma",
        ColormapKind.Sequential,
        [0.05873234392399702, 2.176514634195958, -2.689460476458034, 6.130348345893603, -11.10743619062271, 10.02306557647065, -3.658713842777788],
        [0.02333670892565664, 0.2383834171260182, -7.455851135738909, 42.3461881477227, -82.66631109428045, 71.41361770095349, -22.93153465461149],
        [0.5433401826748754, 0.7539604599784036, 3.110799939717086, -28.51885465332158, 60.13984767418263, -54.07218655560067, 18.19190778539828]);

    /// <summary>
    /// Magma (matplotlib). Polynomial fit of the published table.
    /// </summary>
    public static Colormap Magma { get; } = new PolynomialColormap(
        "magma",
        ColormapKind.Sequential,
        [-0.002136485053939582, 0.2516605407371642, 8.353717279216625, -27.66873308576866, 52.17613981234068, -50.76852536473588, 18.65570506591883],
        [-0.000749655052795221, 0.6775232436837668, -3.577719514958484, 14.26473078096533, -27.94360607168351, 29.04658282127291, -11.48977351997711],
        [-0.005386127855323933, 2.494026599312351, 0.3144679030132573, -13.64921318813922, 12.94416944238394, 4.23415299384598, -5.601961508734096]);

    /// <summary>
    /// Inferno (matplotlib). Polynomial fit of the published table.
    /// </summary>
    public static Colormap Inferno { get; } = new PolynomialColormap(
        "inferno",
        ColormapKind.Sequential,
        [0.0002189403691192265, 0.1065134194856116, 11.60249308247187, -41.70399613139459, 77.162935699427, -71.31942824499214, 25.13112622477341],
        [0.001651004631001012, 0.5639564367884091, -3.972853965665698, 17.43639888205313, -33.40235894210092, 32.62606426397723, -12.24266895238567],
        [-0.01948089843709184, 3.932712388889277, -15.9423941062914, 44.35414519872813, -81.80730925738993, 73.20951985803202, -23.07032500287172]);

    /// <summary>
    /// Cividis (Nuñez, Anderton and Renslow, 2018): optimised for colour-vision deficiency. Control-point approximation interpolated in OKLab.
    /// </summary>
    public static Colormap Cividis { get; } = ControlPointColormap.FromHex(
        "cividis",
        ColormapKind.Sequential,
        "#00224e", "#123570", "#3b496c", "#575d6d", "#707173", "#8a8779", "#a69d75", "#c4b56c", "#e4cf5b", "#fee838");

    /// <summary>
    /// Turbo (Mikhailov, Google 2019): an improved rainbow for detail; not lightness-monotonic. Official polynomial approximation.
    /// </summary>
    public static Colormap Turbo { get; } = new PolynomialColormap(
        "turbo",
        ColormapKind.Rainbow,
        [0.13572138, 4.61539260, -42.66032258, 132.13108234, -152.94239396, 59.28637943],
        [0.09140261, 2.19418839, 4.84296658, -14.18503333, 4.27729857, 2.82956604],
        [0.10667330, 12.64194608, -60.58204836, 110.36276771, -89.90310912, 27.34824973]);

    /// <summary>
    /// Cool-warm diverging map (Moreland, 2009) interpolated in OKLab.
    /// </summary>
    public static Colormap CoolWarm { get; } = ControlPointColormap.FromHex(
        "coolwarm",
        ColormapKind.Diverging,
        "#3b4cc0", "#6282ea", "#8db0fe", "#b8d0f9", "#dddddd", "#f5c4ad", "#f49a7b", "#de604d", "#b40426");

    /// <summary>
    /// Blue-white-red diverging map with symmetric OKLab lightness around a light neutral centre.
    /// </summary>
    public static Colormap BlueWhiteRed { get; } = new ControlPointColormap(
        "bwr-ok",
        ColormapKind.Diverging,
        [
            (0.0, ColorSpace.FromOkLabGamutMapped(OkLab.FromLch(0.40, 0.14, -1.85))),
            (0.5, ColorSpace.FromOkLabGamutMapped(new OkLab(0.96, 0, 0))),
            (1.0, ColorSpace.FromOkLabGamutMapped(OkLab.FromLch(0.40, 0.14, 0.50))),
        ]);

    /// <summary>
    /// Cyclic map with constant OKLab lightness and chroma whose hue rotates a full turn; suited to phase and angle data.
    /// </summary>
    public static Colormap PhaseCyclic { get; } = new ControlPointColormap(
        "phase-cyclic",
        ColormapKind.Cyclic,
        Enumerable.Range(0, 25)
            .Select(i => (i / 24.0, ColorSpace.FromOkLabGamutMapped(OkLab.FromLch(0.70, 0.11, i / 24.0 * 2 * Math.PI))))
            .ToArray());

    /// <summary>
    /// Perceptually linear greyscale from black to white (linear in OKLab lightness).
    /// </summary>
    public static Colormap Gray { get; } = new ControlPointColormap(
        "gray",
        ColormapKind.Sequential,
        [new Rgb(0, 0, 0), new Rgb(1, 1, 1)]);

    /// <summary>
    /// Gets all built-in colormaps.
    /// </summary>
    public static IReadOnlyList<Colormap> All { get; } =
        [Viridis, Plasma, Magma, Inferno, Cividis, Turbo, CoolWarm, BlueWhiteRed, PhaseCyclic, Gray];
}
