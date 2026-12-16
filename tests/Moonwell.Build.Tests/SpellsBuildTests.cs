using System.Text;
using Moonwell.MapFiles;
using War3Net.Build.Extensions;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>A map with the spell templates builds (decision 226): its script loads with the package's code, and each template's Channel ability is written with the targeting and options its template set, though the package names Channel's fields only in .NET.</summary>
    [Collection("Builds 3")]
    [Trait("Loads", "BuiltMap")]
    public sealed class SpellsBuildTests
    {
        private readonly FixtureBuilds fixtures;

        public SpellsBuildTests(FixtureBuilds fixtures)
        {
            this.fixtures = fixtures;
        }

        [Fact]
        public void map_with_the_templates_builds_and_loads()
        {
            var project = fixtures.Of("Spells").Folder;
            var script = File.ReadAllText(Path.Combine(project, "build", "Spells", "war3map.lua"));
            using var game = new GameStandIn();
            game.Run(script);
            game.Run("main()");
            Assert.Contains("Moonwell.Spells.Bolt", script);
            Assert.Contains("Firebolt", script);
        }

        [Fact]
        public void the_packages_the_templates_use_are_installed()
        {
            // The fixture references only Moonwell.Spells and names none of Physics or Terrain, so the compiler keeps no reference to them in its assembly (I55).
            var main = File.ReadAllText(Path.Combine(fixtures.Of("Spells").Folder, "build", "generated", "MapMain.g.cs"));
            var terrain = main.IndexOf("global::Moonwell.Terrain.Install(", StringComparison.Ordinal);
            Assert.True(terrain >= 0 && terrain < main.IndexOf("global::Moonwell.Physics.Install(", StringComparison.Ordinal), main);
        }

        [Theory]
        [InlineData("A0B1", 1)]
        [InlineData("A0B3", 2)]
        [InlineData("A0B4", 2)]
        [InlineData("A0B5", 2)]
        [InlineData("A0B6", 2)]
        [InlineData("A0B7", 1)]
        public void templates_set_their_target_and_show_their_button(string id, int targetType)
        {
            var ability = AbilityIn(fixtures.Of("Spells").Folder, id);
            Assert.Equal(Rawcodes.IdOf("ANcl"), ability.OldId);
            Assert.Equal(targetType, Convert.ToInt32(Value(ability, "Ncl2")));
            Assert.Equal(1, Convert.ToInt32(Value(ability, "Ncl3")));
        }

        [Fact]
        public void a_pulsing_channel_lasts_five_seconds_and_no_target_templates_have_none()
        {
            var folder = fixtures.Of("Spells").Folder;
            Assert.Equal(5.0, Convert.ToDouble(Value(AbilityIn(folder, "A0B3"), "Ncl1")));
            foreach (var id in new[] { "A0B2", "A0B8" })
            {
                var target = Value(AbilityIn(folder, id), "Ncl2");
                Assert.True(target == null || Convert.ToInt32(target) == 0, id + " has no target");
            }
        }

        [Theory]
        [InlineData("A0B1")]
        [InlineData("A0B2")]
        [InlineData("A0B4")]
        [InlineData("A0B5")]
        [InlineData("A0B6")]
        [InlineData("A0B7")]
        [InlineData("A0B8")]
        public void instant_templates_end_their_channel_with_the_cast(string id)
        {
            var times = AbilityIn(fixtures.Of("Spells").Folder, id).Modifications.Where(one => one.Id == Rawcodes.IdOf("Ncl1")).ToList();
            Assert.NotEmpty(times);
            Assert.All(times, one => Assert.Equal(0.0, Convert.ToDouble(one.Value)));
        }

        [Theory]
        [InlineData("A0B1")]
        [InlineData("A0B2")]
        [InlineData("A0B3")]
        [InlineData("A0B4")]
        [InlineData("A0B5")]
        [InlineData("A0B6")]
        [InlineData("A0B7")]
        [InlineData("A0B8")]
        public void templates_put_their_button_off_hold_positions_place(string id)
        {
            var ability = AbilityIn(fixtures.Of("Spells").Folder, id, "war3mapSkin.w3a");
            Assert.Equal(0, Assert.IsType<int>(Value(ability, "abpx")));
            Assert.Equal(2, Assert.IsType<int>(Value(ability, "abpy")));
        }

        [Fact]
        public void a_development_build_registers_what_each_ordered_class_takes_as_its_target()
        {
            var script = File.ReadAllText(Path.Combine(fixtures.Of("Spells").Folder, "build", "Spells", "war3map.lua"));
            Assert.Contains("AbilityShape(Moonwell.ObjectTypes.FourCC(\"A0B1\"), 1)", script);
            Assert.Contains("AbilityShape(Moonwell.ObjectTypes.FourCC(\"A0B2\"), 0)", script);
            Assert.Contains("AbilityShape(Moonwell.ObjectTypes.FourCC(\"A0B3\"), 2)", script);
        }

        [Fact]
        public void each_channel_class_that_sets_no_base_order_gets_one_of_its_own()
        {
            var folder = fixtures.Of("Spells").Folder;
            var orders = new[] { "A0B1", "A0B2", "A0B3", "A0B4", "A0B5", "A0B6", "A0B7", "A0B8" }.Select(id => Value(AbilityIn(folder, id), "Ncl6")).ToList();
            Assert.All(orders, order => Assert.False(string.IsNullOrEmpty(Assert.IsType<string>(order))));
            Assert.Equal(orders.Count, orders.Distinct().Count());
            Assert.DoesNotContain("channel", orders.Cast<string>());
            Assert.DoesNotContain("blizzard", orders.Cast<string>());
        }

        [Fact]
        public void a_base_order_the_class_sets_is_kept_even_channel()
        {
            var folder = fixtures.Of("ChannelOrders").Folder;
            Assert.Equal("blizzard", Value(AbilityIn(folder, "A0C1", map: "ChannelOrders"), "Ncl6"));
            // Channel's own order is not a change of the object, so it is written as none: the class kept it, and was given nothing.
            var plain = Value(AbilityIn(folder, "A0C4", map: "ChannelOrders"), "Ncl6");
            Assert.True(plain == null || Equals(plain, "channel"));
            var given = new[] { "A0C2", "A0C3" }.Select(id => Value(AbilityIn(folder, id, map: "ChannelOrders"), "Ncl6")).Cast<string>().ToList();
            Assert.Equal(2, given.Distinct().Count());
            Assert.DoesNotContain("channel", given);
            Assert.DoesNotContain("blizzard", given);
        }

        /// <summary>A Channel class whose name's hash falls on an order that a unit type of the map has as its own spell (a Sorceress's Invisibility, an Archmage's Water Elemental) is given another, so the unit's own ability does not share it.</summary>
        [Fact]
        public void a_base_order_is_not_the_order_of_a_spell_of_a_unit_type_the_map_uses()
        {
            var folder = fixtures.Of("ChannelOrders").Folder;
            Assert.NotEqual("invisibility", Value(AbilityIn(folder, "A0C5", map: "ChannelOrders"), "Ncl6"));
            Assert.NotEqual("waterelemental", Value(AbilityIn(folder, "A0C6", map: "ChannelOrders"), "Ncl6"));
            Assert.NotNull(Value(AbilityIn(folder, "A0C5", map: "ChannelOrders"), "Ncl6"));
        }

        [Fact]
        public void a_template_cast_at_a_unit_writes_its_side_as_targets_allowed_and_a_template_at_a_place_writes_none()
        {
            var folder = fixtures.Of("Spells").Folder;
            // The enemy side, Neutral Passive's units too: the list the game's Storm Bolt has, as the template's default.
            var enemies = Assert.IsType<string>(Value(AbilityIn(folder, "A0B1"), "atar"));
            Assert.Contains("enemies", enemies);
            Assert.Contains("neutral", enemies);
            Assert.DoesNotContain("allies", enemies);
            Assert.DoesNotContain("invulnerable", enemies);
            var allies = Assert.IsType<string>(Value(AbilityIn(folder, "A0BA"), "atar"));
            Assert.Contains("allies", allies);
            Assert.Contains("self", allies);
            Assert.DoesNotContain("enemies", allies);
            Assert.Null(Value(AbilityIn(folder, "A0B2"), "atar"));
        }

        [Fact]
        public void the_tooltip_of_a_template_shows_its_numbers_for_each_level()
        {
            var mend = AbilityIn(fixtures.Of("Spells").Folder, "A0B9", "war3mapSkin.w3a");
            string TextAt(string field, int level) => (string)mend.Modifications.First(one => one.Id == Rawcodes.IdOf(field) && one.Level == level).Value;
            Assert.Equal("Heals |cffffcc0060|r within |cffffcc00300|r.", TextAt("aub1", 2));
            Assert.Equal("Heals 30/60/90 within 200/300/400.", TextAt("arut", 0));
        }

        [Fact]
        public void a_template_of_one_level_with_a_cooldown_of_one_value_builds()
        {
            var smite = AbilityIn(fixtures.Of("Spells").Folder, "A0BA");
            Assert.Equal(7.0, Convert.ToDouble(smite.Modifications.Single(one => one.Id == Rawcodes.IdOf("acdn")).Value));
        }

        [Fact]
        public void a_buff_on_a_buff_with_no_look_of_its_own_builds_with_its_icon_and_no_model()
        {
            var folder = fixtures.Of("Spells").Folder;
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(folder, "build", "Spells", "war3mapSkin.w3h")), Encoding.UTF8);
            var buff = Assert.Single(reader.ReadBuffObjectData().NewBuffs, one => one.NewId == Rawcodes.IdOf("B0B1"));
            Assert.Equal(Rawcodes.IdOf("Bsha"), buff.OldId);
            Assert.Equal("Warded", Assert.Single(buff.Modifications, one => one.Id == Rawcodes.IdOf("fnam")).Value);
            Assert.Contains(buff.Modifications, one => one.Id == Rawcodes.IdOf("fart") && ((string)one.Value).EndsWith("BTNDefend.blp", StringComparison.Ordinal));
            Assert.DoesNotContain(buff.Modifications, one => one.Id == Rawcodes.IdOf("ftat") || one.Id == Rawcodes.IdOf("feat") || one.Id == Rawcodes.IdOf("fmat"));
        }

        private static War3Net.Build.Object.LevelObjectModification AbilityIn(string project, string id, string file = "war3map.w3a", string map = "Spells")
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(project, "build", map, file)), Encoding.UTF8);
            return Assert.Single(reader.ReadAbilityObjectData().NewAbilities, one => one.NewId == Rawcodes.IdOf(id));
        }

        // The level 1 value of a field, or null when the field is left at Channel's own.
        private static object? Value(War3Net.Build.Object.LevelObjectModification ability, string field)
        {
            return ability.Modifications.FirstOrDefault(one => one.Id == Rawcodes.IdOf(field) && one.Level <= 1)?.Value;
        }
    }
}
