using Xunit;

namespace Moonwell.Build.Tests
{
    [Collection("Builds 2")]
    public sealed class DeclarationsTests : IClassFixture<DeclarationsTests.BuiltObjects>
    {
        private readonly BuiltObjects built;

        public DeclarationsTests(BuiltObjects built)
        {
            this.built = built;
        }

        [Fact]
        public void reads_the_carrier_of_a_buff()
        {
            var burn = Find(built.Read(null).Objects, "Objects.Burn");

            Assert.Equal("B001", burn.PinnedId);
            Assert.Equal("A005", burn.CarrierId);
        }

        [Fact]
        public void reads_arthas()
        {
            var arthas = Find(built.Read(null).Objects, "Objects.Arthas");

            Assert.Equal("hero", arthas.Kind);
            Assert.Equal("Hpal", arthas.StandardRoot);
            Assert.False(arthas.Replaces);
            Assert.Equal("H001", arthas.PinnedId);
            Assert.Null(arthas.CarrierId);
            Assert.Equal(new[] { "uabi", "ugol", "uhab", "uhpm", "unam" }, arthas.Changed.Keys);
            Assert.Equal("Arthas", arthas.Changed["unam"]);
            // MaxLife = MaxLife * 2 doubles the Paladin's total, its base and its strength's life; the base field is the total less what its strength gives.
            var strength = BaseInt("Hpal", "ustr") * 25;
            Assert.Equal((2 * (BaseInt("Hpal", "uhpm") + strength)) - strength, arthas.Changed["uhpm"]);
            Assert.Equal(2 * BaseInt("Hpal", "ugol"), arthas.Changed["ugol"]);
            Assert.Equal(
                new[] { "Moonwell.Objects.Other.Abilities.Inventory", "Objects.Firebolt" },
                Assert.IsAssignableFrom<IReadOnlyList<string>>(arthas.Changed["uabi"]));
            // The Paladin's hero abilities without the one Arthas removed; it stands in the standard list before.
            var heroAbilities = Assert.IsAssignableFrom<IReadOnlyList<string>>(arthas.Changed["uhab"]);
            Assert.Equal(
                new[]
                {
                    "Moonwell.Objects.Human.Abilities.HolyLight",
                    "Moonwell.Objects.Human.Abilities.DivineShield",
                    "Moonwell.Objects.Human.Abilities.Resurrection",
                },
                heroAbilities);
            Assert.Equal(
                new[]
                {
                    "Moonwell.Objects.Human.Abilities.DivineShield",
                    "Moonwell.Objects.Human.Abilities.HolyLight",
                    "Moonwell.Objects.Human.Abilities.Resurrection",
                    "Moonwell.Objects.Other.Abilities.Inventory",
                    "Objects.Firebolt",
                },
                arthas.References);
        }

        [Fact]
        public void contains_and_add_see_the_standard_list()
        {
            var duelist = Find(built.Read(null).Objects, "Objects.Duelist");

            // Contains<Defend> was true in the constructor; Footman's list is Defend and Aihn, then Firebolt (added in a lambda).
            Assert.Equal("Defender", duelist.Changed["unam"]);
            var abilities = Assert.IsAssignableFrom<IReadOnlyList<string>>(duelist.Changed["uabi"]);
            Assert.Equal(3, abilities.Count);
            Assert.Equal("Moonwell.Objects.Human.Abilities.Defend", abilities[0]);
            Assert.Equal("Objects.Firebolt", abilities[2]);
        }

        [Fact]
        public void a_reference_and_a_bool_are_read()
        {
            var duelist = Find(built.Read(null).Objects, "Objects.Duelist");

            Assert.Equal("Objects.Firebolt", duelist.Changed["udaa"]);
            Assert.Equal(true, duelist.Changed["ubdg"]);
            Assert.Contains("Objects.Firebolt", duelist.References);
        }

        [Fact]
        public void a_reference_of_each_level()
        {
            var elemental = Find(built.Read(null).Objects, "Objects.Elemental");

            Assert.Equal("ability", elemental.Kind);
            Assert.Equal("AHwe", elemental.StandardRoot);
            // Level 2 keeps the standard object's elemental.
            Assert.Equal(new[] { "Hwe1:1", "Hwe1:3" }, elemental.Changed.Keys);
            Assert.All(elemental.Changed.Values, value => Assert.Equal("Objects.Arthas", value));
            Assert.Equal(new[] { "Objects.Arthas" }, elemental.References);
        }

        [Fact]
        public void a_reference_set_for_every_level_is_set_at_each_level_of_the_count_put_after_it()
        {
            var horde = Find(built.Read(null).Objects, "Objects.Horde");

            // The count is put after the call: level 4 is past the standard object's 3. A level put by itself after the call wins.
            Assert.Equal(new[] { "Hwe1:1", "Hwe1:2", "Hwe1:3", "Hwe1:4" }, horde.Changed.Keys.Where(key => key.StartsWith("Hwe1:", StringComparison.Ordinal)));
            Assert.Equal(new object?[] { "Objects.Arthas", "Objects.Mage", "Objects.Arthas", "Objects.Arthas" }, horde.Changed.Where(one => one.Key.StartsWith("Hwe1:", StringComparison.Ordinal)).Select(one => one.Value));
            Assert.Equal(new[] { "Objects.Arthas", "Objects.Mage" }, horde.References.OrderBy(name => name, StringComparer.Ordinal));
        }

        [Fact]
        public void a_reference_set_for_every_level_is_set_at_each_level_of_the_count_put_before_it()
        {
            var legion = Find(built.Read(null).Objects, "Objects.Legion");

            Assert.Equal(new[] { "Hwe1:1", "Hwe1:2", "Hwe1:3", "Hwe1:4", "Hwe1:5" }, legion.Changed.Keys.Where(key => key.StartsWith("Hwe1:", StringComparison.Ordinal)));
            Assert.All(legion.Changed.Where(one => one.Key.StartsWith("Hwe1:", StringComparison.Ordinal)), one => Assert.Equal("Objects.Arthas", one.Value));
            Assert.Equal(new[] { "Objects.Arthas" }, legion.References);
        }

        [Fact]
        public void a_list_of_each_level_is_one_list()
        {
            var portal = Find(built.Read(null).Objects, "Objects.Portal");

            Assert.Equal(new[] { "Ndp1:1", "Ndp1:2", "Ndp1:3" }, portal.Changed.Keys);
            foreach (var value in portal.Changed.Values)
            {
                var list = Assert.IsAssignableFrom<IReadOnlyList<string>>(value);
                Assert.Equal(3, list.Count);
                Assert.Equal("Objects.Arthas", list[2]);
                Assert.Equal(portal.Changed["Ndp1:1"], value);
            }
        }

        [Fact]
        public void a_level_put_by_itself_wins_over_the_whole_field()
        {
            var tuned = Find(built.Read(null).Objects, "Objects.Tuned");

            Assert.Equal(100f, tuned.Changed["Htb1:1"]);
            Assert.Equal(250f, tuned.Changed["Htb1:2"]);
            Assert.Equal(300f, tuned.Changed["Htb1:3"]);
        }

        [Fact]
        public void unset_field_reads_chosen_set()
        {
            // Hpal's gold cost is 400 in the base tables and 500 in melee_v0.
            Assert.Equal("500", built.Standard.Value("Hpal", "ugol", 0, "melee_v0"));

            var arthas = Find(built.Read("melee_v0").Objects, "Objects.Arthas");

            Assert.Equal(1000, arthas.Changed["ugol"]);
            // The Paladin's base life (100) and strength (22) are the same in melee_v0: his total is 650, doubled 1300, less 550.
            Assert.Equal(750, arthas.Changed["uhpm"]);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("melee_v0")]
        [InlineData("custom_v0")]
        [InlineData("custom_v1")]
        public void what_a_standard_class_sets_is_no_change_under_any_set(string? set)
        {
            // The Paladin's and the Immolation's constructors set the base tables' values; the sets differ from them
            // (the Paladin's speed is 270 in melee_v0, 300 in the base tables), and none of it is the map's change.
            var objects = built.Read(set).Objects;

            Assert.Equal(new[] { "uabi", "ugol", "uhab", "uhpm", "unam" }, Find(objects, "Objects.Arthas").Changed.Keys);
            Assert.Equal(new[] { "fnam" }, Find(objects, "Objects.Burn").Changed.Keys);
            Assert.Equal(new[] { "bhps", "bnam" }, Find(objects, "Objects.Gate").Changed.Keys);
        }

        [Fact]
        public void a_standard_value_outside_world_editors_limits_builds()
        {
            // The Demonic Gate's build time is 0 in the base tables, which its constructor sets; World Editor allows 1 to 298.
            Assert.Equal("0", built.Standard.Value("ATg1", "bbut", 0, null));

            var gate = Find(built.Read(null).Objects, "Objects.Gate");

            Assert.Equal("Gate", gate.Changed["bnam"]);
        }

        [Fact]
        public void chain_merges()
        {
            var arthas = Find(built.Read(null).Objects, "Objects.Arthas");
            var dark = Find(built.Read(null).Objects, "Objects.DarkArthas");

            Assert.Equal("Hpal", dark.StandardRoot);
            Assert.Equal("hero", dark.Kind);
            Assert.Equal("Dark Arthas", dark.Changed["unam"]);
            foreach (var key in new[] { "uabi", "ugol", "uhpm" })
            {
                Assert.Equal(arthas.Changed[key], dark.Changed[key]);
            }

            Assert.Equal(arthas.Changed.Keys, dark.Changed.Keys);
        }

        [Fact]
        public void per_level_values()
        {
            var firebolt = Find(built.Read(null).Objects, "Objects.Firebolt");

            Assert.Equal("ability", firebolt.Kind);
            Assert.Equal("AHtb", firebolt.StandardRoot);
            // Every level of a changed field is there, though level 1 and 2 equal the standard ones.
            Assert.Equal(100f, firebolt.Changed["Htb1:1"]);
            Assert.Equal(200f, firebolt.Changed["Htb1:2"]);
            Assert.Equal(300f, firebolt.Changed["Htb1:3"]);
            Assert.DoesNotContain("Htb1:4", firebolt.Changed.Keys);
            Assert.Equal("Firebolt", firebolt.Changed["anam"]);
            Assert.Equal("Deals 100 damage", firebolt.Changed["atp1:1"]);
            Assert.Equal("Deals 200 damage", firebolt.Changed["atp1:2"]);
            Assert.Equal("Deals 300 damage", firebolt.Changed["atp1:3"]);
        }

        [Fact]
        public void plain_buff_has_no_object()
        {
            var declared = built.Read(null).Objects;

            Assert.DoesNotContain(declared, one => one.ClassName == "Objects.Smoke");
            var burn = Find(declared, "Objects.Burn");
            Assert.Equal("buff", burn.Kind);
            Assert.Equal("BEim", burn.StandardRoot);
            Assert.Equal(new[] { "fnam" }, burn.Changed.Keys);
            Assert.Equal("Burn", burn.Changed["fnam"]);
        }

        [Fact]
        public void replaces_is_marked()
        {
            var declared = built.Read(null).Objects;

            var strong = Find(declared, "Objects.StrongFootman");
            Assert.True(strong.Replaces);
            Assert.Equal("unit", strong.Kind);
            Assert.Equal("hfoo", strong.StandardRoot);
            Assert.Equal(600, strong.Changed["uhpm"]);
            Assert.Single(declared, one => one.Replaces);
        }

        [Theory]
        [InlineData("Objects.Claws", "item", "ratf", "igol", 900)]
        [InlineData("Objects.Gate", "destructable", "ATg1", "bnam", "Gate")]
        [InlineData("Objects.Rock", "doodad", "BRrk", "dnam", "Rock")]
        [InlineData("Objects.Forge", "upgrade", "Rhme", "gnam:3", "Forge 3")]
        public void every_kind_is_read(string className, string kind, string root, string field, object value)
        {
            var declared = Find(built.Read(null).Objects, className);

            Assert.Equal(kind, declared.Kind);
            Assert.Equal(root, declared.StandardRoot);
            Assert.Equal(value, declared.Changed[field]);
        }

        [Fact]
        public void a_choice_is_kept_as_its_number_and_one_the_same_as_the_standard_is_not()
        {
            var objects = built.Read(null).Objects;

            var mage = Find(objects, "Objects.Mage");
            Assert.Equal(6, mage.Changed["ua1t"]);
            Assert.Equal(1 | 32, mage.Changed["ua1g"]);
            Assert.Equal(1, mage.Changed["udea"]);
            // The footman moves on foot and is targeted as ground: the mage's same choices are not changes.
            Assert.False(mage.Changed.ContainsKey("umvt"));
            Assert.False(mage.Changed.ContainsKey("utar"));

            var zap = Find(objects, "Objects.Zap");
            Assert.Equal(new object?[] { 1 | 32, 64, 64 | 1048576 }, new[] { zap.Changed["atar:1"], zap.Changed["atar:2"], zap.Changed["atar:3"] });
        }

        [Fact]
        public void ordered_by_class_name()
        {
            var names = built.Read(null).Objects.Select(one => one.ClassName).ToList();

            Assert.Equal(
                new[]
                {
                    "Objects.Arthas", "Objects.Burn", "Objects.Claws", "Objects.DarkArthas", "Objects.Drilled", "Objects.Duelist",
                    "Objects.Elemental", "Objects.Firebolt", "Objects.Flask", "Objects.Forge", "Objects.Gate", "Objects.Horde", "Objects.Legion", "Objects.Mage", "Objects.Portal",
                    "Objects.Recruiter", "Objects.Rock", "Objects.Sentinel", "Objects.Steady", "Objects.StrongFootman", "Objects.Tuned", "Objects.Veteran", "Objects.Zap",
                },
                names);
        }

        [Fact]
        public void standard_classes_named_by_lists_and_references_have_their_ids()
        {
            var ids = built.Read(null).StandardClassIds;

            Assert.Equal("AHhb", ids["Moonwell.Objects.Human.Abilities.HolyLight"]);
            Assert.Equal("AHds", ids["Moonwell.Objects.Human.Abilities.DivineShield"]);
            Assert.Equal("Adef", ids["Moonwell.Objects.Human.Abilities.Defend"]);
            Assert.DoesNotContain("Objects.Firebolt", ids.Keys);
            Assert.DoesNotContain("Moonwell.Objects.Human.Units.Paladin", ids.Keys);
        }

        [Fact]
        public void map_without_objects_declares_none()
        {
            var project = MapProject.Find(TestFolders.Fixture("CallsGame"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            Assert.Empty(Declarations.Read(assembly, project, built.Standard, null).Objects);
        }

        [Fact]
        public void standard_value_is_the_sets_else_the_base()
        {
            var standard = built.Standard;

            Assert.Equal("400", standard.Value("Hpal", "ugol", 0, null));
            Assert.Equal("500", standard.Value("Hpal", "ugol", 0, "melee_v0"));
            Assert.Equal("425", standard.Value("Hpal", "ugol", 0, "custom_v1"));
            // A set the object does not change reads the base.
            Assert.Equal("100", standard.Value("Hpal", "uhpm", 0, "melee_v0"));
            // The empty text in a set is a key that set has no value for, though the base has one.
            Assert.Equal("0", standard.Value("Hpal", "ua2b", 0, null));
            Assert.Null(standard.Value("Hpal", "ua2b", 0, "custom_v0"));
            Assert.Equal("225", standard.Value("AHtb", "Htb1", 2, "melee_v0"));
            Assert.Equal("100", standard.Value("AHtb", "Htb1", 1, "melee_v0"));
            Assert.Null(standard.Value("nope", "uhpm", 0, null));
        }

        [Fact]
        public void a_level_past_the_last_the_tables_hold_reads_the_last_levels_value()
        {
            // The tables hold Storm Bolt's damage to level 6; the game reads the last level's value at every level past it (seen 12-02).
            var standard = built.Standard;

            var last = standard.Value("AHtb", "Htb1", 6, "melee_v0");
            Assert.NotNull(last);
            Assert.Equal(last, standard.Value("AHtb", "Htb1", 7, "melee_v0"));
            Assert.Equal(last, standard.Value("AHtb", "Htb1", 100, "melee_v0"));
            Assert.Equal(standard.Value("AHtb", "Htb1", 6, null), standard.Value("AHtb", "Htb1", 100, null));
            Assert.Null(standard.Value("AHtb", "Htb2", 100, null));
        }

        [Theory]
        [InlineData(2, 2, "400")]
        [InlineData(0, 2, "400")]
        [InlineData(0, 1, "425")]
        [InlineData(1, 1, "425")]
        [InlineData(2, 1, "400")]
        [InlineData(2, 0, "500")]
        public void game_data_option_decides_the_tables_values_come_from(int dataSet, int dataVersion, string gold)
        {
            // Hpal's gold cost is 400 in the base tables, 425 in custom_v1 and 500 in melee_v0.
            var data = GameData.Of(dataSet, dataVersion);

            Assert.Equal(gold, built.Standard.Value("Hpal", "ugol", 0, data.ValueSet));
        }

        [Fact]
        public void melee_with_frozen_throne_has_base_values_and_the_objects_of_custom_v1()
        {
            var data = GameData.Of(2, 1);

            // Eevi (Illidan) is in custom_v1 and the base tables, not in melee_v0; the spur is in neither custom_v1 nor the base tables.
            // The Forsaken Apothecary (fapo) is in the base tables only, which tells custom_v1 apart from the base.
            Assert.False(built.Standard.IsMissing("Eevi", data.ExistenceSet));
            Assert.True(built.Standard.IsMissing("spur", data.ExistenceSet));
            Assert.True(built.Standard.IsMissing("fapo", data.ExistenceSet));
            Assert.False(built.Standard.IsMissing("fapo", null));
            Assert.Equal("400", built.Standard.Value("Hpal", "ugol", 0, data.ValueSet));
            Assert.True(built.Standard.IsMissing("Eevi", GameData.Of(2, 0).ExistenceSet));
            Assert.False(built.Standard.IsMissing("spur", GameData.Of(2, 0).ExistenceSet));
        }

        [Fact]
        public void standard_fields_and_ids_by_kind()
        {
            var standard = built.Standard;

            Assert.Equal(standard.Fields("unit"), standard.Fields("hero"));
            Assert.Contains(new StandardData.ObjectField("Htb1", "float", true, 1, false, "unreal"), standard.Fields("ability"));
            var attack = standard.Fields("unit").Single(field => field.Id == "ua1t");
            Assert.Equal("choice", attack.Type);
            Assert.Equal("AttackType", attack.Choice!.Name);
            Assert.False(attack.Choice.Flags);
            Assert.Equal(new[] { "unknown", "normal", "pierce", "siege", "spells", "chaos", "magic", "hero" }, attack.Choice.Members.Select(member => member.Text));
            var targets = standard.Fields("ability").Single(field => field.Id == "atar").Choice!;
            Assert.True(targets.Flags);
            Assert.Equal(new[] { "alive", "aliv" }, targets.Members.Where(member => member.Number == 2).Select(member => new[] { member.Text }.Concat(member.Alternates)).Single());
            Assert.Contains("Hpal", standard.Ids("hero"));
            Assert.Contains("AHtb", standard.Ids("ability"));
            Assert.DoesNotContain("AHtb", standard.Ids("unit"));
        }

        [Theory]
        [InlineData("unit", "ua1t", "magic", 6)]
        [InlineData("unit", "ua1t", "MAGIC", 6)]
        [InlineData("unit", "ua1t", " hero ", 7)]
        [InlineData("unit", "ua1t", "3", 3)]
        [InlineData("unit", "ua1t", "nonsense", 0)]
        [InlineData("unit", "ua1t", null, 0)]
        [InlineData("unit", "ua1g", "air,enemies", 1 | 32)]
        [InlineData("unit", "ua1g", "aliv", 2)]
        [InlineData("unit", "ua1g", "air, alli ,ally", 1 | 4)]
        [InlineData("unit", "ua1g", "0", 0)]
        [InlineData("unit", "ua1g", "", 0)]
        [InlineData("unit", "ua1g", "air,nothing", 1)]
        [InlineData("unit", "utyp", "undead,Mechanical", 2 | 8)]
        [InlineData("unit", "udea", "3", 3)]
        [InlineData("ability", "Eme2", "5", 5)]
        public void a_standard_choice_reads_as_the_net_side_reads_it(string kind, string field, string? text, int expected)
        {
            // The same texts as ChoicesTests in Moonwell.Objects.Tests: the Lua's numbers are the ones .NET reads.
            var choice = built.Standard.Fields(kind).Single(one => one.Id == field).Choice!;

            Assert.Equal(expected, choice.Number(text));
        }

        [Fact]
        public void all_standard_ids_span_the_kinds()
        {
            var all = built.Standard.AllIds();

            Assert.Contains("Hpal", all);
            Assert.Contains("AHtb", all);
            Assert.Contains("hfoo", all);
            Assert.Empty(StandardData.Empty.AllIds());
        }

        [Fact]
        public void standard_objects_missing_from_a_balance_set()
        {
            var standard = built.Standard;

            // Illidan is in the base tables and custom_v1, not in custom_v0 or melee_v0; the Spur of Shadows is in custom_v0 and melee_v0, not in the base tables or custom_v1.
            Assert.False(standard.IsMissing("Eevi", null));
            Assert.True(standard.IsMissing("Eevi", "custom_v0"));
            Assert.True(standard.IsMissing("Eevi", "melee_v0"));
            Assert.False(standard.IsMissing("Eevi", "custom_v1"));
            Assert.True(standard.IsMissing("spur", null));
            Assert.True(standard.IsMissing("spur", "custom_v1"));
            Assert.False(standard.IsMissing("spur", "melee_v0"));
            Assert.False(standard.IsMissing("Hpal", "melee_v0"));
            Assert.False(standard.IsMissing("nope", "melee_v0"));
            Assert.False(StandardData.Empty.IsMissing("Eevi", "custom_v0"));
        }

        [Fact]
        public void the_hero_bonuses_are_the_gameplay_constants_of_each_set()
        {
            var standard = built.Standard;

            foreach (var set in new[] { null, "melee_v0", "custom_v0", "custom_v1" })
            {
                Assert.Equal(new HeroBonus(25f, 15f), standard.Misc(set));
            }

            Assert.Throws<BuildException>(() => standard.Misc("custom_v9"));
            Assert.Throws<BuildException>(() => StandardData.Empty.Misc(null));
        }

        [Fact]
        public void the_hero_experience_is_the_gameplay_constants_of_each_set()
        {
            var standard = built.Standard;

            foreach (var set in new[] { null, "melee_v0", "custom_v0", "custom_v1" })
            {
                Assert.Equal(HeroExperience.Standard.Table(), standard.Experience(set).Table());
            }

            Assert.Throws<BuildException>(() => standard.Experience("custom_v9"));
            Assert.Throws<BuildException>(() => StandardData.Empty.Experience(null));
        }

        [Fact]
        public void setter_outside_ctor()
        {
            AssertFails(
                "SetOutsideCtor",
                "SetOutsideCtor.Reset.Heal sets GoldCost; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void two_replaces()
        {
            AssertFails("TwoReplaces", "TwoReplaces.A and TwoReplaces.B both replace Moonwell.Objects.Human.Units.Footman");
        }

        [Fact]
        public void replaces_modder()
        {
            AssertFails("ReplacesModder", "ReplacesModder.Veteran replaces ReplacesModder.Captain, which is not a standard object");
        }

        [Fact]
        public void list_add_outside_ctor()
        {
            AssertFails(
                "AddOutsideCtor",
                "AddOutsideCtor.Grow.Learn changes Abilities; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void list_set_outside_ctor()
        {
            AssertFails(
                "SetListOutsideCtor",
                "SetListOutsideCtor.Grow.Learn changes Abilities; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void reference_set_for_every_level_outside_ctor()
        {
            AssertFails(
                "SetEveryLevelOutsideCtor",
                "SetEveryLevelOutsideCtor.Summon.Learn changes SummonedUnitType; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void list_replace_outside_ctor()
        {
            AssertFails(
                "ReplaceOutsideCtor",
                "ReplaceOutsideCtor.Grow.Learn changes Abilities; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void set_by_id_outside_ctor()
        {
            AssertFails(
                "SetByIdOutsideCtor",
                "SetByIdOutsideCtor.Grow.Retune changes uhpm; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void describe_outside_ctor()
        {
            AssertFails(
                "DescribeOutsideCtor",
                "DescribeOutsideCtor.Bolt.Retell changes the tooltips; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void a_setup_helper_declares_for_classes_with_different_bases()
        {
            var project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), "SetupHelper"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var declared = Declarations.Read(assembly, project, built.Standard, null);

            var guard = Find(declared.Objects, "SetupHelper.Guard");
            Assert.Equal(("hfoo", "Clan Guard", 111), (guard.StandardRoot, guard.Changed["unam"], guard.Changed["ugol"]));
            var gunner = Find(declared.Objects, "SetupHelper.Gunner");
            Assert.Equal(("hrif", "Clan Gunner", 222), (gunner.StandardRoot, gunner.Changed["unam"], gunner.Changed["ugol"]));
            Assert.Contains("Moonwell.Objects.Human.Abilities.Defend", Assert.IsAssignableFrom<IReadOnlyList<string>>(gunner.Changed["uabi"]));
        }

        [Fact]
        public void a_setup_helper_called_outside_a_constructor_names_the_caller()
        {
            AssertFails(
                "SetupHelperOutside",
                "SetupHelperOutside.Clan.Free changes Requires, and SetupHelperOutside.Guard.Discount calls it; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void a_setup_helper_reached_through_another_names_the_caller_and_the_way()
        {
            AssertFails(
                "SetupHelperThrough",
                "SetupHelperThrough.Clan.Cost sets GoldCost, and SetupHelperThrough.Guard.OnDeath calls it through SetupHelperThrough.Clan.Look; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void a_setup_helper_held_as_a_delegate_is_an_error()
        {
            AssertFails(
                "SetupHelperHeld",
                "SetupHelperHeld.Clan.Cost sets GoldCost; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void a_set_from_a_class_that_declares_nothing_is_an_error()
        {
            AssertFails(
                "SetFromOutside",
                "SetFromOutside.Tax's constructor sets GoldCost; declared fields are set only in the constructor, or in a method that only constructors call");
        }

        [Fact]
        public void set_of_another_abilitys_field_names_line()
        {
            AssertFails(
                "OtherAbilityField",
                "Objects.cs:13: OtherAbilityField.Bolt's constructor threw: StormBolt has no field Hhb1, which other abilities have (Parameter 'field')");
        }

        [Fact]
        public void formula_that_throws_names_line()
        {
            AssertFails("FormulaThrows", "Objects.cs:13: FormulaThrows.Bolt's constructor threw: no level 1");
        }

        [Fact]
        public void formula_that_calls_the_game_names_line()
        {
            AssertFails(
                "FormulaCallsGame",
                "Objects.cs:13: FormulaCallsGame.Bolt calls the game while it is declared; game work starts from a reaction or the game's start");
        }

        [Fact]
        public void game_call_names_line()
        {
            AssertFails(
                "GameCall",
                "Objects.cs:13: GameCall.Lucky calls the game while it is declared; game work starts from a reaction or the game's start");
        }

        [Fact]
        public void a_live_member_of_the_unit_names_line_as_a_game_call()
        {
            // Life is the unit's life in the game, with no field to declare: its setter reaches for the game that is not there yet (MW0012 turned off).
            AssertFails(
                "LiveMember",
                "Objects.cs:13: LiveMember.Caster calls the game while it is declared: Unit.Life needs the game, which is not there while the build reads the class; a unit's game work goes in its class's OnCreated, which runs for each unit in the game");
        }

        [Fact]
        public void a_value_out_of_range_names_the_line_of_the_assignment()
        {
            AssertFails(
                "OutOfRange",
                "Objects.cs:13: Giant.MaxLife is 600000; Hit Points Maximum (Base) (uhpm) allows 1 to 500000; [BeyondLimits] goes past it");
        }

        [Fact]
        public void a_value_out_of_range_put_in_a_bases_constructor_names_the_base()
        {
            AssertFails(
                "OutOfRangeInBase",
                "Objects.cs:14: Sentry.MaxLife is 600000; Hit Points Maximum (Base) (uhpm) allows 1 to 500000; [BeyondLimits] goes past it");
        }

        [Fact]
        public void a_value_out_of_range_set_by_id_names_the_line_of_the_set_with_forward_slashes()
        {
            AssertFails(
                "OutOfRangeById",
                "Heroes/Objects.cs:13: Giant.MaxLife is 600000; Hit Points Maximum (Base) (uhpm) allows 1 to 500000; [BeyondLimits] goes past it");
        }

        [Fact]
        public void a_formula_out_of_range_at_a_level_names_the_level_and_the_line_it_was_put_on()
        {
            // Storm Bolt has 3 levels: 1300 and 2600 are allowed, 3900 is not. The formula is worked out after the constructor.
            AssertFails(
                "OutOfRangeLevel",
                "Objects.cs:13: Bolt.Cooldown at level 3 is 3900; Cooldown (acdn) allows 0 to 3600; [BeyondLimits] goes past it");
        }

        [Fact]
        public void an_empty_name_names_the_line()
        {
            AssertFails("EmptyRequired", "Objects.cs:13: Nobody.Name is \"\"; Name (unam) allows any text that is not empty");
        }

        [Fact]
        public void a_set_of_an_id_no_unit_field_has_names_the_id()
        {
            AssertFails("RawUnknownId", "Objects.cs:13: RawUnknownId.Nobody's constructor threw: StandardUnit has no field zzzz (Parameter 'field')");
        }

        [Fact]
        public void a_heros_total_below_what_strength_gives_fails_with_its_line()
        {
            // The strength set after the life counts: 30 points give 750 life, so a total of 400 would need a base of -350.
            AssertFails("HeroBelowAttributes", "Objects.cs:13: Champion.MaxLife is 400; its 30 strength already give 750 (751 at least)");
        }

        [Fact]
        public void a_heros_total_above_the_fields_limits_fails_with_its_line()
        {
            AssertFails("HeroAboveLimits", "Objects.cs:13: Champion.MaxLife is 600000; its 22 strength give 550 (500550 at most)");
        }

        [Fact]
        public void a_heros_mana_below_what_intelligence_gives_fails_with_its_line()
        {
            // The Paladin's 17 intelligence give 255 mana, which a starting mana of 200 cannot be.
            AssertFails("HeroManaBelowAttributes", "Objects.cs:13: Sage.Mana is 200; its 17 intelligence already give 255 (255 at least)");
        }

        [Fact]
        public void a_maps_gameplay_constants_count_in_a_heros_total_and_its_base()
        {
            // 10 life a point of strength: the Paladin's total is 100 + 22 * 10, the Champion's 420, and his 30 strength give 300 of it.
            var project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), "HeroMapConstants"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var declared = Declarations.Read(assembly, project, built.Standard, null);

            Assert.Equal(120, Find(declared.Objects, "HeroMapConstants.Champion").Changed["uhpm"]);
            Assert.Equal(new HeroBonus(10f, 15f), declared.Bonus);
        }

        [Fact]
        public void a_heros_level_set_by_id_is_declared_as_its_world_editor_level()
        {
            var project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), "HeroLevel"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var declared = Declarations.Read(assembly, project, built.Standard, null);

            Assert.Equal(3, Find(declared.Objects, "HeroLevel.Veteran").Changed["ulev"]);
        }

        [Fact]
        public void a_units_level_set_outside_its_constructor_is_an_error()
        {
            AssertFails("LevelOutsideCtor", "LevelOutsideCtor.Veteran.Promote sets Level; a unit's level is set only in its declared class's constructor");
        }

        [Fact]
        public void a_units_level_set_in_the_constructor_of_a_class_that_declares_nothing_is_an_error()
        {
            // The map has no class of Moonwell.Objects, so its assembly does not reference the library.
            AssertFails("LevelInOtherCtor", "LevelInOtherCtor.Drill's constructor sets Level; a unit's level is set only in its declared class's constructor");
        }

        [Fact]
        public void a_units_level_set_in_the_constructor_of_an_abstract_or_generic_base_is_declared()
        {
            var project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), "LevelInAbstractBase"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var declared = Declarations.Read(assembly, project, built.Standard, null);

            Assert.Equal(3, Find(declared.Objects, "LevelInAbstractBase.Veteran").Changed["ulev"]);
            Assert.Equal(4, Find(declared.Objects, "LevelInAbstractBase.Sergeant").Changed["ulev"]);
        }

        [Fact]
        public void a_units_level_set_in_a_class_of_its_own_inside_a_declared_class_is_an_error()
        {
            AssertFails("LevelInNestedHelper", "LevelInNestedHelper.Veteran.Promoter's constructor sets Level; a unit's level is set only in its declared class's constructor");
        }

        [Fact]
        public void beyond_limits_builds_a_value_past_the_range()
        {
            var project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), "BeyondLimits"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var declared = Declarations.Read(assembly, project, built.Standard, null);

            Assert.Equal(600000, Find(declared.Objects, "BeyondLimits.Giant").Changed["uhpm"]);
        }

        [Fact]
        public void beyond_limits_builds_a_negative_the_game_forbids()
        {
            var project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), "BeyondLimitsNegative"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var declared = Declarations.Read(assembly, project, built.Standard, null);

            Assert.Equal(-5f, Find(declared.Objects, "BeyondLimitsNegative.Hollow").Changed["ucol"]);
        }

        [Fact]
        public void a_choice_the_base_leaves_empty_is_written_when_the_class_puts_its_first_value()
        {
            // The Wisp's attack 1 weapon type and shadow are empty, which the game reads as none: a unit made with Normal reads 1.
            var wisp = ReadUnreadBaseValues(null, "UnreadBaseValues.Gatherer");

            Assert.Null(built.Standard.Value("ewsp", "ua1w", 0, null));
            Assert.Null(built.Standard.Value("ewsp", "ushu", 0, null));
            Assert.Equal(0, wisp.Changed["ua1w"]);
            Assert.Equal(0, wisp.Changed["ushu"]);
            // Its occlusion type is Auto in the base tables: the same, so not written.
            Assert.Equal("Auto", built.Standard.Value("ewsp", "uoct", 0, null));
            Assert.DoesNotContain("uoct", wisp.Changed.Keys);
        }

        [Fact]
        public void a_value_under_a_set_that_lacks_the_column_is_written_where_it_is_not_empty()
        {
            // custom_v1 has no occlusion column, so the game reads the field as none, and a class that puts Auto changes it.
            Assert.Null(built.Standard.Value("ewsp", "uoct", 0, "custom_v1"));

            var wisp = ReadUnreadBaseValues("custom_v1", "UnreadBaseValues.Gatherer");

            Assert.Equal(0, wisp.Changed["uoct"]);
            Assert.Equal(0, wisp.Changed["ua1w"]);
        }

        [Fact]
        public void a_value_equal_to_the_standard_in_the_mode_the_build_reads_but_not_in_another_is_written()
        {
            // The Footman's run speed is another number in Classic, so the same number put on it is a change there; its life and
            // weapon type are the same in every mode and, being the standard ones, are not written.
            foreach (var set in new string?[] { null, "melee_v0", "custom_v0", "custom_v1" })
            {
                Assert.True(built.Standard.DiffersByMode("hfoo", "urun", 0, set));
                Assert.False(built.Standard.DiffersByMode("hfoo", "uhpm", 0, set));
                Assert.False(built.Standard.DiffersByMode("hfoo", "ua1w", 0, set));
            }

            foreach (var set in new string?[] { null, "custom_v1" })
            {
                var footman = ReadUnreadBaseValues(set, "UnreadBaseValues.Runner");

                Assert.Equal(new[] { "urun" }, footman.Changed.Keys);
            }
        }

        [Fact]
        public void a_value_the_base_reads_by_mode_is_not_written_under_a_set_that_reads_it_alike()
        {
            // The Ice Troll's attack 1 missile art is the plain axe in Classic and its own in Reforged under the base tables; under
            // a set the game reads the plain axe in both (seen 12-05), so the plain axe put there changes nothing.
            const string plainAxe = "Abilities\\Weapons\\Axe\\AxeMissile.mdl";
            Assert.True(built.Standard.DiffersByMode("nitr", "ua1m", 0, null));
            Assert.Contains("ua1m", ReadUnreadBaseValues(null, "UnreadBaseValues.Thrower").Changed.Keys);
            foreach (var set in new[] { "melee_v0", "custom_v0", "custom_v1" })
            {
                Assert.False(built.Standard.DiffersByMode("nitr", "ua1m", 0, set));
                Assert.Equal(plainAxe, built.Standard.Value("nitr", "ua1m", 0, set));
                Assert.DoesNotContain("ua1m", ReadUnreadBaseValues(set, "UnreadBaseValues.Thrower").Changed.Keys);
            }
        }

        [Fact]
        public void a_value_differs_by_mode_in_a_set_by_the_sets_own_list_where_it_has_one()
        {
            var standard = StandardData.FromObjectsJson(
                "{\"objects\":{\"h000\":{\"values\":{},\"sets\":{},\"modes\":[\"urun\"],\"setModes\":{\"custom_v0\":[\"usca\"],\"melee_v0\":[]}}}}");

            // A set with a list of its own reads that list; a set without one reads the base's.
            Assert.True(standard.DiffersByMode("h000", "urun", 0, null));
            Assert.False(standard.DiffersByMode("h000", "urun", 0, "custom_v0"));
            Assert.False(standard.DiffersByMode("h000", "urun", 0, "melee_v0"));
            Assert.True(standard.DiffersByMode("h000", "urun", 0, "custom_v1"));
            Assert.True(standard.DiffersByMode("h000", "usca", 0, "custom_v0"));
            Assert.False(standard.DiffersByMode("h000", "usca", 0, null));
            Assert.False(standard.DiffersByMode("h000", "usca", 0, "melee_v0"));
            Assert.False(standard.DiffersByMode("h000", "uhpm", 0, "custom_v0"));
            Assert.False(standard.DiffersByMode("h999", "urun", 0, null));
        }

        [Fact]
        public void dotnet_build_stops_at_a_value_out_of_range_with_the_analyzers_error()
        {
            // The other ObjectErrors fixtures turn MW0009 off to test the build's own check; this one keeps it on.
            var project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), "AnalyzerStops"));
            var log = new StringWriter();

            var error = Assert.Throws<BuildException>(() => DotnetBuild.Run(project, false, log));

            Assert.Equal("dotnet build failed", error.Message);
            Assert.Contains(
                "error MW0009: Giant.MaxLife is 600000; Hit Points Maximum (Base) (uhpm) allows 1 to 500000; [BeyondLimits] goes past it",
                log.ToString());
        }

        private DeclaredObject ReadUnreadBaseValues(string? set, string className)
        {
            var project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), "UnreadBaseValues"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            return Find(Declarations.Read(assembly, project, built.Standard, set).Objects, className);
        }

        private static DeclaredObject Find(IReadOnlyList<DeclaredObject> declared, string className)
        {
            return Assert.Single(declared, one => one.ClassName == className);
        }

        private int BaseInt(string standardId, string field)
        {
            return int.Parse(built.Standard.Value(standardId, field, 0, null)!);
        }

        private void AssertFails(string fixture, string message)
        {
            var project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), fixture));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var error = Assert.Throws<BuildException>(() => Declarations.Read(assembly, project, built.Standard, null));

            Assert.Equal(message, error.Message);
        }

        /// <summary>The Objects fixture built once, with its standard data.</summary>
        public sealed class BuiltObjects
        {
            private readonly MapProject project;
            private readonly string assembly;

            public BuiltObjects()
            {
                project = MapProject.Find(TestFolders.Fixture("Objects"));
                assembly = DotnetBuild.Run(project, false, TextWriter.Null);
                Standard = StandardData.Read(Path.Combine(Path.GetDirectoryName(assembly)!, "Moonwell.Objects.dll"));
            }

            public StandardData Standard { get; }

            public DeclarationSet Read(string? set)
            {
                return Declarations.Read(assembly, project, Standard, set);
            }
        }
    }
}
