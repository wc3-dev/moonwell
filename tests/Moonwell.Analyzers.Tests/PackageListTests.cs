namespace Moonwell.Analyzers.Tests;

/// <summary>
/// Moonwell's packages on the analyzer's list: inside Local.For a member of one is refused unless it is marked safe. Each
/// package has a call that plainly changes what the machines share refused, and a read it marks allowed.
/// </summary>
public class PackageListTests
{
    private const string Members = """
            public static Moonwell.Json.JsonObject Shared = new Moonwell.Json.JsonObject();

            public static void Spells(Player p, Moonwell.Spells.Bolt bolt, Cast cast)
            {
                Local.For(p, () => bolt.OnCast(cast));
                Local.For(p, () => { var speed = bolt.Speed.At(cast.Level) + bolt.Damage.At(cast.Level); });
            }

            public static void Procgen(Player p, Moonwell.Procgen.TerrainGenerator generator, Bounds area)
            {
                Local.For(p, () => generator.Make(area, Game.Instance));
                Local.For(p, () => { var seed = generator.Seed + (int)generator.EdgeFade + generator.Tiles.Count; });
            }

            public static void Json(Player p)
            {
                Local.For(p, () =>
                {
                    var made = new Moonwell.Json.JsonObject();
                    made.Add("shared", Shared);
                });
                Local.For(p, () =>
                {
                    var made = new Moonwell.Json.JsonObject { ["gold"] = 25 };
                    made.Add("items", new Moonwell.Json.JsonArray { 1, 2 });
                    var text = Moonwell.Json.JsonNode.Parse(made.ToJsonString())!["gold"]!.GetValue<int>() + Shared.Count;
                });
            }

            public static void Pathing(Player p)
            {
                Local.For(p, () => Paths.Wall(0f, 0f, 512f, 0f, Game.Instance));
                Local.For(p, () => { var size = Paths.CollisionOf(1); });
            }

            public static void Objects(Player p, Moonwell.Objects.ObjectList<Ability> abilities, Moonwell.Objects.Levels<float> cooldown)
            {
                Local.For(p, () => abilities.Add<Moonwell.Objects.Human.Abilities.AerialShackles>());
                Local.For(p, () => { var read = abilities.Count + cooldown[1] + Moonwell.Objects.StandardUnit.DefaultOf<Moonwell.Objects.Human.Units.Footman>().GoldCost; });
            }
        """;

    [Fact]
    public void a_change_by_a_package_inside_local_for_is_refused_and_a_read_it_marks_is_allowed()
    {
        Assert.Equal(new[]
        {
            "MW0001: bolt.OnCast(cast)",
            "MW0001: generator.Make(area, Game.Instance)",
            "MW0048: Shared",
            "MW0001: Paths.Wall(0f, 0f, 512f, 0f, Game.Instance)",
            "MW0001: abilities.Add<Moonwell.Objects.Human.Abilities.AerialShackles>()",
        }, MapCode.Check("", Members).Where(found => !found.StartsWith("MW0047", StringComparison.Ordinal)));
    }
}
