using System.Buffers.Binary;
using Moonwell.Tool;
using War3Net.Build;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using War3Net.Build.Widget;
using War3Net.Common.Extensions;
using Place3 = System.Numerics.Vector3;
using WorldEditorRegion = War3Net.Build.Environment.Region;

namespace Moonwell.Build.Tests
{
    /// <summary><c>moonwell resize</c> and <c>moonwell new --size</c> (J532): a map's ground another size, in all the files at once.</summary>
    [Collection("Builds 5")]
    public sealed class MapResizeTests : IDisposable
    {
        private const byte Border = 0xCE;

        private const byte Open = 0x40;

        private static readonly string[] SizedFiles = { "war3map.shd", "war3map.w3e", "war3map.w3i", "war3map.wpm" };

        private readonly TestFolders folders;

        public MapResizeTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_larger_ground_keeps_the_old_one_and_makes_the_files_the_new_size_together()
        {
            var project = Marked(folders.TemporaryCopyOfSample());
            var map = Path.Combine(project, "map");
            var old = ReadGround(map);

            var (exitCode, output, error) = Run("resize", project, "128", "96");

            Assert.True(exitCode == 0, error);
            Assert.Contains("✓ Wrote war3map.mmp, war3map.shd, war3map.w3e, war3map.w3i, war3map.wpm, war3mapMap.blp in map\\", output);
            var ground = ReadGround(map);
            Assert.Equal((128u, 96u), (ground.Width, ground.Height));
            Assert.Equal((old.Left, old.Bottom), (ground.Left, ground.Bottom));
            Assert.Equal(129 * 97, ground.TerrainTiles.Count);

            // A kept corner is as it was, but for the border mark, which follows the size; the rest are flat, as a new map's.
            for (var row = 0; row <= 96; row++)
            {
                for (var column = 0; column <= 128; column++)
                {
                    var tile = ground.TerrainTiles[(row * 129) + column];
                    Assert.Equal(IsEdge(column, row, 128, 96), tile.IsEdgeTile);
                    if (column <= 64 && row <= 64)
                    {
                        Assert.Equal(WithoutEdge(old.TerrainTiles[(row * 65) + column], old.FormatVersion), WithoutEdge(tile, ground.FormatVersion));
                    }
                    else
                    {
                        Assert.Equal((0f, 0f, 0, 2, 15, default(TileFlags)), (tile.Height, tile.WaterHeight, tile.Texture, tile.CliffLevel, tile.CliffTexture, tile.Flags));
                    }
                }
            }

            // The marked corner, the pathing cell and the shadow cell are where they were.
            Assert.Equal((1.5f, 2), (ground.TerrainTiles[(10 * 129) + 10].Height, ground.TerrainTiles[(10 * 129) + 10].Texture));
            var pathing = File.ReadAllBytes(Path.Combine(map, "war3map.wpm"));
            Assert.Equal((512, 384, 16 + (512 * 384)), (BinaryPrimitives.ReadInt32LittleEndian(pathing.AsSpan(8)), BinaryPrimitives.ReadInt32LittleEndian(pathing.AsSpan(12)), pathing.Length));
            Assert.Equal(0x4A, pathing[16 + (60 * 512) + 100]);
            var shadows = File.ReadAllBytes(Path.Combine(map, "war3map.shd"));
            Assert.Equal(16 * 128 * 96, shadows.Length);
            Assert.Equal(0xff, shadows[(60 * 512) + 50]);
            Assert.Equal(1, shadows.Count(shadow => shadow != 0));

            // Every other cell of the pathing is the border's or open ground, by the tile it is in.
            for (var cell = 0; cell < 512 * 384; cell++)
            {
                if (cell == (60 * 512) + 100)
                {
                    continue;
                }

                Assert.Equal(IsEdge((cell % 512) / 4, (cell / 512) / 4, 128, 96) ? Border : Open, pathing[16 + cell]);
            }

            var info = ReadInfo(map);
            Assert.Equal((116, 84), (info.PlayableMapAreaWidth, info.PlayableMapAreaHeight));
            Assert.Equal("Left = 6 Right = 6 Bottom = 4 Top = 8", info.CameraBoundsComplements!.ToString());
            Assert.Equal((-2816f, -3328f, 11008f, 6912f), (info.CameraBounds.BottomLeft.X, info.CameraBounds.BottomLeft.Y, info.CameraBounds.TopRight.X, info.CameraBounds.TopRight.Y));

            // The minimap is the old picture over the old ground and black outside the area, still 256 by 256.
            var minimap = Images.ReadBlp(File.ReadAllBytes(Path.Combine(map, "war3mapMap.blp")), "minimap");
            Assert.Equal((256, 256), (minimap.Width, minimap.Height));
            Assert.True(minimap.Pixels[((2 * 256) + 128) * 4 + 2] < 20, "the bar above the area is black");
            Assert.True(minimap.Pixels[((128 * 256) + 128) * 4 + 2] > 100, "the ground is the picture's brown");

            // Each start location's icon is where World Editor would put it for the larger picture (War3Net's MapFactory has its rule), give or take the pixel the rule rounds.
            var wanted = MapFactory.PreviewIcons(info, ground, ReadUnits(map)).Icons;
            var icons = ReadIcons(map).Icons;
            Assert.Equal(5, icons.Count);
            Assert.Equal(wanted.Count, icons.Count);
            Assert.All(wanted, icon => Assert.Contains(icons, found => found.IconType == icon.IconType && Math.Abs(found.X - icon.X) <= 1 && Math.Abs(found.Y - icon.Y) <= 1));
        }

        [Fact]
        public void a_smaller_ground_cuts_the_old_one_and_going_back_makes_the_same_files_again()
        {
            var project = Marked(folders.TemporaryCopyOfSample());
            var map = Path.Combine(project, "map");
            var before = Snapshot(map);

            var (exitCode, _, error) = Run("resize", project, "128", "96");
            Assert.True(exitCode == 0, error);
            (exitCode, var output, error) = Run("resize", project, "32", "32", "--drop-outside");
            Assert.True(exitCode == 0, error);
            Assert.Contains("a playable area of 20x20 tiles", output);
            var small = ReadGround(map);
            Assert.Equal((32u, 32u), (small.Width, small.Height));
            Assert.Equal(1.5f, small.TerrainTiles[(10 * 33) + 10].Height);
            Assert.Equal(16 * 32 * 32, File.ReadAllBytes(Path.Combine(map, "war3map.shd")).Length);
            Assert.Equal(16 + (128 * 128), File.ReadAllBytes(Path.Combine(map, "war3map.wpm")).Length);
            Assert.Equal((20, 20), (ReadInfo(map).PlayableMapAreaWidth, ReadInfo(map).PlayableMapAreaHeight));

            (exitCode, _, error) = Run("resize", project, "64", "64");
            Assert.True(exitCode == 0, error);

            // The marks lie inside the 32 by 32 tiles that stayed, so the pathing, the shadows and the info are the original's bytes again, and the corners that stayed are the original's.
            var after = Snapshot(map);
            foreach (var name in new[] { "war3map.wpm", "war3map.shd", "war3map.w3i" })
            {
                Assert.Equal(before[name], after[name]);
            }

            var again = ReadGround(map);
            var original = new MapEnvironment(again.FormatVersion);
            using (var reader = new BinaryReader(new MemoryStream(Convert.FromHexString(before["war3map.w3e"]))))
            {
                original = reader.ReadMapEnvironment();
            }

            for (var row = 0; row <= 32; row++)
            {
                for (var column = 0; column <= 32; column++)
                {
                    Assert.Equal(WithoutEdge(original.TerrainTiles[(row * 65) + column], original.FormatVersion), WithoutEdge(again.TerrainTiles[(row * 65) + column], again.FormatVersion));
                }
            }
        }

        [Fact]
        public void the_same_size_changes_nothing()
        {
            var project = folders.TemporaryCopyOfSample();
            var before = Snapshot(Path.Combine(project, "map"));

            var (exitCode, output, error) = Run("resize", project, "64", "64");

            Assert.True(exitCode == 0, error);
            Assert.Contains(@"map\ has 64x64 tiles of ground already", output);
            Assert.Equal(before, Snapshot(Path.Combine(project, "map")));
        }

        [Theory]
        [InlineData("33", "64")]
        [InlineData("64", "16")]
        [InlineData("512", "64")]
        public void a_size_world_editor_does_not_allow_is_refused_and_nothing_changes(string width, string height)
        {
            var project = folders.TemporaryCopyOfSample();
            var before = Snapshot(Path.Combine(project, "map"));

            var (exitCode, _, error) = Run("resize", project, width, height);

            Assert.Equal(1, exitCode);
            Assert.Contains("a map's", error);
            Assert.Contains("multiple of 32 tiles, 32 to 480", error);

            Assert.Equal(before, Snapshot(Path.Combine(project, "map")));
        }

        [Fact]
        public void placed_things_outside_the_new_ground_are_named_and_refused_unless_they_are_dropped()
        {
            var project = folders.TemporaryCopyOfSample();
            var map = Path.Combine(project, "map");
            Place(map, 3000f, 2500f, -1000f, -1500f);
            var before = Snapshot(map);

            var (exitCode, _, error) = Run("resize", project, "32", "32");

            Assert.Equal(1, exitCode);
            Assert.Contains("start locations (1): Player 1 (3000, 2500)", error);
            Assert.Contains("units (1): hfoo_0900 (3000, 2500)", error);
            Assert.Contains("items (1): ratc_0901 (3000, 2500)", error);
            Assert.Contains("doodads and destructables (1): LTlt_0902 (3000, 2500)", error);
            Assert.Contains("regions (1): Spawn (-1000, -1000 to 3000, 2500)", error);
            Assert.Contains("cameras (1): Intro (3000, 2500)", error);
            Assert.Contains("--drop-outside", error);
            Assert.DoesNotContain("hfoo_0903", error);
            Assert.Equal(before, Snapshot(map));

            (exitCode, var output, error) = Run("resize", project, "32", "32", "--drop-outside");
            Assert.True(exitCode == 0, error);
            Assert.Contains("removed from map\\ as outside the new ground: start locations (1); units (1); items (1); doodads and destructables (1); regions (1); cameras (1)", output);

            // What is inside stays, the region the edge cuts is cut to it, and the files' bytes are what War3Net writes of the rest.
            var units = ReadUnits(map);
            var kept = Assert.Single(units.Units);
            Assert.Equal((-1000f, -1500f, 903), (kept.Position.X, kept.Position.Y, kept.CreationNumber));
            Assert.Empty(ReadDoodads(map).Doodads);
            Assert.Empty(ReadCameras(map).Cameras);
            var region = Assert.Single(ReadRegions(map).Regions);
            Assert.Equal((-1000f, -1000f, 0f, 0f), (region.Left, region.Bottom, region.Right, region.Top));
            Assert.Equal(32u, ReadGround(map).Width);
        }

        [Fact]
        public void a_start_location_inside_stays_and_files_without_a_change_are_not_written()
        {
            var project = folders.TemporaryCopyOfSample();
            var map = Path.Combine(project, "map");
            var before = Snapshot(map);

            var (exitCode, _, error) = Run("resize", project, "96", "64");

            Assert.True(exitCode == 0, error);
            var after = Snapshot(map);
            foreach (var name in new[] { "war3mapUnits.doo", "war3map.doo", "war3map.w3r", "war3map.w3c", "war3map.wts", "war3map.wtg" }.Where(name => before.ContainsKey(name)))
            {
                Assert.Equal(before[name], after[name]);
            }

            foreach (var name in SizedFiles)
            {
                Assert.NotEqual(before[name], after[name]);
            }
        }

        [Fact]
        public void a_map_without_the_ground_files_is_refused()
        {
            var project = folders.TemporaryCopyOfSample();
            File.Delete(Path.Combine(project, "map", "war3map.w3e"));

            var (exitCode, _, error) = Run("resize", project, "96", "64");

            Assert.Equal(1, exitCode);
            Assert.Contains(@"map\war3map.w3e is missing, so the map has no ground to resize", error);
        }

        [Fact]
        public void a_shadow_file_of_another_size_than_the_ground_is_refused()
        {
            var project = folders.TemporaryCopyOfSample();
            var map = Path.Combine(project, "map");
            File.WriteAllBytes(Path.Combine(map, "war3map.shd"), new byte[10]);
            var before = Snapshot(map);

            var (exitCode, _, error) = Run("resize", project, "96", "64");

            Assert.Equal(1, exitCode);
            Assert.Contains(@"map\war3map.shd is 10 bytes, but the ground of 64 by 64 tiles needs 65536", error);
            Assert.Equal(before, Snapshot(map));
        }

        [Fact]
        public void a_new_map_of_a_size_has_its_ground_centered_and_every_file_that_size()
        {
            var parent = folders.TemporaryFolderOutsideRepository();

            var folder = NewMap.Write("Wide", parent, "1.2.3", size: (128, 96));

            var map = Path.Combine(folder, "map.w3x");
            var ground = ReadGround(map);
            Assert.Equal((128u, 96u, -8192f, -6144f), (ground.Width, ground.Height, ground.Left, ground.Bottom));
            Assert.Equal(129 * 97, ground.TerrainTiles.Count);
            Assert.Equal(16 + (512 * 384), File.ReadAllBytes(Path.Combine(map, "war3map.wpm")).Length);
            Assert.Equal(16 * 128 * 96, File.ReadAllBytes(Path.Combine(map, "war3map.shd")).Length);
            var info = ReadInfo(map);
            Assert.Equal((116, 84), (info.PlayableMapAreaWidth, info.PlayableMapAreaHeight));
            Assert.Equal((-6912f, -5376f, 6912f, 4864f), (info.CameraBounds.BottomLeft.X, info.CameraBounds.BottomLeft.Y, info.CameraBounds.TopRight.X, info.CameraBounds.TopRight.Y));

            // The template's start location is still in the playable area's middle, and so is its icon in the picture.
            var start = Assert.Single(ReadUnits(map).Units, unit => unit.IsPlayerStartLocation());
            Assert.Equal((0f, -256f), (start.Position.X, start.Position.Y));
            var icon = Assert.Single(ReadIcons(map).Icons);
            Assert.Equal((128, 128), (icon.X, icon.Y));
            var minimap = Images.ReadBlp(File.ReadAllBytes(Path.Combine(map, "war3mapMap.blp")), "minimap");
            Assert.Equal((256, 256), (minimap.Width, minimap.Height));
            Assert.Contains("Version=\"1.2.3\"", File.ReadAllText(Path.Combine(folder, "Wide.csproj")));
        }

        [Fact]
        public void a_new_map_of_the_templates_size_is_the_template_and_a_size_not_allowed_makes_nothing()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var template = NewMap.Write("Plain", parent, "1.2.3");
            var same = NewMap.Write("Same", parent, "1.2.3", size: (64, 64));

            foreach (var name in new[] { "war3map.w3e", "war3map.wpm", "war3map.shd", "war3map.w3i", "war3mapMap.blp", "war3map.mmp" })
            {
                Assert.Equal(File.ReadAllBytes(Path.Combine(template, "map.w3x", name)), File.ReadAllBytes(Path.Combine(same, "map.w3x", name)));
            }

            var error = Assert.Throws<BuildException>(() => NewMap.Write("Odd", parent, "1.2.3", size: (100, 64)));
            Assert.Contains("a map's width is a multiple of 32 tiles, 32 to 480, as World Editor sets it; 100 is not", error.Message);
            Assert.False(Directory.Exists(Path.Combine(parent, "Odd")));
        }

        [Fact]
        public void the_largest_map_is_made_and_its_files_are_the_sizes_the_game_reads()
        {
            var parent = folders.TemporaryFolderOutsideRepository();

            var folder = NewMap.Write("Huge", parent, "1.2.3", size: (480, 480));

            var map = Path.Combine(folder, "map.w3x");
            Assert.Equal(16 * 480 * 480, File.ReadAllBytes(Path.Combine(map, "war3map.shd")).Length);
            Assert.Equal(16 + (1920 * 1920), File.ReadAllBytes(Path.Combine(map, "war3map.wpm")).Length);
            Assert.Equal(481 * 481, ReadGround(map).TerrainTiles.Count);
            var info = ReadInfo(map);
            Assert.Equal((468, 468), (info.PlayableMapAreaWidth, info.PlayableMapAreaHeight));
        }

        private static (int ExitCode, string Output, string Error) Run(params string[] args)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(args, output, error, (_, _) => throw new InvalidOperationException("nothing is started"));
            return (exitCode, output.ToString(), error.ToString());
        }

        // The margins of World Editor's new map, 6 left and right, 4 below and 8 above: a corner of the border.
        private static bool IsEdge(int column, int row, int width, int height)
        {
            return column < width && row < height && (column < 6 || column >= width - 6 || row < 4 || row >= height - 8);
        }

        // Puts a mark in the ground, the pathing and the shadows, each at a place the larger ground keeps.
        private static string Marked(string project)
        {
            var map = Path.Combine(project, "map");
            var ground = ReadGround(map);
            var tile = ground.TerrainTiles[(10 * 65) + 10];
            tile.Height = 1.5f;
            tile.Texture = 2;
            File.WriteAllBytes(Path.Combine(map, "war3map.w3e"), Bytes(writer => writer.Write(ground)));

            var pathing = File.ReadAllBytes(Path.Combine(map, "war3map.wpm"));
            pathing[16 + (60 * 256) + 100] = 0x4A;
            File.WriteAllBytes(Path.Combine(map, "war3map.wpm"), pathing);

            var shadows = File.ReadAllBytes(Path.Combine(map, "war3map.shd"));
            shadows[(60 * 256) + 50] = 0xff;
            File.WriteAllBytes(Path.Combine(map, "war3map.shd"), shadows);
            return project;
        }

        private static byte[] WithoutEdge(TerrainTile tile, MapEnvironmentFormatVersion format)
        {
            tile.IsEdgeTile = false;
            return Bytes(writer => writer.Write(tile, format));
        }

        // Puts a start location, a unit, an item, a doodad, a region and a camera at (x, y), and a unit at (insideX, insideY).
        private static void Place(string map, float x, float y, float insideX, float insideY)
        {
            var units = ReadUnits(map);
            var at = new Place3(x, y, 0f);

            // The Sample's other start locations and units are in the lower right, which a smaller ground leaves outside too.
            var start = units.Units.First(unit => unit.IsPlayerStartLocation() && unit.OwnerId == 0);
            units.Units.RemoveAll(unit => unit != start);
            start.Position = at;
            units.Units.Add(new UnitData { TypeId = "hfoo".FromRawcode(), SkinId = "hfoo".FromRawcode(), Position = at, Scale = Place3.One, HeroLevel = 1, CreationNumber = 900 });
            units.Units.Add(new UnitData { TypeId = "ratc".FromRawcode(), SkinId = "ratc".FromRawcode(), Position = at, Scale = Place3.One, HeroLevel = 0, CreationNumber = 901 });
            units.Units.Add(new UnitData { TypeId = "hfoo".FromRawcode(), SkinId = "hfoo".FromRawcode(), Position = new Place3(insideX, insideY, 0f), Scale = Place3.One, HeroLevel = 1, CreationNumber = 903 });
            foreach (var unit in units.Units.Where(unit => unit.CreationNumber is 900 or 901 or 903))
            {
                unit.RandomData = units.Units[0].RandomData;
            }

            File.WriteAllBytes(Path.Combine(map, "war3mapUnits.doo"), Bytes(writer => writer.Write(units)));

            var doodads = new MapDoodads(MapWidgetsFormatVersion.v8, MapWidgetsSubVersion.v11, true);
            doodads.Doodads.Add(new DoodadData
            {
                TypeId = "LTlt".FromRawcode(),
                SkinId = "LTlt".FromRawcode(),
                Position = at,
                Scale = Place3.One,
                State = DoodadState.Normal,
                Life = 100,
                CreationNumber = 902,
            });
            File.WriteAllBytes(Path.Combine(map, "war3map.doo"), Bytes(writer => writer.Write(doodads)));

            var regions = ReadRegions(map);
            regions.Regions.Add(new WorldEditorRegion { Name = "Spawn", Left = -1000f, Bottom = -1000f, Right = x, Top = y, AmbientSound = string.Empty });
            File.WriteAllBytes(Path.Combine(map, "war3map.w3r"), Bytes(writer => writer.Write(regions)));

            var cameras = ReadCameras(map);
            cameras.Cameras.Add(new War3Net.Build.Environment.Camera { Name = "Intro", TargetPosition = new System.Numerics.Vector2(x, y) });
            File.WriteAllBytes(Path.Combine(map, "war3map.w3c"), Bytes(writer => writer.Write(cameras)));
        }

        private static MapEnvironment ReadGround(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.w3e")));
            return reader.ReadMapEnvironment();
        }

        private static MapInfo ReadInfo(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.w3i")));
            return reader.ReadMapInfo();
        }

        private static MapPreviewIcons ReadIcons(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.mmp")));
            return reader.ReadMapPreviewIcons();
        }

        private static MapUnits ReadUnits(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3mapUnits.doo")));
            return reader.ReadMapUnits();
        }

        private static MapDoodads ReadDoodads(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.doo")));
            return reader.ReadMapDoodads();
        }

        private static MapRegions ReadRegions(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.w3r")));
            return reader.ReadMapRegions();
        }

        private static MapCameras ReadCameras(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.w3c")));
            return reader.ReadMapCameras();
        }

        private static SortedDictionary<string, string> Snapshot(string map)
        {
            return new SortedDictionary<string, string>(Directory.EnumerateFiles(map).ToDictionary(path => Path.GetFileName(path), path => Convert.ToHexString(File.ReadAllBytes(path))));
        }

        private static byte[] Bytes(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                write(writer);
            }

            return stream.ToArray();
        }
    }
}
