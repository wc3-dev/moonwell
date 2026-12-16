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
    /// <remarks>
    /// <para>Trees: Reforged trees take bark and leaves from the destructable's replaceable texture, which the game ignores on a standard entry
    /// (seen 12-14), so a Classic tree model alone draws garbled. The 38 standard destructables that use the tree textures (28 trees, 8 tree
    /// bridges, <c>DTsh</c>, <c>GTsh</c>) are made Classic by the Classic model plus the Classic texture put into the map as <c>&lt;name&gt;_Diffuse.dds</c>
    /// (and <c>&lt;name&gt;Blight_Diffuse.dds</c> where the Reforged tier has a twin); a texture name that kinds share is Classic for all or none
    /// (<see cref="StockTrees"/>). The four canopy trees need their three Classic model files and a copy of the first carried into the map as
    /// <c>moonwell\classic\AshenCanopyTree0.mdx</c> to <c>2.mdx</c> and <c>AshenCanopyTree.mdx</c>, with the Classic variation count in <c>bvar</c>.
    /// A texture with an extension (<c>Cliff0.blp</c>) is never prefixed and the replaceable texture id is never written: both draw white (seen 12-14),
    /// so those kinds get the Classic model with the tileset's Reforged cliff texture. The city gates <c>YTc1</c>, <c>YTc2</c>, <c>YTc4</c> get their
    /// Classic id and file beside the model (<c>ClassicTexture</c>).</para>
    /// <para>Left as Reforged (3.0.1.24371, seen 12-15): 22 models with a light node (16 doodads, 6 destructables), which Reforged lights the ground
    /// with, and 50 cave and cliff doodads whose replaceable id 11 no doodad field fills. The Ruins Tomb doodads <c>EMt0</c>, <c>ET00</c>, <c>EW00</c>
    /// hold only numbered Classic files while their count is 1, and drew nothing when written; five doodads (<c>LOic</c>, <c>LOlp</c>, <c>LPrs</c>,
    /// <c>ZPsh</c>, <c>VSvb</c>) have more variations than Classic files. A path the Classic storage lacks is left out: 13 ability icons, one buff icon,
    /// one unit icon, 88 ability, 34 buff, 25 destructable, 66 unit, 329 item and 211 doodad models. A doodad's variation count (<c>dvar</c>) and a
    /// destructable's lightweight flag (<c>blit</c>) are not written (<c>Moonwell.GameData.ClassicLooks</c>).</para>
    /// <para>Cost on that install: 8,385 paths and 2,642 look values, the object files about 55 KB larger, 44 tree files of 3,265,664 bytes.</para>
    /// </remarks>
    public sealed record StockAssets(string? Set)
    {
        /// <summary>
        /// Whether the game's Classic storage holds a path (a Classic file the data names but the storage lacks is not written, so
        /// the asset check has nothing false to report); null writes every path, as a build does when no game install is found
        /// (<see cref="ClassicHolds"/>).
        /// </summary>
        public Func<string, bool>? Holds { get; init; }

        /// <summary>
        /// The bytes of a file of the game's Classic storage by its path as the data writes it (<c>ReplaceableTextures\LordaeronTree\LordaeronSummerTree.dds</c>),
        /// null for none: the texture files a standard tree needs are copied into the map from here. Null makes every standard tree
        /// stay as Reforged, as a build does when no game install is found.
        /// </summary>
        public Func<string, byte[]?>? Reads { get; init; }

        /// <summary>
        /// Whether the Reforged tier holds a file by its path as the data writes it: the test for a tree's blight twin
        /// (<c>&lt;name&gt;Blight_Diffuse.dds</c>), which the tree bridges have none of. Null holds none.
        /// </summary>
        public Func<string, bool>? ReforgedHolds { get; init; }

        /// <summary>The standard objects whose Classic model holds a light, left as Reforged (filled by the build; shared by copies of the setting).</summary>
        internal HashSet<string> LeftForLight { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>The standard doodads whose Classic model has a replaceable texture the game does not fill, left as Reforged.</summary>
        internal HashSet<string> LeftForTexture { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>The standard objects whose Classic model file could not be read as an MDX, left as Reforged.</summary>
        internal HashSet<string> LeftUnreadable { get; } = new HashSet<string>(StringComparer.Ordinal);

        // The plan for the standard trees, made once and shared by the copies of the setting (the map's code and the object files read the same).
        private readonly (StandardData Standard, StockTrees Trees)?[] plan = new (StandardData, StockTrees)?[1];

        private readonly Dictionary<string, MdxChecks.Content?> modelContents = new Dictionary<string, MdxChecks.Content?>(StringComparer.OrdinalIgnoreCase);

        // The kinds of object files whose standard objects get their model and icon paths written; the others have none.
        private static readonly string[] Covered = { "unit", "ability", "buff", "item", "destructable", "doodad", "upgrade" };

        /// <summary>What the game's Classic storage holds, for <see cref="Holds"/>: a path as the game reads it there, under the extension it is stored with.</summary>
        /// <param name="game">The game's files.</param>
        /// <returns>Whether the Classic storage holds the path.</returns>
        public static Func<string, bool> ClassicHolds(Moonwell.GameData.GameFiles game)
        {
            return path => AssetChecks.Swapped(path).Any(other => game.Find(other, "sd", true) != null);
        }

        /// <summary>The Classic storage's files, for <see cref="Reads"/>: a path as the game reads it there.</summary>
        /// <param name="game">The game's files.</param>
        /// <returns>The bytes of the file; null when the Classic storage lacks it.</returns>
        public static Func<string, byte[]?> ClassicReads(Moonwell.GameData.GameFiles game)
        {
            return path => game.Read(path, "sd", true);
        }

        /// <summary>What the Reforged tier holds, for <see cref="ReforgedHolds"/>.</summary>
        /// <param name="game">The game's files.</param>
        /// <returns>Whether a Reforged tier holds the path.</returns>
        public static Func<string, bool> ReforgedHoldsOf(Moonwell.GameData.GameFiles game)
        {
            return path => game.Find(path, "hd") != null;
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
        /// <returns>The number of paths written and the number of look values written (<see cref="WriteLooks"/>), for the log.</returns>
        /// <param name="trees">The plan for the standard trees (<see cref="Trees"/>); null makes it here.</param>
        internal (int Paths, int Looks) Write(Kind fileKind, StandardData standard, SourceObjectFile main, SourceObjectFile skin, StockTrees? trees = null)
        {
            var kind = Moonwell.MapFiles.Kinds.Key(fileKind);
            if (!Covered.Contains(kind))
            {
                return (0, 0);
            }

            var fields = standard.Fields(kind).Where(field => field.Asset).ToList();
            if (fields.Count == 0)
            {
                return (0, 0);
            }

            trees ??= kind == "destructable" ? Trees(standard) : null;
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
                        // The game ignores a changed texture (btxf) on a standard destructable's entry (seen 12-14), so a tree's Classic
                        // mesh gets its Classic texture as a file in the map under the name Reforged reads (ImportTrees): the kinds of a
                        // texture name the plan writes get the model, the others stay as Reforged draws them.
                        if (field.Id == "bfil" && (trees != null && trees.IsTree(id) ? !trees.Writes(id) : texture.Text != null || texture.Lacking))
                        {
                            continue;
                        }

                        // A canopy tree's Classic model is read from the map, with no storage prefix (StockTrees.Carried).
                        var text = field.Id == "bfil" && trees?.CarriedOf(id) is { } carried ? carried.Path : Prefixed(standard.ClassicValue(id, field.Id, Set, level), HoldsFor(kind, field.Id, variations));
                        if (text == null || (entries.TryGetValue(id, out var existing) && existing.Find(field.Id, level) != null))
                        {
                            continue;
                        }

                        // A Classic model that lights the ground in Reforged graphics, or a doodad's that has a replaceable texture nothing fills, stays as Reforged.
                        if (field.Id == ModelField(kind) && trees?.IsTree(id) != true && ModelFlaw(kind, text, variations) is { } flaw)
                        {
                            Leave(flaw, id);
                            continue;
                        }

                        if (!entries.TryGetValue(id, out existing))
                        {
                            entries[id] = existing = table.File.AddOriginal(id);
                        }

                        existing.Set(field.Id, level, level > 0 ? field.Pointer : 0, new FieldValue.Text(text));
                        written++;
                        SetCount(existing, field.Id, trees?.CarriedOf(id));
                        if (field.Id == "bfil" && kind == "destructable" && trees?.IsTree(id) != true && ClassicTexture(standard, id) is { } classicTexture)
                        {
                            foreach (var (textureField, value) in classicTexture)
                            {
                                var home = standard.Fields(kind).FirstOrDefault(one => one.Id == textureField);
                                var homeEntries = home == null ? null : home.Skin ? skinEntries : mainEntries;
                                if (home != null && homeEntries != null)
                                {
                                    if (!homeEntries.TryGetValue(id, out var target))
                                    {
                                        homeEntries[id] = target = (home.Skin ? skin : main).File.AddOriginal(id);
                                    }

                                    if (target.Find(textureField, 0) == null)
                                    {
                                        target.Set(textureField, 0, 0, value);
                                    }
                                }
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
                            // A class based on a canopy tree reads the model carried in the map, as the standard canopy does (not seen in the game).
                            var text = field.Id == "bfil" && trees?.CarriedOf(entry.BaseId) is { } carried ? carried.Path : texture.Lacking && field.Id == "bfil" ? null : Prefixed(standard.ClassicValue(entry.BaseId, field.Id, Set, level), HoldsFor(kind, field.Id, variations));
                            if (text != null && field.Id == ModelField(kind) && trees?.IsTree(entry.BaseId) != true && ModelFlaw(kind, text, variations) != null)
                            {
                                text = null;
                            }

                            if (text != null && entry.Find(field.Id, level) == null)
                            {
                                entry.Set(field.Id, level, level > 0 ? field.Pointer : 0, new FieldValue.Text(text));
                                written++;
                                SetCount(entry, field.Id, trees?.CarriedOf(entry.BaseId));
                                if (field.Id == "bfil" && kind == "destructable" && trees?.IsTree(entry.BaseId) != true && ClassicTexture(standard, entry.BaseId) is { } classicTexture)
                                {
                                    foreach (var (textureField, value) in classicTexture)
                                    {
                                        var home = standard.Fields(kind).FirstOrDefault(one => one.Id == textureField);
                                        var target = home == null ? null : (home.Skin ? skin : main).File.Custom.FirstOrDefault(one => one.Id == entry.Id);
                                        if (target != null && target.Find(textureField, 0) == null)
                                        {
                                            target.Set(textureField, 0, 0, value);
                                        }
                                    }
                                }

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

            return (written, WriteLooks(kind, standard, main, skin, trees));
        }

        // The field that holds a kind's model: umdl, ifil, bfil or dfil; empty for a kind whose standard objects have no model field here.
        private static string ModelFieldOf(string kind)
        {
            return kind switch { "unit" => "umdl", "item" => "ifil", "destructable" => "bfil", "doodad" => "dfil", _ => string.Empty };
        }

        /// <summary>
        /// The text the build writes in a model field for the Classic model of a standard object, or of an object of the map based on it
        /// (<paramref name="custom"/>); null where the model stays as it is: a kind with no model field, an object the set's tables
        /// leave out, a path the Classic storage lacks, a tree kind the plan does not write, a model with a light or a texture nothing
        /// fills. The one decision, which <see cref="Write"/> and the values of the map's code (<see cref="ClassicLook"/>) both rest on.
        /// </summary>
        /// <param name="kind">The kind's file key.</param>
        /// <param name="standard">The standard data.</param>
        /// <param name="id">The standard object's id (the object the map's own is based on, for <paramref name="custom"/>).</param>
        /// <param name="trees">The plan for the standard trees; null for a kind with none.</param>
        /// <param name="custom">Whether it is the map's own object (a declared class's or one World Editor made).</param>
        /// <param name="ownVariations">The number of variations the map's object sets itself; null reads the standard object's.</param>
        /// <returns>The text; null for none.</returns>
        internal string? ModelText(string kind, StandardData standard, string id, StockTrees? trees, bool custom, string? ownVariations = null)
        {
            var field = ModelFieldOf(kind);
            if (field.Length == 0 || (!custom && standard.IsMissing(id, Set)))
            {
                return null;
            }

            var variations = CountOf(kind, VariationsOf(kind, ownVariations ?? standard.Value(id, VariationField(kind), 0, Set)));
            var texture = TextureOf(kind, standard.ClassicValue(id, "btxf", Set));
            var tree = trees?.IsTree(id) == true;
            string? text;
            if (field == "bfil")
            {
                if (!custom && (trees != null && tree ? !trees.Writes(id) : texture.Text != null || texture.Lacking))
                {
                    return null;
                }

                text = trees?.CarriedOf(id) is { } carried ? carried.Path : custom && texture.Lacking ? null : Prefixed(standard.ClassicValue(id, field, Set), HoldsFor(kind, field, variations));
            }
            else
            {
                text = Prefixed(standard.ClassicValue(id, field, Set), HoldsFor(kind, field, variations));
            }

            return text != null && field == ModelField(kind) && !tree && ModelFlaw(kind, text, variations) != null ? null : text;
        }

        /// <summary>
        /// The Classic reading of a look field (<c>Moonwell.GameData.ClassicLooks</c>) of a standard object, as the game's text, when the build writes
        /// it beside the Classic model: the field is one the graphics modes read differently, and the model of the object is the Classic one
        /// the build writes (<see cref="ModelText"/>). Null for the other fields and for an object whose model stays as it is.
        /// </summary>
        /// <param name="standard">The standard data.</param>
        /// <param name="kind">The kind's file key.</param>
        /// <param name="id">The standard object's id.</param>
        /// <param name="field">The field's id.</param>
        /// <param name="trees">The plan for the standard trees; null for a kind with none.</param>
        /// <param name="custom">Whether it is the map's own object.</param>
        /// <param name="ownVariations">The number of variations the map's object sets itself; null reads the standard object's.</param>
        /// <returns>The text; null for none.</returns>
        internal string? ClassicLook(StandardData standard, string kind, string id, string field, StockTrees? trees = null, bool custom = false, string? ownVariations = null)
        {
            if (!ClassicLooks.Of(kind).Contains(field) || !standard.DiffersByMode(id, field, 0, Set))
            {
                return null;
            }

            return standard.ClassicLook(id, field, Set) is { } look && ModelText(kind, standard, id, trees, custom, ownVariations) != null ? look : null;
        }

        // The look fields of a kind that the standard data holds, with the model field.
        private static (List<StandardData.ObjectField> Looks, StandardData.ObjectField? Model) LooksOf(StandardData standard, string kind)
        {
            var all = standard.Fields(kind);
            var looks = ClassicLooks.Of(kind).Select(id => all.FirstOrDefault(field => field.Id == id)).OfType<StandardData.ObjectField>().ToList();
            return (looks, all.FirstOrDefault(field => field.Id == ModelFieldOf(kind)));
        }

        private static FieldValue LookValue(StandardData.ObjectField field, string text)
        {
            return field.Store switch
            {
                "int" => new FieldValue.Int(int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture)),
                "unreal" => new FieldValue.Unreal(float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture)),
                _ => new FieldValue.Real(float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture)),
            };
        }

        // The look values that belong to the Classic model: for each object (standard or the map's own) whose model entry holds the
        // Classic model the build just wrote, the Classic reading of each look field the graphics modes read differently, unless the
        // object has a value of its own for it. An object whose model is the map's own, or stays as Reforged, keeps its Reforged values.
        private int WriteLooks(string kind, StandardData standard, SourceObjectFile main, SourceObjectFile skin, StockTrees? trees)
        {
            var (looks, model) = LooksOf(standard, kind);
            if (looks.Count == 0 || model == null)
            {
                return 0;
            }

            var written = 0;
            var modelTable = model.Skin ? skin : main;
            var originals = new[] { main, skin }.ToDictionary(table => table, OriginalsOf);
            foreach (var id in standard.Ids(kind).OrderBy(id => id, StringComparer.Ordinal))
            {
                var text = ModelText(kind, standard, id, trees, false);
                if (text == null || !originals[modelTable].TryGetValue(id, out var modelEntry) || !HoldsText(modelEntry, model.Id, 0, text))
                {
                    continue;
                }

                foreach (var look in looks)
                {
                    if (ClassicLook(standard, kind, id, look.Id, trees) is { } value)
                    {
                        var table = look.Skin ? skin : main;
                        if (!originals[table].TryGetValue(id, out var entry))
                        {
                            originals[table][id] = entry = table.File.AddOriginal(id);
                        }

                        if (entry.Find(look.Id, 0) == null)
                        {
                            entry.Set(look.Id, 0, 0, LookValue(look, value));
                            written++;
                        }
                    }
                }
            }

            foreach (var modelEntry in modelTable.File.Custom.ToList())
            {
                var own = modelEntry.Find(VariationField(kind), 0)?.Value is FieldValue.Int count ? count.Value.ToString(CultureInfo.InvariantCulture) : null;
                var text = ModelText(kind, standard, modelEntry.BaseId, trees, true, own);
                if (text == null || !HoldsText(modelEntry, model.Id, 0, text))
                {
                    continue;
                }

                foreach (var look in looks)
                {
                    if (ClassicLook(standard, kind, modelEntry.BaseId, look.Id, trees, true, own) is { } value)
                    {
                        var table = look.Skin ? skin : main;
                        var entry = table.File.Custom.FirstOrDefault(one => one.Id == modelEntry.Id) ?? table.File.AddCustom(modelEntry.BaseId, modelEntry.Id);
                        if (entry.Find(look.Id, 0) == null)
                        {
                            entry.Set(look.Id, 0, 0, LookValue(look, value));
                            written++;
                        }
                    }
                }
            }

            return written;
        }

        private static bool HoldsText(ObjectEntry entry, string field, int level, string text)
        {
            return entry.Find(field, level)?.Value is FieldValue.Text held && held.Value == text;
        }

        private static string ModelField(string kind)
        {
            return kind == "doodad" ? "dfil" : kind == "destructable" ? "bfil" : string.Empty;
        }

        private void Leave(string flaw, string id)
        {
            (flaw == "light" ? LeftForLight : flaw == "texture" ? LeftForTexture : LeftUnreadable).Add(id);
        }

        // Why a Classic model written for a doodad or destructable stays as Reforged: "light" for a model with a light node, "texture" for a
        // doodad's with a replaceable texture other than team colour and glow, "unreadable" for a file that cannot be read as an MDX; null when
        // it may be written or when the build cannot read the game's files (Reads). Every file the game may read is checked: the bare one for
        // one variation, each numbered one (the bare one where a number is missing, as the game falls back) for more.
        private string? ModelFlaw(string kind, string text, int variations)
        {
            if (Reads == null || (kind != "doodad" && kind != "destructable"))
            {
                return null;
            }

            var found = new List<MdxChecks.Content?>();
            foreach (var part in text.Split(','))
            {
                var path = part.Trim();
                path = path.StartsWith(Fields.AssetPrefix, StringComparison.OrdinalIgnoreCase) ? path[Fields.AssetPrefix.Length..] : path;
                if (path.Length == 0)
                {
                    continue;
                }

                if (variations > 1 && !path.EndsWith(".mdl", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".mdx", StringComparison.OrdinalIgnoreCase))
                {
                    for (var number = 0; number < variations; number++)
                    {
                        found.Add(ContentOf(path + number.ToString(CultureInfo.InvariantCulture), path));
                    }
                }
                else
                {
                    found.Add(ContentOf(path, path));
                }
            }

            if (found.Any(content => content is not { Readable: true }))
            {
                return "unreadable";
            }

            return found.Any(content => content!.Value.Light) ? "light" : kind == "doodad" && found.Any(content => content!.Value.Replaceable) ? "texture" : null;
        }

        private MdxChecks.Content? ContentOf(string file, string fallback)
        {
            if (!modelContents.TryGetValue(file, out var content))
            {
                var bytes = Reads!(file) ?? (fallback == file ? null : Reads(fallback));
                modelContents[file] = content = bytes == null ? null : MdxChecks.Read(bytes);
            }

            return content;
        }

        /// <summary>The line of the build log that says how many kinds stayed as Reforged because of their Classic model; null for none.</summary>
        internal string? LeftNote()
        {
            var total = LeftForLight.Count + LeftForTexture.Count + LeftUnreadable.Count;
            if (total == 0)
            {
                return null;
            }

            return $"note: StockAssets.Classic left {total.ToString(CultureInfo.InvariantCulture)} standard objects as Reforged because of their Classic model: {LeftForLight.Count.ToString(CultureInfo.InvariantCulture)} with a light node, {LeftForTexture.Count.ToString(CultureInfo.InvariantCulture)} doodads with a replaceable texture the game does not fill, {LeftUnreadable.Count.ToString(CultureInfo.InvariantCulture)} whose file cannot be read";
        }

        // A cliff-textured kind whose Definitive Edition values hold no texture id and no file (the city gates YTc1, YTc2 and YTc4) has a Classic
        // mesh with no texture at all in Reforged graphics: white. Its Classic reading holds the replaceable texture id and file, and both are
        // written with the model, as every other cliff-textured kind has them in the Definitive Edition's values (seen 12-15 by hand: the file
        // alone stays white, with the id the gates draw with the tileset's Reforged cliff texture). Only for a kind whose Classic model is another file than the Definitive Edition's: where
        // both modes read one model (YT66 and YTcn have the same gap), Reforged draws the stock object as it does without this. Null otherwise.
        private (string Field, FieldValue Value)[]? ClassicTexture(StandardData standard, string id)
        {
            static bool Blank(string? text) => string.IsNullOrEmpty(text) || text == "-" || text == "_" || text == "0";
            var file = standard.ClassicValue(id, "btxf", Set);
            var number = standard.ClassicValue(id, "btxi", Set);
            var classicModel = standard.ClassicValue(id, "bfil", Set);
            var model = standard.Value(id, "bfil", 0, Set);
            if (string.IsNullOrEmpty(classicModel) || string.Equals(classicModel, model, StringComparison.OrdinalIgnoreCase)
                || !Blank(standard.Value(id, "btxi", 0, Set)) || !Blank(standard.Value(id, "btxf", 0, Set)) || Blank(file) || Blank(number)
                || !int.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                return null;
            }

            return new (string, FieldValue)[] { ("btxi", new FieldValue.Int(parsed)), ("btxf", new FieldValue.Text(file!)) };
        }

        // A carried model is read by number in Reforged graphics only when the entry says how many variations there are (seen 12-15 by hand on a
        // built map: with the Classic count next to the carried path, Reforged draws the three shapes). The entry's own count, if it has one, wins.
        private static void SetCount(ObjectEntry entry, string field, StockTrees.Carried? carried)
        {
            if (field == "bfil" && carried != null && entry.Find("bvar", 0) == null)
            {
                entry.Set("bvar", 0, 0, new FieldValue.Int(carried.Count));
            }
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
        // A texture with no extension is a tree's (Reforged reads the HD tier's set for it): a map's own class that inherits it gets it
        // with the storage too when the Classic storage holds it (looked up with .dds, which also finds a .blp), and its model is left
        // out when it does not, as a Classic mesh with the HD texture draws garbled. A standard destructable gets neither. No value,
        // the placeholder _ and a texture with an extension stay. The replaceable texture id (btxi) is never written: a written
        // value, even the standard one, draws the object white (seen 12-14).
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
        internal static int CountOf(string kind, string? text)
        {
            return (kind == "doodad" || kind == "destructable") && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) ? Math.Max(count, 1) : 1;
        }

        // What a field's path must satisfy to be written. A doodad's or destructable's model is also held when the Classic storage lacks the bare path
        // but holds a file for each variation, the path with the number of the variation after it (Obelisk0, Obelisk1, ...): the game
        // appends the number itself, so the bare path is written (seen 12-14). A count above the files the storage holds leaves it out.
        // With one variation (or none) the game asks for the bare name, so only the bare file counts: the Ruins Tomb doodads EMt0, ET00 and
        // EW00 hold only numbered files and drew nothing under the prefix (seen 12-15). With more than one variation and only the bare file held
        // the path is written, as before (not looked into yet).
        internal Func<string, bool>? HoldsFor(string kind, string field, int variations)
        {
            var holds = Holds;
            if (holds == null || !((kind == "doodad" && field == "dfil") || (kind == "destructable" && field == "bfil")))
            {
                return holds;
            }

            if (variations <= 1)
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

        /// <summary>Which of the standard tree kinds are made Classic: the kinds of one texture name together, or none of them (<see cref="StockTrees"/>).</summary>
        /// <param name="standard">The standard data.</param>
        /// <returns>The plan.</returns>
        internal StockTrees Trees(StandardData standard)
        {
            if (plan[0] is not { } made || !ReferenceEquals(made.Standard, standard))
            {
                plan[0] = made = (standard, StockTrees.Plan(this, standard));
            }

            return made.Trees;
        }

        /// <summary>
        /// Puts the texture files of the written tree kinds into the staged map, once for each texture name, as <c>&lt;H&gt;_Diffuse.dds</c> and
        /// its blight twin: a file of that name the map has already, in its folder or its assets, stays. Writes the build log's note.
        /// </summary>
        /// <param name="trees">The plan.</param>
        /// <param name="stagedFolder">The staged map folder.</param>
        /// <param name="assetsFolder">The map's assets folder.</param>
        /// <param name="log">The build log.</param>
        /// <param name="imported">Where the paths of the files added go, for the map's import list.</param>
        internal static void ImportTrees(StockTrees trees, string stagedFolder, string assetsFolder, TextWriter log, ICollection<string>? imported)
        {
            var assets = AssetFiles.Find(assetsFolder);
            var added = new List<(string Path, int Size)>();
            var kept = new List<string>();
            var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var group in trees.Groups.Where(group => group.Written))
            {
                var files = new List<(string Path, byte[]? Bytes)> { (group.PlainPath, group.Plain), (group.BlightPath, group.Blight) };
                files.AddRange(group.Models.SelectMany(model => model.Files).Select(file => (file.Path, (byte[]?)file.Bytes)));
                foreach (var (path, bytes) in files)
                {
                    if (bytes == null || !done.Add(path))
                    {
                        continue;
                    }

                    var target = Path.Combine(stagedFolder, path);
                    if (File.Exists(target) || assets.Contains(path, StringComparer.OrdinalIgnoreCase))
                    {
                        kept.Add(path);
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.WriteAllBytes(target, bytes);
                    imported?.Add(path);
                    added.Add((path, bytes.Length));
                }
            }

            var note = trees.Note(added, kept);
            if (note != null)
            {
                log.WriteLine(note);
            }
        }

        /// <summary>The line of the build log that says how many values the setting wrote.</summary>
        /// <param name="count">The number of paths written over every kind.</param>
        /// <param name="looks">The number of look values written beside the Classic models (scale, animation speeds, tints and the like).</param>
        /// <returns>The note.</returns>
        public static string Note(int count, int looks = 0)
        {
            var more = looks == 0 ? string.Empty : $" and {looks.ToString(CultureInfo.InvariantCulture)} look values (scale, animation speed, tints) of those models";
            return $"note: StockAssets.Classic wrote {count.ToString(CultureInfo.InvariantCulture)} model and icon paths with the {Fields.AssetPrefix} prefix{more}";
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
