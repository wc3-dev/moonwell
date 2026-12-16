using System.Globalization;
using System.Text;
using Moonwell.BuildTime;
using War3Net.Build.Environment;
using War3Net.Build.Info;
using War3Net.Build.Extensions;

namespace Moonwell.Build
{
    /// <summary>
    /// Writes the map's ground, read from <c>war3map.w3e</c>, as the C# file <c>Moonwell.Terrain</c> reads its grid from. Each corner
    /// is a 24-bit number written as four characters (see <c>HeightGrid</c> in the package, which reads them). A
    /// water-flagged corner takes the water's surface only where that is above its ground; elsewhere it takes the ground
    /// and its water bit is clear. (A water-flagged corner in the map's outer rings, which the game reads as ground,
    /// is still given by this rule: those rings are outside the playable area.) A ramp-flagged corner is raised 32 for each
    /// of the (up to four) tiles it is a corner of that has, among its other three corners, a ramp-flagged corner whose
    /// cliff level is exactly one higher: a higher ramp corner along x or y (in two of the tiles) gives 64, one only
    /// diagonal (in one tile) gives 32, an L of them (three tiles) gives 96. Corners outside the grid are not counted.
    /// The raised ground is what the water rule compares the surface with and what is written, while the corner's cliff
    /// level and flags are unchanged. The rule fits all 15,625 corners of Lost Temple's playable area (10-25).
    /// </summary>
    public static class TerrainWriter
    {
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

        // The height times 20 is stored with this added, in 17 bits.
        private const int ZeroHeight = 49152;

        private const int HeightLimit = 131072;

        private const string FileName = "TerrainData.g.cs";

        /// <summary>The grid's text: four characters a corner, row by row from the bottom left.</summary>
        /// <param name="environment">The map's ground.</param>
        /// <returns>The text.</returns>
        /// <exception cref="BuildException">A corner's height is outside what the grid can hold, or the map lists the wrong number of corners.</exception>
        public static string Encode(MapEnvironment environment)
        {
            var columns = Columns(environment);
            var rows = Rows(environment);
            if (environment.TerrainTiles.Count != columns * rows)
            {
                throw new BuildException($"war3map.w3e lists {environment.TerrainTiles.Count} corners, but a map of {environment.Width} by {environment.Height} tiles has {columns} by {rows}");
            }

            var text = new StringBuilder(columns * rows * 4);
            for (var index = 0; index < environment.TerrainTiles.Count; index++)
            {
                var tile = environment.TerrainTiles[index];

                // Water counts only where its surface is above the ground; below it, the game reads the ground.
                var z = GroundHeights.Corner(environment, index, out var water);
                var h = (int)MathF.Round(z * 20f) + ZeroHeight;
                if (h < 0 || h >= HeightLimit)
                {
                    throw new BuildException(
                        $"war3map.w3e: the ground at corner ({index % columns}, {index / columns}) is {z.ToString("0.##", CultureInfo.InvariantCulture)} high, outside the -2457.6 to 4096 the terrain grid holds");
                }

                var value = (h << 7) | (tile.CliffLevel << 3) | (tile.IsRamp ? 2 : 0) | (water ? 1 : 0);
                text.Append(Alphabet[(value >> 18) & 63]);
                text.Append(Alphabet[(value >> 12) & 63]);
                text.Append(Alphabet[(value >> 6) & 63]);
                text.Append(Alphabet[value & 63]);
            }

            return text.ToString();
        }

        /// <summary>
        /// The ground's height at a point beneath any water, which the grid does not keep (it keeps the water's surface where
        /// that is above the ground): the four corners of the point's tile, each its ground raised on a ramp as
        /// <see cref="Encode"/> raises it and kept to a twentieth as the grid keeps it, blended as the grid blends them. A
        /// point outside the grid reads its edge. A placed bridge's deck stands on it.
        /// </summary>
        /// <param name="environment">The map's ground.</param>
        /// <param name="x">The point's x.</param>
        /// <param name="y">The point's y.</param>
        /// <returns>The height.</returns>
        public static float GroundBeneath(MapEnvironment environment, float x, float y)
        {
            return GroundHeights.Blend(
                Columns(environment),
                Rows(environment),
                environment.Left,
                environment.Bottom,
                x,
                y,
                index => GroundHeights.Kept(GroundHeights.Ground(environment, index)));
        }

        /// <summary>
        /// Writes <c>TerrainData.g.cs</c> into the project's generated folder: <c>Moonwell.Generated.TerrainData</c> with the grid's
        /// size and origin as constants and its text from <c>Corners()</c>, a method so that CSharp.lua writes the text once.
        /// </summary>
        /// <param name="project">The map project.</param>
        /// <param name="environment">The map's ground.</param>
        /// <param name="pathing">The map's pathing, kept as the starting pathing (<see cref="EncodePathing"/>); null keeps none.</param>
        /// <param name="info">The map's info, whose margins give the playable area a simulation starts the package with; null or one too old to say writes none.</param>
        /// <param name="ground">The map's pathing as the build has it, which a simulation takes for its ground (<see cref="EncodeSimulatedPathing"/>); null, or one that is not the size of the ground, writes none.</param>
        /// <returns>The path of the written file.</returns>
        /// <exception cref="BuildException">See <see cref="Encode"/>.</exception>
        public static string Write(MapProject project, MapEnvironment environment, MapPathingMap? pathing = null, MapInfo? info = null, MapPathingMap? ground = null)
        {
            var corners = Encode(environment);
            Directory.CreateDirectory(project.GeneratedFolder);
            var path = Path.Combine(project.GeneratedFolder, FileName);
            var lines = new List<string>
            {
                "// Generated by Moonwell's build from war3map.w3e. Do not edit; every build writes it anew.",
                "namespace Moonwell.Generated",
                "{",
                "    public static class TerrainData",
                "    {",
                "        public const int Columns = " + Columns(environment).ToString(CultureInfo.InvariantCulture) + ";",
                "        public const int Rows = " + Rows(environment).ToString(CultureInfo.InvariantCulture) + ";",
                "        public const float Left = " + Literal(environment.Left) + ";",
                "        public const float Bottom = " + Literal(environment.Bottom) + ";",
                "        public static string Corners() => \"" + corners + "\";",
                "        public static string Tiles() => \"" + Tiles(environment) + "\";",
                "#if !MOONWELL_LUA",
                "        public static string CornerTiles() => \"" + CornerTiles(environment) + "\";",
                "#endif",
            };
            if (info?.CameraBoundsComplements is { } margins)
            {
                // The playable area of war3map.w3i: the ground less the margins, which is what the game's start reads from the camera's bounds and margins.
                lines.Add("#if !MOONWELL_LUA");
                lines.Add("        public const float PlayableLeft = " + Literal(environment.Left + (margins.Left * 128f)) + ";");
                lines.Add("        public const float PlayableBottom = " + Literal(environment.Bottom + (margins.Bottom * 128f)) + ";");
                lines.Add("        public const float PlayableRight = " + Literal(environment.Right - (margins.Right * 128f)) + ";");
                lines.Add("        public const float PlayableTop = " + Literal(environment.Top - (margins.Top * 128f)) + ";");
                lines.Add("#endif");
            }

            if (ground != null && FitsGround(ground, environment))
            {
                // What a simulation takes for its ground: the cells of war3map.wpm as the build has them, packed small, for a simulation alone.
                lines.Add("#if !MOONWELL_LUA");
                lines.Add("        public const int SimulatedPathingColumns = " + ground.Width.ToString(CultureInfo.InvariantCulture) + ";");
                lines.Add("        public const int SimulatedPathingRows = " + ground.Height.ToString(CultureInfo.InvariantCulture) + ";");
                lines.Add("        public static string SimulatedPathing() => \"" + EncodeSimulatedPathing(ground) + "\";");
                lines.Add("#endif");
            }

            if (pathing != null)
            {
                lines.Add("        public const int PathingColumns = " + pathing.Width.ToString(CultureInfo.InvariantCulture) + ";");
                lines.Add("        public const int PathingRows = " + pathing.Height.ToString(CultureInfo.InvariantCulture) + ";");
                lines.Add("        public static string StartingPathing() => \"" + EncodePathing(pathing) + "\";");
            }

            lines.Add("    }");
            lines.Add("}");
            lines.Add(string.Empty);
            var text = string.Join("\n", lines);
            GeneratedFile.Write(path, text);
            return path;
        }

        /// <summary>
        /// The map's starting pathing as <c>Moonwell.Terrain</c> reads it: a cell is four bits, walkable 1, flyable 2, buildable 4 and
        /// water 8 (the pathing file's bits are set for "cannot", and for "not water"), the cells go row by row from the bottom left as
        /// the file lists them, and every three cells are 12 bits written as two characters, the low six first, in the grid's
        /// alphabet; the last three are padded with cells that allow nothing.
        /// </summary>
        /// <param name="pathing">The map's pathing.</param>
        /// <returns>The text, 2 characters for every 3 cells.</returns>
        public static string EncodePathing(MapPathingMap pathing)
        {
            var cells = pathing.Cells;
            var text = new StringBuilder((cells.Count + 2) / 3 * 2);
            for (var first = 0; first < cells.Count; first += 3)
            {
                var value = 0;
                for (var at = 0; at < 3 && first + at < cells.Count; at++)
                {
                    value |= CellBits(cells[first + at]) << (at * 4);
                }

                text.Append(Alphabet[value & 63]);
                text.Append(Alphabet[value >> 6]);
            }

            return text.ToString();
        }

        /// <summary>
        /// The map's pathing as the build has it: the cells <c>Cliffs</c> changed when it changed any, else the map folder's
        /// <c>war3map.wpm</c>.
        /// </summary>
        /// <param name="project">The map project.</param>
        /// <param name="map">The opened map.</param>
        /// <returns>The pathing.</returns>
        /// <exception cref="BuildException">The map has no pathing file, or its size is not the ground's.</exception>
        public static MapPathingMap ReadPathing(MapProject project, War3Net.Build.Map map)
        {
            var pathing = map.PathingMap;
            if (pathing == null)
            {
                var path = Path.Combine(project.MapFolder, MapPathingMap.FileName);
                if (!File.Exists(path))
                {
                    throw new BuildException($@"the map class sets KeepPathing, but {project.MapName}\war3map.wpm is missing");
                }

                using var reader = new BinaryReader(File.OpenRead(path));
                pathing = reader.ReadMapPathingMap();
            }

            if (pathing.Cells.Count != pathing.Width * pathing.Height)
            {
                throw new BuildException($@"{project.MapName}\war3map.wpm lists {pathing.Cells.Count} cells, but says it is {pathing.Width} by {pathing.Height}");
            }

            return pathing;
        }

        /// <summary>
        /// The map's pathing as a simulation reads it for its ground: for each cell of 32 by 32, in the file's order from the bottom
        /// left, a byte of what the cell cannot do, as <c>GroundKinds</c> counts them: 1 not walkable, 2 not flyable, 4 not buildable and 8
        /// not water (the file's bits are set for "cannot", and its water bit for "not water", so the bits carry over as they are). The
        /// file's blight bit and its unknown bit are not kept, as a simulation does not read them. The bytes are deflated and written
        /// in base 64 (<c>SimulatedPathingCodec</c>), which is a few thousand characters for a map of a million cells.
        /// </summary>
        /// <param name="pathing">The map's pathing.</param>
        /// <returns>The text.</returns>
        public static string EncodeSimulatedPathing(MapPathingMap pathing)
        {
            var cells = new byte[pathing.Cells.Count];
            for (var index = 0; index < cells.Length; index++)
            {
                var cell = pathing.Cells[index];
                cells[index] = (byte)(((cell & PathingType.Walk) != 0 ? 1 : 0)
                    | ((cell & PathingType.Fly) != 0 ? 2 : 0)
                    | ((cell & PathingType.Build) != 0 ? 4 : 0)
                    | ((cell & PathingType.Water) != 0 ? 8 : 0));
            }

            return SimulatedPathingCodec.Encode(cells);
        }

        /// <summary>
        /// The map's pathing as the build has it for a simulation: the cells <c>Cliffs</c> changed when it changed any, else the map
        /// folder's <c>war3map.wpm</c>; null when the map has none or its file is not the size of its ground (which the log says).
        /// </summary>
        /// <param name="project">The map project.</param>
        /// <param name="map">The opened map.</param>
        /// <param name="log">Where a file that is not the size of the ground is told.</param>
        /// <returns>The pathing, or null.</returns>
        public static MapPathingMap? PathingForSimulation(MapProject project, War3Net.Build.Map map, TextWriter log)
        {
            var pathing = map.PathingMap;
            if (pathing == null)
            {
                var path = Path.Combine(project.MapFolder, MapPathingMap.FileName);
                if (!File.Exists(path))
                {
                    return null;
                }

                using var reader = new BinaryReader(File.OpenRead(path));
                pathing = reader.ReadMapPathingMap();
            }

            if (map.Environment == null || FitsGround(pathing, map.Environment))
            {
                return pathing;
            }

            log.WriteLine($@"note: {project.MapName}\war3map.wpm is {pathing.Width} by {pathing.Height} cells, which is not the size of the ground ({(int)map.Environment.Width * 4} by {(int)map.Environment.Height * 4}): a simulation keeps open ground");
            return null;
        }

        // Whether a pathing file has the four cells across and up for each tile of the ground, as the game's does.
        private static bool FitsGround(MapPathingMap pathing, MapEnvironment environment)
        {
            return pathing.Width == (int)environment.Width * 4 && pathing.Height == (int)environment.Height * 4 && pathing.Cells.Count == pathing.Width * pathing.Height;
        }

        // A cell's four bits.
        private static int CellBits(PathingType cell)
        {
            return ((cell & PathingType.Walk) == 0 ? 1 : 0)
                | ((cell & PathingType.Fly) == 0 ? 2 : 0)
                | ((cell & PathingType.Build) == 0 ? 4 : 0)
                | ((cell & PathingType.Water) == 0 ? 8 : 0);
        }

        /// <summary>The tile painted on each corner, as its index in the list <see cref="Tiles"/> gives, one character of the grid's alphabet each, row by row from the bottom left, for a simulation to start its tiles from. A map plays without it in the game.</summary>
        /// <param name="environment">The map's ground.</param>
        /// <returns>The text, a character a corner.</returns>
        public static string CornerTiles(MapEnvironment environment)
        {
            var text = new StringBuilder(environment.TerrainTiles.Count);
            foreach (var tile in environment.TerrainTiles)
            {
                text.Append(Alphabet[tile.Texture & 63]);
            }

            return text.ToString();
        }

        /// <summary>The map's list of ground tiles, their four-letter ids one after another, as the w3e lists them.</summary>
        /// <param name="environment">The map's ground.</param>
        /// <returns>The ids, four characters each.</returns>
        public static string Tiles(MapEnvironment environment)
        {
            var text = new System.Text.StringBuilder();
            foreach (var type in environment.TerrainTypes)
            {
                // The w3e keeps an id as its four bytes in order, read as a little-endian number.
                text.Append(System.Text.Encoding.ASCII.GetString(BitConverter.GetBytes((int)type)));
            }

            return text.ToString();
        }

        /// <summary>Removes the file an earlier build wrote, which a map that no longer references the package would not compile.</summary>
        /// <param name="project">The map project.</param>
        public static void Delete(MapProject project)
        {
            var path = Path.Combine(project.GeneratedFolder, FileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        // War3Net's Width and Height count tiles; the grid counts the corners between and around them, one more each way.
        private static int Columns(MapEnvironment environment) => GroundHeights.Columns(environment);

        private static int Rows(MapEnvironment environment) => GroundHeights.Rows(environment);

        private static string Literal(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture) + "f";
        }
    }
}
