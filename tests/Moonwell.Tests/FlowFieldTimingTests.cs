using System.Diagnostics;
using Moonwell.Testing;
using Xunit;
using Xunit.Abstractions;

namespace Moonwell.Tests;

/// <summary>J536: times Grid2D and FlowField on a 64 by 64 and a 128 by 128 grid in .NET, and checks the answers hold.</summary>
public class FlowFieldTimingTests
{
    private readonly ITestOutputHelper output;

    public FlowFieldTimingTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Theory]
    [InlineData(64)]
    [InlineData(128)]
    public void An_arena_builds_walks_and_answers_WouldBlock_quickly(int size)
    {
        FlowMeasure.SetupArena(size);
        var build = Time(FlowMeasure.Build, out var built);
        var legs = Time(FlowMeasure.BuildLegs, out _);
        var walk = Time(FlowMeasure.Walk, out var walked);
        var far = Time(FlowMeasure.BlockFar, out var farAnswer);
        var onWay = Time(FlowMeasure.BlockOnWay, out var wayAnswer);
        output.WriteLine($"arena {size}: build {build:0.00} ms, three legs {legs:0.00} ms, walk {walk:0.000} ms ({walked}), 100 WouldBlock off the way {far:0.000} ms ({farAnswer}), one on the way {onWay:0.000} ms ({wayAnswer}); {built}");
        Assert.StartsWith("distance ", built);
        Assert.Equal("refused 0", farAnswer);
        Assert.True(build < 250, "a 128 grid builds in well under a frame budget of a second");
    }

    [Theory]
    [InlineData(64)]
    [InlineData(128)]
    public void A_serpentine_maze_closes_when_plugged(int size)
    {
        FlowMeasure.SetupSerpentine(size);
        var build = Time(FlowMeasure.Build, out var built);
        var walk = Time(FlowMeasure.Walk, out var walked);
        var closing = Time(FlowMeasure.BlockClosing, out var answer);
        output.WriteLine($"serpentine {size}: build {build:0.00} ms, walk {walk:0.000} ms ({walked}), closing WouldBlock {closing:0.000} ms ({answer}); {built}");
        Assert.Equal("refused True", answer);
    }

    private static double Time(System.Func<string> run, out string result)
    {
        result = run();
        var best = double.MaxValue;
        for (var i = 0; i < 10; i++)
        {
            var watch = Stopwatch.StartNew();
            result = run();
            best = System.Math.Min(best, watch.Elapsed.TotalMilliseconds);
        }

        return best;
    }
}
