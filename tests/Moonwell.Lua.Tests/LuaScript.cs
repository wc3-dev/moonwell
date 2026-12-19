using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using CSharpLua.CoreSystem;
using Moonwell.Build;
using Moonwell.TestLua;
using War3Net.Build;

namespace Moonwell.Lua.Tests;

internal static class LuaScript
{
    private static List<string> output = new List<string>();

    public static string RepoRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    /// <summary>
    /// Compiles a project as a map build compiles a map without Moonwell.Objects (LuaCompiler.Compile, as MapBuild calls it): a
    /// copy of the project with the test map is a map project, its lua folder's libraries given bindings as a map build gives them, whose files are marked for the line table (MarkedProject,
    /// LineMarks) and compiled by CSharp.lua with DEBUG and MOONWELL_LUA for a development build, MOONWELL_LUA alone and no
    /// comments for a release build; the script is linked with CSharp.lua's core and the Lua that Moonwell.Natives.dll and
    /// Moonwell.dll carry (ScriptLibraries), trimmed, and given its line table. What a map build adds besides (the map's entry,
    /// its objects, the placed things) is no part of the cases. The copy is made in the folder temp and deleted after the compile.
    /// </summary>
    public static string Compile(string csproj, bool release, string temp)
    {
        var folder = Path.Combine(temp, "moonwell-lua-" + Guid.NewGuid().ToString("N"));
        try
        {
            Rewritten(csproj, folder);
            var mapFolder = Path.Combine(folder, "map");
            Directory.CreateDirectory(mapFolder);
            foreach (var file in Directory.EnumerateFiles(Path.Combine(RepoRoot, "tests", "Moonwell.Lua.Tests", "map")))
            {
                File.Copy(file, Path.Combine(mapFolder, Path.GetFileName(file)));
            }

            var project = MapProject.Find(folder);
            LuaLibraries.WriteBindings(project);
            var map = War3Net.Build.Map.Open(project.MapFolder, War3Net.Build.MapFiles.All & ~War3Net.Build.MapFiles.Triggers & ~War3Net.Build.MapFiles.CustomTextTriggers);

            // The libraries the script is linked with are read from beside the project's assembly, as a map build reads them from
            // beside the map's: here the ones this test was built with.
            var assembly = Path.Combine(AppContext.BaseDirectory, Path.GetFileNameWithoutExtension(csproj) + ".dll");
            var script = Header() + "\n" + LuaCompiler.Compile(project, map, assembly, release);

            // Kept beside the test's own files, where the next run replaces it, so a Lua error naming a line of the script can be looked up.
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, release ? "cases-release.lua" : "cases-development.lua"), script);

            return script;
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>The first line of a built script: the compiler and the core's versions it was made with, and a hash of the core files in bin (J830).</summary>
    public static string Header()
    {
        return "-- built with CSharp.lua " + VersionOf(typeof(CSharpLua.Compiler)) + ", core " + VersionOf(typeof(CSharpLua.CoreSystem.CoreSystemProvider)) + ", core files " + CoreFilesHash();
    }

    private static string VersionOf(Type type)
    {
        var version = type.Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? type.Assembly.GetName().Version.ToString();
        var plus = version.IndexOf('+');
        return plus < 0 ? version : version.Substring(0, plus);
    }

    /// <summary>A hash of the names and the text of the core's files as this test's bin holds them, which is what the script is linked with.</summary>
    public static string CoreFilesHash()
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        foreach (var file in CoreSystemProvider.GetCoreSystemFiles().OrderBy(one => one, StringComparer.Ordinal))
        {
            var name = Encoding.UTF8.GetBytes(file + "\n");
            sha.TransformBlock(name, 0, name.Length, null, 0);
            var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, file));
            sha.TransformBlock(bytes, 0, bytes.Length, null, 0);
        }

        sha.TransformFinalBlock(new byte[0], 0, 0);
        return Convert.ToHexString(sha.Hash).Substring(0, 16).ToLowerInvariant();
    }

    // A copy of the project with its project references made absolute; the projects it references are compiled as they are,
    // as a map's packages are.
    private static string Rewritten(string csproj, string folder)
    {
        var source = Path.GetDirectoryName(Path.GetFullPath(csproj));
        var files = new List<string>();
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            var top = relative.Split(Path.DirectorySeparatorChar)[0];
            // The C# and the map's Lua libraries in its lua folder.
            var kept = file.EndsWith(".cs", StringComparison.Ordinal) || (top == "lua" && file.EndsWith(".lua", StringComparison.Ordinal));
            if (!kept || top.Equals("bin", StringComparison.OrdinalIgnoreCase) || top.Equals("obj", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var target = Path.Combine(folder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(file, target);
            files.Add(relative);
        }

        var project = Path.Combine(folder, Path.GetFileName(csproj));
        var text = Regex.Replace(
            File.ReadAllText(csproj),
            "(<ProjectReference Include=\")([^\"]+)\"",
            match => match.Groups[1].Value + Path.GetFullPath(Path.Combine(source, match.Groups[2].Value)) + "\"");
        File.WriteAllText(project, text);

        return project;
    }

    /// <summary>
    /// Runs a script's main in a Lua made as like the game's as NLua allows, and returns what it printed.
    /// <para>
    /// The game's Lua has no collectgarbage, dofile, loadfile, debug, io, package or require, and its os only clock, date,
    /// difftime and time (game-facts, Lua runtime): they are taken out before the script loads, so CoreSystem's own copies
    /// of them are nil too, as in the game. The debug library is put back once the script is loaded (the leak check's holder walk follows a closure's upvalues with it where there is one). The cases that read Lua's memory on purpose (MissCases) call the host's
    /// collectgarbage under the name LuaHostCollectGarbage, which only this host has. CoreSystem takes other paths without
    /// the debug library (numbers, booleans and nil get no methods or operators, C21).
    /// </para>
    /// <para>
    /// The game's globals are those of GameStandIn (tests/Shared), which Moonwell.Build.Tests runs built maps in: each
    /// native and function of the game's common.j and Blizzard.j is a function that gives its type's zero (GetCameraMargin
    /// 0.0, which main adds to a number) or nil for a handle, and each of their globals has its value. Reading any other
    /// global the script has not set is an error naming it, so a misspelt or missing native fails here instead of reading
    /// nil; a global the game leaves out still reads nil, as there.
    /// </para>
    /// <para>
    /// What this host cannot show: NLua runs Lua 5.4 with 64-bit integers and doubles, where the game runs 5.3 with 32-bit
    /// integers and single floats. No case here sees an integer wrap at 2^31, a float rounded to single precision or printed
    /// as the game prints it, the game's math.ceil(0.0) of 1, or a call to what only 5.4 has (warn, coroutine.close).
    /// </para>
    /// <para>caseFilter is Cases.InFilter's: a list of case names and prefixes, and only those cases run (null or empty: every case).</para>
    /// </summary>
    public static List<string> Run(string script, string caseFilter = null)
    {
        output = new List<string>();
        // The stand-in disposes the host.
        var lua = new NLua.Lua();
        lua.DoString("LuaHostCollectGarbage = collectgarbage; LuaHostDebug = debug");
        using var game = new GameStandIn(lua);
        // The strings natives the cases read (Text.ToInt and ToReal): the game's S2I and S2R as game facts record them, in
        // Lua's doubles (this host has no single floats, so ToReal's float sum is tested in Moonwell.Tests).
        game.Give("S2I", "function(s) local sign, digits = string.match(s, '^%s*([-+]?)(%d*)'); local n = tonumber(digits) or 0; n = math.min(n, 2147483648); if sign == '-' then n = -n end; return math.max(-2147483648, math.min(2147483647, math.tointeger(n) or n)) end");
        game.Give("S2R", "function(s) local sign, whole, fraction = string.match(s, '^([-+]?)(%d*)%.?(%d*)'); local n = tonumber((whole ~= '' and whole or '0') .. '.' .. (fraction ~= '' and fraction or '0')); if sign == '-' then n = -n end; return n end");
        lua.RegisterFunction("print", null, typeof(LuaScript).GetMethod(nameof(Print)));
        game.Run(script);

        // The cases' logged errors are compared with .NET's, which have no C# location: the line table is emptied, so an error's
        // location is still looked for and none is found. ErrorLinesTests (Moonwell.Build.Tests) checks the locations in a built map.
        game.Run("MoonwellLines = { files = {}, map = \"\" }");
        // The debug library comes back after the script is loaded, so CoreSystem has taken its paths without it, as in the game, and only the leak check's holder walk (a closure's upvalues) reads it, as it does where there is one.
        game.Run("debug = LuaHostDebug");
        // Only the cases the filter names run (Cases.InFilter); none set, every case does.
        if (!string.IsNullOrEmpty(caseFilter))
        {
            game.Run("MoonwellCaseFilter = \"" + caseFilter.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"");
        }

        game.Run("main()");
        return output;
    }

    public static void Print(string line)
    {
        output.Add(line);
    }
}
