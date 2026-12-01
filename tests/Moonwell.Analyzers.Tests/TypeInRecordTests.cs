namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0066: a type declared inside a record. In Lua (2026-12-01, with 2.0.4-moonwell.31 and .32) new Outer.Inner() failed
/// with "attempt to call a nil value (field 'Inner')", and a field of an enum declared there showed its number.
/// </summary>
public class TypeInRecordTests
{
    private static List<string> Found(string source) =>
        MapCode.CheckFile("namespace Map\n{\n" + source + "\n}\n").Where(found => found.StartsWith("MW0066", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("public record Outer(int Width) { public sealed class Inner { } }", "Inner")]
    [InlineData("public record Outer(int Width) { public enum Kind { A, B } }", "Kind")]
    [InlineData("public record struct Outer(int Width) { public struct Spot { } }", "Spot")]
    [InlineData("public record Outer(int Width) { public record Shape(int Sides); }", "Shape")]
    [InlineData("public record Outer { interface IShown { } }", "IShown")]
    public void a_type_declared_inside_a_record_is_refused(string source, string name)
    {
        Assert.Equal(new[] { "MW0066: " + name }, Found(source));
    }

    [Theory]
    [InlineData("public static class Holder { public record Inner(int V); public enum Kind { A } }")]
    [InlineData("public struct Holder { public record Inner(int V); }")]
    [InlineData("public record Outer(int Width); public sealed class Inner { } public enum Kind { A }")]
    public void a_record_beside_or_inside_a_class_passes(string source)
    {
        Assert.Empty(Found(source));
    }

    [Fact]
    public void the_message_says_to_declare_it_beside_the_record()
    {
        Assert.Equal(new[]
        {
            "'Inner' is declared inside the record Outer, and the game's Lua does not make a type declared in a record: new or a static member of it fails (\"attempt to call a nil value\"), and an enum of it shows its number; declare it beside the record",
        }, MapCode.MessagesOfFile("namespace Map { public record Outer(int Width) { public sealed class Inner { } } }"));
    }
}
