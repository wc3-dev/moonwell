namespace Moonwell.Analyzers.Tests;

/// <summary>
/// A unit's or item's Default inside Local.For: the default object of a class that is never registered (no [ObjectId]) is made
/// at its first read by that class's constructor, so each such class of the map's the object may be has its constructor
/// checked as a new's. A registered class's default is read from the object made when the map starts, which runs none.
/// </summary>
public class DefaultReadTests
{
    private const string Classes = """
        using Moonwell;
        using Moonwell.Objects;

        namespace Map
        {
            public class Captain : Human.Units.Footman
            {
                public Captain()
                {
                    Game.Instance.After(1.0f, () => { });
                }
            }

            [ObjectId("h001")]
            public class Sentry : Human.Units.Footman
            {
                public Sentry()
                {
                    Game.Instance.After(1.0f, () => { });
                }
            }

            public class Squire : Human.Units.Footman
            {
                public Squire()
                {
                    Default.MaxLife = 300;
                }
            }

            public class Flask : Items.ClarityPotion
            {
                public Flask()
                {
                    Default.Charges = 2;
                }
            }

            public static class Code
            {
                public static void Run(Player p, Unit unit, Squire squire, Item item)
                {
                    BODY
                }
            }
        }
        """;

    [Fact]
    public void a_units_default_whose_class_may_be_one_that_starts_a_timer_is_mw0001()
    {
        Assert.Equal(new[] { "MW0001: unit.Default" }, MapCode.CheckFile(Classes.Replace("BODY", "Local.For(p, () => { var life = unit.Default.MaxLife; });")));
    }

    [Fact]
    public void a_default_of_a_type_only_classes_that_declare_may_be_and_an_items_are_allowed()
    {
        Assert.Empty(MapCode.CheckFile(Classes.Replace("BODY", "Local.For(p, () => { var life = squire.Default.MaxLife + item.Default.Charges; });")));
    }

    [Fact]
    public void a_registered_classs_default_runs_no_constructor_so_it_is_not_followed_as_a_new()
    {
        // The constructor starts a timer, which a declared class's constructor may not (MW0070), but a read of its default is no new.
        var found = MapCode.CheckFile(Classes.Replace("Unit unit, Squire squire", "Sentry sentry, Squire squire").Replace("BODY", "Local.For(p, () => { var life = sentry.Default.MaxLife + Unit.DefaultOf<Sentry>().MaxLife; });"));
        Assert.DoesNotContain(found, line => line.StartsWith("MW0001", System.StringComparison.Ordinal));
    }
}
