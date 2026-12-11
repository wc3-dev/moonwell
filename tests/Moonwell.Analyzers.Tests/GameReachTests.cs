namespace Moonwell.Analyzers.Tests;

/// <summary>MW0070: the constructor of a declared class, which the build runs on .NET with no game, reaches the game.</summary>
public class GameReachTests
{
    private static List<string> Found(string source) =>
        MapCode.CheckFile(source).Where(found => found.StartsWith("MW0070", StringComparison.Ordinal)).ToList();

    [Fact]
    public void a_native_called_in_the_constructor_or_through_the_maps_own_code_is_an_error()
    {
        Assert.Equal(new[] { "MW0070: CreateTimer", "MW0070: Prepare", "MW0070: new Spy()" }, Found("""
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Spy : UnitComponent
                {
                    public Spy()
                    {
                        Natives.CreateTimer();
                    }
                }

                public class Mage : Human.Units.Footman
                {
                    public Mage()
                    {
                        Natives.CreateTimer();
                        Prepare();
                        Components.Add(new Spy());
                    }

                    private void Prepare()
                    {
                        Helper.Start();
                    }
                }

                public static class Helper
                {
                    public static void Start()
                    {
                        Natives.CreateTimer();
                    }
                }
            }
            """));
    }

    [Fact]
    public void the_message_names_the_way_through_the_maps_code()
    {
        var message = MapCode.MessagesOfFile("""
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    public Mage()
                    {
                        Prepare();
                    }

                    private void Prepare()
                    {
                        Natives.CreateTimer();
                    }
                }
            }
            """).Single(text => text.Contains("reaches the game", StringComparison.Ordinal));

        Assert.StartsWith("'Prepare' reaches the game through Mage.Prepare: Natives.CreateTimer needs it", message);
    }

    [Fact]
    public void a_member_marked_to_change_the_game_is_an_error_and_one_marked_build_safe_is_not()
    {
        Assert.Equal(new[] { "MW0070: Open" }, Found("""
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    public static readonly Stat Rage = new Stat("Rage", 0, least: 0, most: 100);

                    public Mage()
                    {
                        var stat = new Stat("Fury", 0);
                        GameCache.Open("a");
                    }
                }
            }
            """));
    }

    [Fact]
    public void a_lambda_a_class_that_is_not_declared_and_plain_code_are_not_reported()
    {
        Assert.Empty(Found("""
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    public Mage()
                    {
                        Name = "Mage " + Math.Max(1, 2);
                        Action later = () => Natives.CreateTimer();
                        Components.Add(new Calm());
                    }
                }

                public class Calm : UnitComponent
                {
                }

                public class Plain
                {
                    public Plain()
                    {
                        Natives.CreateTimer();
                    }
                }
            }
            """));
    }
}
