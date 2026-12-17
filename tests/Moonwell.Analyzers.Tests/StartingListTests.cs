namespace Moonwell.Analyzers.Tests;

/// <summary>The lists of components a class starts with, and the map's other lists, can only be added to: assigning one is the compiler's error CS0200.</summary>
public class StartingListTests
{
    private static List<string> Errors(string source) => MapCode.Diagnose(source).Errors;

    [Theory]
    [InlineData("Unit", "Components = new() { };")]
    [InlineData("Item", "Components = new() { };")]
    [InlineData("Destructable", "Components = new() { };")]
    [InlineData("Map", "Components = new() { };")]
    [InlineData("Map", "PlayerComponents = new() { };")]
    [InlineData("Map", "Slots = new() { };")]
    [InlineData("Map", "Tiles = new() { };")]
    [InlineData("Map", "Cliffs = new() { };")]
    public void assigning_a_list_does_not_compile(string baseClass, string line)
    {
        var errors = Errors($"using Moonwell;\nnamespace M\n{{\n    public sealed class Mine : {baseClass}\n    {{\n        public Mine()\n        {{\n            {line}\n        }}\n    }}\n}}\n");

        Assert.Contains(errors, error => error.Contains("CS0200", StringComparison.Ordinal));
    }

    [Fact]
    public void adding_to_a_list_compiles()
    {
        Assert.Empty(Errors("using Moonwell;\nnamespace M\n{\n    public sealed class Mine : Map\n    {\n        public Mine()\n        {\n            Tiles.Add(1);\n            Components.Add(new Start(), new Start());\n        }\n    }\n\n    public sealed class Start : GameComponent\n    {\n    }\n}\n"));
    }
}
