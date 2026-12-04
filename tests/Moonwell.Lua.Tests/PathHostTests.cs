using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moonwell.Testing;
using Xunit.Abstractions;

namespace Moonwell.Lua.Tests;

/// <summary>
/// .NET and Lua find the same routes (J210): on PathMazes' seeded mazes, every route's points, exactly. Before J210 a route
/// round a wall turned at another cell in each, as the A* added its costs in floats, single in .NET and double in desktop
/// Lua (the game's round toward zero), and broke ties between paths that cost the same by the rounding.
/// </summary>
// One at a time with LuaRuntimeTests: LuaScript keeps a run's printed lines, and the compiled script's copy, in one place.
[Collection("LuaScript")]
public class PathHostTests
{
    private readonly ITestOutputHelper output;

    public PathHostTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    public void Routes_on_random_mazes_are_the_same_in_Lua_and_in_NET()
    {
        var net = new List<string>();
        for (var i = 0; i < PathMazes.Count; i++)
        {
            net.Add(PathMazes.Routes(i));
        }

        var project = Path.Combine(LuaScript.RepoRoot, "tests", "Moonwell.Testing", "Moonwell.Testing.csproj");
        var temp = TempFolders.Create("moonwell-pathhosts-");
        List<string> lines;
        try
        {
            var script = LuaScript.Compile(project, release: false, temp.FullName);

            // The script's entry finds the routes instead of running every case.
            const string entry = "Moonwell.Testing.Cases.Main()";
            Assert.Contains(entry, script);
            var mazes = $$"""
                for i = 0, {{PathMazes.Count - 1}} do
                  print("MAZE " .. Moonwell.Testing.PathMazes.Routes(i))
                end
                """;
            lines = LuaScript.Run(script.Replace(entry, mazes, StringComparison.Ordinal));
        }
        finally
        {
            temp.Delete(true);
        }

        var lua = lines.Where(line => line.StartsWith("MAZE ", StringComparison.Ordinal)).Select(line => line.Substring(5)).ToList();
        Assert.Equal(PathMazes.Count, lua.Count);
        var turns = 0;
        var reached = 0;
        for (var i = 0; i < PathMazes.Count; i++)
        {
            var netRoutes = net[i].Split("; ");
            var luaRoutes = lua[i].Split("; ");
            Assert.Equal(netRoutes.Length, luaRoutes.Length);
            for (var k = 0; k < netRoutes.Length; k++)
            {
                Assert.True(netRoutes[k] == luaRoutes[k], $"maze {i}, route {k}: .NET {netRoutes[k]}; Lua {luaRoutes[k]}");
                turns += netRoutes[k].Split(' ').Length - 3;
                reached += netRoutes[k].StartsWith("reaches", StringComparison.Ordinal) ? 1 : 0;
            }
        }

        // Routes with many turns, some reaching and some not, or the comparison shows little.
        var routes = PathMazes.Count * PathMazes.RoutesPerMaze;
        output.WriteLine($"{routes} routes, {reached} reaching, {turns} turns");
        Assert.True(turns >= 300 && reached >= routes / 4 && reached <= routes * 3 / 4, $"{routes} routes, {reached} reaching, {turns} turns");
    }
}
