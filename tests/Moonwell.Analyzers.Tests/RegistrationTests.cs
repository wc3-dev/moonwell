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
    public void a_method_given_as_a_delegate_is_not_followed()
    {
        // J334: a map's pick menu set Changed = Refresh in its constructor; Refresh reads a static list whose setup asks for
        // ids, first read in OnGameStart. The method runs when the delegate is called, as a lambda's code does.
        Assert.Empty(Found("""
            public static class Races
            {
                public static readonly int Human = ObjectTypes.IdOf<Blink>();
            }

            public sealed class Pools
            {
                public Action<int>? Changed;
            }

            public sealed class Menu : GameComponent
            {
                private readonly Pools pools = new Pools();

                public Menu()
                {
                    pools.Changed = Refresh;
                    pools.Changed += this.Refresh;
                    Use(Refresh);
                }

                private void Refresh(int place) => Console.WriteLine(Races.Human + place);

                private static void Use(Action<int> later) { }
            }

            public sealed class Settings : Map
            {
                public Settings() { Components.Add(new Menu()); }
            }
            """));
    }

    [Fact]
    public void a_method_called_through_this_a_member_or_a_null_check_is_followed()
    {
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()", "MW0067: ObjectTypes.IdOf<Blink>()", "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public sealed class Helper
            {
                public int First() => ObjectTypes.IdOf<Blink>();

                public int Second() => ObjectTypes.IdOf<Blink>();
            }

            public sealed class Settings : Map
            {
                private readonly Helper? helper = new Helper();

                public Settings()
                {
                    var a = this.Third();
                    var b = helper!.First();
                    var c = helper?.Second();
                }

                private int Third() => ObjectTypes.IdOf<Blink>();
            }
            """));
    }

    [Fact]
    public void a_property_written_runs_its_setter_and_one_read_its_getter()
    {
        // Only the getter asks for the id: writing the property in the constructor is fine, reading it is not.
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public sealed class Settings : Map
            {
                private int stored;

                private int Id
                {
                    get => stored != 0 ? stored : ObjectTypes.IdOf<Blink>();
                    set => stored = value;
                }

                private int Other
                {
                    get => ObjectTypes.IdOf<Blink>();
                    set => stored = value;
                }

                public Settings()
                {
                    Other = 4;
                    var read = Id;
                }
            }
            """));
    }

    [Fact]
    public void a_lazy_read_through_a_func_passes()
    {
        // The way out the message names: a Func<int> kept in the constructor and called in OnGameStart.
        Assert.Empty(Found("""
            public sealed class Pick
            {
                private readonly Func<int> idOf;
                private int id;

                private Pick(Func<int> idOf) { this.idOf = idOf; }

                public int Id => id != 0 ? id : (id = idOf());

                public static Pick Of<T>() where T : Ability => new Pick(() => ObjectTypes.IdOf<T>());
            }

            public static class Races
            {
                public static readonly Pick Human = Pick.Of<Blink>();
            }

            public sealed class Settings : Map
            {
                private readonly Pick pick = Races.Human;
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
        Assert.Contains("lazily", message);
        Assert.Contains("Func<int>", message);
    }

    [Fact]
    public void the_message_names_the_way_the_constructor_reached_the_call()
    {
        var message = MapCode.MessagesOfFile(Head + """

            public static class Ids
            {
                public static readonly int Blink = ObjectTypes.IdOf<Blink>();
            }

            public sealed class Spawner : GameComponent
            {
                public Spawner() { Load(); }

                private static void Load() => Console.WriteLine(Ids.Blink);
            }

            public sealed class Settings : Map
            {
                public Settings() { Components.Add(new Spawner()); }
            }
            }
            """)[0];
        Assert.Contains("Ids's static field", message);
        Assert.Contains("reached through new Settings → new Spawner → Spawner.Load → Ids's static setup", message);
    }

    // The map's constructor hands a method of another class, of the map itself, or a static method to a delegate. Each
    // method calls IdOf, so a walk that followed the method would report it.
    private const string PicksClass = """
            public sealed class Picks
            {
                public void BeginRound() => Console.WriteLine(ObjectTypes.IdOf<Blink>());

                public void Other() { }

                public static void StaticBegin() => Console.WriteLine(ObjectTypes.IdOf<Blink>());
            }

            public sealed class Rounds
            {
                public Rounds(Action begin) { }
            }

            """;

    private static string PicksMap(string fields, string statements) => $$"""
            public sealed class Settings : Map
            {
                private readonly Picks picks = new Picks();
                private readonly bool flag = true;
                private Action? begin;
                private Action? fallback;
                private Action? stored;
                private event Action? Ended;
            {{fields}}

                private Picks Current => picks;

                private void BeginRound() => Console.WriteLine(ObjectTypes.IdOf<Blink>());

                private void OnStart(Action action) { stored = action; }

                public Settings()
                {
            {{statements}}
                }
            }
            """;

    public static IEnumerable<object[]> ConstructorDelegateShapes()
    {
        yield return new object[] { "begin = picks.BeginRound;" };
        yield return new object[] { "OnStart(picks.BeginRound);" };
        yield return new object[] { "new Rounds(picks.BeginRound);" };
        yield return new object[] { "begin = new Action(picks.BeginRound);" };
        yield return new object[] { "Ended += picks.BeginRound;" };
        yield return new object[] { "begin = fallback ?? picks.BeginRound;" };
        yield return new object[] { "begin = flag ? picks.BeginRound : picks.Other;" };
        yield return new object[] { "begin = Current.BeginRound;" };
        yield return new object[] { "begin = BeginRound;" };
        yield return new object[] { "begin = this.BeginRound;" };
        yield return new object[] { "begin = Picks.StaticBegin;" };
    }

    [Theory]
    [MemberData(nameof(ConstructorDelegateShapes))]
    public void a_method_group_handed_over_in_the_constructor_is_not_followed(string statement)
    {
        Assert.Empty(Found(PicksClass + PicksMap("", statement) + "\n"));
    }

    public static IEnumerable<object[]> FieldDelegateShapes()
    {
        // A field initializer cannot read another instance field, so the object is made in the initializer itself.
        yield return new object[] { "private readonly Action? first = new Picks().BeginRound;" };
        yield return new object[] { "private readonly Action? first = new Action(new Picks().BeginRound);" };
        yield return new object[] { "private readonly Rounds? first = new Rounds(new Picks().BeginRound);" };
        yield return new object[] { "private readonly Action? first = Picks.StaticBegin;" };
    }

    [Theory]
    [MemberData(nameof(FieldDelegateShapes))]
    public void a_method_group_handed_over_in_a_field_initializer_is_not_followed(string field)
    {
        Assert.Empty(Found(PicksClass + PicksMap(field, "") + "\n"));
    }

    [Fact]
    public void a_delegate_called_in_the_constructor_is_not_followed_and_still_passes()
    {
        // The call runs the delegate later in the game's terms, and the rule does not follow a call through a delegate.
        Assert.Empty(Found(PicksClass + PicksMap("", """
                    begin = picks.BeginRound;
                    begin();
                    begin.Invoke();
            """) + "\n"));
    }

    [Fact]
    public void a_static_method_given_as_a_delegate_touches_its_class_and_reports_its_static_field()
    {
        // CSharp.lua runs a class's static setup when its table is first indexed, and reading a static method to make a delegate
        // indexes it (J372; pinned by the case compiler.static-method-read-as-delegate). The method's own code still runs later.
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public sealed class Helper
            {
                public static readonly int Id = ObjectTypes.IdOf<Blink>();

                public static void Begin() { }
            }

            public sealed class Settings : Map
            {
                private Action? begin;

                public Settings() { begin = Helper.Begin; }
            }
            """));
    }

    [Fact]
    public void a_static_method_passed_as_an_argument_touches_its_class_and_reports_its_static_constructor()
    {
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public sealed class Helper
            {
                static Helper() { ObjectTypes.IdOf<Blink>(); }

                public static void Begin() { }
            }

            public sealed class Settings : Map
            {
                public Settings() { Register(Helper.Begin); }

                private static void Register(Action action) { }
            }
            """));
    }

    [Fact]
    public void a_static_method_given_as_a_delegate_does_not_run_its_own_code()
    {
        // Only the class's static setup runs at the read; the method's code runs when the delegate is called.
        Assert.Empty(Found("""
            public sealed class Helper
            {
                public static void Begin() { ObjectTypes.IdOf<Blink>(); }
            }

            public sealed class Settings : Map
            {
                private Action? begin;

                public Settings() { begin = Helper.Begin; }
            }
            """));
    }

    [Fact]
    public void a_static_method_named_in_nameof_does_not_touch_its_class()
    {
        Assert.Empty(Found("""
            public sealed class Helper
            {
                public static readonly int Id = ObjectTypes.IdOf<Blink>();

                public static void Begin() { }
            }

            public sealed class Settings : Map
            {
                private string name = nameof(Helper.Begin);
            }
            """));
    }

    [Fact]
    public void a_static_method_read_in_a_lambda_does_not_touch_its_class()
    {
        Assert.Empty(Found("""
            public sealed class Helper
            {
                public static readonly int Id = ObjectTypes.IdOf<Blink>();

                public static void Begin() { }
            }

            public sealed class Settings : Map
            {
                private Func<Action> later = () => Helper.Begin;
            }
            """));
    }

    [Fact]
    public void a_static_method_called_in_the_constructor_touches_its_class_and_reports_its_static_field()
    {
        // The control for the test above: the same class is reached when its method is called.
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()" }, Found("""
            public sealed class Helper
            {
                public static readonly int Id = ObjectTypes.IdOf<Blink>();

                public static void Begin() { }
            }

            public sealed class Settings : Map
            {
                public Settings() { Helper.Begin(); }
            }
            """));
    }

    [Fact]
    public void the_same_method_called_in_the_constructor_is_followed()
    {
        // The control for the delegate shapes above: picks.BeginRound() reaches the IdOf in BeginRound.
        Assert.Equal(new[] { "MW0067: ObjectTypes.IdOf<Blink>()" }, Found(PicksClass + PicksMap("", "picks.BeginRound();") + "\n"));
    }
}
