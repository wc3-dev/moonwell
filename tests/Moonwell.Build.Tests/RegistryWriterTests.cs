using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The registry is written as small parts, since CSharp.lua's time on a method grows with the square of its length (J271).</summary>
    public sealed class RegistryWriterTests
    {
        [Fact]
        public void register_calls_parts_that_hold_the_lines_in_order()
        {
            var lines = Enumerable.Range(0, RegistryWriter.PartSize * 2 + 1).Select(one => $"Line({one});").ToList();

            var text = RegistryWriter.Text(lines);

            Assert.Contains("        public static void Register()\n        {\n            Part0();\n            Part1();\n            Part2();\n        }\n", text);
            Assert.DoesNotContain("Part3", text);
            Assert.Contains("        private static void Part2()\n        {\n            Line(" + (RegistryWriter.PartSize * 2) + ");\n        }\n", text);
            var at = lines.Select(line => text.IndexOf("            " + line + "\n", StringComparison.Ordinal)).ToList();
            Assert.DoesNotContain(-1, at);
            Assert.Equal(at.OrderBy(one => one), at);
            Assert.True(text.IndexOf("Part1()\n        {\n            Line(" + RegistryWriter.PartSize + ");", StringComparison.Ordinal) > 0);
        }

        [Fact]
        public void no_lines_make_an_empty_register()
        {
            var text = RegistryWriter.Text(Array.Empty<string>());

            Assert.Contains("        public static void Register()\n        {\n        }\n    }\n}\n", text);
            Assert.DoesNotContain("Part", text);
        }
    }
}
