using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Moonwell.Testing;
using Xunit.Abstractions;

namespace Moonwell.Lua.Tests;

/// <summary>
/// Times Grid2D and FlowField (J536) on a 64 by 64 and a 128 by 128 grid in desktop Lua 5.4, as the Lua tests run it, and
/// in .NET, and checks both give the same answers. NLua's Lua on a desktop is not the game's Lua: the times compare .NET
/// with Lua here, not with the game. The times are written to the test's output.
/// </summary>
[Collection("LuaScript")]
public class FlowSpeedTests
{
    private const int Warm = 5;

    private static readonly string[] Steps = { "Build", "BuildLegs", "Walk", "BlockFar", "BlockOnWay", "BlockClosing" };

    private readonly ITestOutputHelper output;

    public FlowSpeedTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    public void Fields_on_64_and_128_grids_are_timed_in_Lua_and_in_NET_and_answer_alike()
    {
        var net = new List<string>();
        foreach (var setup in new[] { ("SetupArena", 64), ("SetupArena", 128), ("SetupSerpentine", 64), ("SetupSerpentine", 128) })
        {
            if (setup.Item1 == "SetupArena")
            {
                FlowMeasure.SetupArena(setup.Item2);
            }
            else
            {
                FlowMeasure.SetupSerpentine(setup.Item2);
            }

            var steps = new Func<string>[] { FlowMeasure.Build, FlowMeasure.BuildLegs, FlowMeasure.Walk, FlowMeasure.BlockFar, FlowMeasure.BlockOnWay, FlowMeasure.BlockClosing };
            for (var i = 0; i < steps.Length; i++)
            {
                var result = steps[i]();
                var best = double.MaxValue;
                for (var k = 0; k < Warm; k++)
                {
                    var watch = Stopwatch.StartNew();
                    steps[i]();
                    best = Math.Min(best, watch.Elapsed.TotalMilliseconds);
                }

                net.Add(result);
                output.WriteLine($".NET {setup.Item1} {setup.Item2} {Steps[i]}: {best:0.000} ms ({result})");
            }
        }

        var project = Path.Combine(LuaScript.RepoRoot, "tests", "Moonwell.Testing", "Moonwell.Testing.csproj");
        var temp = TempFolders.Create("moonwell-flowspeed-");
        List<string> lines;
        try
        {
            var script = LuaScript.Compile(project, release: false, temp.FullName);
            const string entry = "Moonwell.Testing.Cases.Main()";
            Assert.Contains(entry, script);
            var measure = $$"""
                local M = Moonwell.Testing.FlowMeasure
                local steps = { "Build", "BuildLegs", "Walk", "BlockFar", "BlockOnWay", "BlockClosing" }
                local setups = { { "SetupArena", 64 }, { "SetupArena", 128 }, { "SetupSerpentine", 64 }, { "SetupSerpentine", 128 } }
                for _, setup in ipairs(setups) do
                  M[setup[1]](setup[2])
                  for _, step in ipairs(steps) do
                    local result = M[step]()
                    local warm = math.huge
                    for k = 1, {{Warm}} do
                      local t = os.clock()
                      M[step]()
                      warm = math.min(warm, os.clock() - t)
                    end
                    print(string.format("TIME %s %d %s %.3f", setup[1], setup[2], step, warm * 1000))
                    print("RESULT " .. result)
                  end
                end
                """;
            lines = LuaScript.Run(script.Replace(entry, measure, StringComparison.Ordinal));
        }
        finally
        {
            temp.Delete(true);
        }

        foreach (var line in lines.Where(line => line.StartsWith("TIME ", StringComparison.Ordinal)))
        {
            output.WriteLine("Lua " + line.Substring(5) + " ms");
        }

        var lua = lines.Where(line => line.StartsWith("RESULT ", StringComparison.Ordinal)).Select(line => line.Substring(7)).ToList();
        Assert.Equal(net.Count, lua.Count);
        for (var i = 0; i < net.Count; i++)
        {
            // Lua prints a bool as lower case.
            Assert.Equal(net[i].ToLowerInvariant(), lua[i].ToLowerInvariant());
        }
    }
}
