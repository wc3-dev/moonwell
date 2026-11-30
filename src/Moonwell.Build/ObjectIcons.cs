using Moonwell.GameData;
using Moonwell.MapFiles;

namespace Moonwell.Build
{
    /// <summary>
    /// The icons a map's object data names (J65), for a looks row whose <c>Of</c> is <c>objects</c>: its declared objects', its
    /// World Editor objects', and those of the standard objects its code names or that stand on it. A standard object's icon
    /// can differ by graphics mode and version (<c>Art:sd</c>, <c>Art:hd</c>, <c>Art:hd:custom,V0</c>), and the game gives each
    /// machine its own, so a standard icon is every one its rows name, which only the game's own tables hold.
    /// </summary>
    internal static class ObjectIcons
    {
        // The icon fields of each kind: the field's id, and its key in the game's tables.
        private static readonly (Kind Kind, string Field, string Key)[] Fields =
        {
            (Kind.Unit, "uico", "Art"),
            (Kind.Item, "iico", "Art"),
            (Kind.Ability, "aart", "Art"),
            (Kind.Ability, "arar", "Researchart"),
            (Kind.Ability, "auar", "Unart"),
            (Kind.Buff, "fart", "Buffart"),
            (Kind.Upgrade, "gar1", "Art"),
        };

        /// <summary>The icons' paths as the data writes them, each once (in any case), in a fixed order.</summary>
        /// <param name="tables">The game's tables.</param>
        /// <param name="mapFolder">The source map, whose object files are read.</param>
        /// <param name="declared">The declared objects.</param>
        /// <param name="named">The ids of the objects the map's code names or that stand on it; one that is no standard object's is left out.</param>
        internal static List<string> Of(GameTables tables, string mapFolder, IReadOnlyList<DeclaredObject> declared, IEnumerable<string> named)
        {
            var ids = named.ToHashSet(StringComparer.Ordinal);
            var found = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kind in Fields.Select(field => field.Kind).Distinct())
            {
                var fields = Fields.Where(field => field.Kind == kind).ToList();
                var rows = new Dictionary<string, ObjectRows>(StringComparer.Ordinal);
                foreach (var row in tables.Objects(kind, null))
                {
                    rows[row.Id] = row;
                }

                void AddStandard(string id, string key)
                {
                    if (!rows.TryGetValue(id, out var row))
                    {
                        return;
                    }

                    foreach (var (name, value) in row.Values)
                    {
                        if (string.Equals(name.Split(':')[0], key, StringComparison.OrdinalIgnoreCase))
                        {
                            Add(found, value);
                        }
                    }
                }

                foreach (var id in ids)
                {
                    fields.ForEach(field => AddStandard(id, field.Key));
                }

                foreach (var one in declared.Where(one => KindOf(one) == kind))
                {
                    foreach (var (_, field, key) in fields)
                    {
                        var changed = one.Changed.Where(entry => entry.Key == field || entry.Key.StartsWith(field + ":", StringComparison.Ordinal)).ToList();
                        if (changed.Count == 0)
                        {
                            AddStandard(one.StandardRoot, key);
                        }

                        changed.ForEach(entry => Add(found, entry.Value as string));
                    }
                }

                // An object's icon is in the skin file, and in the main one for a map saved before there was one.
                var entries = new[] { Kinds.MainName(kind), Kinds.SkinName(kind) }
                    .SelectMany(file => SourceObjectFile.Read(Path.Combine(mapFolder, file), kind).Entries)
                    .GroupBy(SourceObjectFile.IdOf, StringComparer.Ordinal);
                foreach (var entry in entries)
                {
                    foreach (var (_, field, key) in fields)
                    {
                        var changed = entry.SelectMany(part => part.Mods).Where(mod => mod.Field == field).ToList();
                        if (changed.Count == 0)
                        {
                            AddStandard(entry.First().BaseId, key);
                        }

                        changed.ForEach(mod => Add(found, SourceObjectFile.ValueOf(mod) as string));
                    }
                }
            }

            return found.ToList();
        }

        private static Kind? KindOf(DeclaredObject one)
        {
            return one.Kind switch
            {
                "unit" or "hero" => Kind.Unit,
                "item" => Kind.Item,
                "ability" => Kind.Ability,
                "buff" => Kind.Buff,
                "upgrade" => Kind.Upgrade,
                _ => null,
            };
        }

        // A value can list several icons, one a level, and is _ or empty for none.
        private static void Add(SortedSet<string> found, string? value)
        {
            foreach (var part in (value ?? string.Empty).Split(','))
            {
                var path = part.Trim().Trim('"').Replace('/', '\\');
                if (path.Contains('\\'))
                {
                    found.Add(path);
                }
            }
        }
    }
}
