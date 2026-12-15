using System;
using System.Collections.Generic;
using System.Text;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The kinds of movement or building a patch of simulated ground can refuse (see <see cref="SimulatedGround.Block"/>).</summary>
    [Flags]
    public enum GroundKinds
    {
        /// <summary>Units cannot walk.</summary>
        Walk = 1,

        /// <summary>Flying units cannot fly.</summary>
        Fly = 2,

        /// <summary>Nothing can be built.</summary>
        Build = 4,

        /// <summary>Ships cannot float.</summary>
        Float = 8,
    }

    /// <summary>The ground a building's cells must not have, or must have, to be laid down (see <see cref="SimulatedGround.Building"/>), as the game's pathing words of a building type give them.</summary>
    [Flags]
    public enum BuildingGround
    {
        /// <summary>Nothing.</summary>
        None = 0,

        /// <summary>Blight: a building that needs it takes only blighted ground.</summary>
        Blighted = 1,

        /// <summary>Ground that cannot be built on (<c>Block</c> with <see cref="GroundKinds.Build"/>).</summary>
        Unbuildable = 2,

        /// <summary>Ground that cannot be flown over.</summary>
        Unflyable = 4,

        /// <summary>Ground that cannot be walked on.</summary>
        Unwalkable = 8,

        /// <summary>Ground that is neither walkable nor water.</summary>
        Unamphibious = 16,

        /// <summary>Ground that is not water.</summary>
        Unfloatable = 32,
    }

    /// <summary>What a building does that <c>Paths.CanBuild</c> keeps in mind: a building that takes gold in is refused within 768 of a gold mine.</summary>
    public enum BuildingKind
    {
        /// <summary>Neither.</summary>
        Plain,

        /// <summary>It takes gold in (a Town Hall, a Great Hall): refused within 768 of a gold mine.</summary>
        TakesGold,

        /// <summary>It is a gold mine.</summary>
        GoldMine,
    }

    /// <summary>
    /// The ground the terrain and pathing packages run on in a Simulation, once <see cref="Simulation.InstallPathing"/> has
    /// installed them: the whole of the fake world (the map's own size from its last build, else -4096 to 4096), flat at height 0, with the
    /// map's own pathing from its last build (<c>war3map.wpm</c> after the build's own changes, a cell of 32 by 32 each: walkable, flyable, buildable
    /// or water as the file says, and a point past the edge reads the edge cell) or, for a map with none, open ground where units walk and fly
    /// everywhere, anything can be built, and nothing floats. A test shapes it with <see cref="Block"/>, <see cref="Water"/> and <see cref="Clear"/>.
    /// Units stand in the way as they do in the game: a living, shown unit on the ground (a building too) takes the square of
    /// cells its collision size gives (below 16 one cell, 16 to 31 two, 32 to 47 three, 48 and up four), and a unit's own square
    /// does not count against it. Paths see what the packages see in the game: the ground and what is set on it, destructables
    /// and buildings, not units. What is left out: a unit's movement is Ground unless it flies (a ship or an amphibious unit
    /// reads as a walker), deformations are not kept (tiles and blight are, and the map's file gives the first tiles), and a building's death does not refresh the paths
    /// found before it (Moonwell's own destructable and unit calls do). What the pathing file does not hold is the test's own to add: trees, buildings, and the starting blight (its blight flag is not read).
    /// </summary>
    public sealed class SimulatedGround : ITerrainWorld, IPathingWorld
    {
        /// <summary>The cells' cannot-flags the test set, by column and row of the 32 by 32 cell; a cell not in it has the map's pathing (<see cref="fromFile"/>), else can be walked, flown and built on, and not floated.</summary>
        private readonly Dictionary<long, int> cells = new Dictionary<long, int>();

        /// <summary>Whether a cell the test has not set reads the map's pathing file (<c>map.Pathing</c>), not open ground.</summary>
        private bool fromFile;

        /// <summary>The column and row of the 32 by 32 cell that holds the map's first corner, where the file's cells start.</summary>
        private int firstColumn, firstRow;

        private readonly FakeWorld world;

        /// <summary>The world's edges when the ground was installed: what a query outside them is told by.</summary>
        private float edgeMinX, edgeMinY, edgeMaxX, edgeMaxY;

        /// <summary>Whether a query outside the ground was reported already.</summary>
        private bool reportedOutside;

        /// <summary>The map's own ground; null for open ground of a size given or the default.</summary>
        private MapGround? map;

        /// <summary>The tile painted on each corner since the start, by corner, and its variation.</summary>
        private readonly Dictionary<long, int> paintedTiles = new Dictionary<long, int>();

        private readonly Dictionary<long, int> paintedVariations = new Dictionary<long, int>();

        /// <summary>The 64 by 64 squares of blight, by column and row.</summary>
        private readonly HashSet<long> blighted = new HashSet<long>();

        /// <summary>The building types given to the pathing package, as the rows of the build's table, by id: the map's last build's, then those given by <see cref="Building"/>.</summary>
        private readonly Dictionary<string, string> buildings = new Dictionary<string, string>();

        private Action<float, float>? changed;

        private SimulatedGround(FakeWorld world)
        {
            this.world = world;
        }

        /// <summary>Installs the terrain and pathing packages on a fake world, on open ground.</summary>
        internal static SimulatedGround Install(FakeWorld world, MapGround? map = null, bool openGround = false)
        {
            var ground = new SimulatedGround(world);
            var bounds = world.WorldBounds();
            ground.edgeMinX = bounds[0];
            ground.edgeMinY = bounds[1];
            ground.edgeMaxX = bounds[2];
            ground.edgeMaxY = bounds[3];
            if (map != null)
            {
                ground.map = map;
                if (!openGround && map.Pathing != null)
                {
                    ground.fromFile = true;
                    ground.firstColumn = CellOf(map.Left);
                    ground.firstRow = CellOf(map.Bottom);
                }

                Terrain.Install(ground, map.Columns, map.Rows, map.Left, map.Bottom, map.Corners);
                Terrain.InstallTiles(map.Tiles);
                Paths.Install(ground);
                return ground;
            }

            var across = (int)((bounds[2] - bounds[0]) / 128f) + 1;
            var up = (int)((bounds[3] - bounds[1]) / 128f) + 1;
            var flat = FlatCorner();
            var text = new StringBuilder(across * up * 4);
            for (var i = 0; i < across * up; i++)
            {
                text.Append(flat);
            }

            Terrain.Install(ground, across, up, bounds[0], bounds[1], text.ToString());
            Paths.Install(ground);
            return ground;
        }

        // A corner at height 0 on dry ground at level 2, as the build writes it: (49152 << 7 | 2 << 3) in four characters of 6 bits.
        private static string FlatCorner()
        {
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
            var value = (49152 << 7) | (2 << 3);
            return new string(new[] { alphabet[(value >> 18) & 63], alphabet[(value >> 12) & 63], alphabet[(value >> 6) & 63], alphabet[value & 63] });
        }

        /// <summary>Makes every 32 by 32 cell that a rect touches refuse some kinds, on top of what it refused. A rect given back to front is read as the right way round.</summary>
        public void Block(float minX, float minY, float maxX, float maxY, GroundKinds kinds = GroundKinds.Walk | GroundKinds.Build)
        {
            Each(minX, minY, maxX, maxY, (col, row) => cells[Key(col, row)] = Flags(col, row) | (int)kinds);
            Tell(minX, minY, maxX, maxY);
        }

        /// <summary>Makes every cell a rect touches water: ships float there and nothing walks or builds. <c>Terrain.IsWater</c> reads it, and so do a path and a stand of <c>Movement.Float</c> or <c>Movement.Amphibious</c>.</summary>
        public void Water(float minX, float minY, float maxX, float maxY)
        {
            Each(minX, minY, maxX, maxY, (col, row) => cells[Key(col, row)] = (int)(GroundKinds.Walk | GroundKinds.Build));
            Tell(minX, minY, maxX, maxY);
        }

        /// <summary>Lets every cell a rect touches be walked, flown and built on, and not floated: open ground, as the whole ground is with no pathing from a build (the map's own pathing too, so this opens a wall of the map that a test needs to stand in).</summary>
        public void Clear(float minX, float minY, float maxX, float maxY)
        {
            Each(minX, minY, maxX, maxY, (col, row) =>
            {
                if (fromFile)
                {
                    cells[Key(col, row)] = (int)GroundKinds.Float;
                }
                else
                {
                    cells.Remove(Key(col, row));
                }
            });
            Tell(minX, minY, maxX, maxY);
        }

        /// <summary>
        /// Tells the pathing package a unit type's collision size and movement, as the map's object data would, for
        /// <c>Paths.FindPathFor</c>, <c>Paths.CollisionOf</c> and the rest that ask a type. A simulation does not read the
        /// map's object files, so the types the code asks are given here, by their four-letter id. Giving a type again changes it.
        /// </summary>
        public void UnitType(string id, float collision, Movement movement = Movement.Ground)
        {
            var letter = movement == Movement.Fly ? 'y' : movement == Movement.Float ? 'f' : movement == Movement.Amphibious ? 'a' : 'g';
            Paths.UnitTypes(id + letter + collision.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Tells the pathing package a building type's placement, as the map's object data would, for <c>Paths.CanBuild</c>,
        /// <c>BuildPlace</c> and <c>BuildSpots</c> of the type, by its four-letter id (<c>ObjectTypes.IdOf&lt;T&gt;()</c> gives it
        /// for a class). The building takes a rectangle of 32 by 32 cells, centred on its place (a Farm is 4 by 4, a Town Hall
        /// 16 by 16); <paramref name="avoid" /> is the ground none of its cells may have (by default ground that cannot be built
        /// on, which <c>Block</c> makes) and <paramref name="need" /> the ground each must have (blight, for an Undead building).
        /// A building of the map's last build is known without it; giving a type again changes it, and the others are kept. A
        /// footprint that takes only some cells of its rectangle cannot be given here.
        /// </summary>
        /// <exception cref="ArgumentException">The id is not four characters, or a side is under 1 or over 64.</exception>
        public void Building(string id, int cellsAcross, int cellsUp, BuildingGround avoid = BuildingGround.Unbuildable, BuildingGround need = BuildingGround.None, BuildingKind kind = BuildingKind.Plain)
        {
            if (id == null || id.Length != 4 || id.IndexOf(';') >= 0)
            {
                throw new ArgumentException("a building type's id is four characters, as \"hhou\"", nameof(id));
            }

            if (cellsAcross < 1 || cellsAcross > 64 || cellsUp < 1 || cellsUp > 64)
            {
                throw new ArgumentException("a building's sides are 1 to 64 cells, not " + cellsAcross + " by " + cellsUp, nameof(cellsAcross));
            }

            var letter = kind == BuildingKind.TakesGold ? 'g' : kind == BuildingKind.GoldMine ? 'm' : '-';
            buildings[id] = id + cellsAcross + "x" + cellsUp + "," + (int)avoid + "," + (int)need + "," + letter;
            GiveBuildings();
        }

        // Gives the pathing package every row, as it takes the whole table at once.
        private void GiveBuildings()
        {
            var table = new StringBuilder();
            foreach (var row in buildings.Values)
            {
                if (table.Length > 0)
                {
                    table.Append(';');
                }

                table.Append(row);
            }

            Paths.Buildings(table.ToString());
        }

#if !MOONWELL_LUA
        /// <summary>
        /// Gives the pathing package the unit types' and building types' tables the map's last build wrote into its assembly
        /// (<see cref="Moonwell.Build.SimulatedStartNames"/>), which the game's start gives it in the map's Main. Run after the install, which clears them.
        /// </summary>
        /// <param name="built">The class the build wrote into the map's assembly; null for none (a game with no map, or a map not built since the tables were written).</param>
        internal void TakeInBuilt(Type? built)
        {
            var unitTypes = Registry.ReadBuilt(built, Moonwell.Build.SimulatedStartNames.PathingUnitTypes);
            if (!string.IsNullOrEmpty(unitTypes))
            {
                Paths.UnitTypes(unitTypes);
            }

            var table = Registry.ReadBuilt(built, Moonwell.Build.SimulatedStartNames.PathingBuildings);
            if (string.IsNullOrEmpty(table))
            {
                return;
            }

            // The id is the first four characters, as the package reads it.
            var start = 0;
            while (start + 4 < table.Length)
            {
                var end = table.IndexOf(';', start + 4);
                if (end < 0)
                {
                    end = table.Length;
                }

                buildings[table.Substring(start, 4)] = table.Substring(start, end - start);
                start = end + 1;
            }

            GiveBuildings();
        }
#endif

        // Tells the pathing package a rect changed, at points across it close enough that its answers round each are dropped (the package drops those within 544 of a point).
        private void Tell(float minX, float minY, float maxX, float maxY)
        {
            // The terrain package kept the pathing it read in blocks, which the change makes stale.
            Terrain.Refresh(Bounds.FromCorners(new Vector2(minX, minY), new Vector2(maxX, maxY)));
            if (changed == null)
            {
                return;
            }

            var lowX = Math.Min(minX, maxX);
            var highX = Math.Max(minX, maxX);
            var lowY = Math.Min(minY, maxY);
            var highY = Math.Max(minY, maxY);
            for (var x = lowX; ; x += 512f)
            {
                var atX = Math.Min(x, highX);
                for (var y = lowY; ; y += 512f)
                {
                    var atY = Math.Min(y, highY);
                    changed(atX, atY);
                    if (atY >= highY)
                    {
                        break;
                    }
                }

                if (atX >= highX)
                {
                    break;
                }
            }
        }

        private static void Each(float minX, float minY, float maxX, float maxY, Action<int, int> action)
        {
            var fromCol = CellOf(Math.Min(minX, maxX));
            var toCol = CellOf(Math.Max(minX, maxX));
            var fromRow = CellOf(Math.Min(minY, maxY));
            var toRow = CellOf(Math.Max(minY, maxY));
            for (var col = fromCol; col <= toCol; col++)
            {
                for (var row = fromRow; row <= toRow; row++)
                {
                    action(col, row);
                }
            }
        }

        private static int CellOf(float coordinate) => (int)MathF.Floor(coordinate / 32f);

        private static long Key(int col, int row) => ((long)col << 32) ^ (uint)row;

        private int Flags(int col, int row) => cells.TryGetValue(Key(col, row), out var flags) ? flags : FileFlags(col, row);

        // What the map's pathing file says of a cell; a cell past the file's edge reads the edge's. Open ground (not floatable) when there is no file.
        private int FileFlags(int col, int row)
        {
            if (!fromFile)
            {
                return (int)GroundKinds.Float;
            }

            var file = map!;
            var across = col - firstColumn;
            var up = row - firstRow;
            across = across < 0 ? 0 : across >= file.PathingColumns ? file.PathingColumns - 1 : across;
            up = up < 0 ? 0 : up >= file.PathingRows ? file.PathingRows - 1 : up;
            return file.Pathing![up * file.PathingColumns + across];
        }

        private bool Allows(float x, float y, GroundKinds kind)
        {
            if (!reportedOutside && (x < edgeMinX || x > edgeMaxX || y < edgeMinY || y > edgeMaxY))
            {
                reportedOutside = true;
                Errors.Note("the ground was asked about (" + x + ", " + y + "), outside the simulated ground, which runs from (" + edgeMinX + ", " + edgeMinY + ") to (" + edgeMaxX + ", " + edgeMaxY + "): it answers from its edge there. A simulation takes the map's size from its last moonwell build (the terrain data it writes for a map that references Moonwell.Terrain), or from StartOptions.TilesAcross and TilesUp");
            }

            return (Flags(CellOf(x), CellOf(y)) & (int)kind) == 0;
        }

        // ITerrainWorld

        float ITerrainWorld.LocationZ(float x, float y) => 0f;

        bool ITerrainWorld.IsWalkable(float x, float y) => Allows(x, y, GroundKinds.Walk);

        bool ITerrainWorld.IsFlyable(float x, float y) => Allows(x, y, GroundKinds.Fly);

        bool ITerrainWorld.IsBuildable(float x, float y) => Allows(x, y, GroundKinds.Build);

        bool ITerrainWorld.IsFloatable(float x, float y) => Allows(x, y, GroundKinds.Float);

        void ITerrainWorld.Place(float x, float y, out float landedX, out float landedY)
        {
            landedX = x;
            landedY = y;
        }

        void ITerrainWorld.PlayableArea(out float minX, out float minY, out float maxX, out float maxY)
        {
            if (map != null && map.HasPlayable)
            {
                minX = map.PlayableLeft;
                minY = map.PlayableBottom;
                maxX = map.PlayableRight;
                maxY = map.PlayableTop;
                return;
            }

            var bounds = world.WorldBounds();
            minX = bounds[0];
            minY = bounds[1];
            maxX = bounds[2];
            maxY = bounds[3];
        }

        void ITerrainWorld.RaiseCorner(float x, float y, float by)
        {
        }

        void ITerrainWorld.SetRightCorner(float x, float y, float by)
        {
        }

        void ITerrainWorld.Ripple(float x, float y, float radius, float depth, float seconds)
        {
        }

        void ITerrainWorld.Wave(float fromX, float fromY, float toX, float toY, float radius, float depth, float seconds)
        {
        }

        void ITerrainWorld.Shake(float x, float y, float radius, float by, float seconds)
        {
        }

        // The corner nearest a point, by column and row of the 128 grid from the first corner.
        private long CornerKey(float x, float y, out int index)
        {
            var left = map != null ? map.Left : edgeMinX;
            var bottom = map != null ? map.Bottom : edgeMinY;
            var columns = map != null ? map.Columns : (int)((edgeMaxX - edgeMinX) / 128f) + 1;
            var rows = map != null ? map.Rows : (int)((edgeMaxY - edgeMinY) / 128f) + 1;
            var col = (int)MathF.Round((x - left) / 128f);
            var row = (int)MathF.Round((y - bottom) / 128f);
            col = col < 0 ? 0 : col >= columns ? columns - 1 : col;
            row = row < 0 ? 0 : row >= rows ? rows - 1 : row;
            index = row * columns + col;
            return Key(col, row);
        }

        // The tile the map's file has on the corner nearest a point, 0 for ground with none (open ground, or a map built before 0.57.0).
        private int FileTileAt(int index)
        {
            if (map == null || index >= map.CornerTiles.Length)
            {
                return 0;
            }

            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
            var tile = alphabet.IndexOf(map.CornerTiles[index]);
            return tile < 0 || tile * 4 + 4 > map.Tiles.Length ? 0 : ObjectTypes.FourCC(map.Tiles.Substring(tile * 4, 4));
        }

        int ITerrainWorld.TileAt(float x, float y)
        {
            var key = CornerKey(x, y, out var index);
            return paintedTiles.TryGetValue(key, out var painted) ? painted : FileTileAt(index);
        }

        int ITerrainWorld.VariationAt(float x, float y)
        {
            var key = CornerKey(x, y, out _);
            return paintedVariations.TryGetValue(key, out var variation) ? variation : 0;
        }

        void ITerrainWorld.PaintTile(float x, float y, int tile, int variation)
        {
            var key = CornerKey(x, y, out _);
            paintedTiles[key] = tile;
            paintedVariations[key] = variation;
        }

        void ITerrainWorld.SetPathing(float x, float y, int kind, bool on)
        {
            var col = CellOf(x);
            var row = CellOf(y);
            var flags = Flags(col, row);
            cells[Key(col, row)] = on ? flags & ~kind : flags | kind;
            Tell(x, y, x, y);
        }

        private static long BlightKey(float x, float y) => Key((int)MathF.Floor(x / 64f), (int)MathF.Floor(y / 64f));

        private void SetBlight(float minX, float minY, float maxX, float maxY, float centerX, float centerY, float radius, bool on)
        {
            for (var col = (int)MathF.Floor(minX / 64f); col <= (int)MathF.Floor(maxX / 64f); col++)
            {
                for (var row = (int)MathF.Floor(minY / 64f); row <= (int)MathF.Floor(maxY / 64f); row++)
                {
                    var dx = col * 64f + 32f - centerX;
                    var dy = row * 64f + 32f - centerY;
                    if (radius < 0f || dx * dx + dy * dy <= radius * radius)
                    {
                        if (on)
                        {
                            blighted.Add(Key(col, row));
                        }
                        else
                        {
                            blighted.Remove(Key(col, row));
                        }
                    }
                }
            }
        }

        private static int NearestCorner(float v)
        {
            // The nearest corner of 128, a half rounding away from 0.
            return v >= 0f ? (int)MathF.Floor(v / 128f + 0.5f) : -(int)MathF.Floor(-v / 128f + 0.5f);
        }

        void ITerrainWorld.Blight(float x, float y, float radius, bool on)
        {
            // The game blights whole tiles of 128: each tile corner (i, j) from the nearest one to the place with i * i + j * j up to a limit that steps with the radius, takes the four tiles round it. The step is k = the radius over 128, rounded, at least 1 (measured with radii 16 to 1000, 3.0.1.24371); the limit is 0 for k 1, 4 for k 2 with (2, 0) left out, and past that the integer part of (k + 0.39) squared (assumed from k 9 up).
            var k = (int)MathF.Floor(radius / 128f + 0.5f);
            k = k < 1 ? 1 : k > 4096 ? 4096 : k;
            var limit = k == 1 ? 0 : k == 2 ? 4 : k * k + (78 * k + 15) / 100;
            var nearX = NearestCorner(x);
            var nearY = NearestCorner(y);
            var reach = k;
            var fromI = Math.Max(-reach, (int)MathF.Floor(edgeMinX / 128f) - 1 - nearX);
            var toI = Math.Min(reach, (int)MathF.Floor(edgeMaxX / 128f) + 1 - nearX);
            var fromJ = Math.Max(-reach, (int)MathF.Floor(edgeMinY / 128f) - 1 - nearY);
            var toJ = Math.Min(reach, (int)MathF.Floor(edgeMaxY / 128f) + 1 - nearY);
            for (var i = fromI; i <= toI; i++)
            {
                for (var j = fromJ; j <= toJ; j++)
                {
                    if (i * i + j * j > limit || (k == 2 && i == 2 && j == 0))
                    {
                        continue;
                    }

                    // The 4 squares of 64 across and up, from the corner's two tiles to each side.
                    var cornerX = (nearX + i) * 128f;
                    var cornerY = (nearY + j) * 128f;
                    SetBlight(cornerX - 128f, cornerY - 128f, cornerX + 127f, cornerY + 127f, 0f, 0f, -1f, on);
                }
            }
        }

        void ITerrainWorld.Blight(float minX, float minY, float maxX, float maxY, bool on)
        {
            SetBlight(Math.Min(minX, maxX), Math.Min(minY, maxY), Math.Max(minX, maxX), Math.Max(minY, maxY), 0f, 0f, -1f, on);
        }

        bool ITerrainWorld.IsBlighted(float x, float y) => blighted.Contains(BlightKey(x, y));

        void ITerrainWorld.TintWater(int red, int green, int blue, int alpha)
        {
        }

        // IPathingWorld

        void IPathingWorld.Try(int across, Movement movement, float x, float y, unit? leftOut, out float landedX, out float landedY)
        {
            var squares = StandingSquares(leftOut);
            landedX = x;
            landedY = y;
            if (Fits(CellOf(x), CellOf(y), across, movement, squares))
            {
                return;
            }

            var best = float.MaxValue;
            for (var i = -16; i <= 16; i++)
            {
                for (var j = -16; j <= 16; j++)
                {
                    var col = CellOf(x) + i;
                    var row = CellOf(y) + j;
                    var mx = col * 32f + 16f;
                    var my = row * 32f + 16f;
                    var d = (mx - x) * (mx - x) + (my - y) * (my - y);
                    if (d < best && Fits(col, row, across, movement, squares))
                    {
                        best = d;
                        landedX = mx;
                        landedY = my;
                    }
                }
            }
        }

        // The squares (first column, first row, cells across) of the units on the ground that stand in a helper's way.
        private List<int[]> StandingSquares(unit? leftOut)
        {
            var squares = new List<int[]>();
            foreach (var one in AllUnits())
            {
                if (one == leftOut || !Stands(one))
                {
                    continue;
                }

                var across = Across(world.CollisionSizeOf(one));
                squares.Add(new[] { CellOf(world.UnitX(one)) - across / 2, CellOf(world.UnitY(one)) - across / 2, across });
            }

            return squares;
        }

        // Every unit the world made and has not removed, of every slot.
        private List<unit> AllUnits()
        {
            var all = new List<unit>();
            for (var slot = 0; slot < 28; slot++)
            {
                all.AddRange(world.UnitsOf(world.PlayerAt(slot)));
            }

            return all;
        }

        private bool Stands(unit one) => world.IsAlive(one) && !world.IsHidden(one) && !world.CanFly(one);

        private static int Across(float collision) => collision < 16f ? 1 : collision < 32f ? 2 : collision < 48f ? 3 : 4;

        private bool Fits(int col, int row, int across, Movement movement, List<int[]> squares)
        {
            var first = across / 2;
            for (var i = col - first; i < col - first + across; i++)
            {
                for (var j = row - first; j < row - first + across; j++)
                {
                    var x = i * 32f + 16f;
                    var y = j * 32f + 16f;
                    var walk = movement != Movement.Float && Allows(x, y, GroundKinds.Walk);
                    var swim = movement != Movement.Ground && Allows(x, y, GroundKinds.Float);
                    if (!(walk || swim))
                    {
                        return false;
                    }

                    foreach (var square in squares)
                    {
                        if (i >= square[0] && i < square[0] + square[2] && j >= square[1] && j < square[1] + square[2])
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>A unit's collision size, from the fake's numbers; for a unit type with no pathing row, as <c>Paths.CollisionOf(typeId)</c> throws for it, an error that says how to give one, where a route for it would read a size of 0 and come back one point long.</summary>
        float IPathingWorld.CollisionOf(unit handle)
        {
#if !MOONWELL_LUA
            var typeId = world.UnitTypeId(handle);
            try
            {
                Paths.CollisionOf(typeId);
            }
            catch (ArgumentException)
            {
                throw new InvalidOperationException("the unit type " + Moonwell.Names.IdText(typeId) + " has no pathing row: build the map and compile the tests again (a built map has a row for each of its unit types, written by the build since 0.57.0), or give one with ground.UnitType(\"" + Moonwell.Names.IdText(typeId) + "\", size) after sim.InstallPathing()");
            }
#endif
            return world.CollisionSizeOf(handle);
        }

        Movement IPathingWorld.MovementOf(unit handle) => world.CanFly(handle) ? Movement.Fly : Movement.Ground;

        bool IPathingWorld.IsLiveBuilding(unit handle) => world.IsAlive(handle) && IsBuilding(handle);

        private bool IsBuilding(unit handle)
        {
#if MOONWELL_LUA
            return world.IsStructure(handle);
#else
            try
            {
                return world.IsStructure(handle);
            }
            catch (InvalidOperationException)
            {
                // A type the simulation has no numbers for: it is not known to be a building.
                return false;
            }
#endif
        }

        void IPathingWorld.PlaceOf(unit handle, out float x, out float y)
        {
            x = world.UnitX(handle);
            y = world.UnitY(handle);
        }

        void IPathingWorld.Listen(Action<float, float> changed)
        {
            this.changed = changed;
        }

        void IPathingWorld.WatchDeathsAround(float x, float y)
        {
        }

        void IPathingWorld.UnitsIn(float minX, float minY, float maxX, float maxY, List<Standing> into)
        {
            foreach (var one in AllUnits())
            {
                var x = world.UnitX(one);
                var y = world.UnitY(one);
                if (x < minX || x > maxX || y < minY || y > maxY || !world.IsAlive(one) || world.IsHidden(one))
                {
                    continue;
                }

                into.Add(new Standing
                {
                    Type = world.UnitTypeId(one),
                    X = x,
                    Y = y,
                    Collision = world.CollisionSizeOf(one),
                    Owner = world.SlotOf(world.OwnerOf(one)),
                    Building = IsBuilding(one),
                    Flies = world.CanFly(one),
                    Paused = world.IsPausedUnit(one),
                });
            }
        }
    }
}
