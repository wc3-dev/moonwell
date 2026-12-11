using System.ComponentModel;
using Moonwell.Engine;

namespace Moonwell
{
    public static partial class Terrain
    {
        /// <summary>The map's starting pathing; null until InstallStartingPathing, which the build calls when the map class sets KeepPathing.</summary>
        private static StartingGrid? starting;

        /// <summary>Gives the package the map's starting pathing, which the build writes: the cells across and up, and their text.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void InstallStartingPathing(int columns, int rows, string cells)
        {
            starting = new StartingGrid(columns, rows, Grid.Left, Grid.Bottom, cells);
        }

        /// <summary>
        /// What the map's pathing file, <c>war3map.wpm</c>, allowed before the game started: the ground, cliffs, water and the
        /// doodads and bridges World Editor placed, and no tree, building, unit or change made in the game. It is the map's own
        /// file, kept by the build when the map class sets <c>KeepPathing</c> (its cost is there), so it needs no game call and says
        /// the same on every machine; <c>IsWalkable</c> and the others ask the game for the pathing as it is now. Each read fails with
        /// an <c>InvalidOperationException</c> when the map keeps none. A point outside the map reads the edge.
        /// </summary>
        public static class StartingPathing
        {
            /// <summary>Whether units could walk at a point, as the map's pathing file says.</summary>
            [LocalSafe]
            public static bool IsWalkable(float x, float y)
            {
                return (Kept.Flags(x, y) & PathingGrid.Walkable) != 0;
            }

            /// <summary>Whether units could walk at a point, as <c>IsWalkable(x, y)</c>.</summary>
            [LocalSafe]
            public static bool IsWalkable(Vector2 point)
            {
                return IsWalkable(point.X, point.Y);
            }

            /// <summary>Whether flying units could fly at a point, as the map's pathing file says.</summary>
            [LocalSafe]
            public static bool IsFlyable(float x, float y)
            {
                return (Kept.Flags(x, y) & PathingGrid.Flyable) != 0;
            }

            /// <summary>Whether flying units could fly at a point, as <c>IsFlyable(x, y)</c>.</summary>
            [LocalSafe]
            public static bool IsFlyable(Vector2 point)
            {
                return IsFlyable(point.X, point.Y);
            }

            /// <summary>Whether a building could be built at a point, as the map's pathing file says: the ground a map can offer to build on before the game.</summary>
            [LocalSafe]
            public static bool IsBuildable(float x, float y)
            {
                return (Kept.Flags(x, y) & PathingGrid.Buildable) != 0;
            }

            /// <summary>Whether a building could be built at a point, as <c>IsBuildable(x, y)</c>.</summary>
            [LocalSafe]
            public static bool IsBuildable(Vector2 point)
            {
                return IsBuildable(point.X, point.Y);
            }

            /// <summary>Whether a point was water, where ships can float, as the map's pathing file says.</summary>
            [LocalSafe]
            public static bool IsWater(float x, float y)
            {
                return (Kept.Flags(x, y) & PathingGrid.Water) != 0;
            }

            /// <summary>Whether a point was water, as <c>IsWater(x, y)</c>.</summary>
            [LocalSafe]
            public static bool IsWater(Vector2 point)
            {
                return IsWater(point.X, point.Y);
            }

            private static StartingGrid Kept
            {
                get
                {
                    return starting ?? throw new System.InvalidOperationException("Terrain.StartingPathing: the map keeps no starting pathing; set KeepPathing = true in the map class");
                }
            }
        }
    }
}
