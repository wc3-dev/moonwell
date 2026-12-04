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
    }
}
