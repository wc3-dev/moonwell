using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Moonwell.Build
{
    /// <summary>Runs <c>dotnet build</c> on a map project.</summary>
    public static class DotnetBuild
    {
        // CS0234 names the missing type, then the namespace it was looked for in, each in the quotes of the compiler's language;
        // the project's path in brackets after the message is left out.
        private static readonly Regex MovedName = new Regex(@"error CS0234:[^\[]*\W(AttackType|DefenseType)\W[^\[]*\WMoonwell\.Objects\W", RegexOptions.CultureInvariant);

        private const string GameOnly = "-p:MoonwellGameOnly=true";

        // CS0246 names a type that binds to nothing, such as AttackType in a file with only using Moonwell.Objects.
        private static readonly Regex UnboundName = new Regex(@"error CS0246:[^\[]*\W(AttackType|DefenseType)\W", RegexOptions.CultureInvariant);

        // An error line of dotnet's output, a compiler's (path(line,column): error CS0103: text [project]) or NuGet's
        // (path : error NU1102: text [project]) or a target's own (path(line,column): error : text [project]), with the project's path in brackets after it left out.
        private static readonly Regex ErrorLine = new Regex(@"^(?<line>.*?:\s*error\s+(?:[A-Za-z]+\d+\s*)?:.*?)(?:\s+\[[^\]]*\])?\s*$", RegexOptions.CultureInvariant);

        // The error lines ErrorLines keeps: enough to say why, short enough to read in a terminal.
        private const int MostErrorLines = 10;

        /// <summary>
        /// Builds the project, streaming dotnet's output to the log, and returns the path of the built assembly; the project's
        /// <see cref="MapProject.Symbols"/> and sources become the ones the compiler had.
        /// </summary>
        /// <param name="project">The map project.</param>
        /// <param name="release">True for the Release configuration, false for Debug.</param>
        /// <param name="log">Where the output of <c>dotnet build</c> goes.</param>
        /// <returns>The full path of the map's assembly.</returns>
        /// <exception cref="BuildException">The build failed.</exception>
        public static string Run(MapProject project, bool release, TextWriter log)
        {
            var configuration = release ? "Release" : "Debug";
            var written = new List<string>();

            // One MSBuild process (-m:1), compiling on dotnet's compiler server: a map is one project, or a few that build in turn,
            // and each worker process MSBuild would start, or a compiler started cold, costs more than the build it helps with.
            // MoonwellGameOnly leaves the map's build code (buildtime\) out of the compile, as Moonwell.targets reads it: the game's
            // assembly holds game code only. An editor's own build has no such property, so it shows build code its types.
            var build = Dotnet(project, new[] { "build", project.ProjectFile, "-c", configuration, "-nologo", "-m:1", GameOnly }, log, written.Add);
            if (build != 0)
            {
                var hints = MovedHints(written).Concat(BindingHints(written, project)).ToList();
                throw new BuildException(hints.Count == 0 ? "dotnet build failed" : "dotnet build failed" + Environment.NewLine + string.Join(Environment.NewLine, hints));
            }

            // AddImplicitDefineConstants adds the SDK's symbols (NET, NET10_0_OR_GREATER) to DefineConstants, as the compile does.
            var captured = new StringWriter();
            // NoWarn, the two analyzer switches and the analyzer config files are what Silenced lists.
            var query = Dotnet(project, new[] { "msbuild", project.ProjectFile, "-t:AddImplicitDefineConstants", "-getProperty:TargetPath", "-getProperty:DefineConstants", "-getProperty:NoWarn", "-getProperty:RunAnalyzers", "-getProperty:RunAnalyzersDuringBuild", "-getItem:Compile", "-getItem:EditorConfigFiles", "-p:Configuration=" + configuration, GameOnly, "--disable-build-servers" }, captured);
            var text = captured.ToString();
            var start = text.IndexOf('{');
            if (query != 0 || start < 0)
            {
                log.Write(text);
                throw new BuildException("dotnet msbuild could not find the built assembly");
            }

            using var answer = JsonDocument.Parse(text.Substring(start, text.LastIndexOf('}') - start + 1));
            var properties = answer.RootElement.GetProperty("Properties");
            project.Symbols = (properties.GetProperty("DefineConstants").GetString() ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            List<string> Paths(string item) => answer.RootElement.TryGetProperty("Items", out var items) && items.TryGetProperty(item, out var found)
                ? found.EnumerateArray().Select(one => one.GetProperty("FullPath").GetString()!).ToList()
                : new List<string>();
            project.Sources = Paths("Compile");
            project.ConfigFiles = Paths("EditorConfigFiles");
            project.NoWarn = properties.GetProperty("NoWarn").GetString() ?? string.Empty;
            project.AnalyzersOff = new[] { "RunAnalyzers", "RunAnalyzersDuringBuild" }
                .FirstOrDefault(name => string.Equals(properties.GetProperty(name).GetString(), "false", StringComparison.OrdinalIgnoreCase));
            return properties.GetProperty("TargetPath").GetString() is { Length: > 0 } targetPath
                ? targetPath
                : throw new BuildException("dotnet msbuild could not find the built assembly");
        }

        /// <summary>
        /// The MW0011 text for each choice enum that left <c>Moonwell.Objects</c> and that an error CS0234
        /// (<c>Moonwell.Objects.AttackType</c>) or CS0246 (<c>AttackType</c>, which binds to nothing) of the output names. The
        /// analyzer reports it in a method body; a name in a declaration (a field's type, a <c>using static</c>) stops the compiler
        /// before analyzers run, so the build says it here.
        /// </summary>
        /// <param name="lines">The lines <c>dotnet build</c> wrote.</param>
        /// <returns>The hints, one for each enum named, in the order of the first error naming it.</returns>
        internal static IReadOnlyList<string> MovedHints(IEnumerable<string> lines)
        {
            var hints = new List<string>();
            foreach (var line in lines)
            {
                var found = MovedName.Match(line);
                var written = "Moonwell.Objects.";
                if (!found.Success)
                {
                    found = UnboundName.Match(line);
                    written = string.Empty;
                }

                if (found.Success)
                {
                    var name = found.Groups[1].Value;
                    var hint = $"{written}{name} is Moonwell.{name} since Moonwell 0.2.1, which the damage package uses too: write Moonwell.{name}, or {name} with using Moonwell";
                    if (!hints.Contains(hint))
                    {
                        hints.Add(hint);
                    }
                }
            }

            return hints;
        }

        // shortcut: only CS0117 is read, which needs the class to exist; a library whose names are all hidden has no class, and C# gets
        // CS0234 naming no member. Revisit if a map's explicit library binds nothing (old_map.lua always binds its start functions).
        // CS0117 names the class, then the member it lacks, each in the quotes of the compiler's language (so any of several): 'OldMap' does not contain a
        // definition for 'udg_Gold'.
        private static readonly Regex NoMember = new Regex(@"error CS0117:[^\[]*?['‘’""“”«»](?<class>[A-Za-z_][A-Za-z0-9_]*)['‘’""“”«»][^\[]*?['‘’""“”«»](?<member>[A-Za-z_][A-Za-z0-9_]*)['‘’""“”«»]", RegexOptions.CultureInvariant);

        /// <summary>The warnings of <see cref="BindingHints(IEnumerable{string}, IReadOnlyList{ValueTuple{string, IReadOnlyList{string}}})"/> for the project's own Lua libraries.</summary>
        /// <param name="lines">The lines <c>dotnet build</c> wrote.</param>
        /// <param name="project">The map project.</param>
        internal static IReadOnlyList<string> BindingHints(IEnumerable<string> lines, MapProject project)
        {
            var errors = lines.ToList();
            if (!errors.Any(line => NoMember.IsMatch(line)))
            {
                return new List<string>();
            }

            var libraries = LuaLibraries.Files(project)
                .Select(file => (Path.GetRelativePath(project.Folder, file), (IReadOnlyList<string>)File.ReadAllLines(file)))
                .ToList();
            return BindingHints(errors, libraries);
        }

        /// <summary>
        /// A warning for each member that an error CS0117 (<c>'OldMap' does not contain a definition for 'udg_Gold'</c>) names of a
        /// <c>Lua</c> class when the library's file, which starts with <c>---@bindings explicit</c>, defines it but leaves it out of
        /// the bindings: no <c>---@binding</c> above it, no <c>---@type</c> on a global, or <c>---@private</c>.
        /// </summary>
        /// <param name="lines">The lines <c>dotnet build</c> wrote.</param>
        /// <param name="libraries">The project's Lua libraries: each file's path in the project, and its lines.</param>
        /// <returns>The warnings, one for each name, in the order of the first error naming it.</returns>
        internal static IReadOnlyList<string> BindingHints(IEnumerable<string> lines, IReadOnlyList<(string Path, IReadOnlyList<string> Lines)> libraries)
        {
            var hints = new List<string>();
            foreach (var line in lines)
            {
                var found = NoMember.Match(line);
                if (!found.Success)
                {
                    continue;
                }

                foreach (var (path, content) in libraries.Where(library => LuaLibraries.ExplicitBindings(library.Lines)))
                {
                    foreach (var name in LuaLibraries.Hidden(content, LuaLibraries.ClassName(path)))
                    {
                        if (name.Table != found.Groups["class"].Value || name.Name != found.Groups["member"].Value)
                        {
                            continue;
                        }

                        var where = $"{path.Replace('/', '\\')}:{name.Line}";
                        var use = $"Lua.{name.Table}.{name.Name}";
                        string hint;
                        if (name.Private)
                        {
                            hint = $"warning: {where}: {name.Name} is ---@private, so it is private to the old script and C# can't use {use}";
                        }
                        else if (name.IsGlobal && name.Untyped)
                        {
                            hint = name.Marked
                                ? $"warning: {where}: {name.Name} has no ---@type comment, so C# can't use {use}; put ---@type in the comments right above it"
                                : $"warning: {where}: {name.Name} has no ---@binding above it, so C# can't use {use}; put ---@binding in the comments right above it, and a ---@type comment too";
                        }
                        else
                        {
                            hint = $"warning: {where}: {name.Name} has no ---@binding above it, so C# can't use {use}; put ---@binding in the comments right above it";
                        }

                        if (!hints.Contains(hint))
                        {
                            hints.Add(hint);
                        }
                    }
                }
            }

            return hints;
        }

        /// <summary>
        /// The error lines of <c>dotnet build</c>'s output, each once (dotnet repeats them in its summary), without the project's
        /// path after them, at most ten, and a last line counting the rest.
        /// </summary>
        /// <param name="lines">The lines <c>dotnet build</c> wrote.</param>
        /// <returns>The error lines, in the order first written.</returns>
        internal static IReadOnlyList<string> ErrorLines(IEnumerable<string> lines)
        {
            var errors = lines.Select(line => ErrorLine.Match(line))
                .Where(found => found.Success)
                .Select(found => found.Groups["line"].Value.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();
            return errors.Count <= MostErrorLines
                ? errors
                : errors.Take(MostErrorLines).Append($"and {errors.Count - MostErrorLines} more").ToList();
        }

        private static int Dotnet(MapProject project, string[] arguments, TextWriter output, Action<string>? seen = null)
        {
            var start = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = project.Folder,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            using var process = new Process { StartInfo = start };
            var gate = new object();
            DataReceivedEventHandler forward = (_, line) =>
            {
                if (line.Data != null)
                {
                    lock (gate)
                    {
                        output.WriteLine(line.Data);
                        seen?.Invoke(line.Data);
                    }
                }
            };
            process.OutputDataReceived += forward;
            process.ErrorDataReceived += forward;
            try
            {
                process.Start();
            }
            catch (System.ComponentModel.Win32Exception)
            {
                throw new BuildException("dotnet is not installed or not on the PATH");
            }

            process.StandardInput.Close();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();
            return process.ExitCode;
        }
    }
}
