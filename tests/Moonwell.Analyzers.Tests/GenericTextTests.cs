namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0064: an enum or char given to a type parameter of a generic method or type of the map's own whose code makes the value
/// into text. In Lua (2026-12-01) Show&lt;T&gt;(T v) =&gt; "v=" + v gave v=5 for Color.Green and v=97 for 'a'.
/// </summary>
public class GenericTextTests
{
    private const string Types = """
            enum Color { Red, Green = 5 }
            static string Show<T>(T v) => "v=" + v;
            static string Hole<T>(T v) => $"{v}";
            static string Text<T>(T v) => v!.ToString()!;
            static string All<T>(List<T> v) => string.Join(",", v);
            static string Built<T>(T v) => new System.Text.StringBuilder().Append(v).ToString();
            static string Added<T>(T v) { var s = "a"; s += v; return s; }
            static string Formatted<T>(T v) => string.Format("{0}", v);
            static string Kept<T>(T v) => v is null ? "" : "x";
            static string Named<T>(T v) where T : struct, Enum => "v=" + v;
            class Box<T> { public T V; public Box(T v) { V = v; } public override string ToString() => "Box " + V; public static string Of(T v) => "of " + v; }
            class Plain<T> { public T V; public Plain(T v) { V = v; } }
    """;

    private static List<string> Found(string body) =>
        MapCode.Check(body, Types).Where(found => found.StartsWith("MW0064", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("var t = Show(Color.Green);", "Show(Color.Green)")]
    [InlineData("var t = Show('a');", "Show('a')")]
    [InlineData("Color? k = Color.Green; var t = Show(k);", "Show(k)")]
    [InlineData("var t = Hole(Color.Green);", "Hole(Color.Green)")]
    [InlineData("var t = Text<Color>(Color.Green);", "Text<Color>(Color.Green)")]
    [InlineData("var t = All(new List<Color> { Color.Green });", "All(new List<Color> { Color.Green })")]
    [InlineData("var t = Built('a');", "Built('a')")]
    [InlineData("var t = Added(Color.Green);", "Added(Color.Green)")]
    [InlineData("var t = Formatted(Color.Green);", "Formatted(Color.Green)")]
    [InlineData("var t = Named(Color.Green);", "Named(Color.Green)")]
    [InlineData("var b = new Box<Color>(Color.Green);", "new Box<Color>(Color.Green)")]
    [InlineData("var t = Box<char>.Of('a');", "Box<char>.Of('a')")]
    public void an_enum_or_char_made_into_text_through_a_type_parameter_is_refused(string body, string at)
    {
        Assert.Equal(new[] { "MW0064: " + at }, Found(body));
    }

    [Theory]
    // A number or a string; text made first; a generic method that makes no text of it; a type that makes no text of it;
    // .NET's own generic types and LINQ.
    [InlineData("var t = Show(5) + Show(\"s\") + Hole(1.5f);")]
    [InlineData("var t = Show(Color.Green.ToString()) + Show(\"\" + 'a');")]
    [InlineData("var t = Kept(Color.Green) + Kept('a');")]
    [InlineData("var plain = new Plain<Color>(Color.Green); var letter = new Plain<char>('a');")]
    [InlineData("var l = new List<Color> { Color.Green }; var t = l[0] + \" \" + l.First() + string.Join(\",\", l.Select(c => c.ToString()));")]
    public void other_uses_pass(string body)
    {
        Assert.Empty(Found(body));
    }

    [Fact]
    public void the_message_says_to_give_the_text()
    {
        Assert.Equal(new[]
        {
            "'Show(Color.Green)' gives a Color to Show's T, which Show makes into text: in the game's Lua the Color shows its number there, not its name; turn it into text first (.ToString()) and give the string",
            "'Show('a')' gives a char to Show's T, which Show makes into text: in the game's Lua the char shows its number there, not its letter; turn it into text first (.ToString()) and give the string",
        }, MapCode.Messages("var a = Show(Color.Green); var b = Show('a');", Types).Where(message => message.Contains("Show's T")));
    }
}
