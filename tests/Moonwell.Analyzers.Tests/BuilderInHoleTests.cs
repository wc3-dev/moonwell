namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0065: an interpolated string given to a StringBuilder's Append or AppendLine whose hole, after other text, reads that
/// builder. In Lua (2026-12-01) sb.Append($"[{sb.Length}]{sb.Length}") on "ab" gave ab[2]2, where .NET gives ab[3]5.
/// </summary>
public class BuilderInHoleTests
{
    private const string Members = "static System.Text.StringBuilder Field = new(); static System.Text.StringBuilder Make() => new();";

    private static List<string> Found(string body) =>
        MapCode.Check("var sb = new System.Text.StringBuilder(\"ab\"); var other = new System.Text.StringBuilder(\"x\");\n" + body, Members)
            .Where(found => found.StartsWith("MW0065", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("sb.Append($\"[{sb.Length}]\");", "{sb.Length}")]
    [InlineData("sb.Append($\"{other.Length}-{sb.Length}\");", "{sb.Length}")]
    [InlineData("sb.AppendLine($\"x{sb}\");", "{sb}")]
    [InlineData("sb.Append(\"a\").Append($\"x{sb.ToString()}\");", "{sb.ToString()}")]
    [InlineData("sb.Append(System.Globalization.CultureInfo.InvariantCulture, $\"x{sb.Length}\");", "{sb.Length}")]
    [InlineData("Field.Append($\"x{Field.Length}\");", "{Field.Length}")]
    public void a_hole_reading_the_builder_after_other_text_is_refused(string body, string at)
    {
        Assert.Equal(new[] { "MW0065: " + at }, Found(body));
    }

    [Theory]
    // The first thing in the string, another builder, a string given to Insert or to a local, the builder read first.
    [InlineData("sb.Append($\"{sb.Length}x\");")]
    [InlineData("sb.Append($\"[{other.Length}]\");")]
    [InlineData("sb.Insert(0, $\"x{sb.Length}\");")]
    [InlineData("var text = $\"x{sb.Length}\"; sb.Append(text);")]
    [InlineData("var length = sb.Length; sb.Append($\"[{length}]\");")]
    [InlineData("Make().Append($\"x{sb.Length}\");")]
    public void other_strings_pass(string body)
    {
        Assert.Empty(Found(body));
    }

    [Fact]
    public void the_message_says_to_read_the_builder_first()
    {
        Assert.Equal(new[]
        {
            "'{sb.Length}' reads sb while Append is adding to it: C# has added the text before this hole when it reads it, the game's Lua makes the whole string first; read sb into a local before the call",
        }, MapCode.Messages("var sb = new System.Text.StringBuilder(); sb.Append($\"[{sb.Length}]\");"));
    }
}
