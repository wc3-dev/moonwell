using System.Text.RegularExpressions;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The map class's Cliffs: applied to the ground and the pathing, and the files written back as War3Net writes them.</summary>
    public sealed class MapCliffsTests : IDisposable
    {
        private const int LordaeronSummerGrassCliff = 1665950513;

        private readonly string folder = Directory.CreateTempSubdirectory("moonwell-cliffs-").FullName;

        private readonly TestFolders folders = new TestFolders();

        public void Dispose()
        {
            Directory.Delete(folder, true);
            folders.Dispose();
        }

        [Fact]
        public void a_raised_corner_makes_its_tiles_cliffs_and_blocks_their_cells_in_the_written_files()
        {
            var map = MakeMap(2, 2, open: true);
            var settings = Settings(new CliffSetting(0, 0, 128, 128, Level: 3));

            MapCliffs.Apply(map, settings, folder, TextWriter.Null);

            var ground = ReadGround(map);
            var raised = new[] { 4, 5, 7, 8 };
            for (var index = 0; index < 9; index++)
            {
                Assert.Equal(raised.Contains(index) ? 3 : 2, ground.TerrainTiles[index].CliffLevel);
            }

            var cells = ReadPathing(map).Cells;
            // Tiles (0, 0), (1, 0) and (0, 1) have corners on both levels; tile (1, 1) is all level 3. A tile's cells are 4 by 4 of an 8 by 8 grid.
            for (var row = 0; row < 8; row++)
            {
                for (var column = 0; column < 8; column++)
                {
                    var cliff = !(column >= 4 && row >= 4);
                    Assert.Equal(cliff ? PathingType.Walk | PathingType.Build : (PathingType)0, cells[(row * 8) + column]);
                }
            }
        }

        [Fact]
        public void a_ramp_corner_leaves_the_tiles_around_it_open()
        {
            var map = MakeMap(2, 2, open: true);
            var settings = Settings(new CliffSetting(0, 0, 128, 128, Level: 3), new CliffSetting(0, -128, 0, -128, Ramp: true));

            MapCliffs.Apply(map, settings, folder, TextWriter.Null);

            var ground = ReadGround(map);
            Assert.True(ground.TerrainTiles[1].IsRamp);
            Assert.Equal(1, ground.TerrainTiles.Count(tile => tile.IsRamp));
            var cells = ReadPathing(map).Cells;
            // Corner 1 is a corner of tiles (0, 0) and (1, 0), which stay open; tile (0, 1) is a cliff; tile (1, 1) is level.
            for (var row = 0; row < 8; row++)
            {
                for (var column = 0; column < 8; column++)
                {
                    var cliff = column < 4 && row >= 4;
                    Assert.Equal(cliff ? PathingType.Walk | PathingType.Build : (PathingType)0, cells[(row * 8) + column]);
                }
            }
        }

        [Fact]
        public void making_a_cliff_level_again_opens_its_cells_and_keeps_other_blocks()
        {
            var map = MakeMap(2, 2, open: true, raised: true);

            MapCliffs.Apply(map, Settings(new CliffSetting(-128, -128, -128, -128, Level: 2)), folder, TextWriter.Null);

            var cells = ReadPathing(map).Cells;
            for (var row = 0; row < 4; row++)
            {
                for (var column = 0; column < 4; column++)
                {
                    Assert.Equal((PathingType)0, cells[(row * 8) + column]);
                }
            }

            Assert.Equal(PathingType.Walk, cells[63]);
        }

        [Fact]
        public void a_cliff_tile_names_its_cliff_type_and_adds_it_to_the_list_as_custom()
        {
            var map = MakeMap(1, 1, open: true);
            var ground = map.Environment!;
            ground.CliffTypes.Add(CliffType.L_Dirt);

            MapCliffs.Apply(map, Settings(new CliffSetting(0, 0, 128, 128, Tile: LordaeronSummerGrassCliff)), folder, TextWriter.Null);

            Assert.Equal(new[] { CliffType.L_Dirt, CliffType.L_Grass }, ground.CliffTypes);
            Assert.True(ground.IsCustomTileset);
            Assert.Equal(new[] { 0, 0, 0, 1 }, ground.TerrainTiles.Select(tile => tile.CliffTexture));

            var read = ReadGround(map);
            Assert.Equal(new[] { CliffType.L_Dirt, CliffType.L_Grass }, read.CliffTypes);
            Assert.Equal(1, read.TerrainTiles[3].CliffTexture);
        }

        [Fact]
        public void a_change_the_ground_cannot_hold_fails_naming_it()
        {
            var map = MakeMap(1, 1, open: true);

            var level = Assert.Throws<BuildException>(() => MapCliffs.Apply(map, Settings(new CliffSetting(0, 0, 128, 128, Level: 16)), folder, TextWriter.Null));
            var tile = Assert.Throws<BuildException>(() => MapCliffs.Apply(map, Settings(new CliffSetting(0, 0, 128, 128, Tile: 1281651316)), folder, TextWriter.Null));

            Assert.Contains("Sample.SampleMap.Cliffs[0]: the cliff level is 16", level.Message);
            Assert.Contains("1281651316 is no cliff tile", tile.Message);
        }

        [Fact]
        public void a_pathing_file_of_another_size_fails()
        {
            var map = MakeMap(2, 2, open: true);
            WritePathing(4, 4, folder);

            var error = Assert.Throws<BuildException>(() => MapCliffs.Apply(map, Settings(new CliffSetting(0, 0, 128, 128, Level: 3)), folder, TextWriter.Null));

            Assert.Contains("war3map.wpm is 4 by 4 cells, but the ground of 2 by 2 tiles needs 8 by 8", error.Message);
        }

        [Fact]
        public void a_map_without_a_pathing_file_gets_the_ground_changed_and_a_note()
        {
            var map = MakeMap(1, 1, open: false);
            var log = new StringWriter();

            MapCliffs.Apply(map, Settings(new CliffSetting(0, 0, 128, 128, Level: 3)), folder, log);

            Assert.Null(map.PathingMap);
            Assert.Equal(3, map.Environment!.TerrainTiles[3].CliffLevel);
            Assert.Contains("war3map.wpm is missing", log.ToString());
        }

        [Fact]
        public void a_map_class_that_lists_no_change_leaves_the_map_alone()
        {
            var map = MakeMap(1, 1, open: true);

            MapCliffs.Apply(map, Settings(), folder, TextWriter.Null);

            Assert.Null(map.PathingMap);
            Assert.All(map.Environment!.TerrainTiles, tile => Assert.Equal(2, tile.CliffLevel));
        }

        [Fact]
        public void every_cliff_tile_of_the_package_names_a_cliff_type_and_no_other_does()
        {
            var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Moonwell.Terrain", "Generated", "Tile.g.cs"));
            var text = File.ReadAllText(path);
            var tiles = Regex.Matches(text, @"\(<c>(c\w{3})</c>\)\.</summary>\s+public const int \w+ = (\d+);");

            Assert.Equal(36, tiles.Count);
            foreach (Match tile in tiles)
            {
                var id = tile.Groups[1].Value;
                Assert.Equal(int.Parse(tile.Groups[2].Value), CliffTiles.IdOf(id));
                Assert.True(CliffTiles.TryTypeOf(CliffTiles.IdOf(id), out var type), id);
                // The cliff type's id shares the tileset's letter: cLc1 is C L gr.
                Assert.Equal(char.ToUpperInvariant(id[0]), (char)((int)type & 0xFF));
                Assert.Equal(id[1], (char)(((int)type >> 8) & 0xFF));
            }

            Assert.Equal(tiles.Select(tile => tile.Groups[1].Value).Order(), CliffTiles.Ids.Order());
            Assert.Equal(36, CliffTiles.Ids.Select(CliffTiles.TypeOf).Distinct().Count());
        }

        [Fact]
        public void the_starting_pathing_packs_three_cells_in_two_characters()
        {
            var pathing = new MapPathingMap(MapPathingMapFormatVersion.v0) { Width = 4, Height = 1 };
            // Walk, fly, build and water are bits set for "cannot" (water for "not water"): 0 allows all four, 0x4E none.
            pathing.Cells.Add(0);
            pathing.Cells.Add((PathingType)0x4E);
            pathing.Cells.Add(PathingType.Walk | PathingType.Water);
            pathing.Cells.Add(PathingType.Build);

            // The cells' four bits: 15, 0, 6 (fly and build), 11 (walk, fly and water). 15 | 0 << 4 | 6 << 8 = 1551 = 24 * 64 + 15: "Y", "P"; then 11 = "L", "A".
            Assert.Equal("PYLA", TerrainWriter.EncodePathing(pathing));
        }

        [Fact]
        public void the_data_file_carries_the_starting_pathing_only_when_asked()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var ground = new MapEnvironment(MapEnvironmentFormatVersion.v11) { Width = 0, Height = 0 };
            ground.TerrainTiles.Add(new TerrainTile { Height = 0, CliffLevel = 2 });
            var pathing = new MapPathingMap(MapPathingMapFormatVersion.v0) { Width = 3, Height = 1 };
            pathing.Cells.AddRange(new PathingType[] { 0, 0, 0 });

            var without = File.ReadAllText(TerrainWriter.Write(project, ground));
            var with = File.ReadAllText(TerrainWriter.Write(project, ground, pathing));

            Assert.DoesNotContain("StartingPathing", without);
            Assert.Contains("public const int PathingColumns = 3;", with);
            Assert.Contains("public const int PathingRows = 1;", with);
            Assert.Contains("public static string StartingPathing() => \"//\";", with);
        }

        [Fact]
        public void the_simulated_pathing_keeps_what_each_cell_cannot_do()
        {
            var pathing = new MapPathingMap(MapPathingMapFormatVersion.v0) { Width = 7, Height = 1 };
            // The file's bits are "cannot" ones, and its water bit is "not water"; its blight and unknown bits are not kept.
            pathing.Cells.AddRange(new[] { (PathingType)0, PathingType.Walk, PathingType.Fly, PathingType.Build, PathingType.Water, PathingType.Walk | PathingType.Build | PathingType.Water | PathingType.Blight, (PathingType)0x4E });

            var cells = SimulatedPathingCodec.Decode(TerrainWriter.EncodeSimulatedPathing(pathing), 7);

            Assert.Equal(new byte[] { 0, 1, 2, 4, 8, 13, 15 }, cells);
        }

        [Fact]
        public void the_simulated_pathing_text_is_small_and_reads_back_only_at_its_own_size()
        {
            var cells = new byte[1024 * 1024];
            Array.Fill(cells, (byte)8);
            for (var row = 0; row < 1024; row++)
            {
                for (var column = 0; column < 1024; column++)
                {
                    if (column < 28 || column >= 996 || row < 28 || row >= 996 || ((column / 40) + (row / 56)) % 13 == 0)
                    {
                        cells[(row * 1024) + column] = (byte)(15 - ((column / 40) % 3));
                    }
                }
            }

            var text = SimulatedPathingCodec.Encode(cells);

            Assert.True(text.Length < 30000, text.Length.ToString());
            Assert.Equal(cells, SimulatedPathingCodec.Decode(text, cells.Length));
            Assert.Null(SimulatedPathingCodec.Decode(text, cells.Length - 1));
            Assert.Null(SimulatedPathingCodec.Decode(text, cells.Length + 1));
        }

        [Fact]
        public void the_data_file_carries_the_pathing_for_a_simulation_alone_when_it_is_the_ground_size()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var ground = new MapEnvironment(MapEnvironmentFormatVersion.v11) { Width = 1, Height = 1 };
            for (var corner = 0; corner < 4; corner++)
            {
                ground.TerrainTiles.Add(new TerrainTile { Height = 0, CliffLevel = 2 });
            }

            var pathing = new MapPathingMap(MapPathingMapFormatVersion.v0) { Width = 4, Height = 4 };
            pathing.Cells.AddRange(Enumerable.Repeat(PathingType.Walk, 16));
            var wrong = new MapPathingMap(MapPathingMapFormatVersion.v0) { Width = 3, Height = 1 };
            wrong.Cells.AddRange(new PathingType[] { 0, 0, 0 });

            var with = File.ReadAllText(TerrainWriter.Write(project, ground, null, null, pathing));
            var without = File.ReadAllText(TerrainWriter.Write(project, ground));
            var mismatch = File.ReadAllText(TerrainWriter.Write(project, ground, null, null, wrong));

            Assert.Contains("#if !MOONWELL_LUA\n        public const int SimulatedPathingColumns = 4;\n        public const int SimulatedPathingRows = 4;\n        public static string SimulatedPathing() => \"", with);
            Assert.Matches(@"SimulatedPathing\(\) => ""[A-Za-z0-9+/=]+"";\n#endif", with);
            Assert.DoesNotContain("SimulatedPathing", without);
            Assert.DoesNotContain("SimulatedPathing", mismatch);
        }

        [Fact]
        public void the_pathing_for_a_simulation_is_the_cliffs_cells_else_the_file_and_none_when_it_is_missing_or_the_wrong_size()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var file = Path.Combine(project.MapFolder, MapPathingMap.FileName);
            File.Delete(file);
            var map = MakeMap(2, 2, open: false);
            var log = new StringWriter();

            Assert.Null(TerrainWriter.PathingForSimulation(project, map, log));

            WritePathing(8, 8, project.MapFolder);
            Assert.Equal(64, TerrainWriter.PathingForSimulation(project, map, log)!.Cells.Count);
            Assert.Equal(string.Empty, log.ToString());

            var changed = new MapPathingMap(MapPathingMapFormatVersion.v0) { Width = 8, Height = 8 };
            changed.Cells.AddRange(Enumerable.Repeat(PathingType.Fly, 64));
            map.PathingMap = changed;
            Assert.Same(changed, TerrainWriter.PathingForSimulation(project, map, log));

            map.PathingMap = null;
            WritePathing(12, 8, project.MapFolder);
            Assert.Null(TerrainWriter.PathingForSimulation(project, map, log));
            Assert.Contains("12 by 8 cells, which is not the size of the ground (8 by 8)", log.ToString());
        }

        // A map of tiles across and up, from (-128 x tiles across / 2) in both ways, with every corner on level 2; its pathing file in the folder.
        private War3Net.Build.Map MakeMap(int tilesAcross, int tilesUp, bool open, bool raised = false)
        {
            var ground = new MapEnvironment(MapEnvironmentFormatVersion.v11) { Width = (uint)tilesAcross, Height = (uint)tilesUp, Left = -128, Bottom = -128 };
            for (var index = 0; index < (tilesAcross + 1) * (tilesUp + 1); index++)
            {
                ground.TerrainTiles.Add(new TerrainTile { Height = 0, CliffLevel = raised && index == 0 ? 3 : 2 });
            }

            var pathing = Path.Combine(folder, MapPathingMap.FileName);
            if (File.Exists(pathing))
            {
                File.Delete(pathing);
            }

            if (open)
            {
                WritePathing(tilesAcross * 4, tilesUp * 4, folder, raised);
            }

            return new War3Net.Build.Map { Environment = ground };
        }

        private static void WritePathing(int columns, int rows, string folder, bool raised = false)
        {
            var pathing = new MapPathingMap(MapPathingMapFormatVersion.v0) { Width = (uint)columns, Height = (uint)rows };
            for (var cell = 0; cell < columns * rows; cell++)
            {
                // With a raised corner 0, tile (0, 0) is a cliff and its cells are blocked; the last cell is blocked for walking by something else.
                var inFirstTile = cell % columns < 4 && cell / columns < 4;
                pathing.Cells.Add(raised && inFirstTile ? PathingType.Walk | PathingType.Build : raised && cell == columns * rows - 1 ? PathingType.Walk : 0);
            }

            using var writer = new BinaryWriter(File.Create(Path.Combine(folder, MapPathingMap.FileName)));
            writer.Write(pathing);
        }

        private static MapSettings Settings(params CliffSetting[] cliffs)
        {
            return new MapSettings("Sample.SampleMap", "n", "a", "d", "Any", Cliffs: cliffs);
        }

        // The ground and the pathing as War3Net writes them to the map's files, read back.
        private static MapEnvironment ReadGround(War3Net.Build.Map map)
        {
            using var file = map.GetEnvironmentFile()!;
            using var reader = new BinaryReader(file.MpqStream);
            return reader.ReadMapEnvironment();
        }

        private static MapPathingMap ReadPathing(War3Net.Build.Map map)
        {
            using var file = map.GetPathingMapFile()!;
            using var reader = new BinaryReader(file.MpqStream);
            return reader.ReadMapPathingMap();
        }
    }
}
