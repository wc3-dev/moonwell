using System.Buffers.Binary;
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

        private static void AssertFails(string project, string message)
        {
            var output = new StringWriter();
            var error = new StringWriter();

            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));

            Assert.NotEqual(0, exitCode);
            Assert.Contains(message, error.ToString() + output);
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
