using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>A map with the interactions package or a call of IsTree builds, and gets the table of tree types in its script; the Sample, with neither, carries none of the package and no table.</summary>
    [Collection("Builds 4")]
    [Trait("Loads", "BuiltMap")]
    public sealed class InteractionsBuildTests : IDisposable
    {
        private readonly SampleBuilds builds;
        private readonly TestFolders folders;

        public InteractionsBuildTests(SampleBuilds builds, ITestOutputHelper output)
        {
            this.builds = builds;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void map_with_the_package_gets_the_tree_table()
        {
            // The Damage fixture, which uses Moonwell.Objects, with the package referenced and IsTree called from a method.
            var project = CopyWithPackage("Damage", "DamageFixture");

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            var script = File.ReadAllText(Path.Combine(project, "build", "Damage", "war3map.lua"));
            using var game = new GameStandIn();
            game.Run(script);
            Assert.True((bool)game.Run($"return MoonwellTrees[{ObjectLua.FourCC("LTlt")}] == true")[0]);
            Assert.True((bool)game.Run($"return MoonwellTrees[{ObjectLua.FourCC("LTbr")}] == nil")[0]);

            // The compiled IsTree runs the native world's template on a destructable of each type: always a real boolean.
            game.Run("main()");
            game.Run("function isTree(id) local d = Moonwell.Destructable(); d.TypeId = Moonwell.ObjectTypes.FourCC(id); return d:IsTree() end");
            Assert.True((bool)game.Run("return isTree('LTlt') == true")[0]);
            Assert.True((bool)game.Run("return isTree('LTbr') == false")[0]);
            game.Run("saved = MoonwellTrees; MoonwellTrees = nil");
            Assert.True((bool)game.Run("return isTree('LTlt') == false")[0]);
            game.Run("MoonwellTrees = saved");
        }

        [Fact]
        public void map_that_calls_is_tree_without_the_package_gets_the_tree_table()
        {
            // IsTree is core's: the Damage fixture calling it, with no interactions package, still gets the table.
            var project = CopyCalling("Damage", "DamageFixture", package: false);

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            var script = File.ReadAllText(Path.Combine(project, "build", "Damage", "war3map.lua"));
            Assert.DoesNotContain("Moonwell.Find", script);
            using var game = new GameStandIn();
            game.Run(script);
            Assert.True((bool)game.Run($"return MoonwellTrees[{ObjectLua.FourCC("LTlt")}] == true")[0]);
        }

        [Fact]
        public void map_with_the_package_and_no_objects_is_told_it_gets_no_tree_table()
        {
            // The Maths fixture with its one use of Moonwell.Objects taken out; the standard data the table is made from is only in that library.
            var project = CopyWithPackage("Maths", "MathsFixture");
            File.WriteAllText(Path.Combine(project, "Push.cs"), "using Moonwell;\n\nnamespace MathsFixture\n{\n    public sealed class Push : GameComponent\n    {\n    }\n}\n");

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            Assert.Contains("warning  the map calls IsTree or uses Moonwell.Interactions without Moonwell.Objects: IsTree needs Moonwell.Objects", output.ToString() + error);
            Assert.DoesNotContain("MoonwellTrees = {", File.ReadAllText(Path.Combine(project, "build", "Maths", "war3map.lua")));
        }

        [Fact]
        public void a_map_that_only_reads_unit_scale_gets_the_scale_of_each_type()
        {
            // The Maths fixture's Push with one added line, a read of a unit's Scale: no Default is read and no class is declared.
            var project = CopyMathsWith("var seen = footman.Scale;");

            var script = Build(project, "Maths", out _);

            var values = script.Substring(script.LastIndexOf("MoonwellTypeValues = {", StringComparison.Ordinal));
            Assert.Contains($"[{ObjectLua.FourCC("hfoo")}] = {{ [\"usca\"] = 0.8 }}", values);
            Assert.Contains($"[{ObjectLua.FourCC("Hpal")}] = {{ [\"usca\"] = 0.935 }}", values);
            Assert.DoesNotContain("uhpm", values);
        }

        [Fact]
        public void a_map_that_reads_no_scale_and_no_default_gets_no_type_values()
        {
            var project = CopyMathsWith("");

            var script = Build(project, "Maths", out _);

            Assert.DoesNotContain("MoonwellTypeValues = {", script);
        }

        [Fact]
        public void a_map_without_objects_is_told_when_it_reads_unit_scale_and_not_otherwise()
        {
            var reads = CopyMathsWith("var seen = Unit.Create(ObjectTypes.FourCC(\"hfoo\"), Player.One, 0f, 0f, Game.Instance).Scale;", objects: false);
            Build(reads, "Maths", out var readsOutput);
            Assert.Contains("warning  the map reads Unit.Scale without Moonwell.Objects", readsOutput);

            var silent = CopyMathsWith("var seen = Game.Instance;", objects: false);
            Build(silent, "Maths", out var silentOutput);
            Assert.DoesNotContain("reads Unit.Scale without Moonwell.Objects", silentOutput);
        }

        // The Maths fixture with its Push component replaced: a footman made from Moonwell.Objects (or, without it, no unit) and the line given.
        private string CopyMathsWith(string line, bool objects = true)
        {
            var project = folders.TemporaryCopyOf("Maths");
            var body = objects
                ? "var footman = Unit.Create<Human.Units.Footman>(Player.One, 0f, 0f, Game.Instance);\n            " + line
                : line;
            File.WriteAllText(
                Path.Combine(project, "Push.cs"),
                "using Moonwell;\n" + (objects ? "using Moonwell.Objects;\n" : "") + "\nnamespace MathsFixture\n{\n    public sealed class Push : GameComponent\n    {\n        public override void OnGameStart()\n        {\n            " + body + "\n        }\n    }\n}\n");
            return project;
        }

        // Builds the project and gives the map's script and what the build said.
        private static string Build(string project, string name, out string said)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);
            said = output.ToString() + error;
            return File.ReadAllText(Path.Combine(project, "build", name, "war3map.lua"));
        }

        [Fact]
        public void map_with_the_package_builds()
        {
            var project = folders.TemporaryCopyOf("Interactions");
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            var script = File.ReadAllText(Path.Combine(project, "build", "Interactions", "war3map.lua"));
            using var game = new GameStandIn();
            game.Run(script);
            game.Run("main()");
            // The script loads with the package's types in it and main runs under the stubbed natives; the game check covers the rest.
            Assert.Contains("GetWorldBounds", game.Calls);
            Assert.Contains("Moonwell.Gizmo", script);
            Assert.Contains("Moonwell.Find", script);
            Assert.Contains("Moonwell.Interaction", script);
        }

        [Fact]
        public void sample_without_the_package_carries_none_of_it()
        {
            foreach (var script in new[] { builds.Development.Script, builds.Release.Script })
            {
                Assert.DoesNotContain("Gizmo", script);
                Assert.DoesNotContain("Moonwell.Find", script); // not plain "Find": the runtime has Array.Find and KnownUnits.Find
                Assert.DoesNotContain("Interaction", script);
                Assert.DoesNotContain("MoonwellTrees = {", script); // core's IsTree reads it by name; the table is not written
            }
        }

        // A copy of a fixture with the interactions package referenced and IsTree called from a method of its own, so that the
        // compiler keeps the reference.
        private string CopyWithPackage(string fixture, string space) => CopyCalling(fixture, space, package: true);

        // A copy of a fixture with IsTree called from a method of its own, and the interactions package referenced or not.
        private string CopyCalling(string fixture, string space, bool package)
        {
            var project = folders.TemporaryCopyOf(fixture);
            var projectFile = Path.Combine(project, fixture + ".csproj");
            if (package)
            {
                File.WriteAllText(
                    projectFile,
                    File.ReadAllText(projectFile).Replace(
                        "  </ItemGroup>\n\n</Project>",
                        "    <ProjectReference Include=\"..\\..\\..\\..\\src\\Moonwell.Interactions\\Moonwell.Interactions.csproj\" />\n  </ItemGroup>\n\n</Project>"));
            }

            File.WriteAllText(
                Path.Combine(project, "Trees.cs"),
                "namespace " + space + "\n{\n    public static class Trees\n    {\n        public static bool Check(Moonwell.Destructable destructable)\n        {\n            return destructable.IsTree();\n        }\n    }\n}\n");
            return project;
        }
    }
}
