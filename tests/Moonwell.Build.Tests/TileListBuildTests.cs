using System.Buffers.Binary;
using System.Text.RegularExpressions;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The tiles a map class declares join the end of the built map's tile list, past the game's limit an error (decision 283).</summary>
    [Collection("Builds 5")]
    public sealed class TileListBuildTests : IDisposable
    {
        // The Terrain fixture's w3e lists Ldrt, Ldro, Ldrg, Lrok, Lgrs and Lgrd.
        private static readonly string[] FixtureTiles = { "Ldrt", "Ldro", "Ldrg", "Lrok", "Lgrs", "Lgrd" };

        private readonly TestFolders folders;

        public TileListBuildTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void declared_tiles_join_the_end_of_the_list()
        {
            var project = WithTiles("Tiles.Add(Tile.LordaeronWinterSnow, Tile.LordaeronSummerDirt, Tile.BarrensDesert, Tile.LordaeronWinterSnow);");

            var (source, built) = Build(project);

            Assert.Equal(FixtureTiles.Concat(new[] { "Wsnw", "Bdsr" }), Ids(built));
            // Two ids more in the list, and every byte after it, the corners, as World Editor wrote them.
            var listEnd = 17 + (4 * FixtureTiles.Length);
            Assert.Equal(source.Length + 8, built.Length);
            Assert.Equal(source.AsSpan(listEnd).ToArray(), built.AsSpan(listEnd + 8).ToArray());
            // The list marked custom (bytes 9 to 12, after the tileset letter), which Reforged graphics need to draw Wsnw and
            // Bdsr on this Lordaeron Summer map; the header before it as it was.
            Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(source.AsSpan(9)));
            Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(built.AsSpan(9)));
            Assert.Equal(source.AsSpan(0, 9).ToArray(), built.AsSpan(0, 9).ToArray());

            var data = File.ReadAllText(Path.Combine(project, "build", "generated", "TerrainData.g.cs"));
            Assert.Contains("Tiles() => \"LdrtLdroLdrgLrokLgrsLgrdWsnwBdsr\"", data);
        }

        [Fact]
        public void no_declared_tiles_leave_the_w3e_as_it_is()
        {
            var project = WithTiles("Tiles.Add(Tile.LordaeronSummerDirt, Tile.LordaeronSummerGrass);");

            var (source, built) = Build(project);

            Assert.Equal(source, built);
        }

        [Fact]
        public void a_list_past_64_is_an_error()
        {
            // The fixture's w3e is format 12, whose corners hold 64 places; 59 tiles more make 65.
            var more = Enum.GetValues<TerrainType>().Select(type => Moonwell.MapFiles.Rawcodes.TextOf((int)type)).Distinct().Except(FixtureTiles).Take(59).ToList();
            var ids = more.Select(id => BinaryPrimitives.ReverseEndianness(Moonwell.MapFiles.Rawcodes.IdOf(id)));

            AssertFails(
                WithTiles("Tiles.AddRange(new[] { " + string.Join(", ", ids) + " });"),
                "TerrainFixture.TerrainMap.Tiles: the map's tile list would hold 65 tiles, past the 64 its w3e format holds: 6 from map\\war3map.w3e and 59 declared (" + string.Join(", ", more) + ")");
        }

        [Fact]
        public void a_list_past_16_is_an_error_in_the_old_format()
        {
            var project = WithTiles("Tiles.Add(Tile.LordaeronFallDirt, Tile.LordaeronFallRoughDirt, Tile.LordaeronFallGrassyDirt, Tile.LordaeronFallRock, Tile.LordaeronFallGrass, Tile.LordaeronFallDarkGrass, Tile.LordaeronWinterDirt, Tile.LordaeronWinterRoughDirt, Tile.LordaeronWinterGrassySnow, Tile.LordaeronWinterRock, Tile.LordaeronWinterGrass);");
            var w3e = Path.Combine(project, "map", "war3map.w3e");
            MapEnvironment ground;
            using (var reader = new BinaryReader(File.OpenRead(w3e)))
            {
                ground = reader.ReadMapEnvironment();
            }

            ground.FormatVersion = MapEnvironmentFormatVersion.v11;
            using (var writer = new BinaryWriter(File.Create(w3e)))
            {
                writer.Write(ground);
            }

            AssertFails(project, "TerrainFixture.TerrainMap.Tiles: the map's tile list would hold 17 tiles, past the 16 its w3e format holds: 6 from map\\war3map.w3e and 11 declared (Fdrt, Fdro, Fdrg, Frok, Fgrs, Fgrd, Wdrt, Wdro, Wsng, Wrok, Wgrs); declare fewer, or remove tiles the map does not use in World Editor");
        }

        [Fact]
        public void a_number_that_is_no_tile_is_an_error()
        {
            AssertFails(WithTiles("Tiles.Add(1234);"), "TerrainFixture.TerrainMap.Tiles: 1234 is no ground tile; use the Tile constants");
        }

        [Fact]
        public void a_declared_tile_that_needs_reforged_graphics_stops_a_map_that_supports_classic()
        {
            var project = WithTiles("SupportedGraphics = GraphicsModes.Classic | GraphicsModes.Reforged; Tiles.Add(Tile.LordaeronWinterSnow, Tile.LordaeronCapitalBlueMarble, Tile.UndercityDirt);");

            AssertFails(project, "TerrainFixture.TerrainMap.Tiles: the map's tile list holds tiles that need Reforged graphics (Tile.LordaeronCapitalBlueMarble, Tile.UndercityDirt in TerrainFixture.TerrainMap.Tiles), and the map supports classic graphics: ");
            AssertFails(project, "set SupportedGraphics = GraphicsModes.Reforged in the map class");
        }

        [Fact]
        public void a_map_that_supports_only_reforged_graphics_keeps_the_tile()
        {
            var project = WithTiles("SupportedGraphics = GraphicsModes.Reforged | GraphicsModes.DefinitiveEdition; Tiles.Add(Tile.LordaeronCapitalBlueMarble);");

            var (_, built) = Build(project);

            Assert.Equal(FixtureTiles.Append("eCt4"), Ids(built));
        }

        [Fact]
        public void a_tile_that_needs_reforged_graphics_in_the_w3e_is_named_by_its_id()
        {
            var project = WithTiles("SupportedGraphics = GraphicsModes.Classic;");
            var w3e = Path.Combine(project, "map", "war3map.w3e");
            MapEnvironment ground;
            using (var reader = new BinaryReader(File.OpenRead(w3e)))
            {
                ground = reader.ReadMapEnvironment();
            }

            ground.TerrainTypes.Add(Enum.GetValues<TerrainType>().Single(type => Moonwell.MapFiles.Rawcodes.TextOf((int)type) == "eCt4"));
            using (var writer = new BinaryWriter(File.Create(w3e)))
            {
                writer.Write(ground);
            }

            AssertFails(project, @"(eCt4 (Tile.LordaeronCapitalBlueMarble) in map\war3map.w3e), and the map supports classic graphics");
        }

        [Fact]
        public void tiles_of_the_other_versions_and_the_alpha_tile_need_no_reforged_graphics()
        {
            var project = WithTiles("SupportedGraphics = GraphicsModes.Classic; Tiles.Add(Tile.LordaeronWinterSnow, Tile.IcecrownSnow, Tile.MiscAlphaTile);");

            var (_, built) = Build(project);

            Assert.Equal(FixtureTiles.Concat(new[] { "Wsnw", "Isnw", "Maph" }), Ids(built));
        }

        [Fact]
        public void the_tiles_that_need_reforged_graphics_are_the_ones_whose_summary_says_so()
        {
            var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Moonwell.Terrain", "Generated", "Tile.g.cs"));
            var text = File.ReadAllText(path);
            var summaries = Regex.Matches(text, @"\(<c>(\w{4})</c>\)\.( Needs Reforged graphics: [^<]*)?</summary>\s+public const int (\w+) = ");
            var needing = summaries.Where(tile => tile.Groups[2].Success).ToList();

            Assert.Equal(224, summaries.Count);
            Assert.Equal(46, needing.Count);
            foreach (var tile in needing)
            {
                Assert.True(ReforgedTiles.TryNameOf(tile.Groups[1].Value, out var name), tile.Groups[1].Value);
                Assert.Equal(tile.Groups[3].Value, name);
            }

            foreach (var tile in summaries.Except(needing))
            {
                Assert.False(ReforgedTiles.TryNameOf(tile.Groups[1].Value, out _), tile.Groups[1].Value);
            }
        }

        private static void AssertFails(string project, string message)
        {
            var output = new StringWriter();
            var error = new StringWriter();

            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));

            Assert.NotEqual(0, exitCode);
            Assert.Contains(message, error.ToString() + output);
        }

        [Fact]
        public void a_build_check_reads_the_map_classs_settings_and_the_ground_with_its_tiles_and_runs_again_when_they_change()
        {
            var project = WithTiles("CameraBounds = new CameraBounds(-1024f, -512f, 1024f, 512f);\n            Tiles.Add(Tile.LordaeronWinterSnow, Tile.LordaeronSummerDirt);");
            Directory.CreateDirectory(Path.Combine(project, "buildtime"));
            File.WriteAllText(Path.Combine(project, "buildtime", "Fits.cs"), """
                using System;
                using System.Linq;
                using Moonwell.BuildTime;

                public sealed class Fits : BuildCheck
                {
                    public override void Run()
                    {
                        var bounds = Map.Settings.CameraBounds!;
                        var tiles = Map.Environment.TerrainTypes.Select(type => System.Text.Encoding.ASCII.GetString(BitConverter.GetBytes((int)type)));
                        Warn($"bounds {bounds.Left},{bounds.Bottom},{bounds.Right},{bounds.Top} tiles {string.Join(",", tiles)} and {string.Join(",", Map.Settings.Tiles)}");
                    }
                }
                """);

            var first = Built(project);
            Assert.Contains("bounds -1024,-512,1024,512 tiles Ldrt,Ldro,Ldrg,Lrok,Lgrs,Lgrd,Wsnw and Wsnw,Ldrt", first);

            // Nothing changed: the check is not run, and what it said is said again.
            var second = Built(project);
            Assert.Contains("bounds -1024,-512,1024,512 tiles Ldrt,Ldro,Ldrg,Lrok,Lgrs,Lgrd,Wsnw and Wsnw,Ldrt", second);

            // The map class's CameraBounds changed, which no file the check reads has: it runs again.
            var map = Path.Combine(project, "Map.cs");
            File.WriteAllText(map, File.ReadAllText(map).Replace("-1024f, -512f, 1024f, 512f", "-768f, -384f, 768f, 384f"));
            var third = Built(project);
            Assert.Contains("bounds -768,-384,768,384 tiles", third);
        }

        [Fact]
        public void a_build_step_that_reads_the_map_classs_settings_stops_the_build_and_names_build_check()
        {
            var project = WithTiles("CameraBounds = new CameraBounds(-1024f, -512f, 1024f, 512f);");
            Directory.CreateDirectory(Path.Combine(project, "buildtime"));
            File.WriteAllText(Path.Combine(project, "buildtime", "Early.cs"), "using Moonwell.BuildTime;\n\npublic sealed class Early : BuildStep\n{\n    public override void Run() { Warn(Map.Settings.Name); }\n}\n");
            var output = new StringWriter();
            var error = new StringWriter();

            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));

            Assert.Equal(1, exitCode);
            Assert.Contains("the map class's settings are read once the game's code is compiled, after a BuildStep has run: derive from BuildCheck instead", error.ToString() + output);
        }

        // What the build printed, which went well.
        private static string Built(string project)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);
            return output.ToString();
        }

        private static (byte[] Source, byte[] Built) Build(string project)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);
            return (File.ReadAllBytes(Path.Combine(project, "map", "war3map.w3e")), File.ReadAllBytes(Path.Combine(project, "build", "Terrain", "war3map.w3e")));
        }

        private static IEnumerable<string> Ids(byte[] w3e)
        {
            using var reader = new BinaryReader(new MemoryStream(w3e));
            return reader.ReadMapEnvironment().TerrainTypes.Select(type => Moonwell.MapFiles.Rawcodes.TextOf((int)type)).ToList();
        }

        // A copy of the Terrain fixture whose map class declares the tiles.
        private string WithTiles(string tiles)
        {
            var project = folders.TemporaryCopyOf("Terrain");
            var map = Path.Combine(project, "Map.cs");
            File.WriteAllText(map, File.ReadAllText(map).Replace("Components.Add(new Probe());", "Components.Add(new Probe());\n            " + tiles));
            return project;
        }
    }
}
