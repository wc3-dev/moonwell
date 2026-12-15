using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>A map with the terrain package gets its grid written and installed; a map without it carries none of it.</summary>
    [Collection("Builds 5")]
    [Trait("Loads", "BuiltMap")]
    public sealed class TerrainBuildTests : IDisposable
    {
        private readonly SampleBuilds builds;
        private readonly TestFolders folders;

        public TerrainBuildTests(SampleBuilds builds, ITestOutputHelper output)
        {
            this.builds = builds;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void map_with_the_package_installs_the_grid()
        {
            var project = folders.TemporaryCopyOf("Terrain");
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            MapEnvironment environment;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(project, "map", "war3map.w3e"))))
            {
                environment = reader.ReadMapEnvironment();
            }

            var generated = Path.Combine(project, "build", "generated");
            var data = File.ReadAllText(Path.Combine(generated, "TerrainData.g.cs"));
            Assert.Contains("public const int Columns = " + (environment.Width + 1) + ";", data);
            Assert.Contains("public const int Rows = " + (environment.Height + 1) + ";", data);

            var main = File.ReadAllText(Path.Combine(generated, "MapMain.g.cs"));
            Assert.Contains("global::Moonwell.Terrain.Install(", main);
            Assert.Contains("global::Moonwell.Terrain.InstallTiles(global::Moonwell.Generated.TerrainData.Tiles());", main);
            Assert.Matches(@"public static string Tiles\(\) => ""([A-Za-z]{4})+"";", data);

            var script = File.ReadAllText(Path.Combine(project, "build", "Terrain", "war3map.lua"));
            using var game = new GameStandIn();
            game.Run(script);
            game.Run("main()");
            // This proves the script loads with the package's code and the grid in it, and that main runs. It does not prove
            // that Install unpacks the grid: the stubs never run the register callback. The game check covers the reads.
            Assert.Contains("GetWorldBounds", game.Calls);
            Assert.Contains("Terrain.Install", script);
            Assert.Contains("HeightGrid", script);
        }

        [Fact]
        public void keep_pathing_and_cliffs_write_the_files_and_the_install()
        {
            var project = folders.TemporaryCopyOf("Terrain");
            var map = File.ReadAllText(Path.Combine(project, "Map.cs")).Replace("            Name = \"Terrain\";", "            Name = \"Terrain\";\n            KeepPathing = true;\n            Cliffs.Add(Cliff.AtLevel(0, 0, 128, 128, 3, 1665950513));");
            File.WriteAllText(Path.Combine(project, "Map.cs"), map);
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            MapEnvironment source;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(project, "map", "war3map.w3e"))))
            {
                source = reader.ReadMapEnvironment();
            }

            MapEnvironment written;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(project, "build", "Terrain", "war3map.w3e"))))
            {
                written = reader.ReadMapEnvironment();
            }

            var raised = written.TerrainTiles.Select((tile, index) => (tile, index)).Where(pair => pair.tile.CliffLevel == 3 && source.TerrainTiles[pair.index].CliffLevel != 3).Select(pair => pair.index).ToList();
            Assert.NotEmpty(raised);
            Assert.Contains(CliffType.L_Grass, written.CliffTypes);
            Assert.All(raised, index => Assert.Equal(written.CliffTypes.IndexOf(CliffType.L_Grass), written.TerrainTiles[index].CliffTexture));

            MapPathingMap pathing;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(project, "build", "Terrain", "war3map.wpm"))))
            {
                pathing = reader.ReadMapPathingMap();
            }

            Assert.Contains(pathing.Cells, cell => (cell & PathingType.Walk) != 0);

            var generated = Path.Combine(project, "build", "generated");
            var data = File.ReadAllText(Path.Combine(generated, "TerrainData.g.cs"));
            Assert.Contains("public const int PathingColumns = " + pathing.Width + ";", data);
            Assert.Matches(@"public static string StartingPathing\(\) => ""[A-Za-z0-9+/]+"";", data);
            var main = File.ReadAllText(Path.Combine(generated, "MapMain.g.cs"));
            Assert.Contains("global::Moonwell.Terrain.InstallStartingPathing(global::Moonwell.Generated.TerrainData.PathingColumns, global::Moonwell.Generated.TerrainData.PathingRows, global::Moonwell.Generated.TerrainData.StartingPathing());", main);
        }

        [Fact]
        public void a_package_named_only_inside_the_lua_block_is_installed()
        {
            var project = folders.TemporaryCopyOf("Terrain");
            File.WriteAllText(
                Path.Combine(project, "Probe.cs"),
                "using Moonwell;\nnamespace TerrainFixture\n{\n    public sealed class Probe : GameComponent\n    {\n        public override void OnGameStart()\n        {\n#if MOONWELL_LUA\n            Terrain.Height(0f, 0f);\n#endif\n        }\n    }\n}\n");
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            var main = File.ReadAllText(Path.Combine(project, "build", "generated", "MapMain.g.cs"));
            Assert.Contains("global::Moonwell.Terrain.Install(", main);
            Assert.True(File.Exists(Path.Combine(project, "build", "generated", "TerrainData.g.cs")));
        }

        [Fact]
        public void keep_pathing_names_that_no_code_uses_the_package_it_references()
        {
            var project = folders.TemporaryCopyOf("Terrain");
            File.WriteAllText(
                Path.Combine(project, "Probe.cs"),
                "using Moonwell;\nnamespace TerrainFixture\n{\n    public sealed class Probe : GameComponent\n    {\n    }\n}\n");
            var map = File.ReadAllText(Path.Combine(project, "Map.cs")).Replace("            Name = \"Terrain\";", "            Name = \"Terrain\";\n            KeepPathing = true;");
            File.WriteAllText(Path.Combine(project, "Map.cs"), map);
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            Assert.Contains("the map class sets KeepPathing, but no code of the map names a type of Moonwell.Terrain", output.ToString());
            Assert.DoesNotContain("does not reference Moonwell.Terrain", output.ToString());
        }

        [Fact]
        public void dropping_the_package_removes_the_grid()
        {
            var project = folders.TemporaryCopyOf("Maths");
            var generated = Path.Combine(project, "build", "generated");
            Directory.CreateDirectory(generated);
            var stale = Path.Combine(generated, "TerrainData.g.cs");
            File.WriteAllText(stale, "namespace Moonwell.Generated { public static class TerrainData { public const int Columns = 1; } }\n");

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));

            Assert.True(exitCode == 0, error.ToString() + output);
            Assert.False(File.Exists(stale));
            var script = File.ReadAllText(Path.Combine(project, "build", "Maths", "war3map.lua"));
            Assert.DoesNotContain("TerrainData", script);
        }

        [Fact]
        public void sample_without_the_package_carries_none_of_it()
        {
            var script = builds.Development.Script;
            Assert.DoesNotContain("Terrain.Install", script);
            Assert.DoesNotContain("HeightGrid", script);
            Assert.DoesNotContain("TerrainData", script);
        }
    }
}
