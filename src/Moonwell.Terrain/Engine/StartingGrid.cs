using System;

namespace Moonwell.Engine
{
    /// <summary>
    /// The map's starting pathing, from the text the build wrote when the map class sets <c>KeepPathing</c>: a cell of 32 by 32 is four
    /// bits (walkable 1, flyable 2, buildable 4, water 8), the cells row by row from the grid's first corner, and every three cells are
    /// two characters, the low six bits of their 12 first, in <c>HeightGrid</c>'s alphabet. It is what the map's file says before any
    /// building, tree, bridge or change made in the game; <c>Terrain.IsWalkable</c> and the others read the game's own.
    /// </summary>
    internal sealed class StartingGrid
    {
        /// <summary>The width of a cell.</summary>
        private const float CellSize = 32f;

        /// <summary>The cells' text.</summary>
        private readonly string cells;

        /// <summary>The cells across.</summary>
        private readonly int columns;

        /// <summary>The cells up.</summary>
        private readonly int rows;

        /// <summary>The x of the first cell's lower left.</summary>
        private readonly float left;

        /// <summary>The y of the first cell's lower left.</summary>
        private readonly float bottom;

        /// <summary>Makes the grid from its text. Throws ArgumentException when the text is not two characters for every three cells.</summary>
        internal StartingGrid(int columns, int rows, float left, float bottom, string cells)
        {
            if (columns < 1 || rows < 1 || cells.Length != (columns * rows + 2) / 3 * 2)
            {
                throw new ArgumentException("A pathing of " + columns + " by " + rows + " cells is " + (columns * rows + 2) / 3 * 2 + " characters, not " + cells.Length);
            }

            this.cells = cells;
            this.columns = columns;
            this.rows = rows;
            this.left = left;
            this.bottom = bottom;
        }

        /// <summary>The four bits of the cell that holds a point; a point outside the grid reads the edge.</summary>
        internal int Flags(float x, float y)
        {
            var across = (x - left) / CellSize;
            if (!(across > 0f))
            {
                across = 0f;
            }

            if (across > columns - 1)
            {
                across = columns - 1;
            }

            var up = (y - bottom) / CellSize;
            if (!(up > 0f))
            {
                up = 0f;
            }

            if (up > rows - 1)
            {
                up = rows - 1;
            }

            var cell = Slots.Whole(up) * columns + Slots.Whole(across);
            var at = cell / 3 * 2;
            var value = HeightGrid.Value(cells[at]) | (HeightGrid.Value(cells[at + 1]) << 6);
            return (value >> (cell % 3 * 4)) & 15;
        }
    }
}
