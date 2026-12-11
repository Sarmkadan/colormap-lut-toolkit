namespace ColormapLutToolkit.Tests;

public class PolynomialColormapTests
{
    private static PolynomialColormap Small(ColormapKind kind = ColormapKind.Sequential) =>
        new("poly", kind, [0.1, 0.2, 0.3], [0.5], [0.0, 1.0]);

    [Fact]
    public void Evaluate_UsesAscendingPowerOrder()
    {
        var map = Small();

        var mid = map.Map(0.5);
        Assert.Equal(0.275, mid.R, 15);
        Assert.Equal(0.5, mid.G, 15);
        Assert.Equal(0.5, mid.B, 15);

        var start = map.Map(0);
        Assert.Equal(0.1, start.R, 15);
        Assert.Equal(0.5, start.G, 15);
        Assert.Equal(0.0, start.B, 15);
    }

    [Fact]
    public void Evaluate_ChannelsMayHaveDifferentDegrees()
    {
        var end = Small().Map(1);

        Assert.Equal(0.6, end.R, 15);
        Assert.Equal(0.5, end.G, 15);
        Assert.Equal(1.0, end.B, 15);
    }

    [Fact]
    public void Constructor_CopiesCoefficientArrays()
    {
        var red = new[] { 0.1, 0.2, 0.3 };
        var green = new[] { 0.5 };
        var blue = new[] { 0.0, 1.0 };
        var map = new PolynomialColormap("poly", ColormapKind.Sequential, red, green, blue);
        var before = map.Map(0.5);

        red[0] = 0.9;
        red[2] = -7.0;
        green[0] = 0.0;
        blue[1] = 0.0;

        Assert.Equal(before, map.Map(0.5));
    }

    [Fact]
    public void Map_ClampsOvershootingChannels()
    {
        var map = new PolynomialColormap("poly", ColormapKind.Sequential, [2.0], [-1.0], [0.0, 3.0]);

        Assert.Equal(new Rgb(1, 0, 1), map.Map(0.5));
    }

    [Fact]
    public void Map_ClampsInputBeforeEvaluating()
    {
        var map = Small();

        Assert.Equal(0.0, map.Map(-4).B);
        Assert.Equal(1.0, map.Map(9).B);
    }

    [Fact]
    public void Map_CyclicKind_WrapsInput()
    {
        var map = new PolynomialColormap("cyclic", ColormapKind.Cyclic, [0.0, 1.0], [0.0], [0.0]);

        Assert.Equal(map.Map(0.25).R, map.Map(1.25).R, 12);
    }

    [Fact]
    public void Constructor_NullChannel_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new PolynomialColormap("poly", ColormapKind.Sequential, null!, [0.0], [0.0]));
        Assert.Throws<ArgumentNullException>(() =>
            new PolynomialColormap("poly", ColormapKind.Sequential, [0.0], null!, [0.0]));
        Assert.Throws<ArgumentNullException>(() =>
            new PolynomialColormap("poly", ColormapKind.Sequential, [0.0], [0.0], null!));
    }

    [Fact]
    public void Constructor_EmptyChannel_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new PolynomialColormap("poly", ColormapKind.Sequential, [], [0.0], [0.0]));
        Assert.Throws<ArgumentException>(() =>
            new PolynomialColormap("poly", ColormapKind.Sequential, [0.0], [], [0.0]));
        Assert.Throws<ArgumentException>(() =>
            new PolynomialColormap("poly", ColormapKind.Sequential, [0.0], [0.0], []));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_BlankName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() =>
            new PolynomialColormap(name, ColormapKind.Sequential, [0.0], [0.0], [0.0]));
    }

    [Fact]
    public void Constructor_NullName_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new PolynomialColormap(null!, ColormapKind.Sequential, [0.0], [0.0], [0.0]));
    }

    [Fact]
    public void ConstantPolynomial_IsFlatMap()
    {
        var map = new PolynomialColormap("flat", ColormapKind.Sequential, [0.2], [0.4], [0.6]);

        var samples = map.Sample(5);

        Assert.Equal(5, samples.Length);
        Assert.All(samples, c => Assert.Equal(new Rgb(0.2, 0.4, 0.6), c));
    }

    [Fact]
    public void Turbo_StartEqualsConstantTerms()
    {
        var start = Colormaps.Turbo.Map(0);

        Assert.Equal(0.13572138, start.R, 12);
        Assert.Equal(0.09140261, start.G, 12);
        Assert.Equal(0.10667330, start.B, 12);
    }

    [Fact]
    public void Turbo_EndIsCoefficientSumWithBlueClampedToZero()
    {
        // Raw polynomial sums at t = 1: R = 0.56585921, G = 0.05038886, B = -0.02552066.
        // The blue polynomial is negative at t = 1, so the base class clamp is what makes B exactly 0.
        const double rawBlueSum = 0.10667330 + 12.64194608 - 60.58204836 + 110.36276771 - 89.90310912 + 27.34824973;
        Assert.Equal(-0.02552066, rawBlueSum, 8);
        Assert.True(rawBlueSum < 0, "Blue polynomial must be negative at t = 1 for this test to be meaningful.");

        var end = Colormaps.Turbo.Map(1);

        Assert.Equal(0.56585921, end.R, 7);
        Assert.Equal(0.05038886, end.G, 7);
        Assert.Equal(0.0, end.B);
    }

    [Fact]
    public void Reversed_PolynomialMap_MirrorsInput()
    {
        var map = Small();

        Assert.Equal(map.Map(0.75).R, map.Reversed().Map(0.25).R, 15);
        Assert.Equal(map.Map(0.75).G, map.Reversed().Map(0.25).G, 15);
        Assert.Equal(map.Map(0.75).B, map.Reversed().Map(0.25).B, 15);
    }

    [Fact]
    public void NameAndKind_ArePreserved()
    {
        var map = new PolynomialColormap("my-poly", ColormapKind.Diverging, [0.0], [0.0], [0.0]);

        Assert.Equal("my-poly", map.Name);
        Assert.Equal(ColormapKind.Diverging, map.Kind);
    }
}
