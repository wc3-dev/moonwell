namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0063: a private static member of a generic type named through the type with other type arguments than its own, inside
/// its code. In Lua with 2.0.4-moonwell.33 (2026-12-02) Pool&lt;int&gt;.count, .Count, .Moved and .Bump() inside Pool&lt;T&gt;
/// stopped the script ("attempt to index a nil value", "attempt to call a nil value"); through Pool&lt;T&gt; each was right,
/// and so was an internal, protected or public member through other type arguments.
/// </summary>
public class SelfNamedStaticTests
{
    private static List<string> Found(string source) =>
        MapCode.CheckFile("using System;\nusing System.Collections.Generic;\n\nnamespace Map\n{\n" + source + "\n}\n")
            .Where(found => found.StartsWith("MW0063", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("public class G<T> { static int count = 7; public static int Go() => G<string>.count; }", "G<string>.count")]
    [InlineData("public class G<T> { static int count = 7; public static void Go() { G<int>.count = 9; } }", "G<int>.count")]
    [InlineData("public class G<T> { static int V(int n) => n * 2; public static int Go() => G<int>.V(3); }", "G<int>.V")]
    [InlineData("public class G<T> { static int P { get; set; } = 4; public static int Go() => G<int>.P; }", "G<int>.P")]
    [InlineData("public class G<T> { static int Q => 8; public static int Go() => G<int>.Q; }", "G<int>.Q")]
    [InlineData("public class G<T> { static readonly int seed = 4; public static int Go() => G<int>.seed; }", "G<int>.seed")]
    [InlineData("public class G<T> { static event Action? Moved; public static void Go() { G<int>.Moved += () => { }; } }", "G<int>.Moved")]
    [InlineData("public struct G<T> { static int count = 7; public static int Go() => G<int>.count; }", "G<int>.count")]
    [InlineData("public class G<TA, TB> { static int count = 7; public static int Go() => G<TB, TA>.count; }", "G<TB, TA>.count")]
    [InlineData("public class G<T> { static int count = 7; public static int Go() => G<List<T>>.count; }", "G<List<T>>.count")]
    [InlineData("public class G<T> { static int count = 7; public static int Go<U>() => G<U>.count; }", "G<U>.count")]
    [InlineData("public class G<T> { static int count = 7; public class Inner<U> { public int Go() => G<U>.count; } }", "G<U>.count")]
    [InlineData("public class G<T> { static int count = 7; public static class Inner { public static int Go() => G<int>.count; } }", "G<int>.count")]
    public void a_private_static_member_named_through_other_type_arguments_is_refused(string source, string at)
    {
        Assert.Equal(new[] { "MW0063: " + at }, Found(source));
    }

    [Theory]
    // Through the type's own type parameters, also from a nested type; a member that is not private, or a constant, through
    // any type arguments; the bare name; the type named from outside; a class that is not generic; an instance member
    // through this.
    [InlineData("public class G<T> { static int count = 7; static int V(int n) => n; static int P { get; set; } static event Action? Moved; public static int Go() { G<T>.Moved += () => { }; return G<T>.count + G<T>.V(1) + G<T>.P; } }")]
    [InlineData("public class G<TA, TB> { static int count = 7; public static int Go() => G<TA, TB>.count; public static class Inner { public static int Go() => G<TA, TB>.count; } }")]
    [InlineData("public class G<T> { internal static int count = 7; protected static int V(int n) => n; public static int P { get; set; } const int Max = 9; public static int Go() => G<int>.count + G<int>.V(1) + G<int>.P + G<int>.Max; }")]
    [InlineData("public class G<T> { static int count = 7; static int V(int n) => n; static int P { get; set; } public static int Go() => count + V(1) + P; }")]
    [InlineData("public class G<T> { public static int count = 7; public static int V(int n) => n; } public static class Use { public static int Go() => G<int>.count + G<int>.V(3); }")]
    [InlineData("public class K { static int count = 7; static int V(int n) => n; static int P { get; set; } public static int Go() => K.count + K.V(1) + K.P; }")]
    [InlineData("public class G<T> { public class N { static int count = 7; public static int Go() => N.count; } }")]
    [InlineData("public class G<T> { int V(int n) => n; int count; public int Go() => this.V(3) + this.count; }")]
    public void other_names_pass(string source)
    {
        Assert.Empty(Found(source));
    }

    [Fact]
    public void the_message_says_what_stops_and_what_to_do()
    {
        Assert.Equal(new[]
        {
            "'Pool<int>.Take' names a private static member of the generic class Pool through other type arguments than its own (Pool<T>), which the game's Lua keeps only in the code of the type's own: the call stops the script; make Take internal",
            "'Pool<int>.count' names a private static member of the generic class Pool through other type arguments than its own (Pool<T>), which the game's Lua keeps only in the code of the type's own: the read or write stops the script; make count internal",
        }, MapCode.MessagesOfFile("""
            namespace Map
            {
                public class Pool<T>
                {
                    static int count;
                    static int Take() => 1;
                    public static int Go() => Pool<int>.Take() + Pool<int>.count;
                }
            }
            """));
    }
}
