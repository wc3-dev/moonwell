namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0060: a struct's field or auto-property given a value where it is declared, and a struct's own constructor without
/// parameters. CSharp.lua puts such a value in the struct's defaults, so default(S), a new array's items and a field left
/// unset have it in the game's Lua where .NET has 0, and new S() and this() skip the constructor's body (seen in Lua,
/// 2026-12-01).
/// </summary>
public class StructDefaultTests
{
    private static List<string> Found(string source) =>
        MapCode.CheckFile("using System;\nusing System.Collections.Generic;\n\nnamespace Map\n{\n" + source + "\n}\n")
            .Where(found => found.StartsWith("MW0060", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("public struct S { public int X = 5; public S() { } }", "5", "S")]
    [InlineData("public struct S { public int X; public S() { X = 5; } }", "S")]
    [InlineData("public struct S { public int X; public int Y; public S() { X = 5; Y = 6; } public S(int x) : this() { X = x; } }", "S")]
    [InlineData("public struct S { public int X; public S() : this(5) { } public S(int x) { X = x; } }", "S")]
    [InlineData("public record struct S(int X) { public S() : this(5) { } }", "S")]
    [InlineData("public struct S { public int X = 5; public int Y; public S(int y) { Y = y; } }", "5")]
    [InlineData("public struct S { public int X { get; set; } = 5; public S(int y) { } }", "5")]
    [InlineData("public readonly struct S { public readonly int X = 5; public S(int y) { } }", "5")]
    [InlineData("public struct S { public List<int> Items = new List<int> { 1 }; public S(int y) { } }", "new List<int> { 1 }")]
    [InlineData("public record struct S(int Y) { public int X = 5; }", "5")]
    [InlineData("public record struct S(int X) { public int Y { get; init; } = X + 1; }", "X + 1")]
    [InlineData("public struct S(int x) { public int X = x + 1; }", "x + 1")]
    [InlineData("public struct S(int x) { public int X = 7, Y = x; }", "7", "x")]
    [InlineData("public class Outer { public struct S { public float Speed = 1f; public S(int y) { } } }", "1f")]
    public void a_value_set_where_a_struct_field_is_declared_or_a_constructor_without_parameters_is_refused(string source, params string[] pointsAt)
    {
        Assert.Equal(pointsAt.Select(at => "MW0060: " + at), Found(source));
    }

    [Theory]
    [InlineData("public record struct S(int X, int Y); public static class Use { public static S Make() => new S(1, 2); }")]
    [InlineData("public readonly struct S { public readonly int X; public S(int x) { X = x; } }")]
    [InlineData("public struct S { public int X; public int Y; } public static class Use { public static S Make() => new S { X = 1 }; }")]
    [InlineData("public struct S { public static int Count = 5; public const int Max = 9; public static int Shared { get; set; } = 2; public int X; public S(int x) { X = x + Count + Max; } }")]
    [InlineData("public struct S { public int X { get; set; } public int Twice => X * 2; public S(int x) { X = x; } }")]
    [InlineData("public record struct S(int X) { public int Twice => X * 2; }")]
    [InlineData("public class C { public int X = 5; public List<int> Items = new(); public C() { X = 6; } }")]
    public void a_struct_made_by_its_constructors_with_parameters_passes(string source)
    {
        Assert.Empty(Found(source));
    }

    [Fact]
    public void the_messages_say_what_the_game_does_and_what_to_write()
    {
        Assert.Equal(new[]
        {
            "'S.X' is given this value only when a constructor runs in .NET, but every S has it in the game's Lua: default(S), a new array's items and a field left unset have it there, where .NET has 0 or null; set the values in a constructor that takes parameters, or use a class",
            "'S()' is skipped in the game's Lua, where new S() and this() give the struct's defaults; set the values in a constructor that takes parameters, or use a class",
        }, MapCode.MessagesOfFile("namespace Map { public struct S { public int X = 5; public S() { } } }"));
    }
}
