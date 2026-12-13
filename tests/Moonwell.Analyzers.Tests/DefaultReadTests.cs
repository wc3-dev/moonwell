namespace Moonwell.Analyzers.Tests;

/// <summary>
/// A unit's or item's Default inside Local.For: the default object of the class the object came in as, made at its first
/// read by that class's constructor, so each class of the map's the object may be has its constructor checked as a new's.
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
}
