using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Moonwell.Testing;
using Xunit.Abstractions;

namespace Moonwell.Lua.Tests;

/// <summary>
/// Times Label.Measure's plain measure and MeasureWidest on a 200-letter text, in .NET and in Lua as a development build runs it (NLua's Lua 5.4 on a desktop is not the
/// game's Lua, so the times compare one measure with the other, not with the game's). Each is run Count times and the fastest of Rounds rounds kept, as microseconds a measure.
/// The times are written to the test's output (dotnet test --logger "console;verbosity=detailed").
/// </summary>
[Collection("LuaScript")]
public class TextSpeedTests
{
    private const int Count = 200;
    private const int Rounds = 5;

    private readonly ITestOutputHelper output;

    public TextSpeedTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    public void The_widest_measure_is_timed_against_the_plain_one_in_NET_and_in_Lua_and_gives_the_same_sums()
    {
        TextMeasure.Setup();
        var netPlain = double.MaxValue;
        var netWidest = double.MaxValue;
        var plainSum = 0.0f;
        var widestSum = 0.0f;
        for (var round = 0; round < Rounds; round++)
        {
            var watch = Stopwatch.StartNew();
            plainSum = TextMeasure.Plain(Count);
            netPlain = Math.Min(netPlain, watch.Elapsed.TotalMilliseconds * 1000.0 / Count);
            watch.Restart();
            widestSum = TextMeasure.Widest(Count);
            netWidest = Math.Min(netWidest, watch.Elapsed.TotalMilliseconds * 1000.0 / Count);
        }

        output.WriteLine($".NET: plain {netPlain:0.0} us, widest {netWidest:0.0} us a measure of 200 letters ({netWidest / netPlain:0.0} times)");

        var project = Path.Combine(LuaScript.RepoRoot, "tests", "Moonwell.Testing", "Moonwell.Testing.csproj");
        var temp = TempFolders.Create("moonwell-textspeed-");
        try
        {
            var script = LuaScript.Compile(project, release: false, temp.FullName);
            const string entry = "Moonwell.Testing.Cases.Main()";
            Assert.Contains(entry, script);
            var measure = $$"""
                local M = Moonwell.Testing.TextMeasure
                M.Setup()
                local plain, widest = math.huge, math.huge
                local plainSum, widestSum = 0, 0
                for r = 1, {{Rounds}} do
                  local t = os.clock()
                  plainSum = M.Plain({{Count}})
                  plain = math.min(plain, (os.clock() - t) * 1000000 / {{Count}})
                  t = os.clock()
                  widestSum = M.Widest({{Count}})
                  widest = math.min(widest, (os.clock() - t) * 1000000 / {{Count}})
                end
                print(string.format("TIME %.1f %.1f", plain, widest))
                print(string.format("SUM %.4f %.4f", plainSum, widestSum))
                """;
            var lines = LuaScript.Run(script.Replace(entry, measure, StringComparison.Ordinal));
            var time = lines.Single(line => line.StartsWith("TIME ", StringComparison.Ordinal)).Split(' ');
            output.WriteLine($"Lua: plain {time[1]} us, widest {time[2]} us a measure of 200 letters ({double.Parse(time[2], System.Globalization.CultureInfo.InvariantCulture) / double.Parse(time[1], System.Globalization.CultureInfo.InvariantCulture):0.0} times)");
            var sums = lines.Single(line => line.StartsWith("SUM ", StringComparison.Ordinal)).Split(' ');
            Assert.True(Math.Abs(plainSum - float.Parse(sums[1], System.Globalization.CultureInfo.InvariantCulture)) < 0.5f, "the same sum of plain measures in Lua");
            Assert.True(Math.Abs(widestSum - float.Parse(sums[2], System.Globalization.CultureInfo.InvariantCulture)) < 0.5f, "the same sum of widest measures in Lua");
        }
        finally
        {
            temp.Delete(true);
        }

        Assert.True(widestSum >= plainSum, "the widest measure is not narrower than the plain one");
    }
}
