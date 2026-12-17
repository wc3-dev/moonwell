namespace Moonwell.Analyzers.Tests;

/// <summary>MW0004 and Map.OrderedDictionaries: with it on (the default), a loop over a Dictionary is in the order the entries were added on every machine and is not reported; a HashSet still is.</summary>
public class OrderedDictionaryRuleTests
{
    private const string Loops = """
        using System.Collections.Generic;

        namespace M
        {
            public static class Loops
            {
                public static void Run(IDictionary<int, int> view)
                {
                    var map = new Dictionary<int, int>();
                    var set = new HashSet<int>();
                    foreach (var pair in map) { }
                    foreach (var key in map.Keys) { }
                    foreach (var pair in view) { }
                    foreach (var item in set) { }
                }
            }
        }
        """;

    private static string MapWith(string line) => "using Moonwell;\n\nnamespace M\n{\n    public sealed class Game : Map\n    {\n        public Game()\n        {\n            " + line + "\n        }\n    }\n}\n";

    [Fact]
    public void a_map_that_leaves_the_setting_alone_has_ordered_dictionaries_and_only_a_hash_set_is_reported()
    {
        Assert.Equal(new[] { "Loops.cs: MW0004: set" }, MapCode.CheckFiles(("Map.cs", MapWith("// OrderedDictionaries stays as it is")), ("Loops.cs", Loops)));
    }

    [Fact]
    public void setting_it_to_true_is_the_same()
    {
        Assert.Equal(new[] { "Loops.cs: MW0004: set" }, MapCode.CheckFiles(("Map.cs", MapWith("OrderedDictionaries = true;")), ("Loops.cs", Loops)));
    }

    [Fact]
    public void setting_it_to_false_reports_every_loop_as_before()
    {
        Assert.Equal(new[] { "Loops.cs: MW0004: map", "Loops.cs: MW0004: map.Keys", "Loops.cs: MW0004: view", "Loops.cs: MW0004: set" }, MapCode.CheckFiles(("Map.cs", MapWith("OrderedDictionaries = false;")), ("Loops.cs", Loops)));
    }

    [Fact]
    public void a_value_the_analyzer_cannot_read_is_taken_as_off()
    {
        var map = "using Moonwell;\n\nnamespace M\n{\n    public sealed class Game : Map\n    {\n        public static bool Fast = true;\n\n        public Game()\n        {\n            OrderedDictionaries = Fast;\n        }\n    }\n}\n";

        Assert.Equal(4, MapCode.CheckFiles(("Map.cs", map), ("Loops.cs", Loops)).Count);
    }
}
