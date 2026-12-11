namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0062: a /* */ comment whose first [ opens a Lua long bracket closed later in it, which CSharp.lua writes into the script
/// as Lua: /* t[[1]] */ stopped the script from loading ("unexpected symbol near '1'", seen in Lua 2026-12-01).
/// </summary>
public class LuaCommentTests
{
    private static List<string> Found(string body) =>
        MapCode.Check(body).Where(found => found.StartsWith("MW0062", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("/* read t[[1]] here */ var a = 1;", "/* read t[[1]] here */")]
    [InlineData("/* a [=[ b ]=] */ var a = 1;", "/* a [=[ b ]=] */")]
    [InlineData("var a = 1; /*[[print(1)]]*/", "/*[[print(1)]]*/")]
    [InlineData("var a = 1; /*\n  first [[\n  second ]]\n*/", "/*\n  first [[\n  second ]]\n*/")]
    public void a_block_comment_with_a_lua_long_bracket_is_refused(string body, string comment)
    {
        Assert.Equal(new[] { "MW0062: " + comment }, Found(body).Select(found => found.Replace("\r", "")));
    }

    [Theory]
    // A // comment, a documentation comment, a first [ that opens no long bracket, and a long bracket never closed.
    [InlineData("// read t[[1]] here\nvar a = 1;")]
    [InlineData("/// <summary>t[[1]]</summary>\nvar a = 1;")]
    [InlineData("/* list[0] and then [[x]] */ var a = 1;")]
    [InlineData("/* [ [x] ] */ var a = 1;")]
    [InlineData("/* [[ open only */ var a = 1;")]
    [InlineData("/* [==[ x ]=] */ var a = 1;")]
    [InlineData("var s = \"/* [[x]] */\";")]
    public void a_comment_csharp_lua_leaves_a_comment_passes(string body)
    {
        Assert.Empty(Found(body));
    }

    [Theory]
    // A comment before a type outside every type, and one at a switch section's label, are written too.
    [InlineData("/* t[[1]] */\npublic static class Code { }")]
    [InlineData("public static class Code { static int Go(int n) { switch (n) { case 2: /* t[[1]] */ return 3; } return n; } }")]
    public void a_block_comment_written_outside_a_method_body_is_refused_too(string source)
    {
        Assert.Single(MapCode.CheckFile("namespace Map {\n" + source + "\n}"), found => found.StartsWith("MW0062", StringComparison.Ordinal));
    }

    [Theory]
    // Between a type's members, inside an expression, and in an expression-bodied member, CSharp.lua writes no comment.
    [InlineData("public static class Code { /* t[[1]] */ static int A() => 1; }")]
    [InlineData("public static class Code { static int F(int a) => a; static int G() { return F(/* t[[1]] */ 2); } }")]
    [InlineData("public static class Code { static int F() => /* t[[1]] */ 2; }")]
    public void a_block_comment_csharp_lua_does_not_write_passes(string source)
    {
        Assert.DoesNotContain(MapCode.CheckFile("namespace Map {\n" + source + "\n}"), found => found.StartsWith("MW0062", StringComparison.Ordinal));
    }

    [Fact]
    public void a_block_comment_written_as_lua_on_purpose_passes_under_its_named_pragma()
    {
        var source = "namespace Map {\npublic static class Code { static void Go() {\n#pragma warning disable MW0062 // inline Lua on purpose\n/*[[print(1)]]*/ var a = 1;\n#pragma warning restore MW0062\n/*[[print(2)]]*/ var b = 2; } }\n}";

        Assert.Equal(new[] { "MW0062: /*[[print(2)]]*/" }, MapCode.CheckFile(source).Where(found => found.StartsWith("MW0062", StringComparison.Ordinal)));
    }

    [Fact]
    public void a_documentation_block_comment_passes()
    {
        Assert.DoesNotContain(MapCode.CheckFile("namespace Map { /** <summary>t[[1]]</summary> */ public static class Code { } }"), found => found.StartsWith("MW0062", StringComparison.Ordinal));
    }

    [Fact]
    public void the_message_says_to_part_the_brackets()
    {
        Assert.Equal(new[]
        {
            "'[[1]]' is written into the script as Lua: CSharp.lua takes what stands between [[ and ]] in a /* */ comment for code, so the script stops loading or runs it; part the brackets ([ [) or write the comment with //",
        }, MapCode.Messages("/* read t[[1]] here */ var a = 1;"));
    }

    [Fact]
    public void build_code_is_left_alone()
    {
        Assert.Empty(MapCode.CheckFile("namespace Map { public static class Steps { /* t[[1]] */ } }", @"C:\Maps\MyMap\buildtime\Steps.cs"));
    }
}
