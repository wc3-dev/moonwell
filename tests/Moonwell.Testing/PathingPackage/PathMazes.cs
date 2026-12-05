using System.Text;

namespace Moonwell.Testing
{
    /// <summary>
    /// Routes on seeded mazes of blocked cells and walls, for holding .NET and Lua to the same route (J210): each host makes
    /// the same mazes, as its numbers come from a generator in whole numbers that neither host rounds, and gives each route's
    /// points exactly. The mazes are PathBandTests', a flat 2,048 square from (-1024, -1024), playable from -1000 to 1000,
    /// with up to almost half the cells blocked, so routes have many turns, many targets are blocked or cut off, and some lie
    /// outside the playable area. Not a case: PathHostTests in Moonwell.Lua.Tests runs it in Lua and in .NET.
    /// </summary>
    public static class PathMazes
    {
        /// <summary>How many mazes there are.</summary>
        public const int Count = 24;

        /// <summary>How many routes are found on each maze.</summary>
        public const int RoutesPerMaze = 12;

        private static int state;

        /// <summary>Makes a maze and finds its routes: each whether it reaches and its points, twice their coordinates as whole numbers ("x,y" with spaces between), the routes with "; " between.</summary>
        public static string Routes(int maze)
        {
            state = (maze * 7919 + 1) % 65536;
            Maze(maze % 2 == 0 ? 14 : 45);
            var text = new StringBuilder();
            for (var k = 0; k < RoutesPerMaze; k++)
            {
                var size = 8f + Next(4) * 16f;
                var fromX = Coordinate();
                var fromY = Coordinate();
                var toX = Coordinate() + (Next(8) == 0 ? 1200f : 0f);
                var toY = Coordinate();
                var route = Paths.FindPath(size, fromX, fromY, toX, toY);
                text.Append(k == 0 ? string.Empty : "; ").Append(route.Reaches ? "reaches" : "short");
                foreach (var point in route.Points)
                {
                    text.Append(' ').Append((int)(point.X * 2f)).Append(',').Append((int)(point.Y * 2f));
                }
            }

            return text.ToString();
        }

        // A fresh world with some cells blocked at random, up to a share in hundredths, and a few walls, straight or
        // slanting, each a line of blocked cells.
        private static void Maze(int most)
        {
            FakeWorld.Install();
            var terrain = new FakeTerrainWorld { AreaMinX = -1000f, AreaMinY = -1000f, AreaMaxX = 1000f, AreaMaxY = 1000f };
            const int corners = 17;
            var text = new StringBuilder();
            for (var k = 0; k < corners * corners; k++)
            {
                text.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(terrain, corners, corners, -1024f, -1024f, text.ToString());
            var density = 2 + Next(most - 1);
            for (var col = -32; col < 32; col++)
            {
                for (var row = -32; row < 32; row++)
                {
                    if (Next(100) < density)
                    {
                        terrain.Block(col * 32f + 16f, row * 32f + 16f, FakeTerrainWorld.NoWalk);
                    }
                }
            }

            var walls = 3 + Next(6);
            for (var w = 0; w < walls; w++)
            {
                var col = Next(64) - 32;
                var row = Next(64) - 32;
                var stepCol = Next(3) - 1;
                var stepRow = stepCol == 0 ? Next(2) * 2 - 1 : Next(3) - 1;
                var length = 8 + Next(30);
                for (var k = 0; k < length; k++)
                {
                    terrain.Block(col * 32f + 16f, row * 32f + 16f, FakeTerrainWorld.NoWalk);
                    col += stepCol;
                    row += stepRow;
                }
            }

            Paths.Install(new FakePathingWorld(terrain));
        }

        // A point in the playable area, not on a cell's edge.
        private static float Coordinate()
        {
            return Next(1920) - 960 + 0.5f;
        }

        // A whole number from 0 to one below a bound up to 32,768: every product stays below 2^31, so .NET's and the game's
        // 32-bit integers and desktop Lua's 64-bit ones give the same.
        private static int Next(int below)
        {
            state = (state * 25173 + 13849) % 65536;
            return state / 2 * below / 32768;
        }
    }
}
