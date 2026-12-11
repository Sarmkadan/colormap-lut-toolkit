using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class ControlPointBehaviourTests
{
    [Fact]
    public void SingleColour_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("one", ColormapKind.Sequential, [new Rgb(0, 0, 0)]));
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("one", ColormapKind.Sequential, [(0.0, new Rgb(0, 0, 0))]));
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new ControlPointColormap("n", ColormapKind.Sequential, (IReadOnlyList<Rgb>)null!));
        Assert.Throws<ArgumentNullException>(() => new ControlPointColormap("n", ColormapKind.Sequential, (IReadOnlyList<(double Position, Rgb Color)>)null!));
        Assert.Throws<ArgumentNullException>(() => ControlPointColormap.FromHex("n", ColormapKind.Sequential, (string[])null!));
    }

    [Fact]
    public void EmptyList_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("e", ColormapKind.Sequential, Array.Empty<Rgb>()));
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("e", ColormapKind.Sequential, Array.Empty<(double Position, Rgb Color)>()));
        Assert.Throws<ArgumentException>(() => ControlPointColormap.FromHex("e", ColormapKind.Sequential));
    }

    [Fact]
    public void NaNPosition_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("nan", ColormapKind.Sequential,
            [(0.0, new Rgb(0, 0, 0)), (double.NaN, new Rgb(0.5, 0.5, 0.5)), (1.0, new Rgb(1, 1, 1))]));
    }

    [Fact]
    public void InfinityPosition_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("inf", ColormapKind.Sequential,
            [(0.0, new Rgb(0, 0, 0)), (double.PositiveInfinity, new Rgb(0.5, 0.5, 0.5)), (1.0, new Rgb(1, 1, 1))]));
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("-inf", ColormapKind.Sequential,
            [(0.0, new Rgb(0, 0, 0)), (double.NegativeInfinity, new Rgb(0.5, 0.5, 0.5)), (1.0, new Rgb(1, 1, 1))]));
    }

    [Fact]
    public void DuplicatePosition_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("dup", ColormapKind.Sequential,
            [(0.0, new Rgb(0, 0, 0)), (0.5, new Rgb(0.5, 0.5, 0.5)), (0.5, new Rgb(0.6, 0.6, 0.6)), (1.0, new Rgb(1, 1, 1))]));
    }

    [Fact]
    public void DecreasingPosition_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("dec", ColormapKind.Sequential,
            [(0.0, new Rgb(0, 0, 0)), (0.7, new Rgb(0.5, 0.5, 0.5)), (0.3, new Rgb(0.6, 0.6, 0.6)), (1.0, new Rgb(1, 1, 1))]));
    }

    [Fact]
    public void FirstPositionNotZero_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("first", ColormapKind.Sequential,
            [(0.1, new Rgb(0, 0, 0)), (1.0, new Rgb(1, 1, 1))]));
    }

    [Fact]
    public void LastPositionNotOne_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ControlPointColormap("last", ColormapKind.Sequential,
            [(0.0, new Rgb(0, 0, 0)), (0.9, new Rgb(1, 1, 1))]));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(25)]
    public void ControlPointCount_ReportsInputLength(int count)
    {
        var colors = Enumerable.Range(0, count).Select(i => new Rgb(i / (double)count, 0.5, 0.5)).ToList();
        var map = new ControlPointColormap("count", ColormapKind.Sequential, colors);

        Assert.Equal(count, map.ControlPointCount);
    }

    [Fact]
    public void NonUniformPositions_InterpolateWithinSegment()
    {
        var black = new Rgb(0, 0, 0);
        var white = new Rgb(1, 1, 1);
        var red = new Rgb(1, 0, 0);
        var map = new ControlPointColormap("nonuniform", ColormapKind.Sequential,
            [(0.0, black), (0.9, white), (1.0, red)]);

        var expectedLow = ColorSpace.FromOkLabGamutMapped(OkLab.Lerp(ColorSpace.ToOkLab(black), ColorSpace.ToOkLab(white), 0.5));
        var expectedHigh = ColorSpace.FromOkLabGamutMapped(OkLab.Lerp(ColorSpace.ToOkLab(white), ColorSpace.ToOkLab(red), 0.5));

        var low = map.Map(0.45);
        var high = map.Map(0.95);

        Assert.True(Math.Abs(low.R - expectedLow.R) <= 1 / 255.0, "R of low midpoint");
        Assert.True(Math.Abs(low.G - expectedLow.G) <= 1 / 255.0, "G of low midpoint");
        Assert.True(Math.Abs(low.B - expectedLow.B) <= 1 / 255.0, "B of low midpoint");
        Assert.True(Math.Abs(high.R - expectedHigh.R) <= 1 / 255.0, "R of high midpoint");
        Assert.True(Math.Abs(high.G - expectedHigh.G) <= 1 / 255.0, "G of high midpoint");
        Assert.True(Math.Abs(high.B - expectedHigh.B) <= 1 / 255.0, "B of high midpoint");
    }

    [Fact]
    public void InputListMutationAfterConstruction_DoesNotChangeMap()
    {
        var colors = new List<Rgb> { new(0, 0, 0), new(0.5, 0.5, 0.5), new(1, 1, 1) };
        var map = new ControlPointColormap("copy", ColormapKind.Sequential, colors);
        var before = map.Sample(33);

        colors[0] = new Rgb(1, 0, 0);
        colors[1] = new Rgb(0, 1, 0);
        colors.Clear();

        Assert.Equal(before, map.Sample(33));
    }

    [Fact]
    public void Kind_AndName_ArePassedThrough()
    {
        var map = ControlPointColormap.FromHex("passthrough", ColormapKind.Diverging, "#000000", "#ffffff");

        Assert.Equal("passthrough", map.Name);
        Assert.Equal(ColormapKind.Diverging, map.Kind);
    }

    [Fact]
    public void OutOfGamutControlColour_IsClamped()
    {
        var raw = new Rgb(1.5, -0.2, 0.3);
        var map = new ControlPointColormap("oog", ColormapKind.Sequential, [raw, new Rgb(0, 0, 0)]);
        var clampedReference = new ControlPointColormap("ref", ColormapKind.Sequential, [raw.Clamp(), new Rgb(0, 0, 0)]);

        Assert.Equal(clampedReference.Map(0), map.Map(0));
        Assert.All(map.Sample(101), c => Assert.True(c.IsInGamut));
    }

    [Fact]
    public void ExtremeChromaPair_StaysInGamut()
    {
        var map = ControlPointColormap.FromHex("chroma", ColormapKind.Sequential, "#00ff00", "#ff00ff");

        Assert.All(map.Sample(256), c => Assert.True(c.IsInGamut));
    }

    [Fact]
    public void Continuity_NoJumpsBetweenAdjacentSamples()
    {
        var map = ControlPointColormap.FromHex("continuous", ColormapKind.Sequential, "#000000", "#ffffff", "#ff0000");
        var samples = map.Sample(1001);

        var maxStep = 0.0;
        for (var i = 1; i < samples.Length; i++)
        {
            maxStep = Math.Max(maxStep, Math.Abs(samples[i].R - samples[i - 1].R));
            maxStep = Math.Max(maxStep, Math.Abs(samples[i].G - samples[i - 1].G));
            maxStep = Math.Max(maxStep, Math.Abs(samples[i].B - samples[i - 1].B));
        }

        Assert.True(maxStep < 0.02, $"max channel step was {maxStep}");
    }

    [Fact]
    public void FromHex_ReversedMap_HasSwappedEnds()
    {
        var map = ControlPointColormap.FromHex("ends", ColormapKind.Sequential, "#000000", "#ff0000");
        var reversed = map.Reversed();

        Assert.Equal(map.Map(1), reversed.Map(0));
        Assert.Equal(map.Map(0), reversed.Map(1));
    }

    [Fact]
    public void EvaluationIsDeterministic_AcrossCalls()
    {
        var points = new[] { 0.0, 0.13, 0.5, 0.77, 0.999, 1.0 };
        var map = ControlPointColormap.FromHex("det", ColormapKind.Sequential, "#440154", "#21918c", "#fde725");
        var twin = ControlPointColormap.FromHex("det", ColormapKind.Sequential, "#440154", "#21918c", "#fde725");

        var first = points.Select(map.Map).ToArray();
        var second = points.Select(map.Map).ToArray();
        var fromTwin = points.Select(twin.Map).ToArray();

        Assert.Equal(first, second);
        Assert.Equal(first, fromTwin);
    }
}
