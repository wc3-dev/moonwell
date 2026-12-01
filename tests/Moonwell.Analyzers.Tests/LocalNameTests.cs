namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0059: a local function, local or parameter named like a member its class's code reaches. CSharp.lua keeps a class's
/// methods, private static fields and getters in Lua locals of the code it writes the class in, so a local of the same name
/// hides the member there: Case.Abs(-5) runs the local function, or fails (seen in Lua, 2026-12-01).
/// </summary>
public class LocalNameTests
{
    private static List<string> Found(string source) =>
        MapCode.CheckFile("using System;\nusing System.Collections.Generic;\n\nnamespace Map\n{\n" + source + "\n}\n")
            .Where(found => found.StartsWith("MW0059", StringComparison.Ordinal)).ToList();

    [Theory]
    // A method of the class: static, instance (on this or another object), an override, an overload, generic, an extension.
    [InlineData("public static class Case { static int Abs(int n) => n; static int Run() { int Abs(int n) => n + 1000; return Case.Abs(-5) + Abs(1); } }")]
    [InlineData("public class K { int V(int n) => n * 2; int Test(K other) { int V(int n) => n + 1000; return this.V(3) + other.V(3) + V(3); } }")]
    [InlineData("public class B { public virtual int V(int n) => n * 2; } public class D : B { public override int V(int n) => n * 3; int Test() { int V(int n) => n + 1000; return this.V(3) + V(3); } }")]
    [InlineData("public static class Case { static int V(int n) => n * 2; static string V(string t) => t; static int Run() { int V(int n) => n + 1000; return Case.V(3) + V(3); } }")]
    [InlineData("public static class Case { static T Id<T>(T x) => x; static string Run() { int Id(int n) => n + 1000; return Case.Id<string>(\"a\") + Id(3); } }")]
    [InlineData("public static class Ext { public static int Twice(this int n) => n * 2; static int Test() { int Twice(int n) => n + 1000; return 3.Twice() + Twice(3); } }")]
    [InlineData("public struct P { static int Twice(int n) => n * 2; int Test() { int Twice(int n) => n + 1000; return P.Twice(3) + Twice(3); } }")]
    [InlineData("public class G<TItem> { static int V(int n) => n * 2; int Test() { int V(int n) => n + 1000; return G<TItem>.V(3) + V(3); } }")]
    // A method of an enclosing class, also one the nested class derives from.
    [InlineData("public static class Case { static int V(int n) => n * 2; public static class Inner { static int Test() { int V(int n) => n + 1000; return Case.V(3) + V(3); } } }")]
    [InlineData("public class B { static int V(int n) => n * 2; public class D : B { static int Test() { int V(int n) => n + 1000; return B.V(3) + V(3); } } }")]
    // A private static field, a private static readonly field, a private static auto-property.
    [InlineData("public static class Case { static int Count = 7; static int Run() { int Count() => 1000; return Case.Count + Count(); } }")]
    [InlineData("public static class Case { private static readonly List<int> Items = new(); static int Run() { int Items() => 1000; return Case.Items.Count + Items(); } }")]
    [InlineData("public static class Case { static int P { get; set; } = 7; static int Run() { int P() => 1000; return Case.P + P(); } }")]
    // The names the game's Lua gives a property's get and set, and an event's add and remove.
    [InlineData("public static class Case { static int Q { get { return 8; } } static int Run() { int getQ() => 1000; return Case.Q + getQ(); } }")]
    [InlineData("public static class Case { static int q; static int Q { get => q; set => q = value; } static void Run() { void setQ(int v) { } Case.Q = 9; setQ(1); } }")]
    [InlineData("public static class Case { static Action? handlers; static event Action Changed { add { handlers += value; } remove { handlers -= value; } } static int Run() { int addChanged() => 1000; Case.Changed += () => { }; return addChanged(); } }")]
    // Used from a lambda, from another local function, or declared in a lambda or an inner block.
    [InlineData("public static class Case { static int Abs(int n) => n; static int Run() { int Abs(int n) => n + 1000; Func<int> f = () => Case.Abs(-5); return f() + Abs(1); } }")]
    [InlineData("public static class Case { static int Abs(int n) => n; static int Run() { int Abs(int n) => n + 1000; int Other() => Case.Abs(-5); return Other() + Abs(1); } }")]
    [InlineData("public static class Case { static int Abs(int n) => n; static int Run() { Func<int> f = () => { int Abs(int n) => n + 1000; return Case.Abs(-5) + Abs(1); }; return f(); } }")]
    [InlineData("public static class Case { static int Abs(int n) => n; static int Run(bool b) { if (b) { int Abs(int n) => n + 1000; return Abs(1); } return 0; } }")]
    // A static local function too: the compiler moves it out of the way only while the class has fewer than 150 members.
    [InlineData("public static class Case { static int Abs(int n) => n; static int Run() { static int Abs(int n) => n + 1000; return Case.Abs(-5) + Abs(1); } }")]
    public void a_local_function_named_like_a_member_its_class_reaches_is_refused(string source)
    {
        var found = Found(source);
        Assert.Single(found);
        Assert.Matches("^MW0059: (Abs|V|Id|Twice|Count|Items|P|getQ|setQ|addChanged)$", found[0]);
    }

    [Theory]
    // A local of a delegate or of a number, a parameter, a lambda's parameter: refused where the member is named in its scope.
    [InlineData("public static class Case { static int Abs(int n) => n; static int Run() { Func<int, int> Abs = n => n + 1000; return Case.Abs(-5) + Abs(1); } }", "Case.Abs")]
    [InlineData("public static class Case { static int Abs(int n) => n; static int Count = 7; static int Run() { var Count = 2000; return Case.Count + Count; } }", "Case.Count")]
    [InlineData("public static class Case { static int count = 7; static void Set(int count) { Case.count = count; } }", "Case.count")]
    [InlineData("public static class Case { static int Abs(int n) => n; static int Call(int Abs) => Case.Abs(-Abs); }", "Case.Abs")]
    [InlineData("public static class Case { static int count = 7; static Func<int, int> Make() => count => Case.count + count; }", "Case.count")]
    [InlineData("public static class Case { private static readonly int F = 6; static int PF(int F) => Case.F; }", "Case.F")]
    [InlineData("public static class Case { private static int F { get; set; } = 6; static int PF(int F) => Case.F; }", "Case.F")]
    [InlineData("public class K { int V(int n) => n * 2; int Test(K other, int V) => other.V(3) + V; }", "other.V")]
    [InlineData("public static class Case { static int Q { get { return 8; } } static int Run(int getQ) => Case.Q + getQ; }", "Case.Q")]
    public void a_local_or_parameter_named_like_a_member_used_in_its_scope_is_refused(string source, string member)
    {
        var found = Found(source);
        Assert.Single(found);
        Assert.Equal("MW0059: " + member, found[0]);
    }

    [Theory]
    // A local function named like nothing, a lambda in a variable named like nothing.
    [InlineData("public static class Case { static int Abs(int n) => n; static int Run() { int Plus(int n) => n + 1000; Func<int, int> twice = n => n * 2; return Case.Abs(-5) + Plus(1) + twice(4); } }")]
    // Named like a member of a base class or of another class, which the game's Lua reaches through its table.
    [InlineData("public class B { public int V(int n) => n * 2; public static int W(int n) => n; protected static int F = 7; } public class D : B { int Test() { int V(int n) => n + 1000; int W(int n) => n; int F() => 1; return this.V(3) + base.V(3) + B.W(1) + B.F + V(3) + W(1) + F(); } }")]
    [InlineData("public static class Ext { public static int Twice(this int n) => n * 2; } public static class Case { static int Run() { int Twice(int n) => n + 1000; return 3.Twice() + Twice(3); } }")]
    [InlineData("public static class Other { public static int V(int n) => n; public static int F = 7; } public static class Case { static int Run() { int V(int n) => n + 1000; int F() => 1; return Other.V(3) + Other.F + V(3) + F(); } }")]
    // Named like an instance field, a constant, a nested type, a property with a body, an instance auto-property, an event, a public static field.
    [InlineData("public class K { int count = 7; int Test() { int count() => 1000; return this.count + count(); } }")]
    [InlineData("public static class Case { const int Max = 7; public class Inner { } static int Run() { int Max() => 1000; int Inner() => 1; return Case.Max + Max() + Inner(); } }")]
    [InlineData("public class K { int Q => 8; static int R => 9; int P { get; set; } int Test() { int Q() => 1000; int R() => 2000; int P() => 1; return this.Q + K.R + this.P + Q() + R() + P(); } }")]
    [InlineData("public static class Case { static Action? handlers; static event Action Changed { add { handlers += value; } remove { handlers -= value; } } static event Action? Moved; static int Run() { int Changed() => 1000; int Moved() => 1; Case.Changed += () => { }; Case.Moved += () => { }; return Changed() + Moved(); } }")]
    [InlineData("public class Case { public static int Count = 7; internal static int A = 1; protected static int B = 2; public static readonly int R = 3; public static int E { get; set; } = 5; static int Run() { int Count() => 1000; return Case.Count + Count(); } static int PA(int A) => Case.A; static int PB(int B) => Case.B; static int PR(int R) => Case.R; static int PE(int E) => Case.E; }")]
    // A local or parameter named like a member that is not named in its scope.
    [InlineData("public static class Case { static int count = 7; static int Abs(int n) => n; static int Other() => count + Abs(-1); static int Run() { var count = 100; Func<int, int> Abs = n => n + 1000; return count + Abs(1); } static void Set(int count) { } }")]
    [InlineData("public static class Case { static int count = 7; static int Run(bool b) { var a = Case.count; if (b) { var count = 1; a += count; } return a + Case.count; } }")]
    [InlineData("public static class Case { static int count = 7; static int Run() { var a = Case.count; var count = 1; return a + count; } }")]
    [InlineData("public static class Case { static int count = 7; static string Run(int count) => nameof(Case.count) + count; }")]
    public void a_local_named_like_nothing_the_game_hides_passes(string source)
    {
        Assert.Empty(Found(source));
    }

    [Fact]
    public void the_messages_name_the_member_and_say_to_rename()
    {
        Assert.Equal(new[]
        {
            "'Abs' is the name of Case.Abs in the game's Lua, which keeps it in a local of the class's code, so this local function hides it there: a use of Case.Abs here gets the local function; give the local function another name",
            "'getQ' is the name of Case.Q's get in the game's Lua, which keeps it in a local of the class's code, so this local function hides it there: a use of Case.Q here gets the local function; give the local function another name",
        }, MapCode.MessagesOfFile("""
            namespace Map
            {
                public static class Case
                {
                    static int Abs(int n) => n;
                    static int Q => 8;
                    static int Run() { int Abs(int n) => n + 1000; int getQ() => 1; return Abs(1) + getQ(); }
                }
            }
            """));
        Assert.Equal(new[]
        {
            "'Case.count' gets the parameter count in the game's Lua, which keeps Case.count in a local of the class's code that the parameter hides; give the parameter another name",
        }, MapCode.MessagesOfFile("""
            namespace Map
            {
                public static class Case
                {
                    static int count;
                    static void Set(int count) { Case.count = count; }
                }
            }
            """));
    }

    [Fact]
    public void build_code_is_left_alone()
    {
        Assert.Empty(MapCode.CheckFile("namespace Map { public static class Case { static int Abs(int n) => n; static int Run() { int Abs(int n) => n; return Abs(1); } } }", @"C:\Maps\MyMap\buildtime\Steps.cs"));
    }
}
