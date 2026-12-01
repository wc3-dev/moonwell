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

    // The keys CSharp.lua's runtime keeps in a type's table (seen in Lua, 2026-12-01, with 2.0.4-moonwell.32): a nested type
    // or an enum member named so stops the script while it loads or fails where it is used, and so does a primary
    // constructor's parameter named base, static or __metadata__; a record's property of a name the compiler changes reads nil
    // or shows that name.
    [Theory]
    [InlineData("public class K { public class __index { } }", "__index")]
    [InlineData("public class K { public struct __name__ { } }", "__name__")]
    [InlineData("public class K { public class __metatable { } }", "__metatable")]
    [InlineData("public enum E { A, @class }", "@class")]
    [InlineData("public enum E { A, __ctor__ }", "__ctor__")]
    [InlineData("public enum E { A, __metadata__ }", "__metadata__")]
    [InlineData("public record R(int @base, int Y);", "@base")]
    [InlineData("public record struct R(int @default, int Y);", "@default")]
    [InlineData("public record R(int __call, int Y);", "__call")]
    [InlineData("public record R { public int @interface { get; init; } }", "@interface")]
    [InlineData("public record R(int Y) { static int __eq { get; set; } }", "__eq")]
    [InlineData("public class K(int @base) { public int B => @base; }", "@base")]
    [InlineData("public struct S(int @static) { public int V = @static; }", "@static")]
    [InlineData("public class B(int v) { public int V = v; } public class K(int __metadata__) : B(__metadata__) { }", "__metadata__")]
    public void a_name_the_lua_takes_for_its_own_is_an_error(string source, string name)
    {
        Assert.Equal(new[] { "MW0044: " + name }, MapCode.CheckFile("using System;\nnamespace Map { " + source + " }").Where(found => found.StartsWith("MW0044", StringComparison.Ordinal)));
    }

    // The compiler renames a member of a class, struct or interface named like these since 2.0.4-moonwell.32, and each was seen
    // right in Lua (2026-12-01): a field, method, property or event, static or not, as were the names here of the rest.
    [Theory]
    [InlineData("public class K { public int @base = 1; public static int @static = 2; public int @interface() => 3; public int __assembly__ { get; set; } public int __metatable = 5; }")]
    [InlineData("public class K { public event Action? @class; public static event Action? @interface; public event Action? __metatable; }")]
    [InlineData("public struct S { public int __pairs; public int Y; public static int @static() => 3; public int @default; }")]
    [InlineData("public interface I { int @interface { get; } int @base(); int __assembly__ { get; } }")]
    [InlineData("public class K { public int @default = 1; public int @extern() => 2; public int __members__ { get; set; } public int __ctor__() => 3; public int __index = 4; public int __name__ = 5; }")]
    [InlineData("public class K { public class @static { } public class @base { } public class @default { } public class @class { } public class @interface { } public class __pairs { } }")]
    [InlineData("public enum E { @base, @static, @interface, @default, __pairs, __metatable }")]
    [InlineData("public static class K { public static int Run(int @base) { var @static = @base + 1; return @static; } }")]
    [InlineData("public record R(int Y) { public int @base() => 7; public static int @static() => 8; }")]
    [InlineData("public record R(int Kind, int @extern); public class K(int @class, int @default, int __assembly__) { public int V => @class + @default + __assembly__; }")]
    public void a_name_the_lua_holds_passes(string source)
    {
        Assert.DoesNotContain(MapCode.CheckFile("using System;\nnamespace Map { " + source + " }"), found => found.StartsWith("MW0044", StringComparison.Ordinal));
    }

    // A positional record parameter named like a member the Lua keeps in a local of the code around the record: the compiler
    // renames the parameter since 2.0.4-moonwell.32, and the property reads nil (seen in Lua, 2026-12-01).
    [Theory]
    [InlineData("public static class K { static int Size() => 3; record Shape(int Sides, int Size); }", "Size")]
    [InlineData("public class K { int Size() => 3; record Shape(int Sides, int Size); }", "Size")]
    [InlineData("public static class K { public static int Size = 3; record struct Shape(int Sides, int Size); }", "Size")]
    [InlineData("public static class K { public static int Size { get; set; } = 3; record Shape(int Sides, int Size); }", "Size")]
    [InlineData("public static class K { static event Action? Size; static void Raise() => Size?.Invoke(); record Shape(int Sides, int Size); }", "Size")]
    [InlineData("public static class K { static int Q => 3; record Shape(int Sides, int getQ); }", "getQ")]
    [InlineData("public static class K { static int Size() => 3; public static class Mid { public record Shape(int Sides, int Size); } }", "Size")]
    public void a_record_parameter_named_like_a_member_kept_around_it_is_an_error(string source, string name)
    {
        Assert.Equal(new[] { "MW0044: " + name }, MapCode.CheckFile("using System;\nnamespace Map { " + source + " }").Where(found => found.StartsWith("MW0044", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("public class K { int Size = 3; int Area { get; set; } const int Depth = 1; class Width { } record Shape(int Size, int Area, int Depth, int Width, int getArea); }")]
    [InlineData("public static class K { static int Size() => 3; } public record Shape(int Sides, int Size);")]
    [InlineData("public class B { public static int Size() => 3; } public class K : B { record Shape(int Sides, int Size); }")]
    public void a_record_parameter_named_like_nothing_kept_around_it_passes(string source)
    {
        Assert.DoesNotContain(MapCode.CheckFile("using System;\nnamespace Map { " + source + " }"), found => found.StartsWith("MW0044", StringComparison.Ordinal));
    }

    [Fact]
    public void the_message_for_a_key_says_to_rename_it()
    {
        Assert.Equal(new[]
        {
            "'__index' is a key the game's Lua keeps in a type's table for its own use, so a nested type of that name stops the script while it loads or fails where it is used: rename the nested type",
            "'class' is a key the game's Lua keeps in a type's table for its own use, so an enum member of that name stops the script while it loads or fails where it is used: rename the enum member",
            "'base' is a name the game's Lua gives another name, which a record's ToString, deconstruction and positional property do not follow: there a positional one reads nil, and ToString shows the other name; rename the property",
            "'static' is a key the game's Lua keeps in a type's table for its own use, so a primary constructor's parameter of that name stops the script while it loads or fails where the type is made: rename the parameter",
        }, MapCode.MessagesOfFile("namespace Map { public class K { public class __index { } } public enum E { @class } public record R(int @base); public class P(int @static) { public int V => @static; } }"));
    }

    [Theory]
    [InlineData("Probe.g.cs", "")]
    [InlineData("Probe.cs", "// <auto-generated/>\n")]
    public void a_map_file_that_looks_generated_is_checked(string path, string header)
    {
        Assert.Equal(new[] { "MW0044: Rect" }, MapCode.CheckFile(header + "namespace Rect { public class Shape { } }", path));
    }
}
