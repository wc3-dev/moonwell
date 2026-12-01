namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0063: a static member of a generic type named through the type inside its own code. In Lua with 2.0.4-moonwell.32
/// (2026-12-01) G&lt;T&gt;.V(3) stopped ("attempt to perform arithmetic on a table value"), and G&lt;T&gt;.count, a private
/// static auto-property, readonly field or event through the type read nil or lost what was written.
/// </summary>
public class SelfNamedStaticTests
{
    private static List<string> Found(string source) =>
        MapCode.CheckFile("using System;\nusing System.Collections.Generic;\n\nnamespace Map\n{\n" + source + "\n}\n")
            .Where(found => found.StartsWith("MW0063", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("public class G<T> { static int V(int n) => n * 2; public static int Go() => G<T>.V(3); }", "G<T>.V")]
    [InlineData("public class G<T> { public static int V(int n) => n * 2; public int Go() => G<T>.V(3); }", "G<T>.V")]
    [InlineData("public class G<T> { static int count = 7; public static int Go() => G<T>.count; }", "G<T>.count")]
    [InlineData("public class G<T> { static int count = 7; public static void Go() { G<T>.count = 9; } }", "G<T>.count")]
    [InlineData("public class G<T> { static int count = 7; public static int Go() => G<string>.count; }", "G<string>.count")]
    [InlineData("public class G<T> { static int P { get; set; } = 4; public static int Go() => G<T>.P; }", "G<T>.P")]
    [InlineData("public class G<T> { static int Q => 8; public static int Go() => G<T>.Q; }", "G<T>.Q")]
    [InlineData("public class G<T> { static readonly List<T> items = new(); public static int Go() => G<T>.items.Count; }", "G<T>.items")]
    [InlineData("public class G<T> { static event Action? Moved; public static void Go() { G<T>.Moved += () => { }; } }", "G<T>.Moved")]
    [InlineData("public struct G<T> { static int count = 7; public static int Go() => G<T>.count; }", "G<T>.count")]
    [InlineData("public class G<TA, TB> { static int count = 7; public static int Go() => G<TA, TB>.count; }", "G<TA, TB>.count")]
    [InlineData("public class G<T> { static int count = 7; public static class Inner { public static int Go() => G<T>.count; } }", "G<T>.count")]
    public void a_static_member_named_through_its_generic_type_inside_it_is_refused(string source, string at)
    {
        Assert.Equal(new[] { "MW0063: " + at }, Found(source));
    }

    [Theory]
    // The bare name; a public field, auto-property or property and a constant through the type; the type named from outside;
    // a class that is not generic; a type nested in a generic one named by itself; an instance member through this.
    [InlineData("public class G<T> { static int count = 7; static int V(int n) => n; static int P { get; set; } public static int Go() => count + V(1) + P; }")]
    [InlineData("public class G<T> { public static int count = 7; public static int P { get; set; } public static int Q => 8; const int Max = 9; public static int Go() => G<T>.count + G<T>.P + G<T>.Q + G<T>.Max; }")]
    [InlineData("public class G<T> { public static int count = 7; public static int V(int n) => n; } public static class Use { public static int Go() => G<int>.count + G<int>.V(3); }")]
    [InlineData("public class K { static int count = 7; static int V(int n) => n; static int P { get; set; } public static int Go() => K.count + K.V(1) + K.P; }")]
    [InlineData("public class G<T> { public class N { static int count = 7; public static int Go() => N.count; } }")]
    [InlineData("public class G<T> { int V(int n) => n; int count; public int Go() => this.V(3) + this.count; }")]
    public void other_names_pass(string source)
    {
        Assert.Empty(Found(source));
    }

    [Fact]
    public void the_message_says_to_write_the_bare_name()
    {
        Assert.Equal(new[]
        {
            "'Pool<T>.Take' names a static member of the generic class Pool through its type inside its own code, which the game's Lua cannot: the call gets the wrong arguments and stops; write the bare name, Take(...)",
            "'Pool<T>.count' names a static member of the generic class Pool through its type inside its own code, which the game's Lua cannot: it reads nil there, and a write is lost; write the bare name, count",
        }, MapCode.MessagesOfFile("""
            namespace Map
            {
                public class Pool<T>
                {
                    static int count;
                    static int Take() => 1;
                    public static int Go() => Pool<T>.Take() + Pool<T>.count;
                }
            }
            """));
    }
}
