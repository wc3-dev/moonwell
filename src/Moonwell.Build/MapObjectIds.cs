using System.Text.RegularExpressions;
using Moonwell.MapFiles;

namespace Moonwell.Build
{
    /// <summary>The object ids the source map's object files already define.</summary>
    public static class MapObjectIds
    {
        /// <summary>The id of every object in the source map's object files, main and skin, of every kind.</summary>
        /// <param name="project">The map project; its map folder holds the object files.</param>
        /// <returns>The ids; empty when the map has no object file.</returns>
        /// <exception cref="BuildException">An object file cannot be read.</exception>
        public static IReadOnlySet<string> Defined(MapProject project)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kind in Kinds.All)
            {
                foreach (var name in new[] { Kinds.MainName(kind), Kinds.SkinName(kind) })
                {
                    var table = SourceObjectFile.Read(Path.Combine(project.MapFolder, name), kind);
                    foreach (var entry in table.Entries)
                    {
                        ids.Add(SourceObjectFile.IdOf(entry));
                    }
                }
            }

            return ids;
        }

        /// <summary>
        /// The ids the source map's object files name in a text of an object no class declares: what such an object lists
        /// (abilities, trained units, a tooltip placeholder's object), so a class with one of them is used.
        /// </summary>
        /// <param name="project">The map project; its map folder holds the object files.</param>
        /// <param name="declaredIds">The ids the declared classes have; an object with one of them is replaced, so it names nothing.</param>
        /// <returns>The four-character words of the texts; empty when the map has no object file.</returns>
        /// <exception cref="BuildException">An object file cannot be read.</exception>
        public static IReadOnlySet<string> NamedByKept(MapProject project, IReadOnlySet<string> declaredIds)
        {
            var named = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kind in Kinds.All)
            {
                foreach (var name in new[] { Kinds.MainName(kind), Kinds.SkinName(kind) })
                {
                    var table = SourceObjectFile.Read(Path.Combine(project.MapFolder, name), kind);
                    foreach (var entry in table.Entries.Where(entry => !declaredIds.Contains(SourceObjectFile.IdOf(entry))))
                    {
                        foreach (var mod in entry.Mods)
                        {
                            if (SourceObjectFile.ValueOf(mod) is string text)
                            {
                                named.UnionWith(text.Split(new[] { ',', ' ', '<', '>', ';' }, StringSplitOptions.RemoveEmptyEntries).Where(word => word.Length == 4));
                            }
                        }
                    }
                }
            }

            return named;
        }

        /// <summary>
        /// The declared ids an imported map's old script names as <c>FourCC("h001")</c> (how the JASS-to-Lua step writes a rawcode;
        /// a Lua map's own <c>FourCC('h001')</c> reads the same), so a class with one of them is used.
        /// </summary>
        /// <param name="project">The map project.</param>
        /// <param name="declaredIds">The ids the declared classes have; only these are looked for.</param>
        /// <returns>The declared ids the library names; empty when the project is not an imported map.</returns>
        public static IReadOnlySet<string> NamedByOldScript(MapProject project, IReadOnlySet<string> declaredIds)
        {
            var path = Path.Combine(project.Folder, "lua", OldMapImport.LibraryName);
            if (!File.Exists(path))
            {
                return new HashSet<string>(StringComparer.Ordinal);
            }

            // shortcut: a rawcode in a comment or a string counts as named, and an id built at run time is missed; revisit if either misleads.
            return Regex.Matches(File.ReadAllText(path), @"FourCC\(\s*[""']([^""']{4})[""']\s*\)")
                .Select(match => match.Groups[1].Value)
                .Where(declaredIds.Contains)
                .ToHashSet(StringComparer.Ordinal);
        }
    }
}
