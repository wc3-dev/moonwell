using System.Globalization;
using Moonwell.GameData;
using Moonwell.MapFiles;
using War3Net.Build.Extensions;
using War3Net.Build.Widget;

namespace Moonwell.Build
{
    /// <summary>
    /// <c>moonwell import --terrain --doodads --stock</c>: the doodads and destructables of another map, and the items they drop,
    /// written with the stock objects their custom types are based on, as the other map's object data names them, so the project
    /// needs none of those objects. A custom type based on another custom one is followed down to the stock object. A placement
    /// whose base cannot be found is left out, and a drop whose item has none is removed, and both are told.
    /// </summary>
    internal sealed class StockBases
    {
        private static readonly Kind[] Tracked = { Kind.Doodad, Kind.Destructable, Kind.Item };

        // The custom objects of each kind in the other map's files, by id, with the base each names.
        private readonly Dictionary<Kind, Dictionary<string, string>> customs;
        private readonly string mapName;

        private StockBases(Dictionary<Kind, Dictionary<string, string>> customs, string mapName)
        {
            this.customs = customs;
            this.mapName = mapName;
        }

        /// <summary>Reads the custom doodads, destructables and items of a map's object files.</summary>
        /// <param name="from">The other map.</param>
        /// <param name="log">Where a file that cannot be read is warned of; its objects are then taken as stock ones.</param>
        public static StockBases Read(OtherMap from, TextWriter log)
        {
            var customs = new Dictionary<Kind, Dictionary<string, string>>();
            foreach (var kind in Tracked)
            {
                var found = customs[kind] = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var name in new[] { MapFiles.Kinds.MainName(kind), MapFiles.Kinds.SkinName(kind) })
                {
                    try
                    {
                        if (from.Read(name) is not { } bytes)
                        {
                            continue;
                        }

                        foreach (var entry in ObjectFile.ReadLenient(kind, bytes, name).Custom)
                        {
                            found.TryAdd(entry.Id, entry.BaseId);
                        }
                    }
                    catch (Exception failure) when (failure is ObjectFileException or BuildException or IOException)
                    {
                        log.WriteLine($"warning: {from.Name}'s {name} cannot be read, so --stock cannot tell which of its {Plural(kind)} are custom: {failure.Message}");
                    }
                }
            }

            return new StockBases(customs, from.Name);
        }

        /// <summary>Gives the placed doodads and destructables, and what they drop, their stock objects, and tells what was done.</summary>
        /// <param name="taken">The other map's doodads; changed in place.</param>
        /// <param name="log">Where the report goes.</param>
        /// <returns>Whether anything in <paramref name="taken"/> changed.</returns>
        public bool Apply(MapDoodads taken, TextWriter log)
        {
            var stockDestructables = PlacedWriter.StockDestructables();
            var given = new Dictionary<(Kind Kind, string Id), Given>();
            var lost = new Dictionary<(Kind Kind, string Id), Lost>();
            foreach (var doodad in taken.Doodads.ToList())
            {
                var id = Rawcodes.TextOf(doodad.TypeId);
                var kind = KindOf(id, stockDestructables);
                if (kind == null)
                {
                    continue;
                }

                var result = Resolve(kind.Value, id);
                if (result.Base == null)
                {
                    taken.Doodads.Remove(doodad);
                    LostOf(lost, kind.Value, id, result.Why).Names.Add($"{id}_{doodad.CreationNumber:D4}");
                    continue;
                }

                var stock = Rawcodes.IdOf(result.Base);
                doodad.TypeId = stock;
                doodad.SkinId = stock;
                GivenOf(given, kind.Value, id, result).Count++;
            }

            var emptied = 0;
            foreach (var doodad in taken.Doodads)
            {
                foreach (var set in doodad.ItemTableSets.ToList())
                {
                    foreach (var item in set.Items.ToList())
                    {
                        var id = Rawcodes.TextOf(item.ItemId);
                        if (!customs[Kind.Item].ContainsKey(id))
                        {
                            continue;
                        }

                        var result = Resolve(Kind.Item, id);
                        if (result.Base != null)
                        {
                            item.ItemId = Rawcodes.IdOf(result.Base);
                            GivenOf(given, Kind.Item, id, result).Count++;
                        }
                        else
                        {
                            set.Items.Remove(item);
                            LostOf(lost, Kind.Item, id, result.Why).Count++;
                        }
                    }

                    if (set.Items.Count == 0)
                    {
                        doodad.ItemTableSets.Remove(set);
                        emptied++;
                    }
                }
            }

            Report(given, lost, emptied, log);
            return given.Count > 0 || lost.Count > 0;
        }

        private static Given GivenOf(Dictionary<(Kind Kind, string Id), Given> given, Kind kind, string id, Resolved result)
        {
            if (!given.TryGetValue((kind, id), out var one))
            {
                given[(kind, id)] = one = new Given(result.Base!, result.Through);
            }

            return one;
        }

        private static Lost LostOf(Dictionary<(Kind Kind, string Id), Lost> lost, Kind kind, string id, string why)
        {
            if (!lost.TryGetValue((kind, id), out var one))
            {
                lost[(kind, id)] = one = new Lost(why);
            }

            return one;
        }

        private static string Plural(Kind kind) => kind switch
        {
            Kind.Doodad => "doodads",
            Kind.Destructable => "destructables",
            _ => "items",
        };

        private static string Count(int count, string what) => string.Create(CultureInfo.InvariantCulture, $"{count} {what}{(count == 1 ? string.Empty : "s")}");

        // What a placed type is: a custom doodad or destructable of the other map, or null for any other, which is the game's. An id
        // both files make a type of is taken for the destructable when it stands on one of the game's.
        private Kind? KindOf(string id, Dictionary<int, bool> stockDestructables)
        {
            var doodad = customs[Kind.Doodad].ContainsKey(id);
            var destructable = customs[Kind.Destructable].ContainsKey(id);
            if (doodad && destructable)
            {
                var root = Resolve(Kind.Destructable, id).Base;
                return root != null && stockDestructables.ContainsKey(Rawcodes.IdOf(root)) ? Kind.Destructable : Kind.Doodad;
            }

            return destructable ? Kind.Destructable : doodad ? Kind.Doodad : null;
        }

        // The stock object a custom one stands on, following custom bases; or why there is none.
        private Resolved Resolve(Kind kind, string id)
        {
            var path = new List<string> { id };
            var at = id;
            while (customs[kind].TryGetValue(at, out var written))
            {
                var next = written.TrimEnd('\0');
                if (next.Length != 4)
                {
                    return new Resolved(null, Array.Empty<string>(), next.Length == 0 ? "its base is empty" : "its base is not an id");
                }

                path.Add(next);
                if (path.IndexOf(next) < path.Count - 1)
                {
                    return new Resolved(null, Array.Empty<string>(), $"its bases lead back to it: {string.Join(" -> ", path)}");
                }

                at = next;
            }

            return new Resolved(at, path.Skip(1).SkipLast(1).ToList(), string.Empty);
        }

        private void Report(Dictionary<(Kind Kind, string Id), Given> given, Dictionary<(Kind Kind, string Id), Lost> lost, int emptied, TextWriter log)
        {
            foreach (var kind in new[] { Kind.Doodad, Kind.Destructable })
            {
                var some = given.Where(one => one.Key.Kind == kind).Sum(one => one.Value.Count);
                var left = lost.Where(one => one.Key.Kind == kind).Sum(one => one.Value.Names.Count);
                log.WriteLine($"note: --stock {Plural(kind)}: {some} given a stock type, {left} left out");
            }

            var items = given.Where(one => one.Key.Kind == Kind.Item).Sum(one => one.Value.Count);
            var removed = lost.Where(one => one.Key.Kind == Kind.Item).Sum(one => one.Value.Count);
            log.WriteLine($"note: --stock item drops: {items} given a stock item, {removed} removed" + (emptied > 0 ? $"; {Count(emptied, "drop table")} left with no item was removed" : string.Empty));

            foreach (var ((kind, id), one) in given.OrderBy(one => one.Key.Kind).ThenBy(one => one.Key.Id, StringComparer.Ordinal))
            {
                var through = one.Through.Count > 0 ? $" (through {string.Join(", ", one.Through)})" : string.Empty;
                log.WriteLine($"note: --stock {Name(kind)} {id} -> {one.Base}{through}: {Count(one.Count, kind == Kind.Item ? "drop" : "placement")}");
            }

            foreach (var ((kind, id), one) in lost.OrderBy(one => one.Key.Kind).ThenBy(one => one.Key.Id, StringComparer.Ordinal))
            {
                var what = kind == Kind.Item
                    ? $"{Count(one.Count, "drop")} removed"
                    : $"{Count(one.Names.Count, "placement")} left out: {TerrainImport.List(one.Names)}";
                log.WriteLine($"warning: --stock {Name(kind)} {id} has no base to give ({one.Why}); {what}");
            }
        }

        private static string Name(Kind kind) => kind switch
        {
            Kind.Doodad => "doodad",
            Kind.Destructable => "destructable",
            _ => "item",
        };

        private sealed record Resolved(string? Base, IReadOnlyList<string> Through, string Why);

        private sealed class Given
        {
            public Given(string stock, IReadOnlyList<string> through)
            {
                Base = stock;
                Through = through;
            }

            public string Base { get; }

            public IReadOnlyList<string> Through { get; }

            public int Count { get; set; }
        }

        private sealed class Lost
        {
            public Lost(string why) => Why = why;

            public string Why { get; }

            public List<string> Names { get; } = new List<string>();

            // For a drop: how many were removed.
            public int Count { get; set; }
        }
    }
}
