using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

/// <summary>
/// Pins the promises made by the <see cref="Colormap"/> base class, using a spy subclass so they are checked for any custom map rather than the built-ins.
/// </summary>
public class ColormapBaseContractTests
{
    private static Rgb Grey(double t) => new(t, t, t);

    private sealed class SpyColormap : Colormap
    {
        private readonly Func<double, Rgb> _evaluator;

        public SpyColormap(ColormapKind kind, Func<double, Rgb> evaluator)
            : base("spy", kind)
        {
            _evaluator = evaluator;
        }

        /// <summary>Every value passed to <see cref="Evaluate"/>, in call order.</summary>
        public List<double> Calls { get; } = [];

        protected override Rgb Evaluate(double t)
        {
            Calls.Add(t);
            return _evaluator(t);
        }
    }

    private sealed class NamedColormap(string name) : Colormap(name, ColormapKind.Sequential)
    {
        protected override Rgb Evaluate(double t) => new(t, t, t);
    }

    private static readonly double[] OutOfRangeInputs =
    [
        -5.0, -0.0, 0.0, 0.3, 1.0, 7.0, double.PositiveInfinity, double.NegativeInfinity,
    ];

    private static readonly double[] SampleEndpoints = [0.0, 0.25, 0.5, 0.75, 1.0];
    private static readonly double[] ReversedSample = [0.75];
    private static readonly byte[] OpaqueRed = [255, 0, 0, 255];

    [Fact]
    public void Map_AlwaysPassesTInUnitInterval()
    {
        foreach (var input in OutOfRangeInputs)
        {
            var spy = new SpyColormap(ColormapKind.Sequential, Grey);

            spy.Map(input);

            var t = Assert.Single(spy.Calls);
            Assert.InRange(t, 0.0, 1.0);
        }
    }

    [Fact]
    public void Map_Infinities_ClampToEndpoints()
    {
        var high = new SpyColormap(ColormapKind.Sequential, Grey);
        high.Map(double.PositiveInfinity);
        Assert.Equal(1.0, Assert.Single(high.Calls));

        var low = new SpyColormap(ColormapKind.Sequential, Grey);
        low.Map(double.NegativeInfinity);
        Assert.Equal(0.0, Assert.Single(low.Calls));
    }

    [Theory]
    [InlineData(1.25, 0.25)]
    [InlineData(-0.25, 0.75)]
    [InlineData(2.0, 0.0)]
    [InlineData(1.0, 0.0)]
    public void Map_Cyclic_WrapsIntoHalfOpenUnitInterval(double input, double expected)
    {
        var spy = new SpyColormap(ColormapKind.Cyclic, Grey);

        spy.Map(input);

        var t = Assert.Single(spy.Calls);
        Assert.Equal(expected, t);
        Assert.True(t >= 0.0 && t < 1.0, $"wrapped t={t:R} is outside [0, 1)");
    }

    [Fact]
    public void Map_Cyclic_Infinity_ClampsInsteadOfWrapping()
    {
        var high = new SpyColormap(ColormapKind.Cyclic, Grey);
        high.Map(double.PositiveInfinity);
        Assert.Equal(1.0, Assert.Single(high.Calls));

        var low = new SpyColormap(ColormapKind.Cyclic, Grey);
        low.Map(double.NegativeInfinity);
        Assert.Equal(0.0, Assert.Single(low.Calls));
    }

    [Theory]
    [InlineData(ColormapKind.Sequential)]
    [InlineData(ColormapKind.Cyclic)]
    public void Map_NaN_ReturnsBlackAndSkipsEvaluate(ColormapKind kind)
    {
        var spy = new SpyColormap(kind, Grey);

        var result = spy.Map(double.NaN);

        Assert.Equal(new Rgb(0, 0, 0), result);
        Assert.Empty(spy.Calls);
    }

    [Fact]
    public void Map_ClampsEvaluatorOutput()
    {
        var spy = new SpyColormap(ColormapKind.Sequential, _ => new Rgb(2, -1, 0.5));

        Assert.Equal(new Rgb(1, 0, 0.5), spy.Map(0.5));
    }

    [Fact]
    public void Sample_IncludesEndpointsAndEvenSpacing()
    {
        var spy = new SpyColormap(ColormapKind.Sequential, Grey);

        var samples = spy.Sample(5);

        Assert.Equal(SampleEndpoints, spy.Calls);
        Assert.Equal(5, samples.Length);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Sample_CountBelowTwo_Throws(int count)
    {
        var spy = new SpyColormap(ColormapKind.Sequential, Grey);

        Assert.Throws<ArgumentOutOfRangeException>(() => spy.Sample(count));
        Assert.Empty(spy.Calls);
    }

    [Fact]
    public void Lut_IsCachedAndHas4096Entries()
    {
        var spy = new SpyColormap(ColormapKind.Sequential, Grey);

        var first = spy.Lut;
        Assert.Equal(4096, first.Size);
        var callsAfterFirstRead = spy.Calls.Count;

        var second = spy.Lut;

        Assert.Same(first, second);
        Assert.Equal(callsAfterFirstRead, spy.Calls.Count);
    }

    [Fact]
    public void ToLut_BuildsFreshInstanceEachTime()
    {
        var spy = new SpyColormap(ColormapKind.Sequential, Grey);

        var first = spy.ToLut(16);
        var second = spy.ToLut(16);

        Assert.NotSame(first, second);
    }

    [Fact]
    public void ToByteLut_HasAlpha255AndRgbaOrder()
    {
        var spy = new SpyColormap(ColormapKind.Sequential, _ => new Rgb(1, 0, 0));

        var bytes = spy.ToByteLut(4);

        Assert.Equal(4 * 4, bytes.Length);
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(OpaqueRed, bytes[(i * 4)..((i * 4) + 4)]);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsNullAndWhitespaceName(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new NamedColormap(name!));
    }

    [Fact]
    public void Reversed_EvaluatesOneMinusT()
    {
        var spy = new SpyColormap(ColormapKind.Sequential, Grey);

        spy.Reversed().Map(0.25);

        Assert.Equal(ReversedSample, spy.Calls);
    }

    [Theory]
    [InlineData(0.3)]
    [InlineData(-1.0)]
    [InlineData(2.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void MapArgb_EqualsMapToArgb(double input)
    {
        var spy = new SpyColormap(ColormapKind.Cyclic, t => new Rgb(t, 1 - t, 0.5));

        Assert.Equal(spy.Map(input).ToArgb(), spy.MapArgb(input));
    }
}
