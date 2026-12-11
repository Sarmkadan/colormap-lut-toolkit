using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class ReversalDriftTests
{
    private const double Tolerance = 0.05;

    [Fact]
    public void SlowDrift_IsDetected()
    {
        var l = new List<double>();
        for (var i = 0; i <= 60; i++)
        {
            l.Add(i);
        }

        for (var i = 1; i <= 100; i++)
        {
            l.Add(60 - 0.04 * i);
        }

        var count = UniformityAnalyzer.CountReversals(l.ToArray(), 0, l.Count, LightnessTrend.Increasing, Tolerance);
        Assert.Equal(1, count);
    }

    [Fact]
    public void NoisyButMonotonic_IsNotCounted()
    {
        var l = Enumerable.Range(0, 100).Select(i => i + (i % 2 == 0 ? 0.03 : -0.03)).ToArray();

        var count = UniformityAnalyzer.CountReversals(l, 0, l.Length, LightnessTrend.Increasing, Tolerance);
        Assert.Equal(0, count);
    }

    [Fact]
    public void TwoSeparateDips_CountTwo()
    {
        double[] l =
        [
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
            9.5, 9.0,
            10, 11,
            10.5, 10.0,
            11, 12,
        ];

        var count = UniformityAnalyzer.CountReversals(l, 0, l.Length, LightnessTrend.Increasing, Tolerance);
        Assert.Equal(2, count);
    }

    [Fact]
    public void Decreasing_MirrorsIncreasing()
    {
        var slowDrift = new List<double>();
        for (var i = 0; i <= 60; i++)
        {
            slowDrift.Add(i);
        }

        for (var i = 1; i <= 100; i++)
        {
            slowDrift.Add(60 - 0.04 * i);
        }

        double[][] cases =
        [
            slowDrift.ToArray(),
            Enumerable.Range(0, 100).Select(i => i + (i % 2 == 0 ? 0.03 : -0.03)).ToArray(),
            [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 9.5, 9.0, 10, 11, 10.5, 10.0, 11, 12],
        ];

        foreach (var values in cases)
        {
            var increasing = UniformityAnalyzer.CountReversals(values, 0, values.Length, LightnessTrend.Increasing, Tolerance);
            var mirrored = values.Select(v => -v).ToArray();
            var decreasing = UniformityAnalyzer.CountReversals(mirrored, 0, mirrored.Length, LightnessTrend.Decreasing, Tolerance);
            Assert.Equal(increasing, decreasing);
        }
    }
}
