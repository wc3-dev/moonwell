using System.Diagnostics;
using System.Text.RegularExpressions;
using CSharpLua;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using War3Net.Build;
using War3Net.Build.Extensions;

namespace Moonwell.Build
{
    /// <summary>Compiles the map project's C# to the map's Lua script.</summary>
    public static class LuaCompiler
    {
        /// <summary>Compiles the project with CSharp.lua and writes the map's script, with <c>main</c> and <c>config</c>, into the map.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="map">The opened source map.</param>
        /// <param name="targetPath">The map's built assembly; the Moonwell libraries are next to it.</param>
        /// <param name="release">True compiles with <c>RELEASE</c> in place of <c>DEBUG</c>, and drops comments.</param>
        /// <param name="log">Where the time of each part goes, as a line only a verbose build shows; none when null.</param>
        /// <param name="orderedDictionaries">Whether the script is linked with the insertion-ordered <c>Dictionary</c> (the map class's <c>OrderedDictionaries</c>).</param>
        /// <returns>The script, also set on <paramref name="map"/>.</returns>
        /// <exception cref="BuildException">There is no game to read common.j and Blizzard.j from, the C# does not compile to Lua, or Lua does not load the script.</exception>
        public static string Compile(MapProject project, War3Net.Build.Map map, string targetPath, bool release, TextWriter? log = null, bool orderedDictionaries = false)
        {
            var script = Compile(project, map, targetPath, release, null, null, log, orderedDictionaries, out var files, out _);
            script = Timed(log, "check that Lua loads the script", () =>
            {
                LuaLoad.Check(script, files);
                return script;
            });
            script = Timed(log, "line table", () => LineTable.Apply(script, files));
            map.Script = script;
            return script;
        }

        /// <summary>
        /// Compiles the project with CSharp.lua, linked with the Lua of the classes of <c>Moonwell.Objects</c> it uses, adds those
        /// classes to <c>System.init</c> and appends their fields' values, and writes the map's script into the map.
        /// </summary>
        /// <param name="project">The map project.</param>
        /// <param name="map">The opened source map.</param>
        /// <param name="targetPath">The map's built assembly; the Moonwell libraries are next to it.</param>
        /// <param name="release">True compiles with <c>RELEASE</c> in place of <c>DEBUG</c>, and drops comments.</param>
        /// <param name="declarations">What the map declares and the classes it uses.</param>
        /// <param name="ids">The object id of each declared class.</param>
        /// <param name="standard">The standard data.</param>
        /// <param name="set">The tables values are read from (<see cref="GameData.ValueSet"/>): null for the base tables.</param>
        /// <param name="trees">Whether the map calls IsTree or references the interactions package, so that the script gets the table of tree types.</param>
        /// <param name="log">Where the time of each part goes, as a line only a verbose build shows; none when null.</param>
        /// <param name="orderedDictionaries">Whether the script is linked with the insertion-ordered <c>Dictionary</c> (the map class's <c>OrderedDictionaries</c>).</param>
        /// <param name="stock">The map class's <c>StockAssets</c> setting; null for <c>None</c>. The default values of a unit or item type the build writes the Classic look of (a footman's scale) are read as Classic.</param>
        /// <returns>The script, also set on <paramref name="map"/>.</returns>
        /// <exception cref="BuildException">There is no game to read common.j and Blizzard.j from, the C# does not compile to Lua, a declared list names a class with no id, an object file cannot be read, or Lua does not load the script.</exception>
        public static string Compile(
            MapProject project,
            War3Net.Build.Map map,
            string targetPath,
            bool release,
            DeclarationSet declarations,
            IReadOnlyDictionary<string, string> ids,
            StandardData standard,
            string? set,
            bool trees = false,
            TextWriter? log = null,
            bool orderedDictionaries = false,
            StockAssets? stock = null)
        {
            ObjectStubs.Write(project, declarations.Used, declarations.Support);

            // The object classes that only declare are left out of CSharp.lua's compile and written with the objects' library (J271).
            var leftOut = Timed(log, "find the object classes that only declare", () => LeftOutClasses.Find(targetPath, declarations.Objects));
            IReadOnlyDictionary<string, string> written = new Dictionary<string, string>();
            var script = Compile(project, map, targetPath, release, leftOut, marked =>
            {
                written = marked.LeftOut;
                return ObjectLua.Definitions(declarations.Used, written);
            }, log, orderedDictionaries, out var files, out var gameNames);
            if (log != null)
            {
                log.WriteLine($"time: {written.Count} of {declarations.Objects.Count} object classes only declare and are written without CSharp.lua");
            }

            var named = new Dictionary<string, string>(declarations.StandardClassIds, StringComparer.Ordinal);
            foreach (var entry in ids)
            {
                named[entry.Key] = entry.Value;
            }

            script = ObjectLua.AddToInit(script, declarations.Used, written);
            script = Timed(log, "object values", () =>
            {
                // A standard class reads its type as World Editor changed it, and a type's default object any type World Editor makes.
                var mapTypes = MapTypes.Read(project.MapFolder, map.TriggerStrings, standard);
                return ObjectLua.Values(script, declarations, named, standard, set, mapTypes, trees, stock);
            });
            script = Timed(log, "check that Lua loads the script", () =>
            {
                LuaLoad.Check(script, files);
                return script;
            });
            Timed(log, "construct the declared classes in Lua", () =>
            {
                LuaLoad.Construct(script, gameNames, declarations.Objects.Select(declared => declared.ClassName).ToList(), files);
                return script;
            });
            script = Timed(log, "line table", () => LineTable.Apply(script, files));
            map.Script = script;
            return script;
        }

        // Runs one part of the compile and logs how long it took, as "time: <part> <seconds>s", which only a verbose build shows.
        private static T Timed<T>(TextWriter? log, string part, Func<T> run)
        {
            var clock = Stopwatch.StartNew();
            var result = run();
            log?.WriteLine(FormattableString.Invariant($"time: {part} {clock.Elapsed.TotalSeconds:0.0}s"));
            return result;
        }

        // The objects' library, when given, is linked after moonwell.lua, just before the compiled code; it is written once the marked
        // copy is staged, from which classes the copy holds as stubs. CSharp.lua compiles the marked copy of the project; files gives
        // its marked files for the line table, which the callers add last.
        private static string Compile(
            MapProject project,
            War3Net.Build.Map map,
            string targetPath,
            bool release,
            IReadOnlyDictionary<string, string>? leftOut,
            Func<MarkedProject, string>? objectsLibrary,
            TextWriter? log,
            bool orderedDictionaries,
            out IReadOnlyList<string> files,
            out IReadOnlyCollection<string> gameNames)
        {
            var fallback = string.IsNullOrEmpty(Environment.GetEnvironmentVariable(GameScripts.Variable))
                ? Path.Combine(project.BuildFolder, "scripts")
                : null;
            var (commonJ, blizzardJ) = GameScripts.Find(null, GameScripts.CacheRoot, fallback, log);
            gameNames = GameScripts.Names(commonJ, blizzardJ);

            var luaFolder = Path.Combine(project.GeneratedFolder, "lua");
            var libraries = ScriptLibraries.Extract(targetPath, luaFolder, !release, orderedDictionaries);

            // The symbols dotnet build compiled with, so the Lua runs the code the map's assembly has, and the line marks see it too.
            // A development build's loops call the loop guard, which only its moonwell.debug.lua defines.
            var symbols = CompiledFiles.LuaSymbols(project, release);
            var marked = Timed(log, "copy and mark the source", () => MarkedProject.Stage(project, symbols, !release, leftOut));
            files = marked.Files;
            var objects = objectsLibrary?.Invoke(marked);
            if (objects != null)
            {
                var path = Path.Combine(luaFolder, "objects.lua");
                File.WriteAllText(path, objects);
                libraries.Add(path);
            }

            // The map's own Lua libraries come last, so the map's code finds what they define.
            libraries.AddRange(LuaLibraries.Files(project));

            // A native's call is its template, _G.X(...), so no name of the map's hides it; this meta file makes the class Natives the
            // table _G, so a native as a method group is _G.X too, where CSharp.lua would write Moonwell.Natives.X, a table the game lacks.
            var meta = Path.Combine(project.GeneratedFolder, "natives.meta.xml");
            File.WriteAllText(meta, "<meta><assembly><namespace name=\"Moonwell\"><class name=\"Natives\" Name=\"_G\" /></namespace></assembly></meta>");
            var compiler = new Compiler(marked.ProjectFile, project.GeneratedFolder, string.Empty, meta, null!, "*", "-define:" + string.Join(";", symbols), false, null!, string.Empty)
            {
                IsExportMetadata = false,
                IsModule = false,
                IsInlineSimpleProperty = false,
                IsPreventDebugObject = true,
                IsCommentsDisabled = release,
            };

            var builder = new ScriptBuilder();
            CompileResult result;
            try
            {
                result = Timed(log, "CSharp.lua", () => ScriptBuilder.WithScriptDestructables(map, () => map.CompileScript(compiler, builder, libraries, commonJ, blizzardJ)));
            }
            catch (CompilationErrorException failure)
            {
                // CSharp.lua's own translation errors; a Roslyn error comes back as a result below.
                throw new BuildException(marked.Unstage(failure.Message));
            }
            catch (BugErrorException failure)
            {
                // CSharp.lua stops on a form it cannot compile ("a" + true + null); say where, in the project's file.
                throw new BuildException(marked.Unstage(CompilerStop(failure)));
            }
            catch (InvalidOperationException failure) when (map.Info is null || map.Environment is null)
            {
                // The fork's script builder refuses a map with no info or no environment file (W2).
                throw new BuildException(failure.Message + " Save the map in World Editor.");
            }
            if (!result.Success)
            {
                var failures = result.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToList();
                var errors = failures.Select(diagnostic => marked.Unstage(diagnostic.ToString())).ToList();

                // dotnet build compiled the same code, so an error inside a nameof is a name missing from the stubs: the stubs read the
                // map's source for nameof, but a library's only for what its assembly references.
                if (objects != null && failures.Any(IsInNameof))
                {
                    errors.Add("CSharp.lua sees only the members of Moonwell.Objects that the map's code names, and of a library of the map's own those its assembly references: a name a library uses only in nameof is not one");
                }

                throw new BuildException(string.Join(Environment.NewLine, errors));
            }

            var script = ScriptLibraries.Trim(map.Script ?? throw new BuildException("CSharp.lua wrote no script"));

            var (named, placed) = PlacedWriter.Lookups(targetPath);
            return script + PlacedWriter.DestructableTable(project, map, named, placed);
        }

        private static bool IsInNameof(Diagnostic diagnostic)
        {
            var tree = diagnostic.Location.SourceTree;
            return tree != null && tree.GetRoot().FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).AncestorsAndSelf()
                .Any(node => node is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } });
        }

        // CSharp.lua's message starts with Roslyn's SourceLocation(path@line:column) of the statement it stopped in, or of the
        // class for a member with no statements. The build gives path(line,column), as dotnet build does.
        private static string CompilerStop(BugErrorException failure)
        {
            var at = Regex.Match(failure.Message, @"^SourceLocation\((.+)@(\d+):(\d+)\)");
            var where = at.Success ? $"{at.Groups[1].Value}({at.Groups[2].Value},{at.Groups[3].Value}): " : string.Empty;
            // With no place and no inner error, the message is the compiler's own reason ("check depend failed, A, B: Compiler
            // has a bug, ..."), kept up to its boilerplate.
            var own = failure.Message.Split(new[] { ": Compiler has a bug" }, StringSplitOptions.None)[0];
            var cause = failure.InnerException is { } error ? $" ({error.GetType().Name}: {error.Message})"
                : !at.Success && own.Length > 0 ? $" ({own})" : string.Empty;
            return where + "CSharp.lua cannot compile this code" + cause + "; write it another way. The guide's section \"C# the game's Lua cannot run\" lists the forms known to stop it";
        }
    }
}
