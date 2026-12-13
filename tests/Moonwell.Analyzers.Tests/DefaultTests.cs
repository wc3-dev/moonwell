namespace Moonwell.Analyzers.Tests;

/// <summary>MW0054: a set through a type's Default anywhere but a declared class's constructor and a setup helper that is given the fields.</summary>
public class DefaultTests
{
    private const string Classes = """
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Guard : Human.Units.Footman { }

                public class Champion : Human.Units.Paladin { }

                public class Sentry : Items.ClawsOfAttack15 { }

                public class Bolt : Human.Abilities.StormBolt { }

                public static class Code
                {
                    public static void Run(Guard guard, Champion champion, Sentry sentry, Bolt bolt)
                    {
            """;

    private const string End = """
                    }
                }
            }
            """;

    [Fact]
    public void a_set_through_a_default_in_run_time_code_is_mw0054()
    {
        var found = MapCode.CheckFile(Classes + """
                        guard.Default.MaxLife = 500;
                        sentry.Default.Charges += 1;
                        champion.Default.MaxMana = 10;
                        StandardUnit.DefaultOf<Guard>().MaxMana = 5;
                        StandardUnit.DefaultOf<Guard>().Damage = 12;
                        bolt.Default.Damage = 5f;
                        bolt.Default.Set("acdn", 1, 2f);
                        bolt.Default.Describe("Bolt", tip => "Hits");
                        guard.Default.Abilities.Add<Human.Abilities.StormBolt>();
                        guard.Default.Abilities.At(2).Clear();
                        (guard.Default.MaxLife, var life) = (5, 6);
                        var read = guard.Default.MaxLife + guard.Default.Abilities.Count + bolt.Default.Damage[1];
            """ + End);

        Assert.Equal(new[]
        {
            "MW0054: guard.Default.MaxLife",
            "MW0054: sentry.Default.Charges",
            "MW0054: champion.Default.MaxMana",
            "MW0054: StandardUnit.DefaultOf<Guard>().MaxMana",
            "MW0054: StandardUnit.DefaultOf<Guard>().Damage",
            "MW0054: bolt.Default.Damage",
            "MW0054: bolt.Default.Set(\"acdn\", 1, 2f)",
            "MW0054: bolt.Default.Describe(\"Bolt\", tip => \"Hits\")",
            "MW0054: guard.Default.Abilities.Add<Human.Abilities.StormBolt>()",
            "MW0054: guard.Default.Abilities.At(2).Clear()",
            "MW0054: guard.Default.MaxLife",
        }, found);
    }

    [Fact]
    public void a_set_on_its_own_default_in_a_declared_constructor_is_accepted()
    {
        Assert.Empty(MapCode.CheckFile("""
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Guard : Human.Units.Footman
                {
                    public Guard()
                    {
                        Default.MaxLife = 5;
                        this.Default.Armor += 1;
                        StandardUnit.DefaultOf<Guard>().MaxMana = 5;
                        Default.Abilities.Add<Human.Abilities.StormBolt>();
                        Default.Set("ua1b", 7);
                        var fields = Default;
                        fields.Damage = 3;
                        Local();

                        void Local()
                        {
                            Default.GoldCost = 100;
                        }
                    }
                }

                public class Bolt : Human.Abilities.StormBolt
                {
                    public Bolt()
                    {
                        Default.Damage = Levels(75f, 150f, 225f);
                        Default.Describe("Bolt", tip => $"Deals {tip[Default.Damage]} damage.");
                    }
                }
            }
            """));
    }

    [Fact]
    public void a_set_on_another_classs_default_or_in_a_lambda_or_a_method_of_a_declared_class_is_mw0054()
    {
        var found = MapCode.CheckFile("""
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman { }

                public class Guard : Human.Units.Footman
                {
                    public Guard(Guard other)
                    {
                        other.Default.MaxLife = 5;
                        StandardUnit.DefaultOf<Mage>().MaxMana = 5;
                        Action later = () => Default.MaxMana = 1;
                    }

                    public Guard()
                    {
                        Fill();
                    }

                    private void Fill()
                    {
                        Default.Damage = 2;
                    }

                    protected override void OnCreated()
                    {
                        Default.GoldCost = 3;
                    }
                }
            }
            """);

        Assert.Equal(new[]
        {
            "MW0054: other.Default.MaxLife",
            "MW0054: StandardUnit.DefaultOf<Mage>().MaxMana",
            "MW0054: Default.MaxMana",
            "MW0054: Default.Damage",
            "MW0054: Default.GoldCost",
        }, found);
    }

    [Fact]
    public void a_setup_helper_that_is_given_the_fields_sets_them_and_a_constructor_calls_it_with_default()
    {
        Assert.Empty(MapCode.CheckFile("""
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public static class Look
                {
                    public static void Tough(StandardUnit.Fields fields, int bonus)
                    {
                        fields.MaxLife += bonus;
                        fields.Set("ua1b", 9);
                        fields.Name = "Tough";
                    }

                    public static void Strong(Human.Abilities.StormBolt.Fields fields)
                    {
                        fields.Damage = 90f;
                        fields.Describe("Strong", tip => "Hits");
                    }
                }

                public class Guard : Human.Units.Footman
                {
                    public Guard()
                    {
                        Look.Tough(Default, 50);
                    }
                }
            }
            """));
    }

    [Fact]
    public void a_value_read_from_a_default_is_not_a_set()
    {
        Assert.Empty(MapCode.CheckFile(Classes + """
                        var life = guard.Default.MaxLife + champion.Default.Strength + sentry.Default.Charges;
                        var name = guard.TypeDefault.Name + Unit.DefaultOf<Guard>().Name + Item.DefaultOf<Sentry>().Name;
                        var damage = bolt.Default.Damage[2] + StandardUnit.DefaultOf<Guard>().Damage;
                        guard.MaxLife = 20;
                        champion.Strength += 2;
            """ + End));
    }

    [Fact]
    public void a_name_read_from_a_local_holding_a_default_object_is_not_mw0002()
    {
        Assert.Empty(MapCode.CheckFile(Classes + """
                        var unitDefault = Unit.DefaultOf<Guard>();
                        var standardDefault = StandardUnit.DefaultOf<Guard>();
                        var itemDefault = Item.DefaultOf<Sentry>();
                        var standardItem = StandardItem.DefaultOf<Sentry>();
                        var names = unitDefault.Name + standardDefault.Name + itemDefault.Name + standardItem.Name;
            """ + End));
    }

    [Fact]
    public void a_name_read_from_a_live_unit_is_still_mw0002()
    {
        Assert.Equal(new[] { "MW0002: guard.Name" }, MapCode.CheckFile(Classes + """
                        var live = guard.Name;
                        var unitDefault = Unit.DefaultOf<Guard>();
                        var shown = unitDefault.Name;
            """ + End));
    }
}
