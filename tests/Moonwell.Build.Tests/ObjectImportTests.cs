using Moonwell.GameData;
using Moonwell.MapFiles;
using Moonwell.Tool;

namespace Moonwell.Build.Tests
{
    /// <summary><c>moonwell import</c>'s second half: an old map's object data as declared classes, which build back to the same fields (decision 257).</summary>
    [Collection("Builds 3")]
    public sealed class ObjectImportTests : IDisposable
    {
        private readonly TestFolders folders;

        public ObjectImportTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void each_object_becomes_a_class_whose_build_gives_its_fields_back()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                var captain = file.AddCustom("hfoo", "h000");
                captain.Set("unam", 0, 0, new FieldValue.Text("Captain of the |cffff0000Guard|r"));
                captain.Set("uhpm", 0, 0, new FieldValue.Int(900));
                captain.Set("udty", 0, 0, new FieldValue.Text("fort"));
                captain.Set("uabi", 0, 0, new FieldValue.Text("Adef,A000"));
                captain.Set("ua1g", 0, 0, new FieldValue.Text("ground,structure"));
                file.AddOriginal("hfoo").Set("uhpm", 0, 0, new FieldValue.Int(1000000));
            });
            Add(map, Kind.Ability, file =>
            {
                var blizzard = file.AddCustom("AHbz", "A000");
                blizzard.Set("anam", 0, 0, new FieldValue.Text("Big Storm"));
                blizzard.Set("Hbz2", 2, 2, new FieldValue.Real(45.5f));
                blizzard.Set("abuf", 1, 0, new FieldValue.Text(string.Empty));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: 3 of 3 objects are C# classes in Objects", log.ToString());
            Assert.False(File.Exists(Path.Combine(map, "war3map.w3u")));
            Assert.False(File.Exists(Path.Combine(map, "war3map.w3a")));
            var units = File.ReadAllText(Path.Combine(project, "Objects", "Units.cs"));
            Assert.Contains("    [ObjectId(\"h000\")]\n    public sealed class CaptainOfTheGuard : global::Moonwell.Objects.Human.Units.Footman", units);
            Assert.Contains("            Default.MaxLife = 900;", units);
            Assert.Contains("            Default.DefenseType = global::Moonwell.DefenseType.Fortified;", units);
            Assert.Contains("            Default.Abilities.Set<global::Moonwell.Objects.Human.Abilities.Defend, global::Sample.Objects.BigStorm>();", units);
            Assert.Contains("    [Replaces]\n    [BeyondLimits(\"MaxLife\")]\n    public sealed class Footman : global::Moonwell.Objects.Human.Units.Footman", units);
            var abilities = File.ReadAllText(Path.Combine(project, "Objects", "Abilities.cs"));
            Assert.Contains("            Default.Set(\"Hbz2\", 2, 45.5f);", abilities);
            Assert.Contains("            Default.Buffs.At(1).Clear();", abilities);

            Build(project);

            var built = Path.Combine(project, "build", "Sample");
            var captainBuilt = Entry(built, Kind.Unit, "h000");
            Assert.Equal(new FieldValue.Int(900), captainBuilt.Find("uhpm", 0)!.Value);
            Assert.Equal(new FieldValue.Text("fort"), captainBuilt.Find("udty", 0)!.Value);
            Assert.Equal(new FieldValue.Text("Adef,A000"), captainBuilt.Find("uabi", 0)!.Value);
            Assert.Equal(new FieldValue.Int(1000000), Entry(built, Kind.Unit, "hfoo").Find("uhpm", 0)!.Value);
            Assert.Equal(new FieldValue.Unreal(45.5f), Entry(built, Kind.Ability, "A000").Find("Hbz2", 2)!.Value);
        }

        [Fact]
        public void a_shop_selling_more_than_twelve_items_is_imported_with_beyond_limits_and_builds_with_all_of_them_in_order()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            var sold = "epah,I000,elae,eagt,eash,bspd,ebtf,afac,eame,I001,amrc,spsh,wild,ecav";
            Add(map, Kind.Item, file =>
            {
                file.AddCustom("ratc", "I000").Set("unam", 0, 0, new FieldValue.Text("Acorn"));
                file.AddCustom("stwp", "I001").Set("unam", 0, 0, new FieldValue.Text("Pebble"));
            });
            Add(map, Kind.Unit, file =>
            {
                var shop = file.AddCustom("ngme", "n000");
                shop.Set("unam", 0, 0, new FieldValue.Text("Long Shop"));
                shop.Set("usei", 0, 0, new FieldValue.Text(sold));
            });

            ObjectImport.Run(project, new StringWriter());

            var units = File.ReadAllText(Path.Combine(project, "Objects", "Units.cs")).Replace("\r\n", "\n");
            Assert.Contains("    [ObjectId(\"n000\")]\n    [BeyondLimits(\"Sells\")]\n    public sealed class LongShop : ", units);
            var order = System.Text.RegularExpressions.Regex.Matches(units, @"Sells\.(?:Set|Add)<([^>]+)>\(\);").SelectMany(match => match.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries)).ToList();
            Assert.Equal(14, order.Count);
            Assert.EndsWith(".Acorn", order[1]);
            Assert.EndsWith(".Pebble", order[9]);

            Build(project);

            var built = Entry(Path.Combine(project, "build", "Sample"), Kind.Unit, "n000");
            Assert.Equal(new FieldValue.Text(sold), built.Find("usei", 0)!.Value);
        }

        [Fact]
        public void an_object_with_a_field_the_classes_cannot_say_stays_in_the_files_with_one_naming_it()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                file.AddCustom("hfoo", "h000").Set("zzzz", 0, 0, new FieldValue.Text("x"));
                file.AddCustom("hfoo", "h001").Set("uhpm", 0, 0, new FieldValue.Int(500));
            });
            Add(map, Kind.Upgrade, file => file.AddCustom("Rhme", "R000").Set("greq", 1, 0, new FieldValue.Text("h000")));
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: kept h000 in the object files: Footman has no field zzzz", log.ToString());
            Assert.Contains("moonwell: 2 of 3 objects are C# classes in Objects", log.ToString());
            Assert.NotNull(Entry(map, Kind.Unit, "h000"));
            Assert.Null(EntryOrNull(map, Kind.Upgrade, "R000"));
            // An upgrade naming the kept object names it by its id, so it needs no file of its own.
            Assert.Contains("Default.Requires.At(1).Add(\"h000\");", File.ReadAllText(Path.Combine(project, "Objects", "Upgrades.cs")));
            Assert.Null(EntryOrNull(map, Kind.Unit, "h001"));

            Build(project);

            Assert.Equal(new FieldValue.Text("h000"), Entry(Path.Combine(project, "build", "Sample"), Kind.Upgrade, "R000").Find("greq", 1)!.Value);
        }

        [Fact]
        public void a_hero_with_a_changed_level_is_imported_as_a_set_of_ulev_and_builds()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                var hero = file.AddCustom("Hpal", "H000");
                hero.Set("unam", 0, 0, new FieldValue.Text("Veteran"));
                hero.Set("ulev", 0, 0, new FieldValue.Int(4));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: 1 of 1 objects are C# classes in Objects", log.ToString());
            var units = File.ReadAllText(Path.Combine(project, "Objects", "Units.cs"));
            Assert.Contains("Default.Set(\"ulev\", 4);", units);
            Assert.DoesNotContain("Level = 4;", units);

            Build(project);

            Assert.Equal(new FieldValue.Int(4), Entry(Path.Combine(project, "build", "Sample"), Kind.Unit, "H000").Find("ulev", 0)!.Value);
        }

        [Fact]
        public void the_objects_a_build_adds_to_a_map_are_skipped_and_counted()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                file.AddCustom("hfoo", "h000").Set("unam", 0, 0, new FieldValue.Text("Captain"));
                file.AddCustom("hfoo", "hMp0").Set("unam", 0, 0, new FieldValue.Text("Pathing helper"));
                file.AddCustom("hfoo", "hMpb").Set("unam", 0, 0, new FieldValue.Text("Pathing helper"));
                file.AddCustom("hfoo", "hMWd").Set("unam", 0, 0, new FieldValue.Text("Dummy (Moonwell)"));
            });
            Add(map, Kind.Ability, file =>
            {
                foreach (var id in new[] { "AMWf", "AMWd", "AMWa", "AMWs" })
                {
                    file.AddCustom("AHbz", id).Set("anam", 0, 0, new FieldValue.Text("Moonwell's"));
                }
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: 1 of 1 objects are C# classes in Objects", log.ToString());
            Assert.Contains("moonwell: skipped 7 objects Moonwell's build adds to a map (AMWa, AMWd, AMWf, AMWs, hMWd, hMp0, hMpb)", log.ToString());
            var units = File.ReadAllText(Path.Combine(project, "Objects", "Units.cs"));
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(units, "public sealed class"));
            Assert.False(File.Exists(Path.Combine(project, "Objects", "Abilities.cs")));
            Assert.False(File.Exists(Path.Combine(map, "war3map.w3a")));

            Build(project);
        }

        // J595: a buff's carrier has an id of its class's choosing, so it is known by its shape and its buff, and its id stays as the buff's Carrier.
        [Fact]
        public void a_buffs_carrier_ability_is_skipped_and_its_id_stays_the_carrier_of_the_buff()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Buff, file => file.AddCustom("Bbsk", "B006").Set("fnam", 0, 0, new FieldValue.Text("Rage")));
            Add(map, Kind.Ability, file => AddCarrier(file, "A0AA", "B006"));
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: 1 of 1 objects are C# classes in Objects", log.ToString());
            Assert.Contains("moonwell: skipped 1 buff carrier abilities (A0AA)", log.ToString());
            Assert.False(File.Exists(Path.Combine(project, "Objects", "Abilities.cs")));
            Assert.False(File.Exists(Path.Combine(map, "war3map.w3a")));
            Assert.Contains("Carrier = \"A0AA\"", File.ReadAllText(Path.Combine(project, "Objects", "Buffs.cs")));

            Build(project);

            var carrier = Entry(Path.Combine(project, "build", "Sample"), Kind.Ability, "A0AA");
            Assert.Equal("Aasl", carrier.BaseId);
            Assert.Equal(new FieldValue.Text("B006"), carrier.Find("abuf", 1)!.Value);
        }

        [Fact]
        public void an_ability_shaped_like_a_carrier_whose_buff_is_not_in_the_map_is_not_skipped()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Ability, file => AddCarrier(file, "A0AA", "B999"));
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.DoesNotContain("buff carrier", log.ToString());
        }

        private static void AddCarrier(ObjectFile file, string id, string buff)
        {
            var carrier = file.AddCustom("Aasl", id);
            carrier.Set("abuf", 1, 0, new FieldValue.Text(buff));
            carrier.Set("atar", 1, 0, new FieldValue.Text("self"));
            carrier.Set("aare", 1, 0, new FieldValue.Unreal(1f));
            carrier.Set("Slo1", 1, 0, new FieldValue.Unreal(0f));
        }

        [Fact]
        public void an_empty_choice_and_an_emptied_reference_come_across_as_none_and_clear_and_build_back_empty()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                var unit = file.AddCustom("hfoo", "h000");
                unit.Set("umvt", 0, 0, new FieldValue.Text(string.Empty));
                unit.Set("ua1w", 0, 0, new FieldValue.Text(string.Empty));
            });
            Add(map, Kind.Ability, file => file.AddCustom("AHwe", "A000").Set("Hwe1", 2, 0, new FieldValue.Text(string.Empty)));
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: 2 of 2 objects are C# classes in Objects", log.ToString());
            var units = File.ReadAllText(Path.Combine(project, "Objects", "Units.cs"));
            Assert.Contains("Type = global::Moonwell.Objects.MoveType.None;", units);
            Assert.Contains("Attack1WeaponType = global::Moonwell.Objects.WeaponType.None;", units);
            Assert.Contains("Default.SummonedUnitType[2].Clear();", File.ReadAllText(Path.Combine(project, "Objects", "Abilities.cs")));

            Build(project);

            var built = Path.Combine(project, "build", "Sample");
            Assert.Equal(new FieldValue.Text(string.Empty), Entry(built, Kind.Unit, "h000").Find("umvt", 0)!.Value);
            Assert.Equal(new FieldValue.Text(string.Empty), Entry(built, Kind.Unit, "h000").Find("ua1w", 0)!.Value);
            Assert.Equal(new FieldValue.Text(string.Empty), Entry(built, Kind.Ability, "A000").Find("Hwe1", 2)!.Value);
        }

        // Each of the three reasons a unit of an old map was left in war3map.w3u: an empty weapon sound, an empty name, a field the base has no member for.
        [Fact]
        public void a_unit_with_an_empty_weapon_sound_becomes_a_class_and_builds_back_the_empty_field()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                var unit = file.AddCustom("hfoo", "h000");
                unit.Set("unam", 0, 0, new FieldValue.Text("Wave One"));
                unit.Set("ucs2", 0, 0, new FieldValue.Text(string.Empty));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.True(log.ToString().Contains("moonwell: 1 of 1 objects are C# classes in Objects"), log.ToString());
            Assert.Null(EntryOrNull(map, Kind.Unit, "h000"));

            Build(project);

            Assert.Equal(new FieldValue.Text(string.Empty), Entry(Path.Combine(project, "build", "Sample"), Kind.Unit, "h000").Find("ucs2", 0)!.Value);
        }

        [Fact]
        public void a_unit_with_an_empty_name_becomes_a_class_and_builds_back_the_empty_name()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                var unit = file.AddCustom("hfoo", "h000");
                unit.Set("unam", 0, 0, new FieldValue.Text(string.Empty));
                unit.Set("uhpm", 0, 0, new FieldValue.Int(700));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.True(log.ToString().Contains("moonwell: 1 of 1 objects are C# classes in Objects"), log.ToString());
            Assert.Null(EntryOrNull(map, Kind.Unit, "h000"));

            Build(project);

            var built = Entry(Path.Combine(project, "build", "Sample"), Kind.Unit, "h000");
            Assert.Equal(new FieldValue.Text(string.Empty), SkinEntry(Path.Combine(project, "build", "Sample"), Kind.Unit, "h000").Find("unam", 0)!.Value);
            Assert.Equal(new FieldValue.Int(700), built.Find("uhpm", 0)!.Value);
        }

        [Fact]
        public void a_unit_with_a_field_its_base_has_no_member_for_becomes_a_class_and_builds_back_the_field()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                var unit = file.AddCustom("hfoo", "h000");
                unit.Set("unam", 0, 0, new FieldValue.Text("Wave Two"));
                unit.Set("uhhd", 0, 0, new FieldValue.Int(1));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.True(log.ToString().Contains("moonwell: 1 of 1 objects are C# classes in Objects"), log.ToString());
            Assert.Null(EntryOrNull(map, Kind.Unit, "h000"));

            Build(project);

            Assert.Equal(new FieldValue.Int(1), Entry(Path.Combine(project, "build", "Sample"), Kind.Unit, "h000").Find("uhhd", 0)!.Value);
        }

        [Fact]
        public void a_unit_with_all_three_reasons_and_an_ordinary_field_becomes_one_class_and_builds_back_every_field()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                var unit = file.AddCustom("hfoo", "h000");
                unit.Set("unam", 0, 0, new FieldValue.Text(string.Empty));
                unit.Set("ucs2", 0, 0, new FieldValue.Text(string.Empty));
                unit.Set("uhhd", 0, 0, new FieldValue.Int(1));
                unit.Set("uhpm", 0, 0, new FieldValue.Int(700));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.True(log.ToString().Contains("moonwell: 1 of 1 objects are C# classes in Objects"), log.ToString());
            Assert.Null(EntryOrNull(map, Kind.Unit, "h000"));
            var written = File.ReadAllText(Path.Combine(project, "Objects", "Units.cs"));
            Assert.Contains("Default.MaxLife = 700;", written);
            Assert.Contains("Default.Set(\"unam\", \"\"); // empty, the member refuses it", written);
            Assert.Contains("Default.Set(\"ucs2\", \"\"); // empty, the type cannot say it", written);
            Assert.Contains("Default.Set(\"uhhd\", true); // no member on Footman", written);

            Build(project);

            var built = Path.Combine(project, "build", "Sample");
            var main = Entry(built, Kind.Unit, "h000");
            Assert.Equal(new FieldValue.Text(string.Empty), SkinEntry(built, Kind.Unit, "h000").Find("unam", 0)!.Value);
            Assert.Equal(new FieldValue.Text(string.Empty), main.Find("ucs2", 0)!.Value);
            Assert.Equal(new FieldValue.Int(1), main.Find("uhhd", 0)!.Value);
            Assert.Equal(new FieldValue.Int(700), main.Find("uhpm", 0)!.Value);
        }

        [Fact]
        public void a_list_naming_an_object_with_no_class_names_it_by_its_id()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                file.AddCustom("hfoo", "h000").Set("zzzz", 0, 0, new FieldValue.Text("x"));
                file.AddCustom("hfoo", "h001").Set("uabi", 0, 0, new FieldValue.Text("Adef,h000"));
            });

            ObjectImport.Run(project, new StringWriter());

            var units = File.ReadAllText(Path.Combine(project, "Objects", "Units.cs"));
            Assert.Contains("Default.Abilities.Set<global::Moonwell.Objects.Human.Abilities.Defend>();\n            Default.Abilities.Add(\"h000\");", units.Replace("\r\n", "\n"));

            Build(project);

            Assert.Equal(new FieldValue.Text("Adef,h000"), Entry(Path.Combine(project, "build", "Sample"), Kind.Unit, "h001").Find("uabi", 0)!.Value);
        }

        [Fact]
        public void a_list_that_repeats_an_entry_keeps_the_repeat()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Item, file => file.AddCustom("ratc", "I000").Set("iabi", 0, 0, new FieldValue.Text("Adef,Adef,AHbz,Adef")));

            ObjectImport.Run(project, new StringWriter());

            var items = File.ReadAllText(Path.Combine(project, "Objects", "Items.cs")).Replace("\r\n", "\n");
            Assert.Contains("Default.Abilities.Clear();\n            Default.Abilities.Append<global::Moonwell.Objects.Human.Abilities.Defend>();", items);

            Build(project);

            Assert.Equal(new FieldValue.Text("Adef,Adef,AHbz,Adef"), Entry(Path.Combine(project, "build", "Sample"), Kind.Item, "I000").Find("iabi", 0)!.Value);
        }

        [Fact]
        public void a_list_of_each_level_is_imported_one_level_at_a_time()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Upgrade, file =>
            {
                var upgrade = file.AddCustom("Rhme", "R000");
                upgrade.Set("greq", 1, 0, new FieldValue.Text("hfoo"));
                upgrade.Set("greq", 2, 0, new FieldValue.Text("hkni"));
                upgrade.Set("greq", 3, 0, new FieldValue.Text("hfoo,hkni"));
            });

            ObjectImport.Run(project, new StringWriter());

            var upgrades = File.ReadAllText(Path.Combine(project, "Objects", "Upgrades.cs")).Replace("\r\n", "\n");
            Assert.Contains("Default.Requires.At(1).Set<global::Moonwell.Objects.Human.Units.Footman>();", upgrades);
            Assert.Contains("Default.Requires.At(2).Set<global::Moonwell.Objects.Human.Units.Knight>();", upgrades);

            Build(project);

            var built = Entry(Path.Combine(project, "build", "Sample"), Kind.Upgrade, "R000");
            Assert.Equal(new FieldValue.Text("hfoo"), built.Find("greq", 1)!.Value);
            Assert.Equal(new FieldValue.Text("hkni"), built.Find("greq", 2)!.Value);
            Assert.Equal(new FieldValue.Text("hfoo,hkni"), built.Find("greq", 3)!.Value);
        }

        [Fact]
        public void a_map_with_tables_of_its_own_is_said_to_be_slk_optimised_in_one_note_for_the_objects_whose_base_is_none_of_the_games()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Directory.CreateDirectory(Path.Combine(map, "Units"));
            File.WriteAllText(Path.Combine(map, "Units", "UnitData.slk"), "ID;P\n");
            Add(map, Kind.Unit, file =>
            {
                file.AddCustom("h07W", "h000").Set("uhpm", 0, 0, new FieldValue.Int(500));
                file.AddCustom("h07W", "h001").Set("uhpm", 0, 0, new FieldValue.Int(600));
                file.AddCustom("hfoo", "h002").Set("uhpm", 0, 0, new FieldValue.Int(700));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            var told = log.ToString();
            Assert.Contains("moonwell: the map is SLK-optimised: it replaces Units\\UnitData.slk", told);
            Assert.Contains("Import does not read the tables, so 2 objects whose base is none of the game's stay in the object files", told);
            Assert.DoesNotContain("kept h000", told);
            Assert.Contains("moonwell: 1 of 3 objects are C# classes in Objects", told);
        }

        [Fact]
        public void a_reference_naming_no_object_warns_with_the_object_the_field_and_the_id_and_the_object_stays_in_the_files()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Ability, file =>
            {
                file.AddCustom("AHbz", "A0IL").Set("abuf", 1, 0, new FieldValue.Text("B031"));
                file.AddCustom("AHbz", "A000").Set("anam", 0, 0, new FieldValue.Text("Fine"));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            var told = log.ToString();
            Assert.Contains("moonwell: kept A0IL in the object files: its field abuf names B031, which no object has", told);
            Assert.Contains("moonwell: warning: A0IL (", told);
            Assert.Contains(") has abuf naming B031, which no object of the map or of the game has", told);
            Assert.NotNull(Entry(map, Kind.Ability, "A0IL"));
            Assert.Null(EntryOrNull(map, Kind.Ability, "A000"));
        }

        [Fact]
        public void a_reference_of_each_level_is_imported_one_level_at_a_time()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Ability, file =>
            {
                var elemental = file.AddCustom("AHwe", "A000");
                elemental.Set("Hwe1", 2, 0, new FieldValue.Text("hfoo"));
            });

            ObjectImport.Run(project, new StringWriter());

            var abilities = File.ReadAllText(Path.Combine(project, "Objects", "Abilities.cs"));
            Assert.Contains("            Default.SummonedUnitType[2].Set<global::Moonwell.Objects.Human.Units.Footman>();", abilities);

            Build(project);

            Assert.Equal(new FieldValue.Text("hfoo"), Entry(Path.Combine(project, "build", "Sample"), Kind.Ability, "A000").Find("Hwe1", 2)!.Value);
        }

        [Fact]
        public void a_new_buff_with_a_comma_in_its_inherited_extended_tooltip_gets_the_text_the_game_shows()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Buff, file =>
            {
                file.AddCustom("Bbsk", "B006").Set("fnam", 0, 0, new FieldValue.Text("Rage"));
                var own = file.AddCustom("Bbsk", "B007");
                own.Set("fnam", 0, 0, new FieldValue.Text("Fury"));
                own.Set("fube", 0, 0, new FieldValue.Text("Fast, strong"));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: 2 of 2 objects are C# classes in Objects", log.ToString());
            var buffs = File.ReadAllText(Path.Combine(project, "Objects", "Buffs.cs"));
            Assert.Contains("TooltipExtended = \"This unit is Berserk; it will deal more damage\";", buffs);
            Assert.Contains("TooltipExtended = \"Fast\";", buffs);

            Build(project);

            var built = Path.Combine(project, "build", "Sample");
            Assert.Equal(new FieldValue.Text("This unit is Berserk; it will deal more damage"), SkinEntry(built, Kind.Buff, "B006").Find("fube", 0)!.Value);
        }

        [Fact]
        public void an_id_added_to_a_name_another_class_took_is_a_valid_identifier_and_stays_unique()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Ability, file =>
            {
                foreach (var id in new[] { "A000", "A0-1", "AM0{", "AM0}" })
                {
                    file.AddCustom("AHbz", id).Set("anam", 0, 0, new FieldValue.Text("Blink"));
                }
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: 4 of 4 objects are C# classes in Objects", log.ToString());
            var abilities = File.ReadAllText(Path.Combine(project, "Objects", "Abilities.cs"));
            Assert.Contains("public sealed class Blink :", abilities);
            Assert.Contains("public sealed class BlinkA0_1 :", abilities);
            Assert.Contains("public sealed class BlinkAM0_ :", abilities);
            Assert.Contains("public sealed class BlinkAM0_2 :", abilities);

            Build(project);
        }

        [Fact]
        public void a_negative_duration_comes_across_as_a_class_under_beyond_limits()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Ability, file =>
            {
                var invisible = file.AddCustom("Apiv", "AM08");
                invisible.Set("adur", 1, 0, new FieldValue.Unreal(-1));
                invisible.Set("ahdu", 1, 0, new FieldValue.Unreal(-1));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.DoesNotContain("kept AM08", log.ToString());
            Assert.Contains("[BeyondLimits(", File.ReadAllText(Path.Combine(project, "Objects", "Abilities.cs")));

            Build(project);
        }

        [Fact]
        public void an_object_with_a_value_the_build_refuses_even_with_beyond_limits_stays_in_the_files_with_the_classes_naming_it()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Ability, file =>
            {
                file.AddCustom("Asal", "Asa2").Set("arqa", 0, 0, new FieldValue.Text("one,two"));
                file.AddCustom("Apiv", "A001").Set("anam", 0, 0, new FieldValue.Text("Fine"));
            });
            Add(map, Kind.Unit, file => file.AddCustom("hfoo", "h000").Set("uabi", 0, 0, new FieldValue.Text("A001")));
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            var told = log.ToString();
            Assert.Contains("moonwell: kept Asa2 in the object files: its field arqa holds \"one,two\", and the build allows only numbers separated by commas", told);
            Assert.Matches("moonwell: [0-9] of 3 objects are C# classes in Objects", told);
            Assert.NotNull(Entry(map, Kind.Ability, "Asa2"));

            Build(project);
        }

        [Fact]
        public void a_hero_with_no_starting_mana_and_one_intelligence_builds_with_the_mana_it_had()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                var hero = file.AddCustom("Hpal", "H000");
                hero.Set("umpm", 0, 0, new FieldValue.Int(0));
                hero.Set("umpi", 0, 0, new FieldValue.Int(0));
                hero.Set("uint", 0, 0, new FieldValue.Int(1));
                hero.Set("uhpm", 0, 0, new FieldValue.Int(500));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: 1 of 1 objects are C# classes in Objects", log.ToString());

            Build(project);

            var built = Entry(Path.Combine(project, "build", "Sample"), Kind.Unit, "H000");
            Assert.True(built.Find("umpm", 0) is null or { Value: FieldValue.Int { Value: 0 } });
            Assert.Equal(new FieldValue.Int(500), built.Find("uhpm", 0)!.Value);
        }

        [Theory]
        [InlineData(500, 250)]
        [InlineData(50, 200)]
        public void a_hero_starts_with_no_more_mana_than_its_most_in_its_class_and_after_a_build(int starting, int expected)
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Unit, file =>
            {
                var hero = file.AddCustom("Hpal", "H000");
                hero.Set("uint", 0, 0, new FieldValue.Int(10));
                hero.Set("umpm", 0, 0, new FieldValue.Int(100));
                hero.Set("umpi", 0, 0, new FieldValue.Int(starting));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("moonwell: 1 of 1 objects are C# classes in Objects", log.ToString());
            var units = File.ReadAllText(Path.Combine(project, "Objects", "Units.cs"));
            Assert.Contains("MaxMana = 250;", units);
            Assert.Contains($"Mana = {expected};", units);

            Build(project);

            var built = Entry(Path.Combine(project, "build", "Sample"), Kind.Unit, "H000");
            Assert.Equal(new FieldValue.Int(100), built.Find("umpm", 0)!.Value);
            // A base equal to the standard's own is left out of the file.
            var base_ = built.Find("umpi", 0);
            Assert.True(base_ is null || base_.Value.Equals(new FieldValue.Int(expected - 150)));
        }

        [Fact]
        public void a_field_whose_id_has_three_characters_is_found_and_builds_back_with_its_value()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Ability, file =>
            {
                // An object file holds a three-character id followed by a NUL byte.
                var curse = file.AddCustom("Acrs", "A01G");
                curse.Set("anam", 0, 0, new FieldValue.Text("Wide Curse"));
                curse.Set("Crs\0", 1, 1, new FieldValue.Unreal(0.5f));
            });
            Add(map, Kind.Unit, file => file.AddCustom("hfoo", "h000").Set("uabi", 0, 0, new FieldValue.Text("Adef,A01G")));
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.DoesNotContain('\0', log.ToString());
            Assert.Contains("moonwell: 2 of 2 objects are C# classes in Objects", log.ToString());
            Assert.Contains("Default.Set(\"Crs\", 1, 0.5f);", File.ReadAllText(Path.Combine(project, "Objects", "Abilities.cs")));

            Build(project);

            var built = Entry(Path.Combine(project, "build", "Sample"), Kind.Ability, "A01G").Find("Crs\0", 1)!;
            Assert.Equal(new FieldValue.Unreal(0.5f), built.Value);
            Assert.Equal(1, built.Pointer);
        }

        [Fact]
        public void a_note_for_a_three_character_field_that_does_not_exist_shows_no_nul()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Ability, file => file.AddCustom("Acrs", "A01G").Set("Zzz\0", 1, 0, new FieldValue.Int(1)));
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            Assert.Contains("Curse has no field Zzz", log.ToString());
            Assert.DoesNotContain('\0', log.ToString());
        }

        // J516: a standard buff with no standard class (Batp, BUhf) in a changed standard ability's abuf is not dropped: the object stays in the object files.
        [Fact]
        public void a_standard_buff_with_no_class_in_a_changed_standard_abilitys_buffs_keeps_the_object_in_the_files()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            Add(map, Kind.Ability, file =>
            {
                file.AddOriginal("Aatp").Set("abuf", 1, 0, new FieldValue.Text("Batp,BUhf"));
                file.AddOriginal("Auuf").Set("abuf", 1, 0, new FieldValue.Text("BUhf,Batp"));
            });
            var log = new StringWriter();

            ObjectImport.Run(project, log);

            var told = log.ToString();
            Assert.Contains("moonwell: kept Aatp in the object files: its field abuf names Batp, which no object has", told);
            Assert.Contains("moonwell: kept Auuf in the object files: its field abuf names BUhf, which no object has", told);
            Assert.Contains("moonwell: 0 of 2 objects are C# classes in Objects", told);
            Assert.Equal(new FieldValue.Text("Batp,BUhf"), Entry(map, Kind.Ability, "Aatp").Find("abuf", 1)!.Value);
            Assert.Equal(new FieldValue.Text("BUhf,Batp"), Entry(map, Kind.Ability, "Auuf").Find("abuf", 1)!.Value);
        }

        // The Sample without its own object classes, so the ids and names are the test's alone.
        private string Project()
        {
            var project = folders.TemporaryCopyOf("Sample");
            File.Delete(Path.Combine(project, "Objects.cs"));
            return project;
        }

        private static void Add(string map, Kind kind, Action<ObjectFile> fill)
        {
            var path = Path.Combine(map, Kinds.MainName(kind));
            var table = SourceObjectFile.Read(path, kind);
            fill(table.File);
            table.Write(path);
        }

        // An object's half in the skin file, where its texts and art are.
        private static ObjectEntry SkinEntry(string folder, Kind kind, string id)
        {
            var file = ObjectFile.ReadLenient(kind, File.ReadAllBytes(Path.Combine(folder, Kinds.SkinName(kind))), Kinds.SkinName(kind));
            return file.Custom.Concat(file.Original).First(entry => SourceObjectFile.IdOf(entry) == id);
        }

        private static ObjectEntry Entry(string folder, Kind kind, string id) => EntryOrNull(folder, kind, id) ?? throw new InvalidOperationException($"no {id} in {folder}");

        private static ObjectEntry? EntryOrNull(string folder, Kind kind, string id)
        {
            var path = Path.Combine(folder, Kinds.MainName(kind));
            if (!File.Exists(path))
            {
                return null;
            }

            var file = ObjectFile.ReadLenient(kind, File.ReadAllBytes(path));
            return file.Custom.Concat(file.Original).FirstOrDefault(entry => SourceObjectFile.IdOf(entry) == id);
        }

        private static void Build(string project)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);
        }
    }
}
