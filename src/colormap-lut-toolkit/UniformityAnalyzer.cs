namespace ColormapLutToolkit;

/// <summary>
/// Direction in which a colormap's lightness changes.
/// </summary>
public enum LightnessTrend
{
    /// <summary>Lightness neither strictly rises nor falls.</summary>
    None,

    /// <summary>Lightness rises from start to end.</summary>
    Increasing,

    /// <summary>Lightness falls from start to end.</summary>
    Decreasing,
}

/// <summary>
/// Perceptual-uniformity metrics of a colormap measured in CAM02-UCS.
/// </summary>
public sealed record UniformityReport
{
    /// <summary>Gets the colormap name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the number of samples analysed.</summary>
    public required int Samples { get; init; }

    /// <summary>Gets the lightness J' of each sample.</summary>
    public required IReadOnlyList<double> Lightness { get; init; }

    /// <summary>Gets the delta-E' between consecutive samples.</summary>
    public required IReadOnlyList<double> DeltaE { get; init; }

    /// <summary>Gets the overall lightness trend.</summary>
    public required LightnessTrend Trend { get; init; }

    /// <summary>Gets a value indicating whether lightness is monotonic over the whole map (within tolerance).</summary>
    public required bool IsLightnessMonotonic { get; init; }

    /// <summary>Gets a value indicating whether each half is monotonic in opposite directions (the diverging-map criterion).</summary>
    public required bool IsDivergingMonotonic { get; init; }

    /// <summary>Gets the number of excursions against the overall trend whose drop from the running extremum exceeds the tolerance (a slow drift counts once).</summary>
    public required int LightnessReversals { get; init; }

    /// <summary>Gets the total lightness range (max J' minus min J').</summary>
    public required double LightnessRange { get; init; }

    /// <summary>Gets the mean step delta-E'.</summary>
    public required double MeanDeltaE { get; init; }

    /// <summary>Gets the smallest step delta-E'.</summary>
    public required double MinDeltaE { get; init; }

    /// <summary>Gets the largest step delta-E'.</summary>
    public required double MaxDeltaE { get; init; }

    /// <summary>Gets the coefficient of variation of step delta-E' (0 means perfectly uniform steps).</summary>
    public required double DeltaECoefficientOfVariation { get; init; }

    /// <summary>Gets the delta-E' between the first and last colour (near 0 for a well-formed cyclic map).</summary>
    public required double EndpointDeltaE { get; init; }
}

/// <summary>
/// Measures lightness monotonicity and step uniformity of colormaps.
/// </summary>
public static class UniformityAnalyzer
{
    /// <summary>Largest supported sample count.</summary>
    public const int MaxSamples = 65536;

    /// <summary>
    /// Analyses a colormap with <paramref name="samples"/> evenly spaced samples.
    /// </summary>
    /// <param name="colormap">The colormap.</param>
    /// <param name="samples">Number of samples, between 3 and <see cref="MaxSamples"/> inclusive.</param>
    /// <param name="tolerance">Lightness changes smaller than this (in J') are ignored when checking monotonicity.</param>
    public static UniformityReport Analyze(Colormap colormap, int samples = 256, double tolerance = 0.05)
    {
        ArgumentNullException.ThrowIfNull(colormap);
        ArgumentOutOfRangeException.ThrowIfLessThan(samples, 3);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(samples, MaxSamples);
        ArgumentOutOfRangeException.ThrowIfNegative(tolerance);

        var ucs = colormap.Sample(samples).Select(Cam02Ucs.FromRgb).ToArray();
        var lightness = ucs.Select(c => c.J).ToArray();
        var steps = new double[samples - 1];
        for (var i = 0; i < steps.Length; i++)
        {
            steps[i] = Cam02Ucs.DeltaE(ucs[i], ucs[i + 1]);
        }

        var net = lightness[^1] - lightness[0];
        var trend = Math.Abs(net) <= tolerance ? LightnessTrend.None
            : net > 0 ? LightnessTrend.Increasing : LightnessTrend.Decreasing;
        var reversals = trend == LightnessTrend.None ? 0 : CountReversals(lightness, 0, lightness.Length, trend, tolerance);

        var mid = samples / 2;
        var firstHalf = TrendOf(lightness, 0, mid + 1, tolerance);
        var secondHalf = TrendOf(lightness, mid, samples, tolerance);
        var diverging = firstHalf != LightnessTrend.None && secondHalf != LightnessTrend.None && firstHalf != secondHalf
            && CountReversals(lightness, 0, mid + 1, firstHalf, tolerance) == 0
            && CountReversals(lightness, mid, samples, secondHalf, tolerance) == 0;

        var mean = steps.Average();
        var variance = steps.Select(s => (s - mean) * (s - mean)).Average();

        return new UniformityReport
        {
            Name = colormap.Name,
            Samples = samples,
            Lightness = lightness,
            DeltaE = steps,
            Trend = trend,
            IsLightnessMonotonic = trend != LightnessTrend.None && reversals == 0,
            IsDivergingMonotonic = diverging,
            LightnessReversals = reversals,
            LightnessRange = lightness.Max() - lightness.Min(),
            MeanDeltaE = mean,
            MinDeltaE = steps.Min(),
            MaxDeltaE = steps.Max(),
            DeltaECoefficientOfVariation = mean > 0 ? Math.Sqrt(variance) / mean : 0,
            EndpointDeltaE = Cam02Ucs.DeltaE(ucs[0], ucs[^1]),
        };
    }

    private static LightnessTrend TrendOf(double[] l, int start, int end, double tolerance)
    {
        var net = l[end - 1] - l[start];
        return Math.Abs(net) <= tolerance ? LightnessTrend.None
            : net > 0 ? LightnessTrend.Increasing : LightnessTrend.Decreasing;
    }

    internal static int CountReversals(double[] l, int start, int end, LightnessTrend trend, double tolerance)
    {
        // Work in trend-aligned units so "along the trend" is always "larger".
        var sign = trend == LightnessTrend.Increasing ? 1.0 : -1.0;
        var extremum = sign * l[start];
        var armed = true;
        var count = 0;
        for (var i = start + 1; i < end; i++)
        {
            var value = sign * l[i];
            if (value >= extremum)
            {
                extremum = value;
                armed = true;
                continue;
            }

            if (extremum - value > tolerance)
            {
                if (armed)
                {
                    count++;
                    armed = false;
                }
            }
            else
            {
                armed = true;
            }
        }

        return count;
    }
}
