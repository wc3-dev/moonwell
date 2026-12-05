using System.Collections.Generic;
using System.Text;

namespace Moonwell.Testing
{
    /// <summary>
    /// Long routes for timing the path search (backlog J173: one route down a lane about 5,000 across took 84 ms in the
    /// game). A host installs the world once with Setup, then times Route; the route comes back as its points, so a change
    /// to the search can be checked to give the same routes. The ground is a flat 6,144 square from (-3072, -3072), playable
    /// from -3000 to 3000, with a wall two cells thick at x 0 to 64 from y -512 to the top edge, which only the third route meets.
    /// The big ground (SetupBig) is 32,768 across, playable from -16000 to 16000 (J206): a hall of 8 by 8 cells at (6000, 0),
    /// another at (6000, 8000) behind a wall at x 0 to 64 from y 6016 to 9984, a closed box 10 cells wide round (6000, -4000),
    /// a closed area 128 cells wide round (6000, -10000) with a hall in its middle, and a wall across the whole area at y 13056.
    /// The lanes ground (SetupLanes) is a map's four bases in one terrain, with their lanes' searches to each hall (J225).
    /// Not a case: PathSpeedTests in Moonwell.Lua.Tests times it in Lua and in .NET.
    /// </summary>
    public static class PathMeasure
    {
        /// <summary>The routes measured, each from x1, y1 to x2, y2 for a collision size.</summary>
        private static readonly float[][] Routes =
        {
            new[] { 31f, -2500f, -1000f, 2500f, -1000f },
            new[] { 31f, -2500f, -2500f, 2500f, 500f },
            new[] { 31f, -2500f, 0f, 2500f, 0f },
            new[] { 48f, -2500f, -2600f, 2500f, -2600f },
        };

        /// <summary>The routes measured on the big ground, as Routes.</summary>
        private static readonly float[][] BigRoutes =
        {
            new[] { 31f, -6000f, 400f, 6000f, 400f },
            new[] { 31f, -6000f, 0f, 6000f, 0f },
            new[] { 31f, -4000f, 8000f, 6000f, 8400f },
            new[] { 31f, -4000f, 8000f, 6000f, 8000f },
            new[] { 31f, 5400f, 0f, 6000f, 0f },
            new[] { 31f, -6000f, -4000f, 6000f, -4000f },
            new[] { 31f, -4000f, -10000f, 6000f, -9000f },
            new[] { 31f, -4000f, -10000f, 6000f, -10000f },
            new[] { 31f, 0f, 12000f, 0f, 15000f },
        };

        private static FakeTerrainWorld? terrain;

        /// <summary>How many cells the item was put in since Setup: in the game each is a call to it, the cost of a cold search.</summary>
        public static int Asked => terrain!.PlaceCalls;

        /// <summary>How many routes there are.</summary>
        public static int Count => Routes.Length;

        /// <summary>What each route is, for the report.</summary>
        public static string Name(int route)
        {
            return route switch
            {
                0 => "straight 5,000 across open ground, size 31",
                1 => "slanting 5,831 across open ground, size 31",
                2 => "5,000 round the end of a wall 3,500 long, size 31",
                _ => "straight 5,000 across open ground, size 48",
            };
        }

        /// <summary>How many routes there are on the big ground.</summary>
        public static int BigCount => BigRoutes.Length;

        /// <summary>What each route on the big ground is, for the report.</summary>
        public static string BigName(int route)
        {
            return route switch
            {
                0 => "open target 12,000 away",
                1 => "hall 12,000 away",
                2 => "open target 10,000 away, round a wall 4,000 long",
                3 => "hall 10,000 away, round a wall 4,000 long",
                4 => "hall 600 away",
                5 => "cut off in a closed box 10 cells wide, 12,000 away",
                6 => "cut off in a closed area 128 cells wide, 10,000 away",
                7 => "hall cut off in a closed area 128 cells wide, 10,000 away",
                _ => "cut off by a wall across the whole map, 3,000 away",
            };
        }

        /// <summary>Installs a fresh world with the big ground.</summary>
        public static void SetupBig()
        {
            FakeWorld.Install();
            terrain = new FakeTerrainWorld { AreaMinX = -16000f, AreaMinY = -16000f, AreaMaxX = 16000f, AreaMaxY = 16000f };
            const int corners = 257;
            var text = new StringBuilder();
            for (var k = 0; k < corners * corners; k++)
            {
                text.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(terrain, corners, corners, -16384f, -16384f, text.ToString());
            terrain.Occupied = (x, y) => x >= 5872f && x < 6128f && (Near(y, 0f) || Near(y, 8000f) || Near(y, -10000f));
            for (var row = 188; row < 312; row++)
            {
                terrain.Block(16f, row * 32f + 16f, FakeTerrainWorld.NoWalk);
                terrain.Block(48f, row * 32f + 16f, FakeTerrainWorld.NoWalk);
            }

            Box(187, -125, 5);
            Box(187, -313, 64);
            for (var col = -501; col <= 500; col++)
            {
                terrain.Block(col * 32f + 16f, 13072f, FakeTerrainWorld.NoWalk);
            }

            Paths.Install(new FakePathingWorld(terrain));
        }

        // Whether a y is within a hall's half of its middle.
        private static bool Near(float y, float middle)
        {
            return y >= middle - 128f && y < middle + 128f;
        }

        // Blocks a closed square of cells a distance from a middle one.
        private static void Box(int col, int row, int half)
        {
            for (var k = -half; k <= half; k++)
            {
                terrain!.Block((col + k) * 32f + 16f, (row - half) * 32f + 16f, FakeTerrainWorld.NoWalk);
                terrain!.Block((col + k) * 32f + 16f, (row + half) * 32f + 16f, FakeTerrainWorld.NoWalk);
                terrain!.Block((col - half) * 32f + 16f, (row + k) * 32f + 16f, FakeTerrainWorld.NoWalk);
                terrain!.Block((col + half) * 32f + 16f, (row + k) * 32f + 16f, FakeTerrainWorld.NoWalk);
            }
        }

        /// <summary>Finds a route on the big ground and gives it as Route does, and its length in tenths as a whole number.</summary>
        public static string BigRoute(int route)
        {
            var path = Find(BigRoutes[route]);
            return Text(path) + " " + (int)(path.Length * 10f);
        }

        /// <summary>The lanes ground's searches (J225): the stretches of 12 lanes with a stop 2,560 short of each hall, then without.</summary>
        private static readonly List<float[]> LaneRoutes = new List<float[]>();

        /// <summary>How many searches with the stops the lanes ground has; the rest are without.</summary>
        public static int LaneStopCount { get; private set; }

        /// <summary>How many searches the lanes ground has.</summary>
        public static int LaneCount => LaneRoutes.Count;

        /// <summary>What each of the lanes ground's searches is, for the report.</summary>
        public static string LaneName(int route)
        {
            var r = LaneRoutes[route];
            return (route < LaneStopCount ? "stops " : "whole ") + (int)r[1] + "," + (int)r[2] + " to " + (int)r[3] + "," + (int)r[4];
        }

        /// <summary>
        /// Installs a fresh world with the lanes ground (J225), as a map's four bases in one terrain: open ground 12,000 across,
        /// a base at the middle of each side 5,120 from the centre, each a hall 512 square and, 640 toward each other base, a
        /// barracks 384 square with a tower 128 square either side of where its wave comes out, 320 past it. Each base's
        /// lane round each corner and through the middle goes from there to the corner, a stop 2,560 short of the other hall,
        /// and that hall, a search each; then the same without the stop. Square footprints; the map's own ground had cliffs.
        /// </summary>
        public static void SetupLanes()
        {
            FakeWorld.Install();
            terrain = new FakeTerrainWorld { AreaMinX = -6000f, AreaMinY = -6000f, AreaMaxX = 6000f, AreaMaxY = 6000f };
            const int corners = 97;
            var text = new StringBuilder();
            for (var k = 0; k < corners * corners; k++)
            {
                text.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(terrain, corners, corners, -6144f, -6144f, text.ToString());
            var squares = new List<float[]>();
            LaneRoutes.Clear();
            var whole = new List<float[]>();
            for (var side = 0; side < 4; side++)
            {
                var spotX = WayX(side) * 5120f;
                var spotY = WayY(side) * 5120f;
                squares.Add(new[] { spotX, spotY, 256f });
                foreach (var other in new[] { side + 1, side + 3, side + 2 })
                {
                    var placeX = spotX + WayX(other) * 640f;
                    var placeY = spotY + WayY(other) * 640f;
                    squares.Add(new[] { placeX, placeY, 192f });
                    var spawnX = placeX + WayX(other) * 320f;
                    var spawnY = placeY + WayY(other) * 320f;
                    squares.Add(new[] { spawnX + WayX(other + 1) * 192f, spawnY + WayY(other + 1) * 192f, 64f });
                    squares.Add(new[] { spawnX - WayX(other + 1) * 192f, spawnY - WayY(other + 1) * 192f, 64f });
                    var hallX = WayX(other) * 5120f;
                    var hallY = WayY(other) * 5120f;
                    var stopX = hallX + WayX(side) * 2560f;
                    var stopY = hallY + WayY(side) * 2560f;
                    var fromX = spawnX;
                    var fromY = spawnY;
                    if (other != side + 2)
                    {
                        var cornerX = (WayX(side) + WayX(other)) * 5120f;
                        var cornerY = (WayY(side) + WayY(other)) * 5120f;
                        LaneRoutes.Add(new[] { 32f, fromX, fromY, cornerX, cornerY });
                        whole.Add(new[] { 32f, fromX, fromY, cornerX, cornerY });
                        fromX = cornerX;
                        fromY = cornerY;
                    }

                    LaneRoutes.Add(new[] { 32f, fromX, fromY, stopX, stopY });
                    LaneRoutes.Add(new[] { 32f, stopX, stopY, hallX, hallY });
                    whole.Add(new[] { 32f, fromX, fromY, hallX, hallY });
                }
            }

            LaneStopCount = LaneRoutes.Count;
            LaneRoutes.AddRange(whole);
            terrain.Occupied = (x, y) =>
            {
                foreach (var square in squares)
                {
                    if (x >= square[0] - square[2] && x < square[0] + square[2] && y >= square[1] - square[2] && y < square[1] + square[2])
                    {
                        return true;
                    }
                }

                return false;
            };
            Paths.Install(new FakePathingWorld(terrain));
        }

        // The way to a side, 0 north, 1 east, 2 south, 3 west, and on round.
        private static float WayX(int side)
        {
            side %= 4;
            return side == 1 ? 1f : side == 3 ? -1f : 0f;
        }

        private static float WayY(int side)
        {
            side %= 4;
            return side == 0 ? 1f : side == 2 ? -1f : 0f;
        }

        /// <summary>Finds one of the lanes ground's searches and gives it as BigRoute does, and how many cells it asked the item about.</summary>
        public static string LaneRoute(int route)
        {
            var asked = Asked;
            var path = Find(LaneRoutes[route]);
            return Text(path) + " " + (int)(path.Length * 10f) + " asked " + (Asked - asked);
        }

        /// <summary>Installs a fresh world with the ground; the cells' item answers start empty, as at a map's first search.</summary>
        public static void Setup()
        {
            FakeWorld.Install();
            terrain = new FakeTerrainWorld { AreaMinX = -3000f, AreaMinY = -3000f, AreaMaxX = 3000f, AreaMaxY = 3000f };
            const int corners = 49;
            var text = new StringBuilder();
            for (var k = 0; k < corners * corners; k++)
            {
                text.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(terrain, corners, corners, -3072f, -3072f, text.ToString());
            for (var row = -16; row <= 93; row++)
            {
                terrain.Block(16f, row * 32f + 16f, FakeTerrainWorld.NoWalk);
                terrain.Block(48f, row * 32f + 16f, FakeTerrainWorld.NoWalk);
            }

            Paths.Install(new FakePathingWorld(terrain));
        }

        /// <summary>Finds a route and gives its points as whole numbers, "x,y" with spaces between, and whether it reaches.</summary>
        public static string Route(int route)
        {
            return Text(Find(Routes[route]));
        }

        // Whether a route reaches, and its points as whole numbers.
        private static string Text(Moonwell.Route path)
        {
            var text = new StringBuilder(path.Reaches ? "reaches" : "short");
            foreach (var point in path.Points)
            {
                text.Append(' ').Append((int)point.X).Append(',').Append((int)point.Y);
            }

            return text.ToString();
        }

        private static Moonwell.Route Find(float[] r)
        {
            return Paths.FindPath(r[0], r[1], r[2], r[3], r[4]);
        }
    }
}
