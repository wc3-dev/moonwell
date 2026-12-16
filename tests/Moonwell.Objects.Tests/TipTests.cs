namespace Moonwell.Objects.Tests
{
    /// <summary>Storm Bolt (a hero ability of 3 levels, 75 mana and a 9 second cooldown at each) described by a map.</summary>
    public class DescribedBolt : Moonwell.Objects.Human.Abilities.StormBolt
    {
        public DescribedBolt()
        {
            Default.Damage = Levels(75f, 150f, 225f);
            Default.Cooldown = Levels(9f, 8f, 1f);
            Default.Describe("Smite", tip => $"Deals {tip[Default.Damage]} damage, {tip.Percent(0.25f)} more to {tip[Default.ManaCost]} foes, level {tip.Level}.", TipLines.ManaCost | TipLines.Cooldown | TipLines.Area);
        }
    }

    /// <summary>Defend, a unit's ability of one level, described by a map.</summary>
    public class DescribedDefend : Moonwell.Objects.Human.Abilities.Defend
    {
        public DescribedDefend()
        {
            Default.Describe("Guard", tip => $"Blocks {tip.Percent(PerLevel(level => 0.1f * level))} of the damage.", TipLines.Cooldown);
        }
    }

    [Collection(StandardValuesCollection.Name)]
    public class TipTests
    {
        private const string Gold = "|cffffcc00";

        [Fact]
        public void a_hero_ability_gets_a_title_and_a_text_for_each_level_and_the_learn_tooltips()
        {
            var bolt = new DescribedBolt();

            Assert.Equal($"Smite - [{Gold}Level 2|r]", bolt.Default.Tooltip[2]);
            Assert.Equal(
                $"Deals {Gold}150|r damage, {Gold}25|r% more to {Gold}75|r foes, level 2.|n|nMana: {Gold}75|r|nCooldown: {Gold}8|r seconds",
                bolt.Default.TooltipExtended[2]);
            Assert.Equal($"Learn Smite - [{Gold}Level %d|r]", bolt.Default.TooltipLearn);
            Assert.Equal(
                "Deals 75/150/225 damage, 25% more to 75 foes, level 0.|n|nMana: 75|nCooldown: 9/8/1 seconds",
                bolt.Default.TooltipLearnExtended);
        }

        [Fact]
        public void a_line_of_one_second_is_singular_and_a_line_of_0_is_left_out()
        {
            var bolt = new DescribedBolt();

            Assert.EndsWith($"Cooldown: {Gold}1|r second", bolt.Default.TooltipExtended[3]);
            Assert.DoesNotContain("Area", bolt.Default.TooltipLearnExtended);
        }

        [Fact]
        public void a_units_ability_of_one_level_is_titled_by_its_name_alone()
        {
            var defend = new DescribedDefend();

            Assert.Equal("Guard", defend.Default.Tooltip[1]);
            Assert.Equal($"Blocks {Gold}10|r% of the damage.", defend.Default.TooltipExtended[1]);
            Assert.Equal(1, defend.Default.TooltipExtended.Count);
        }

        [Fact]
        public void a_given_title_stays_and_the_rest_is_described()
        {
            Assert.Equal("Buy Cheese", new TitledPotion().Default.Tooltip);
            Assert.Contains("Restores", new TitledPotion().Default.TooltipExtended);
            var bolt = new TitledBolt();
            Assert.Equal("Smite!", bolt.Default.Tooltip[3]);
            Assert.Equal("Learn Smite - [|cffffcc00Level %d|r]", bolt.Default.TooltipLearn);
        }

        [Fact]
        public void a_helper_puts_a_field_by_id_on_the_object_it_is_given()
        {
            var bolt = new TitledBolt();

            Setup.Quicken(bolt);

            Assert.Equal(2f, bolt.Default.Cooldown[1]);
        }
    }

    /// <summary>A potion of a map's own with a title of its own over Describe's.</summary>
    public class TitledPotion : Moonwell.Objects.Items.AlleriasFluteOfAccuracy
    {
        public TitledPotion()
        {
            Default.Describe("Cheese", tip => "Restores " + tip.Number(250) + " life.", "Buy Cheese");
        }
    }

    /// <summary>Storm Bolt with a title of its own over Describe's.</summary>
    public class TitledBolt : Moonwell.Objects.Human.Abilities.StormBolt
    {
        public TitledBolt()
        {
            Default.Describe("Smite", tip => "Hits.", "Smite!");
        }
    }

    /// <summary>A helper shared by classes of different bases puts a field by its id on the object it is given.</summary>
    public static class Setup
    {
        public static void Quicken(StandardAbility ability)
        {
            ability.Default.Set("acdn", 1, 2f);
        }
    }
}
