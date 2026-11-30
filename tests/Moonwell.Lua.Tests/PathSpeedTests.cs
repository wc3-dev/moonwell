using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Moonwell.Testing;
using Xunit.Abstractions;

namespace Moonwell.Lua.Tests;

/// <summary>
/// Times the path search on PathMeasure's long routes (backlog J173), in Lua as a development build runs it and in .NET,
/// and checks both give the routes the search gave before it was made faster, and where its routes on a big map end and
/// how long they are (J206). Each route is found once on cells not yet asked (cold, as a map's first search, with the
/// cells it asks the game about counted) and then Warm times more, the fastest kept (warm, as every later one, and the
/// least moved by other work on the machine). The times are written to the test's output (dotnet test --logger "console;verbosity=detailed").
/// NLua's Lua 5.4 on a desktop is not the game's Lua, so the times compare one search with another, not with the game's
/// 84 ms.
/// </summary>
// One at a time with LuaRuntimeTests: LuaScript keeps a run's printed lines, and the compiled script's copy, in one place.
[Collection("LuaScript")]
public class PathSpeedTests
{
    private const int Warm = 10;

    /// <summary>The routes the search gave before J173, which a faster search keeps.</summary>
    private static readonly string[] Expected =
    {
        "reaches -2500,-1000 2500,-1000",
        "reaches -2500,-2500 2500,500",
        "reaches -2500,0 48,-528 2500,0",
        "reaches -2500,-2600 2500,-2600",
    };

    /// <summary>Where the big ground's routes end (J206): at an open target, beside a hall or a closed box, or at the wall that cuts the target off; and how long each is, the shorter of .NET's and Lua's.</summary>
    private static readonly (string End, double Length)[] BigExpected =
    {
        ("reaches 6000,400", 12000.0),
        ("short 6000,-144", 12000.8),
        ("reaches 6000,8400", 10706.7),
        ("short 6000,7856", 10754.4),
        ("short 6000,-144", 620.1),
        ("short 6000,-4176", 12001.2),
        ("short 6000,-7888", 10274.6),
        ("short 3920,-10000", 7920.0),
        ("short 16,13040", 1040.1),
    };

    private readonly ITestOutputHelper output;

    public PathSpeedTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    public void Long_routes_are_timed_in_Lua_and_in_NET_and_keep_their_points()
    {
        Measure("Setup", "Route", PathMeasure.Count, PathMeasure.Setup, PathMeasure.Route, PathMeasure.Name, (net, lua) =>
        {
            Assert.Equal(net, lua);
            Assert.Equal(Expected, net);
        });
    }

    [Fact]
    public void Routes_on_a_big_map_are_timed_and_end_at_their_targets_or_nearest_them()
    {
        Measure("SetupBig", "BigRoute", PathMeasure.BigCount, PathMeasure.SetupBig, PathMeasure.BigRoute, PathMeasure.BigName, (net, lua) =>
        {
            // Looser than J173's routes: each route's end and whether it reaches, exactly, and its length within 1%, but not
            // its turns. J210: round the wall to the hall, .NET turns at (3728, 6672) and desktop Lua at (368, 6064), so
            // .NET's route is 10820.7 long and Lua's 10754.4 (0.6%, a real difference, not rounding; the other eight are
            // equally long in both). The search before J206 gives both the same two turns for an open target where that
            // route ends. Both paths cost 11587.8 on the grid, so the difference comes when they are cut to their turns. Why
            // the two choose different paths isn't known; single floats in .NET against desktop Lua's doubles is a guess,
            // and which turn the game's own Lua takes hasn't been tested.
            Assert.Equal(BigExpected.Length, net.Count);
            Assert.Equal(BigExpected.Length, lua.Count);
            for (var i = 0; i < BigExpected.Length; i++)
            {
                foreach (var route in new[] { net[i], lua[i] })
                {
                    var space = route.LastIndexOf(' ');
                    var length = int.Parse(route.Substring(space + 1), CultureInfo.InvariantCulture) / 10.0;
                    Assert.Equal(BigExpected[i].End, route.Substring(0, space));
                    Assert.InRange(length, BigExpected[i].Length * 0.99, BigExpected[i].Length * 1.01);
                }
            }
        });
    }

    // Times each route in .NET and in Lua, and checks what each gave.
    private void Measure(string setupName, string routeName, int count, Action setup, Func<int, string> find, Func<int, string> name, Action<List<string>, List<string>> check)
    {
        var net = new List<string>();
        setup();
        for (var i = 0; i < count; i++)
        {
            var asked = PathMeasure.Asked;
            var watch = Stopwatch.StartNew();
            var route = find(i);
            var cold = watch.Elapsed.TotalMilliseconds;
            asked = PathMeasure.Asked - asked;
            var warm = double.MaxValue;
            for (var k = 0; k < Warm; k++)
            {
                watch.Restart();
                find(i);
                warm = Math.Min(warm, watch.Elapsed.TotalMilliseconds);
            }
            net.Add(route);
            output.WriteLine($".NET {i} ({name(i)}): cold {cold:0.0} ms ({asked} cells asked), warm {warm:0.0} ms");
        }

        var project = Path.Combine(LuaScript.RepoRoot, "tests", "Moonwell.Testing", "Moonwell.Testing.csproj");
        var temp = Directory.CreateTempSubdirectory("moonwell-pathspeed-");
        List<string> lines;
        try
        {
            var script = LuaScript.Compile(project, release: false, temp.FullName);
            // The script's entry runs the measure instead of every case.
            const string entry = "Moonwell.Testing.Cases.Main()";
            Assert.Contains(entry, script);
            var measure = $$"""
                local M = Moonwell.Testing.PathMeasure
                M.{{setupName}}()
                for i = 0, {{count - 1}} do
                  local t = os.clock()
                  local route = M.{{routeName}}(i)
                  local cold = os.clock() - t
                  local warm = math.huge
                  for k = 1, {{Warm}} do
                    t = os.clock()
                    M.{{routeName}}(i)
                    warm = math.min(warm, os.clock() - t)
                  end
                  print(string.format("TIME %d %.1f %.1f", i, cold * 1000, warm * 1000))
                  print("ROUTE " .. route)
                end
                """;
            lines = LuaScript.Run(script.Replace(entry, measure, StringComparison.Ordinal));
        }
        finally
        {
            temp.Delete(true);
        }

        var lua = lines.Where(line => line.StartsWith("ROUTE ", StringComparison.Ordinal)).Select(line => line.Substring(6)).ToList();
        foreach (var line in lines.Where(line => line.StartsWith("TIME ", StringComparison.Ordinal)))
        {
            var parts = line.Split(' ');
            output.WriteLine($"Lua {parts[1]} ({name(int.Parse(parts[1]))}): cold {parts[2]} ms, warm {parts[3]} ms");
        }

        for (var i = 0; i < count; i++)
        {
            output.WriteLine($"route {i}: .NET {net[i]}, Lua {lua[i]}");
        }

        check(net, lua);
    }
}
