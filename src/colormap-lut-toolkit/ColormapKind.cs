namespace ColormapLutToolkit;

/// <summary>
/// The intended use of a colormap, which also drives what the uniformity analyzer expects.
/// </summary>
public enum ColormapKind
{
    /// <summary>Ordered data from low to high; lightness should change monotonically.</summary>
    Sequential,

    /// <summary>Data with a meaningful midpoint; lightness should peak or dip at the centre.</summary>
    Diverging,

    /// <summary>Periodic data such as phase or angle; the ends of the map must meet.</summary>
    Cyclic,

    /// <summary>Maps optimised for detail rather than perceptual ordering (for example rainbow-like maps).</summary>
    Rainbow,
}
