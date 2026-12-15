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
        /// <summary>The tree kinds whose Classic model is not written yet: a canopy tree's Reforged model is another file than its Classic one reads (<c>numVar:hd=0</c>), and it draws nothing under the bare Classic path.</summary>
        internal static readonly IReadOnlySet<string> Pending = new HashSet<string>(StringComparer.Ordinal) { "BTtc", "NTtc", "ZTtc", "ITtc" };

        private const string PendingReason = "a canopy tree of the group has no Classic model written yet";

        private readonly Dictionary<string, Group> byId = new Dictionary<string, Group>(StringComparer.Ordinal);

        private StockTrees(IReadOnlyList<Group> groups)
        {
            Groups = groups;
            foreach (var group in groups)
            {
                foreach (var id in group.Ids)
                {
                    byId[id] = group;
                }
            }
        }

        /// <summary>The kinds of one texture name H, with the files they share.</summary>
        internal sealed class Group
        {
            /// <summary>Creates a group.</summary>
            /// <param name="name">H: the texture name Reforged graphics reads, with no extension.</param>
            /// <param name="ids">The ids of the kinds that share it.</param>
            /// <param name="reason">Why the group stays as Reforged; null when it is written.</param>
            /// <param name="plain">The Classic texture's bytes (null when left out).</param>
            /// <param name="blight">The Classic blight texture's bytes, when the Reforged tier has a twin for H; null for none.</param>
            internal Group(string name, IReadOnlyList<string> ids, string? reason, byte[]? plain, byte[]? blight)
            {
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
            foreach (var same in kinds.GroupBy(kind => kind.H, StringComparer.OrdinalIgnoreCase).OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                var ids = same.Select(kind => kind.Id).ToList();
                var reasons = new List<string>();
                foreach (var (id, _, _) in same)
                {
                    var reason = KindReason(stock, standard, id);
                    if (reason != null && !reasons.Contains(reason))
                    {
                        reasons.Add(reason);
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

                groups.Add(new Group(same.Key, ids, reasons.Count == 0 ? null : string.Join("; ", reasons), reasons.Count == 0 ? plain : null, reasons.Count == 0 ? blight : null));
            }

            return new StockTrees(groups);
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

            var note = new StringBuilder();
            note.Append(CultureInfo.InvariantCulture, $"note: StockAssets.Classic made {KindsWritten} standard tree kinds Classic and added {added.Count} texture files ({added.Sum(file => (long)file.Size).ToString("N0", CultureInfo.InvariantCulture)} bytes, {added.Count(file => file.Path.EndsWith("Blight_Diffuse.dds", StringComparison.OrdinalIgnoreCase))} of them blight twins) to the map");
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

        // Why a kind alone cannot be written; null when it can.
        private static string? KindReason(StockAssets stock, StandardData standard, string id)
        {
            if (Pending.Contains(id))
            {
                return PendingReason;
            }

            if (stock.Holds == null || stock.Reads == null)
            {
                return "the game's files cannot be read";
            }

            var model = standard.ClassicValue(id, "bfil", stock.Set);
            var variations = StockAssets.CountOf("destructable", standard.Value(id, "bvar", 0, stock.Set));
            return string.IsNullOrEmpty(model) || model.Contains(".w3mod:", StringComparison.OrdinalIgnoreCase) || !stock.HoldsFor("destructable", "bfil", variations)!(model)
                ? "the game's Classic storage lacks the Classic model"
                : null;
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
