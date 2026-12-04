using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Moonwell.Testing;
using Xunit.Abstractions;

namespace Moonwell.Lua.Tests;

/// <summary>
/// Times the path search on PathMeasure's long routes (backlog J173), in Lua as a development build runs it and in .NET,
/// and checks both give the routes the search gave before it was made faster, and the same routes on a big map, where they
/// end and how long they are (J206, J210). Each route is found once on cells not yet asked (cold, as a map's first search, with the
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

    /// <summary>The big ground's routes (J206): each ends at an open target, beside a hall or a closed box, or at the wall that cuts the target off, and its length in tenths follows it.</summary>
    private static readonly string[] BigExpected =
    {
        "reaches -6000,400 6000,400 120000",
        "short -6000,0 6000,-144 120008",
        "reaches -4000,8000 16,10032 112,10032 6000,8400 107067",
        "short -4000,8000 16,6000 112,6000 6000,7856 107560",
        "short 5400,0 5904,-144 6000,-144 6201",
        "short -6000,-4000 6000,-4176 120012",
        "short -4000,-10000 3984,-7888 6000,-7888 102746",
        "short -4000,-10000 3920,-10000 79200",
        "short 0,12000 16,13040 10401",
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
            // Every turn, the same in both (J210: before, round the wall to the hall, .NET turned at (3728, 6672) and desktop
            // Lua at (368, 6064), as the A* added its costs in floats and the rounding broke ties between cells).
            Assert.Equal(net, lua);
            Assert.Equal(BigExpected, net);
        });
    }

    [Fact]
    public void Lanes_to_halls_past_their_buildings_take_few_cells_and_are_the_same_in_Lua_and_in_NET()
    {
        Measure("SetupLanes", "LaneRoute", PathMeasure.LaneCount, PathMeasure.SetupLanes, PathMeasure.LaneRoute, PathMeasure.LaneName, (net, lua) =>
        {
            Assert.Equal(net, lua);

            // J225: before, a whole lane's search to a hall past its barracks and towers asked up to 3,518 cells, as the A*
            // took most of the ground that looked nearer than the way round them; the same with a stop 2,560 short asked
            // at most 2,329. Searched for from both ends a cell each in turn, it asked at most 1,172; from both, the end
            // that meets what is in the way first taking the cells, at most 936.
            for (var i = PathMeasure.LaneStopCount; i < net.Count; i++)
            {
                var asked = int.Parse(net[i].Substring(net[i].LastIndexOf(' ') + 1), System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(asked <= 1000, $"{PathMeasure.LaneName(i)} asked {asked} cells");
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
        var temp = TempFolders.Create("moonwell-pathspeed-");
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
