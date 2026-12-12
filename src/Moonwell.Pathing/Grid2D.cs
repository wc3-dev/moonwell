using System;
using Moonwell.Engine;

namespace Moonwell
{
    /// <summary>
    /// A width by height grid of square cells over a rectangle of the map, each cell open or blocked: the ground a tower
    /// defense maze is drawn on, for <see cref="FlowField"/> to search. Made empty (<c>Empty</c>) or from the
    /// game's pathing in an area (<see cref="FromPathing"/>). The cell size is the grid's own, not the game's 32 cells:
    /// the default 64 is the building grid (a building takes 64 steps, see <c>Paths.BuildPlace</c>) and a gap of 64 lets a
    /// unit of collision size up to 31 through (see Pathing in the guide). A cell is named by its column and row, counted
    /// from the lower left corner, or by its index, <c>row * Width + col</c>. Outside the grid every cell is blocked.
    /// The grid is plain arrays and whole numbers: the same on every machine.
    /// </summary>
    public sealed class Grid2D
    {
        /// <summary>The default width of a cell: a building's step, and a gap two cells of the game's 32 wide.</summary>
        public const float DefaultCellSize = 64f;

        private readonly bool[] blocked;
        private int blockedCount;

        private Grid2D(float originX, float originY, int width, int height, float cellSize)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException("a grid needs at least one cell each way", nameof(width));
            }

            if (!(cellSize > 0f))
            {
                throw new ArgumentException("a cell needs a size above 0", nameof(cellSize));
            }

            OriginX = originX;
            OriginY = originY;
            Width = width;
            Height = height;
            CellSize = cellSize;
            blocked = new bool[width * height];
        }

        /// <summary>How many cells wide.</summary>
        public int Width { get; }

        /// <summary>How many cells high.</summary>
        public int Height { get; }

        /// <summary>The width of a cell, in world units.</summary>
        public float CellSize { get; }

        /// <summary>The world x of the grid's left edge.</summary>
        public float OriginX { get; }

        /// <summary>The world y of the grid's bottom edge.</summary>
        public float OriginY { get; }

        /// <summary>How many cells there are, <c>Width * Height</c>.</summary>
        public int Count => blocked.Length;

        /// <summary>How many cells are blocked.</summary>
        public int BlockedCount => blockedCount;

        /// <summary>A number that goes up each time a cell changes, so a field built earlier can tell the ground moved (<see cref="FlowField.IsStale"/>).</summary>
        public int Version { get; private set; }

        /// <summary>A grid of all open cells whose lower left corner is at a point.</summary>
        /// <exception cref="ArgumentException">A side is below one cell, or the cell size is not above 0.</exception>
        public static Grid2D Empty(float originX, float originY, int width, int height, float cellSize = DefaultCellSize)
        {
            return new Grid2D(originX, originY, width, height, cellSize);
        }

        /// <summary>A grid of all open cells over an area: as many cells as cover it, from its lower left corner.</summary>
        /// <exception cref="ArgumentException">The area is empty, or the cell size is not above 0.</exception>
        public static Grid2D Empty(Bounds area, float cellSize = DefaultCellSize)
        {
            return new Grid2D(area.Min.X, area.Min.Y, CellsAcross(area.Min.X, area.Max.X, cellSize), CellsAcross(area.Min.Y, area.Max.Y, cellSize), cellSize);
        }

        /// <summary>
        /// A grid over an area from the game's pathing: a cell is open when every one of the game's 32 cells in it is open for
        /// the movement, as <c>Paths.FindPath</c> sees them (terrain, destructables, buildings and pathing set by code;
        /// units are not in it; outside the playable area is blocked). One blocked 32 cell blocks the grid cell, which keeps
        /// a mazing unit from being sent through a gap it does not fit. It asks the game about every 32 cell once (a 128 by
        /// 128 grid of 64 asks 65,536), so make it once, not each frame; <c>Paths.Refresh</c> first when something changed
        /// that Moonwell did not see. Later changes to the ground (a building laid down) go in with <see cref="Block(Bounds)"/>.
        /// </summary>
        /// <exception cref="ArgumentException">The area is empty, or the cell size is not above 0.</exception>
        [ChangesState]
        public static Grid2D FromPathing(Bounds area, float cellSize = DefaultCellSize, Movement movement = Movement.Ground)
        {
            var grid = Empty(area, cellSize);
            for (var row = 0; row < grid.Height; row++)
            {
                var fromRow = Cells.Of(grid.OriginY + row * cellSize);
                var toRow = Cells.Of(grid.OriginY + (row + 1) * cellSize - 0.01f);
                for (var col = 0; col < grid.Width; col++)
                {
                    var fromCol = Cells.Of(grid.OriginX + col * cellSize);
                    var toCol = Cells.Of(grid.OriginX + (col + 1) * cellSize - 0.01f);
                    var open = true;
                    for (var r = fromRow; open && r <= toRow; r++)
                    {
                        for (var c = fromCol; open && c <= toCol; c++)
                        {
                            open = movement == Movement.Fly ? Terrain.IsFlyable(Cells.Middle(c), Cells.Middle(r)) : Cells.Open(c, r, movement);
                        }
                    }

                    if (!open)
                    {
                        grid.Block(col, row);
                    }
                }
            }

            return grid;
        }

        /// <summary>The index of a cell, <c>row * Width + col</c>; -1 for a cell outside the grid.</summary>
        public int Index(int col, int row)
        {
            return col < 0 || row < 0 || col >= Width || row >= Height ? -1 : row * Width + col;
        }

        /// <summary>The column of a cell index.</summary>
        public int ColOf(int index)
        {
            return index % Width;
        }

        /// <summary>The row of a cell index.</summary>
        public int RowOf(int index)
        {
            return index / Width;
        }

        /// <summary>The column that holds a world x, which can lie outside the grid (below 0 or past Width).</summary>
        public int ColAt(float x)
        {
            return (int)MathF.Floor((x - OriginX) / CellSize);
        }

        /// <summary>The row that holds a world y, which can lie outside the grid (below 0 or past Height).</summary>
        public int RowAt(float y)
        {
            return (int)MathF.Floor((y - OriginY) / CellSize);
        }

        /// <summary>The index of the cell that holds a point; -1 outside the grid.</summary>
        public int IndexAt(float x, float y)
        {
            return Index(ColAt(x), RowAt(y));
        }

        /// <summary>The world x of the middle of a column.</summary>
        public float CenterX(int col)
        {
            return OriginX + (col + 0.5f) * CellSize;
        }

        /// <summary>The world y of the middle of a row.</summary>
        public float CenterY(int row)
        {
            return OriginY + (row + 0.5f) * CellSize;
        }

        /// <summary>The world point at the middle of a cell index.</summary>
        public Vector2 CenterOf(int index)
        {
            return new Vector2(CenterX(ColOf(index)), CenterY(RowOf(index)));
        }

        /// <summary>Whether a cell is blocked; a cell outside the grid always is.</summary>
        public bool IsBlocked(int col, int row)
        {
            return col < 0 || row < 0 || col >= Width || row >= Height || blocked[row * Width + col];
        }

        /// <summary>Whether the cell that holds a point is blocked; outside the grid it always is.</summary>
        public bool IsBlocked(float x, float y)
        {
            return IsBlocked(ColAt(x), RowAt(y));
        }

        /// <summary>Whether a cell index is blocked.</summary>
        public bool IsBlockedIndex(int index)
        {
            return index < 0 || index >= blocked.Length || blocked[index];
        }

        /// <summary>
        /// Whether a step of the eight (0 east, 1 north, 2 west, 3 south, 4 north east, 5 north west, 6 south west, 7 south
        /// east) from an open cell is allowed: the cell it lands on is open and, for a diagonal, both cells beside it are
        /// too, so a unit never squeezes between two blocks that touch at a corner.
        /// </summary>
        public bool CanStep(int col, int row, int direction)
        {
            var dx = GridSteps.X[direction];
            var dy = GridSteps.Y[direction];
            if (IsBlocked(col + dx, row + dy))
            {
                return false;
            }

            return direction < 4 || (!IsBlocked(col + dx, row) && !IsBlocked(col, row + dy));
        }

        /// <summary>Blocks one cell. A cell outside the grid is left as it is.</summary>
        public void Block(int col, int row)
        {
            Set(col, row, true);
        }

        /// <summary>Opens one cell. A cell outside the grid is left as it is.</summary>
        public void Open(int col, int row)
        {
            Set(col, row, false);
        }

        /// <summary>Blocks a rectangle of cells, such as a building's footprint: cols by rows cells from a corner cell. The part outside the grid is left out.</summary>
        public void Block(int col, int row, int cols, int rows)
        {
            Fill(col, row, cols, rows, true);
        }

        /// <summary>Opens a rectangle of cells, such as the footprint of a building that died.</summary>
        public void Open(int col, int row, int cols, int rows)
        {
            Fill(col, row, cols, rows, false);
        }

        /// <summary>Blocks every cell an area covers (a building's bounds): a cell the area only touches along its edge is left.</summary>
        public void Block(Bounds area)
        {
            Cover(area, out var col, out var row, out var cols, out var rows);
            Fill(col, row, cols, rows, true);
        }

        /// <summary>Opens every cell an area covers.</summary>
        public void Open(Bounds area)
        {
            Cover(area, out var col, out var row, out var cols, out var rows);
            Fill(col, row, cols, rows, false);
        }

        /// <summary>The block of cells an area covers, from its lower left cell; cols or rows 0 when it covers none. A cell the area only touches along its edge is not covered; a cell may lie outside the grid.</summary>
        public void Cover(Bounds area, out int col, out int row, out int cols, out int rows)
        {
            col = ColAt(area.Min.X);
            row = RowAt(area.Min.Y);
            var lastCol = (int)MathF.Ceiling((area.Max.X - OriginX) / CellSize) - 1;
            var lastRow = (int)MathF.Ceiling((area.Max.Y - OriginY) / CellSize) - 1;
            cols = Math.Max(0, lastCol - col + 1);
            rows = Math.Max(0, lastRow - row + 1);
        }

        private void Fill(int col, int row, int cols, int rows, bool value)
        {
            for (var r = Math.Max(row, 0); r < Math.Min(row + rows, Height); r++)
            {
                for (var c = Math.Max(col, 0); c < Math.Min(col + cols, Width); c++)
                {
                    Set(c, r, value);
                }
            }
        }

        private void Set(int col, int row, bool value)
        {
            if (col < 0 || row < 0 || col >= Width || row >= Height)
            {
                return;
            }

            var index = row * Width + col;
            if (blocked[index] == value)
            {
                return;
            }

            blocked[index] = value;
            blockedCount += value ? 1 : -1;
            Version++;
        }

        // The cells from a lower edge to cover an upper one. The length over the cell size rounds up, then the answer is
        // checked in the grid's own sums, never by a margin: a length that float fuzz makes a hair over a whole number of
        // cells (a bound far from 0) loses the cell that is not needed, and a strip of any width past the last edge keeps
        // its cell. shortcut: a corner given a float step off the cell edge, as a literal such as 2048.6616 for a sum that
        // rounds to 2048.6615, still takes the extra cell.
        private static int CellsAcross(float min, float max, float cellSize)
        {
            if (!(cellSize > 0f))
            {
                throw new ArgumentException("a cell needs a size above 0", nameof(cellSize));
            }

            var cells = (int)MathF.Ceiling((max - min) / cellSize);
            while (cells > 1 && min + (cells - 1) * cellSize >= max)
            {
                cells--;
            }

            while (cells > 0 && min + cells * cellSize < max)
            {
                cells++;
            }

            return cells;
        }
    }
}

namespace Moonwell.Engine
{
    /// <summary>The eight steps of a grid, straight ones first (east, north, west, south), then the diagonals (north east, north west, south west, south east). The order fixes which of equal ways a unit takes.</summary>
    internal static class GridSteps
    {
        internal static readonly int[] X = { 1, 0, -1, 0, 1, -1, -1, 1 };
        internal static readonly int[] Y = { 0, 1, 0, -1, 1, 1, -1, -1 };
    }
}
