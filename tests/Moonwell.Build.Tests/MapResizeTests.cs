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

        [Theory]
        [InlineData("32,0", 32, 0)]
        [InlineData("0,32", 0, 32)]
        [InlineData("64,32", 64, 32)]
        public void an_offset_places_the_old_ground_in_the_new_one_in_every_file(string offset, int across, int up)
        {
            var project = Marked(folders.TemporaryCopyOfSample());
            var map = Path.Combine(project, "map");
            var old = ReadGround(map);

            var (exitCode, output, error) = Run("resize", project, "128", "96", "--offset", offset);

            Assert.True(exitCode == 0, error);
            Assert.Contains($"the new ground's lower left corner is at {old.Left - (128f * across)}, {old.Bottom - (128f * up)}, with the old ground {across} tiles across and {up} up from it; the old ground and what is placed on it are where they were", output);
            var ground = ReadGround(map);
            Assert.Equal((128u, 96u, old.Left - (128f * across), old.Bottom - (128f * up)), (ground.Width, ground.Height, ground.Left, ground.Bottom));

            // The marked corner, the pathing cell and the shadow cell are where the old ground is; the corner before it is new, flat ground.
            var marked = ground.TerrainTiles[((10 + up) * 129) + 10 + across];
            Assert.Equal((1.5f, 2), (marked.Height, marked.Texture));
            if (across > 0)
            {
                Assert.Equal((0f, 2, 15), (ground.TerrainTiles[10 * 129].Height, ground.TerrainTiles[10 * 129].CliffLevel, ground.TerrainTiles[10 * 129].CliffTexture));
            }

            for (var row = 0; row <= 96; row++)
            {
                for (var column = 0; column <= 128; column++)
                {
                    var tile = ground.TerrainTiles[(row * 129) + column];
                    Assert.Equal(IsEdge(column, row, 128, 96), tile.IsEdgeTile);
                    var (oldColumn, oldRow) = (column - across, row - up);
                    if (oldColumn is >= 0 and <= 64 && oldRow is >= 0 and <= 64)
                    {
                        Assert.Equal(WithoutEdge(old.TerrainTiles[(oldRow * 65) + oldColumn], old.FormatVersion), WithoutEdge(tile, ground.FormatVersion));
                    }
                    else
                    {
                        Assert.Equal((0f, 0f, 0, 2, 15), (tile.Height, tile.WaterHeight, tile.Texture, tile.CliffLevel, tile.CliffTexture));
                    }
                }
            }

            var pathing = File.ReadAllBytes(Path.Combine(map, "war3map.wpm"));
            Assert.Equal(0x4A, pathing[16 + ((60 + (4 * up)) * 512) + 100 + (4 * across)]);
            Assert.Equal(1, pathing.Skip(16).Count(cell => cell == 0x4A));
            var shadows = File.ReadAllBytes(Path.Combine(map, "war3map.shd"));
            Assert.Equal(0xff, shadows[((60 + (4 * up)) * 512) + 50 + (4 * across)]);
            Assert.Equal(1, shadows.Count(shadow => shadow != 0));

            // Every pathing cell is the border's or open ground by the tile it is in now, but the one marked.
            for (var cell = 0; cell < 512 * 384; cell++)
            {
                if (pathing[16 + cell] != 0x4A)
                {
                    Assert.Equal(IsEdge((cell % 512) / 4, (cell / 512) / 4, 128, 96) ? Border : Open, pathing[16 + cell]);
                }
            }

            // The start locations are where they were in the world, and each icon is where World Editor would put it for them.
            var units = ReadUnits(map);
            var wanted = MapFactory.PreviewIcons(ReadInfo(map), ground, units).Icons;
            var icons = ReadIcons(map).Icons;
            Assert.Equal(wanted.Count, icons.Count);
            Assert.All(wanted, icon => Assert.Contains(icons, found => found.IconType == icon.IconType && Math.Abs(found.X - icon.X) <= 1 && Math.Abs(found.Y - icon.Y) <= 1));
            var original = ReadUnits(Path.Combine(TestFolders.Fixture("Sample"), "map"));
            Assert.Equal(original.Units.Select(unit => (unit.Position.X, unit.Position.Y)), units.Units.Select(unit => (unit.Position.X, unit.Position.Y)));
            var originalInfo = ReadInfo(Path.Combine(TestFolders.Fixture("Sample"), "map"));
            Assert.Equal(originalInfo.Players.Select(player => (player.StartPosition.X, player.StartPosition.Y)), ReadInfo(map).Players.Select(player => (player.StartPosition.X, player.StartPosition.Y)));

            // The old picture lies where the old ground does in the new playable area: its middle is the picture's brown, which is dark blue-poor in the black bars.
            var minimap = Images.ReadBlp(File.ReadAllBytes(Path.Combine(map, "war3mapMap.blp")), "minimap");
            var (centerX, centerY) = ((26 + across) * 128f, (26 + up) * 128f);
            var side = 116 * 128f;
            var middleColumn = (int)(centerX / side * 256);
            var middleRow = (int)((1f - ((centerY + (16 * 128f)) / side)) * 256);
            Assert.True(minimap.Pixels[((middleRow * 256) + middleColumn) * 4 + 2] > 100, "the old ground's middle is the picture's brown");
        }

        [Fact]
        public void what_is_placed_stays_where_it_is_in_the_world_and_cliff_doodads_follow_the_ground()
        {
            var project = folders.TemporaryCopyOfSample();
            var map = Path.Combine(project, "map");
            Place(map, 1000f, 500f, -1000f, -1500f);
            AddCliff(map, 3, 5);
            var before = Snapshot(map);

            var (exitCode, _, error) = Run("resize", project, "128", "96", "--offset", "64,32");

            Assert.True(exitCode == 0, error);
            var after = Snapshot(map);
            foreach (var name in new[] { "war3mapUnits.doo", "war3map.w3r", "war3map.w3c" })
            {
                Assert.Equal(before[name], after[name]);
            }

            var doodads = ReadDoodads(map);
            Assert.Equal((1000f, 500f), (doodads.Doodads[0].Position.X, doodads.Doodads[0].Position.Y));
            Assert.Equal((3 + 64, 5 + 32), (doodads.SpecialDoodads[0].Position.X, doodads.SpecialDoodads[0].Position.Y));
        }

        [Fact]
        public void a_centred_ground_made_larger_with_the_center_anchor_stays_centred()
        {
            var project = Marked(folders.TemporaryCopyOfSample());
            var map = Path.Combine(project, "map");
            Place(map, 100f, 200f, 100f, 200f);

            var (exitCode, _, error) = Run("resize", project, "128", "128", "--anchor", "center");

            Assert.True(exitCode == 0, error);
            var ground = ReadGround(map);
            Assert.Equal((-8192f, -8192f), (ground.Left, ground.Bottom));
            Assert.Equal((8192f, 8192f), (ground.Right, ground.Top));
            Assert.Equal(1.5f, ground.TerrainTiles[(42 * 129) + 42].Height);
            Assert.All(ReadUnits(map).Units, unit => Assert.Equal((100f, 200f), (unit.Position.X, unit.Position.Y)));
        }

        [Fact]
        public void a_negative_offset_leaves_the_things_on_the_cropped_strip_outside_by_where_they_are()
        {
            var project = folders.TemporaryCopyOfSample();
            var map = Path.Combine(project, "map");
            Place(map, -3000f, -3000f, 3000f, 3000f);
            var before = Snapshot(map);

            var (exitCode, _, error) = Run("resize", project, "32", "32", "--offset", "-32,-32");

            Assert.Equal(1, exitCode);
            Assert.Contains("units (1): hfoo_0900 (-3000, -3000)", error);
            Assert.DoesNotContain("hfoo_0903", error);
            Assert.Equal(before, Snapshot(map));

            (exitCode, _, error) = Run("resize", project, "32", "32", "--offset", "-32,-32", "--drop-outside");
            Assert.True(exitCode == 0, error);
            var kept = Assert.Single(ReadUnits(map).Units);
            Assert.Equal((3000f, 3000f), (kept.Position.X, kept.Position.Y));
        }

        [Theory]
        [InlineData("96,0", "must be 0 to 64 across and 0 to 32 up")]
        [InlineData("0,-32", "must be 0 to 64 across and 0 to 32 up")]
        [InlineData("16,0", "in multiples of 32 tiles")]
        [InlineData("0,64", "from the lower left corner --offset may be 0 to 64 across and 0 to 32 up")]
        public void an_offset_that_puts_the_old_ground_outside_the_new_one_is_refused_with_the_range_and_nothing_changes(string offset, string said)
        {
            var project = folders.TemporaryCopyOfSample();
            var before = Snapshot(Path.Combine(project, "map"));

            var (exitCode, _, error) = Run("resize", project, "128", "96", "--offset", offset);

            Assert.Equal(1, exitCode);
            Assert.Contains(said, error);
            Assert.Equal(before, Snapshot(Path.Combine(project, "map")));
        }

        [Fact]
        public void an_anchor_is_the_offset_of_that_corner_and_an_offset_adds_to_it()
        {
            var first = Marked(folders.TemporaryCopyOfSample());
            var second = Marked(folders.TemporaryCopyOfSample());
            var third = Marked(folders.TemporaryCopyOfSample());
            var fourth = Marked(folders.TemporaryCopyOfSample());

            Assert.Equal(0, Run("resize", first, "128", "96", "--anchor", "top-right").ExitCode);
            Assert.Equal(0, Run("resize", second, "128", "96", "--offset", "64,32").ExitCode);
            Assert.Equal(0, Run("resize", third, "192", "128", "--anchor", "center").ExitCode);
            Assert.Equal(0, Run("resize", fourth, "192", "128", "--offset", "64,32").ExitCode);

            Assert.Equal(Snapshot(Path.Combine(second, "map")), Snapshot(Path.Combine(first, "map")));
            Assert.Equal(Snapshot(Path.Combine(fourth, "map")), Snapshot(Path.Combine(third, "map")));

            var added = Marked(folders.TemporaryCopyOfSample());
            Assert.Equal(0, Run("resize", added, "128", "96", "--anchor", "top-right", "--offset", "-32,-32").ExitCode);
            var plain = Marked(folders.TemporaryCopyOfSample());
            Assert.Equal(0, Run("resize", plain, "128", "96", "--offset", "32,0").ExitCode);
            Assert.Equal(Snapshot(Path.Combine(plain, "map")), Snapshot(Path.Combine(added, "map")));
        }

        [Fact]
        public void an_anchor_that_halves_a_difference_that_is_not_a_multiple_of_the_step_is_refused()
        {
            var project = folders.TemporaryCopyOfSample();
            var before = Snapshot(Path.Combine(project, "map"));

            var (exitCode, _, error) = Run("resize", project, "128", "96", "--anchor", "center");

            Assert.Equal(1, exitCode);
            Assert.Contains("in multiples of 32 tiles", error);
            Assert.Contains("the anchor center", error);
            Assert.Equal(before, Snapshot(Path.Combine(project, "map")));
        }

        [Fact]
        public void the_default_and_the_lower_left_anchor_and_no_offset_are_the_same_placement()
        {
            var first = Marked(folders.TemporaryCopyOfSample());
            var second = Marked(folders.TemporaryCopyOfSample());

            Assert.Equal(0, Run("resize", first, "128", "96").ExitCode);
            Assert.Equal(0, Run("resize", second, "128", "96", "--anchor", "bottom-left", "--offset", "0,0").ExitCode);

            Assert.Equal(Snapshot(Path.Combine(first, "map")), Snapshot(Path.Combine(second, "map")));
        }

        [Fact]
        public void a_smaller_ground_with_a_negative_offset_keeps_the_upper_right_of_the_old_one()
        {
            var project = Marked(folders.TemporaryCopyOfSample());
            var map = Path.Combine(project, "map");
            var old = ReadGround(map);
            old.TerrainTiles[(40 * 65) + 40].Height = 2.5f;
            File.WriteAllBytes(Path.Combine(map, "war3map.w3e"), Bytes(writer => writer.Write(old)));

            var (exitCode, _, error) = Run("resize", project, "32", "32", "--offset", "-32,-32", "--drop-outside");

            Assert.True(exitCode == 0, error);
            var ground = ReadGround(map);
            Assert.Equal((32u, 32u), (ground.Width, ground.Height));
            Assert.Equal(2.5f, ground.TerrainTiles[(8 * 33) + 8].Height);
            Assert.Equal(WithoutEdge(old.TerrainTiles[(40 * 65) + 40], old.FormatVersion), WithoutEdge(ground.TerrainTiles[(8 * 33) + 8], ground.FormatVersion));
            Assert.Equal(16 * 32 * 32, File.ReadAllBytes(Path.Combine(map, "war3map.shd")).Length);

            var (again, _, refused) = Run("resize", project, "32", "32", "--offset", "32,0");
            Assert.Equal(1, again);
            Assert.Contains("must be 0 to 0 across and 0 to 0 up", refused);
        }

        [Theory]
        [InlineData("--anchor", "middle")]
        [InlineData("--offset", "3")]
        [InlineData("--offset", "a,b")]
        public void a_place_that_is_not_one_is_a_mistake_in_the_arguments(string option, string value)
        {
            var (exitCode, _, error) = Run("resize", "128", "96", option, value);

            Assert.Equal(2, exitCode);
            Assert.Contains(option, error);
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

        // Puts a cliff doodad at a ground cell.
        private static void AddCliff(string map, int column, int row)
        {
            var doodads = ReadDoodads(map);
            doodads.SpecialDoodads.Add(new SpecialDoodadData { TypeId = "LTe1".FromRawcode(), Variation = 0, Position = new System.Drawing.Point(column, row) });
            File.WriteAllBytes(Path.Combine(map, "war3map.doo"), Bytes(writer => writer.Write(doodads)));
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
