using System.Globalization;
using System.Text;

namespace Moonwell.Build
{
    /// <summary>
    /// What <see cref="StockAssets"/> does with the standard destructables that take their bark and leaves from a replaceable texture
    /// of the tree families (the texture ids 31 to 37: the trees, the canopy trees, the tree bridges and the mushroom trees). The game
    /// ignores a changed texture on a standard entry, but a file in the map wins over the game's own: Reforged graphics reads the
    /// texture <c>&lt;H&gt;_Diffuse.dds</c> (H is the name of the HD tier's texture, with no extension) and, on blighted ground,
    /// <c>&lt;H&gt;Blight_Diffuse.dds</c>, so the map holds the Classic tier's <c>&lt;S&gt;.dds</c> and <c>&lt;S&gt;Blight.dds</c>
    /// under those names, and the entry's model is the Classic one. Every kind that shares an H shares the file, so the kinds of one H are
    /// written together or not at all (seen 12-15: a kind left as Reforged next to one made Classic draws its Reforged mesh broken).
    /// </summary>
    internal sealed class StockTrees
    {
        /// <summary>The folder in the map of the Classic model files a canopy tree carries.</summary>
        internal const string ModelFolder = @"moonwell\classic\";

        private readonly Dictionary<string, Group> byId = new Dictionary<string, Group>(StringComparer.Ordinal);
        private readonly Dictionary<string, Carried> carried;

        private StockTrees(IReadOnlyList<Group> groups, Dictionary<string, Carried> carried)
        {
            Groups = groups;
            this.carried = carried;
            foreach (var group in groups)
            {
                foreach (var id in group.Ids)
                {
                    byId[id] = group;
                }
            }
        }

        /// <summary>
        /// A Classic model the map carries itself, for a kind whose Reforged data has another number of variations than the Classic
        /// (the canopy trees: <c>numVar:hd=0</c>, Classic 3): Reforged graphics asks for the bare name <c>&lt;model&gt;.mdx</c>, which the Classic tier does
        /// not hold, so the map holds each variation's file and a copy of the first under the bare name.
        /// </summary>
        /// <param name="Path">The model path the entry's <c>bfil</c> gets, with no storage prefix.</param>
        /// <param name="Files">The files of the map, by their paths in it, with their bytes.</param>
        /// <param name="Count">The Classic number of variations, which the entry's <c>bvar</c> gets.</param>
        internal sealed record Carried(string Path, IReadOnlyList<(string Path, byte[] Bytes)> Files, int Count);

        /// <summary>The kinds of one texture name H, with the files they share.</summary>
        internal sealed class Group
        {
            /// <summary>Creates a group.</summary>
            /// <param name="name">H: the texture name Reforged graphics reads, with no extension.</param>
            /// <param name="ids">The ids of the kinds that share it.</param>
            /// <param name="reason">Why the group stays as Reforged; null when it is written.</param>
            /// <param name="plain">The Classic texture's bytes (null when left out).</param>
            /// <param name="blight">The Classic blight texture's bytes, when the Reforged tier has a twin for H; null for none.</param>
            internal Group(string name, IReadOnlyList<string> ids, string? reason, byte[]? plain, byte[]? blight, IReadOnlyList<Carried>? models = null)
            {
                Models = models ?? Array.Empty<Carried>();
                Name = name;
                Ids = ids;
                Reason = reason;
                Plain = plain;
                Blight = blight;
            }

            /// <summary>H, as the data writes it.</summary>
            internal string Name { get; }

            /// <summary>The ids of the kinds, in order.</summary>
            internal IReadOnlyList<string> Ids { get; }

            /// <summary>Why the group is left as Reforged: the reasons of its kinds; null when it is written.</summary>
            internal string? Reason { get; }

            /// <summary>The distinct models the group's kinds carry; none unless it is written.</summary>
            internal IReadOnlyList<Carried> Models { get; }

            /// <summary>The bytes of the file <see cref="PlainPath"/>.</summary>
            internal byte[]? Plain { get; }

            /// <summary>The bytes of the file <see cref="BlightPath"/>; null when there is none.</summary>
            internal byte[]? Blight { get; }

            /// <summary>Whether the group is made Classic.</summary>
            internal bool Written => Reason == null;

            /// <summary>The path in the map of the texture.</summary>
            internal string PlainPath => Name + "_Diffuse.dds";

            /// <summary>The path in the map of the blight twin.</summary>
            internal string BlightPath => Name + "Blight_Diffuse.dds";
        }

        /// <summary>Every group, ordered by name.</summary>
        internal IReadOnlyList<Group> Groups { get; }

        /// <summary>Whether a standard id is a tree kind.</summary>
        internal bool IsTree(string id) => byId.ContainsKey(id);

        /// <summary>The model a written tree kind carries in the map; null for a kind that reads the Classic file by the storage prefix, and for one left as Reforged.</summary>
        internal Carried? CarriedOf(string id) => Writes(id) && carried.TryGetValue(id, out var model) ? model : null;

        /// <summary>Whether a tree kind is made Classic.</summary>
        internal bool Writes(string id) => byId.TryGetValue(id, out var group) && group.Written;

        /// <summary>The number of kinds made Classic.</summary>
        internal int KindsWritten => Groups.Where(group => group.Written).Sum(group => group.Ids.Count);

        /// <summary>The number of kinds left as Reforged.</summary>
        internal int KindsLeft => Groups.Where(group => !group.Written).Sum(group => group.Ids.Count);

        /// <summary>Decides, for a setting and the standard data, which tree kinds are written.</summary>
        /// <param name="stock">The setting, with the storage's answers.</param>
        /// <param name="standard">The standard data.</param>
        /// <returns>The plan; no groups when the data has no tree.</returns>
        internal static StockTrees Plan(StockAssets stock, StandardData standard)
        {
            var kinds = new List<(string Id, string H, string S)>();
            foreach (var id in standard.Ids("destructable").OrderBy(id => id, StringComparer.Ordinal))
            {
                var texture = standard.Value(id, "btxi", 0, stock.Set);
                if (standard.IsMissing(id, stock.Set) || !int.TryParse(texture, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) || number < 31 || number > 37)
                {
                    continue;
                }

                var h = Bare(standard.Value(id, "btxf", 0, stock.Set));
                var s = Bare(standard.ClassicValue(id, "btxf", stock.Set));
                if (h.Length > 0 && s.Length > 0)
                {
                    kinds.Add((id, h, s));
                }
            }

            var groups = new List<Group>();
            var carried = new Dictionary<string, Carried>(StringComparer.Ordinal);
            var models = new Dictionary<string, Carried?>(StringComparer.OrdinalIgnoreCase);
            foreach (var same in kinds.GroupBy(kind => kind.H, StringComparer.OrdinalIgnoreCase).OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                var ids = same.Select(kind => kind.Id).ToList();
                var reasons = new List<string>();
                var own = new List<Carried>();
                foreach (var (id, _, _) in same)
                {
                    var reason = KindReason(stock, standard, id, models, out var model);
                    if (reason != null && !reasons.Contains(reason))
                    {
                        reasons.Add(reason);
                    }

                    if (model != null)
                    {
                        carried[id] = model;
                        if (!own.Contains(model))
                        {
                            own.Add(model);
                        }
                    }
                }

                var source = same.First().S;
                if (same.Any(kind => !string.Equals(kind.S, source, StringComparison.OrdinalIgnoreCase)))
                {
                    reasons.Add("its kinds share a texture name in Reforged but not a Classic texture");
                }

                byte[]? plain = null;
                byte[]? blight = null;
                if (reasons.Count == 0)
                {
                    plain = Dds(stock, source + ".dds");
                    if (plain == null)
                    {
                        reasons.Add($"the game's Classic storage holds no {source}.dds");
                    }
                    else if (stock.ReforgedHolds != null && stock.ReforgedHolds(same.Key + "Blight_Diffuse.dds"))
                    {
                        blight = Dds(stock, source + "Blight.dds");
                    }
                }

                groups.Add(new Group(same.Key, ids, reasons.Count == 0 ? null : string.Join("; ", reasons), reasons.Count == 0 ? plain : null, reasons.Count == 0 ? blight : null, reasons.Count == 0 ? own : null));
            }

            return new StockTrees(groups, carried);
        }

        /// <summary>The note for the build log; null when the data has no tree kind.</summary>
        /// <param name="added">The files added to the map, in their paths in the map, with their sizes.</param>
        /// <param name="kept">The files the map had of its own, which stay.</param>
        internal string? Note(IReadOnlyList<(string Path, int Size)> added, IReadOnlyList<string> kept)
        {
            if (Groups.Count == 0)
            {
                return null;
            }

            var models = added.Count(file => file.Path.StartsWith(ModelFolder, StringComparison.OrdinalIgnoreCase));
            var twins = added.Count(file => file.Path.EndsWith("Blight_Diffuse.dds", StringComparison.OrdinalIgnoreCase));
            var note = new StringBuilder();
            note.Append(CultureInfo.InvariantCulture, $"note: StockAssets.Classic made {KindsWritten} standard tree kinds Classic and added {added.Count} files ({added.Sum(file => (long)file.Size).ToString("N0", CultureInfo.InvariantCulture)} bytes: {added.Count - models - twins} textures, {twins} blight twins, {models} model files) to the map");
            if (kept.Count > 0)
            {
                note.Append(CultureInfo.InvariantCulture, $"; kept the map's own {string.Join(", ", kept)}");
            }

            var left = Groups.Where(group => !group.Written).ToList();
            if (left.Count > 0)
            {
                note.Append(CultureInfo.InvariantCulture, $"; left {KindsLeft} tree kinds in {left.Count} texture groups as Reforged: ");
                note.Append(string.Join("; ", left.Select(group => $"{string.Join(" ", group.Ids)} ({group.Reason})")));
            }

            return note.ToString();
        }

        // Why a kind alone cannot be written; null when it can. A kind whose Classic reading has more variations than its Reforged
        // value (a canopy tree: 3 against 0) cannot be reached by the prefix in Reforged graphics: its model files are read here to be carried.
        private static string? KindReason(StockAssets stock, StandardData standard, string id, Dictionary<string, Carried?> models, out Carried? carried)
        {
            carried = null;
            if (stock.Holds == null || stock.Reads == null)
            {
                return "the game's files cannot be read";
            }

            var model = standard.ClassicValue(id, "bfil", stock.Set);
            var lacks = "the game's Classic storage lacks the Classic model";
            if (string.IsNullOrEmpty(model) || model.Contains(".w3mod:", StringComparison.OrdinalIgnoreCase))
            {
                return lacks;
            }

            var reforged = StockAssets.CountOf("destructable", standard.Value(id, "bvar", 0, stock.Set));
            var classic = int.TryParse(standard.ClassicValue(id, "bvar", stock.Set), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) ? count : reforged;
            if (classic <= reforged || classic <= 1 && reforged <= 1)
            {
                return stock.HoldsFor("destructable", "bfil", reforged)!(model) ? null : lacks;
            }

            if (!models.TryGetValue(model, out var found))
            {
                var name = model[(model.LastIndexOf('\\') + 1)..];
                var files = new List<(string Path, byte[] Bytes)>();
                for (var number = 0; number < classic; number++)
                {
                    var bytes = stock.Reads(model + number.ToString(CultureInfo.InvariantCulture) + ".mdx");
                    if (bytes == null)
                    {
                        files.Clear();
                        break;
                    }

                    files.Add((ModelFolder + name + number.ToString(CultureInfo.InvariantCulture) + ".mdx", bytes));
                }

                if (files.Count > 0)
                {
                    files.Add((ModelFolder + name + ".mdx", files[0].Bytes));
                    found = new Carried(ModelFolder + name, files, classic);
                }

                models[model] = found;
            }

            carried = found;
            return found == null ? lacks : null;
        }

        // A texture the storage holds as a DDS: the file's bytes, or null for none and for a file that is no DDS.
        private static byte[]? Dds(StockAssets stock, string path)
        {
            var bytes = stock.Reads?.Invoke(path);
            return bytes is { Length: > 4 } && bytes[0] == (byte)'D' && bytes[1] == (byte)'D' && bytes[2] == (byte)'S' && bytes[3] == (byte)' ' ? bytes : null;
        }

        private static string Bare(string? texture)
        {
            return string.IsNullOrEmpty(texture) || texture == "_" ? string.Empty : Path.GetExtension(texture).Length > 0 ? texture[..^Path.GetExtension(texture).Length] : texture;
        }
    }
}
