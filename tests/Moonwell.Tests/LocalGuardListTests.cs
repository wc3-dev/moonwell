using System.Reflection;
using System.Text.RegularExpressions;

namespace Moonwell.Tests;

/// <summary>
/// The natives a development build wraps in moonwell.debug.lua to report a change of the game inside Local.For: those a
/// world member reaches (<see cref="GameChanging.Members"/>), split by their tag, and none that only the deliberate
/// one-machine members reach (<see cref="GameChanging.OneMachine"/>) or that <see cref="AlsoLeftOut"/> lists, which the file
/// names with why.
/// </summary>
public class LocalGuardListTests
{
    /// <summary>The natives left out though a world member that changes the game reaches them, each with why; moonwell.debug.lua names each with its reason too.</summary>
    private static readonly Dictionary<string, string> AlsoLeftOut = new()
    {
        ["MoveLocation"] = "moves the location heights are read through: GroundZ on every machine, and ITerrainWorld.LocationZ, which Terrain.LocalHeight calls inside Local.For; only GetLocationZ, machine-local, reads the place back",
    };

    private static readonly string DebugLua = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Moonwell", "moonwell.debug.lua"));

    // shortcut: a release build has no IDebugWorld, so the natives that world reaches are missing from what the worlds reach and
    // the list of moonwell.debug.lua, written for a development build, cannot match; this runs only in Debug. Revisit if the
    // debug world is compiled into release builds.
#if DEBUG
    [Fact]
#else
    [Fact(Skip = "Compares the list of a development build's moonwell.debug.lua with the natives its worlds reach, which include the debug world's, compiled only in Debug.")]
#endif
    public void The_wrapped_natives_are_those_the_worlds_reach()
    {
        var reached = GameChanging.Members.Values.SelectMany(natives => natives).Where(name => !AlsoLeftOut.ContainsKey(name)).ToHashSet(StringComparer.Ordinal);
        var made = reached.Where(MakesHandle).Order(StringComparer.Ordinal).ToList();
        var changed = reached.Where(name => !MakesHandle(name)).Order(StringComparer.Ordinal).ToList();

        Assert.True(made.SequenceEqual(Listed("guardMade")), "local guardMade should be:\n" + LuaList(made));
        Assert.True(changed.SequenceEqual(Listed("guardChanged")), "local guardChanged should be:\n" + LuaList(changed));
    }

    [Fact]
    public void The_natives_only_one_machine_members_reach_are_left_out_with_why()
    {
        var reached = GameChanging.Members.Values.SelectMany(natives => natives).ToHashSet(StringComparer.Ordinal);
        var leftOut = GameChanging.OneMachineMembers.Values.SelectMany(natives => natives).Where(name => !reached.Contains(name)).Concat(AlsoLeftOut.Keys).Distinct().Order(StringComparer.Ordinal).ToList();

        Assert.NotEmpty(leftOut);
        Assert.All(AlsoLeftOut.Keys, name => Assert.Contains(name, reached));
        Assert.All(leftOut, name => Assert.Matches(new Regex("^-- +" + name + ": \\S", RegexOptions.Multiline), DebugLua));
    }

    // Whether a native is tagged as making a handle; the rest of the reached ones are tagged as changing the game.
    private static bool MakesHandle(string name)
    {
        return typeof(Natives).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(method => method.Name == name).Any(method => method.IsDefined(typeof(CreatesHandleAttribute)));
    }

    private static List<string> Listed(string table)
    {
        var body = Regex.Match(DebugLua, "local " + table + @" = \{(.*?)\}", RegexOptions.Singleline);
        Assert.True(body.Success, "moonwell.debug.lua has no local " + table);
        return Regex.Matches(body.Groups[1].Value, "\"(\\w+)\"").Select(match => match.Groups[1].Value).ToList();
    }

    private static string LuaList(List<string> names)
    {
        var lines = new List<string>();
        var line = " ";
        foreach (var name in names)
        {
            var item = " \"" + name + "\",";
            if (line.Length + item.Length > 120)
            {
                lines.Add(line);
                line = " ";
            }

            line += item;
        }

        lines.Add(line);
        return string.Join("\n", lines);
    }

    private static string RepoRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Moonwell.slnx")))
        {
            folder = folder.Parent!;
        }

        return folder.FullName;
    }
}
