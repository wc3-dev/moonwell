namespace Moonwell.Analyzers.Tests;

/// <summary>MW0067: ObjectTypes.IdOf&lt;T&gt;() in code the game runs while it makes the map, before it registers the object classes (J294).</summary>
public class RegistrationTests
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using Moonwell;

        namespace MyMap
        {
            public sealed class Blink : Ability { }
        """;

    private static List<string> Found(string body) => MapCode.CheckFile(Head + "\n" + body + "\n}\n");

    [Fact]
    public void a_static_field_of_the_map_class_is_refused()
    {
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public sealed class Settings : Map
            {
                private static readonly int BlinkId = ObjectTypes.IdOf<Blink>();
            }
            """));
    }

    [Fact]
    public void a_static_property_and_a_static_constructor_of_the_map_class_are_refused()
    {
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()", "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public sealed class Settings : Map
            {
                private static int First { get; } = ObjectTypes.IdOf<Blink>();
                private static readonly int Second;
                static Settings() { Second = ObjectTypes.IdOf<Blink>(); }
            }
            """));
    }

    [Fact]
    public void a_class_the_constructor_makes_is_refused_for_its_static_field()
    {
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public sealed class Spawner : GameComponent
            {
                private static readonly int BlinkId = ObjectTypes.IdOf<Blink>();
            }

            public sealed class Settings : Map
            {
                public Settings() { Components.Add(new Spawner()); }
            }
            """));
    }

    [Fact]
    public void a_class_the_constructor_reaches_through_a_call_or_a_static_read_is_refused()
    {
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()", "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public static class Ids
            {
                public static readonly int Blink = ObjectTypes.IdOf<Blink>();
            }

            public static class Helper
            {
                public static int Load() => Use(ObjectTypes.IdOf<Blink>());

                private static int Use(int id) => id;
            }

            public sealed class Settings : Map
            {
                private readonly int first = Ids.Blink;

                public Settings() { var second = Helper.Load(); }
            }
            """));
    }

    [Fact]
    public void the_call_in_the_constructor_itself_and_in_a_base_class_is_refused()
    {
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()", "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public abstract class Base : Map
            {
                protected static readonly int BlinkId = ObjectTypes.IdOf<Blink>();
            }

            public sealed class Settings : Base
            {
                public Settings() { var id = ObjectTypes.IdOf<Blink>(); }
            }
            """));
    }

    [Fact]
    public void a_class_the_constructor_does_not_reach_is_left_alone()
    {
        // Spawner is first touched in OnGameStart, after the register step; the lambda runs later too.
        Assert.Empty(Found("""
            public sealed class Spawner : GameComponent
            {
                private static readonly int BlinkId = ObjectTypes.IdOf<Blink>();

                public static int Id => BlinkId;
            }

            public sealed class Starter : GameComponent
            {
                public override void OnGameStart() { var id = Spawner.Id + ObjectTypes.IdOf<Blink>(); }
            }

            public sealed class Settings : Map
            {
                public Settings()
                {
                    Components.Add(new Starter());
                    PlayerComponents.Add(() => new Seat());
                    Action later = () => Console.WriteLine(ObjectTypes.IdOf<Blink>());
                }
            }

            public sealed class Seat : PlayerComponent
            {
                private static readonly int BlinkId = ObjectTypes.IdOf<Blink>();
            }
            """));
    }

    [Fact]
    public void a_map_with_a_constant_or_a_four_character_id_passes()
    {
        Assert.Empty(Found("""
            public sealed class Settings : Map
            {
                private static readonly int BlinkId = ObjectTypes.FourCC("A000");
                private const int Max = 4;
            }
            """));
    }

    [Fact]
    public void the_message_names_the_place_and_the_way_out()
    {
        var message = MapCode.MessagesOfFile(Head + """

            public sealed class Settings : Map
            {
                private static readonly int BlinkId = ObjectTypes.IdOf<Blink>();
            }
            }
            """)[0];
        Assert.Contains("Settings's static field", message);
        Assert.Contains("before it registers the object classes", message);
        Assert.Contains("OnGameStart", message);
    }
}
