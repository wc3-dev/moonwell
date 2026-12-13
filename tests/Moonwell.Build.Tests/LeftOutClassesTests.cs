using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The stubs CSharp.lua compiles in place of the map's object classes that only declare, and their Lua (J271).</summary>
    public sealed class LeftOutClassesTests
    {
        private static readonly string[] Symbols = { "DEBUG", "MOONWELL_LUA" };

        private static readonly Dictionary<string, string> Listed = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Map.Objects.Archer"] = "Moonwell.Objects.NightElf.Units.Archer",
            ["Map.Objects.Shrine"] = "Map.Objects.Altar",
            ["Map.Other.Archer"] = "Moonwell.Objects.NightElf.Units.Archer",
        };

        private static string Lines(params string[] lines)
        {
            return string.Join("\n", lines) + "\n";
        }

        [Fact]
        public void a_listed_class_becomes_an_ignored_stub_on_its_lines()
        {
            var source = Lines(
                "using Moonwell.Objects;",
                "",
                "namespace Map.Objects",
                "{",
                "    /// <summary>The archer.</summary>",
                "    [ObjectId(\"e000\")]",
                "    public sealed class Archer : global::Moonwell.Objects.NightElf.Units.Archer",
                "    {",
                "        public Archer()",
                "        {",
                "            Default.Name = \"Archer\";",
                "            Default.MaxLife = 300f;",
                "        }",
                "    }",
                "",
                "    public sealed class Kept : Moonwell.Objects.NightElf.Units.Archer",
                "    {",
                "        public Kept()",
                "        {",
                "            Default.Name = \"Kept\";",
                "        }",
                "    }",
                "}");
            var written = new List<string>();

            var stubbed = LeftOutClasses.Stub(source, Symbols, Listed, written);

            Assert.Equal(new[] { "Map.Objects.Archer" }, written);
            Assert.Equal(source.Split('\n').Length, stubbed.Split('\n').Length);
            var lines = stubbed.Split('\n');
            Assert.Equal("/// @CSharpLua.Ignore", lines[4]);
            Assert.Equal("public sealed class Archer : global::Moonwell.Objects.NightElf.Units.Archer { }", lines[5]);
            Assert.All(lines.Skip(6).Take(8), line => Assert.Equal(string.Empty, line));
            Assert.Equal("    public sealed class Kept : Moonwell.Objects.NightElf.Units.Archer", lines[15]);
            Assert.DoesNotContain("ObjectId", stubbed);
        }

        [Fact]
        public void a_file_scoped_namespace_is_read()
        {
            var source = Lines(
                "namespace Map.Objects;",
                "",
                "public class Shrine : Altar",
                "{",
                "}");
            var written = new List<string>();

            var stubbed = LeftOutClasses.Stub(source, Symbols, Listed, written);

            Assert.Equal(new[] { "Map.Objects.Shrine" }, written);
            Assert.Contains("/// @CSharpLua.Ignore\npublic class Shrine : Altar { }\n", stubbed);
        }

        [Fact]
        public void a_partial_nested_or_directive_holding_class_or_one_on_a_single_line_stays()
        {
            var source = Lines(
                "namespace Map.Objects",
                "{",
                "    public sealed partial class Archer : Moonwell.Objects.NightElf.Units.Archer",
                "    {",
                "    }",
                "",
                "    public static class Holder",
                "    {",
                "        public sealed class Shrine : Altar",
                "        {",
                "        }",
                "    }",
                "}",
                "",
                "namespace Map.Other",
                "{",
                "    public sealed class Archer : Moonwell.Objects.NightElf.Units.Archer",
                "    {",
                "#if DEBUG",
                "        public Archer() { Default.Name = \"A\"; }",
                "#endif",
                "    }",
                "}",
                "",
                "namespace Map.Objects { public sealed class Shrine : Altar { } }");
            var written = new List<string>();

            var stubbed = LeftOutClasses.Stub(source, Symbols, Listed, written);

            Assert.Empty(written);
            Assert.Equal(source, stubbed);
        }

        [Fact]
        public void a_class_in_code_a_directive_holds_out_stays()
        {
            var source = Lines(
                "namespace Map.Objects",
                "{",
                "#if !MOONWELL_LUA",
                "    public sealed class Archer : Moonwell.Objects.NightElf.Units.Archer",
                "    {",
                "    }",
                "#endif",
                "}");
            var written = new List<string>();

            Assert.Equal(source, LeftOutClasses.Stub(source, Symbols, Listed, written));
            Assert.Empty(written);
        }

        [Fact]
        public void the_lua_puts_each_class_on_its_base_by_namespace()
        {
            var lua = LeftOutClasses.Lua(Listed);

            Assert.Equal(
                Lines(
                    "Map = rawget(_G, \"Map\") or {}",
                    "Map.Objects = Map.Objects or {}",
                    "Map.Other = Map.Other or {}",
                    "System.namespace(\"Map.Objects\", function (namespace)",
                    "  namespace.class(\"Archer\", function () return { base = function (out) return { out.Moonwell.Objects.NightElf.Units.Archer } end } end)",
                    "  namespace.class(\"Shrine\", function () return { base = function (out) return { out.Map.Objects.Altar } end } end)",
                    "end)",
                    "System.namespace(\"Map.Other\", function (namespace)",
                    "  namespace.class(\"Archer\", function () return { base = function (out) return { out.Moonwell.Objects.NightElf.Units.Archer } end } end)",
                    "end)"),
                lua);
        }
    }
}
