using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class UniformityAnalyzerTests
{
    [Theory]
    [InlineData("viridis")]
    [InlineData("plasma")]
    [InlineData("magma")]
    [InlineData("inferno")]
    [InlineData("cividis")]
    [InlineData("gray")]
    public void SequentialMaps_AreLightnessMonotonicIncreasing(string name)
    {
        var report = UniformityAnalyzer.Analyze(ColormapRegistry.Default.Get(name));
        Assert.True(report.IsLightnessMonotonic);
        Assert.Equal(LightnessTrend.Increasing, report.Trend);
        Assert.True(report.LightnessRange > 40);
    }

    [Theory]
    [InlineData("magma")]
    [InlineData("inferno")]
    public void SequentialMaps_HaveUniformSteps(string name)
    {
        var report = UniformityAnalyzer.Analyze(ColormapRegistry.Default.Get(name));
        Assert.True(report.DeltaECoefficientOfVariation < 0.2, $"CV was {report.DeltaECoefficientOfVariation:F3}");
    }

    [Fact]
    public void Turbo_IsNotLightnessMonotonic()
    {
        var report = UniformityAnalyzer.Analyze(Colormaps.Turbo);
        Assert.False(report.IsLightnessMonotonic);
        Assert.False(report.IsDivergingMonotonic);
    }

    [Fact]
    public void Viridis_HasMoreUniformStepsThanTurbo()
    {
        var viridis = UniformityAnalyzer.Analyze(Colormaps.Viridis);
        var turbo = UniformityAnalyzer.Analyze(Colormaps.Turbo);
        Assert.True(viridis.DeltaECoefficientOfVariation < turbo.DeltaECoefficientOfVariation);
        Assert.True(viridis.DeltaECoefficientOfVariation < 0.25);
    }

    [Theory]
    [InlineData("coolwarm")]
    [InlineData("bwr-ok")]
    public void DivergingMaps_PassDivergingCriterion(string name)
    {
        var report = UniformityAnalyzer.Analyze(ColormapRegistry.Default.Get(name));
        Assert.True(report.IsDivergingMonotonic);
        Assert.False(report.IsLightnessMonotonic);
    }

    [Fact]
    public void PhaseCyclic_HasMatchingEndsAndFlatLightness()
    {
        var report = UniformityAnalyzer.Analyze(Colormaps.PhaseCyclic);
        Assert.True(report.EndpointDeltaE < 0.5);
        Assert.True(report.LightnessRange < 8);
        Assert.Equal(LightnessTrend.None, report.Trend);
    }

    [Fact]
    public void ReversedMap_IsMonotonicDecreasing()
    {
        var report = UniformityAnalyzer.Analyze(Colormaps.Viridis.Reversed(), 64);
        Assert.Equal(LightnessTrend.Decreasing, report.Trend);
        Assert.True(report.IsLightnessMonotonic);
        Assert.Equal(63, report.DeltaE.Count);
        Assert.Equal(64, report.Lightness.Count);
    }

    [Fact]
    public void Analyze_TooFewSamples_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UniformityAnalyzer.Analyze(Colormaps.Viridis, 2));
    }
}
