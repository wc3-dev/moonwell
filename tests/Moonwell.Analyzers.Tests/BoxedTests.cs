namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0028: an enum (not one of Moonwell.Objects, which is MW0010) or a char turned into an object. In the game's Lua such
/// a value is only its number: shown, compared and used as a key as that number (seen in Lua, 2026-12-01). Given straight
/// to string's, StringBuilder's and Console's text methods, to +, or in an interpolation hole, it is shown by its name.
/// </summary>
public class BoxedTests
{
    private const string Types = """
            enum Color { Red, Green = 5, Blue }
            static string Obj(object o) => o.ToString()!;
            static string Params(params object[] items) => string.Join("|", items);
    """;

    private static List<string> Found(string body) =>
        MapCode.Check("var green = Color.Green; var a = 'a';\n" + body, Types)
            .Where(found => found.StartsWith("MW0028", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("object o = green;", "green")]
    [InlineData("Color? k = green; object o = k;", "k")]
    [InlineData("var l = new List<object> { green };", "green")]
    [InlineData("object[] arr = { green };", "green")]
    [InlineData("var d = new Dictionary<object, int>(); d[green] = 1;", "green")]
    [InlineData("Enum e = green;", "green")]
    [InlineData("IComparable e = green;", "green")]
    [InlineData("IFormattable e = green;", "green")]
    [InlineData("IConvertible e = green;", "green")]
    [InlineData("ValueType e = green;", "green")]
    [InlineData("var t = Obj(green);", "green")]
    [InlineData("var t = Params(green, Color.Blue);", "green", "Color.Blue")]
    [InlineData("var t = ((object)a).ToString();", "a")]
    [InlineData("var t = ((IComparable)a).ToString();", "a")]
    [InlineData("char? c = 'A'; var t = ((object)c).ToString();", "c")]
    [InlineData("var t = ((ValueType)green).ToString();", "green")]
    [InlineData("Color? k = green; var t = ((Enum)k).ToString();", "k")]
    [InlineData("var t = ((Enum)green).ToString(\"D\");", "green")]
    [InlineData("object held = green; var t = \"x\" + held;", "green")]
    [InlineData("var t = string.Join(\",\", new List<object> { green });", "green")]
    [InlineData("var d = new Dictionary<object, int>(); var b = d.ContainsKey((Enum)green);", "green")]
    [InlineData("var t = Equals(green, 5);", "green")]
    [InlineData("var t = green.Equals(5);", "green.Equals(5)")]
    [InlineData("var al = new System.Collections.ArrayList { green };", "green")]
    [InlineData("var t = string.Concat(new object[] { green });", "green")]
    [InlineData("var t = string.Join(\",\", new object[] { green });", "green")]
    [InlineData("foreach (object x in new[] { green }) { }", "foreach (object x in new[] { green }) { }")]
    [InlineData("var t = new[] { green }.Cast<object>();", "new[] { green }.Cast<object>()")]
    [InlineData("var t = new[] { green }.OfType<object>();", "new[] { green }.OfType<object>()")]
    [InlineData("System.Collections.IEnumerable xs = new[] { green };", "new[] { green }")]
    [InlineData("Array xs = new[] { green };", "new[] { green }")]
    [InlineData("var t = Enum.GetValues(typeof(Color));", "Enum.GetValues(typeof(Color))")]
    [InlineData("var t = string.Join(\",\", new List<Color?> { green });", "new List<Color?> { green }")]
    [InlineData("object o = a;", "a")]
    [InlineData("var t = Obj(a);", "a")]
    [InlineData("var t = a.Equals(97);", "a.Equals(97)")]
    [InlineData("var t = green.CompareTo(5);", "green.CompareTo(5)")]
    [InlineData("IComparable e = a;", "a")]
    [InlineData("char? c = 'A'; var t = c.ToString();", "c.ToString()")]
    [InlineData("var t = string.Join(\",\", new List<char?> { 'A' });", "new List<char?> { 'A' }")]
    public void an_enum_or_char_turned_into_an_object_is_refused(string body, params string[] pointsAt)
    {
        Assert.Equal(pointsAt.Select(at => "MW0028: " + at), Found(body));
    }

    [Theory]
    [InlineData("var t = \"a\" + green + a; t += green;")]
    [InlineData("var t = $\"{green}{a}\";")]
    [InlineData("var t = string.Format(\"{0}{1}\", green, a) + string.Concat(\"x\", green) + string.Concat(green, Color.Blue, a);")]
    [InlineData("var t = string.Join(\",\", green, Color.Blue) + string.Join(\",\", a, 'b') + string.Join(\",\", new[] { a, 'b' });")]
    [InlineData("var sb = new System.Text.StringBuilder(); sb.Append(green).Append((object)a).AppendFormat(\"{0}\", green).AppendJoin(\",\", green, Color.Blue).Insert(0, green).AppendLine();")]
    [InlineData("Console.WriteLine(green); Console.WriteLine(\"{0}\", green); Console.Write(a);")]
    [InlineData("var t = green.ToString() + a.ToString(); Color? k = green; var w = k.ToString() + \"a\" + k + $\"{k}\"; var b = k == 0;")]
    [InlineData("Color? k = green; var t = \"x\" + (object)green + (Enum)green + (IComparable)green + (IFormattable)green + (IConvertible)green + (ValueType)green + (object)a + (Enum)k + (object)k + (IComparable)a + (ValueType)a + (IFormattable)a + (IConvertible)a;")]
    [InlineData("Color? k = green; var t = $\"{(object)green}{(Enum)green}{(IComparable)green}{(ValueType)green}{(object)a}{(IComparable)a}{(object)k}{(Enum)k}\";")]
    [InlineData("Color? k = green; var t = \"s\"; t += (Enum)green; t += (IComparable)a; t += (object)k;")]
    [InlineData("Color? k = green; var t = ((object)green).ToString() + ((Enum)green).ToString() + ((IComparable)green).ToString() + ((IFormattable)green).ToString() + ((IConvertible)green).ToString() + ((object)k).ToString() + ((IComparable)k).ToString() + ((IFormattable)k).ToString() + ((IConvertible)k).ToString();")]
    [InlineData("var l = new List<Color> { green }; var d = new Dictionary<Color, int> { [green] = 1 }; var b = l.Contains(Color.Blue) && d.ContainsKey(green);")]
    [InlineData("var b = green.Equals(Color.Blue) || Equals(green, Color.Blue) || a.Equals('b');")]
    [InlineData("var t = green.CompareTo(Color.Blue) + a.CompareTo('b');")]
    [InlineData("var b = green.HasFlag(Color.Blue) && Enum.IsDefined(typeof(Color), green) && Enum.GetName(typeof(Color), green) != null;")]
    [InlineData("var n = Enum.GetNames(typeof(Color)); var v = Enum.GetValues<Color>(); foreach (Color x in Enum.GetValues(typeof(Color))) { }")]
    [InlineData("char? c = 'A'; var t = \"x\" + c; var b = c == 'A'; var i = (int)green;")]
    public void an_enum_or_char_shown_by_its_name_passes(string body)
    {
        Assert.Empty(Found(body));
    }

    [Fact]
    public void a_moonwell_objects_enum_is_left_to_MW0010()
    {
        Assert.DoesNotContain(MapCode.Check("object o = Moonwell.Objects.ArmorType.Metal;"), found => found.StartsWith("MW0028", StringComparison.Ordinal));
    }

    [Fact]
    public void the_messages_say_what_the_value_becomes_and_what_to_write()
    {
        Assert.Equal(new[]
        {
            "'green' turns a Color into an object, which in the game's Lua is only its number once it is held as one: in a variable, a list, a key, a comparison, a char's ToString() or any ToString() of ValueType; it shows its name only when joined with +, put in an interpolation hole or given to string's, StringBuilder's and Console's text methods; write .ToString() for its text, or (int) for its number",
            "'a' turns a char into an object, which in the game's Lua is only its number once it is held as one: in a variable, a list, a key, a comparison, a char's ToString() or any ToString() of ValueType; it shows its name only when joined with +, put in an interpolation hole or given to string's, StringBuilder's and Console's text methods; write .ToString() for its text, or (int) for its number",
        }, MapCode.Messages("var green = Color.Green; var a = 'a'; object o = green; object q = a;", Types));
    }
}
