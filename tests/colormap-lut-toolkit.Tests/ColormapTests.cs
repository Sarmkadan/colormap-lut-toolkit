using System.Collections.Concurrent;
using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class ColormapTests
{
    [Theory]
    [InlineData(0.0, "#440154")]
    [InlineData(0.5, "#21918C")]
    [InlineData(1.0, "#FDE725")]
    public void Viridis_MatchesPublishedTableWithinTolerance(double t, string hex)
    {
        var expected = Rgb.FromHex(hex);
        var actual = Colormaps.Viridis.Map(t);
        Assert.InRange(Math.Abs(actual.R - expected.R), 0, 0.02);
        Assert.InRange(Math.Abs(actual.G - expected.G), 0, 0.02);
        Assert.InRange(Math.Abs(actual.B - expected.B), 0, 0.02);
    }

    [Fact]
    public void Turbo_EndsAreDarkAndMiddleIsGreenish()
    {
        var mid = Colormaps.Turbo.Map(0.5);
        Assert.True(mid.G > mid.B);
        Assert.True(ColorSpace.RelativeLuminance(Colormaps.Turbo.Map(0)) < 0.1);
        Assert.True(ColorSpace.RelativeLuminance(Colormaps.Turbo.Map(1)) < 0.1);
    }

    [Theory]
    [InlineData(-5.0, 0.0)]
    [InlineData(7.0, 1.0)]
    [InlineData(double.PositiveInfinity, 1.0)]
    public void Map_OutOfRange_Clamps(double input, double clampedTo)
    {
        Assert.Equal(Colormaps.Viridis.Map(clampedTo), Colormaps.Viridis.Map(input));
    }

    [Fact]
    public void Map_NaN_ReturnsBlack()
    {
        Assert.Equal(new Rgb(0, 0, 0), Colormaps.Magma.Map(double.NaN));
    }

    [Fact]
    public void Map_CyclicMap_WrapsAround()
    {
        var map = Colormaps.PhaseCyclic;
        Assert.Equal(map.MapArgb(0.25), map.MapArgb(1.25));
        Assert.Equal(map.MapArgb(0.75), map.MapArgb(-0.25));
    }

    [Fact]
    public void AllBuiltIns_ProduceInGamutColours()
    {
        foreach (var map in Colormaps.All)
        {
            Assert.All(map.Sample(64), c => Assert.True(c.IsInGamut, map.Name));
        }
    }

    [Fact]
    public void Reversed_SwapsEndsAndName()
    {
        var r = Colormaps.Viridis.Reversed();
        Assert.Equal("viridis_r", r.Name);
        Assert.Equal(Colormaps.Viridis.Map(0), r.Map(1));
        Assert.Equal("viridis", r.Reversed().Name);
    }

    [Fact]
    public void Reversed_Twice_ReturnsOriginalInstance()
    {
        Assert.Same(Colormaps.Viridis, Colormaps.Viridis.Reversed().Reversed());
    }

    [Fact]
    public void Reversed_IsCachedPerInstance()
    {
        var first = Colormaps.Magma.Reversed();
        var second = Colormaps.Magma.Reversed();
        Assert.Same(first, second);
        Assert.Same(first.Lut, second.Lut);
    }

    [Fact]
    public void Reversed_ConcurrentCalls_ReturnSingleInstance()
    {
        var map = ControlPointColormap.FromHex("tmp", ColormapKind.Sequential, "#000000", "#ffffff");
        var results = new ConcurrentBag<Colormap>();
        Parallel.For(0, 64, _ => results.Add(map.Reversed()));
        Assert.Single(results.Distinct());
    }

    [Fact]
    public void Reversed_OfSimulatedMap_StillUnwraps()
    {
        var s = CvdSimulator.Simulate(Colormaps.Turbo, CvdType.Deutan);
        Assert.Same(s, s.Reversed().Reversed());
        Assert.Equal("turbo-DEUTAN_r", s.Reversed().Name);
    }

    [Fact]
    public void ControlPoint_TwoColours_InterpolatesInOkLabAtMidpoint()
    {
        var map = new ControlPointColormap("bw", ColormapKind.Sequential, [new Rgb(0, 0, 0), new Rgb(1, 1, 1)]);
        Assert.Equal(0.5, ColorSpace.ToOkLab(map.Map(0.5)).L, 3);
        Assert.Equal(new Rgb(1, 1, 1).ToArgb(), map.MapArgb(1));
    }

    [Fact]
    public void ControlPoint_ExplicitPositions_HitControlColoursExactly()
    {
        var map = new ControlPointColormap(
            "custom",
            ColormapKind.Sequential,
            [(0.0, Rgb.FromHex("#000080")), (0.2, Rgb.FromHex("#ff8000")), (1.0, Rgb.FromHex("#ffffe0"))]);
        Assert.Equal(0xFFFF8000u, map.MapArgb(0.2));
        Assert.Equal(3, map.ControlPointCount);
    }

    [Fact]
    public void ControlPoint_InvalidPositions_Throw()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("x", ColormapKind.Sequential, [(0.0, new Rgb()), (0.0, new Rgb()), (1.0, new Rgb())]));
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("x", ColormapKind.Sequential, [(0.1, new Rgb()), (1.0, new Rgb())]));
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("x", ColormapKind.Sequential, [new Rgb()]));
    }

    [Fact]
    public void ControlPoint_AccumulatedPositions_DoNotCrashAtEndpoints()
    {
        var points = new List<(double Position, Rgb Color)>();
        var p = 0.0;
        for (var i = 0; i <= 10; i++)
        {
            points.Add((p, new Rgb(i / 10.0, 0.2, 1 - i / 10.0)));
            p += 0.1;
        }

        Assert.NotEqual(1.0, points[^1].Position);
        var map = new ControlPointColormap("accum", ColormapKind.Sequential, points);

        var last = new ControlPointColormap("ref", ColormapKind.Sequential, [(0.0, points[^1].Color), (1.0, points[^1].Color)]);
        var first = new ControlPointColormap("ref", ColormapKind.Sequential, [(0.0, points[0].Color), (1.0, points[0].Color)]);
        Assert.Equal(last.MapArgb(0.0), map.MapArgb(1.0));
        Assert.Equal(first.MapArgb(0.0), map.MapArgb(0.0));
        _ = map.ToLut(256);
    }

    [Fact]
    public void ControlPoint_NearZeroStart_IsSnapped()
    {
        var map = new ControlPointColormap("snap", ColormapKind.Sequential, [(1e-13, new Rgb(0, 0, 0)), (1.0, new Rgb(1, 1, 1))]);

        Assert.Equal(0xFF000000u, map.MapArgb(0));
    }

    [Fact]
    public void ControlPoint_NonFiniteColour_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("nan", ColormapKind.Sequential, [new Rgb(double.NaN, 0, 0), new Rgb(1, 1, 1)]));
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("inf", ColormapKind.Sequential, [new Rgb(0, double.PositiveInfinity, 0), new Rgb(1, 1, 1)]));
    }

    [Fact]
    public void Registry_LooksUpCaseInsensitivelyAndResolvesReversed()
    {
        var registry = ColormapRegistry.CreateWithBuiltIns();
        Assert.Same(Colormaps.Viridis, registry.Get("VIRIDIS"));
        Assert.True(registry.TryGet("magma_r", out var reversed));
        Assert.Equal(Colormaps.Magma.Map(1), reversed.Map(0));
        Assert.False(registry.TryGet("nope", out _));
        Assert.Throws<KeyNotFoundException>(() => registry.Get("nope"));
    }

    [Fact]
    public void Registry_DuplicateRegistration_ThrowsUnlessOverwrite()
    {
        var registry = new ColormapRegistry();
        var map = ControlPointColormap.FromHex("mine", ColormapKind.Sequential, "#000000", "#ff0000");
        registry.Register(map);
        Assert.Throws<InvalidOperationException>(() => registry.Register(map));
        registry.Register(ControlPointColormap.FromHex("MINE", ColormapKind.Sequential, "#000000", "#00ff00"), overwrite: true);
        Assert.Single(registry.Names);
        Assert.Equal(0xFF00FF00u, registry.Get("mine").MapArgb(1));
    }

    [Fact]
    public void Registry_ReversedLookup_ReturnsSameInstanceEachTime()
    {
        var registry = ColormapRegistry.CreateWithBuiltIns();
        Assert.True(registry.TryGet("viridis_r", out var first));
        Assert.True(registry.TryGet("viridis_r", out var second));
        Assert.Same(first, second);
    }

    [Fact]
    public void Registry_ReversedLookup_ReflectsOverwrittenBaseMap()
    {
        var registry = new ColormapRegistry();
        registry.Register(ControlPointColormap.FromHex("y", ColormapKind.Sequential, "#000000", "#ff0000"));
        var before = registry.Get("y_r");

        registry.Register(ControlPointColormap.FromHex("y", ColormapKind.Sequential, "#000000", "#00ff00"), overwrite: true);
        var after = registry.Get("y_r");

        Assert.NotSame(before, after);
        Assert.Equal(0xFF00FF00u, after.MapArgb(0));
        Assert.Same(after, registry.Get("y_r"));
    }

    [Fact]
    public void Registry_LiteralNameEndingInR_TakesPrecedenceOverReversedLookup()
    {
        var registry = new ColormapRegistry();
        registry.Register(ControlPointColormap.FromHex("foo", ColormapKind.Sequential, "#000000", "#ff0000"));
        var literal = ControlPointColormap.FromHex("foo_r", ColormapKind.Sequential, "#0000ff", "#ffffff");
        registry.Register(literal);

        Assert.Same(literal, registry.Get("foo_r"));
        Assert.Same(literal, registry.Get("FOO_R"));
        Assert.Equal(2, registry.Names.Count);
    }

    [Fact]
    public void Registry_RegisteredLowerCaseName_ResolvesUpperCaseReversedLookup()
    {
        var registry = new ColormapRegistry();
        registry.Register(ControlPointColormap.FromHex("x", ColormapKind.Sequential, "#000000", "#ff0000"));

        Assert.True(registry.TryGet("X_R", out var reversed));
        Assert.Equal("x_r", reversed.Name);
        Assert.Equal(registry.Get("x").MapArgb(1), reversed.MapArgb(0));
        Assert.Same(reversed, registry.Get("x_r"));
    }

    [Fact]
    public void Lut_ConcurrentFirstAccess_YieldsSingleInstance()
    {
        var luts = new Lut1D[64];
        Parallel.For(0, luts.Length, i => luts[i] = Colormaps.Viridis.Lut);
        Assert.All(luts, lut => Assert.Same(luts[0], lut));
    }

    [Fact]
    public void Lut_ConcurrentFirstAccess_OnFreshInstance_YieldsSingleInstance()
    {
        var map = Colormaps.Viridis.Reversed();
        var luts = new Lut1D[64];
        Parallel.For(0, luts.Length, i => luts[i] = map.Lut);
        Assert.All(luts, lut => Assert.Same(luts[0], lut));
    }
}
