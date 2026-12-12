using System.Buffers.Binary;
using System.Globalization;
using System.Numerics;
using System.Text;
using Moonwell.MapFiles;
using StbImageSharp;
using War3Net.Build.Common;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using War3Net.Build.Widget;

namespace Moonwell.Build
{
    /// <summary>
    /// <c>moonwell resize</c> (J532), and the size of <c>moonwell new --size</c>: the map's ground made another size, in all the files
    /// that hold its size at once, so they stay consistent: the ground (<c>war3map.w3e</c>), the pathing (<c>war3map.wpm</c>), the shadows
    /// (<c>war3map.shd</c>), the minimap's picture (<c>war3mapMap.blp</c> or <c>.tga</c>) and its icons (<c>war3map.mmp</c>), and the
    /// playable area and camera bounds in <c>war3map.w3i</c>. The ground that stays is the lower left of the old one, its corners, pathing
    /// cells and shadows byte for byte, and it stays where it is in the world; the new ground is flat, as World Editor makes a new map's
    /// (<c>MapFactory.Environment</c> in War3Net): height 0, no water, the map's first ground tile, cliff level 2, and no cliff texture.
    /// The map keeps its margins between the ground's edge and the playable area (World Editor's are 6 tiles left and right, 4 below and 8
    /// above), so the playable area is the new size less them, and the border's corners and cells are marked as World Editor marks them.
    /// </summary>
    public static class MapResize
    {
        /// <summary>The smallest side of a map, in tiles; the same as the most World Editor's size dialog lowers it to (and War3Net's <c>MapFactory.Info</c> allows).</summary>
        public const int Smallest = 32;

        /// <summary>The largest side of a map, in tiles.</summary>
        public const int Largest = 480;

        /// <summary>A side is a multiple of this, in tiles.</summary>
        public const int Step = 32;

        // A ground tile's width and height, and how many pathing cells and shadow cells go across it.
        private const int Tile = 128;

        private const int CellsPerTile = 4;

        // The pathing a World Editor map has in its border (not walkable, flyable or buildable, and no water, with the file's unknown bit) and in the playable
        // area where nothing is placed (only "not water"), as the template's file has them.
        private const byte BorderCell = 0xCE;

        private const byte OpenCell = 0x40;

        // Open ground with the format's blight flag (PathingType.Blight, 0x20): walkable, and what the living cannot build on. From the format, not from a file seen.
        private const byte BlightedCell = OpenCell | 0x20;

        // The ground's tile at a corner holds the border mark in the water's two bytes.
        private const int EdgeBit = 0x40;

        // War3Net's MapFactory gives a new ground this cliff level and no cliff texture.
        private const int NewCliffLevel = 2;

        private const int NoCliffTexture = 15;

        // How much of the difference in size lies before the old ground, by the anchor: 0, a half or all of it, across and up.
        private static readonly Dictionary<string, (int X, int Y)> AnchorShares = new Dictionary<string, (int, int)>(StringComparer.Ordinal)
        {
            ["bottom-left"] = (0, 0),
            ["bottom"] = (1, 0),
            ["bottom-right"] = (2, 0),
            ["left"] = (0, 1),
            ["center"] = (1, 1),
            ["right"] = (2, 1),
            ["top-left"] = (0, 2),
            ["top"] = (1, 2),
            ["top-right"] = (2, 2),
        };

        private const string Pathing = "war3map.wpm";

        private const string Shadows = "war3map.shd";

        private static readonly string[] Minimaps = { "war3mapMap.blp", "war3mapMap.tga" };

        /// <summary>Makes a project's ground another size.</summary>
        /// <param name="projectFolder">The project's folder, or its <c>.csproj</c> file.</param>
        /// <param name="width">The new width in tiles: a multiple of 32, 32 to 480.</param>
        /// <param name="height">The new height in tiles.</param>
        /// <param name="dropOutside">Whether to remove the placed things the new ground leaves outside, not refuse.</param>
        /// <param name="log">Where what is done and dropped is told.</param>
        /// <returns>The names of the files in the map folder that change; none when the ground is this size already.</returns>
        /// <exception cref="BuildException">The size is not allowed, the map's files cannot be resized, or placed things would be outside and <paramref name="dropOutside"/> is not set; nothing is changed.</exception>
        public static IReadOnlyList<string> Run(string projectFolder, int width, int height, bool dropOutside, TextWriter log)
        {
            return Run(MapProject.Find(projectFolder), width, height, dropOutside, false, null, 0, 0, false, log);
        }

        /// <summary>Makes a project's ground another size, with the old ground placed in the new one.</summary>
        /// <param name="projectFolder">The project's folder, or its <c>.csproj</c> file.</param>
        /// <param name="width">The new width in tiles: a multiple of 32, 32 to 480.</param>
        /// <param name="height">The new height in tiles.</param>
        /// <param name="dropOutside">Whether to remove the placed things the new ground leaves outside, not refuse.</param>
        /// <param name="anchor">Where the old ground sits in the new one: one of <see cref="Anchors"/>; null is <c>bottom-left</c>, where it stays today.</param>
        /// <param name="offsetX">Tiles to the right, from the anchor; negative to the left.</param>
        /// <param name="offsetY">Tiles up, from the anchor; negative down.</param>
        /// <param name="log">Where what is done and dropped is told.</param>
        /// <returns>The names of the files in the map folder that change.</returns>
        /// <exception cref="BuildException">As for the other overload, and the place would leave the old ground outside the new one, or is not a multiple of 32 tiles.</exception>
        public static IReadOnlyList<string> Run(string projectFolder, int width, int height, bool dropOutside, string? anchor, int offsetX, int offsetY, TextWriter log)
        {
            return Run(MapProject.Find(projectFolder), width, height, dropOutside, false, anchor, offsetX, offsetY, false, log);
        }

        /// <summary>Makes a project's ground another size, with the old ground placed in the new one, and its old border kept or opened.</summary>
        /// <param name="projectFolder">The project's folder, or its <c>.csproj</c> file.</param>
        /// <param name="width">The new width in tiles: a multiple of 32, 32 to 480.</param>
        /// <param name="height">The new height in tiles.</param>
        /// <param name="dropOutside">Whether to remove the placed things the new ground leaves outside, not refuse.</param>
        /// <param name="anchor">Where the old ground sits in the new one: one of <see cref="Anchors"/>; null is <c>bottom-left</c>.</param>
        /// <param name="offsetX">Tiles to the right, from the anchor; negative to the left.</param>
        /// <param name="offsetY">Tiles up, from the anchor; negative down.</param>
        /// <param name="keepBorder">Whether the old ground's border stays as it was (its boundary marks and blocked cells) where it lies inside the new playable area; otherwise it is opened where the ground there is plain land.</param>
        /// <param name="log">Where what is done and dropped is told.</param>
        /// <returns>The names of the files in the map folder that change.</returns>
        /// <exception cref="BuildException">As for the other overloads.</exception>
        public static IReadOnlyList<string> Run(string projectFolder, int width, int height, bool dropOutside, string? anchor, int offsetX, int offsetY, bool keepBorder, TextWriter log)
        {
            return Run(MapProject.Find(projectFolder), width, height, dropOutside, false, anchor, offsetX, offsetY, keepBorder, log);
        }

        /// <summary>The names <c>--anchor</c> takes, for where the old ground sits in the new one.</summary>
        public static IReadOnlyList<string> Anchors { get; } = Array.AsReadOnly(AnchorShares.Keys.ToArray());

        /// <summary>Makes a project's ground another size.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="width">The new width in tiles.</param>
        /// <param name="height">The new height in tiles.</param>
        /// <param name="dropOutside">Whether to remove the placed things the new ground leaves outside, not refuse.</param>
        /// <param name="center">Whether the ground is placed with its middle at 0, 0 as World Editor places a new map's (what <c>moonwell new --size</c> wants), not where it was.</param>
        /// <param name="log">Where what is done is told.</param>
        /// <returns>The names of the files in the map folder that change.</returns>
        /// <exception cref="BuildException">See <see cref="Run(string, int, int, bool, TextWriter)"/>.</exception>
        internal static IReadOnlyList<string> Run(MapProject project, int width, int height, bool dropOutside, bool center, TextWriter log)
        {
            return Run(project, width, height, dropOutside, center, null, 0, 0, false, log);
        }

        private static IReadOnlyList<string> Run(MapProject project, int width, int height, bool dropOutside, bool center, string? anchor, int offsetX, int offsetY, bool keepBorder, TextWriter log)
        {
            CheckSize(width, "width");
            CheckSize(height, "height");
            var folder = project.MapFolder;
            var mapName = project.MapName;
            var groundPath = Path.Combine(folder, MapEnvironment.FileName);
            if (!File.Exists(groundPath))
            {
                throw new BuildException($@"{mapName}\{MapEnvironment.FileName} is missing, so the map has no ground to resize");
            }

            var ground = Ground.Read(File.ReadAllBytes(groundPath), mapName);
            var info = TerrainImport.ReadInfo(project);
            var margins = info.CameraBoundsComplements
                ?? throw new BuildException($@"{mapName}\{MapInfo.FileName} is too old to say what of the ground is playable (format {(int)info.FormatVersion}); save the map in World Editor first");
            var (shiftX, shiftY) = Place(anchor, offsetX, offsetY, ground, width, height);

            // The old ground stays where it is in the world, so the new ground's corner is as far before it as the old ground sits in the new.
            var left = center ? -width * Tile / 2f : ground.Left - (shiftX * Tile);
            var bottom = center ? -height * Tile / 2f : ground.Bottom - (shiftY * Tile);
            if (ground.Width == width && ground.Height == height && left == ground.Left && bottom == ground.Bottom)
            {
                log.WriteLine($@"note: {mapName}\ has {width}x{height} tiles of ground already");
                return Array.Empty<string>();
            }

            var playableWidth = width - margins.Left - margins.Right;
            var playableHeight = height - margins.Bottom - margins.Top;
            if (!MapScenery.HoldsCamera(playableWidth, playableHeight))
            {
                throw new BuildException($@"{mapName}\{MapInfo.FileName} keeps {margins.Left} tiles at the left and {margins.Right} at the right, {margins.Bottom} below and {margins.Top} above outside the playable area, so a ground of {width}x{height} tiles leaves it {playableWidth}x{playableHeight}, too small for the camera (it keeps 4 tiles inside the left and right edges and 2 inside the top and bottom)");
            }

            // Everything is made before any file is written, so a resize that cannot be done changes nothing.
            var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            var shift = new Vector2(shiftX * Tile, shiftY * Tile);
            var removed = Placed(project, new Area(left, bottom, left + (width * Tile), bottom + (height * Tile)), shiftX, shiftY, dropOutside, files, log);

            var before = PlayableOf(ground.Left, ground.Bottom, ground.Width, ground.Height, margins);
            var after = PlayableOf(left, bottom, width, height, margins);
            files[MapEnvironment.FileName] = ground.Resized(width, height, left, bottom, margins, shiftX, shiftY, keepBorder, out var cleared);
            var border = new BorderReport();
            var pathing = Path.Combine(folder, Pathing);
            if (File.Exists(pathing))
            {
                files[Pathing] = ResizePathing(File.ReadAllBytes(pathing), ground, ground.Terrain(mapName), width, height, margins, shiftX, shiftY, keepBorder, border, mapName);
            }
            else
            {
                log.WriteLine($@"note: {mapName}\{Pathing} is missing, so none is made; the game takes the map's pathing from it");
            }

            var shadows = Path.Combine(folder, Shadows);
            if (File.Exists(shadows))
            {
                files[Shadows] = ResizeShadows(File.ReadAllBytes(shadows), ground, width, height, shiftX, shiftY, mapName);
            }

            var pictures = Minimaps.Where(picture => File.Exists(Path.Combine(folder, picture))).ToList();
            foreach (var picture in pictures)
            {
                files[picture] = ResizeMinimap(picture, File.ReadAllBytes(Path.Combine(folder, picture)), before, after, shift, mapName);
            }

            if (pictures.Count == 0)
            {
                log.WriteLine($@"note: {mapName}\ has no minimap picture (war3mapMap.blp or .tga), so none is made; the game starts no map without one");
            }

            var icons = ResizeIcons(Path.Combine(folder, MapPreviewIcons.FileName), before, after, mapName, log);
            if (icons != null)
            {
                files[MapPreviewIcons.FileName] = icons;
            }

            MapScenery.SetPlayableArea(info, left, bottom, width, height, margins);

            files[MapInfo.FileName] = Bytes(writer => writer.Write(info));

            var changes = files.Where(file => Differs(Path.Combine(folder, file.Key), file.Value)).ToList();
            foreach (var (name, bytes) in changes)
            {
                try
                {
                    File.WriteAllBytes(Path.Combine(folder, name), bytes);
                }
                catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
                {
                    throw new BuildException($@"cannot write {mapName}\{name} (is World Editor using the map?): {failure.Message}; some of the files may be resized already, so run the command again");
                }
            }

            log.WriteLine($@"note: {mapName}\ has {width}x{height} tiles of ground, from {ground.Width}x{ground.Height}, and a playable area of {playableWidth}x{playableHeight} tiles, as its margins (left {margins.Left}, right {margins.Right}, bottom {margins.Bottom}, top {margins.Top}) leave it");
            if (shiftX != 0 || shiftY != 0)
            {
                log.WriteLine($@"note: the new ground's lower left corner is at {Number(left)}, {Number(bottom)}, with the old ground {shiftX} tiles across and {shiftY} up from it; the old ground and what is placed on it are where they were");
            }

            log.WriteLine(center
                ? "note: the ground's middle is at 0, 0, as World Editor places a new map's"
                : shiftX != 0 || shiftY != 0
                    ? "note: new ground is flat (height 0, no water, the map's first tile)"
                    : $"note: the old ground stays where it is in the world, its lower left corner at {Number(ground.Left)}, {Number(ground.Bottom)}; new ground is flat (height 0, no water, the map's first tile)");
            border.Tell(log, cleared, keepBorder, File.Exists(pathing));
            if (removed.Count > 0)
            {
                log.WriteLine($@"note: removed from {mapName}\ as outside the new ground: {string.Join("; ", removed)}");
            }

            return changes.Select(change => change.Key).ToList();
        }

        /// <summary>The name of an anchor, or null for a word that is none.</summary>
        /// <param name="name">What the user wrote.</param>
        /// <returns>The name <see cref="Run(string, int, int, bool, string?, int, int, TextWriter)"/> takes.</returns>
        internal static string? AnchorNamed(string name) => AnchorShares.ContainsKey(name) ? name : null;

        // Where the old ground's lower left corner is in the new ground, in tiles from the new one's: the anchor's share of the difference in
        // size, and the offset. Refused when it is not a multiple of the step, or leaves the old ground outside the new one (or, for a side
        // that grows smaller, the new ground outside the old).
        private static (int X, int Y) Place(string? anchor, int offsetX, int offsetY, Ground ground, int width, int height)
        {
            var (shareX, shareY) = AnchorShares[anchor ?? "bottom-left"];
            var differenceX = width - ground.Width;
            var differenceY = height - ground.Height;
            var baseX = differenceX * shareX / 2;
            var baseY = differenceY * shareY / 2;
            var (x, y) = (baseX + offsetX, baseY + offsetY);
            var (lowX, highX) = (Math.Min(0, differenceX), Math.Max(0, differenceX));
            var (lowY, highY) = (Math.Min(0, differenceY), Math.Max(0, differenceY));
            if (x % Step != 0 || y % Step != 0 || x < lowX || x > highX || y < lowY || y > highY)
            {
                var from = anchor == null || anchor == "bottom-left" ? "the lower left corner" : $"the anchor {anchor}";
                throw new BuildException($"an offset of {offsetX}, {offsetY} tiles from {from} puts the old ground {x} tiles across and {y} up in the new one, but that must be {lowX} to {highX} across and {lowY} to {highY} up, in multiples of {Step} tiles, to keep the old ground inside the new one (a side that gets smaller keeps the new ground inside the old); from {from} --offset may be {lowX - baseX} to {highX - baseX} across and {lowY - baseY} to {highY - baseY} up");
            }

            return (x, y);
        }

        /// <summary>Refuses a side that World Editor does not allow.</summary>
        /// <param name="tiles">The side in tiles.</param>
        /// <param name="side">Its name, <c>width</c> or <c>height</c>.</param>
        /// <exception cref="BuildException">It is not a multiple of 32, 32 to 480.</exception>
        internal static void CheckSize(int tiles, string side)
        {
            if (tiles < Smallest || tiles > Largest || tiles % Step != 0)
            {
                throw new BuildException($"a map's {side} is a multiple of {Step} tiles, {Smallest} to {Largest}, as World Editor sets it; {tiles} is not");
            }
        }

        // The playable area of a ground of this size, in the world, by the margins.
        private static Playable PlayableOf(float left, float bottom, int width, int height, RectangleMargins margins)
        {
            return new Playable(left + (margins.Left * Tile), bottom + (margins.Bottom * Tile), (width - margins.Left - margins.Right) * Tile, (height - margins.Bottom - margins.Top) * Tile);
        }

        // The corner (column, row) is marked as the border: not the last, and in the margins.
        private static bool IsEdge(int column, int row, int width, int height, RectangleMargins margins)
        {
            return column < width && row < height
                && (column < margins.Left || column >= width - margins.Right || row < margins.Bottom || row >= height - margins.Top);
        }

        // The pathing: the cells that stay, the margins' marks made again, and open ground (or border) in the new cells. The old ground's border
        // where it lies inside the new playable area is opened on plain land, by the terrain, and stays blocked on the rest; --keep-border leaves it.
        private static byte[] ResizePathing(byte[] old, Ground ground, MapEnvironment terrain, int width, int height, RectangleMargins margins, int shiftX, int shiftY, bool keepBorder, BorderReport report, string mapName)
        {
            var cellsAcross = ground.Width * CellsPerTile;
            var cellsUp = ground.Height * CellsPerTile;
            if (old.Length < 16 || BinaryPrimitives.ReadInt32LittleEndian(old.AsSpan(8)) != cellsAcross || BinaryPrimitives.ReadInt32LittleEndian(old.AsSpan(12)) != cellsUp || old.Length != 16 + (cellsAcross * cellsUp))
            {
                throw new BuildException($@"{mapName}\{Pathing} is not {cellsAcross} by {cellsUp} cells, as the ground of {ground.Width} by {ground.Height} tiles needs");
            }

            var across = width * CellsPerTile;
            var up = height * CellsPerTile;
            var bytes = new byte[16 + (across * up)];
            old.AsSpan(0, 8).CopyTo(bytes);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8), across);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(12), up);
            var why = new string?[ground.Width * ground.Height];
            var judged = new bool[why.Length];
            var blighted = new bool[why.Length];
            for (var row = 0; row < up; row++)
            {
                for (var column = 0; column < across; column++)
                {
                    var tileColumn = column / CellsPerTile;
                    var tileRow = row / CellsPerTile;
                    var border = IsEdge(tileColumn, tileRow, width, height, margins);
                    var cell = border ? BorderCell : OpenCell;

                    // The cell of the old ground that lies here, when the old ground does.
                    var oldColumn = column - (shiftX * CellsPerTile);
                    var oldRow = row - (shiftY * CellsPerTile);
                    if (oldColumn >= 0 && oldColumn < cellsAcross && oldRow >= 0 && oldRow < cellsUp)
                    {
                        cell = old[16 + (oldRow * cellsAcross) + oldColumn];
                        var (oldTileColumn, oldTileRow) = (oldColumn / CellsPerTile, oldRow / CellsPerTile);
                        var oldBorder = IsOldBorder(oldTileColumn, oldTileRow, ground.Width, ground.Height, margins);
                        if (border)
                        {
                            cell = oldBorder ? cell : BorderCell;
                        }
                        else if (oldBorder)
                        {
                            // The old border, now inside the playable area.
                            var at = (oldTileRow * ground.Width) + oldTileColumn;
                            if (!judged[at])
                            {
                                judged[at] = true;
                                why[at] = keepBorder ? "kept" : Unplain(terrain, oldTileColumn, oldTileRow);
                            }

                            if (why[at] == null)
                            {
                                blighted[at] = !keepBorder && IsBlighted(terrain, oldTileColumn, oldTileRow);
                                cell = blighted[at] ? BlightedCell : OpenCell;
                            }

                            report.Count(why[at], blighted[at]);
                        }
                    }

                    bytes[16 + (row * across) + column] = cell;
                }
            }

            return bytes;
        }

        // Whether a tile is the old ground's border: in the margins. A boundary the mapper painted inside the playable area is the map's own, not the border.
        private static bool IsOldBorder(int column, int row, int width, int height, RectangleMargins margins)
        {
            return IsEdge(column, row, width, height, margins);
        }

        private static bool IsBlighted(MapEnvironment terrain, int column, int row)
        {
            var columns = (int)terrain.Width + 1;
            return terrain.TerrainTiles[(row * columns) + column].IsBlighted
                || terrain.TerrainTiles[(row * columns) + column + 1].IsBlighted
                || terrain.TerrainTiles[((row + 1) * columns) + column].IsBlighted
                || terrain.TerrainTiles[((row + 1) * columns) + column + 1].IsBlighted;
        }

        // Why the ground of a tile is not plain land, which is all the terrain tells of its pathing here: a cliff (corners on more than one
        // level), a ramp or water; null when it is land, where blight only stops building. What the game's cliff, ramp and water pathing blocks is finer than the tile.
        private static string? Unplain(MapEnvironment terrain, int column, int row)
        {
            var columns = (int)terrain.Width + 1;
            var corners = new[]
            {
                terrain.TerrainTiles[(row * columns) + column],
                terrain.TerrainTiles[(row * columns) + column + 1],
                terrain.TerrainTiles[((row + 1) * columns) + column],
                terrain.TerrainTiles[((row + 1) * columns) + column + 1],
            };
            return corners.Any(corner => corner.IsRamp) ? "ramp"
                : corners.Any(corner => corner.CliffLevel != corners[0].CliffLevel) ? "cliff"
                : corners.Any(corner => corner.IsWater) ? "water"
                : null;
        }

        // The shadows: no shadow in the new cells.
        private static byte[] ResizeShadows(byte[] old, Ground ground, int width, int height, int shiftX, int shiftY, string mapName)
        {
            var cellsAcross = ground.Width * CellsPerTile;
            var cellsUp = ground.Height * CellsPerTile;
            if (old.Length != cellsAcross * cellsUp)
            {
                throw new BuildException($@"{mapName}\{Shadows} is {old.Length} bytes, but the ground of {ground.Width} by {ground.Height} tiles needs {cellsAcross * cellsUp}, and the game refuses a shadow map of another size");
            }

            var across = width * CellsPerTile;
            var up = height * CellsPerTile;
            var bytes = new byte[across * up];
            for (var row = 0; row < cellsUp; row++)
            {
                // The old row, shifted into the new ground, and the part of it that is inside.
                var newRow = row + (shiftY * CellsPerTile);
                var first = Math.Max(0, -shiftX * CellsPerTile);
                var last = Math.Min(cellsAcross, across - (shiftX * CellsPerTile));
                if (newRow >= 0 && newRow < up && last > first)
                {
                    old.AsSpan((row * cellsAcross) + first, last - first).CopyTo(bytes.AsSpan((newRow * across) + first + (shiftX * CellsPerTile)));
                }
            }

            return bytes;
        }

        // The minimap's icons: each is where its start location or mine is in the picture, so it moves with the playable area's place in it, and goes when it is outside.
        private static byte[]? ResizeIcons(string path, Playable before, Playable after, string mapName, TextWriter log)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            var original = File.ReadAllBytes(path);
            MapPreviewIcons icons;
            try
            {
                using var reader = new BinaryReader(new MemoryStream(original));
                icons = reader.ReadMapPreviewIcons();
            }
            catch (Exception failure)
            {
                throw new BuildException($@"cannot read {mapName}\{MapPreviewIcons.FileName}: {failure.Message}");
            }

            var (was, now) = (before.Square, after.Square);
            var dropped = 0;
            foreach (var icon in icons.Icons.ToList())
            {
                // The icon's place is a pixel of 256 across the square, from the left and from the top; the middle of its pixel is taken.
                var x = was.Left + ((icon.X + 0.5f) * was.Size / 256f);
                var y = was.Bottom + ((256 - icon.Y + 0.5f) * was.Size / 256f);
                if (!after.Holds(x, y))
                {
                    icons.Icons.Remove(icon);
                    dropped++;
                    continue;
                }

                icon.X = (int)(256 * (x - now.Left) / now.Size);
                icon.Y = 256 - (int)(256 * (y - now.Bottom) / now.Size);
            }

            if (dropped > 0)
            {
                log.WriteLine($@"note: {dropped} of the minimap icons in {mapName}\{MapPreviewIcons.FileName} are outside the new playable area and are removed");
            }

            var bytes = Bytes(writer => writer.Write(icons));
            return bytes.AsSpan().SequenceEqual(original) ? null : bytes;
        }

        // The minimap's picture over the new playable area: what the old picture drew of ground that stays, the picture's average colour for new ground, and black outside the area.
        private static byte[] ResizeMinimap(string picture, byte[] old, Playable before, Playable after, Vector2 shift, string mapName)
        {
            var isTga = picture.EndsWith(".tga", StringComparison.OrdinalIgnoreCase);
            int width, height;
            byte[] pixels;
            if (isTga)
            {
                ImageResult image;
                try
                {
                    image = ImageResult.FromMemory(old, ColorComponents.RedGreenBlueAlpha);
                }
                catch (Exception failure) when (failure is not IOException)
                {
                    throw new BuildException($@"cannot read {mapName}\{picture}: {failure.Message}");
                }

                (width, height, pixels) = (image.Width, image.Height, image.Data);
                for (var at = 0; at < pixels.Length; at += 4)
                {
                    (pixels[at], pixels[at + 2]) = (pixels[at + 2], pixels[at]);
                }
            }
            else
            {
                (width, height, pixels) = Images.ReadBlp(old, $@"{mapName}\{picture}");
            }

            var fill = AverageColor(pixels, width, height, before);
            var drawn = new byte[pixels.Length];
            for (var row = 0; row < height; row++)
            {
                for (var column = 0; column < width; column++)
                {
                    // This pixel's middle, in the world from the playable area's lower left corner, as the new picture and as the old.
                    var x = (((column + 0.5f) / width) * after.Size) - after.OffsetX;
                    var y = ((1f - ((row + 0.5f) / height)) * after.Size) - after.OffsetY;
                    var at = ((row * width) + column) * 4;
                    var color = new byte[] { 0, 0, 0, 255 };
                    if (x >= 0 && y >= 0 && x < after.Width && y < after.Height)
                    {
                        color = fill;
                        // The same place in the old playable area, whose corner is the shift from the new one's: the old ground stays where it is in the world.
                        var (fromX, fromY) = (x - shift.X, y - shift.Y);
                        if (fromX >= 0 && fromY >= 0 && fromX < before.Width && fromY < before.Height)
                        {
                            var oldColumn = Math.Clamp((int)((fromX + before.OffsetX) / before.Size * width), 0, width - 1);
                            var oldRow = Math.Clamp((int)((1f - ((fromY + before.OffsetY) / before.Size)) * height), 0, height - 1);
                            color = pixels.AsSpan((((oldRow * width) + oldColumn) * 4), 4).ToArray();
                        }
                    }

                    color.CopyTo(drawn, at);
                }
            }

            return isTga ? Tga(width, height, drawn) : BlpBytes(width, height, drawn);
        }

        // The average of the old picture inside the old playable area, opaque.
        private static byte[] AverageColor(byte[] pixels, int width, int height, Playable area)
        {
            var sums = new long[3];
            var count = 0L;
            for (var row = 0; row < height; row++)
            {
                for (var column = 0; column < width; column++)
                {
                    var x = (((column + 0.5f) / width) * area.Size) - area.OffsetX;
                    var y = ((1f - ((row + 0.5f) / height)) * area.Size) - area.OffsetY;
                    if (x < 0 || y < 0 || x >= area.Width || y >= area.Height)
                    {
                        continue;
                    }

                    var at = ((row * width) + column) * 4;
                    sums[0] += pixels[at];
                    sums[1] += pixels[at + 1];
                    sums[2] += pixels[at + 2];
                    count++;
                }
            }

            return count == 0 ? new byte[] { 0, 0, 0, 255 } : new[] { (byte)(sums[0] / count), (byte)(sums[1] / count), (byte)(sums[2] / count), (byte)255 };
        }

        private static byte[] BlpBytes(int width, int height, byte[] pixels)
        {
            var path = Path.Combine(Path.GetTempPath(), "moonwell-minimap-" + Guid.NewGuid().ToString("N") + ".blp");
            try
            {
                Images.Write(path, width, height, pixels);
                return File.ReadAllBytes(path);
            }
            finally
            {
                File.Delete(path);
            }
        }

        // An uncompressed 32-bit TGA, its rows from the bottom.
        private static byte[] Tga(int width, int height, byte[] pixels)
        {
            var bytes = new byte[18 + pixels.Length];
            bytes[2] = 2;
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(12), (short)width);
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(14), (short)height);
            bytes[16] = 32;
            bytes[17] = 8;
            for (var row = 0; row < height; row++)
            {
                pixels.AsSpan(row * width * 4, width * 4).CopyTo(bytes.AsSpan(18 + ((height - 1 - row) * width * 4)));
            }

            return bytes;
        }

        // Finds the placed things the new ground leaves outside; refuses them, or removes them when asked. The files that change go into files.
        private static List<string> Placed(MapProject project, Area ground, int shiftX, int shiftY, bool drop, SortedDictionary<string, byte[]> files, TextWriter log)
        {
            var mapName = project.MapName;
            var outside = new List<(string What, List<string> Names)>();
            var removed = new List<string>();
            var units = ReadFile(project, MapUnits.FileName, reader => reader.ReadMapUnits(), (writer, map) => writer.Write(map));
            var doodads = ReadFile(project, MapDoodads.FileName, reader => reader.ReadMapDoodads(), (writer, map) => writer.Write(map));
            var regions = ReadFile(project, MapRegions.FileName, reader => reader.ReadMapRegions(), (writer, map) => writer.Write(map));
            var cameras = ReadFile(project, MapCameras.FileName, reader => reader.ReadMapCameras(), (writer, map) => writer.Write(map));

            // Cliff doodads are placed by the number of their ground cell, counted from the ground's corner, so they follow the old ground in the new one; everything else is placed in the world, where it stays.
            var moves = shiftX != 0 || shiftY != 0;
            if (moves)
            {
                doodads?.Map.SpecialDoodads.ForEach(cliff => cliff.Position = new System.Drawing.Point(cliff.Position.X + shiftX, cliff.Position.Y + shiftY));
            }

            var gone = new List<UnitData>();
            if (units != null)
            {
                gone = units.Map.Units.Where(unit => !ground.Holds(unit.Position.X, unit.Position.Y)).ToList();
                Add("start locations", gone.Where(unit => unit.IsPlayerStartLocation()).Select(unit => $"Player {unit.OwnerId + 1} ({At(unit.Position.X, unit.Position.Y)})"));
                Add("units", gone.Where(unit => unit.IsUnit() && !unit.IsPlayerStartLocation()).Select(unit => $"{NameOf(unit)} ({At(unit.Position.X, unit.Position.Y)})"));
                Add("items", gone.Where(unit => unit.IsItem() && !unit.IsPlayerStartLocation()).Select(unit => $"{NameOf(unit)} ({At(unit.Position.X, unit.Position.Y)})"));
            }

            var goneDoodads = new List<DoodadData>();
            var goneCliffs = new List<SpecialDoodadData>();
            if (doodads != null)
            {
                goneDoodads = doodads.Map.Doodads.Where(doodad => !ground.Holds(doodad.Position.X, doodad.Position.Y)).ToList();
                var tilesAcross = (int)Math.Round((ground.Right - ground.Left) / Tile);
                var tilesUp = (int)Math.Round((ground.Top - ground.Bottom) / Tile);

                // A cliff doodad (War3Net's special doodad) is placed by the number of its ground cell, not by its x and y.
                goneCliffs = doodads.Map.SpecialDoodads.Where(cliff => cliff.Position.X < 0 || cliff.Position.Y < 0 || cliff.Position.X >= tilesAcross || cliff.Position.Y >= tilesUp).ToList();
                Add("doodads and destructables", goneDoodads.Select(doodad => $"{NameOf(doodad)} ({At(doodad.Position.X, doodad.Position.Y)})"));
                Add("cliff doodads", goneCliffs.Select(cliff => $"{Rawcodes.TextOf(cliff.TypeId)} (cell {cliff.Position.X}, {cliff.Position.Y})"));
            }

            var partly = new List<Region>();
            var entirely = new List<Region>();
            if (regions != null)
            {
                partly = regions.Map.Regions.Where(region => !(ground.Holds(region.Left, region.Bottom) && ground.Holds(region.Right, region.Top))).ToList();
                entirely = partly.Where(region => region.Right < ground.Left || region.Left > ground.Right || region.Top < ground.Bottom || region.Bottom > ground.Top).ToList();
                Add("regions", partly.Select(region => $"{region.Name} ({At(region.Left, region.Bottom)} to {At(region.Right, region.Top)})"));
            }

            var goneCameras = new List<Camera>();
            if (cameras != null)
            {
                goneCameras = cameras.Map.Cameras.Where(camera => !ground.Holds(camera.TargetPosition.X, camera.TargetPosition.Y)).ToList();
                Add("cameras", goneCameras.Select(camera => $"{camera.Name} ({At(camera.TargetPosition.X, camera.TargetPosition.Y)})"));
            }

            if (outside.Count == 0)
            {
                WriteChanged();
                return removed;
            }

            var list = string.Join("; ", outside.Select(kind => $"{kind.What} ({kind.Names.Count}): {TerrainImport.List(kind.Names)}"));
            if (!drop)
            {
                throw new BuildException($@"the new ground, from {At(ground.Left, ground.Bottom)} to {At(ground.Right, ground.Top)}, leaves placed things in {mapName}\ outside it: {list}; move them in World Editor, or run the command again with --drop-outside to remove them (a region the edge only cuts is cut to it)");
            }

            if (gone.Count > 0 && units != null)
            {
                var goneSet = gone.ToHashSet();
                units.Map.Units.RemoveAll(unit => goneSet.Contains(unit));
            }

            if ((goneDoodads.Count > 0 || goneCliffs.Count > 0) && doodads != null)
            {
                doodads.Map.Doodads.RemoveAll(doodad => goneDoodads.Contains(doodad));
                doodads.Map.SpecialDoodads.RemoveAll(cliff => goneCliffs.Contains(cliff));
            }

            if (partly.Count > 0 && regions != null)
            {
                regions.Map.Regions.RemoveAll(region => entirely.Contains(region));
                foreach (var region in partly.Except(entirely))
                {
                    region.Left = Math.Clamp(region.Left, ground.Left, ground.Right);
                    region.Right = Math.Clamp(region.Right, ground.Left, ground.Right);
                    region.Bottom = Math.Clamp(region.Bottom, ground.Bottom, ground.Top);
                    region.Top = Math.Clamp(region.Top, ground.Bottom, ground.Top);
                }
            }

            if (goneCameras.Count > 0 && cameras != null)
            {
                cameras.Map.Cameras.RemoveAll(camera => goneCameras.Contains(camera));
            }

            WriteChanged();
            removed.AddRange(outside.Select(kind => $"{kind.What} ({kind.Names.Count})"));
            return removed;

            // Writes the files that something was removed from, or moved in.
            void WriteChanged()
            {
                if (units != null && gone.Count > 0)
                {
                    files[MapUnits.FileName] = units.Write();
                }

                if (doodads != null && (moves || goneDoodads.Count > 0 || goneCliffs.Count > 0))
                {
                    files[MapDoodads.FileName] = doodads.Write();
                }

                if (regions != null && partly.Count > 0)
                {
                    files[MapRegions.FileName] = regions.Write();
                }

                if (cameras != null && goneCameras.Count > 0)
                {
                    files[MapCameras.FileName] = cameras.Write();
                }
            }

            void Add(string what, IEnumerable<string> names)
            {
                var list = names.ToList();
                if (list.Count > 0)
                {
                    outside.Add((what, list));
                }
            }
        }

        // A placed-things file of the map, read, with the way to write it back; null when the map has none.
        private static Opened<T>? ReadFile<T>(MapProject project, string name, Func<BinaryReader, T> read, Action<BinaryWriter, T> write)
            where T : class
        {
            var path = Path.Combine(project.MapFolder, name);
            if (!File.Exists(path))
            {
                return null;
            }

            var shown = $@"{project.MapName}\{name}";
            var original = File.ReadAllBytes(path);
            try
            {
                using var reader = new BinaryReader(new MemoryStream(original));
                return new Opened<T>(read(reader), original, read, write, shown);
            }
            catch (Exception failure)
            {
                throw new BuildException($"cannot read {shown}: {failure.Message}");
            }
        }

        private static bool Differs(string path, byte[] bytes)
        {
            return !File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes);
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

        private static string NameOf(WidgetData placed) => $"{Rawcodes.TextOf(placed.TypeId)}_{placed.CreationNumber:D4}";

        private static string At(float x, float y) => $"{Number(x)}, {Number(y)}";

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        // A file of placed things, and what writes it back.
        private sealed class Opened<T>
            where T : class
        {
            private readonly byte[] original;
            private readonly Func<BinaryReader, T> read;
            private readonly Action<BinaryWriter, T> write;
            private readonly string shown;

            public Opened(T map, byte[] original, Func<BinaryReader, T> read, Action<BinaryWriter, T> write, string shown)
            {
                Map = map;
                this.original = original;
                this.read = read;
                this.write = write;
                this.shown = shown;
            }

            public T Map { get; }

            // The file's bytes with the changes. War3Net must write the file as it was back as it was, or the resize would change more than what it removes.
            public byte[] Write()
            {
                using (var reader = new BinaryReader(new MemoryStream(original)))
                {
                    if (!Bytes(writer => write(writer, read(reader))).AsSpan().SequenceEqual(original))
                    {
                        throw new BuildException($"{shown} cannot be written with only things removed or moved in it; save the map in World Editor and try again");
                    }
                }

                return Bytes(writer => write(writer, Map));
            }
        }

        // A rectangle of the world.
        private sealed record Area(float Left, float Bottom, float Right, float Top)
        {
            public bool Holds(float x, float y) => x >= Left && x <= Right && y >= Bottom && y <= Top;
        }

        // The playable area: its lower left corner and size in the world. The minimap and its icons show it in a square, its longer side across the whole of it.
        private sealed record Playable(float Left, float Bottom, float Width, float Height)
        {
            public float Size => Math.Max(Width, Height);

            // How far the shorter side is in from the square's edge.
            public float OffsetX => (Size - Width) / 2f;

            public float OffsetY => (Size - Height) / 2f;

            public (float Left, float Bottom, float Size) Square => (Left - OffsetX, Bottom - OffsetY, Size);

            public bool Holds(float x, float y) => x >= Left && x <= Left + Width && y >= Bottom && y <= Bottom + Height;
        }

        // What became of the old border's cells inside the new playable area.
        private sealed class BorderReport
        {
            private int opened;
            private int openedBlighted;
            private readonly SortedDictionary<string, int> blocked = new SortedDictionary<string, int>(StringComparer.Ordinal);

            public void Count(string? why, bool blighted)
            {
                if (why == null)
                {
                    opened++;
                    openedBlighted += blighted ? 1 : 0;
                }
                else
                {
                    blocked[why] = blocked.GetValueOrDefault(why) + 1;
                }
            }

            public void Tell(TextWriter log, int cleared, bool keepBorder, bool hasPathing)
            {
                var left = blocked.Values.Sum();
                if (keepBorder)
                {
                    log.WriteLine($"note: --keep-border: the old ground's border inside the new playable area stays as it was, {left} cells of the old border stay as they were and {cleared} corners keep their border marks");
                    return;
                }

                if (!hasPathing)
                {
                    log.WriteLine($"note: the old ground's border inside the new playable area has its border marks cleared on {cleared} corners; the map has no pathing file, so no cells are opened");
                    return;
                }

                if (opened + left == 0 && cleared == 0)
                {
                    return;
                }

                var reasons = new[] { ("cliff", "of a cliff"), ("ramp", "of a ramp"), ("water", "of water") };
                var parts = reasons.Where(reason => blocked.ContainsKey(reason.Item1)).Select((reason, index) => $"{blocked[reason.Item1]}{(index == 0 ? " cells" : string.Empty)} {reason.Item2}");
                var why = left == 0 ? string.Empty : $": {string.Join(", ", parts)}, which the terrain does not tell are open, so they keep the border's pathing (--keep-border leaves the whole border as it was)";
                log.WriteLine($"note: the old ground's border inside the new playable area: border marks cleared on {cleared} corners, opened {opened} cells of the old border{(openedBlighted > 0 ? $" ({openedBlighted} of them blighted: open for walking, with the blight flag)" : string.Empty)}, left {left} blocked{why}");
            }
        }

        // war3map.w3e as bytes: the header up to the size, the size and place of the ground, and its corners, each a tile of 7 bytes before format 12 and 8 from it.
        private sealed class Ground
        {
            private readonly byte[] bytes;
            private readonly int sizeAt;
            private readonly int tileSize;

            private Ground(byte[] bytes, int sizeAt, int width, int height, float left, float bottom, int format)
            {
                this.bytes = bytes;
                this.sizeAt = sizeAt;
                Width = width;
                Height = height;
                Left = left;
                Bottom = bottom;
                Format = format;
                tileSize = format >= (int)MapEnvironmentFormatVersion.v12 ? 8 : 7;
            }

            public int Width { get; }

            public int Height { get; }

            public float Left { get; }

            public float Bottom { get; }

            public int Format { get; }

            public static Ground Read(byte[] bytes, string mapName)
            {
                var name = $@"{mapName}\{MapEnvironment.FileName}";
                try
                {
                    if (bytes.Length < 17 || Encoding.ASCII.GetString(bytes, 0, 4) != "W3E!")
                    {
                        throw new InvalidDataException("it is not a ground file");
                    }

                    var format = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4));
                    var at = 13;
                    at += 4 + (4 * BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(at)));
                    at += 4 + (4 * BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(at)));
                    var columns = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(at));
                    var rows = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(at + 4));
                    var left = BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(at + 8));
                    var bottom = BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(at + 12));
                    var ground = new Ground(bytes, at, columns - 1, rows - 1, left, bottom, format);
                    if (columns < 2 || rows < 2 || bytes.LongLength != at + 16L + ((long)columns * rows * ground.tileSize))
                    {
                        throw new InvalidDataException($"it lists {Math.Max(0, (bytes.Length - at - 16) / ground.tileSize)} corners, but says the ground is {columns - 1} by {rows - 1} tiles");
                    }

                    return ground;
                }
                catch (Exception failure) when (failure is InvalidDataException or ArgumentOutOfRangeException or ArgumentException)
                {
                    throw new BuildException($"cannot read {name}: {failure.Message}");
                }
            }

            // The file for a ground of this size and place: the corners that stay as they were, but for the border mark, and flat new ones.
            public byte[] Resized(int width, int height, float left, float bottom, RectangleMargins margins, int shiftX, int shiftY, bool keepBorder, out int cleared)
            {
                cleared = 0;
                var columns = width + 1;
                var rows = height + 1;
                var oldColumns = Width + 1;
                var result = new byte[sizeAt + 16 + (columns * rows * tileSize)];
                bytes.AsSpan(0, sizeAt).CopyTo(result);
                BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(sizeAt), columns);
                BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(sizeAt + 4), rows);
                BinaryPrimitives.WriteSingleLittleEndian(result.AsSpan(sizeAt + 8), left);
                BinaryPrimitives.WriteSingleLittleEndian(result.AsSpan(sizeAt + 12), bottom);
                var flat = new[] { NewTile(false), NewTile(true) };
                for (var row = 0; row < rows; row++)
                {
                    for (var column = 0; column < columns; column++)
                    {
                        var edge = IsEdge(column, row, width, height, margins);
                        var target = result.AsSpan(sizeAt + 16 + (((row * columns) + column) * tileSize), tileSize);
                        var (oldColumn, oldRow) = (column - shiftX, row - shiftY);
                        if (oldColumn >= 0 && oldColumn <= Width && oldRow >= 0 && oldRow <= Height)
                        {
                            bytes.AsSpan(sizeAt + 16 + (((oldRow * oldColumns) + oldColumn) * tileSize), tileSize).CopyTo(target);

                            // The new margins are marked as border. The old ground's border (its margins) that lies inside the new playable area has both marks
                            // cleared, unless it is kept; a mark anywhere else in the old ground is the mapper's own boundary paint and stays.
                            var marked = (target[3] & EdgeBit) != 0 || IsBoundary(target);
                            var oldBorder = IsEdge(oldColumn, oldRow, Width, Height, margins);
                            if (edge)
                            {
                                target[3] |= EdgeBit;
                            }
                            else if (oldBorder)
                            {
                                cleared += marked ? 1 : 0;
                                if (!keepBorder)
                                {
                                    target[3] &= unchecked((byte)~EdgeBit);
                                    ClearBoundary(target);
                                }
                            }
                        }
                        else
                        {
                            flat[edge ? 1 : 0].CopyTo(target);
                        }
                    }
                }

                return result;
            }

            // The second boundary mark: the flag 0x02 of the sixth byte from format 12, the 0x80 of the fifth before it.
            private bool IsBoundary(ReadOnlySpan<byte> corner) => Format >= (int)MapEnvironmentFormatVersion.v12 ? (corner[5] & 0x02) != 0 : (corner[4] & 0x80) != 0;

            private void ClearBoundary(Span<byte> corner)
            {
                if (Format >= (int)MapEnvironmentFormatVersion.v12)
                {
                    corner[5] &= 0xFD;
                }
                else
                {
                    corner[4] &= 0x7F;
                }
            }

            /// <summary>The ground read as War3Net's environment, for what its corners say of the terrain.</summary>
            public MapEnvironment Terrain(string mapName)
            {
                try
                {
                    using var reader = new BinaryReader(new MemoryStream(bytes));
                    return reader.ReadMapEnvironment();
                }
                catch (Exception failure) when (failure is IOException or InvalidDataException or ArgumentException or NotSupportedException)
                {
                    throw new BuildException($@"cannot read {mapName}\{MapEnvironment.FileName}: {failure.Message}");
                }
            }

            private byte[] NewTile(bool edge)
            {
                return Bytes(writer => writer.Write(
                    new TerrainTile
                    {
                        Height = 0f,
                        WaterHeight = 0f,
                        IsEdgeTile = edge,
                        Texture = 0,
                        Variation = 0,
                        CliffVariation = 0,
                        CliffLevel = NewCliffLevel,
                        CliffTexture = NoCliffTexture,
                    },
                    (MapEnvironmentFormatVersion)Format));
            }
        }
    }
}
