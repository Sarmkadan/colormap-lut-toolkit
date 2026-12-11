using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

/// <summary>
/// Contract every colormap in <see cref="Colormaps.All"/> must satisfy. Theories are data-driven so maps added to the list are covered automatically.
/// </summary>
public class ColormapContractTests
{
    private const int RandomSamples = 1000;

    public static IEnumerable<object[]> AllMapNames => Colormaps.All.Select(m => new object[] { m.Name });

    private static Colormap Resolve(string name) => Colormaps.All.First(m => m.Name == name);

    private static bool IsInUnitCube(Rgb c) =>
        c.R >= 0 && c.R <= 1 && c.G >= 0 && c.G <= 1 && c.B >= 0 && c.B <= 1;

    private static IEnumerable<double> RandomPositions(int count)
    {
        var random = new Random(12345);
        for (var i = 0; i < count; i++)
        {
            yield return random.NextDouble();
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Map_RandomPositions_AreExactlyInUnitCube(string name)
    {
        var map = Resolve(name);
        foreach (var t in RandomPositions(RandomSamples))
        {
            var c = map.Map(t);
            Assert.False(double.IsNaN(c.R) || double.IsNaN(c.G) || double.IsNaN(c.B), $"{name} returned NaN at t={t:R}");
            Assert.True(IsInUnitCube(c), $"{name} left the unit cube at t={t:R}: {c}");
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void MapArgb_IsAlwaysOpaque(string name)
    {
        var map = Resolve(name);
        foreach (var t in RandomPositions(RandomSamples))
        {
            var argb = map.MapArgb(t);
            Assert.True((argb >> 24) == 0xFF, $"{name} produced non-opaque ARGB {argb:X8} at t={t:R}");
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Map_IsDeterministic(string name)
    {
        var map = Resolve(name);
        foreach (var t in RandomPositions(RandomSamples))
        {
            Assert.Equal(map.Map(t), map.Map(t));
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Map_IsContinuous(string name)
    {
        var map = Resolve(name);
        for (var k = 0; k < 2000; k++)
        {
            var t = k / 2000.0;
            var a = map.Map(t);
            var b = map.Map(t + 0.0005);
            Assert.True(Math.Abs(a.R - b.R) < 0.02, $"{name} R jumps at t={t}: {a.R} -> {b.R}");
            Assert.True(Math.Abs(a.G - b.G) < 0.02, $"{name} G jumps at t={t}: {a.G} -> {b.G}");
            Assert.True(Math.Abs(a.B - b.B) < 0.02, $"{name} B jumps at t={t}: {a.B} -> {b.B}");
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Map_ExtremeInputs_DoNotThrowAndStayInGamut(string name)
    {
        var map = Resolve(name);
        double[] inputs =
        [
            -0.0, double.Epsilon, -double.Epsilon, 1 - 1e-16, 1 + 1e-16, 1e300, -1e300,
            double.MaxValue, double.MinValue, double.PositiveInfinity, double.NegativeInfinity,
        ];

        foreach (var t in inputs)
        {
            var c = map.Map(t);
            Assert.True(IsInUnitCube(c), $"{name} left the unit cube at t={t:R}: {c}");

            if (map.Kind == ColormapKind.Cyclic)
            {
                continue;
            }

            if (t < 0)
            {
                Assert.Equal(map.Map(0), c);
            }
            else if (t > 1)
            {
                Assert.Equal(map.Map(1), c);
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Map_NaN_IsBlack(string name)
    {
        Assert.Equal(new Rgb(0, 0, 0), Resolve(name).Map(double.NaN));
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Sample_MatchesMapAtSamplePositions(string name)
    {
        var map = Resolve(name);
        var samples = map.Sample(33);

        // Sample does not wrap t = 1, so for cyclic maps only the positions below 1 are compared
        // (Map(1) wraps to Map(0) and Sample(33)[32] is Evaluate(1)).
        var limit = map.Kind == ColormapKind.Cyclic ? 32 : 33;
        for (var i = 0; i < limit; i++)
        {
            Assert.Equal(map.Map(i / 32.0), samples[i]);
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Sample_CountBelowTwo_Throws(string name)
    {
        var map = Resolve(name);
        foreach (var count in new[] { 0, 1, -3 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => map.Sample(count));
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Reversed_MirrorsInteriorPositions(string name)
    {
        var map = Resolve(name);
        var reversed = map.Reversed();
        var random = new Random(12345);
        for (var i = 0; i < 200; i++)
        {
            var t = 0.001 + (random.NextDouble() * 0.998);
            var expected = map.Map(1 - t);
            var actual = reversed.Map(t);
            Assert.True(Math.Abs(expected.R - actual.R) <= 1e-12, $"{name} R mismatch at t={t:R}");
            Assert.True(Math.Abs(expected.G - actual.G) <= 1e-12, $"{name} G mismatch at t={t:R}");
            Assert.True(Math.Abs(expected.B - actual.B) <= 1e-12, $"{name} B mismatch at t={t:R}");
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Reversed_PreservesKindAndAppendsSuffix(string name)
    {
        var map = Resolve(name);
        var reversed = map.Reversed();
        Assert.Equal(map.Kind, reversed.Kind);
        Assert.Equal(name + "_r", reversed.Name);
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void ToByteLut_MatchesMapArgb(string name)
    {
        var map = Resolve(name);
        var bytes = map.ToByteLut(256);
        var samples = map.Sample(256);
        Assert.Equal(256 * 4, bytes.Length);
        for (var i = 0; i < 256; i++)
        {
            var c = samples[i];
            Assert.Equal(new byte[] { ToByte(c.R), ToByte(c.G), ToByte(c.B), 0xFF }, bytes[(4 * i)..((4 * i) + 4)]);
        }
    }

    [Theory]
    [MemberData(nameof(AllMapNames))]
    public void Cyclic_EndsMeet(string name)
    {
        var map = Resolve(name);
        if (map.Kind != ColormapKind.Cyclic)
        {
            return;
        }

        var distance = OkLab.Distance(ColorSpace.ToOkLab(map.Map(0.0)), ColorSpace.ToOkLab(map.Sample(2)[1]));
        Assert.True(distance < 0.02, $"{name} endpoints differ by {distance:F4} OKLab");

        foreach (var t in RandomPositions(50))
        {
            Assert.Equal(map.MapArgb(t), map.MapArgb(t + 3));
            Assert.Equal(map.MapArgb(t), map.MapArgb(t - 2));
        }
    }

    [Fact]
    public void AllBuiltIns_HaveUniqueNonBlankLowerCaseNames()
    {
        var names = Colormaps.All.Select(m => m.Name).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        foreach (var name in names)
        {
            Assert.False(string.IsNullOrWhiteSpace(name), "A built-in colormap has a blank name.");
            Assert.False(name.Any(char.IsWhiteSpace), $"'{name}' contains whitespace.");
            Assert.Equal(name.ToLowerInvariant(), name);
            Assert.False(name.EndsWith("_r", StringComparison.Ordinal), $"'{name}' ends in '_r', which is reserved for reversed maps.");
        }
    }

    [Fact]
    public void DefaultRegistry_ContainsEveryBuiltInBySameInstance()
    {
        foreach (var map in Colormaps.All)
        {
            Assert.Same(map, ColormapRegistry.Default.Get(map.Name));
        }
    }

    [Fact]
    public void AllBuiltIns_EndpointsDiffer_ForNonCyclicMaps()
    {
        foreach (var map in Colormaps.All.Where(m => m.Kind != ColormapKind.Cyclic))
        {
            Assert.NotEqual(map.MapArgb(0), map.MapArgb(1));
        }
    }

    private static byte ToByte(double channel) => Rgb.ToByte(channel);
}
