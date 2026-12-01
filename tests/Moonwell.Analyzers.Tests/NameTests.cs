namespace Moonwell.Analyzers.Tests;

/// <summary>MW0044: a name of the map's that the game's Lua takes for a native's, or for one of Moonwell's.</summary>
public class NameTests
{
    [Theory]
    [InlineData("namespace Rect { public class Shape { } }")]
    [InlineData("namespace Rect.Shapes { public class Shape { } }")]
    [InlineData("namespace Rect;\npublic class Shape { }")]
    public void a_namespace_whose_first_name_is_a_native_is_an_error(string source)
    {
        Assert.Equal(new[] { "MW0044: Rect" }, MapCode.CheckFile(source));
    }

    [Fact]
    public void a_namespace_whose_first_name_is_a_function_of_lua_is_an_error()
    {
        Assert.Equal(new[] { "MW0044: print" }, MapCode.CheckFile("namespace print { public class Shape { } }"));
    }

    [Theory]
    [InlineData("namespace Map.Rect { public class Shape { } }")]
    [InlineData("namespace Map { namespace Rect { public class Shape { } } }")]
    [InlineData("namespace math { public class Shape { } }")]
    public void a_namespace_the_lua_can_hold_passes(string source)
    {
        Assert.Empty(MapCode.CheckFile(source));
    }

    [Theory]
    [InlineData("public class Rect { }", "Rect")]
    [InlineData("public struct Location { }", "Location")]
    [InlineData("public enum Player { One }", "Player")]
    [InlineData("public interface Filter { }", "Filter")]
    [InlineData("public class print { }", "print")]
    [InlineData("public class math { }", "math")]
    public void a_type_in_no_namespace_named_like_a_global_is_an_error(string source, string name)
    {
        Assert.Equal(new[] { "MW0044: " + name }, MapCode.CheckFile(source));
    }

    [Fact]
    public void a_type_in_a_namespace_named_like_a_native_passes()
    {
        Assert.Empty(MapCode.CheckFile("""
            namespace Map
            {
                public class Rect { }

                public class Location
                {
                    public class Filter { }
                }
            }
            """));
    }

    [Fact]
    public void a_type_with_the_full_name_of_a_moonwell_type_is_an_error()
    {
        Assert.Equal(new[] { "MW0044: Hero" }, MapCode.CheckFile("namespace Moonwell { public class Hero { } }"));
    }

    [Fact]
    public void an_internal_type_of_moonwell_counts()
    {
        Assert.Equal(new[] { "MW0044: Sweep" }, MapCode.CheckFile("namespace Moonwell { public class Sweep { } }"));
    }

    [Fact]
    public void a_new_name_in_moonwells_namespace_passes()
    {
        Assert.Empty(MapCode.CheckFile("namespace Moonwell { public class MyOwnThing { } }"));
    }

    // A native is written _G.Cos(x), so a name of the map's takes nothing's place (NameClashTests runs these in Lua).
    [Fact]
    public void a_native_called_or_given_where_a_method_or_local_has_its_name_passes()
    {
        Assert.Empty(MapCode.Check("var a = Natives.Cos(1f);", "private static float Cos(float x) { return Natives.Cos(x); }"));
        Assert.Empty(MapCode.Check("var Cos = 1f; var a = Natives.Cos(Cos); Func<float, float> f = Natives.Cos;"));
    }

    [Fact]
    public void the_messages_say_what_happens_and_what_to_do()
    {
        Assert.Equal(new[]
        {
            "'Rect' is a function of the game's Lua, and a namespace's first name is a global there, so the script stops while it loads: rename the namespace",
        }, MapCode.MessagesOfFile("namespace Rect { public class Shape { } }"));
        Assert.Equal(new[]
        {
            "'Rect' is a global of the game's Lua, and a type in no namespace is a global there too, so the script stops while it loads: put the type in a namespace",
        }, MapCode.MessagesOfFile("public class Rect { }"));
        Assert.Equal(new[]
        {
            "'Moonwell.Hero' is a type of Moonwell, and the game's Lua cannot hold two of one full name: rename it or use another namespace",
        }, MapCode.MessagesOfFile("namespace Moonwell { public class Hero { } }"));
    }

    // The keys CSharp.lua's runtime keeps in a type's table (seen in Lua, 2026-12-01): a member named so stops the script
    // while it loads (base) or fails where it is used (static, interface, __assembly__, __metatable, an event's class).
    [Theory]
    [InlineData("public class K { public int @base = 1; }", "@base")]
    [InlineData("public struct S { public int Y; public static int @static() => 3; }", "@static")]
    [InlineData("public interface I { int @interface { get; } }", "@interface")]
    [InlineData("public class K { public static int __assembly__ = 3; }", "__assembly__")]
    [InlineData("public class K { public int __metatable() => 3; }", "__metatable")]
    [InlineData("public class K { public event Action? @class; }", "@class")]
    [InlineData("public class K { public static event Action? @interface; }", "@interface")]
    [InlineData("public struct S { public int __pairs; }", "__pairs")]
    [InlineData("public class K { public class __index { } }", "__index")]
    [InlineData("public class K { public struct __name__ { } }", "__name__")]
    [InlineData("public enum E { A, @class }", "@class")]
    [InlineData("public enum E { A, __ctor__ }", "__ctor__")]
    public void a_member_named_like_a_key_of_the_lua_runtime_is_an_error(string source, string name)
    {
        Assert.Equal(new[] { "MW0044: " + name }, MapCode.CheckFile("using System;\nnamespace Map { " + source + " }").Where(found => found.StartsWith("MW0044", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("public class K { public int @default = 1; public int @extern() => 2; public int __members__ { get; set; } public int __ctor__() => 3; public int __index = 4; public int __name__ = 5; }")]
    [InlineData("public class K { public int __pairs = 1; public int Base = 2; public static int Static = 3; public int Interface => 4; public int @class = 5; }")]
    [InlineData("public class K { public class @static { } public class @base { } public class @default { } }")]
    [InlineData("public enum E { @base, @static, @interface, @default, __pairs }")]
    [InlineData("public static class K { public static int Run(int @base) { var @static = @base + 1; return @static; } }")]
    public void a_name_the_lua_runtime_does_not_keep_passes(string source)
    {
        Assert.DoesNotContain(MapCode.CheckFile("using System;\nnamespace Map { " + source + " }"), found => found.StartsWith("MW0044", StringComparison.Ordinal));
    }

    [Fact]
    public void the_message_for_a_member_says_to_rename_it()
    {
        Assert.Equal(new[]
        {
            "'base' is a key the game's Lua keeps in a type's table for its own use, so a member of that name stops the script while it loads or fails where it is used: rename the member",
            "'__index' is a key the game's Lua keeps in a type's table for its own use, so a nested type of that name stops the script while it loads or fails where it is used: rename the nested type",
            "'class' is a key the game's Lua keeps in a type's table for its own use, so an enum member of that name stops the script while it loads or fails where it is used: rename the enum member",
        }, MapCode.MessagesOfFile("namespace Map { public class K { public int @base; public class __index { } } public enum E { @class } }"));
    }

    [Theory]
    [InlineData("Probe.g.cs", "")]
    [InlineData("Probe.cs", "// <auto-generated/>\n")]
    public void a_map_file_that_looks_generated_is_checked(string path, string header)
    {
        Assert.Equal(new[] { "MW0044: Rect" }, MapCode.CheckFile(header + "namespace Rect { public class Shape { } }", path));
    }
}
