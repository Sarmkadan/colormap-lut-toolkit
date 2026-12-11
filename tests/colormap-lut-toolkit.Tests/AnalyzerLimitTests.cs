using System.Diagnostics;
using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class AnalyzerLimitTests
{
    [Fact]
    public void Analyze_MaxSamples_Succeeds()
    {
        var stopwatch = Stopwatch.StartNew();
        var report = UniformityAnalyzer.Analyze(Colormaps.Gray, UniformityAnalyzer.MaxSamples);
        stopwatch.Stop();

        Assert.Equal(65536, report.Samples);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5), $"Took {stopwatch.Elapsed}");
    }

    [Theory]
    [InlineData(UniformityAnalyzer.MaxSamples + 1)]
    [InlineData(int.MaxValue)]
    public void Analyze_AboveMax_Throws(int samples)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => UniformityAnalyzer.Analyze(Colormaps.Gray, samples));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal("samples", ex.ParamName);
        Assert.True(allocated < 10 * 1024, $"Allocated {allocated} bytes before throwing");
    }

    [Fact]
    public void Analyze_BelowThree_StillThrows()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => UniformityAnalyzer.Analyze(Colormaps.Gray, 2));
        Assert.Equal("samples", ex.ParamName);
    }
}
