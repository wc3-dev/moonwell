namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0061: a char constant from 0x80 up. The game's Lua holds text as bytes, so such a char from 0x80 to 0xFF made into
/// text is one wrong byte, and compared with a char of a string it never matches (seen in Lua, 2026-12-01); one from 256
/// up is made into text as its UTF-8 since the fork's CoreSystem 2.0.3-moonwell.14.
/// </summary>
public class WideCharTests
{
    private const string Members = """
            const char Accent = 'é';
    """;

    private static List<string> Found(string body) =>
        MapCode.Check("var text = \"café\";\n" + body)
            .Where(found => found.StartsWith("MW0061", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("var t = 'é'.ToString();", "'é'")]
    [InlineData("var t = '→'.ToString();", "'→'")]
    [InlineData("var b = text[3] == 'é';", "'é'")]
    [InlineData("var n = text.Split('é').Length;", "'é'")]
    [InlineData("var b = text.Contains('é');", "'é'")]
    [InlineData("var sb = new System.Text.StringBuilder(); sb.Append('é');", "'é'")]
    [InlineData("var t = ((char)233).ToString();", "(char)233")]
    [InlineData("switch (text[0]) { case 'é': break; }", "'é'")]
    public void a_char_constant_from_0x80_up_is_refused(string body, string pointsAt)
    {
        Assert.Equal(new[] { "MW0061: " + pointsAt }, Found(body));
    }

    [Fact]
    public void a_const_char_is_refused_where_it_is_declared_and_where_it_is_used()
    {
        Assert.Equal(new[] { "MW0061: Accent", "MW0061: Code.Accent", "MW0061: 'é'" },
            MapCode.Check("var t = \"a\" + Accent + Code.Accent;", Members).Where(found => found.StartsWith("MW0061", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("var t = \"é\" + \"x\" + \"→\";")]
    [InlineData("var n = text.Split(\"é\").Length; var b = text.Contains(\"é\");")]
    [InlineData("var sb = new System.Text.StringBuilder(); sb.Append(\"é\"); foreach (var ch in text) { sb.Append(ch); }")]
    [InlineData("var t = \"x\" + 'a' + '~' + (char)126 + text.Split(' ').Length; var c = (char)(text[0] + 1);")]
    public void a_wide_letter_in_a_string_or_an_ascii_char_passes(string body)
    {
        Assert.Empty(Found(body));
    }

    [Fact]
    public void the_message_says_to_write_a_string()
    {
        Assert.Equal(
            "''é'' is a char from 0x80 up, which the game's Lua cannot hold, as its text is bytes: from 0x80 to 0xFF it is made into text as one wrong byte, and it never equals a char read from a string; write it as a string, \"é\" (text.Split(\"é\"), text.Contains(\"é\"), sb.Append(\"é\"))",
            MapCode.Message("var b = \"x\".Contains('é');"));
    }

    [Theory]
    [InlineData(0x80, true)]
    [InlineData(0xDC00, true)]
    [InlineData(0xA0, true)]
    [InlineData(0xE9, false)]
    [InlineData(0xFFFD, false)]
    public void the_message_writes_a_char_that_does_not_show_as_its_escape(int code, bool escaped)
    {
        var shown = escaped ? "\\u" + code.ToString("X4", System.Globalization.CultureInfo.InvariantCulture) : ((char)code).ToString();
        var message = MapCode.Message("var t = ((char)" + code + ").ToString();");
        Assert.Contains("write it as a string, \"" + shown + "\" (", message);
    }
}
