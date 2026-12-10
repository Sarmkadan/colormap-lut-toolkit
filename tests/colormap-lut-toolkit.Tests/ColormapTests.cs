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
}
