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
            Assert.Contains("model paths with the war3.w3mod: prefix", log.ToString());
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

        [InstallFact]
        public void Classic_holds_what_the_games_classic_storage_has()
        {
            using var game = GameFiles.Open(GameInstall.Require(null));
            var holds = StockAssets.ClassicHolds(game);

            Assert.True(holds(@"units\human\Footman\Footman"));
            Assert.False(holds(built.Standard.ClassicValue("ctoi", "ifil", null)!));
        }

        [Fact]
        public void A_number_that_is_no_stock_assets_value_fails_the_build()
        {
            Assert.Null(StockAssets.Of(0, null, "Sample.Map"));
            Assert.Equal("melee_v0", StockAssets.Of(1, "melee_v0", "Sample.Map")!.Set);
            var failure = Assert.Throws<BuildException>(() => StockAssets.Of(2, null, "Sample.Map"));
            Assert.Equal("Sample.Map.StockAssets is 2, which this version of Moonwell does not know; use None or Classic", failure.Message);
        }

        [Fact]
        public void The_path_check_reads_a_path_inside_a_storage_as_the_path_in_it()
        {
            var paths = AssetChecks.PathsIn(@"war3.w3mod:Abilities\A.mdl, war3.w3mod:_de.w3mod:Abilities\B.mdl,Abilities\C.mdx,war3.w3mod:Units\NoExtension");

            Assert.Equal(new[] { @"Abilities\A.mdl", @"Abilities\B.mdl", @"Abilities\C.mdx" }, paths);
        }

        private string Write(IReadOnlyList<DeclaredObject> objects, StockAssets? stock, Dictionary<string, string>? ids = null)
        {
            var project = MapProject.Find(folder);
            var staged = Path.Combine(folder, "staged-" + Guid.NewGuid().ToString("N"));
            ObjectFiles.Write(project, objects, ids ?? new Dictionary<string, string>(), new Dictionary<string, string>(), built.Standard, staged, log, null, stock);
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
