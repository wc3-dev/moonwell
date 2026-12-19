using System.Text;
using War3Net.Build.Extensions;
using War3Net.Build.Object;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The object checks of decision 260: each case builds a copy of the Sample with its own objects.</summary>
    [Collection("Builds 4")]
    public sealed class ObjectChecksBuildTests : IDisposable
    {
        private const string StormBolt = "Moonwell.Objects.Human.Abilities.StormBolt";

        private readonly TestFolders folders;

        public ObjectChecksBuildTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void clashes_on_a_command_card_and_unused_objects_are_warnings_the_attributes_keep_quiet()
        {
            var log = Build("""
                using Moonwell.Objects;

                namespace Sample
                {
                    // A Storm Bolt of its own: at Storm Bolt's place, with its hotkey and order.
                    [ObjectId("A001")]
                    public sealed class Smash : Moonwell.Objects.Human.Abilities.StormBolt
                    {
                    }

                    [ObjectId("H001")]
                    public sealed class Brute : Moonwell.Objects.Human.Units.MountainKing
                    {
                        public Brute()
                        {
                            Default.HeroAbilities.Add<Smash>();
                        }
                    }

                    [ObjectId("H002")]
                    [AllowClash]
                    public sealed class Quiet : Moonwell.Objects.Human.Units.MountainKing
                    {
                        public Quiet()
                        {
                            Default.HeroAbilities.Add<Smash>();
                        }
                    }

                    [ObjectId("A002")]
                    public sealed class Spare : Moonwell.Objects.Human.Abilities.HolyLight
                    {
                    }

                    [ObjectId("A003")]
                    [AllowUnused]
                    public sealed class Kept : Moonwell.Objects.Human.Abilities.HolyLight
                    {
                    }

                    [AllowUnused]
                    public interface IRow
                    {
                    }

                    [AllowUnused]
                    public abstract class RowBase : Moonwell.Objects.Human.Abilities.HolyLight
                    {
                    }

                    // Quiet by what they derive from or implement.
                    [ObjectId("A004")]
                    public sealed class ByInterface : Moonwell.Objects.Human.Abilities.HolyLight, IRow
                    {
                    }

                    [ObjectId("A005")]
                    public sealed class ByBase : RowBase
                    {
                    }

                    [ObjectId("h001")]
                    public sealed class Grunt : Moonwell.Objects.Human.Units.Footman
                    {
                    }

                    public static class Uses
                    {
                        public static System.Type Grunts()
                        {
                            return typeof(Grunt);
                        }
                    }
                }
                """);

            Assert.Contains($"warning: Sample.Brute: {StormBolt} and Sample.Smash are both at button (0, 2) of its command card, so the game moves all but the first to other places ([AllowClash] keeps it quiet)", log);
            Assert.Contains($"warning: Sample.Brute: {StormBolt} and Sample.Smash both have the hotkey T ([AllowClash] keeps it quiet)", log);
            Assert.Contains($"warning: Sample.Brute: {StormBolt} and Sample.Smash both take the order thunderbolt, so only one of them casts ([AllowClash] keeps it quiet)", log);
            Assert.DoesNotContain("Sample.Quiet:", log);
            Assert.Contains("warning: Sample.Spare is declared but nothing uses it: no other object lists it, no code names it and the map places none ([AllowUnused] keeps it quiet)", log);
            Assert.DoesNotContain("Sample.Kept is declared", log);
            Assert.DoesNotContain("Sample.ByInterface is declared", log);
            Assert.DoesNotContain("Sample.ByBase is declared", log);
            Assert.DoesNotContain("Sample.Grunt is declared", log);
            Assert.DoesNotContain("Sample.Smash is declared", log);
        }

        [Fact]
        public void the_games_own_commands_count_against_a_declared_units_buttons()
        {
            var log = Build("""
                using Moonwell.Objects;

                namespace Sample
                {
                    // The bag's button is declared at (0, 0), where Move stands.
                    [ObjectId("H001")]
                    public sealed class Bagger : Moonwell.Objects.Human.Units.MountainKing
                    {
                        public Bagger()
                        {
                            Default.Abilities.Add<Moonwell.Objects.Other.Abilities.ExpandedInventory>();
                        }
                    }

                    // Nothing declared in it: the game's own overlaps are not the map's.
                    [ObjectId("h001")]
                    public sealed class Grunt : Moonwell.Objects.Human.Units.Footman
                    {
                    }

                    [ObjectId("H002")]
                    public sealed class Plain : Moonwell.Objects.Human.Units.MountainKing
                    {
                    }

                    public static class Uses
                    {
                        public static System.Type[] All()
                        {
                            return new[] { typeof(Grunt), typeof(Plain) };
                        }
                    }
                }
                """);

            Assert.Contains("warning: Sample.Bagger: Move and Moonwell.Objects.Other.Abilities.ExpandedInventory are both at button (0, 0) of its command card, so the game moves all but the first to other places ([AllowClash] keeps it quiet)", log);
            Assert.DoesNotContain("Sample.Grunt:", log);
            Assert.DoesNotContain("Sample.Plain:", log);
        }

        [Fact]
        public void learn_skills_counts_for_a_hero_with_a_hero_ability_and_not_for_one_with_none()
        {
            var log = Build("""
                using Moonwell.Objects;

                namespace Sample
                {
                    // At (3, 1), where Learn Skills stands.
                    [ObjectId("A001")]
                    public sealed class Smash : Moonwell.Objects.Human.Abilities.StormBolt
                    {
                        public Smash()
                        {
                            Default.ButtonPositionNormalX = 3;
                            Default.ButtonPositionNormalY = 1;
                        }
                    }

                    [ObjectId("H001")]
                    public sealed class Learner : Moonwell.Objects.Human.Units.MountainKing
                    {
                        public Learner()
                        {
                            Default.Abilities.Add<Smash>();
                        }
                    }

                    [ObjectId("H002")]
                    public sealed class Bare : Moonwell.Objects.Human.Units.MountainKing
                    {
                        public Bare()
                        {
                            Default.HeroAbilities.Clear();
                            Default.Abilities.Add<Smash>();
                        }
                    }

                    public static class Uses
                    {
                        public static System.Type[] All()
                        {
                            return new[] { typeof(Learner), typeof(Bare) };
                        }
                    }
                }
                """);

            Assert.Contains("warning: Sample.Learner: Learn Skills and Sample.Smash are both at button (3, 1) of its command card", log);
            Assert.DoesNotContain("Sample.Bare: Learn Skills", log);
            Assert.DoesNotContain("Sample.Bare: Sample.Smash and Learn Skills", log);
        }

        [Fact]
        public void what_a_unit_trains_builds_researches_and_sells_is_checked_as_its_abilities_are()
        {
            var log = Build("""
                using Moonwell.Objects;

                namespace Sample
                {
                    [ObjectId("o001")]
                    public sealed class WolfA : Moonwell.Objects.Orc.Units.Grunt
                    {
                    }

                    [ObjectId("o002")]
                    public sealed class WolfB : Moonwell.Objects.Orc.Units.Grunt
                    {
                    }

                    [ObjectId("R001")]
                    public sealed class PlateA : Moonwell.Objects.Orc.Upgrades.SteelArmor
                    {
                    }

                    [ObjectId("R002")]
                    public sealed class PlateB : Moonwell.Objects.Orc.Upgrades.SteelArmor
                    {
                    }

                    [ObjectId("I001")]
                    public sealed class ClawA : Moonwell.Objects.Items.ClawsOfAttack3
                    {
                    }

                    [ObjectId("I002")]
                    public sealed class ClawB : Moonwell.Objects.Items.ClawsOfAttack3
                    {
                    }

                    [ObjectId("o003")]
                    public sealed class Camp : Moonwell.Objects.Orc.Units.Barracks
                    {
                        public Camp()
                        {
                            Default.Trains.Set<WolfA, WolfB>();
                            Default.ResearchesAvailable.Set<PlateA, PlateB>();
                            Default.Sells.Set<ClawA, ClawB>();
                        }
                    }

                    [ObjectId("o004")]
                    [AllowClash]
                    public sealed class QuietCamp : Moonwell.Objects.Orc.Units.Barracks
                    {
                        public QuietCamp()
                        {
                            Default.Trains.Set<WolfA, WolfB>();
                        }
                    }

                    [ObjectId("o007")]
                    public sealed class Plain : Moonwell.Objects.Orc.Units.Barracks
                    {
                        public Plain()
                        {
                            Default.Trains.Add<WolfA>();
                        }
                    }

                    [ObjectId("o005")]
                    public sealed class Builder : Moonwell.Objects.Orc.Units.Peon
                    {
                        public Builder()
                        {
                            Default.Builds.Set<Camp, QuietCamp>();
                        }
                    }

                    [ObjectId("o006")]
                    public sealed class Crowded : Moonwell.Objects.Orc.Units.Barracks
                    {
                        public Crowded()
                        {
                            Default.Trains.Add<Moonwell.Objects.Orc.Units.Peon>();
                            Default.Trains.Add<Moonwell.Objects.Orc.Units.Raider>();
                            Default.Trains.Add<Moonwell.Objects.Orc.Units.Shaman>();
                            Default.Trains.Add<Moonwell.Objects.Orc.Units.WitchDoctor>();
                            Default.Trains.Add<Moonwell.Objects.Orc.Units.KodoBeast>();
                            Default.Trains.Add<Moonwell.Objects.Orc.Units.WindRider>();
                            Default.Trains.Add<Moonwell.Objects.Orc.Units.Tauren>();
                            Default.Trains.Add<Moonwell.Objects.Orc.Units.SpiritWalker>();
                        }
                    }

                    public static class Uses
                    {
                        public static System.Type[] All()
                        {
                            return new[] { typeof(Builder), typeof(Crowded), typeof(Plain) };
                        }
                    }
                }
                """);

            Assert.Contains("warning: Sample.Camp: Sample.WolfA and Sample.WolfB are both at button (0, 0) of its command card, so the game moves all but the first to other places ([AllowClash] keeps it quiet)", log);
            Assert.Contains("warning: Sample.Camp: Sample.WolfA is at button (0, 0), where the item Sample.ClawA it sells is drawn and Sample.WolfB is at button (0, 0), where the item Sample.ClawA it sells is drawn, so the game draws Sample.WolfA and Sample.WolfB in other free places of its command card ([AllowClash] keeps it quiet)", log);
            Assert.Contains("warning: Sample.Camp: Sample.WolfA and Sample.WolfB both have the hotkey G ([AllowClash] keeps it quiet)", log);
            Assert.Contains("warning: Sample.Camp: Sample.PlateA and Sample.PlateB are both at button", log);
            Assert.Contains("warning: Sample.Camp: Sample.ClawA and Sample.ClawB both have the hotkey K", log);
            Assert.Contains("warning: Sample.Plain: Moonwell.Objects.Orc.Units.Grunt", log);
            Assert.DoesNotContain("Sample.Plain: Moonwell.Objects.Orc.Units.Headhunter", log);
            Assert.Matches(@"warning: Sample\.Builder: Sample\.Camp and Sample\.QuietCamp are both at button \(\d, \d\) of its build menu, so the game moves all but the first to other places \(\[AllowClash\] keeps it quiet\)", log);
            Assert.Matches(@"warning: Sample\.Crowded: its command card holds 1[3-5] buttons, and has 12 places \(\[AllowClash\] keeps it quiet\)", log);
            Assert.DoesNotContain("Sample.QuietCamp:", log);
            Assert.DoesNotContain("Sample.Camp: its command card holds", log);
        }

        [Fact]
        public void an_ability_with_hide_button_set_draws_no_button_so_it_neither_clashes_nor_counts_unless_a_level_sets_it_back()
        {
            var log = Build("""
                using Moonwell.Objects;

                namespace Sample
                {
                    // Hide Button set by the class itself, with an icon and Move's place (0, 0).
                    [ObjectId("A001")]
                    public sealed class Declared : Moonwell.Objects.Creeps.Abilities.AttributeBonus
                    {
                        public Declared()
                        {
                            Default.HideButton = true;
                            Default.Icon = "ReplaceableTextures\\CommandButtons\\BTNHeroPaladin.blp";
                            Default.ButtonPositionNormalX = 0;
                            Default.ButtonPositionNormalY = 0;
                        }
                    }

                    // All Brawn's own data hides its button; this class keeps that and takes an icon and place.
                    [ObjectId("A002")]
                    public sealed class Inherited : Moonwell.Objects.Other.Abilities.AllBrawn
                    {
                        public Inherited()
                        {
                            Default.Icon = "ReplaceableTextures\\CommandButtons\\BTNHeroPaladin.blp";
                            Default.ButtonPositionNormalX = 0;
                            Default.ButtonPositionNormalY = 0;
                        }
                    }

                    // The same base with Hide Button set back to false: a button again.
                    [ObjectId("A003")]
                    public sealed class Back : Moonwell.Objects.Other.Abilities.AllBrawn
                    {
                        public Back()
                        {
                            Default.HideButton = false;
                            Default.Icon = "ReplaceableTextures\\CommandButtons\\BTNHeroPaladin.blp";
                            Default.ButtonPositionNormalX = 0;
                            Default.ButtonPositionNormalY = 0;
                        }
                    }

                    [ObjectId("h001")]
                    public sealed class WithDeclared : Moonwell.Objects.Human.Units.Footman
                    {
                        public WithDeclared()
                        {
                            Default.Abilities.Add<Declared>();
                        }
                    }

                    [ObjectId("h002")]
                    public sealed class WithInherited : Moonwell.Objects.Human.Units.Footman
                    {
                        public WithInherited()
                        {
                            Default.Abilities.Add<Inherited>();
                        }
                    }

                    [ObjectId("h003")]
                    public sealed class WithBack : Moonwell.Objects.Human.Units.Footman
                    {
                        public WithBack()
                        {
                            Default.Abilities.Add<Back>();
                        }
                    }
                }
                """);

            Assert.DoesNotContain("Sample.WithDeclared:", log);
            Assert.DoesNotContain("Sample.WithInherited:", log);
            Assert.Matches(@"warning: Sample\.WithBack: .*Sample\.Back.* at button \(0, 0\) of its command card", log);
        }

        [Fact]
        public void beyond_limits_names_a_property_as_fields_dot_the_property_or_as_a_string_and_the_class_builds()
        {
            // The form BeyondLimitsAttribute's summary shows: a plain nameof(MaxLife) is CS0103 on a declared unit.
            var log = Build("""
                using Moonwell.Objects;

                namespace Sample
                {
                    [ObjectId("h001")]
                    [BeyondLimits(nameof(Fields.MaxLife))]
                    public sealed class Giant : Moonwell.Objects.Human.Units.Footman
                    {
                        public Giant()
                        {
                            Default.MaxLife = 600000;
                        }
                    }

                    [ObjectId("h002")]
                    [BeyondLimits("MaxLife")]
                    public sealed class Titan : Moonwell.Objects.Human.Units.Footman
                    {
                        public Titan()
                        {
                            Default.MaxLife = 600000;
                        }
                    }
                }
                """);

            Assert.DoesNotContain("allows 1 to 500000", log);
        }

        [Fact]
        public void a_shop_given_sell_items_is_not_warned_of_select_hero_but_two_real_buttons_at_one_place_are()
        {
            var log = Build("""
                using Moonwell.Objects;

                namespace Sample
                {
                    // Sell Items and Sell Units draw no button, so Select Hero keeps the (0, 0) it shows at.
                    [ObjectId("n001")]
                    public sealed class Stall : Moonwell.Objects.Other.Units.GoblinMerchant
                    {
                        public Stall()
                        {
                            Default.Abilities.Add<Moonwell.Objects.Other.Abilities.SellItems>();
                            Default.Abilities.Add<Moonwell.Objects.Other.Abilities.SellUnits>();
                        }
                    }

                    [ObjectId("A001")]
                    public sealed class Smash : Moonwell.Objects.Human.Abilities.StormBolt
                    {
                        public Smash()
                        {
                            Default.ButtonPositionNormalX = 0;
                            Default.ButtonPositionNormalY = 0;
                        }
                    }

                    [ObjectId("n002")]
                    public sealed class Counter : Moonwell.Objects.Other.Units.GoblinMerchant
                    {
                        public Counter()
                        {
                            Default.Abilities.Add<Moonwell.Objects.Other.Abilities.SellItems>();
                            Default.Abilities.Add<Smash>();
                        }
                    }
                }
                """);

            // The untouched merchant's 11 items and Select Hero fill the card, so its stock alone is nothing to warn of.
            Assert.DoesNotContain("Sample.Stall:", log);
            Assert.Contains("warning: Sample.Counter: it sells 11 things and has 1 other button, but its command card has 11 places for them (Select Hero is drawn at (3, 2)), so the game draws nothing for Sample.Smash and gives no message ([AllowClash] keeps it quiet)", log);
            Assert.DoesNotContain("SellItems and", log);
        }

        [Fact]
        public void a_shop_whose_card_is_full_is_warned_of_what_the_game_leaves_out_without_a_message()
        {
            var log = Build(Shop(
                sells: "Default.Sells.Add<Claw>();",
                smash: "Default.ButtonPositionNormalX = 3; Default.ButtonPositionNormalY = 1;"));

            // The merchant's 11 items fill the 11 places beside Select Hero, so the twelfth item and the ability are not drawn.
            Assert.Contains("warning: Sample.Bazaar: it sells 12 things and has 1 other button, but its command card has 11 places for them (Select Hero is drawn at (3, 2)), so the game draws nothing for Sample.Claw and Sample.Smash and gives no message ([AllowClash] keeps it quiet)", log);
        }

        [Fact]
        public void a_shop_with_free_places_is_warned_that_an_ability_at_a_sold_items_place_is_drawn_elsewhere()
        {
            var log = Build(Shop(
                sells: "Default.Sells.Set<Claw, Plate>();",
                smash: "Default.ButtonPositionNormalX = 0; Default.ButtonPositionNormalY = 0;"));

            Assert.Contains("warning: Sample.Bazaar: Sample.Smash is at button (0, 0), where the item Sample.Claw it sells is drawn, so the game draws Sample.Smash in another free place of its command card ([AllowClash] keeps it quiet)", log);
            Assert.DoesNotContain("draws nothing for", log);
        }

        [Fact]
        public void a_shop_that_sells_a_placed_item_at_the_place_an_earlier_one_takes_is_warned_that_it_is_drawn_elsewhere()
        {
            var log = Build(Shop(
                sells: "Default.Sells.Set<Claw, Plate, Fang>();",
                smash: "Default.ButtonPositionNormalX = 3; Default.ButtonPositionNormalY = 1;"));

            // Claw and Plate have no place, so they take (0, 0) and (1, 0), and Fang's own (1, 0) is gone.
            Assert.Contains("warning: Sample.Bazaar: Sample.Fang is at button (1, 0), where the item Sample.Plate it sells, ahead of it, is drawn, so the game draws Sample.Fang in another free place of its command card ([AllowClash] keeps it quiet)", log);
            Assert.DoesNotContain("draws nothing for", log);
            Assert.DoesNotContain("Sample.Smash is at", log);
        }

        [Fact]
        public void a_shop_whose_things_all_have_places_and_whose_abilities_find_theirs_free_is_not_warned_of_them()
        {
            var log = Build(Shop(
                sells: "Default.Sells.Set<Claw, Fang>();",
                smash: "Default.ButtonPositionNormalX = 1; Default.ButtonPositionNormalY = 1;"));

            // Only the places are in question: the hotkeys of the standard stock are no part of it.
            Assert.DoesNotMatch(@"Sample\.Bazaar: .*(draws nothing|where the (item|unit)|another free place)", log);
        }

        // A merchant (Select Hero, and a place for 11 more) given one ability, with items Claw and Plate (no place) and Fang (at (1, 0)).
        private static string Shop(string sells, string smash)
        {
            return $$"""
                using Moonwell.Objects;

                namespace Sample
                {
                    [ObjectId("A001")]
                    public sealed class Smash : Moonwell.Objects.Human.Abilities.StormBolt
                    {
                        public Smash()
                        {
                            {{smash}}
                        }
                    }

                    [ObjectId("I001")]
                    public sealed class Claw : Moonwell.Objects.Items.ClawsOfAttack3
                    {
                    }

                    [ObjectId("I002")]
                    public sealed class Plate : Moonwell.Objects.Items.ClawsOfAttack3
                    {
                    }

                    [ObjectId("I003")]
                    public sealed class Fang : Moonwell.Objects.Items.ClawsOfAttack3
                    {
                        public Fang()
                        {
                            Default.ButtonPositionX = 1;
                            Default.ButtonPositionY = 0;
                        }
                    }

                    [ObjectId("n003")]
                    public sealed class Bazaar : Moonwell.Objects.Other.Units.GoblinMerchant
                    {
                        public Bazaar()
                        {
                            Default.Abilities.Add<Smash>();
                            {{sells}}
                        }
                    }
                }
                """;
        }

        [Fact]
        public void a_placeholder_key_in_the_wrong_case_or_with_no_column_is_a_warning()
        {
            var log = Build("""
                namespace Sample
                {
                    [Moonwell.Objects.ObjectId("A001")]
                    public sealed class Bolt : Moonwell.Objects.Human.Abilities.StormBolt
                    {
                        public Bolt()
                        {
                            Default.TooltipLearnExtended = "<Aslo,dur1> <Aslo,Dur1> <A001,dur1> <A001,Duration1> <A001,DataA3,%> <AHtb,Cool1>";
                        }
                    }
                }
                """);

            var warnings = log.Split('\n').Where(line => line.StartsWith("warning: Sample.Bolt:", StringComparison.Ordinal)).Select(line => line.Trim()).ToList();
            Assert.Equal(
                new[]
                {
                    "warning: Sample.Bolt: arut has the placeholder <Aslo,dur1>, and the game shows 0 for a standard ability's key in that case: write Dur1",
                    "warning: Sample.Bolt: arut has the placeholder <A001,Duration1>, and an ability has no Duration column, so the game shows 0 (the keys are DataA1 to DataT1, Dur1, HeroDur1, Cool1, Cost1, Rng1, Area1, Cast1, BuffID1, EfctID1, UnitID1 and so on)",
                },
                warnings);
        }

        [Theory]
        [InlineData("Deals <A0O1,DataA1> damage.", "Sample.Bolt: arut has the placeholder <A0O1,DataA1>, which names no object, and the game shows 0 there (ids are case-sensitive)")]
        [InlineData("Deals <AHtb,DataA1> and <A001,DataA4> damage.", "Sample.Bolt: arut has the placeholder <A001,DataA4>, a level past the 3 levels of A001, and the game shows 0 or another level's number there")]
        public void a_placeholder_of_no_object_or_level_fails_the_build(string text, string expected)
        {
            var copy = folders.TemporaryCopyOfSample();
            File.WriteAllText(Path.Combine(copy, "Objects.cs"), $$"""
                namespace Sample
                {
                    [Moonwell.Objects.ObjectId("A001")]
                    public sealed class Bolt : Moonwell.Objects.Human.Abilities.StormBolt
                    {
                        public Bolt()
                        {
                            Default.TooltipLearnExtended = "{{text}} <A001,DataA3,%>";
                        }
                    }
                }
                """);

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(copy, new BuildOptions(), TextWriter.Null));

            Assert.Equal(expected, error.Message);
        }

        [Theory]
        [InlineData("Default.AttackDamageIncrease = 0.37f;")]
        [InlineData("Default.AttackDamageIncrease = Levels(0.37f);")]
        [InlineData("Default.Set(\"Cac1\", 1, 0.37f);")]
        public void cac1_on_an_ability_based_on_adca_fails_the_build_as_the_game_ignores_it(string put)
        {
            var copy = folders.TemporaryCopyOfSample();
            File.WriteAllText(Path.Combine(copy, "Objects.cs"), $$"""
                using Moonwell.Objects;

                namespace Sample
                {
                    [ObjectId("A001")]
                    public sealed class Aura : Moonwell.Objects.Other.Abilities.ItemDarkCommandersAura
                    {
                        public Aura()
                        {
                            {{put}}
                        }
                    }
                }
                """);

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(copy, new BuildOptions(), TextWriter.Null));

            Assert.Equal("Sample.Aura: Cac1 is read only on ACac; an ability based on ADCa ignores it (seen in the game, 3.0.1.24371): base the ability on ACac to set it", error.Message);
        }

        [Fact]
        public void cac1_on_an_ability_based_on_acac_builds_and_so_does_adca_left_as_it_is()
        {
            var copy = folders.TemporaryCopyOfSample();
            File.WriteAllText(Path.Combine(copy, "Objects.cs"), """
                using Moonwell.Objects;

                namespace Sample
                {
                    [ObjectId("A001")]
                    [AllowUnused]
                    public sealed class Aura : Moonwell.Objects.Creeps.Abilities.CommandAura
                    {
                        public Aura()
                        {
                            Default.AttackDamageIncrease = 0.37f;
                        }
                    }

                    [ObjectId("A002")]
                    [AllowUnused]
                    public sealed class Dark : Moonwell.Objects.Other.Abilities.ItemDarkCommandersAura
                    {
                        public Dark()
                        {
                            Default.AttackDamageIncrease = 5f;
                            Default.MeleeBonus = false;
                        }
                    }
                }
                """);

            MapBuild.Run(copy, new BuildOptions(), TextWriter.Null);
        }

        [Theory]
        [InlineData("Default.Set(\"Oac1\", 1f);", "Objects.cs:11: Sample.Aura's constructor threw: StandardAbility has no field Oac1 (Parameter 'field')")]
        [InlineData("Default.Set(\"Oac1\", 1, 1f);", "Objects.cs:11: Sample.Aura's constructor threw: StandardAbility has no field Oac1 (Parameter 'field')")]
        public void a_field_the_metadata_does_not_have_fails_the_build_naming_it_and_the_class(string put, string expected)
        {
            var copy = folders.TemporaryCopyOfSample();
            // MW0049 refuses an id the metadata does not have while compiling; the pragma leaves it to Set, which refuses it as the constructor runs in the build.
            File.WriteAllText(Path.Combine(copy, "Objects.cs"), $$"""
                #pragma warning disable MW0049
                using Moonwell.Objects;

                namespace Sample
                {
                    [ObjectId("A001")]
                    public sealed class Aura : Moonwell.Objects.Other.Abilities.ItemDarkCommandersAura
                    {
                        public Aura()
                        {
                            {{put}}
                        }
                    }
                }
                """);

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(copy, new BuildOptions(), TextWriter.Null));

            Assert.Equal(expected, error.Message);
        }

        private const string SpareObjects = """
            using Moonwell.Objects;

            namespace Sample
            {
                [ObjectId("A002")]
                public sealed class Spare : Moonwell.Objects.Human.Abilities.HolyLight
                {
                }
            }
            """;

        private const string Unused = "Sample.Spare is declared but nothing uses it";

        [Fact]
        public void an_imported_map_whose_old_script_cannot_be_read_gets_no_nothing_uses_it()
        {
            var log = Build(SpareObjects, copy => WriteLibrary(copy, "local a = 1\nfunction f() end\n"));

            Assert.DoesNotContain(Unused, log);
        }

        [Fact]
        public void check_unused_reports_unused_classes_even_with_an_unreadable_old_script()
        {
            var copy = folders.TemporaryCopyOfSample();
            WriteLibrary(copy, "local a = 1\nfunction f() end\n");
            File.WriteAllText(Path.Combine(copy, "Objects.cs"), SpareObjects);
            var log = new StringWriter();
            MapBuild.Run(copy, new BuildOptions { CheckUnused = true }, log);

            Assert.Contains(Unused, log.ToString());
        }

        [Fact]
        public void an_imported_map_whose_old_script_can_be_read_still_gets_it()
        {
            var log = Build(SpareObjects, copy => WriteLibrary(copy, "function InitGlobals()\nend\n"));

            Assert.Contains(Unused, log);
        }

        [Theory]
        [InlineData("CreateUnit(Player(0), FourCC(\"A002\"), 0.0, 0.0, 0.0)")]
        [InlineData("CreateUnit(Player(0), FourCC('A002'), 0.0, 0.0, 0.0)")]
        public void a_class_the_readable_old_script_names_by_its_id_is_used(string call)
        {
            var log = Build(SpareObjects, copy => WriteLibrary(copy, "function InitGlobals()\n    " + call + "\nend\n"));

            Assert.DoesNotContain(Unused, log);
        }

        [Fact]
        public void a_class_the_readable_old_script_names_only_by_another_id_is_still_unused()
        {
            var log = Build(SpareObjects, copy => WriteLibrary(copy, "function InitGlobals()\n    CreateUnit(Player(0), FourCC(\"A009\"), 0.0, 0.0, 0.0)\nend\n"));

            Assert.Contains(Unused, log);
        }

        [Fact]
        public void a_class_an_object_the_files_keep_names_is_used()
        {
            var log = Build(SpareObjects, copy =>
            {
                // World Editor's unit h900, which no class declares, lists the ability A002 a class declares.
                var source = new UnitObjectData(ObjectDataFormatVersion.v3);
                var unit = new SimpleObjectModification { OldId = BitConverter.ToInt32(Encoding.ASCII.GetBytes("hpea")), NewId = BitConverter.ToInt32(Encoding.ASCII.GetBytes("h900")) };
                unit.Unk.Add(0);
                unit.Modifications.Add(new SimpleObjectDataModification { Id = BitConverter.ToInt32(Encoding.ASCII.GetBytes("uabi")), Type = ObjectDataType.String, Value = "A002,Aatk" });
                source.NewUnits.Add(unit);
                using var stream = File.Create(Path.Combine(copy, "map", "war3map.w3u"));
                using var writer = new BinaryWriter(stream, Encoding.UTF8);
                writer.Write(source);
            });

            Assert.DoesNotContain(Unused, log);
        }

        [Fact]
        public void a_standard_class_alone_leaves_an_imported_maps_object_files_and_log_as_they_are()
        {
            // The same map twice: the typed API names the standard Invulnerable, the id API gives its id. Neither declares a class.
            var typed = BuildImported("unit.AddAbility<Moonwell.Objects.Other.Abilities.Invulnerable>();", out var typedStaged);
            var byId = BuildImported("unit.AddAbility(Moonwell.ObjectTypes.FourCC(\"Avul\"));", out var byIdStaged);

            Assert.DoesNotContain("keeps", typed);
            Assert.DoesNotContain("kept:", typed);
            Assert.Equal(byId, typed);
            foreach (var file in new[] { "war3map.w3u", "war3mapSkin.w3u" })
            {
                Assert.Equal(File.ReadAllBytes(Path.Combine(byIdStaged, file)), File.ReadAllBytes(Path.Combine(typedStaged, file)));
            }
        }

        private string BuildImported(string call, out string staged)
        {
            var copy = folders.TemporaryCopyOfSample();
            WriteLibrary(copy, "function InitGlobals()\nend\n");
            File.WriteAllText(Path.Combine(copy, "Objects.cs"), "namespace Sample { }\n");
            File.WriteAllText(Path.Combine(copy, "Uses.cs"), "namespace Sample { public static class Uses { public static void Give(Moonwell.Unit unit) { " + call + " } } }\n");
            foreach (var name in new[] { "war3map.w3u", "war3mapSkin.w3u" })
            {
                var source = new UnitObjectData(ObjectDataFormatVersion.v3);
                foreach (var id in new[] { "h900", "h901", "h902" })
                {
                    var unit = new SimpleObjectModification { OldId = BitConverter.ToInt32(Encoding.ASCII.GetBytes("hpea")), NewId = BitConverter.ToInt32(Encoding.ASCII.GetBytes(id)) };
                    unit.Unk.Add(0);
                    unit.Modifications.Add(new SimpleObjectDataModification { Id = BitConverter.ToInt32(Encoding.ASCII.GetBytes("unam")), Type = ObjectDataType.String, Value = "Kept " + id });
                    source.NewUnits.Add(unit);
                }

                using var stream = File.Create(Path.Combine(copy, "map", name));
                using var writer = new BinaryWriter(stream, Encoding.UTF8);
                writer.Write(source);
            }

            var log = new StringWriter();
            MapBuild.Run(copy, new BuildOptions(), log);
            staged = Path.Combine(copy, "build", "Sample");
            return string.Join("|", log.ToString().Split('\n').Where(line => line.StartsWith("warning:", StringComparison.Ordinal) || line.StartsWith("kept:", StringComparison.Ordinal)).Select(line => line.TrimEnd().Replace(copy, "<copy>", StringComparison.Ordinal)));
        }

        private static void WriteLibrary(string copy, string text)
        {
            Directory.CreateDirectory(Path.Combine(copy, "lua"));
            File.WriteAllText(Path.Combine(copy, "lua", "old_map.lua"), text);
        }

        private string Build(string objects, Action<string>? prepare = null)
        {
            var copy = folders.TemporaryCopyOfSample();
            prepare?.Invoke(copy);
            File.WriteAllText(Path.Combine(copy, "Objects.cs"), objects);
            var log = new StringWriter();
            MapBuild.Run(copy, new BuildOptions(), log);
            return log.ToString();
        }
    }
}
