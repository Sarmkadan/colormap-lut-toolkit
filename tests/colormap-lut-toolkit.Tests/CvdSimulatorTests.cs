using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class CvdSimulatorTests
{
    [Theory]
    [InlineData(CvdType.Protan)]
    [InlineData(CvdType.Deutan)]
    [InlineData(CvdType.Tritan)]
    public void Simulate_Greys_AreUnchanged(CvdType type)
    {
        foreach (var v in new[] { 0.0, 0.25, 0.5, 1.0 })
        {
            var grey = new Rgb(v, v, v);
            var sim = CvdSimulator.Simulate(grey, type);
            Assert.Equal(grey.ToArgb(), sim.ToArgb());
        }
    }

    [Fact]
    public void Simulate_SeverityZero_IsIdentity()
    {
        var c = Rgb.FromHex("#d62728");
        Assert.Equal(c.ToArgb(), CvdSimulator.Simulate(c, CvdType.Deutan, 0).ToArgb());
    }

    [Fact]
    public void Simulate_Deutan_MakesRedAndGreenHardToDistinguish()
    {
        var red = Rgb.FromHex("#d62728");
        var green = Rgb.FromHex("#2ca02c");
        var normal = Cam02Ucs.DeltaE(Cam02Ucs.FromRgb(red), Cam02Ucs.FromRgb(green));
        var deutan = Cam02Ucs.DeltaE(
            Cam02Ucs.FromRgb(CvdSimulator.Simulate(red, CvdType.Deutan)),
            Cam02Ucs.FromRgb(CvdSimulator.Simulate(green, CvdType.Deutan)));
        Assert.True(deutan < normal * 0.6, $"normal {normal}, deutan {deutan}");
    }

    [Fact]
    public void Simulate_HalfSeverity_LiesBetweenNoneAndFull()
    {
        var c = Rgb.FromHex("#ff0000");
        var full = CvdSimulator.Simulate(c, CvdType.Protan, 1);
        var half = CvdSimulator.Simulate(c, CvdType.Protan, 0.5);
        Assert.InRange(half.R, full.R, c.R);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    [InlineData(double.NaN)]
    public void GetMatrix_InvalidSeverity_Throws(double severity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CvdSimulator.GetMatrix(CvdType.Protan, severity));
    }

    [Fact]
    public void SimulateInPlace_PreservesAlpha()
    {
        uint[] px = [0x80FF0000u, 0x00336699u];
        CvdSimulator.SimulateInPlace(px, CvdType.Protan);
        Assert.Equal(0x80u, px[0] >> 24);
        Assert.Equal(0x00u, px[1] >> 24);
    }

    [Fact]
    public void SimulatedColormap_Cividis_StaysLightnessMonotonicForAllDeficiencies()
    {
        foreach (var type in Enum.GetValues<CvdType>())
        {
            var report = UniformityAnalyzer.Analyze(CvdSimulator.Simulate(Colormaps.Cividis, type), 64);
            Assert.True(report.IsLightnessMonotonic, type.ToString());
        }
    }
}
