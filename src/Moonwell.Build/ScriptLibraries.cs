using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using CSharpLua.CoreSystem;

namespace Moonwell.Build
{
    /// <summary>Collects the Lua files the map's script is linked with.</summary>
    public static class ScriptLibraries
    {
        private const string NativesLibrary = "Moonwell.Natives.dll";
        private const string NativesResource = "Moonwell.Natives.types.lua";
        private const string MoonwellLibrary = "Moonwell.dll";
        private const string MoonwellResource = "Moonwell.moonwell.lua";
        private const string DebugResource = "Moonwell.moonwell.debug.lua";
        private const string OrderedResource = "Moonwell.moonwell.ordered.lua";

        /// <summary>
        /// The groups of CSharp.lua's core files a map rarely uses, which <see cref="Trim"/> leaves out when nothing names them:
        /// numerics (vectors, matrices, quaternions, complex numbers) and threading (tasks, async, threads) by their folder, and
        /// single files: spans and their extension methods, the collections besides List, Dictionary, HashSet and SortedSet,
        /// Random, Console and File (which defines nothing where there is no io, as in the game). A core file the trim always
        /// keeps names none of them (ScriptLibrariesTests checks that over the package's files), and each is linked after those it
        /// reads when it loads. Of the core files a map rarely uses, those left in are named by one that stays (Array names
        /// SortedSet), or are used through a namespace alias that every map's script has (CultureInfo's System.Globalization).
        /// </summary>
        internal static readonly TrimGroup[] TrimmedGroups =
        {
            new TrimGroup("Numerics", "Numerics/", "System.Numerics"),
            new TrimGroup("Threading", "Threading/", "System.Threading"),
            new TrimGroup("Span", "Span.lua"),
            // CSharp.lua writes every call of an extension method on a span or a string in full: System.MemoryExtensions.AsSpan(text).
            new TrimGroup("MemoryExtensions", "MemoryExtensions.lua"),
            new TrimGroup("ReadOnlySpan", "ReadOnlySpan.lua"),
            new TrimGroup("Queue", "Collections/Queue.lua"),
            new TrimGroup("Stack", "Collections/Stack.lua"),
            new TrimGroup("LinkedList", "Collections/LinkedList.lua"),
            new TrimGroup("SortedList", "Collections/SortedList.lua"),
            new TrimGroup("SortedDictionary", "Collections/SortedDictionary.lua"),
            new TrimGroup("PriorityQueue", "Collections/PriorityQueue.lua"),
            new TrimGroup("Random", "Random.lua"),
            new TrimGroup("Console", "Console.lua"),
            // A use of System.IO is through the alias of its namespace (local SystemIO = System.IO).
            new TrimGroup("File", "IO/File.lua", "System.IO"),
        };

        /// <summary>Writes CSharp.lua's core files and the Lua of the map's copies of Moonwell.Natives and Moonwell into a folder.</summary>
        /// <param name="targetPath">The map's built assembly; the two Moonwell libraries are next to it.</param>
        /// <param name="folder">The folder the Moonwell files are written to; it is created when missing.</param>
        /// <returns>
        /// The paths of the files to link, in order: the core files, then <c>types.lua</c>, then <c>moonwell.lua</c>. A file
        /// of <see cref="TrimmedGroups"/> is a copy in the folder between two marker lines, for <see cref="Trim"/>.
        /// </returns>
        /// <exception cref="BuildException">A library or its embedded Lua is missing.</exception>
        public static List<string> Extract(string targetPath, string folder)
        {
            return Extract(targetPath, folder, false);
        }

        /// <summary>Writes the Lua files to link, as <see cref="Extract(string, string)"/>; a development build also links <c>moonwell.debug.lua</c>, the debug tools' Lua, after <c>moonwell.lua</c>.</summary>
        /// <param name="targetPath">The map's built assembly; the two Moonwell libraries are next to it.</param>
        /// <param name="folder">The folder the Moonwell files are written to; it is created when missing.</param>
        /// <param name="development">True for a development build.</param>
        /// <returns>The paths of the files to link, in order.</returns>
        /// <exception cref="BuildException">A library or its embedded Lua is missing.</exception>
        public static List<string> Extract(string targetPath, string folder, bool development)
        {
            return Extract(targetPath, folder, development, false);
        }

        /// <summary>Writes the Lua files to link, as <see cref="Extract(string, string, bool)"/>; with <paramref name="orderedDictionaries"/> it also links <c>moonwell.ordered.lua</c>, the insertion-ordered <c>Dictionary</c>, after <c>moonwell.lua</c> (J245).</summary>
        /// <param name="targetPath">The map's built assembly; the two Moonwell libraries are next to it.</param>
        /// <param name="folder">The folder the Moonwell files are written to; it is created when missing.</param>
        /// <param name="development">True for a development build.</param>
        /// <param name="orderedDictionaries">True when the map class sets <c>OrderedDictionaries</c>.</param>
        /// <returns>The paths of the files to link, in order.</returns>
        /// <exception cref="BuildException">A library or its embedded Lua is missing.</exception>
        public static List<string> Extract(string targetPath, string folder, bool development, bool orderedDictionaries)
        {
            var beside = Path.GetDirectoryName(Path.GetFullPath(targetPath))!;
            var natives = ReadResource(Path.Combine(beside, NativesLibrary), NativesResource, targetPath);
            var moonwell = ReadResource(Path.Combine(beside, MoonwellLibrary), MoonwellResource, targetPath);

            Directory.CreateDirectory(folder);
            var files = new List<string>();
            foreach (var file in CoreSystemProvider.GetCoreSystemFiles())
            {
                var path = Path.Combine(AppContext.BaseDirectory, file);
                var group = GroupOf(file);
                if (group == null)
                {
                    files.Add(path);
                    continue;
                }

                var copy = Path.Combine(folder, "CoreSystem", group, Path.GetFileName(file));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.WriteAllText(copy, Marked(group, File.ReadAllText(path)));
                files.Add(copy);
            }

            files.Add(Write(folder, "types.lua", natives));
            files.Add(Write(folder, "moonwell.lua", moonwell));
            if (orderedDictionaries)
            {
                files.Add(Write(folder, "moonwell.ordered.lua", ReadResource(Path.Combine(beside, MoonwellLibrary), OrderedResource, targetPath)));
            }

            if (development)
            {
                files.Add(Write(folder, "moonwell.debug.lua", ReadResource(Path.Combine(beside, MoonwellLibrary), DebugResource, targetPath)));
            }

            return files;
        }

        /// <summary>A core file's text between the two marker lines of its group, which <see cref="Trim"/> finds in the script.</summary>
        internal static string Marked(string group, string text)
        {
            return Begin(group) + "\n" + text.Replace("\r\n", "\n").TrimEnd('\n') + "\n" + End(group) + "\n";
        }

        /// <summary>
        /// Leaves out of a linked script each group of <see cref="TrimmedGroups"/> that nothing else in the script names a
        /// name of (a name a file of the group defines, or one of the group's own names, such as its namespace,
        /// <c>System.Numerics</c>), and takes the marker lines out of the groups it keeps. A group named only by groups it
        /// leaves out goes too (MemoryExtensions names Span), so it looks again until a look leaves nothing more out.
        /// </summary>
        /// <param name="script">The script CSharp.lua linked, each library file in its own <c>do ... end</c> block.</param>
        /// <returns>The script without the groups nothing uses.</returns>
        public static string Trim(string script)
        {
            bool leftOut;
            do
            {
                leftOut = false;
                foreach (var group in TrimmedGroups)
                {
                    // A file's block, from its do to its end, and the blank line after it; the linker's own line ends are \r\n.
                    var blocks = new Regex(@"do\r?\n" + Regex.Escape(Begin(group.Name)) + @"\n(.*?)\n" + Regex.Escape(End(group.Name)) + @"(?:\r?\n)+end\r?\n(?:\r?\n)?", RegexOptions.Singleline);
                    var found = blocks.Matches(script);
                    if (found.Count == 0)
                    {
                        continue;
                    }

                    var rest = blocks.Replace(script, string.Empty);
                    var names = found.SelectMany(block => DefinedNames(block.Groups[1].Value)).Concat(group.Names).Distinct();
                    if (!names.Any(name => Names(rest, name)))
                    {
                        script = rest;
                        leftOut = true;
                    }
                }
            }
            while (leftOut);

            foreach (var group in TrimmedGroups)
            {
                script = script.Replace(Begin(group.Name) + "\n", string.Empty, StringComparison.Ordinal).Replace(End(group.Name) + "\n", string.Empty, StringComparison.Ordinal);
            }

            return script;
        }

        private static string Begin(string group) => "local _ = \"moonwell trim " + group + "\"";

        private static string End(string group) => "local _ = \"moonwell trim " + group + " end\"";

        /// <summary>The group of a core file, by its folder (CoreSystem/Numerics/Vector2.lua) or by its own path under CoreSystem, or null for one of no group.</summary>
        internal static string? GroupOf(string file)
        {
            var path = file.Replace('\\', '/');
            var under = path.IndexOf("CoreSystem/", StringComparison.Ordinal);
            var relative = under < 0 ? path : path.Substring(under + "CoreSystem/".Length);
            return TrimmedGroups.FirstOrDefault(group => group.Path.EndsWith('/') ? relative.StartsWith(group.Path, StringComparison.Ordinal) : relative == group.Path)?.Name;
        }

        /// <summary>The names a core file defines: the full names it defines classes under and the System fields it sets.</summary>
        internal static IEnumerable<string> DefinedNames(string block)
        {
            foreach (Match match in Regex.Matches(block, @"(?:define|defStc|defEnum|defInf|defCls)\(""([A-Za-z0-9_.]+)""|System\.([A-Za-z0-9_]+)\s*=[^=]|function System\.([A-Za-z0-9_]+)"))
            {
                for (var group = 1; group <= 3; group++)
                {
                    if (match.Groups[group].Success)
                    {
                        yield return group == 1 ? match.Groups[group].Value : "System." + match.Groups[group].Value;
                    }
                }
            }
        }

        /// <summary>Whether the text names a dotted name as a whole, not as the start of a longer one.</summary>
        internal static bool Names(string text, string name)
        {
            return Regex.IsMatch(text, Regex.Escape(name) + @"(?![A-Za-z0-9_])");
        }

        private static string Write(string folder, string name, byte[] content)
        {
            var path = Path.Combine(folder, name);
            File.WriteAllBytes(path, content);
            return path;
        }

        private static byte[] ReadResource(string libraryPath, string resource, string targetPath)
        {
            var missing = new BuildException($"{Path.GetFileName(libraryPath)} is not next to {targetPath}");
            if (!File.Exists(libraryPath))
            {
                throw missing;
            }

            using var stream = new MemoryStream(File.ReadAllBytes(libraryPath));
            using var pe = new PEReader(stream);
            if (!pe.HasMetadata || pe.PEHeaders.CorHeader == null)
            {
                throw missing;
            }

            var metadata = pe.GetMetadataReader();
            foreach (var handle in metadata.ManifestResources)
            {
                var entry = metadata.GetManifestResource(handle);
                if (metadata.GetString(entry.Name) != resource || !entry.Implementation.IsNil)
                {
                    continue;
                }

                var section = pe.GetSectionData(pe.PEHeaders.CorHeader.ResourcesDirectory.RelativeVirtualAddress);
                var reader = section.GetReader((int)entry.Offset, section.Length - (int)entry.Offset);
                var length = reader.ReadInt32();
                return reader.ReadBytes(length);
            }

            throw new BuildException($"{Path.GetFileName(libraryPath)} next to {targetPath} has no {resource}");
        }
    }

    /// <summary>A group of core files <see cref="ScriptLibraries.Trim"/> leaves out together.</summary>
    /// <param name="Name">The group's name in its marker lines.</param>
    /// <param name="Path">Its files under CoreSystem: a folder, ending in /, or one file.</param>
    /// <param name="Names">Names that keep it besides those its files define, such as the namespace CSharp.lua aliases.</param>
    internal sealed record TrimGroup(string Name, string Path, params string[] Names);
}
