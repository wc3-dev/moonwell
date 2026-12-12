using Moonwell.Tool;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;

namespace Moonwell.Build.Tests
{
    /// <summary>What <c>moonwell resize</c> does with the old ground's border when the old ground lies inside the new playable area.</summary>
    [Collection("Builds 5")]
    public sealed class MapResizeBorderTests : IDisposable
    {
        private const byte Border = 0xCE;

        private const byte Open = 0x40;

        private readonly TestFolders folders;

        public MapResizeBorderTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_centered_ground_has_no_boundary_flag_left_inside_the_new_playable_area()
        {
            var project = Ringed(folders.TemporaryCopyOfSample(), false);

            var (exitCode, _, error) = Run("resize", project, "128", "128", "--anchor", "center");

            Assert.True(exitCode == 0, error);
            var ground = ReadGround(project);
            Assert.Equal(2928, ground.TerrainTiles.Count(tile => tile.IsEdgeTile));
            Assert.Equal(0, ground.TerrainTiles.Count(tile => tile.IsBoundary));
        }

        [Fact]
        public void the_old_border_opens_on_land_and_blight_and_stays_blocked_on_a_cliff_a_ramp_and_water()
        {
            var project = Ringed(folders.TemporaryCopyOfSample(), true);

            var (exitCode, output, error) = Run("resize", project, "128", "128", "--anchor", "center");

            Assert.True(exitCode == 0, error);
            var cells = ReadCells(project, 512);

            // The old ground's tile (column, row) is the new ground's (column + 32, row + 32); a tile's cells are 4 by 4.
            Assert.Equal(Open, cells[((32 + 30) * 4 * 512) + ((32 + 20) * 4)]);
            Assert.Equal(Border, cells[((32 + 29) * 4 * 512) + ((32 + 1) * 4)]);
            Assert.Equal(Border, cells[((32 + 60) * 4 * 512) + ((32 + 30) * 4) + 3]);
            Assert.Equal(Border, cells[((32 + 30) * 4 * 512) + ((32 + 60) * 4) + (3 * 512)]);

            // Blight only stops building: the cell is open ground with the blight flag.
            Assert.Equal(0x60, cells[((32 + 61) * 4 * 512) + ((32 + 44) * 4)]);
            Assert.Equal(64, cells.Count(cell => cell == 0x60));
            Assert.Equal(46848 + 192, cells.Count(cell => cell == Border));
            Assert.Contains("opened 22080 cells of the old border (64 of them blighted: open for walking, with the blight flag), left 192 blocked: 64 cells of a cliff, 64 of a ramp, 64 of water", output);
        }

        [Fact]
        public void the_templates_old_border_opens_whole_and_the_report_says_so()
        {
            var project = folders.TemporaryCopyOfSample();

            var (exitCode, output, error) = Run("resize", project, "128", "128", "--anchor", "center");

            Assert.True(exitCode == 0, error);
            Assert.Contains("opened 22272 cells of the old border, left 0 blocked", output);
            var cells = ReadCells(project, 512);
            Assert.Equal(46848, cells.Count(cell => cell == Border));
            Assert.Equal(512 * 512 - 46848, cells.Count(cell => cell == Open));
        }

        [Fact]
        public void with_the_default_place_only_the_top_and_the_right_of_the_old_border_lie_inside()
        {
            var project = Ringed(folders.TemporaryCopyOfSample(), false);

            var (exitCode, output, error) = Run("resize", project, "128", "128");

            Assert.True(exitCode == 0, error);
            Assert.Contains("opened 12416 cells of the old border, left 0 blocked", output);
            var ground = ReadGround(project);
            // The old border that is still in the new margin keeps its marks; the rest is cleared.
            Assert.Equal(2928, ground.TerrainTiles.Count(tile => tile.IsEdgeTile));
            Assert.Equal(616, ground.TerrainTiles.Count(tile => tile.IsBoundary));
        }

        [Fact]
        public void keep_border_leaves_the_old_border_as_it_was()
        {
            var project = Ringed(folders.TemporaryCopyOfSample(), false);

            var (exitCode, output, error) = Run("resize", project, "128", "128", "--anchor", "center", "--keep-border");

            Assert.True(exitCode == 0, error);
            var ground = ReadGround(project);
            Assert.Equal(2928 + 1392, ground.TerrainTiles.Count(tile => tile.IsEdgeTile));
            Assert.Equal(1392, ground.TerrainTiles.Count(tile => tile.IsBoundary));
            var cells = ReadCells(project, 512);
            Assert.Equal(46848 + 22272, cells.Count(cell => cell == Border));
            Assert.Contains("--keep-border", output);
            Assert.Contains("22272 cells of the old border stay as they were", output);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void a_boundary_painted_inside_the_old_playable_area_is_the_maps_own_and_stays_with_its_cells(bool keepBorder)
        {
            var project = folders.TemporaryCopyOfSample();
            var ground = ReadGround(project);
            ground.TerrainTiles[(30 * 65) + 30].IsBoundary = true;
            ground.TerrainTiles[(20 * 65) + 20].IsEdgeTile = true;
            Write(project, ground);
            var map = Path.Combine(project, "map", "war3map.wpm");
            var old = File.ReadAllBytes(map);
            foreach (var (column, row) in new[] { (30, 30), (20, 20) })
            {
                for (var cell = 0; cell < 8; cell++)
                {
                    old[16 + (((row * 4) + (cell / 2)) * 256) + (column * 4) + (cell % 2)] = Border;
                }
            }

            File.WriteAllBytes(map, old);

            var (exitCode, output, error) = keepBorder
                ? Run("resize", project, "128", "128", "--anchor", "center", "--keep-border")
                : Run("resize", project, "128", "128", "--anchor", "center");

            Assert.True(exitCode == 0, error);
            var resized = ReadGround(project);
            Assert.True(resized.TerrainTiles[((32 + 30) * 129) + 32 + 30].IsBoundary);
            Assert.False(resized.TerrainTiles[((32 + 30) * 129) + 32 + 30].IsEdgeTile);
            Assert.True(resized.TerrainTiles[((32 + 20) * 129) + 32 + 20].IsEdgeTile);
            Assert.Equal(1, resized.TerrainTiles.Count(tile => tile.IsBoundary));
            var cells = ReadCells(project, 512);
            Assert.Equal(Border, cells[(((32 + 30) * 4) * 512) + ((32 + 30) * 4)]);
            Assert.Equal(Border, cells[(((32 + 20) * 4 + 1) * 512) + ((32 + 20) * 4) + 1]);
            Assert.Contains(keepBorder ? "1392 corners keep" : "cleared on 1392 corners, opened 22272 cells", output);
        }

        [Fact]
        public void keep_border_is_an_option_of_resize_only()
        {
            var project = folders.TemporaryCopyOfSample();

            var (exitCode, _, error) = Run("build", project, "--keep-border");

            Assert.NotEqual(0, exitCode);
            Assert.Contains("--keep-border", error);
        }

        private static (int ExitCode, string Output, string Error) Run(params string[] args)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(args, output, error, (_, _) => throw new InvalidOperationException("nothing is started"));
            return (exitCode, output.ToString(), error.ToString());
        }

        // The border's corners carry the second boundary mark too, as the margin of a map saved by a newer editor does; with terrain, a cliff, a ramp, water and blight in the border.
        private static string Ringed(string project, bool terrain)
        {
            var ground = ReadGround(project);
            for (var row = 0; row < 64; row++)
            {
                for (var column = 0; column < 64; column++)
                {
                    if (column < 6 || column >= 58 || row < 4 || row >= 56)
                    {
                        ground.TerrainTiles[(row * 65) + column].IsBoundary = true;
                    }
                }
            }

            if (terrain)
            {
                ground.TerrainTiles[(30 * 65) + 2].CliffLevel = 3;
                ground.TerrainTiles[(60 * 65) + 30].CliffLevel = 3;
                ground.TerrainTiles[(60 * 65) + 30].IsRamp = true;
                ground.TerrainTiles[(30 * 65) + 60].IsWater = true;
                ground.TerrainTiles[(62 * 65) + 45].IsBlighted = true;
            }

            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(ground);
            }

            File.WriteAllBytes(Path.Combine(project, "map", "war3map.w3e"), stream.ToArray());
            return project;
        }

        private static void Write(string project, MapEnvironment ground)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(ground);
            }

            File.WriteAllBytes(Path.Combine(project, "map", "war3map.w3e"), stream.ToArray());
        }

        private static MapEnvironment ReadGround(string project)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(project, "map", "war3map.w3e")));
            return reader.ReadMapEnvironment();
        }

        private static byte[] ReadCells(string project, int across)
        {
            var bytes = File.ReadAllBytes(Path.Combine(project, "map", "war3map.wpm"));
            Assert.Equal(16 + (across * across), bytes.Length);
            return bytes.AsSpan(16).ToArray();
        }
    }
}
