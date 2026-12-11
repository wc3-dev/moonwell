using War3Net.Build.Environment;
using War3Net.Build.Extensions;

namespace Moonwell.Build
{
    /// <summary>
    /// Applies the map class's <c>Cliffs</c> to the map's ground (<c>war3map.w3e</c>) and to its pathing (<c>war3map.wpm</c>), which
    /// <see cref="Stage"/> then writes. A cliff tile, one whose corners are on more than one cliff level with no ramp corner as
    /// <c>Terrain.IsCliff</c> reads it, has its 4 by 4 cells blocked for walking and building; a tile a change made level or a ramp has
    /// them opened again. Flying stays as it was. What the game's own cliff pathing blocks is wider and finer than this (the editor
    /// writes it from each cliff model's path texture), so it is an approximation, not checked in the game.
    /// </summary>
    public static class MapCliffs
    {
        // The pathing file's "cannot" bits for walking and building.
        private const PathingType Blocked = PathingType.Walk | PathingType.Build;

        // The cells across one tile, and the width of a tile.
        private const int CellsPerTile = 4;

        private const float TileSize = 128f;

        // How many cliff types the corner's 4 bits can name.
        private const int CliffTypeLimit = 16;

        /// <summary>
        /// Applies the settings' changes in order to the opened map's ground, and brings its pathing in step: the map's pathing file
        /// is read from its folder into <c>map.PathingMap</c>, which <see cref="Stage"/> writes. Does nothing when the map class lists
        /// no change.
        /// </summary>
        /// <param name="map">The opened map, with its ground.</param>
        /// <param name="settings">The map class's settings.</param>
        /// <param name="mapFolder">The map's folder, which holds war3map.wpm.</param>
        /// <param name="log">The build log; a map with no pathing file is noted in it.</param>
        /// <param name="mapName">The map folder's name, for the messages.</param>
        /// <exception cref="BuildException">A change names a level outside 0 to 15, a tile that is no cliff tile, or more cliff types than the ground holds, or the map has no ground file, or its pathing file is not the size of its ground.</exception>
        public static void Apply(War3Net.Build.Map map, MapSettings settings, string mapFolder, TextWriter log, string mapName = "map")
        {
            var changes = settings.Cliffs;
            if (changes == null || changes.Count == 0)
            {
                return;
            }

            var ground = map.Environment ?? throw new BuildException($@"{settings.TypeName}.Cliffs: the map has no {mapName}\war3map.w3e to change");
            var columns = (int)ground.Width + 1;
            var rows = (int)ground.Height + 1;
            if (ground.TerrainTiles.Count != columns * rows)
            {
                throw new BuildException($@"{mapName}\war3map.w3e lists {ground.TerrainTiles.Count} corners, but a map of {ground.Width} by {ground.Height} tiles has {columns} by {rows}");
            }

            var before = CliffTilesOf(ground, columns, rows);
            for (var index = 0; index < changes.Count; index++)
            {
                Change(ground, columns, rows, changes[index], index, settings.TypeName, mapName);
            }

            var after = CliffTilesOf(ground, columns, rows);
            WritePathing(map, ground, before, after, mapFolder, log, mapName, settings.TypeName);
        }

        /// <summary>Whether the tile whose lower left corner is at (column, row) is a cliff: no ramp corner, and corners on more than one level.</summary>
        /// <param name="ground">The map's ground.</param>
        /// <param name="column">The tile's column of corners from the left.</param>
        /// <param name="row">The tile's row of corners from the bottom.</param>
        /// <returns>Whether it is a cliff tile.</returns>
        public static bool IsCliffTile(MapEnvironment ground, int column, int row)
        {
            var columns = (int)ground.Width + 1;
            var corners = new[]
            {
                ground.TerrainTiles[(row * columns) + column],
                ground.TerrainTiles[(row * columns) + column + 1],
                ground.TerrainTiles[((row + 1) * columns) + column],
                ground.TerrainTiles[((row + 1) * columns) + column + 1],
            };
            if (corners.Any(corner => corner.IsRamp))
            {
                return false;
            }

            return corners.Any(corner => corner.CliffLevel != corners[0].CliffLevel);
        }

        private static void Change(MapEnvironment ground, int columns, int rows, CliffSetting change, int number, string typeName, string mapName)
        {
            var where = $"{typeName}.Cliffs[{number}]";
            if (change.Level < -1 || change.Level > 15)
            {
                throw new BuildException($"{where}: the cliff level is {change.Level}; use 0 to 15");
            }

            var texture = -1;
            if (change.Tile != 0)
            {
                if (!CliffTiles.TryTypeOf(change.Tile, out var type))
                {
                    throw new BuildException($"{where}: {change.Tile} is no cliff tile; use a Tile constant that ends in Cliff, such as Tile.LordaeronSummerGrassCliff");
                }

                texture = ground.CliffTypes.IndexOf(type);
                if (texture < 0)
                {
                    if (ground.CliffTypes.Count >= CliffTypeLimit)
                    {
                        throw new BuildException($@"{where}: the map's cliff list already holds {CliffTypeLimit} types, the most a corner can name; remove a type the map does not use in World Editor ({mapName}\war3map.w3e)");
                    }

                    ground.CliffTypes.Add(type);
                    texture = ground.CliffTypes.Count - 1;

                    // As for a ground tile of another tileset, Reforged graphics draw a listed cliff of another tileset as the map's own only when the list is marked custom.
                    ground.IsCustomTileset = true;
                }
            }

            for (var row = 0; row < rows; row++)
            {
                var y = ground.Bottom + (row * TileSize);
                if (y < change.Bottom || y > change.Top)
                {
                    continue;
                }

                for (var column = 0; column < columns; column++)
                {
                    var x = ground.Left + (column * TileSize);
                    if (x < change.Left || x > change.Right)
                    {
                        continue;
                    }

                    var corner = ground.TerrainTiles[(row * columns) + column];
                    if (change.Level >= 0)
                    {
                        corner.CliffLevel = change.Level;
                    }

                    if (texture >= 0)
                    {
                        corner.CliffTexture = texture;
                    }

                    if (change.Ramp is { } ramp)
                    {
                        corner.IsRamp = ramp;
                    }
                }
            }
        }

        // Which tiles are cliffs now, by the tile's lower left corner, row by row.
        private static bool[] CliffTilesOf(MapEnvironment ground, int columns, int rows)
        {
            var tiles = new bool[(columns - 1) * (rows - 1)];
            for (var row = 0; row < rows - 1; row++)
            {
                for (var column = 0; column < columns - 1; column++)
                {
                    tiles[(row * (columns - 1)) + column] = IsCliffTile(ground, column, row);
                }
            }

            return tiles;
        }

        private static void WritePathing(War3Net.Build.Map map, MapEnvironment ground, bool[] before, bool[] after, string mapFolder, TextWriter log, string mapName, string typeName)
        {
            var path = Path.Combine(mapFolder, MapPathingMap.FileName);
            if (!File.Exists(path))
            {
                log.WriteLine($@"note: {typeName}.Cliffs changes the ground, but {mapName}\war3map.wpm is missing, so no cliff's pathing is written; the game takes the map's pathing from it");
                return;
            }

            MapPathingMap pathing;
            using (var stream = File.OpenRead(path))
            using (var reader = new BinaryReader(stream))
            {
                pathing = reader.ReadMapPathingMap();
            }

            var tilesAcross = (int)ground.Width;
            var tilesUp = (int)ground.Height;
            var cellsAcross = tilesAcross * CellsPerTile;
            if (pathing.Width != cellsAcross || pathing.Height != tilesUp * CellsPerTile || pathing.Cells.Count != cellsAcross * tilesUp * CellsPerTile)
            {
                throw new BuildException($@"{mapName}\war3map.wpm is {pathing.Width} by {pathing.Height} cells, but the ground of {tilesAcross} by {tilesUp} tiles needs {cellsAcross} by {tilesUp * CellsPerTile}");
            }

            var changed = false;
            for (var row = 0; row < tilesUp; row++)
            {
                for (var column = 0; column < tilesAcross; column++)
                {
                    var at = (row * tilesAcross) + column;
                    if (before[at] == after[at])
                    {
                        continue;
                    }

                    changed = true;
                    for (var dy = 0; dy < CellsPerTile; dy++)
                    {
                        for (var dx = 0; dx < CellsPerTile; dx++)
                        {
                            var cell = (((row * CellsPerTile) + dy) * cellsAcross) + (column * CellsPerTile) + dx;
                            pathing.Cells[cell] = after[at] ? pathing.Cells[cell] | Blocked : pathing.Cells[cell] & ~Blocked;
                        }
                    }
                }
            }

            if (changed)
            {
                map.PathingMap = pathing;
            }
        }
    }
}
