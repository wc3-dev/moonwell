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
        /// <returns>The script, also set on <paramref name="map"/>.</returns>
        /// <exception cref="BuildException">There is no game to read common.j and Blizzard.j from, the C# does not compile to Lua, or Lua does not load the script.</exception>
        public static string Compile(MapProject project, War3Net.Build.Map map, string targetPath, bool release)
        {
            var script = Compile(project, map, targetPath, release, null, out var files);
            LuaLoad.Check(script, files);
            script = LineTable.Apply(script, files);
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
            bool trees = false)
        {
            ObjectStubs.Write(project, declarations.Used, declarations.Support);
            var script = Compile(project, map, targetPath, release, ObjectLua.Definitions(declarations.Used), out var files);
            var named = new Dictionary<string, string>(declarations.StandardClassIds, StringComparer.Ordinal);
            foreach (var entry in ids)
            {
                named[entry.Key] = entry.Value;
            }

            script = ObjectLua.AddToInit(script, declarations.Used);
            // A standard class reads its type as World Editor changed it, and a type's default object any type World Editor makes.
            var mapTypes = MapTypes.Read(project.MapFolder, map.TriggerStrings, standard);
            script = ObjectLua.Values(script, declarations, named, standard, set, mapTypes, trees);
            LuaLoad.Check(script, files);
            script = LineTable.Apply(script, files);
            map.Script = script;
            return script;
        }

        // The objects' library, when given, is linked after moonwell.lua, just before the compiled code. CSharp.lua compiles the
        // marked copy of the project; files gives its marked files for the line table, which the callers add last.
        private static string Compile(MapProject project, War3Net.Build.Map map, string targetPath, bool release, string? objects, out IReadOnlyList<string> files)
        {
            var (commonJ, blizzardJ) = GameScripts.Find(null, GameScripts.CacheRoot);

            var luaFolder = Path.Combine(project.GeneratedFolder, "lua");
            var libraries = ScriptLibraries.Extract(targetPath, luaFolder, !release);
            if (objects != null)
            {
                var path = Path.Combine(luaFolder, "objects.lua");
                File.WriteAllText(path, objects);
                libraries.Add(path);
            }

            // The map's own Lua libraries come last, so the map's code finds what they define.
            libraries.AddRange(LuaLibraries.Files(project));

            // The symbols dotnet build compiled with, so the Lua runs the code the map's assembly has, and the line marks see it too.
            // A development build's loops call the loop guard, which only its moonwell.debug.lua defines.
            var symbols = CompiledFiles.LuaSymbols(project, release);
            var marked = MarkedProject.Stage(project, symbols, !release);
            files = marked.Files;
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
                result = ScriptBuilder.WithScriptDestructables(map, () => map.CompileScript(compiler, builder, libraries, commonJ, blizzardJ));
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
