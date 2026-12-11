using System.Threading;
using System.Threading.Tasks;
using ColormapLutToolkit;

namespace ColormapLutToolkit.Tests;

public class ColormapLutRaceTests
{
    [Fact]
    public async Task Lut_ConcurrentFirstAccess_ReturnsSingleInstance()
    {
        const int taskCount = 16;
        const int repetitions = 50;

        for (var rep = 0; rep < repetitions; rep++)
        {
            var map = ControlPointColormap.FromHex("t", ColormapKind.Sequential, "#000000", "#ffffff");
            var barrier = new ManualResetEventSlim(false);
            var tasks = new Task<Lut1D>[taskCount];

            for (var i = 0; i < taskCount; i++)
            {
                tasks[i] = Task.Run(() =>
                {
                    barrier.Wait();
                    return map.Lut;
                });
            }

            barrier.Set();
            var results = await Task.WhenAll(tasks);
            barrier.Dispose();

            var first = results[0];
            foreach (var lut in results)
            {
                Assert.Same(first, lut);
            }
        }
    }

    [Fact]
    public void Lut_RepeatedAccess_ReturnsSameInstance()
    {
        var map = ControlPointColormap.FromHex("t", ColormapKind.Sequential, "#000000", "#ffffff");

        var first = map.Lut;
        var second = map.Lut;

        Assert.Same(first, second);
    }

    [Fact]
    public void Lut_SizeIs4096()
    {
        var map = ControlPointColormap.FromHex("t", ColormapKind.Sequential, "#000000", "#ffffff");

        Assert.Equal(4096, map.Lut.Size);
        Assert.Equal(Colormap.DefaultLutSize, map.Lut.Size);
    }
}
