using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>
    /// Grids for timing Grid2D and FlowField (J536): a serpentine maze, whose one way through takes every corridor, and an
    /// arena with scattered blocks, which has many ways. A host makes a grid with SetupSerpentine or SetupArena, then times
    /// Build, Walk and the WouldBlock calls; each gives a short text so .NET and Lua can be checked to answer alike.
    /// Not a case: FlowSpeedTests in Moonwell.Lua.Tests times it in Lua and in .NET.
    /// </summary>
    public static class FlowMeasure
    {
        private static Grid2D? grid;
        private static FlowField? field;
        private static int size;

        /// <summary>A serpentine maze of size by size cells: corridors in the even rows, a wall in each odd row but the last with a gap at one end, at the right then the left.</summary>
        public static Grid2D Serpentine(int size)
        {
            var maze = Grid2D.Empty(0.0f, 0.0f, size, size, 64.0f);
            for (var row = 1; row < size - 1; row += 2)
            {
                var gap = (row / 2) % 2 == 0 ? size - 1 : 0;
                for (var col = 0; col < size; col++)
                {
                    if (col != gap)
                    {
                        maze.Block(col, row);
                    }
                }
            }

            return maze;
        }

        /// <summary>A size by size arena with about one cell in eight blocked, by a fixed sequence, the corners and their cells left open.</summary>
        public static Grid2D Arena(int size)
        {
            var open = Grid2D.Empty(0.0f, 0.0f, size, size, 64.0f);
            var seed = 12345;
            for (var i = 0; i < size * size / 8; i++)
            {
                seed = (seed * 1103 + 12345) % 1000003;
                var col = seed % size;
                var row = (seed / size) % size;
                if (col + row > 2 && col + row < 2 * size - 5)
                {
                    open.Block(col, row);
                }
            }

            return open;
        }

        /// <summary>Makes a size by size serpentine maze.</summary>
        public static void SetupSerpentine(int cells)
        {
            size = cells;
            grid = Serpentine(cells);
            field = null;
        }

        /// <summary>Makes a size by size arena.</summary>
        public static void SetupArena(int cells)
        {
            size = cells;
            grid = Arena(cells);
            field = null;
        }

        /// <summary>Builds the field to the far corner; gives the distance from the near one.</summary>
        public static string Build()
        {
            field = FlowField.To(grid!, size - 1, size - 1);
            return "distance " + field.Distance(0);
        }

        /// <summary>Builds a field through three waypoints (a corner, the middle, the far corner); gives the distance of each leg from the near corner.</summary>
        public static string BuildLegs()
        {
            var legs = FlowField.Through(grid!, new[] { grid!.Index(size - 1, 0), grid.Index(size / 2, size / 2), grid.Index(size - 1, size - 1) });
            return "legs " + legs.Legs + " " + legs.Distance(0, 0) + " " + legs.Distance(grid.Index(size - 1, 0), 1);
        }

        /// <summary>Walks a creep from the near corner to the goal following Next; gives how many steps it took.</summary>
        public static string Walk()
        {
            var cell = 0;
            var steps = 0;
            while (field!.Next(cell) >= 0)
            {
                cell = field.Next(cell);
                steps++;
            }

            return "steps " + steps;
        }

        /// <summary>Asks WouldBlock of a footprint off the creep's way (the answer needs no search) 100 times; gives how many it refused.</summary>
        public static string BlockFar()
        {
            var refused = 0;
            for (var i = 0; i < 100; i++)
            {
                if (field!.WouldBlock(size - 3, 1 + i % 3, 2, 2, 0))
                {
                    refused++;
                }
            }

            return "refused " + refused;
        }

        /// <summary>Asks WouldBlock of a footprint on the creep's way, which another way avoids (the arena: a search), once; gives the answer.</summary>
        public static string BlockOnWay()
        {
            var cell = 0;
            for (var i = 0; i < size / 2 && field!.Next(cell) >= 0; i++)
            {
                cell = field.Next(cell);
            }

            return "refused " + field!.WouldBlock(grid!.ColOf(cell), grid.RowOf(cell), 1, 1, 0);
        }

        /// <summary>Asks WouldBlock of a footprint that closes the maze (the serpentine's first corridor), once: the search covers all it can reach; gives the answer.</summary>
        public static string BlockClosing()
        {
            return "refused " + field!.WouldBlock(size / 2, 0, 1, 1, 0);
        }
    }
}
