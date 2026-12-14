using System.Globalization;
using Moonwell.GameData;
using Moonwell.MapFiles;

namespace Moonwell.Build
{
    /// <summary>
    /// The map class's <c>StockAssets</c> of <c>Classic</c>: the Classic path of every model and icon field of the game's own
    /// objects, written into the map's object files with a <c>war3.w3mod:</c> before it, so the Reforged and Definitive Edition
    /// modes read the Classic file (the game's base storage holds it). Seen in the game (12-14) for a unit's, an ability's and an
    /// item's icon and a doodad's model; the other kinds of field are taken alike.
    /// </summary>
    public sealed record StockAssets(string? Set)
    {
        /// <summary>
        /// Whether the game's Classic storage holds a path (a Classic file the data names but the storage lacks is not written, so
        /// the asset check has nothing false to report); null writes every path, as a build does when no game install is found
        /// (<see cref="ClassicHolds"/>).
        /// </summary>
        public Func<string, bool>? Holds { get; init; }

        // The kinds of object files whose standard objects get their model and icon paths written; the others have none.
        private static readonly string[] Covered = { "unit", "ability", "buff", "item", "destructable", "doodad", "upgrade" };

        /// <summary>What the game's Classic storage holds, for <see cref="Holds"/>: a path as the game reads it there, under the extension it is stored with.</summary>
        /// <param name="game">The game's files.</param>
        /// <returns>Whether the Classic storage holds the path.</returns>
        public static Func<string, bool> ClassicHolds(Moonwell.GameData.GameFiles game)
        {
            return path => AssetChecks.Swapped(path).Any(other => game.Find(other, "sd", true) != null);
        }

        /// <summary>The setting of the map class's <c>StockAssets</c> number, or null for <c>None</c>.</summary>
        /// <param name="number">The map class's <c>Moonwell.StockAssets</c> as its number.</param>
        /// <param name="set">The data set the standard values are read in: null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <param name="mapClass">The map class's name, for the error.</param>
        /// <returns>The setting; null for <c>None</c>.</returns>
        /// <exception cref="BuildException">The number is no value this version of Moonwell knows.</exception>
        public static StockAssets? Of(int number, string? set, string mapClass)
        {
            return number switch
            {
                0 => null,
                1 => new StockAssets(set),
                _ => throw new BuildException($"{mapClass}.StockAssets is {number}, which this version of Moonwell does not know; use None or Classic"),
            };
        }

        /// <summary>
        /// Writes the Classic path of each model and icon field of the standard objects of a kind into the object files: an entry
        /// for the standard object in the table of changed standard objects, and a value in the entries of the new objects (the
        /// map's own, declared or kept from the source map) for each field an entry does not set, from the object they are based
        /// on. A field that has a value for each level (an upgrade's icon) gets one for each level the object has.
        /// A value that is empty, or has a storage prefix already, stays; so does a field an entry has a value for.
        /// </summary>
        /// <param name="fileKind">The kind of the two files.</param>
        /// <param name="standard">The standard data.</param>
        /// <param name="main">The main file of the kind, edited in place.</param>
        /// <param name="skin">The skin file of the kind, edited in place.</param>
        /// <returns>The number of values written, for the log.</returns>
        internal int Write(Kind fileKind, StandardData standard, SourceObjectFile main, SourceObjectFile skin)
        {
            var kind = Moonwell.MapFiles.Kinds.Key(fileKind);
            if (!Covered.Contains(kind))
            {
                return 0;
            }

            var fields = standard.Fields(kind).Where(field => field.Asset).ToList();
            if (fields.Count == 0)
            {
                return 0;
            }

            var texField = kind == "destructable" ? standard.Fields(kind).FirstOrDefault(field => field.Id == "btxf") : null;
            var written = 0;
            var mainEntries = OriginalsOf(main);
            var skinEntries = OriginalsOf(skin);
            foreach (var id in standard.Ids(kind).OrderBy(id => id, StringComparer.Ordinal))
            {
                if (standard.IsMissing(id, Set))
                {
                    continue;
                }

                var variations = CountOf(kind, VariationsOf(kind, standard.Value(id, VariationField(kind), 0, Set)));
                var texture = TextureOf(kind, standard.ClassicValue(id, "btxf", Set));
                foreach (var field in fields)
                {
                    var table = field.Skin ? skin : main;
                    var entries = field.Skin ? skinEntries : mainEntries;
                    foreach (var level in LevelsOf(field, standard.Value(id, "glvl", 0, Set)))
                    {
                        if (texture.Lacking && field.Id == "bfil")
                        {
                            continue;
                        }

                        var text = Prefixed(standard.ClassicValue(id, field.Id, Set, level), HoldsFor(kind, field.Id, variations));
                        if (text == null || (entries.TryGetValue(id, out var existing) && existing.Find(field.Id, level) != null))
                        {
                            continue;
                        }

                        if (!entries.TryGetValue(id, out existing))
                        {
                            entries[id] = existing = table.File.AddOriginal(id);
                        }

                        existing.Set(field.Id, level, level > 0 ? field.Pointer : 0, new FieldValue.Text(text));
                        written++;
                        if (texture.Text != null && field.Id == "bfil" && texField != null)
                        {
                            var texEntries = texField.Skin ? skinEntries : mainEntries;
                            if (!texEntries.TryGetValue(id, out var texEntry))
                            {
                                texEntries[id] = texEntry = (texField.Skin ? skin : main).File.AddOriginal(id);
                            }

                            if (texEntry.Find("btxf", 0) == null)
                            {
                                texEntry.Set("btxf", 0, 0, new FieldValue.Text(texture.Text));
                                written++;
                            }
                        }
                    }
                }
            }

            foreach (var table in new[] { main, skin })
            {
                foreach (var entry in table.File.Custom)
                {
                    var own = entry.Find("glvl", 0)?.Value is FieldValue.Int count ? count.Value.ToString(CultureInfo.InvariantCulture) : null;
                    var varField = VariationField(kind);
                    var variations = CountOf(kind, VariationsOf(kind, entry.Find(varField, 0)?.Value is FieldValue.Int dvar ? dvar.Value.ToString(CultureInfo.InvariantCulture) : standard.Value(entry.BaseId, varField, 0, Set)));
                    var texture = TextureOf(kind, standard.ClassicValue(entry.BaseId, "btxf", Set));
                    foreach (var field in fields.Where(field => (field.Skin ? skin : main) == table))
                    {
                        foreach (var level in LevelsOf(field, own ?? standard.Value(entry.BaseId, "glvl", 0, Set)))
                        {
                            var text = texture.Lacking && field.Id == "bfil" ? null : Prefixed(standard.ClassicValue(entry.BaseId, field.Id, Set, level), HoldsFor(kind, field.Id, variations));
                            if (text != null && entry.Find(field.Id, level) == null)
                            {
                                entry.Set(field.Id, level, level > 0 ? field.Pointer : 0, new FieldValue.Text(text));
                                written++;
                                if (texture.Text != null && field.Id == "bfil" && texField != null)
                                {
                                    // The texture lives in the file the table above is not always; its entry is this one in the other file.
                                    var other = (texField.Skin ? skin : main).File.Custom.FirstOrDefault(one => one.Id == entry.Id);
                                    if (other != null && other.Find("btxf", 0) == null)
                                    {
                                        other.Set("btxf", 0, 0, new FieldValue.Text(texture.Text));
                                        written++;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return written;
        }

        // The field that holds the number of variations: a doodad's dvar, a destructable's bvar; none for the other kinds.
        private static string VariationField(string kind)
        {
            return kind == "doodad" ? "dvar" : kind == "destructable" ? "bvar" : string.Empty;
        }

        private static string? VariationsOf(string kind, string? text)
        {
            return VariationField(kind).Length == 0 ? null : text;
        }

        // The Classic reading of a destructable's replaceable texture (btxf), for the model written with the storage in front of it.
        // A texture with no extension is a tree's (Reforged reads the HD tier's set for it): it is written with the storage too when
        // the Classic storage holds it (looked up with .dds, which also finds a .blp), and the model is left out when it does not,
        // as a Classic mesh with the HD texture draws garbled. No value, the placeholder _ and a texture with an extension stay.
        private (string? Text, bool Lacking) TextureOf(string kind, string? value)
        {
            if (kind != "destructable" || string.IsNullOrEmpty(value) || value == "_" || value.Contains(".w3mod:", StringComparison.OrdinalIgnoreCase)
                || Path.GetExtension(value).Length > 0)
            {
                return (null, false);
            }

            return Holds == null || Holds(value + ".dds") ? (Fields.AssetPrefix + value, false) : (null, true);
        }

        // The number of variations of a doodad or a destructable (at least 1); 1 for any other kind.
        private static int CountOf(string kind, string? text)
        {
            return (kind == "doodad" || kind == "destructable") && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) ? Math.Max(count, 1) : 1;
        }

        // What a field's path must satisfy to be written. A doodad's or destructable's model is also held when the Classic storage lacks the bare path
        // but holds a file for each variation, the path with the number of the variation after it (Obelisk0, Obelisk1, ...): the game
        // appends the number itself, so the bare path is written (seen 12-14). A count above the files the storage holds leaves it out.
        private Func<string, bool>? HoldsFor(string kind, string field, int variations)
        {
            var holds = Holds;
            if (holds == null || !((kind == "doodad" && field == "dfil") || (kind == "destructable" && field == "bfil")))
            {
                return holds;
            }

            return path => holds(path)
                || (!path.EndsWith(".mdl", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".mdx", StringComparison.OrdinalIgnoreCase)
                    && Enumerable.Range(0, variations).All(number => holds(path + number.ToString(CultureInfo.InvariantCulture))));
        }

        // The levels a field is written for: 0 alone for a field with one value, else 1 to the object's number of levels (glvl, 1 when it has none).
        private static IEnumerable<int> LevelsOf(StandardData.ObjectField field, string? levels)
        {
            if (!field.PerLevel)
            {
                return new[] { 0 };
            }

            return Enumerable.Range(1, int.TryParse(levels, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) ? Math.Max(count, 1) : 1);
        }

        /// <summary>The line of the build log that says how many values the setting wrote.</summary>
        /// <param name="count">The number of values written over every kind.</param>
        /// <returns>The note.</returns>
        public static string Note(int count)
        {
            return $"note: StockAssets.Classic wrote {count.ToString(CultureInfo.InvariantCulture)} model and icon paths with the {Fields.AssetPrefix} prefix";
        }

        // The standard objects the file changes already, by id: a declared class that replaces one, or World Editor's change to it.
        private static Dictionary<string, ObjectEntry> OriginalsOf(SourceObjectFile table)
        {
            var entries = new Dictionary<string, ObjectEntry>(StringComparer.Ordinal);
            foreach (var entry in table.File.Original)
            {
                entries.TryAdd(entry.BaseId, entry);
            }

            return entries;
        }

        // A list of paths takes the prefix on each; null for no path, and for a path that has a storage in front of it already.
        // A path the storage does not hold (holds says) is left out of the list; null when none is left.
        private static string? Prefixed(string? value, Func<string, bool>? holds)
        {
            if (string.IsNullOrEmpty(value) || value.Contains(".w3mod:", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var paths = value.Split(',').Where(path => path.Length == 0 || holds == null || holds(path.Trim())).ToList();
            return paths.All(path => path.Length == 0) ? null : string.Join(",", paths.Select(path => path.Length == 0 ? path : Fields.AssetPrefix + path.TrimStart()));
        }
    }
}
