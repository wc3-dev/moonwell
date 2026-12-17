using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Text.RegularExpressions;
using War3Net.Build.Extensions;
using War3Net.Build.Object;
using War3Net.Build.Script;
using Xunit;

namespace Moonwell.Build.Tests
{
    [Collection("Builds 4")]
    [Trait("Loads", "BuiltMap")]
    public sealed class ObjectLuaTests : IClassFixture<ObjectLuaTests.CompiledObjects>
    {
        private readonly CompiledObjects compiled;

        private readonly ITestOutputHelper output;

        public ObjectLuaTests(CompiledObjects compiled, ITestOutputHelper output)
        {
            this.compiled = compiled;
            this.output = output;
        }

        [Fact]
        public void declared_value_reads_in_lua()
        {
            var paladin = int.Parse(compiled.Standard.Value("Hpal", "ugol", 0, null)!, CultureInfo.InvariantCulture);

            var run = compiled.Run();

            Assert.Empty(run.Errors);
            // Damage is a float, so Lua prints it with its point (C18); so is a unit's MaxLife, Arthas's doubled total.
            Assert.Contains($"objects: {2 * paladin} 200 1300", run.Lines);
        }

        [Fact]
        public void declared_shared_value_reads_in_lua()
        {
            using var game = compiled.Start();

            // The Paladin's total life is 100 + 22 * 25, which Arthas doubles; his mana starts full at 0 + 17 * 15. The values are
            // the totals the build wrote, read through the kind base's hooks with no handle.
            Assert.Equal("1300 255 1300 Arthas", Query(game, "return Objects.Report.Shared()"));
            Assert.Equal("1300 Arthas", Query(game, "local a = MoonwellDefault(Objects.Arthas); return tostring(a:getMaxLife()) .. ' ' .. a:getName()"));
            Assert.Equal("1300 Dark Arthas", Query(game, "local a = MoonwellDefault(Objects.DarkArthas); return tostring(a:getMaxLife()) .. ' ' .. a:getName()"));
            Assert.Equal("600", Query(game, "return tostring(MoonwellDefault(Objects.StrongFootman):getMaxLife())"));
            Assert.Contains("[\"uhpm\"] = 1300", Regex.Match(CompiledObjects.ValuesOf(compiled.Script), "\\[\"Objects\\.Arthas\"\\] = \\{[^\\n]*").Value);
        }

        [Fact]
        public void an_abilitys_declared_value_reads_on_the_object_a_unit_has_of_it()
        {
            using var game = compiled.Start();

            Assert.Equal("200", Query(game, "return Objects.Report.BoltDamage(Objects.Arthas())"));
        }

        [Fact]
        public void the_default_object_is_the_same_object_from_a_unit_and_from_its_class()
        {
            using var game = compiled.Start();

            Assert.True(Truth(game, "return Objects.Report.SameDefault()"));
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Arthas) == MoonwellDefault(getmetatable(Objects.Arthas()))"));
        }

        [Fact]
        public void shared_members_in_a_constructor_call_no_native_in_lua()
        {
            using var game = compiled.Start();

            // Every native called from here is recorded: one called with no handle would show.
            game.ClearCalls();
            game.Run("for _, id in ipairs({ 'H001', 'H002', 'hfoo' }) do Moonwell.ObjectTypes.UnitMaker(Moonwell.ObjectTypes.FourCC(id))() end");

            Assert.Empty(game.Calls);
        }

        [Fact]
        public void type_values_are_written_when_the_map_reads_default()
        {
            // Report reads Default, MaxLife, Mana and Name: every unit and hero type has those fields, a hero its totals, and a map's class its own values.
            var values = compiled.Script.Substring(compiled.Script.LastIndexOf("MoonwellTypeValues = {", StringComparison.Ordinal));

            Assert.Contains($"[{ObjectLua.FourCC("H001")}] = {{ [\"uhpm\"] = 1300, [\"umpi\"] = 255, [\"unam\"] = \"Arthas\" }}", values);
            Assert.Contains($"[{ObjectLua.FourCC("hfoo")}] = {{ [\"uhpm\"] = 600, [\"umpi\"] = 0, [\"unam\"] = \"Footman\" }}", values);
            Assert.Contains($"[{ObjectLua.FourCC("Hamg")}] = {{ [\"uhpm\"] = 450, [\"umpi\"] = 285, [\"unam\"] = \"Archmage\" }}", values);
            // Flask reads its default's charges, the one item field read: every item type has it, the map's Flask its own.
            Assert.Contains($"[{ObjectLua.FourCC("ratf")}] = {{ [\"iuse\"] = 0 }}", values);
            Assert.Contains($"[{ObjectLua.FourCC("I002")}] = {{ [\"iuse\"] = 3 }}", values);
            Assert.DoesNotContain("umpm", values);
        }

        [Fact]
        public void a_plain_footmans_default_reads_its_standard_value()
        {
            using var game = compiled.Start();

            // The Objects map's StrongFootman replaces the footman; the knight and the archmage have no class of the map's. A unit
            // the game made has its type id and a plain class; its default object has neither handle nor class of the map's.
            // The game gives a unit's type (decision 274), so each unit here has a handle the game answers for.
            game.Give("GetUnitTypeId", "function(handle) return Moonwell.ObjectTypes.FourCC(handle.type) end");
            Assert.Equal("885 Knight", Query(game, "local u = Moonwell.Unit(); u.Handle = { type = 'hkni' }; return Objects.Report.DefaultOf(u)"));
            Assert.Equal("450 Archmage", Query(game, "local h = Moonwell.Hero(); h.Handle = { type = 'Hamg' }; return Objects.Report.DefaultOf(h)"));
            Assert.Equal("600 Footman", Query(game, "local u = Moonwell.Unit(); u.Handle = { type = 'hfoo' }; return Objects.Report.DefaultOf(u)"));
        }

        [Fact]
        public void a_heros_default_level_is_one_whatever_ulev_a_class_sets()
        {
            using var game = compiled.Start();

            // A hero's Fields has no Level and HeroDefault.Level reads 1: the declared ulev (the level the game uses for kill experience)
            // is set by id (Default.Set("ulev", 3)) and read only by id. The game's first read of it gave 3 (a probe, 12-13).
            Assert.Equal("1", Query(game, "return tostring(MoonwellDefault(Objects.Arthas):getLevel())"));
            game.Run("MoonwellObjectValues['Objects.Arthas']['ulev'] = 3");
            Assert.Equal("1", Query(game, "return tostring(MoonwellDefault(Objects.Arthas):getLevel())"));
            Assert.Equal("1", Query(game, "return tostring(MoonwellDefault(Objects.DarkArthas):getLevel())"));
            Assert.Equal("1", Query(game, "return tostring(MoonwellDefault(Moonwell.Objects.Human.Units.Paladin):getLevel())"));
            Assert.Equal("3", Query(game, "return tostring(MoonwellObjectValues['Objects.Arthas']['ulev'])"));
            // A unit's keeps its level: the footman's, and a declared class's.
            Assert.Equal("2", Query(game, "return tostring(MoonwellDefault(Moonwell.Objects.Human.Units.Footman):getLevel())"));
            Assert.Equal("2", Query(game, "return tostring(MoonwellDefault(Objects.StrongFootman):getLevel())"));
        }

        [Fact]
        public void a_constructor_runs_for_the_class_and_each_unit_and_no_read_of_a_default_runs_it()
        {
            using var game = compiled.Start();

            // The registry runs a registered class's constructor once at the start. Veteran has a counter its constructor adds to.
            var started = int.Parse(Query(game, "return tostring(Objects.Veteran.Made)"), CultureInfo.InvariantCulture);
            Assert.True(started >= 1, "registering Veteran runs its constructor");

            // The default of a class of Moonwell.Objects reads the values the build wrote: no constructor runs, as the kind base's
            // Default and StandardUnit.DefaultOf<T>() are compiled in the game.
            Assert.Equal("250", Query(game, "return tostring(MoonwellDefault(Objects.Veteran):getGoldCost())"));
            Assert.Equal("250", Query(game, "return tostring(MoonwellDefault(Objects.Veteran):getGoldCost())"));
            Assert.Equal(started.ToString(CultureInfo.InvariantCulture), Query(game, "return tostring(Objects.Veteran.Made)"));

            // The core's read (Unit.DefaultOf<T>(), Default and TypeDefault of a plain Unit) is made from the object the registration
            // made, so no read runs the constructor, the first or a later one.
            Query(game, "return tostring(Moonwell.ObjectTypes.DefaultOf(Objects.Veteran):getMaxLife())");
            Assert.Equal(started.ToString(CultureInfo.InvariantCulture), Query(game, "return tostring(Objects.Veteran.Made)"));
            Query(game, "return tostring(Moonwell.ObjectTypes.DefaultOf(Objects.Veteran):getMaxLife())");
            Assert.Equal(started.ToString(CultureInfo.InvariantCulture), Query(game, "return tostring(Objects.Veteran.Made)"));
        }

        [Fact]
        public void a_default_of_a_standard_or_declared_class_has_the_types_id()
        {
            using var game = compiled.Start();

            // The class's id as the registry gave it (ObjectTypes.Id): a standard class's is its game id, which the Lua side gave as 0.
            Assert.Equal("hfoo", Query(game, "local id = MoonwellDefault(Moonwell.Objects.Human.Units.Footman):getTypeId(); return string.char(id >> 24, (id >> 16) & 255, (id >> 8) & 255, id & 255)"));
            Assert.Equal("Hpal", Query(game, "local id = MoonwellDefault(Moonwell.Objects.Human.Units.Paladin):getTypeId(); return string.char(id >> 24, (id >> 16) & 255, (id >> 8) & 255, id & 255)"));
            Assert.Equal("H001", Query(game, "local id = MoonwellDefault(Objects.Arthas):getTypeId(); return string.char(id >> 24, (id >> 16) & 255, (id >> 8) & 255, id & 255)"));
            Assert.Equal("I002", Query(game, "local id = MoonwellDefault(Objects.Flask):getTypeId(); return string.char(id >> 24, (id >> 16) & 255, (id >> 8) & 255, id & 255)"));
            Assert.Equal("phea", Query(game, "local id = MoonwellDefault(Moonwell.Objects.Items.PotionOfHealing):getTypeId(); return string.char(id >> 24, (id >> 16) & 255, (id >> 8) & 255, id & 255)"));
        }

        [Fact]
        public void type_values_read_the_types_the_map_makes_or_changes_in_world_editor()
        {
            // World Editor changed the knight and made a recruit (a footman with a name only) and a hero on the paladin; it also
            // has H001 and hfoo, which the map's Arthas and StrongFootman declare. The skin file holds the names.
            using var folders = new TestFolders(output);
            var map = folders.TemporaryFolderOutsideRepository();
            var main = new UnitObjectData(ObjectDataFormatVersion.v3);
            main.BaseUnits.Add(WorldEditorObject("hkni", string.Empty, Mod("uhpm", 500)));
            main.BaseUnits.Add(WorldEditorObject("hfoo", string.Empty, Mod("uhpm", 1)));
            main.NewUnits.Add(WorldEditorObject("hfoo", "h00R"));
            main.NewUnits.Add(WorldEditorObject("Hpal", "H00A", Mod("uhpm", 200), Mod("umpi", 1000)));
            main.NewUnits.Add(WorldEditorObject("Hpal", "H001", Mod("uhpm", 1)));
            var skin = new UnitObjectData(ObjectDataFormatVersion.v3);
            skin.BaseUnits.Add(WorldEditorObject("hkni", string.Empty, Mod("unam", "Edited Knight")));
            skin.NewUnits.Add(WorldEditorObject("hfoo", "h00R", Mod("unam", "Recruit")));
            skin.NewUnits.Add(WorldEditorObject("Hpal", "H001", Mod("unam", "Old name")));
            WriteUnits(Path.Combine(map, "war3map.w3u"), main);
            WriteUnits(Path.Combine(map, "war3mapSkin.w3u"), skin);

            var values = TypeValuesOf(ObjectLua.Values(compiled.Script, compiled.Declarations, NamedIds(), compiled.Standard, null, MapTypes.Read(map, null, compiled.Standard)));

            Assert.Contains($"[{ObjectLua.FourCC("hkni")}] = {{ [\"uhpm\"] = 500, [\"umpi\"] = 0, [\"unam\"] = \"Edited Knight\" }}", values);
            // A new type reads its base's standard values where it changes none: the standard footman's, not StrongFootman's.
            Assert.Contains($"[{ObjectLua.FourCC("h00R")}] = {{ [\"uhpm\"] = 420, [\"umpi\"] = 0, [\"unam\"] = \"Recruit\" }}", values);
            // The hero's life is its total, 200 + 22 * 25; its mana starts at most at its most mana, 0 + 17 * 15.
            Assert.Contains($"[{ObjectLua.FourCC("H00A")}] = {{ [\"uhpm\"] = 750, [\"umpi\"] = 255, [\"unam\"] = \"Paladin\" }}", values);
            // The map's classes win over World Editor's objects of their ids.
            Assert.Contains($"[{ObjectLua.FourCC("H001")}] = {{ [\"uhpm\"] = 1300, [\"umpi\"] = 255, [\"unam\"] = \"Arthas\" }}", values);
            Assert.Contains($"[{ObjectLua.FourCC("hfoo")}] = {{ [\"uhpm\"] = 600, [\"umpi\"] = 0, [\"unam\"] = \"Footman\" }}", values);
            Assert.Contains($"[{ObjectLua.FourCC("hpea")}] = {{ [\"uhpm\"] = 240, [\"umpi\"] = 0, [\"unam\"] = \"Peasant\" }}", values);
        }

        [Fact]
        public void type_values_read_world_editor_items_and_reals()
        {
            // Fields of a kind the Objects map does not read: an item's charges, a unit's scale (a real in the object file).
            using var folders = new TestFolders(output);
            var map = folders.TemporaryFolderOutsideRepository();
            var units = new UnitObjectData(ObjectDataFormatVersion.v3);
            units.NewUnits.Add(WorldEditorObject("hkni", "h00S"));
            var unitSkin = new UnitObjectData(ObjectDataFormatVersion.v3);
            unitSkin.NewUnits.Add(WorldEditorObject("hkni", "h00S", new SimpleObjectDataModification { Id = IdOf("usca"), Type = ObjectDataType.Real, Value = 2f }));
            var items = new ItemObjectData(ObjectDataFormatVersion.v3);
            items.BaseItems.Add(WorldEditorObject("ratf", string.Empty, Mod("iuse", 3)));
            items.NewItems.Add(WorldEditorObject("ratf", "I000"));
            WriteUnits(Path.Combine(map, "war3map.w3u"), units);
            WriteUnits(Path.Combine(map, "war3mapSkin.w3u"), unitSkin);
            using (var stream = File.Create(Path.Combine(map, "war3map.w3t")))
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(items);
            }

            var fields = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal) { ["unit"] = new[] { "usca" }, ["item"] = new[] { "iuse" } };
            var declarations = compiled.Declarations with { TypeFields = fields };

            var values = TypeValuesOf(ObjectLua.Values(compiled.Script, declarations, NamedIds(), compiled.Standard, null, MapTypes.Read(map, null, compiled.Standard)));

            Assert.Contains($"[{ObjectLua.FourCC("h00S")}] = {{ [\"usca\"] = 2.0 }}", values);
            Assert.Contains($"[{ObjectLua.FourCC("ratf")}] = {{ [\"iuse\"] = 3 }}", values);
            Assert.Contains($"[{ObjectLua.FourCC("I000")}] = {{ [\"iuse\"] = 0 }}", values);
        }

        [Fact]
        public void type_values_read_world_editors_own_save_with_its_trigger_strings()
        {
            // World Editor keeps the new peasant's name in war3map.wts, as TRIGSTR_012.
            var fixture = TestFolders.Fixture("WorldEditorObjects");
            TriggerStrings strings;
            using (var reader = new StreamReader(Path.Combine(fixture, "war3map.wts")))
            {
                strings = reader.ReadTriggerStrings();
            }

            var types = MapTypes.Read(fixture, strings, compiled.Standard);

            var values = TypeValuesOf(ObjectLua.Values(compiled.Script, compiled.Declarations, NamedIds(), compiled.Standard, null, types));
            Assert.Contains($"[{ObjectLua.FourCC("h000")}] = {{ [\"uhpm\"] = 240, [\"umpi\"] = 0, [\"unam\"] = \"Unit\" }}", values);
            var item = Assert.Single(types, one => one.Id == "I000");
            Assert.Equal(("item", "ratf", (object?)"Item"), (item.Kind, item.Root, item.Changed["unam"]));
        }

        [Fact]
        public void a_trigger_string_reference_to_no_string_stays_as_it_is()
        {
            using var folders = new TestFolders(output);
            var map = folders.TemporaryFolderOutsideRepository();
            var skin = new UnitObjectData(ObjectDataFormatVersion.v3);
            skin.NewUnits.Add(WorldEditorObject("hfoo", "h00R", Mod("unam", "TRIGSTR_999")));
            WriteUnits(Path.Combine(map, "war3mapSkin.w3u"), skin);
            var strings = new TriggerStrings();
            strings.Strings.Add(new TriggerString { Key = 12, Value = "Unit" });

            var recruit = Assert.Single(MapTypes.Read(map, strings, compiled.Standard));

            Assert.Equal("TRIGSTR_999", recruit.Changed["unam"]);
        }

        [Fact]
        public void a_standard_class_reads_its_type_as_world_editor_changed_it()
        {
            // The map's code names Rifleman, and Paladin and Footman as bases of its classes; World Editor changed all three types.
            using var folders = new TestFolders(output);
            var map = folders.TemporaryFolderOutsideRepository();
            var main = new UnitObjectData(ObjectDataFormatVersion.v3);
            main.BaseUnits.Add(WorldEditorObject("hrif", string.Empty, Mod("uhpm", 777)));
            main.BaseUnits.Add(WorldEditorObject("Hpal", string.Empty, Mod("uhpm", 300)));
            main.BaseUnits.Add(WorldEditorObject("hfoo", string.Empty, Mod("uhpm", 1)));
            var skin = new UnitObjectData(ObjectDataFormatVersion.v3);
            skin.BaseUnits.Add(WorldEditorObject("hrif", string.Empty, Mod("unam", "Edited Rifleman")));
            WriteUnits(Path.Combine(map, "war3map.w3u"), main);
            WriteUnits(Path.Combine(map, "war3mapSkin.w3u"), skin);

            var values = CompiledObjects.ValuesOf(ObjectLua.Values(compiled.Script, compiled.Declarations, NamedIds(), compiled.Standard, null, MapTypes.Read(map, null, compiled.Standard)));

            string Of(string name) => Regex.Match(values, "\\[\"" + Regex.Escape(name) + "\"\\] = \\{[^\\n]*").Value;
            Assert.Contains("[\"uhpm\"] = 777", Of("Moonwell.Objects.Human.Units.Rifleman"));
            Assert.Contains("[\"unam\"] = \"Edited Rifleman\"", Of("Moonwell.Objects.Human.Units.Rifleman"));
            // The hero's total: 300 + 22 * 25.
            Assert.Contains("[\"uhpm\"] = 850", Of("Moonwell.Objects.Human.Units.Paladin"));
            // A class based on the paladin has the standard paladin's values, which Arthas doubles: (100 + 22 * 25) * 2.
            Assert.Contains("[\"uhpm\"] = 1300", Of("Objects.Arthas"));
            // StrongFootman replaces the footman, so World Editor's change to it is not in the map.
            Assert.Contains("[\"uhpm\"] = 420", Of("Moonwell.Objects.Human.Units.Footman"));
        }

        [Fact]
        public void a_map_that_does_not_read_default_writes_no_type_values()
        {
            using var folders = new TestFolders(output);
            var map = folders.TemporaryFolderOutsideRepository();
            var main = new UnitObjectData(ObjectDataFormatVersion.v3);
            main.NewUnits.Add(WorldEditorObject("hfoo", "h00R", Mod("uhpm", 500)));
            WriteUnits(Path.Combine(map, "war3map.w3u"), main);
            var declarations = compiled.Declarations with { TypeFields = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal) };

            var script = ObjectLua.Values(compiled.Script, declarations, NamedIds(), compiled.Standard, null, MapTypes.Read(map, null, compiled.Standard));

            Assert.DoesNotContain("MoonwellTypeValues = {", CompiledObjects.ValuesOf(script));
        }

        [Fact]
        public void trees_are_written_with_the_package()
        {
            var trees = TreesOf(ObjectLua.Values(compiled.Script, compiled.Declarations, NamedIds(), compiled.Standard, null, Array.Empty<MapType>(), true));

            // Lordaeron Summer Tree Wall is targeted as a tree; the barrel is targeted as debris.
            Assert.Contains($"[{ObjectLua.FourCC("LTlt")}] = true,", trees);
            Assert.DoesNotContain($"[{ObjectLua.FourCC("LTbr")}]", trees);
        }

        [Fact]
        public void no_trees_without_the_package()
        {
            var script = ObjectLua.Values(compiled.Script, compiled.Declarations, NamedIds(), compiled.Standard, null, Array.Empty<MapType>());

            // The runtime's IsTree reads the table by name; the table itself is not written.
            Assert.DoesNotContain("MoonwellTrees = {", script);
            Assert.DoesNotContain("MoonwellTrees = {", compiled.Script);
        }

        [Fact]
        public void trees_follow_the_destructable_types_the_map_makes_or_changes()
        {
            // World Editor made the barrel a tree and the tree wall a debris, and made a new tree on the barrel and a new barrel on it.
            using var folders = new TestFolders(output);
            var map = folders.TemporaryFolderOutsideRepository();
            var main = new DestructableObjectData(ObjectDataFormatVersion.v3);
            main.BaseDestructables.Add(WorldEditorObject("LTbr", string.Empty, Mod("btar", "tree")));
            main.BaseDestructables.Add(WorldEditorObject("LTlt", string.Empty, Mod("btar", "debris")));
            main.NewDestructables.Add(WorldEditorObject("LTbr", "B000", Mod("btar", "tree,debris")));
            main.NewDestructables.Add(WorldEditorObject("LTlt", "B001", Mod("btar", "debris")));
            main.NewDestructables.Add(WorldEditorObject("LTlt", "B002"));
            using (var stream = File.Create(Path.Combine(map, "war3map.w3b")))
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(main);
            }

            var trees = TreesOf(ObjectLua.Values(compiled.Script, compiled.Declarations, NamedIds(), compiled.Standard, null, MapTypes.Read(map, null, compiled.Standard), true));

            Assert.Contains($"[{ObjectLua.FourCC("LTbr")}] = true,", trees);
            Assert.DoesNotContain($"[{ObjectLua.FourCC("LTlt")}]", trees);
            Assert.Contains($"[{ObjectLua.FourCC("B000")}] = true,", trees);
            Assert.DoesNotContain($"[{ObjectLua.FourCC("B001")}]", trees);
            // A new type reads its base's standard "Targeted As" where it changes none: the standard tree wall's, not the map's change to it.
            Assert.Contains($"[{ObjectLua.FourCC("B002")}] = true,", trees);
        }

        [Fact]
        public void a_declared_destructable_class_wins_over_the_types_of_its_id_for_trees()
        {
            // Gate (B001) is based on the Demonic Gate, which is targeted as debris.
            var gate = compiled.Declarations.Objects.Single(one => one.ClassName == "Objects.Gate");
            var id = ObjectLua.FourCC(NamedIds()["Objects.Gate"]);

            string TreesWith(int targets, IReadOnlyList<MapType> types)
            {
                var changed = new Dictionary<string, object?>(gate.Changed, StringComparer.Ordinal) { ["btar"] = targets };
                var declarations = compiled.Declarations with
                {
                    Objects = compiled.Declarations.Objects.Select(one => one == gate ? gate with { Changed = changed } : one).ToList(),
                };
                return TreesOf(ObjectLua.Values(compiled.Script, declarations, NamedIds(), compiled.Standard, null, types, true));
            }

            // The class adds Tree to the standard targets; the standard Demonic Gate itself stays what it is.
            var added = TreesWith(Targeted("tree") | Targeted("debris"), Array.Empty<MapType>());
            Assert.Contains($"[{id}] = true,", added);
            Assert.DoesNotContain($"[{ObjectLua.FourCC("ATg1")}]", added);
            // It takes Tree away from a World Editor type of its id, which the class replaces in the object files.
            var worldEditor = new[] { new MapType("B001", "destructable", "ATg1", new Dictionary<string, object?> { ["btar"] = "tree" }) };
            Assert.DoesNotContain($"[{id}]", TreesWith(Targeted("debris"), worldEditor));
            Assert.Contains($"[{id}] = true,", TreesWith(Targeted("tree"), worldEditor));
        }

        [Fact]
        public void a_standard_destructable_class_reads_its_type_as_world_editor_changed_it()
        {
            // Gate's chain reads TargetedAs, so the Demonic Gate it is based on gets a value; World Editor made the Demonic Gate a tree.
            using var folders = new TestFolders(output);
            var map = folders.TemporaryFolderOutsideRepository();
            var main = new DestructableObjectData(ObjectDataFormatVersion.v3);
            main.BaseDestructables.Add(WorldEditorObject("ATg1", string.Empty, Mod("btar", "tree")));
            using (var stream = File.Create(Path.Combine(map, "war3map.w3b")))
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(main);
            }

            string Of(string values) => Regex.Match(values, Regex.Escape("[\"Moonwell.Objects.Destructables.DemonicGate\"] = {") + "[^\n]*").Value;
            var standard = CompiledObjects.ValuesOf(compiled.Script);
            var edited = CompiledObjects.ValuesOf(ObjectLua.Values(compiled.Script, compiled.Declarations, NamedIds(), compiled.Standard, null, MapTypes.Read(map, null, compiled.Standard)));

            Assert.Contains($"[\"btar\"] = {Targeted("debris")} }}", Of(standard));
            Assert.Contains($"[\"btar\"] = {Targeted("tree")} }}", Of(edited));
        }

        [Fact]
        public void standard_class_used_in_code_is_defined()
        {
            // Footman is also the base of declared classes; Rifleman is used only inside a reaction.
            foreach (var (name, id) in new[] { ("Footman", "hfoo"), ("Rifleman", "hrif") })
            {
                var full = "Moonwell.Objects.Human.Units." + name;
                Assert.Contains($"namespace.class(\"{name}\"", compiled.Script);
                Assert.Contains(full, compiled.InitTypes());
                Assert.Contains($"global::{full}>(global::Moonwell.ObjectTypes.FourCC(\"{id}\")", compiled.Registry);
            }

            using var game = compiled.Start();
            Assert.True(Truth(game, "local made = Moonwell.ObjectTypes.UnitMaker(Moonwell.ObjectTypes.FourCC('hrif'))(); return System.is(made, Moonwell.Objects.Human.Units.Rifleman)"));
            Assert.Equal(
                "hrif",
                Query(game, "local id = Moonwell.ObjectTypes.IdOf(Moonwell.Objects.Human.Units.Rifleman); return string.char(id >> 24, (id >> 16) & 255, (id >> 8) & 255, id & 255)"));
        }

        [Fact]
        public void setter_does_nothing_in_lua()
        {
            var paladin = int.Parse(compiled.Standard.Value("Hpal", "ugol", 0, null)!, CultureInfo.InvariantCulture);
            using var game = compiled.Start();

            // Arthas's constructor runs GoldCost = GoldCost * 2: the value read is the declared one, and stays it.
            Assert.Equal(
                (2 * paladin).ToString(CultureInfo.InvariantCulture),
                Query(game, "return tostring(MoonwellDefault(Objects.Arthas):getGoldCost())"));
            Assert.Equal(
                (2 * paladin).ToString(CultureInfo.InvariantCulture),
                Query(game, "MoonwellDefault(Objects.Arthas):setGoldCost(5); return tostring(MoonwellObjectValues['Objects.Arthas']['ugol'])"));
        }

        [Fact]
        public void a_setup_helpers_set_does_nothing_in_lua()
        {
            using var game = compiled.Start();

            // Veteran's constructor hands itself to Costs.Put, which sets GoldCost: the helper runs again here, calls no native and changes nothing.
            game.ClearCalls();
            Assert.Equal("250", Query(game, "local v = Objects.Veteran(); Objects.Costs.Put(MoonwellDefault(Objects.Veteran), 5); return tostring(MoonwellDefault(Objects.Veteran):getGoldCost())"));
            Assert.Empty(game.Calls);
        }

        [Fact]
        public void constructor_with_levels_per_level_and_set_runs()
        {
            using var game = compiled.Start();

            // Tuned only declares, so its class has no constructor of its own in the game: Firebolt's runs (Levels and PerLevel). Its
            // Set by level and Set of a whole field are in the values the build wrote.
            // The damage is a float, so Lua prints it with its point (C18); the count is an int.
            Assert.Equal("100.0 250.0 300.0 3", Query(game, "local d = MoonwellDefault(Objects.Tuned):getDamage(); return d:get(1) .. ' ' .. d:get(2) .. ' ' .. d:get(3) .. ' ' .. d:getCount()"));
        }

        [Fact]
        public void object_classes_that_only_declare_are_left_out_of_csharplua()
        {
            var leftOut = LeftOutClasses.Find(compiled.AssemblyPath, compiled.Declarations.Objects);

            // Left in: Arthas adds a component and DarkArthas inherits it, Firebolt has a lambda and Tuned inherits it, Duelist has a
            // lambda, Gate sets a static field, Veteran a helper of the map's, and Sentinel and
            // Flask have reactions. DarkArthas and Tuned are left out on a base CSharp.lua compiles.
            Assert.Equal(
                new[]
                {
                    "Objects.Burn", "Objects.Claws", "Objects.DarkArthas", "Objects.Drilled", "Objects.Elemental", "Objects.Forge", "Objects.Horde", "Objects.Legion", "Objects.Mage",
                    "Objects.Portal", "Objects.Recruiter", "Objects.Rock", "Objects.Steady", "Objects.StrongFootman", "Objects.Tuned", "Objects.Zap",
                },
                leftOut.Keys.OrderBy(name => name, StringComparer.Ordinal));
            Assert.Equal("Objects.Arthas", leftOut["Objects.DarkArthas"]);
            Assert.Equal("Moonwell.Objects.Human.Units.Footman", leftOut["Objects.Mage"]);
            Assert.Equal("Moonwell.Objects.Items.ClawsOfAttack15", leftOut["Objects.Claws"]);

            // CSharp.lua compiled a stub of each on the class's own lines, and the build wrote the class on its base.
            Assert.Equal(compiled.Source.Split('\n').Length, compiled.Marked.Split('\n').Length);
            Assert.Contains("/// @CSharpLua.Ignore\npublic class Mage : Moonwell.Objects.Human.Units.Footman { }\n", compiled.Marked);
            Assert.DoesNotContain("AttackType.Magic", compiled.Marked);
            foreach (var script in new[] { compiled.Script, compiled.ReleaseScript })
            {
                Assert.Contains("  namespace.class(\"Mage\", function () return { base = function (out) return { out.Moonwell.Objects.Human.Units.Footman } end } end)\n", script);
                Assert.Contains("  namespace.class(\"Tuned\", function () return { base = function (out) return { out.Objects.Firebolt } end } end)\n", script);
                Assert.DoesNotContain("namespace.class(\"Mage\", function (namespace)", script);
                Assert.Contains("namespace.class(\"Arthas\", function (namespace)", script);
            }
        }

        [Fact]
        public void a_class_left_out_is_made_and_inherits_in_lua()
        {
            using var game = compiled.Start();

            Assert.True(Truth(game, "local t = Objects.Tuned(); return getmetatable(t) == Objects.Tuned and System.is(t, Objects.Firebolt) and System.is(t, Moonwell.Ability)"));
            Assert.True(Truth(game, "return System.is(Objects.DarkArthas(), Objects.Arthas)"));
            Assert.True(Truth(game, "return System.is(Moonwell.ObjectTypes.UnitMaker(Moonwell.ObjectTypes.FourCC('h003'))(), Objects.Mage)"));
        }

        [Fact]
        public void a_generic_over_a_class_left_out_is_made_after_the_classes_in_lua()
        {
            // Mage is left out (a stub marked Ignore for CSharp.lua). Report.Squad makes a List<Mage>, a Mage[] and a Dictionary<string, List<Mage>>;
            // CSharp.lua 2.0.4-moonwell.43 wrote each as a chunk-level local (System.List(Objects.Mage)) before the class existed, and the
            // script stopped as it loaded (Start loads it).
            using var game = compiled.Start();

            Assert.Equal("1 2 1", Query(game, "return Objects.Report.Squad()"));
        }

        [Fact]
        public void one_value_for_every_level_runs_in_lua()
        {
            using var game = compiled.Start();

            // Steady's constructor puts ManaCost = 60 and Duration = 30f: Levels' implicit conversion, whose value the setter drops.
            var errors = compiled.Run().Errors;
            Assert.True(errors.Count == 0, string.Join(" | ", errors));
            Assert.True(Truth(game, "return System.is(Moonwell.ObjectTypes.AbilityMaker(Moonwell.ObjectTypes.FourCC('A007'))(), Objects.Steady)"));
        }

        [Fact]
        public void a_constructor_reads_the_default_of_a_class_registered_after_it_in_lua()
        {
            using var game = compiled.Start();

            // Recruiter is registered before Veteran, and its constructor reads Veteran's default object.
            var errors = compiled.Run().Errors;
            Assert.True(errors.Count == 0, string.Join(" | ", errors));
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Veteran) ~= nil"));
            Assert.Equal("255", Query(game, "return tostring(MoonwellObjectValues['Objects.Recruiter']['ugol'])"));
        }

        [Fact]
        public void a_class_reads_its_default_in_its_own_methods_in_lua()
        {
            using var game = compiled.Start();

            // Sentinel's OnDeath and Flask's OnPickedUp read Default bare and through this (Flask's through base too): the class's
            // one default object. An int read bare and made a float (Sentinel's gold, Flask's charges, kept and passed to a float)
            // gets both its receiver and its conversion.
            Assert.Equal("500 500 same 135", Query(game, "local s = Moonwell.ObjectTypes.UnitMaker(Moonwell.ObjectTypes.FourCC('h006'))(); s:OnDeath(nil); return Objects.Sentinel.Read"));
            Assert.Equal("3 3 same 3 1.5", Query(game, "local f = Moonwell.ObjectTypes.ItemMaker(Moonwell.ObjectTypes.FourCC('I002'))(); f:OnPickedUp(nil); return Objects.Flask.Read"));
        }

        [Fact]
        public void a_destructable_class_reads_the_most_life_it_declares_in_lua()
        {
            using var game = compiled.Start();

            // Gate's constructor sets MaxLife and reads it back with no handle, through the kind base's hooks.
            Assert.Equal("5000", Query(game, "Moonwell.ObjectTypes.DestructableMaker(Moonwell.ObjectTypes.FourCC('B001'))(); return Objects.Gate.Read"));
        }

        [Fact]
        public void every_list_call_runs_in_lua()
        {
            using var game = compiled.Start();

            // Drilled's constructor calls Set with one to eight classes, Replace, Add and Remove; in the game they do nothing.
            // The list the build wrote: Firebolt, Elemental, Defend.
            Assert.Equal("3", Query(game, "return tostring(MoonwellDefault(Objects.Drilled):getAbilities():getCount())"));
        }

        [Fact]
        public void lists_and_references_read_in_lua()
        {
            using var game = compiled.Start();

            Assert.True(Truth(game, "return MoonwellDefault(Objects.Duelist):getAbilities():Contains(Objects.Firebolt)"));
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Duelist):getAbilities():Contains(Moonwell.Objects.Human.Abilities.Defend)"));
            Assert.False(Truth(game, "return MoonwellDefault(Objects.Arthas):getHeroAbilities():Contains(Moonwell.Objects.Human.Abilities.DevotionAura)"));
            // Arthas's hero abilities hold the ids of the standard objects in the order the declaration left them.
            Assert.True(Truth(game, "local list = MoonwellDefault(Objects.Arthas):getHeroAbilities(); return list:getCount() == 3 and list[1] == Moonwell.ObjectTypes.FourCC('AHhb')"));
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Duelist):getDefaultActiveAbility():Is(Objects.Firebolt)"));
            Assert.False(Truth(game, "return MoonwellDefault(Objects.Duelist):getDefaultActiveAbility():Is(Moonwell.Objects.Human.Abilities.Defend)"));
            Assert.Equal("3", Query(game, "return tostring(MoonwellDefault(Objects.Duelist):getAbilities():getCount())"));
        }

        [Fact]
        public void a_reference_of_each_level_reads_in_lua()
        {
            using var game = compiled.Start();

            // Elemental sets levels 1 and 3 to Arthas; level 2 keeps the standard object's Water Elemental of that level.
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Elemental):getSummonedUnitType():get(1):Is(Objects.Arthas)"));
            Assert.False(Truth(game, "return MoonwellDefault(Objects.Elemental):getSummonedUnitType():get(2):Is(Objects.Arthas)"));
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Elemental):getSummonedUnitType():get(3):Is(Objects.Arthas)"));
            Assert.Equal("3", Query(game, "return tostring(MoonwellDefault(Objects.Elemental):getSummonedUnitType():getCount())"));
        }

        [Fact]
        public void a_reference_set_for_every_level_runs_in_lua_and_reads_what_the_build_wrote()
        {
            using var game = compiled.Start();

            // The constructors' Set<T>() with no level does nothing in Lua, as a level's own does; the levels are the build's.
            Assert.Equal("4", Query(game, "return tostring(MoonwellDefault(Objects.Horde):getSummonedUnitType():getCount())"));
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Horde):getSummonedUnitType():get(4):Is(Objects.Arthas)"));
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Horde):getSummonedUnitType():get(2):Is(Objects.Mage)"));
            Assert.Equal("5", Query(game, "return tostring(MoonwellDefault(Objects.Legion):getSummonedUnitType():getCount())"));
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Legion):getSummonedUnitType():get(5):Is(Objects.Arthas)"));
        }

        [Fact]
        public void values_are_found_through_the_base_chain()
        {
            using var game = compiled.Start();

            // A class with no entry of its own reads the entry of the nearest base that has one; a nested class's name has a +.
            game.Run("System.define('Test.Outer+Inner', { base = { Objects.Arthas } })");
            Assert.Equal(
                Query(game, "return tostring(MoonwellObjectValues['Objects.Arthas']['ugol'])"),
                Query(game, "return tostring(MoonwellDefault(Test.Outer.Inner):getGoldCost())"));
        }

        [Fact]
        public void stubs_have_only_the_members_the_map_references()
        {
            // Arthas's constructor reads and sets GoldCost; no code names AnimationWalkSpeed.
            var hero = compiled.Declarations.Used.Single(one => one.FullName == "Moonwell.Objects.StandardHero");
            Assert.Contains(hero.Fields, field => field.Property == "GoldCost");
            Assert.DoesNotContain(hero.Fields, field => field.Property == "AnimationWalkSpeed");

            Assert.Contains("    public abstract class StandardHero : global::Moonwell.Hero\n", compiled.Stubs);
            Assert.Contains("            public int GoldCost\n            {\n                get { return default; }\n                set { }\n            }\n", compiled.Stubs);
            Assert.Contains(
                "namespace Moonwell.Objects\n{\n"
                + "    /// @CSharpLua.Ignore\n    public static partial class Human\n    {\n"
                + "        /// @CSharpLua.Ignore\n        public static partial class Units\n        {\n",
                compiled.Stubs);
            Assert.Contains("            /// @CSharpLua.Ignore\n            public class Paladin : global::Moonwell.Objects.StandardHero\n", compiled.Stubs);
            Assert.DoesNotContain("AnimationWalkSpeed", compiled.Stubs);
            Assert.DoesNotContain("getAnimationWalkSpeed", compiled.Script);
            Assert.DoesNotContain("Archmage", compiled.Stubs);
        }

        [Fact]
        public void stubs_have_only_the_enums_the_map_names()
        {
            // The enums' own file is left out of CSharp.lua's compile, which would write a blank line for each of them into every map: the stubs carry the ones the code names.
            Assert.Contains("    /// @CSharpLua.Ignore\n    public enum DeathType\n    {\n", compiled.Stubs);
            Assert.Contains("        CanRaiseDoesNotDecay = 1,\n", compiled.Stubs);
            Assert.Contains("    /// @CSharpLua.Ignore\n    [global::System.Flags]\n    public enum Targets\n    {\n", compiled.Stubs);
            Assert.Contains("    public enum ArmorType\n", compiled.Stubs);
            Assert.DoesNotContain("public enum AiBuffer", compiled.Stubs);
            Assert.DoesNotContain("public enum AbilityModifierStats", compiled.Stubs);
            Assert.DoesNotContain("BeyondLimitsAttribute", compiled.Stubs);

            // The attack and defense types are core Moonwell's, compiled with it: no stub.
            Assert.DoesNotContain("enum AttackType", compiled.Stubs);
            Assert.DoesNotContain("enum DefenseType", compiled.Stubs);
            Assert.Contains("public global::Moonwell.AttackType AttackType\n", compiled.Stubs);
        }

        [Fact]
        public void only_enums_with_game_values_are_choices_to_stub()
        {
            // A public helper enum in Moonwell.Objects without [GameValue] members is compiled by CSharp.lua like any code, so a stub would be a second one.
            var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Helpers"), AssemblyBuilderAccess.Run).DefineDynamicModule("Helpers");
            var attribute = module.DefineType("Moonwell.Objects.GameValueAttribute", TypeAttributes.Public, typeof(Attribute));
            var constructor = attribute.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, new[] { typeof(string) });
            var il = constructor.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, typeof(Attribute).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, Type.EmptyTypes)!);
            il.Emit(OpCodes.Ret);
            var gameValue = attribute.CreateType().GetConstructor(new[] { typeof(string) })!;

            var choice = module.DefineEnum("Moonwell.Objects.Colour", TypeAttributes.Public, typeof(int));
            choice.DefineLiteral("Red", 1).SetCustomAttribute(new CustomAttributeBuilder(gameValue, new object[] { "red" }));
            var helper = module.DefineEnum("Moonwell.Objects.Helper", TypeAttributes.Public, typeof(int));
            helper.DefineLiteral("One", 1);
            var elsewhere = module.DefineEnum("Other.Colour", TypeAttributes.Public, typeof(int));
            elsewhere.DefineLiteral("Red", 1).SetCustomAttribute(new CustomAttributeBuilder(gameValue, new object[] { "red" }));

            var enums = new HashSet<Type>();
            foreach (var type in new[] { choice.CreateType(), helper.CreateType(), elsewhere.CreateType() })
            {
                ObjectStubs.AddEnums(type, enums);
            }

            Assert.Equal(new[] { "Moonwell.Objects.Colour" }, enums.Select(type => type.FullName));
        }

        [Fact]
        public void every_type_the_library_leaves_out_of_csharp_lua_has_a_stub_or_is_a_choice()
        {
            // A new attribute or exception in a file inside #if !MOONWELL_LUA would be unknown to CSharp.lua unless the stubs carry it.
            var core = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Moonwell.Objects", "Core"));
            var left = new List<string>();
            foreach (var file in Directory.GetFiles(core, "*.cs"))
            {
                var text = File.ReadAllText(file);
                if (!text.StartsWith("#if !MOONWELL_LUA", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (Match match in Regex.Matches(text, @"^    (?:public|internal) (?:sealed )?class (\w+)", RegexOptions.Multiline | RegexOptions.CultureInvariant))
                {
                    left.Add(match.Groups[1].Value);
                }
            }

            // GameValueAttribute marks the choices' members: no map has use for it.
            Assert.Equal(
                new[] { "GameValueAttribute" },
                left.Where(name => !ObjectStubs.IsIgnoredName(name)).OrderBy(name => name, StringComparer.Ordinal));
            Assert.Contains("FieldRuleException", left);
            Assert.Contains("RequiredAttribute", left);
        }

        [Fact]
        public void unused_generated_namespace_leaves_nothing_in_the_script()
        {
            Assert.DoesNotContain("Moonwell.Objects.Campaign.Units", compiled.Script);
            Assert.DoesNotContain("Moonwell.Objects.Other.Abilities", compiled.Script);
        }

        [Fact]
        public void unused_standard_class_absent()
        {
            // The table by type id has every type's name.
            var types = compiled.Script.LastIndexOf("MoonwellTypeValues = {", StringComparison.Ordinal);
            Assert.DoesNotContain("Archmage", compiled.Script.Substring(0, types));
            Assert.DoesNotContain("Archmage", compiled.Registry);
        }

        [Fact]
        public void init_list_after_base()
        {
            var types = compiled.InitTypes();
            var pairs = new List<(string Class, string Base)>();
            foreach (var used in compiled.Declarations.Used)
            {
                pairs.Add((used.FullName, used.BaseFullName));
            }

            pairs.Add(("Objects.Arthas", "Moonwell.Objects.Human.Units.Paladin"));
            pairs.Add(("Objects.DarkArthas", "Objects.Arthas"));
            pairs.Add(("Objects.Duelist", "Moonwell.Objects.Human.Units.Footman"));
            pairs.Add(("Objects.Tuned", "Objects.Firebolt"));
            foreach (var (name, parent) in pairs)
            {
                var at = types.IndexOf(name);
                Assert.True(at >= 0, name + " is not in the init list");
                Assert.True(types.IndexOf(parent) >= 0 && types.IndexOf(parent) < at, $"{name} comes before its base {parent}");
            }

            Assert.Contains("Moonwell.Objects.StandardHero", types);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void values_only_read_fields(bool release)
        {
            // A release build writes no comment before the compiled code; the library's own getters stay out of the scan.
            var values = CompiledObjects.ValuesOf(release ? compiled.ReleaseScript : compiled.Script);
            var arthas = Regex.Match(values, "\\[\"Objects\\.Arthas\"\\] = \\{[^\\n]*").Value;

            Assert.Contains("[\"ugol\"] = ", arthas);
            // No code reads Arthas's AI placement radius.
            Assert.DoesNotContain("[\"uabr\"]", values);
        }

        [Fact]
        public void values_are_found_when_the_code_holds_the_end_of_the_library_as_text()
        {
            // The text of the library's last line, in a string of the map's code, is not where the library ends.
            var ids = new Dictionary<string, string>(compiled.Declarations.StandardClassIds, StringComparer.Ordinal);
            foreach (var entry in compiled.Ids)
            {
                ids[entry.Key] = entry.Value;
            }

            var script = compiled.Script + "\nlocal text = \"local endOfMoonwellObjects = true\"\n";

            var values = CompiledObjects.ValuesOf(ObjectLua.Values(script, compiled.Declarations, ids, compiled.Standard, null, Array.Empty<MapType>()));

            Assert.Contains("[\"ugol\"] = ", values);
        }

        [Theory]
        [InlineData("int", "12", "12")]
        [InlineData("int", "45.5", "45")]
        [InlineData("int", "-45.5", "-45")]
        [InlineData("int", "#VALUE!", "0")]
        [InlineData("int", "MBUR", "0")]
        [InlineData("int", "ap04", "0")]
        [InlineData("int", null, "0")]
        [InlineData("float", "0.25", "0.25")]
        [InlineData("float", "5", "5.0")]
        [InlineData("float", "#VALUE!", "0.0")]
        [InlineData("float", "ap04", "0.0")]
        public void standard_text_that_is_not_a_number_reads_as_the_net_side_does(string type, string? text, string expected)
        {
            // The same texts as DeclaredTests.parse_int and parse_float_takes_zero_for_what_is_not_a_number: both sides agree.
            Assert.Equal(expected, FieldValues.Scalar(type, text));
        }

        [Theory]
        [InlineData(5f, "5.0")]
        [InlineData(-2f, "-2.0")]
        [InlineData(1.5f, "1.5")]
        [InlineData(1e20f, "1E+20")]
        public void whole_number_float_values_keep_a_point(float value, string expected)
        {
            // Lua reads 5 as an integer, which does integer arithmetic (C18).
            Assert.Equal(expected, FieldValues.Scalar("float", value));
        }

        [Fact]
        public void unset_string_reads_empty_in_lua()
        {
            using var game = compiled.Start();

            // Arthas's description has no value; it reads as the empty text, in compiled code (Description + "!") and in plain Lua.
            Assert.Equal("!", Query(game, "return Objects.Report.Described(Objects.Arthas())"));
            Assert.True(Truth(game, "return MoonwellDefault(Objects.Arthas):getDescription() == ''"));
            Assert.Equal("!", Query(game, "return MoonwellDefault(Objects.Arthas):getDescription() .. '!'"));
        }

        [Fact]
        public void choices_read_in_lua_as_their_numbers()
        {
            using var game = compiled.Start();

            // The mage's declared choices, the footman's standard ones (Metal armor, targeted as ground) and the zap's levels.
            Assert.Equal("6", Query(game, "return tostring(MoonwellDefault(Objects.Mage):getAttackType())"));
            Assert.Equal("6", Query(game, "return tostring(MoonwellDefault(Objects.Mage):getDefenseType())"));
            Assert.Equal("33", Query(game, "return tostring(MoonwellDefault(Objects.Mage):getAttack1TargetsAllowed())"));
            Assert.Equal("1", Query(game, "return tostring(MoonwellDefault(Objects.Mage):getArmorType())"));
            Assert.Equal("64", Query(game, "return tostring(MoonwellDefault(Objects.Mage):getTargetedAs())"));
            Assert.Equal("yes yes 1048640", Query(game, "return Objects.Report.Chosen(Objects.Mage(), Objects.Zap())"));

            // The enums are ignored: CSharp.lua writes their members as numbers (a debug build names them in a comment) and no Lua of their own.
            // The mage only declares, so it is left out (J271); Report's read of its targets is compiled.
            Assert.Contains("(MoonwellDefault(getmetatable(mage)):getAttack1TargetsAllowed() & 32 --[[Targets.Enemies]])", compiled.Script);
            // Report's enum methods name the type (MoonwellObjects.DeathType, a nil in the game); nothing defines it.
            Assert.DoesNotMatch(@"(?<![gs]et|MoonwellObjects\.)DeathType", compiled.ReleaseScript);
            Assert.DoesNotContain("Moonwell.Objects.Targets", compiled.ReleaseScript);
        }

        [Fact]
        public void enum_methods_on_a_choice_in_game_code()
        {
            using var game = compiled.Start();

            // The enums are ignored, so the Lua has no type of theirs: a name is the number (on .NET it is "Magic"), and
            // Enum.GetValues stops. HasFlag needs only the numbers. MW0010 rejects the first two in map code.
            Assert.Equal("1", Outcome(game, "return Objects.Report.Named(Objects.Mage())"));
            Assert.Equal("death 1 1", Outcome(game, "return Objects.Report.Joined(Objects.Mage())"));
            Assert.Equal("True", Outcome(game, "return Objects.Report.Flagged(Objects.Mage())"));
            Assert.StartsWith("error: ", Outcome(game, "return Objects.Report.Counted()"));
        }

        [Fact]
        public void a_core_choice_has_its_names_in_lua()
        {
            using var game = compiled.Start();

            // AttackType and DefenseType are core Moonwell's: CSharp.lua compiles them, so MW0010 lets their names be read.
            Assert.Equal("Magic Divine Hero", Outcome(game, "return Objects.Report.CoreNamed(Objects.Mage())"));
        }

        [Fact]
        public void a_weapon_sound_reads_as_the_enum_a_hit_takes()
        {
            using var game = compiled.Start();

            // The mage is a footman, whose attack sounds metal and medium, and which has no second attack.
            Assert.Equal("MetalMediumSlice 5 None", Outcome(game, "return Objects.Report.Sounded(Objects.Mage())"));
        }

        // What a chunk returns, or "error: " and the error it raises.
        private static string Outcome(GameStandIn game, string chunk)
        {
            try
            {
                return Query(game, chunk);
            }
            catch (NLua.Exceptions.LuaException error)
            {
                return "error: " + error.Message;
            }
        }

        [Fact]
        public void ctor_runs_runtime_base()
        {
            using var game = compiled.Start();

            Assert.Equal("1", Query(game, "local a = Objects.Arthas(); return tostring(a.Components:getCount())"));
            Assert.True(Truth(game, "local a = Objects.Arthas(); return System.is(a.Components:get(0), Objects.Rage)"));
        }

        [Fact]
        public void registry_written()
        {
            var registry = compiled.Registry;
            var ids = compiled.Ids;

            Assert.StartsWith("// Generated by Moonwell's build.", registry);
            Assert.Contains("namespace Moonwell.Generated", registry);
            Assert.Contains("public static void Register()", registry);
            Assert.Contains($"global::Moonwell.ObjectTypes.Unit<global::Objects.Arthas>(global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Arthas"]}\"), () => new global::Objects.Arthas());", registry);
            Assert.Contains($"global::Moonwell.ObjectTypes.Ability<global::Objects.Firebolt>(global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Firebolt"]}\"), () => new global::Objects.Firebolt());", registry);
            Assert.Contains($"global::Moonwell.ObjectTypes.Item<global::Objects.Claws>(global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Claws"]}\"), () => new global::Objects.Claws());", registry);
            Assert.Contains($"global::Moonwell.ObjectTypes.Destructable<global::Objects.Gate>(global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Gate"]}\"), () => new global::Objects.Gate());", registry);
            Assert.Contains($"global::Moonwell.ObjectTypes.Id<global::Objects.Rock>(global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Rock"]}\"));", registry);
            Assert.Contains($"global::Moonwell.ObjectTypes.Id<global::Objects.Forge>(global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Forge"]}\"));", registry);
            Assert.Contains($"global::Moonwell.ObjectTypes.Upgrade<global::Objects.Forge>(global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Forge"]}\"), () => new global::Objects.Forge());", registry);
            Assert.Contains($"global::Moonwell.ObjectTypes.Id<global::Objects.Burn>(global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Burn"]}\"));", registry);
            Assert.Contains($"global::Moonwell.ObjectTypes.BuffDisplay<global::Objects.Burn>(global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Burn"]}\"), global::Moonwell.ObjectTypes.FourCC(\"{ids["Objects.Burn#carrier"]}\"));", registry);

            // StrongFootman replaces Footman: it is made at hfoo, and Footman only has the id.
            Assert.Contains("global::Moonwell.ObjectTypes.Unit<global::Objects.StrongFootman>(global::Moonwell.ObjectTypes.FourCC(\"hfoo\"), () => new global::Objects.StrongFootman());", registry);
            Assert.DoesNotContain("Unit<global::Moonwell.Objects.Human.Units.Footman>", registry);
            Assert.Contains("global::Moonwell.ObjectTypes.Id<global::Moonwell.Objects.Human.Units.Footman>(global::Moonwell.ObjectTypes.FourCC(\"hfoo\"));", registry);

            // The kind bases have no object.
            Assert.DoesNotContain("StandardHero", registry);

            Assert.Contains("global::Moonwell.Runtime.Start(() => new global::Objects.ObjectsMap(), global::Moonwell.Generated.ObjectRegistry.Register);", compiled.Entry);
        }

        [Fact]
        public void registrations_run_in_lua()
        {
            using var game = compiled.Start();

            Assert.True(Truth(game, "local made = Moonwell.ObjectTypes.UnitMaker(Moonwell.ObjectTypes.FourCC('hfoo'))(); return System.is(made, Objects.StrongFootman)"));
            Assert.Equal(compiled.Ids["Objects.Burn"], Query(game, "local id = Moonwell.ObjectTypes.IdOf(Objects.Burn); return string.char(id >> 24, (id >> 16) & 255, (id >> 8) & 255, id & 255)"));
        }

        [Fact]
        public void a_map_without_object_classes_loads()
        {
            // A map that references Moonwell.Objects loads its ignored files' preambles, even with no class used.
            var definitions = ObjectLua.Definitions(Array.Empty<UsedClass>());

            using var game = new GameStandIn();
            game.Run("Moonwell = {}");
            game.Run(definitions);
            Assert.Equal("table", Query(game, "return type(Moonwell.Objects.Levels_1(1))"));
            Assert.Equal("nil", Query(game, "return type(Moonwell.Objects.Levels_1(1).op_Implicit(60))"));
            Assert.Equal("table", Query(game, "return type(Moonwell.Objects.ObjectList_1(1))"));
            Assert.Equal("table", Query(game, "return type(Moonwell.Objects.ObjectRef_1(1))"));
        }

        // The ids the build gives Values: the standard classes' and the declared classes'.
        private Dictionary<string, string> NamedIds()
        {
            var ids = new Dictionary<string, string>(compiled.Declarations.StandardClassIds, StringComparer.Ordinal);
            foreach (var entry in compiled.Ids)
            {
                ids[entry.Key] = entry.Value;
            }

            return ids;
        }

        // The table of the types' values appended to a script.
        private static string TypeValuesOf(string script)
        {
            var at = script.LastIndexOf("MoonwellTypeValues = {", StringComparison.Ordinal);
            Assert.True(at >= 0, "the script has no table of the types' values");
            return script.Substring(at);
        }

        // The number of a text of the destructable "Targeted As" field's choice (Targets): "tree", "debris".
        private int Targeted(string text)
        {
            return compiled.Standard.Fields("destructable").Single(field => field.Id == "btar").Choice!.Number(text);
        }

        // The table of the tree types appended to a script.
        private static string TreesOf(string script)
        {
            var at = script.LastIndexOf("MoonwellTrees = {", StringComparison.Ordinal);
            Assert.True(at >= 0, "the script has no table of the tree types");
            return script.Substring(at);
        }

        private static SimpleObjectModification WorldEditorObject(string oldId, string newId, params SimpleObjectDataModification[] modifications)
        {
            var one = new SimpleObjectModification { OldId = IdOf(oldId), NewId = newId.Length == 0 ? 0 : IdOf(newId) };
            one.Unk.Add(0);
            one.Modifications.AddRange(modifications);
            return one;
        }

        private static SimpleObjectDataModification Mod(string field, object value)
        {
            return new SimpleObjectDataModification { Id = IdOf(field), Type = value is int ? ObjectDataType.Int : ObjectDataType.String, Value = value };
        }

        private static int IdOf(string text)
        {
            return BitConverter.ToInt32(Encoding.ASCII.GetBytes(text));
        }

        private static void WriteUnits(string path, UnitObjectData data)
        {
            using var stream = File.Create(path);
            using var writer = new BinaryWriter(stream, Encoding.UTF8);
            writer.Write(data);
        }

        private static bool Truth(GameStandIn game, string chunk)
        {
            return (bool)game.Run(chunk)[0];
        }

        private static string Query(GameStandIn game, string chunk)
        {
            return Convert.ToString(game.Run(chunk)[0], CultureInfo.InvariantCulture)!;
        }

        /// <summary>The Objects fixture, copied and compiled to Lua with its objects' library, values and registry.</summary>
        public class CompiledObjects : IDisposable
        {
            private static readonly string[] Kinds = { "unit", "item", "destructable", "doodad", "ability", "buff", "upgrade" };

            private readonly TestFolders folders = new TestFolders();

            public CompiledObjects()
                : this("Objects")
            {
            }

            protected CompiledObjects(string fixture)
            {
                var folder = folders.TemporaryCopyOf(fixture);

                var project = MapProject.Find(folder);
                var buildLog = new StringWriter();
                string assembly;
                try
                {
                    assembly = DotnetBuild.Run(project, false, buildLog);
                }
                catch (BuildException failure)
                {
                    var lines = buildLog.ToString().Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0).ToList();
                    var errors = lines.Where(line => line.Contains(" error ", StringComparison.Ordinal)).Distinct().Take(20).ToList();
                    throw new BuildException(failure.Message + " (fixture " + fixture + ")" + Environment.NewLine + string.Join(Environment.NewLine, errors.Count > 0 ? errors : lines.TakeLast(30)));
                }

                Standard = StandardData.Read(Path.Combine(Path.GetDirectoryName(assembly)!, "Moonwell.Objects.dll"));
                var settings = MapSettingsReader.Read(assembly, project);
                var map = SourceMap.Open(project, settings, TextWriter.Null);
                Declarations = Build.Declarations.Read(assembly, project, Standard, null);
                var standardIds = new HashSet<string>();
                foreach (var kind in Kinds)
                {
                    standardIds.UnionWith(Standard.Ids(kind));
                }

                Ids = ObjectIds.Assign(Declarations.Objects, standardIds, new HashSet<string>());
                Registry = File.ReadAllText(RegistryWriter.Write(project, Declarations.Used, Declarations.Objects, Ids));
                Entry = File.ReadAllText(EntryWriter.Write(project, settings, true));
                Script = LuaCompiler.Compile(project, map, assembly, false, Declarations, Ids, Standard, null);
                Stubs = File.ReadAllText(Path.Combine(project.GeneratedFolder, "ObjectStubs.g.cs"));
                AssemblyPath = assembly;
                Source = File.ReadAllText(Path.Combine(folder, "Objects.cs"));
                Marked = File.ReadAllText(Path.Combine(project.BuildFolder, "marked", "Objects.cs"));
                ReleaseScript = LuaCompiler.Compile(project, SourceMap.Open(project, settings, TextWriter.Null), assembly, true, Declarations, Ids, Standard, null);
            }

            public StandardData Standard { get; }

            public DeclarationSet Declarations { get; }

            public IReadOnlyDictionary<string, string> Ids { get; }

            public string Registry { get; }

            public string Entry { get; }

            public string Script { get; }

            /// <summary>The stubs of the used classes CSharp.lua compiled.</summary>
            public string Stubs { get; }

            /// <summary>The map's built assembly.</summary>
            public string AssemblyPath { get; }

            /// <summary>The fixture's Objects.cs as written.</summary>
            public string Source { get; }

            /// <summary>Objects.cs as CSharp.lua compiled it: marked, with the classes that only declare as stubs.</summary>
            public string Marked { get; }

            /// <summary>The script of a release build, which has no comments.</summary>
            public string ReleaseScript { get; }

            /// <summary>The names in System.init's types list, in order.</summary>
            public List<string> InitTypes()
            {
                var start = Script.IndexOf("System.init({", StringComparison.Ordinal);
                var open = Script.IndexOf("types = {", start, StringComparison.Ordinal);
                var close = Script.IndexOf('}', open + "types = {".Length);
                return Regex.Matches(Script.Substring(open, close - open), "\"([^\"]+)\"").Select(match => match.Groups[1].Value).ToList();
            }

            /// <summary>The values table appended to a script.</summary>
            public static string ValuesOf(string script)
            {
                var at = script.LastIndexOf("MoonwellObjectValues = {", StringComparison.Ordinal);
                Assert.True(at >= 0, "the script has no values table");
                return script.Substring(at);
            }

            /// <summary>
            /// Loads the script with the game's globals stubbed, runs main (which defines the classes and starts the runtime), then runs the
            /// timers the start asked for once: the runtime's setup registers the objects and starts the game.
            /// </summary>
            public GameStandIn Start()
            {
                var game = new GameStandIn();
                game.Run("lines = {}; pending = {}");
                game.Give("TimerStart", "function(timer, timeout, periodic, callback) pending[#pending + 1] = callback end");
                game.Give("DisplayTextToPlayer", "function(p, x, y, text) lines[#lines + 1] = text end");
                game.Give("DisplayTimedTextToPlayer", "function(p, x, y, duration, text) lines[#lines + 1] = 'error: ' .. text end");
                game.Run(Script);
                game.Run("main()");
                game.Run("local due = pending; pending = {}; for i = 1, #due do due[i]() end");
                return game;
            }

            /// <summary>Starts the map and gives what it showed.</summary>
            public LuaRun Run()
            {
                using var game = Start();
                var count = Convert.ToInt32(game.Run("return #lines")[0], CultureInfo.InvariantCulture);
                var lines = new List<string>();
                for (var i = 1; i <= count; i++)
                {
                    lines.Add((string)game.Run($"return lines[{i}]")[0]);
                }

                return new LuaRun(lines.Where(line => !line.StartsWith("error: ", StringComparison.Ordinal)).ToList(), lines.Where(line => line.StartsWith("error: ", StringComparison.Ordinal)).ToList());
            }

            public void Dispose()
            {
                folders.Dispose();
            }
        }

        /// <summary>What a run of the map showed: its lines, and the errors the runtime reported.</summary>
        public sealed record LuaRun(IReadOnlyList<string> Lines, IReadOnlyList<string> Errors);
    }
}
