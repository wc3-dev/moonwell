using System.Text;
using Moonwell.GameData;
using Moonwell.MapFiles;

namespace Moonwell.Build.Tests
{
    /// <summary>The map class's StockAssets of Classic: the Classic path of each stock object's model fields, under a storage prefix.</summary>
    [Collection("Builds 2")]
    public sealed class StockAssetsTests : IClassFixture<DeclarationsTests.BuiltObjects>, IDisposable
    {
        private readonly DeclarationsTests.BuiltObjects built;
        private readonly string folder = Path.Combine(Path.GetTempPath(), "moonwell-stockassets-" + Guid.NewGuid().ToString("N"));
        private readonly StringWriter log = new StringWriter { NewLine = "\n" };

        public StockAssetsTests(DeclarationsTests.BuiltObjects built)
        {
            this.built = built;
            Directory.CreateDirectory(Path.Combine(folder, "map"));
            File.WriteAllBytes(Path.Combine(folder, "map", "war3map.w3i"), Array.Empty<byte>());
            File.WriteAllText(Path.Combine(folder, "Sample.csproj"), "<Project />");
        }

        public void Dispose()
        {
            Directory.Delete(folder, true);
        }

        [Fact]
        public void None_writes_no_stock_object()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), null);

            Assert.False(File.Exists(Path.Combine(staged, "war3map.w3u")));
            Assert.DoesNotContain("StockAssets", log.ToString());
        }

        [Fact]
        public void Classic_writes_every_stock_unit_item_and_destructable_that_has_a_model()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            var units = Read(staged, Kind.Unit, "war3mapSkin.w3u");
            Assert.True(units.Original.Count(entry => entry.Find("umdl", 0) != null) > 800);
            Assert.Empty(units.Custom);
            Assert.Equal(@"war3.w3mod:units\human\Footman\Footman", TextOf(units, "hfoo", "umdl"));
            Assert.StartsWith("note: StockAssets.Classic wrote ", log.ToString());
            Assert.Contains("model and icon paths with the war3.w3mod: prefix", log.ToString());
        }

        [Fact]
        public void Classic_writes_the_classic_reading_of_a_path_the_graphics_modes_read_differently()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            // The Definitive Edition's tables hold Cenarius's own model; Classic's hold the Keeper of the Grove's.
            Assert.Equal("Units\\NightElf\\Cenarius\\Cenarius", built.Standard.Value("Ecen", "umdl", 0, null));
            Assert.Equal(@"war3.w3mod:units\nightelf\HeroKeeperoftheGrove\HeroKeeperoftheGrove", TextOf(Read(staged, Kind.Unit, "war3mapSkin.w3u"), "Ecen", "umdl"));
            Assert.Equal(@"war3.w3mod:units\nightelf\HeroKeeperoftheGrove\HeroKeeperoftheGrove_portrait", TextOf(Read(staged, Kind.Unit, "war3mapSkin.w3u"), "Ecen", "upor"));
        }

        [Fact]
        public void Classic_prefixes_each_path_of_a_list_and_skips_one_that_has_a_storage()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            var abilities = Read(staged, Kind.Ability, "war3mapSkin.w3a");
            Assert.Equal(
                @"war3.w3mod:Abilities\Spells\Human\FlameStrike\FlameStrike1.mdl,war3.w3mod:Abilities\Spells\Human\FlameStrike\FlameStrike2.mdl,war3.w3mod:Abilities\Spells\Human\FlameStrike\FlameStrike.mdl",
                TextOf(abilities, "ACfs", "asat"));

            // The one standard item whose value names the storage has none written.
            var items = Read(staged, Kind.Item, "war3mapSkin.w3t");
            var named = built.Standard.Ids("item").Where(id => built.Standard.Value(id, "ifil", 0, null)?.Contains(".w3mod:") == true).ToList();
            Assert.NotEmpty(named);
            Assert.All(named, id => Assert.DoesNotContain(items.Original, entry => entry.BaseId == id && entry.Find("ifil", 0) != null));
        }

        [Fact]
        public void Classic_keeps_a_model_the_class_sets_and_prefixes_the_one_it_inherits()
        {
            var replaced = Declared("Objects.Footman", "hfoo", true, new SortedDictionary<string, object?> { ["umdl"] = "Units\\Mine\\Mine.mdx" });
            var created = Declared("Objects.Knight", "hkni", false, new SortedDictionary<string, object?> { ["uspa"] = "Mine\\Spawn.mdl" });
            var ids = new Dictionary<string, string> { ["Objects.Footman"] = "hfoo", ["Objects.Knight"] = "h000" };

            var staged = Write(new[] { replaced, created }, new StockAssets(null), ids);

            var units = Read(staged, Kind.Unit, "war3mapSkin.w3u");
            Assert.Equal(@"Units\Mine\Mine.mdx", TextOf(units, "hfoo", "umdl"));
            Assert.Equal(@"war3.w3mod:" + built.Standard.ClassicValue("hfoo", "uspa", null), TextOf(units, "hfoo", "uspa"));
            var knight = Assert.Single(units.Custom, entry => entry.Id == "h000");
            Assert.Equal(@"Mine\Spawn.mdl", ((FieldValue.Text)knight.Find("uspa", 0)!.Value).Value);
            Assert.Equal(@"war3.w3mod:" + built.Standard.ClassicValue("hkni", "umdl", null), ((FieldValue.Text)knight.Find("umdl", 0)!.Value).Value);
        }

        [Fact]
        public void Classic_does_not_write_a_path_the_classic_storage_lacks()
        {
            var lacking = built.Standard.ClassicValue("hfoo", "umdl", null)!;
            var stock = new StockAssets(null) { Holds = path => !string.Equals(path, lacking, StringComparison.OrdinalIgnoreCase) };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            var units = Read(staged, Kind.Unit, "war3mapSkin.w3u");
            Assert.Null(units.Original.Single(entry => entry.BaseId == "hfoo").Find("umdl", 0));
            Assert.Equal(@"war3.w3mod:" + built.Standard.ClassicValue("hfoo", "uspa", null), TextOf(units, "hfoo", "uspa"));
        }

        [Fact]
        public void Classic_leaves_out_of_a_list_only_the_paths_the_classic_storage_lacks()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = path => !path.EndsWith("FlameStrike2.mdl", StringComparison.OrdinalIgnoreCase) });

            Assert.Equal(
                @"war3.w3mod:Abilities\Spells\Human\FlameStrike\FlameStrike1.mdl,war3.w3mod:Abilities\Spells\Human\FlameStrike\FlameStrike.mdl",
                TextOf(Read(staged, Kind.Ability, "war3mapSkin.w3a"), "ACfs", "asat"));
        }

        [Fact]
        public void Classic_writes_the_icons_of_units_abilities_items_and_buffs()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            var units = Read(staged, Kind.Unit, "war3mapSkin.w3u");
            Assert.Equal(@"war3.w3mod:ReplaceableTextures\CommandButtons\BTNHeroPaladin.blp", TextOf(units, "Hpal", "uico"));
            Assert.Equal(@"war3.w3mod:UI\Glues\ScoreScreen\scorescreen-hero-paladin.blp", TextOf(units, "Hpal", "ussi"));
            Assert.Equal(@"war3.w3mod:ReplaceableTextures\CommandButtons\BTNStormBolt.blp", TextOf(Read(staged, Kind.Ability, "war3mapSkin.w3a"), "AHtb", "aart"));
            Assert.Equal(@"war3.w3mod:ReplaceableTextures\CommandButtons\BTNStormBolt.blp", TextOf(Read(staged, Kind.Ability, "war3mapSkin.w3a"), "AHtb", "arar"));
            Assert.Equal(@"war3.w3mod:ReplaceableTextures\CommandButtons\BTNCheese.blp", TextOf(Read(staged, Kind.Item, "war3mapSkin.w3t"), "ches", "iico"));
            Assert.Equal(@"war3.w3mod:ReplaceableTextures\CommandButtons\BTNBerserkForTrolls.blp", TextOf(Read(staged, Kind.Buff, "war3mapSkin.w3h"), "Bbsk", "fart"));
        }

        [Fact]
        public void Classic_writes_the_classic_reading_of_an_icon_the_graphics_modes_read_differently()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            var classic = built.Standard.ClassicValue("hmpr", "uico", null);
            Assert.NotEqual(built.Standard.Value("hmpr", "uico", 0, null), classic);
            Assert.Equal(@"war3.w3mod:" + classic, TextOf(Read(staged, Kind.Unit, "war3mapSkin.w3u"), "hmpr", "uico"));
        }

        [Fact]
        public void Classic_writes_the_icon_of_each_level_of_an_upgrade()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            var entry = Read(staged, Kind.Upgrade, "war3mapSkin.w3q").Original.Single(one => one.BaseId == "Rhme");
            Assert.Equal(@"war3.w3mod:ReplaceableTextures\CommandButtons\BTNSteelMelee.blp", ((FieldValue.Text)entry.Find("gar1", 1)!.Value).Value);
            Assert.Equal(@"war3.w3mod:ReplaceableTextures\CommandButtons\BTNThoriumMelee.blp", ((FieldValue.Text)entry.Find("gar1", 2)!.Value).Value);
            Assert.Equal(@"war3.w3mod:ReplaceableTextures\CommandButtons\BTNArcaniteMelee.blp", ((FieldValue.Text)entry.Find("gar1", 3)!.Value).Value);
            Assert.Null(entry.Find("gar1", 4));
            Assert.Null(entry.Find("gar1", 0));
        }

        [Fact]
        public void Classic_writes_the_model_of_each_stock_doodad()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            var doodads = Read(staged, Kind.Doodad, "war3map.w3d");
            Assert.True(doodads.Original.Count(entry => entry.Find("dfil", 0) != null) > 500);
            Assert.Equal(@"war3.w3mod:Doodads\LordaeronSummer\Props\ArcheryRange\ArcheryRange", TextOf(doodads, "LOar", "dfil"));
            Assert.Equal(@"war3.w3mod:" + built.Standard.ClassicValue("ACt0", "dfil", null), TextOf(doodads, "ACt0", "dfil"));
            Assert.EndsWith("VillageBuilding1.mdl", TextOf(doodads, "ACt0", "dfil"));
        }

        [Fact]
        public void Classic_writes_the_bare_path_of_a_doodad_whose_classic_files_are_numbered_by_variation()
        {
            var id = "AOob";
            Assert.Equal("3", built.Standard.Value(id, "dvar", 0, null));
            var path = built.Standard.Value(id, "dfil", 0, null)!;
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(path + "0", path + "1", path + "2") });

            Assert.Equal("war3.w3mod:" + path, TextOf(Read(staged, Kind.Doodad, "war3map.w3d"), id, "dfil"));
        }

        [Fact]
        public void Classic_leaves_out_a_doodad_with_more_variations_than_the_classic_files()
        {
            var id = "APms";
            Assert.Equal("4", built.Standard.Value(id, "dvar", 0, null));
            var path = built.Standard.Value(id, "dfil", 0, null)!;
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(path + "0", path + "1") });

            Assert.False(File.Exists(Path.Combine(staged, "war3map.w3d")));
        }

        [Theory]
        [InlineData("EMt0")]
        [InlineData("ET00")]
        [InlineData("EW00")]
        public void Classic_leaves_out_a_doodad_of_one_variation_whose_classic_files_are_only_numbered(string id)
        {
            Assert.Equal("1", built.Standard.Value(id, "dvar", 0, null));
            var path = built.Standard.ClassicValue(id, "dfil", null)!;

            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(path + "0", path + "1") });

            Assert.False(File.Exists(Path.Combine(staged, "war3map.w3d")));
        }

        [Fact]
        public void Classic_writes_a_doodad_of_one_variation_whose_classic_storage_holds_the_bare_path()
        {
            var path = built.Standard.ClassicValue("EMt0", "dfil", null)!;

            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(path, path + "0", path + "1") });

            Assert.Equal("war3.w3mod:" + path, TextOf(Read(staged, Kind.Doodad, "war3map.w3d"), "EMt0", "dfil"));
        }

        [Fact]
        public void Classic_writes_the_classic_texture_id_and_file_of_a_gate_whose_definitive_edition_values_hold_none()
        {
            Assert.Null(built.Standard.Value("YTc1", "btxi", 0, null));
            var model = built.Standard.ClassicValue("YTc1", "bfil", null)!;

            var entry = Destructable(Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(model) }), "YTc1");

            Assert.Equal("war3.w3mod:" + model, TextOf(entry, "bfil"));
            Assert.Equal(11, ((FieldValue.Int)entry.Find("btxi", 0)!.Value).Value);
            Assert.Equal(@"ReplaceableTextures\Cliff\Cliff1.blp", TextOf(entry, "btxf"));
        }

        [Fact]
        public void Classic_writes_only_the_model_of_a_gate_whose_definitive_edition_values_hold_a_texture()
        {
            var model = built.Standard.ClassicValue("YTce", "bfil", null)!;

            var entry = Destructable(Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(model) }), "YTce");

            Assert.Equal("war3.w3mod:" + model, TextOf(entry, "bfil"));
            Assert.Null(entry.Find("btxi", 0));
            Assert.Null(entry.Find("btxf", 0));
        }

        [Fact]
        public void Classic_gives_a_class_based_on_a_texture_less_gate_its_classic_texture_unless_it_sets_one()
        {
            var model = built.Standard.ClassicValue("YTc1", "bfil", null)!;
            var plain = new DeclaredObject("Objects.Gate", "destructable", "YTc1", false, null, null, new SortedDictionary<string, object?>(), Array.Empty<string>());
            var own = new DeclaredObject("Objects.OwnGate", "destructable", "YTc1", false, null, null, new SortedDictionary<string, object?> { ["btxf"] = @"ReplaceableTextures\Cliff\Cliff0.blp" }, Array.Empty<string>());

            var staged = Write(new[] { plain, own }, new StockAssets(null) { Holds = Holding(model) }, new Dictionary<string, string> { ["Objects.Gate"] = "B000", ["Objects.OwnGate"] = "B001" });

            Assert.Equal(11, ((FieldValue.Int)CustomDestructable(staged, "B000").Find("btxi", 0)!.Value).Value);
            Assert.Equal(@"ReplaceableTextures\Cliff\Cliff1.blp", TextOf(CustomDestructable(staged, "B000"), "btxf"));
            Assert.Equal(@"ReplaceableTextures\Cliff\Cliff0.blp", TextOf(CustomDestructable(staged, "B001"), "btxf"));
        }

        // An MDX made here: MDLX and the chunks, a texture record being 268 bytes of which the first 4 are the replaceable id.
        private static byte[] Mdx(params (string Tag, byte[] Body)[] chunks)
        {
            var bytes = new List<byte>(Encoding.ASCII.GetBytes("MDLX"));
            foreach (var (tag, body) in chunks)
            {
                bytes.AddRange(Encoding.ASCII.GetBytes(tag));
                bytes.AddRange(BitConverter.GetBytes((uint)body.Length));
                bytes.AddRange(body);
            }

            return bytes.ToArray();
        }

        private static (string, byte[]) Textures(params uint[] ids)
        {
            return ("TEXS", ids.SelectMany(id => BitConverter.GetBytes(id).Concat(new byte[264])).ToArray());
        }

        private static (string, byte[]) Light()
        {
            return ("LITE", new byte[100]);
        }

        [Fact]
        public void The_mdx_reader_sees_a_light_and_a_replaceable_texture_other_than_team_colour_and_glow()
        {
            Assert.Equal(new MdxChecks.Content(true, true, false), MdxChecks.Read(Mdx(Light(), Textures(1))));
            Assert.Equal(new MdxChecks.Content(true, false, false), MdxChecks.Read(Mdx(Textures(0, 1, 2), ("LITE", Array.Empty<byte>()))));
            Assert.Equal(new MdxChecks.Content(true, false, true), MdxChecks.Read(Mdx(Textures(1, 11))));
        }

        [Fact]
        public void The_mdx_reader_calls_a_truncated_or_foreign_file_unreadable()
        {
            var whole = Mdx(Textures(0), Light());

            Assert.False(MdxChecks.Read(whole[..^5]).Readable);
            Assert.False(MdxChecks.Read(whole[..^96]).Readable);
            Assert.False(MdxChecks.Read(Encoding.ASCII.GetBytes("DDS 1234")).Readable);
            Assert.False(MdxChecks.Read(Mdx(("TEXS", new byte[100]))).Readable);
        }

        // A fake Classic storage with the bytes of these files, by path as the data writes it.
        private static Func<string, byte[]?> Files(Dictionary<string, byte[]> files)
        {
            return path => files.TryGetValue(path, out var bytes) || files.TryGetValue(path + ".mdx", out bytes) ? bytes : null;
        }

        [Fact]
        public void Classic_leaves_a_doodad_whose_classic_model_holds_a_light_as_reforged_and_counts_it()
        {
            var path = built.Standard.ClassicValue("LOth", "dfil", null)!;
            var stock = new StockAssets(null) { Holds = Holding(path), Reads = Files(new Dictionary<string, byte[]> { [path] = Mdx(Light(), Textures(1)) }) };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            Assert.False(File.Exists(Path.Combine(staged, "war3map.w3d")));
            Assert.Contains("left 1 standard objects as Reforged because of their Classic model: 1 with a light node, 0 doodads with a replaceable texture", log.ToString());
        }

        [Fact]
        public void Classic_leaves_a_doodad_whose_classic_model_has_a_replaceable_texture_as_reforged_but_writes_a_destructable()
        {
            var cave = built.Standard.ClassicValue("YCc1", "dfil", null)!;
            var cliff = built.Standard.ClassicValue("YT00", "bfil", null)!;
            var model = Mdx(Textures(0, 1, 2, 11));
            var stock = new StockAssets(null) { Holds = Holding(cave, cliff), Reads = Files(new Dictionary<string, byte[]> { [cave] = model, [cliff] = model }) };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            Assert.False(File.Exists(Path.Combine(staged, "war3map.w3d")));
            Assert.Equal("war3.w3mod:" + cliff, TextOf(Destructable(staged, "YT00"), "bfil"));
            Assert.Contains("0 with a light node, 1 doodads with a replaceable texture", log.ToString());
        }

        [Fact]
        public void Classic_checks_every_variation_file_of_a_doodad_and_writes_one_whose_files_are_clean()
        {
            var path = built.Standard.ClassicValue("AOob", "dfil", null)!;
            var files = new Dictionary<string, byte[]> { [path + "0"] = Mdx(Textures(1)), [path + "1"] = Mdx(Textures(1)), [path + "2"] = Mdx(Textures(1)) };
            var held = Holding(path + "0", path + "1", path + "2");

            var clean = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = held, Reads = Files(files) });
            files[path + "2"] = Mdx(Light());
            var lit = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = held, Reads = Files(files) });

            Assert.Equal("war3.w3mod:" + path, TextOf(Read(clean, Kind.Doodad, "war3map.w3d"), "AOob", "dfil"));
            Assert.False(File.Exists(Path.Combine(lit, "war3map.w3d")));
        }

        [Fact]
        public void Classic_leaves_a_model_it_cannot_read_as_reforged()
        {
            var path = built.Standard.ClassicValue("LOth", "dfil", null)!;
            var whole = Mdx(Textures(1), Light());
            var stock = new StockAssets(null) { Holds = Holding(path), Reads = Files(new Dictionary<string, byte[]> { [path] = whole[..^7] }) };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            Assert.False(File.Exists(Path.Combine(staged, "war3map.w3d")));
            Assert.Contains("1 whose file cannot be read", log.ToString());
        }

        [Fact]
        public void Classic_leaves_out_a_doodad_with_no_classic_file()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding() });

            Assert.False(File.Exists(Path.Combine(staged, "war3map.w3d")));
        }

        [Fact]
        public void Classic_writes_a_doodad_whose_classic_storage_holds_the_bare_path_as_before()
        {
            var id = "AOob";
            var path = built.Standard.Value(id, "dfil", 0, null)!;
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(path) });

            Assert.Equal("war3.w3mod:" + path, TextOf(Read(staged, Kind.Doodad, "war3map.w3d"), id, "dfil"));
        }

        // A fake Classic storage that holds exactly these paths (a bare path as the data writes it).
        private static Func<string, bool> Holding(params string[] paths)
        {
            return path => paths.Contains(path, StringComparer.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData("LTlt", 10)]
        [InlineData("LTt0", 1)]
        public void Classic_leaves_a_standard_tree_or_tree_bridge_as_reforged_when_the_textures_cannot_be_read(string id, int variations)
        {
            var texture = built.Standard.ClassicValue(id, "btxf", null)!;
            var model = built.Standard.Value(id, "bfil", 0, null)!;
            var held = Enumerable.Range(0, variations).Select(number => model + number).Append(model).Append(texture + ".dds").ToArray();

            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(held) });

            Assert.DoesNotContain(StagedDestructables(staged), entry => entry.BaseId == id);
        }

        [Fact]
        public void Classic_writes_the_model_and_the_texture_of_a_maps_own_class_that_inherits_a_standard_tree()
        {
            var texture = built.Standard.ClassicValue("LTlt", "btxf", null)!;
            var model = built.Standard.Value("LTlt", "bfil", 0, null)!;
            var tree = new DeclaredObject("Objects.Tree", "destructable", "LTlt", false, null, null, new SortedDictionary<string, object?>(), Array.Empty<string>());
            var held = Enumerable.Range(0, 10).Select(number => model + number).Append(texture + ".dds").ToArray();

            var staged = Write(new[] { tree }, new StockAssets(null) { Holds = Holding(held) }, new Dictionary<string, string> { ["Objects.Tree"] = "B000" });

            var custom = CustomDestructable(staged, "B000");
            Assert.Equal("war3.w3mod:" + model, TextOf(custom, "bfil"));
            Assert.Equal("war3.w3mod:" + texture, TextOf(custom, "btxf"));
            Assert.Null(custom.Find("btxi", 0));
        }

        [Fact]
        public void Classic_leaves_out_the_model_of_a_maps_own_tree_class_when_the_storage_lacks_the_texture()
        {
            var model = built.Standard.Value("LTlt", "bfil", 0, null)!;
            var tree = new DeclaredObject("Objects.Tree", "destructable", "LTlt", false, null, null, new SortedDictionary<string, object?>(), Array.Empty<string>());

            var staged = Write(new[] { tree }, new StockAssets(null) { Holds = Holding(model) }, new Dictionary<string, string> { ["Objects.Tree"] = "B000" });

            Assert.Null(CustomDestructable(staged, "B000").Find("bfil", 0));
        }

        [Fact]
        public void Classic_writes_only_the_model_of_a_destructable_whose_texture_has_an_extension()
        {
            var model = built.Standard.Value("YT00", "bfil", 0, null)!;
            Assert.EndsWith("Cliff0.blp", built.Standard.ClassicValue("YT00", "btxf", null));

            var entry = Destructable(Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(model) }), "YT00");

            Assert.Equal("war3.w3mod:" + model, TextOf(entry, "bfil"));
            Assert.Null(entry.Find("btxf", 0));
        }

        [Fact]
        public void Classic_writes_the_bare_path_of_a_destructable_whose_classic_files_are_numbered_by_variation()
        {
            Assert.Equal("5", built.Standard.Value("LTw0", "bvar", 0, null));
            var model = built.Standard.Value("LTw0", "bfil", 0, null)!;

            var entry = Destructable(Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(Enumerable.Range(0, 5).Select(number => model + number).ToArray()) }), "LTw0");

            Assert.Equal("war3.w3mod:" + model, TextOf(entry, "bfil"));
        }

        [Fact]
        public void Classic_leaves_out_a_destructable_with_more_variations_than_the_classic_files()
        {
            var model = built.Standard.Value("LTw0", "bfil", 0, null)!;

            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = Holding(model + "0", model + "1", model + "2") });

            Assert.DoesNotContain(StagedDestructables(staged), entry => entry.BaseId == "LTw0");
        }

        // The standard destructables a write left, from whichever of the kind's files it put them in.
        private static List<ObjectEntry> StagedDestructables(string staged)
        {
            return new[] { "war3map.w3b", "war3mapSkin.w3b" }
                .Where(name => File.Exists(Path.Combine(staged, name)))
                .SelectMany(name => ObjectFile.ReadLenient(Kind.Destructable, File.ReadAllBytes(Path.Combine(staged, name)), name).Original)
                .ToList();
        }

        // A map's own destructable, its fields from both files as one entry.
        private static ObjectEntry CustomDestructable(string staged, string id)
        {
            var found = new[] { "war3map.w3b", "war3mapSkin.w3b" }
                .Where(name => File.Exists(Path.Combine(staged, name)))
                .SelectMany(name => ObjectFile.ReadLenient(Kind.Destructable, File.ReadAllBytes(Path.Combine(staged, name)), name).Custom)
                .Where(entry => entry.Id == id)
                .ToList();
            return found.Aggregate((all, one) =>
            {
                foreach (var mod in one.Mods)
                {
                    all.Set(mod.Field, mod.Level, mod.Pointer, mod.Value);
                }

                return all;
            });
        }

        // One standard destructable's fields from both files, as one entry.
        private static ObjectEntry Destructable(string staged, string id)
        {
            return StagedDestructables(staged).Where(entry => entry.BaseId == id).Aggregate((all, one) =>
            {
                foreach (var mod in one.Mods)
                {
                    all.Set(mod.Field, mod.Level, mod.Pointer, mod.Value);
                }

                return all;
            });
        }

        private static string TextOf(ObjectEntry entry, string field)
        {
            return ((FieldValue.Text)entry.Find(field, 0)!.Value).Value;
        }

        [Fact]
        public void Classic_keeps_an_icon_and_a_doodad_model_the_class_sets_and_prefixes_the_ones_it_inherits()
        {
            var unit = Declared("Objects.Footman", "hfoo", true, new SortedDictionary<string, object?> { ["uico"] = "ReplaceableTextures\\CommandButtons\\BTNMine.blp" });
            var doodad = new DeclaredObject("Objects.Range", "doodad", "LOar", false, null, null, new SortedDictionary<string, object?>(), Array.Empty<string>());
            var ids = new Dictionary<string, string> { ["Objects.Footman"] = "hfoo", ["Objects.Range"] = "D000" };

            var staged = Write(new[] { unit, doodad }, new StockAssets(null), ids);

            Assert.Equal(@"ReplaceableTextures\CommandButtons\BTNMine.blp", TextOf(Read(staged, Kind.Unit, "war3mapSkin.w3u"), "hfoo", "uico"));
            var custom = Assert.Single(Read(staged, Kind.Doodad, "war3map.w3d").Custom, entry => entry.Id == "D000");
            Assert.Equal(@"war3.w3mod:Doodads\LordaeronSummer\Props\ArcheryRange\ArcheryRange", ((FieldValue.Text)custom.Find("dfil", 0)!.Value).Value);
        }

        [Fact]
        public void Classic_does_not_write_an_icon_the_classic_storage_lacks()
        {
            var lacking = built.Standard.ClassicValue("Hpal", "uico", null)!;
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = path => !string.Equals(path, lacking, StringComparison.OrdinalIgnoreCase) });

            var units = Read(staged, Kind.Unit, "war3mapSkin.w3u");
            Assert.Null(units.Original.Single(entry => entry.BaseId == "Hpal").Find("uico", 0));
            Assert.NotNull(units.Original.Single(entry => entry.BaseId == "Hpal").Find("umdl", 0));
        }

        [InstallFact]
        public void Classic_holds_what_the_games_classic_storage_has()
        {
            using var game = GameFiles.Open(GameInstall.Require(null));
            var holds = StockAssets.ClassicHolds(game);

            Assert.True(holds(@"units\human\Footman\Footman"));
            Assert.False(holds(built.Standard.ClassicValue("ctoi", "ifil", null)!));
        }

        [InstallFact]
        public void Classic_leaves_as_reforged_the_models_that_light_the_ground_or_hold_a_texture_nothing_fills()
        {
            using var game = GameFiles.Open(GameInstall.Require(null));
            var stock = new StockAssets(null) { Holds = StockAssets.ClassicHolds(game), Reads = StockAssets.ClassicReads(game), ReforgedHolds = StockAssets.ReforgedHoldsOf(game) };

            var counts = CountByKind(Write(Array.Empty<DeclaredObject>(), stock));

            // Seen 12-15: 16 doodads and 6 destructables hold a light (the torches, lantern posts, braziers and the like) and Reforged lights the
            // ground with it; 50 cave and cliff doodads have a replaceable id 11 texture no field fills. The doodad models written fall from 560
            // to 494, the destructable models (the trees' by the prefix, the carried canopies not counted) from 388 to 382.
            Assert.Equal("DRfc DTs0 DTs1 DTs2 DTs3 GPsh GRfc ITag ITtg LObz LOth LOtz XOcs YOf1 YOf2 YOlb YOlp YOr1 YOr2 YSll ZOfp ZZys", string.Join(" ", stock.LeftForLight.OrderBy(id => id, StringComparer.Ordinal)));
            Assert.Equal(
                "LCc0 LCc2 YCc1 YCc2 YCc3 YCc4 YCd1 YCd2 YCd3 YCd4 YCg1 YCg2 YCg3 YCg4 YCl1 YCl2 YCl3 YCl4 YCo1 YCo2 YCo3 YCo4 YCp1 YCp2 YCp3 YCp4 YCr1 YCr2 YCr3 YCr4 "
                + "YCs1 YCs2 YCs3 YCs4 YCt1 YCt2 YCt3 YCt4 YCu1 YCu2 YCu3 YCu4 YCx1 YCx2 YCx3 YCx4 YCx5 YCx6 YCx7 YCx8",
                string.Join(" ", stock.LeftForTexture.OrderBy(id => id, StringComparer.Ordinal)));
            Assert.Empty(stock.LeftUnreadable);
            Assert.Equal(494, counts["doodad models"]);
            Assert.Equal(382, counts["destructable models"]);
            Assert.Contains("left 72 standard objects as Reforged because of their Classic model: 22 with a light node, 50 doodads with a replaceable texture the game does not fill, 0 whose file cannot be read", log.ToString());
        }

        [InstallFact]
        public void Classic_makes_the_trees_classic_that_the_install_allows_and_counts_what_it_adds_to_the_map()
        {
            using var game = GameFiles.Open(GameInstall.Require(null));
            var stock = new StockAssets(null) { Holds = StockAssets.ClassicHolds(game), Reads = StockAssets.ClassicReads(game), ReforgedHolds = StockAssets.ReforgedHoldsOf(game) };
            var imported = new List<string>();

            var staged = Write(Array.Empty<DeclaredObject>(), stock, null, imported);

            var trees = stock.Trees(built.Standard);
            var files = imported.Select(path => new FileInfo(Path.Combine(staged, path))).ToList();
            var left = trees.Groups.Where(group => !group.Written).Select(group => string.Join(" ", group.Ids)).ToList();
            var report = $"kinds written: {trees.KindsWritten}; kinds left: {trees.KindsLeft}; files: {files.Count} ({imported.Count(path => path.EndsWith("Blight_Diffuse.dds", StringComparison.Ordinal))} blight twins); bytes: {files.Sum(file => file.Length)}; groups left: {string.Join(" | ", left)}";

            // 38 kinds use the tree texture ids 31 to 37 (the 37 whose Classic texture has no extension and the underground mushroom tree
            // DTsh, whose texture is a .blp): 22 texture names, 18 of them with a blight twin the Reforged tier holds (the 4 tree bridges
            // have none). 20 of the plain files and 16 of the twins are 87,536 bytes, 2 of each are 22,000 (the mushroom trees). The 4
            // canopy trees carry the Classic Ashenvale canopy model in the map: 3 variations of 6,658, 6,526 and 6,526 bytes and a copy
            // of the first under the bare name, 26,368 bytes in 4 files. 2,539,008 + 4 * 87,536 * 2 + 26,368 = 3,265,664 bytes in all.
            Assert.Equal(
                "kinds written: 38; kinds left: 0; files: 44 (18 blight twins); bytes: 3265664; groups left: ",
                report);
            Assert.Equal(38, trees.KindsWritten + trees.KindsLeft);

            // The kinds whose Definitive Edition values hold no texture id and file get the Classic ones with the model: the city gates only
            // (YT66 and YTcn have the same gap, but read one model in every mode).
            Assert.Equal("YTc1 YTc2 YTc4", string.Join(" ", StagedDestructables(staged).Where(entry => entry.Find("btxi", 0) != null).Select(entry => entry.BaseId).OrderBy(id => id, StringComparer.Ordinal)));
            Assert.All(files.Where(file => file.Extension == ".dds"), file => Assert.True(file.Length is 87536 or 22000, file.Name));
            Assert.Equal(26368, files.Where(file => file.Extension == ".mdx").Sum(file => file.Length));
            Assert.Contains("note: StockAssets.Classic made 38 standard tree kinds Classic and added 44 files (3,265,664 bytes: 22 textures, 18 blight twins, 4 model files) to the map\n", log.ToString());
        }

        [InstallFact]
        public void Classic_counts_the_paths_it_writes_and_the_ones_the_classic_storage_lacks_for_each_kind()
        {
            using var game = GameFiles.Open(GameInstall.Require(null));

            var everything = CountByKind(Write(Array.Empty<DeclaredObject>(), new StockAssets(null)));
            var held = CountByKind(Write(Array.Empty<DeclaredObject>(), new StockAssets(null) { Holds = StockAssets.ClassicHolds(game) }));

            // The standard destructables whose texture has no extension (trees, tree bridges, the underground mushroom tree) get no model
            // here: with no way to read the Classic texture files (no Reads) they stay as Reforged draws them, as does DTsh, the 38th tree kind,
            // whose texture is a .blp (354 written: 355 on 0.52.0 held DTsh). The test above has the install's textures read.
            var reforged = built.Standard.Ids("destructable").Count(id => built.Standard.ClassicValue(id, "btxf", null) is { Length: > 0 } texture && texture != "_" && Path.GetExtension(texture).Length == 0);
            var report = string.Join("; ", everything.Keys.OrderBy(key => key, StringComparer.Ordinal).Select(key => $"{key}: {held.GetValueOrDefault(key)} written, {everything[key] - held.GetValueOrDefault(key)} left out")) + $"; destructable textures: {held.GetValueOrDefault("destructable textures")} written; standard destructables left as Reforged: {reforged}";
            // Before icons and doodads: the models alone, 4,045 paths (ability 761, buff 277, destructable 342, item 319, unit 2,346). The
            // item models left out are the ones only the Definitive Edition's tier holds. Of the doodads left out, 203 have no Classic file
            // at all (Reforged only); the ones the game loads by a number after the name (Obelisk0) are written when the storage holds
            // a file for each of their variations, and 5 of the 138 that hold one have more variations than files.
            Assert.Equal(
                "ability icons: 1820 written, 13 left out; ability models: 761 written, 88 left out; "
                + "buff icons: 230 written, 1 left out; buff models: 277 written, 34 left out; "
                + "destructable models: 354 written, 25 left out; destructable textures: 0 written, 0 left out; doodad models: 560 written, 211 left out; "
                + "item icons: 649 written, 0 left out; item models: 319 written, 329 left out; "
                + "unit icons: 1066 written, 1 left out; unit models: 2346 written, 66 left out; "
                + "upgrade icons: 140 written, 0 left out; destructable textures: 0 written; standard destructables left as Reforged: 37",
                report);
        }

        // The paths with the storage prefix in the files a write left, for each kind and for icons and models apart (a list counts each path).
        private static Dictionary<string, int> CountByKind(string staged)
        {
            var textures = new HashSet<string> { "btxf" };
            var icons = new HashSet<string> { "uico", "ussi", "ucua", "aart", "auar", "arar", "fart", "iico", "gar1" };
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var kind in Moonwell.MapFiles.Kinds.All)
            {
                foreach (var name in new[] { Moonwell.MapFiles.Kinds.MainName(kind), Moonwell.MapFiles.Kinds.SkinName(kind) })
                {
                    var path = Path.Combine(staged, name);
                    if (!File.Exists(path))
                    {
                        continue;
                    }

                    foreach (var entry in ObjectFile.ReadLenient(kind, File.ReadAllBytes(path), name).Original)
                    {
                        foreach (var mod in entry.Mods.Where(mod => mod.Value is FieldValue.Text))
                        {
                            var number = ((FieldValue.Text)mod.Value).Value.Split(',').Count(part => part.Contains(".w3mod:", StringComparison.OrdinalIgnoreCase));
                            var key = Moonwell.MapFiles.Kinds.Key(kind) + (icons.Contains(mod.Field) ? " icons" : textures.Contains(mod.Field) ? " textures" : " models");
                            counts[key] = counts.GetValueOrDefault(key) + number;
                        }
                    }
                }
            }

            return counts;
        }

        [Fact]
        public void A_number_that_is_no_stock_assets_value_fails_the_build()
        {
            Assert.Null(StockAssets.Of(0, null, "Sample.Map"));
            Assert.Equal("melee_v0", StockAssets.Of(1, "melee_v0", "Sample.Map")!.Set);
            var failure = Assert.Throws<BuildException>(() => StockAssets.Of(2, null, "Sample.Map"));
            Assert.Equal("Sample.Map.StockAssets is 2, which this version of Moonwell does not know; use None or Classic", failure.Message);
        }

        // The paths a fake Classic storage holds for the models of these standard destructables: the bare path and one for each variation.
        private string[] HeldModels(params string[] ids)
        {
            return ids.SelectMany(id =>
            {
                var model = built.Standard.Value(id, "bfil", 0, null)!;
                return Enumerable.Range(0, int.Parse(built.Standard.Value(id, "bvar", 0, null)!)).Select(number => model + number).Append(model);
            }).ToArray();
        }

        // The bytes of a fake texture: a DDS header and the file's own path, so a test can tell which file a copy was made from.
        private static byte[] Dds(string path)
        {
            return Encoding.ASCII.GetBytes("DDS " + path);
        }

        // A fake Classic storage that reads exactly these texture files.
        private static Func<string, byte[]?> Reading(params string[] paths)
        {
            return path => paths.Contains(path, StringComparer.OrdinalIgnoreCase) ? Dds(path) : null;
        }

        private const string Summer = @"ReplaceableTextures\LordaeronTree\LordaeronSummerTree";

        [Fact]
        public void Classic_makes_a_texture_group_of_trees_classic_with_its_texture_and_blight_twin_in_the_map()
        {
            var ids = new[] { "LTlt", "VTlt", "YTct" };
            Assert.Equal(Summer, built.Standard.ClassicValue("LTlt", "btxf", null));
            var stock = new StockAssets(null) { Holds = Holding(HeldModels(ids)), Reads = Reading(Summer + ".dds", Summer + "Blight.dds"), ReforgedHolds = _ => true };
            var imported = new List<string>();

            var staged = Write(Array.Empty<DeclaredObject>(), stock, null, imported);

            foreach (var id in ids)
            {
                Assert.Equal("war3.w3mod:" + built.Standard.Value(id, "bfil", 0, null), TextOf(Destructable(staged, id), "bfil"));
            }

            Assert.Null(Destructable(staged, "LTlt").Find("btxi", 0));
            Assert.Null(Destructable(staged, "LTlt").Find("btxf", 0));
            Assert.Equal(Dds(Summer + ".dds"), File.ReadAllBytes(Path.Combine(staged, Summer + "_Diffuse.dds")));
            Assert.Equal(Dds(Summer + "Blight.dds"), File.ReadAllBytes(Path.Combine(staged, Summer + "Blight_Diffuse.dds")));
            // Silvermoon's tree (Yts1) has the Classic model of the Lordaeron tree and the same Classic texture, so it and its own
            // texture name (SilverMoonTree) come with them.
            Assert.Equal(new[] { Summer + "_Diffuse.dds", Summer + "Blight_Diffuse.dds", @"ReplaceableTextures\SilvermoonTree\SilverMoonTree_Diffuse.dds", @"ReplaceableTextures\SilvermoonTree\SilverMoonTreeBlight_Diffuse.dds" }, imported);
            Assert.Contains("note: StockAssets.Classic made 4 standard tree kinds Classic and added 4 files (", log.ToString());
        }

        [Fact]
        public void Classic_adds_no_blight_twin_when_the_reforged_tier_has_none()
        {
            var stock = new StockAssets(null) { Holds = Holding(HeldModels("LTlt", "VTlt", "YTct")), Reads = Reading(Summer + ".dds", Summer + "Blight.dds"), ReforgedHolds = _ => false };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            Assert.True(File.Exists(Path.Combine(staged, Summer + "_Diffuse.dds")));
            Assert.False(File.Exists(Path.Combine(staged, Summer + "Blight_Diffuse.dds")));
        }

        [Fact]
        public void Classic_writes_and_imports_nothing_for_a_texture_group_with_a_kind_it_cannot_write()
        {
            var stock = new StockAssets(null) { Holds = Holding(HeldModels("LTlt", "VTlt")), Reads = Reading(Summer + ".dds", Summer + "Blight.dds"), ReforgedHolds = _ => true };
            var imported = new List<string>();

            var staged = Write(Array.Empty<DeclaredObject>(), stock, null, imported);

            Assert.DoesNotContain(StagedDestructables(staged), entry => entry.BaseId is "LTlt" or "VTlt" or "YTct");
            Assert.False(File.Exists(Path.Combine(staged, Summer + "_Diffuse.dds")));
            Assert.False(File.Exists(Path.Combine(staged, Summer + "Blight_Diffuse.dds")));
            Assert.DoesNotContain(imported, path => path.StartsWith(Summer, StringComparison.Ordinal));
            Assert.Contains("LTlt VTlt YTct (the game's Classic storage lacks the Classic model)", log.ToString());
        }

        private const string Canopy = @"Doodads\Ashenvale\Plants\AshenCanopyTree\AshenCanopyTree";
        private const string Barrens = @"ReplaceableTextures\BarrensTree\BarrensTree";
        private const string Northrend = @"ReplaceableTextures\NorthrendTree\NorthTree";

        [Fact]
        public void Classic_carries_the_classic_model_of_a_canopy_tree_in_the_map_and_writes_its_wall_tree_with_it()
        {
            Assert.Equal("0", built.Standard.Value("BTtc", "bvar", 0, null));
            Assert.Equal("3", built.Standard.ClassicValue("BTtc", "bvar", null));
            var stock = new StockAssets(null)
            {
                Holds = Holding(HeldModels("BTtw", "NTtw")),
                Reads = Reading(Barrens + ".dds", Northrend + ".dds", Canopy + "0.mdx", Canopy + "1.mdx", Canopy + "2.mdx"),
                ReforgedHolds = _ => false,
            };
            var imported = new List<string>();

            var staged = Write(Array.Empty<DeclaredObject>(), stock, null, imported);

            foreach (var id in new[] { "BTtc", "NTtc" })
            {
                Assert.Equal(@"moonwell\classic\AshenCanopyTree", TextOf(Destructable(staged, id), "bfil"));
                Assert.Equal(3, ((FieldValue.Int)Destructable(staged, id).Find("bvar", 0)!.Value).Value);
            }

            Assert.Equal("war3.w3mod:" + built.Standard.Value("BTtw", "bfil", 0, null), TextOf(Destructable(staged, "BTtw"), "bfil"));
            for (var number = 0; number < 3; number++)
            {
                Assert.Equal(Dds(Canopy + number + ".mdx"), File.ReadAllBytes(Path.Combine(staged, @"moonwell\classic\AshenCanopyTree" + number + ".mdx")));
            }

            Assert.Equal(Dds(Canopy + "0.mdx"), File.ReadAllBytes(Path.Combine(staged, @"moonwell\classic\AshenCanopyTree.mdx")));
            Assert.Equal(Dds(Barrens + ".dds"), File.ReadAllBytes(Path.Combine(staged, Barrens + "_Diffuse.dds")));
            Assert.Equal(4, imported.Count(path => path.StartsWith(@"moonwell\classic\", StringComparison.Ordinal)));
            Assert.DoesNotContain("kept the map's own", log.ToString());
        }

        [Fact]
        public void Classic_keeps_the_storage_prefix_for_a_canopy_tree_with_no_other_number_of_variations()
        {
            Assert.Equal("3", built.Standard.Value("ATtc", "bvar", 0, null));
            var texture = @"ReplaceableTextures\AshenvaleTree\AshenCanopyTree";
            var stock = new StockAssets(null) { Holds = Holding(HeldModels("ATtc")), Reads = Reading(texture + ".dds"), ReforgedHolds = _ => false };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            Assert.Equal("war3.w3mod:" + Canopy, TextOf(Destructable(staged, "ATtc"), "bfil"));
            Assert.Null(Destructable(staged, "ATtc").Find("bvar", 0));
            Assert.False(Directory.Exists(Path.Combine(staged, "moonwell")));
        }

        [Fact]
        public void Classic_leaves_a_texture_group_whole_when_the_storage_lacks_a_canopy_trees_model_file()
        {
            var stock = new StockAssets(null) { Holds = Holding(HeldModels("BTtw")), Reads = Reading(Barrens + ".dds", Canopy + "0.mdx", Canopy + "1.mdx"), ReforgedHolds = _ => false };
            var imported = new List<string>();

            var staged = Write(Array.Empty<DeclaredObject>(), stock, null, imported);

            Assert.DoesNotContain(StagedDestructables(staged), entry => entry.BaseId is "BTtw" or "BTtc");
            Assert.False(File.Exists(Path.Combine(staged, Barrens + "_Diffuse.dds")));
            Assert.DoesNotContain(imported, path => path.StartsWith("moonwell", StringComparison.Ordinal));
            Assert.Contains("BTtc BTtw (the game's Classic storage lacks the Classic model)", log.ToString());
        }

        [Fact]
        public void Classic_gives_a_class_based_on_a_canopy_tree_the_model_carried_in_the_map()
        {
            var stock = new StockAssets(null) { Holds = Holding(HeldModels("BTtw")), Reads = Reading(Barrens + ".dds", Canopy + "0.mdx", Canopy + "1.mdx", Canopy + "2.mdx"), ReforgedHolds = _ => false };
            var tree = new DeclaredObject("Objects.Canopy", "destructable", "BTtc", false, null, null, new SortedDictionary<string, object?>(), Array.Empty<string>());

            var staged = Write(new[] { tree }, stock, new Dictionary<string, string> { ["Objects.Canopy"] = "B000" });

            Assert.Equal(@"moonwell\classic\AshenCanopyTree", TextOf(CustomDestructable(staged, "B000"), "bfil"));
            Assert.Equal(3, ((FieldValue.Int)CustomDestructable(staged, "B000").Find("bvar", 0)!.Value).Value);
        }

        [Fact]
        public void Classic_keeps_the_variation_count_a_class_based_on_a_canopy_tree_sets_itself()
        {
            var stock = new StockAssets(null) { Holds = Holding(HeldModels("BTtw")), Reads = Reading(Barrens + ".dds", Canopy + "0.mdx", Canopy + "1.mdx", Canopy + "2.mdx"), ReforgedHolds = _ => false };
            var tree = new DeclaredObject("Objects.Canopy", "destructable", "BTtc", false, null, null, new SortedDictionary<string, object?> { ["bvar"] = 2 }, Array.Empty<string>());

            var staged = Write(new[] { tree }, stock, new Dictionary<string, string> { ["Objects.Canopy"] = "B000" });

            Assert.Equal(2, ((FieldValue.Int)CustomDestructable(staged, "B000").Find("bvar", 0)!.Value).Value);
        }

        [Fact]
        public void Classic_copies_the_classic_texture_under_the_reforged_name_when_the_two_names_differ()
        {
            var bridge = @"ReplaceableTextures\Treebridge\LS_BridgesRamps_TreeBridge";
            Assert.Equal(bridge + ".blp", built.Standard.Value("LTt0", "btxf", 0, null));
            var stock = new StockAssets(null)
            {
                Holds = Holding(HeldModels("LTlt", "VTlt", "YTct", "LTt0", "LTt1")),
                Reads = Reading(Summer + ".dds", Summer + "Blight.dds"),
                ReforgedHolds = path => !path.Contains("Treebridge", StringComparison.OrdinalIgnoreCase),
            };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            Assert.Equal("war3.w3mod:" + built.Standard.Value("LTt0", "bfil", 0, null), TextOf(Destructable(staged, "LTt0"), "bfil"));
            Assert.Equal(Dds(Summer + ".dds"), File.ReadAllBytes(Path.Combine(staged, bridge + "_Diffuse.dds")));
            Assert.False(File.Exists(Path.Combine(staged, bridge + "Blight_Diffuse.dds")));
            Assert.True(File.Exists(Path.Combine(staged, Summer + "Blight_Diffuse.dds")));
        }

        [Fact]
        public void Classic_keeps_a_texture_the_map_or_its_assets_have_of_the_same_name()
        {
            var stock = new StockAssets(null) { Holds = Holding(HeldModels("LTlt", "VTlt", "YTct")), Reads = Reading(Summer + ".dds", Summer + "Blight.dds"), ReforgedHolds = _ => true };
            var imported = new List<string>();
            var own = Encoding.ASCII.GetBytes("DDS the map's own");
            var staged = Path.Combine(folder, "staged-own");
            Directory.CreateDirectory(Path.Combine(staged, "ReplaceableTextures", "LordaeronTree"));
            File.WriteAllBytes(Path.Combine(staged, Summer + "_Diffuse.dds"), own);
            Directory.CreateDirectory(Path.Combine(folder, "assets", "ReplaceableTextures", "LordaeronTree"));
            File.WriteAllBytes(Path.Combine(folder, "assets", Summer + "Blight_Diffuse.dds"), own);

            ObjectFiles.Write(MapProject.Find(folder), Array.Empty<DeclaredObject>(), new Dictionary<string, string>(), new Dictionary<string, string>(), built.Standard, staged, log, null, stock, imported);

            Assert.Equal(own, File.ReadAllBytes(Path.Combine(staged, Summer + "_Diffuse.dds")));
            Assert.False(File.Exists(Path.Combine(staged, Summer + "Blight_Diffuse.dds")));
            Assert.DoesNotContain(imported, path => path.StartsWith(Summer, StringComparison.Ordinal));
            Assert.Contains(@"kept the map's own " + Summer + "_Diffuse.dds, " + Summer + "Blight_Diffuse.dds", log.ToString());
        }

        [Fact]
        public void Classic_writes_the_underground_mushroom_tree_with_its_own_texture_name()
        {
            var texture = @"ReplaceableTextures\Mushroom\MushroomTree";
            Assert.Equal(texture + ".blp", built.Standard.Value("DTsh", "btxf", 0, null));
            var stock = new StockAssets(null) { Holds = Holding(HeldModels("DTsh")), Reads = Reading(texture + ".dds"), ReforgedHolds = _ => false };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            Assert.Equal("war3.w3mod:" + built.Standard.Value("DTsh", "bfil", 0, null), TextOf(Destructable(staged, "DTsh"), "bfil"));
            Assert.Equal(Dds(texture + ".dds"), File.ReadAllBytes(Path.Combine(staged, texture + "_Diffuse.dds")));
        }

        [Fact]
        public void Classic_off_adds_no_texture_to_the_map()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), null);

            Assert.False(Directory.Exists(Path.Combine(staged, "ReplaceableTextures")));
            Assert.DoesNotContain(StagedDestructables(staged), entry => entry.Find("btxi", 0) != null);
            Assert.DoesNotContain("tree kinds", log.ToString());
        }

        [Fact]
        public void The_path_check_reads_a_path_inside_a_storage_as_the_path_in_it()
        {
            var paths = AssetChecks.PathsIn(@"war3.w3mod:Abilities\A.mdl, war3.w3mod:_de.w3mod:Abilities\B.mdl,Abilities\C.mdx,war3.w3mod:Units\NoExtension");

            Assert.Equal(new[] { @"Abilities\A.mdl", @"Abilities\B.mdl", @"Abilities\C.mdx" }, paths);
        }

        // The look fields (scale, animation speeds, tints and the like): the Classic reading is written beside the Classic model.

        private static float NumberOf(ObjectFile file, string id, string field)
        {
            var entry = file.Original.Concat(file.Custom).First(one => (one.Id.Length > 0 ? one.Id : one.BaseId) == id);
            return entry.Find(field, 0)?.Value switch
            {
                FieldValue.Real real => real.Value,
                FieldValue.Unreal unreal => unreal.Value,
                FieldValue.Int whole => whole.Value,
                _ => float.NaN,
            };
        }

        private static bool Has(ObjectFile file, string id, string field)
        {
            var entry = file.Original.Concat(file.Custom).FirstOrDefault(one => (one.Id.Length > 0 ? one.Id : one.BaseId) == id);
            return entry?.Find(field, 0) != null;
        }

        [Fact]
        public void Classic_writes_the_classic_scale_and_animation_speeds_of_a_unit_beside_its_model()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            // A footman is 0.8 in Reforged and 1.0 in Classic, and its walk and run animations are 210 in Classic, where they are 270 in Reforged.
            var skin = Read(staged, Kind.Unit, "war3mapSkin.w3u");
            var main = Read(staged, Kind.Unit, "war3map.w3u");
            Assert.Equal("0.8", built.Standard.Value("hfoo", "usca", 0, null));
            Assert.Equal(1.0f, NumberOf(skin, "hfoo", "usca"));
            Assert.Equal(210f, NumberOf(main, "hfoo", "uwal"));
            Assert.Equal(210f, NumberOf(main, "hfoo", "urun"));
            Assert.Equal(1.4f, NumberOf(skin, "Ecen", "usca"));
            Assert.Equal(66f, NumberOf(skin, "Hamg", "ulpz"));
            Assert.Equal(200f, NumberOf(skin, "Ecen", "uclg"));
        }

        [Fact]
        public void Classic_writes_a_look_value_only_where_classic_reads_another_value_than_reforged()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            var written = 0;
            var files = new[] { Read(staged, Kind.Unit, "war3mapSkin.w3u"), Read(staged, Kind.Unit, "war3map.w3u") };
            foreach (var id in built.Standard.Ids("unit"))
            {
                foreach (var look in ClassicLooks.Of("unit"))
                {
                    var held = files.Any(file => Has(file, id, look));
                    var classic = built.Standard.ClassicLook(id, look, null);
                    Assert.True((classic != null) == held, $"{id} {look}: written {held}, Classic reads {classic}");
                    written += held ? 1 : 0;
                }
            }

            // Footman: scale, walk and run; its selection scale reads 1 in both and is not written.
            Assert.False(Has(Read(staged, Kind.Unit, "war3mapSkin.w3u"), "hfoo", "ussc"));
            Assert.True(written > 1500);
        }

        [Fact]
        public void Classic_keeps_a_look_value_the_class_sets_and_writes_the_others_of_the_classic_model()
        {
            var replaced = Declared("Objects.Footman", "hfoo", true, new SortedDictionary<string, object?> { ["usca"] = 1.5f });

            var staged = Write(new[] { replaced }, new StockAssets(null), new Dictionary<string, string> { ["Objects.Footman"] = "hfoo" });

            Assert.Equal(1.5f, NumberOf(Read(staged, Kind.Unit, "war3mapSkin.w3u"), "hfoo", "usca"));
            Assert.Equal(210f, NumberOf(Read(staged, Kind.Unit, "war3map.w3u"), "hfoo", "uwal"));
        }

        [Fact]
        public void Classic_leaves_the_reforged_look_of_a_unit_whose_model_the_class_sets()
        {
            var replaced = Declared("Objects.Footman", "hfoo", true, new SortedDictionary<string, object?> { ["umdl"] = "Units\\Mine\\Mine.mdx" });
            var created = Declared("Objects.Knight", "hkni", false, new SortedDictionary<string, object?> { ["umdl"] = "Units\\Mine\\Knight.mdx" });
            var ids = new Dictionary<string, string> { ["Objects.Footman"] = "hfoo", ["Objects.Knight"] = "h000" };

            var staged = Write(new[] { replaced, created }, new StockAssets(null), ids);

            foreach (var table in new[] { "war3mapSkin.w3u", "war3map.w3u" })
            {
                var file = Read(staged, Kind.Unit, table);
                Assert.False(Has(file, "hfoo", "usca"));
                Assert.False(Has(file, "hfoo", "uwal"));
                Assert.DoesNotContain(file.Custom, entry => entry.Id == "h000" && (entry.Find("usca", 0) != null || entry.Find("uwal", 0) != null));
            }
        }

        [Fact]
        public void Classic_leaves_the_reforged_look_of_a_unit_whose_classic_model_is_not_written()
        {
            var lacking = built.Standard.ClassicValue("hfoo", "umdl", null)!;
            var stock = new StockAssets(null) { Holds = path => !string.Equals(path, lacking, StringComparison.OrdinalIgnoreCase) };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            Assert.False(Has(Read(staged, Kind.Unit, "war3mapSkin.w3u"), "hfoo", "usca"));
            Assert.False(Has(Read(staged, Kind.Unit, "war3map.w3u"), "hfoo", "uwal"));
            Assert.True(Has(Read(staged, Kind.Unit, "war3mapSkin.w3u"), "hkni", "usca"));
        }

        [Fact]
        public void Classic_gives_the_classic_look_to_a_class_based_on_a_stock_unit()
        {
            var created = Declared("Objects.Knight", "hkni", false, new SortedDictionary<string, object?> { ["uspa"] = "Mine\\Spawn.mdl" });

            var staged = Write(new[] { created }, new StockAssets(null), new Dictionary<string, string> { ["Objects.Knight"] = "h000" });

            Assert.Equal(1.0f, NumberOf(Read(staged, Kind.Unit, "war3mapSkin.w3u"), "h000", "usca"));
            Assert.Equal(380f, NumberOf(Read(staged, Kind.Unit, "war3map.w3u"), "h000", "uwal"));
        }

        [Fact]
        public void Classic_writes_the_classic_look_of_a_doodad_a_destructable_and_an_item()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            // A bush: scale 0.8 in Reforged, 1.0 in Classic. A support beam's scale limits, a dragon egg's red and green.
            Assert.Equal(1.0f, NumberOf(Read(staged, Kind.Doodad, "war3map.w3d"), "APbs", "ddes"));
            Assert.Equal(1.0f, NumberOf(Read(staged, Kind.Destructable, "war3mapSkin.w3b"), "BTsc", "bmas"));
            Assert.Equal(1.0f, NumberOf(Read(staged, Kind.Destructable, "war3mapSkin.w3b"), "BTsc", "bmis"));
            Assert.Equal(100f, NumberOf(Read(staged, Kind.Item, "war3mapSkin.w3t"), "dphe", "iclr"));
            Assert.Equal(100f, NumberOf(Read(staged, Kind.Item, "war3mapSkin.w3t"), "dphe", "iclg"));
        }

        [Fact]
        public void Classic_leaves_the_reforged_look_of_a_doodad_whose_classic_model_stays_as_reforged()
        {
            var ids = built.Standard.Ids("doodad").Where(one => built.Standard.ClassicLook(one, "ddes", null) != null).OrderBy(one => one, StringComparer.Ordinal).Take(2).ToList();
            var lit = built.Standard.ClassicValue(ids[0], "dfil", null)!;
            var plain = built.Standard.ClassicValue(ids[1], "dfil", null)!;
            var stock = new StockAssets(null) { Holds = Holding(lit, plain), Reads = Files(new Dictionary<string, byte[]> { [lit] = Mdx(Light(), Textures(1)), [plain] = Mdx(Textures(1)) }) };

            var staged = Write(Array.Empty<DeclaredObject>(), stock);

            var doodads = Read(staged, Kind.Doodad, "war3map.w3d");
            Assert.False(Has(doodads, ids[0], "ddes"));
            Assert.True(Has(doodads, ids[1], "ddes"));
        }

        [Fact]
        public void Classic_leaves_the_variation_count_and_the_lightweight_flag_as_they_were()
        {
            var staged = Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            // Seen 12-15: these five hold only the bare Classic file and draw at every variation with Reforged's count, which stays.
            var doodads = Read(staged, Kind.Doodad, "war3map.w3d");
            foreach (var id in new[] { "LOth", "NOal", "NOfl", "YPtp", "WD00" })
            {
                Assert.False(Has(doodads, id, "dvar"), id);
            }

            Assert.DoesNotContain(doodads.Original, entry => entry.Find("dvar", 0) != null);
            Assert.DoesNotContain(Read(staged, Kind.Destructable, "war3mapSkin.w3b").Original, entry => entry.Find("blit", 0) != null);
        }

        [Fact]
        public void Classic_counts_the_look_values_in_the_note_and_none_for_a_map_with_no_classic_look()
        {
            Write(Array.Empty<DeclaredObject>(), new StockAssets(null));

            Assert.Matches(@"model and icon paths with the war3\.w3mod: prefix and \d+ look values", log.ToString());
            Assert.Equal("note: StockAssets.Classic wrote 5 model and icon paths with the war3.w3mod: prefix", StockAssets.Note(5));
        }

        [Fact]
        public void The_default_scale_the_map_reads_is_the_classic_one_where_the_build_writes_the_classic_model()
        {
            var none = new Dictionary<string, object?>();
            var ids = new Dictionary<string, string>();
            var scale = new UsedField("usca", "usca", "value");

            Assert.Equal("0.8", new FieldValues("hfoo", "unit", "hfoo", none, ids, built.Standard, null).Literal(scale));
            var stock = new StockAssets(null);
            Assert.Equal("1.0", new FieldValues("hfoo", "unit", "hfoo", none, ids, built.Standard, null, stock).Literal(scale));
            Assert.Equal("1.4", new FieldValues("Ecen", "hero", "Ecen", none, ids, built.Standard, null, stock).Literal(scale));

            // A class that sets its own scale keeps it, and one that sets its own model keeps the Reforged values.
            Assert.Equal("2.0", new FieldValues("A", "unit", "hfoo", new Dictionary<string, object?> { ["usca"] = 2.0f }, ids, built.Standard, null, stock).Literal(scale));
            Assert.Equal("0.8", new FieldValues("A", "unit", "hfoo", new Dictionary<string, object?> { ["umdl"] = "Mine.mdx" }, ids, built.Standard, null, stock).Literal(scale));

            // Where the Classic model is not written (the storage lacks it) the value stays as Reforged.
            var lacking = built.Standard.ClassicValue("hfoo", "umdl", null)!;
            var without = new StockAssets(null) { Holds = path => !string.Equals(path, lacking, StringComparison.OrdinalIgnoreCase) };
            Assert.Equal("0.8", new FieldValues("hfoo", "unit", "hfoo", none, ids, built.Standard, null, without).Literal(scale));
        }

        private string Write(IReadOnlyList<DeclaredObject> objects, StockAssets? stock, Dictionary<string, string>? ids = null, List<string>? imported = null)
        {
            var project = MapProject.Find(folder);
            var staged = Path.Combine(folder, "staged-" + Guid.NewGuid().ToString("N"));
            ObjectFiles.Write(project, objects, ids ?? new Dictionary<string, string>(), new Dictionary<string, string>(), built.Standard, staged, log, null, stock, imported);
            return staged;
        }

        private static DeclaredObject Declared(string name, string root, bool replaces, SortedDictionary<string, object?> changed)
        {
            return new DeclaredObject(name, "unit", root, replaces, null, null, changed, Array.Empty<string>());
        }

        private static ObjectFile Read(string staged, Kind kind, string name)
        {
            return ObjectFile.ReadLenient(kind, File.ReadAllBytes(Path.Combine(staged, name)), name);
        }

        private static string TextOf(ObjectFile file, string id, string field)
        {
            var entry = file.Original.Concat(file.Custom).First(one => (one.Id.Length > 0 ? one.Id : one.BaseId) == id);
            return ((FieldValue.Text)entry.Find(field, 0)!.Value).Value;
        }
    }
}
