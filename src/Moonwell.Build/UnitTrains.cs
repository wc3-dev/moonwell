using Moonwell.GameData;
using Moonwell.MapFiles;

namespace Moonwell.Build
{
    /// <summary>
    /// What each unit type trains, for <c>ObjectTypes.TrainsOf</c> (J499): the natives read no type's Units Trained list, and the
    /// runtime holds only the fields a map reads of a type's default object, so a map whose code names <c>TrainsOf</c> gets one
    /// registration for each type that trains anything, standard or the map's own. Written only into such a map.
    /// </summary>
    public static class UnitTrains
    {
        private const string Types = "global::Moonwell.ObjectTypes";

        // The unit field of the Techtree - Units Trained list.
        private const string Field = "utra";

        /// <summary>Whether the map's code or a library of the map's own references <c>ObjectTypes.TrainsOf</c>.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        public static bool UsedBy(string assemblyPath)
        {
            return Declarations.ReferencesMember(assemblyPath, "Moonwell", "ObjectTypes", "TrainsOf");
        }

        /// <summary>
        /// The registrations for ObjectRegistry; none when the map's code does not ask <c>TrainsOf</c>. Each unit type as the map
        /// will have it, as the object files are written (<see cref="ObjectFiles.Write"/>): the standard units the map's set keeps,
        /// then the map's own unit file's (a changed standard unit or a new one, from its base's list), then the declared classes'
        /// (from their standard root's), each replacing the type of its id before it. One line for each type with a list, by id.
        /// </summary>
        /// <param name="asks">Whether the map's code asks <c>TrainsOf</c>.</param>
        /// <param name="standard">The standard data.</param>
        /// <param name="data">The map's sets of tables.</param>
        /// <param name="project">The map project; its map folder holds the source map's unit file.</param>
        /// <param name="declared">The declared objects.</param>
        /// <param name="ids">The object id of each declared class.</param>
        /// <param name="standardClassIds">The standard id of each standard class a declared list names.</param>
        /// <returns>The lines of the generated Main.</returns>
        public static IReadOnlyList<string> Lines(
            bool asks,
            StandardData standard,
            GameData data,
            MapProject project,
            IReadOnlyList<DeclaredObject> declared,
            IReadOnlyDictionary<string, string> ids,
            IReadOnlyDictionary<string, string> standardClassIds)
        {
            var lines = new List<string>();
            if (!asks)
            {
                return lines;
            }

            var set = data.ValueSet;
            var types = new SortedDictionary<string, string[]>(StringComparer.Ordinal);
            string[] Standard(string id) => Split(standard.Value(id, Field, 0, set));
            foreach (var id in standard.Ids("unit"))
            {
                if (!standard.IsMissing(id, data.ExistenceSet))
                {
                    types[id] = Standard(id);
                }
            }

            foreach (var entry in SourceObjectFile.Read(Path.Combine(project.MapFolder, Kinds.MainName(Kind.Unit)), Kind.Unit).Entries)
            {
                var list = Standard(entry.BaseId);
                foreach (var mod in entry.Mods.Where(mod => mod.Field == Field))
                {
                    list = Split(SourceObjectFile.ValueOf(mod) as string);
                }

                types[SourceObjectFile.IdOf(entry)] = list;
            }

            foreach (var one in declared.Where(one => one.Kind is "unit" or "hero"))
            {
                var list = Standard(one.StandardRoot);
                if (one.Changed.TryGetValue(Field, out var value) && value is IReadOnlyList<string> names)
                {
                    list = names.Select(name => IdOf(name, ids, standardClassIds)).ToArray();
                }

                types[one.Replaces ? one.StandardRoot : ids[one.ClassName]] = list;
            }

            foreach (var (id, trained) in types)
            {
                if (trained.Length > 0)
                {
                    lines.Add($"{Types}.RegisterTrains({Types}.FourCC({ObjectLua.Quote(id)}), {ObjectLua.Quote(string.Join(",", trained))});");
                }
            }

            return lines;
        }

        private static string IdOf(string name, IReadOnlyDictionary<string, string> ids, IReadOnlyDictionary<string, string> standardClassIds)
        {
            return ids.TryGetValue(name, out var id) ? id : standardClassIds.TryGetValue(name, out var standard) ? standard : name;
        }

        private static string[] Split(string? list)
        {
            return string.IsNullOrEmpty(list) ? Array.Empty<string>() : list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
    }
}
