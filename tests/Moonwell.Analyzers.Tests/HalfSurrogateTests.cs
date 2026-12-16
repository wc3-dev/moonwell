namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0030: half a surrogate pair (a text with a lone \uD83D, the char '\uD83D') and the library that reads or joins surrogates
/// (seen in Lua 5.3 with the fork's 2.0.4-moonwell.51, 2026-12-16). The game's text is UTF-8 bytes: "\uD83D" is three wrong bytes
/// (length 3, the chars 237, 160, 189) where .NET has one char, and a whole pair, an emoji, is right ("\uD83D\uDE00" and
/// "😀" are the same four bytes in both, a constant "\uD83D" + "\uDE00" is folded to a whole pair by the C# compiler).
/// </summary>
public class HalfSurrogateTests
{
    private static List<string> Found(string body, string members = "") =>
        MapCode.Check("var text = \"café\";\n" + body, members)
            .Where(found => found.StartsWith("MW0030", StringComparison.Ordinal) || found.StartsWith("MW0061", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("var s = \"\\uD83D\";", "\"\\uD83D\"")]
    [InlineData("var s = \"a\\uD83D\";", "\"a\\uD83D\"")]
    [InlineData("var s = \"\\uDE00\";", "\"\\uDE00\"")]
    [InlineData("var s = \"\\uDE00\\uD83D\";", "\"\\uDE00\\uD83D\"")]
    [InlineData("var s = \"\\uD83Dx\\uDE00\";", "\"\\uD83Dx\\uDE00\"")]
    [InlineData("var s = \"\\uD83D\" + text;", "\"\\uD83D\"")]
    [InlineData("var s = text + \"\\uDE00\";", "\"\\uDE00\"")]
    [InlineData("var s = $\"\\uD83D\";", "\\uD83D")]
    [InlineData("var s = $\"{text}\\uDE00\";", "\\uDE00")]
    [InlineData("var s = $\"\\uD83D{text}\\uDE00\";", "\\uD83D")]
    [InlineData("switch (text) { case \"\\uD83D\": break; }", "\"\\uD83D\"")]
    public void a_text_with_half_a_pair_is_refused(string body, string pointsAt)
    {
        Assert.Equal("MW0030: " + pointsAt, Found(body)[0]);
    }

    [Fact]
    public void a_text_with_two_halves_in_two_pieces_is_refused_at_each()
    {
        // Each piece of the interpolated string is its own text in the game's Lua.
        Assert.Equal(new[] { "MW0030: \\uD83D", "MW0030: \\uDE00" }, Found("var s = $\"\\uD83D{text}\\uDE00\";"));
    }

    [Fact]
    public void a_const_text_is_refused_where_it_is_declared()
    {
        Assert.Equal(new[] { "MW0030: \"\\uD83D\"" }, Found("var n = Code.Half.Length + Half.Length;", "const string Half = \"\\uD83D\";"));
    }

    [Theory]
    [InlineData("var c = '\\uD83D';", "'\\uD83D'")]
    [InlineData("var c = '\\uDE00';", "'\\uDE00'")]
    [InlineData("var c = (char)0xD83D;", "(char)0xD83D")]
    [InlineData("var c = (char)56832;", "(char)56832")]
    [InlineData("var b = text[0] >= '\\uD800';", "'\\uD800'")]
    [InlineData("var t = '\\uD83D'.ToString();", "'\\uD83D'")]
    public void half_a_pair_as_a_char_is_MW0030_and_not_MW0061(string body, string pointsAt)
    {
        Assert.Equal(new[] { "MW0030: " + pointsAt }, Found(body));
    }

    [Fact]
    public void a_char_constant_of_a_const_is_refused_where_it_is_declared_and_where_it_is_used()
    {
        Assert.Equal(new[] { "MW0030: Half", "MW0030: Code.Half", "MW0030: '\\uD83D'" },
            Found("var t = \"a\" + Half + Code.Half;", "const char Half = '\\uD83D';"));
    }

    [Fact]
    public void the_message_says_to_write_the_whole_letter()
    {
        Assert.Equal(
            "'\"\\uD83D\"' is half a surrogate pair, which the game's Lua cannot hold: its text is UTF-8 bytes, so the half is written as three wrong bytes that are no letter and the text's length and chars differ from .NET's; write the whole letter, as a string (\"\\uD83D\\uDE00\" or the emoji itself)",
            MapCode.Message("var s = \"\\uD83D\";"));
        Assert.Equal(
            "''\\uD83D'' is half a surrogate pair, which the game's Lua cannot hold: its text is UTF-8 bytes, so the half is written as three wrong bytes that are no letter and the text's length and chars differ from .NET's; write the whole letter, as a string (\"\\uD83D\\uDE00\" or the emoji itself)",
            MapCode.Message("var c = '\\uD83D';"));
    }

    [Theory]
    [InlineData("var c = char.ConvertToUtf32(\"x\", 0);", "ConvertToUtf32")]
    [InlineData("var c = char.ConvertToUtf32('a', 'b');", "ConvertToUtf32")]
    [InlineData("var b = char.IsSurrogatePair(\"xy\", 0);", "IsSurrogatePair")]
    [InlineData("var b = char.IsSurrogatePair('a', 'b');", "IsSurrogatePair")]
    [InlineData("var b = char.IsSurrogate(text, 0);", "IsSurrogate")]
    [InlineData("var b = char.IsHighSurrogate(text, 0);", "IsHighSurrogate")]
    [InlineData("var b = char.IsLowSurrogate(text, 0);", "IsLowSurrogate")]
    [InlineData("var n = new System.Globalization.StringInfo(text).LengthInTextElements;", "StringInfo")]
    public void the_library_of_surrogates_is_refused(string body, string pointsAt)
    {
        Assert.Equal(new[] { "MW0030: " + pointsAt }, Found(body));
    }

    [Theory]
    [InlineData("var s = \"\\uD83D\\uDE00\";")]
    [InlineData("var s = \"😀\" + text;")]
    [InlineData("var s = \"\\uD83D\" + \"\\uDE00\";")]
    [InlineData("var s = (\"\\uD83D\" + \"\\uDE00\") + text;")]
    [InlineData("var s = \"x\" + \"\\uD83D\" + \"\\uDE00\";")]
    [InlineData("var s = $\"\\uD83D\\uDE00{text}\\uD83D\\uDE00\";")]
    [InlineData("var s = $\"a{text}😀\";")]
    [InlineData("var n = \"a😀\".IndexOf(\"😀\"); var r = \"😀\".Replace(\"😀\", \"x\"); var b = text.Contains(\"😀\") || \"😀\" == text;")]
    [InlineData("var b = char.IsSurrogate('a') || char.IsHighSurrogate(text[0]) || char.IsLowSurrogate('a');")]
    [InlineData("var n = 0; foreach (var rune in \"a😀\".EnumerateRunes()) { n += rune.Value; }")]
    public void a_whole_pair_and_the_forms_that_work_are_accepted(string body)
    {
        Assert.Empty(Found(body));
    }

    [Fact]
    public void build_time_and_test_code_is_left_alone()
    {
        Assert.Empty(MapCode.CheckWithTestProject("true", "var s = \"\\uD83D\"; var c = '\\uDE00'; var b = char.IsSurrogatePair(\"xy\", 0);"));
    }
}
