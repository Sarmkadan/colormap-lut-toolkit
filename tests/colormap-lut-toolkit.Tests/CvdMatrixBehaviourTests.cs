using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class CvdMatrixBehaviourTests
{
    private static readonly double[] Severities = [0, 0.1, 0.25, 0.5, 0.75, 0.9, 1];

    // Machado, Oliveira and Fernandes (2009), severity 1.0, protanopia (unnormalised).
    private static readonly double[] PublishedProtanopia =
        [0.152286, 1.052583, -0.204868, 0.114503, 0.786281, 0.099216, -0.003882, -0.048116, 1.051998];

    private static readonly double[] Identity = [1, 0, 0, 0, 1, 0, 0, 0, 1];

    [Fact]
    public void GetMatrix_EveryRow_SumsToOne_ForAllTypesAndSeverities()
    {
        foreach (var type in Enum.GetValues<CvdType>())
        {
            foreach (var severity in Severities)
            {
                var m = CvdSimulator.GetMatrix(type, severity);
                for (var row = 0; row < 3; row++)
                {
                    var sum = m[row * 3] + m[(row * 3) + 1] + m[(row * 3) + 2];
                    Assert.Equal(1.0, sum, 1e-12);
                }
            }
        }
    }

    [Fact]
    public void GetMatrix_SeverityOne_ProtanRows_MatchPublishedRatios()
    {
        var m = CvdSimulator.GetMatrix(CvdType.Protan, 1.0);
        for (var row = 0; row < 3; row++)
        {
            var rowSum = PublishedProtanopia[row * 3] + PublishedProtanopia[(row * 3) + 1] + PublishedProtanopia[(row * 3) + 2];
            for (var col = 0; col < 3; col++)
            {
                var i = (row * 3) + col;
                Assert.Equal(PublishedProtanopia[i] / rowSum, m[i], 1e-6);
            }
        }
    }

    [Fact]
    public void GetMatrix_SeverityOne_ProtanRowZero_MatchesWorkedRatio()
    {
        var m = CvdSimulator.GetMatrix(CvdType.Protan, 1.0);
        var rowSum = 0.152286 + 1.052583 - 0.204868;
        Assert.Equal(0.152286 / rowSum, m[0], 1e-6);
        Assert.Equal(1.052583 / rowSum, m[1], 1e-6);
        Assert.Equal(-0.204868 / rowSum, m[2], 1e-6);
    }

    [Fact]
    public void GetMatrix_ReturnsFreshArray_EachCall()
    {
        foreach (var type in Enum.GetValues<CvdType>())
        {
            var first = CvdSimulator.GetMatrix(type, 0.5);
            var snapshot = (double[])first.Clone();

            Assert.NotSame(first, CvdSimulator.GetMatrix(type, 0.5));

            first[0] = 99;
            first[4] = -99;
            Assert.Equal(snapshot, CvdSimulator.GetMatrix(type, 0.5));
        }
    }

    [Theory]
    [InlineData(CvdType.Protan)]
    [InlineData(CvdType.Deutan)]
    [InlineData(CvdType.Tritan)]
    public void GetMatrix_SeverityZero_IsExactIdentity(CvdType type)
    {
        Assert.Equal(Identity, CvdSimulator.GetMatrix(type, 0));
    }

    [Theory]
    [InlineData(CvdType.Protan)]
    [InlineData(CvdType.Deutan)]
    [InlineData(CvdType.Tritan)]
    public void GetMatrix_IntermediateSeverity_InterpolatesLinearlyElementWise(CvdType type)
    {
        var m0 = CvdSimulator.GetMatrix(type, 0);
        var m1 = CvdSimulator.GetMatrix(type, 1);
        foreach (var s in new[] { 0.1, 0.25, 0.5, 0.75, 0.9 })
        {
            var ms = CvdSimulator.GetMatrix(type, s);
            for (var i = 0; i < 9; i++)
            {
                Assert.Equal(m0[i] + (s * (m1[i] - m0[i])), ms[i], 1e-12);
            }
        }
    }

    [Theory]
    [InlineData(CvdType.Protan, "PROTAN")]
    [InlineData(CvdType.Deutan, "DEUTAN")]
    [InlineData(CvdType.Tritan, "TRITAN")]
    public void Simulate_Colormap_NamesResultAfterDeficiency_AndKeepsKind(CvdType type, string suffix)
    {
        var source = Colormaps.Viridis;
        var sim = CvdSimulator.Simulate(source, type);

        Assert.Equal($"{source.Name}-{suffix}", sim.Name);
        Assert.Equal(source.Kind, sim.Kind);
    }

    [Fact]
    public void Simulate_Colormap_KeepsKind_ForDivergingSources()
    {
        Assert.Equal(ColormapKind.Diverging, CvdSimulator.Simulate(Colormaps.CoolWarm, CvdType.Deutan).Kind);
        Assert.Equal(ColormapKind.Diverging, CvdSimulator.Simulate(Colormaps.BlueWhiteRed, CvdType.Tritan).Kind);
    }

    [Theory]
    [InlineData(CvdType.Protan)]
    [InlineData(CvdType.Deutan)]
    [InlineData(CvdType.Tritan)]
    public void Simulate_CyclicColormap_KeepsCyclicKind_AndWrapsLikeSource(CvdType type)
    {
        var source = Colormaps.PhaseCyclic;
        var sim = CvdSimulator.Simulate(source, type);

        Assert.Equal(ColormapKind.Cyclic, sim.Kind);
        foreach (var t in new[] { 0.1, 0.37, 0.8 })
        {
            Assert.Equal(sim.Map(t).ToArgb(), sim.Map(t + 1).ToArgb());
            Assert.Equal(sim.Map(t).ToArgb(), sim.Map(t - 1).ToArgb());
            Assert.Equal(sim.Map(t).ToArgb(), sim.Map(t + 3).ToArgb());
        }

        Assert.Equal(sim.Map(0.75).ToArgb(), sim.Map(-0.25).ToArgb());
        Assert.Equal(CvdSimulator.Simulate(source.Map(0.37), type).ToArgb(), sim.Map(0.37).ToArgb());
    }

    [Theory]
    [InlineData(CvdType.Protan)]
    [InlineData(CvdType.Deutan)]
    [InlineData(CvdType.Tritan)]
    public void SimulateInPlace_SeverityZero_AllGreyLevels_AreUnchanged(CvdType type)
    {
        var buffer = new uint[256];
        for (var g = 0; g < 256; g++)
        {
            buffer[g] = 0xFF000000u | ((uint)g << 16) | ((uint)g << 8) | (uint)g;
        }

        var original = (uint[])buffer.Clone();
        CvdSimulator.SimulateInPlace(buffer, type, 0);

        Assert.Equal(original, buffer);
    }

    [Theory]
    [InlineData(CvdType.Protan)]
    [InlineData(CvdType.Deutan)]
    [InlineData(CvdType.Tritan)]
    public void SimulateInPlace_SeverityZero_RandomOpaqueColours_MatchPerPixelSimulate(CvdType type)
    {
        var rng = new Random(20261211);
        var buffer = new uint[100_000];
        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = 0xFF000000u | (uint)rng.Next(1 << 24);
        }

        var original = (uint[])buffer.Clone();
        CvdSimulator.SimulateInPlace(buffer, type, 0);

        Assert.Equal(original, buffer);

        var expected = new uint[original.Length];
        for (var i = 0; i < original.Length; i++)
        {
            expected[i] = CvdSimulator.Simulate(Rgb.FromArgb(original[i]), type, 0).ToArgb();
        }

        Assert.Equal(expected, buffer);
    }

    [Theory]
    [InlineData(CvdType.Protan)]
    [InlineData(CvdType.Deutan)]
    [InlineData(CvdType.Tritan)]
    public void SimulateInPlace_PreservesAlpha_ForBoundaryAlphaValues(CvdType type)
    {
        uint[] alphas = [0x00u, 0x7Fu, 0xFFu];
        foreach (var a in alphas)
        {
            var pixel = (a << 24) | 0x336699u;
            uint[] buffer = [pixel];
            CvdSimulator.SimulateInPlace(buffer, type, 1.0);

            Assert.Equal(a, buffer[0] >> 24);
            Assert.Equal(CvdSimulator.Simulate(Rgb.FromArgb(pixel), type, 1.0).ToArgb() & 0x00FFFFFFu, buffer[0] & 0x00FFFFFFu);
        }
    }

    [Theory]
    [InlineData(CvdType.Protan)]
    [InlineData(CvdType.Deutan)]
    [InlineData(CvdType.Tritan)]
    public void SimulateInPlace_EmptySpan_DoesNotThrow(CvdType type)
    {
        Span<uint> empty = [];
        CvdSimulator.SimulateInPlace(empty, type);
        CvdSimulator.SimulateInPlace(empty, type, 0);

        Assert.Equal(0, empty.Length);
    }

    [Fact]
    public void GetMatrix_UnknownType_ThrowsWithParamNameType()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => CvdSimulator.GetMatrix((CvdType)99));
        Assert.Equal("type", ex.ParamName);
    }

    [Fact]
    public void Simulate_NanChannel_DoesNotThrow_AndYieldsOpaqueColour()
    {
        // Documented behaviour: a NaN channel is not rejected. Clamping leaves NaN in place, so the
        // matrix mixes it into the outputs; the packed result is still a valid opaque 0xFFRRGGBB value.
        foreach (var type in Enum.GetValues<CvdType>())
        {
            var result = CvdSimulator.Simulate(new Rgb(double.NaN, 0.5, 0.25), type);
            var packed = result.ToArgb();

            Assert.Equal(0xFFu, packed >> 24);
        }
    }
}
