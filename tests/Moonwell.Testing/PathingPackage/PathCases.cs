using System;
using System.Collections.Generic;
using System.Text;
using Moonwell.Engine;

namespace Moonwell.Testing
{
    /// <summary>
    /// Cases for the pathing package (decisions 243 to 246) on a flat grid of 36 by 36 cells from (-576, -576), whose
    /// playable area (the terrain fake's) is x -512 to 512 and y -256 to 256: cell columns -16 to 15 and rows -8 to 7.
    /// </summary>
    public static class PathCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        // A flat grid of corners by corners from (left, left): 10 by 10 from -576 unless a case needs more.
        private static FakePathingWorld Setup(FakeTerrainWorld terrain, int corners = 10, float left = -576f)
        {
            var text = new StringBuilder();
            for (var k = 0; k < corners * corners; k++)
            {
                text.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(terrain, corners, corners, left, left, text.ToString());
            var fake = new FakePathingWorld(terrain);
            Paths.Install(fake);
            return fake;
        }

        // Blocks walking in the cells of columns from..to and rows from..to.
        private static void Wall(FakeTerrainWorld terrain, int colFrom, int colTo, int rowFrom, int rowTo, int flags)
        {
            for (var col = colFrom; col <= colTo; col++)
            {
                for (var row = rowFrom; row <= rowTo; row++)
                {
                    terrain.Block(col * 32f + 16f, row * 32f + 16f, flags);
                }
            }
        }

        // A wall two cells thick at x 0 to 64 across the whole playable height, with a gap at rows 0 and 1 (y 0 to 64).
        private static void Gap64(FakeTerrainWorld terrain)
        {
            Wall(terrain, 0, 1, -8, -1, FakeTerrainWorld.NoWalk);
            Wall(terrain, 0, 1, 2, 7, FakeTerrainWorld.NoWalk);
        }

        /// <summary>A collision size's square, as probe 11-09 measured it: below 16 one cell, to 31 two, to 47 three, then four.</summary>
        public static void Squares(FakeWorld world)
        {
            Expect.Equal(1, Cells.Across(0f), "0");
            Expect.Equal(1, Cells.Across(15f), "15");
            Expect.Equal(2, Cells.Across(16f), "16");
            Expect.Equal(2, Cells.Across(31f), "31");
            Expect.Equal(3, Cells.Across(32f), "32");
            Expect.Equal(3, Cells.Across(47f), "47");
            Expect.Equal(4, Cells.Across(48f), "48");
            Expect.Equal(4, Cells.Across(144f), "144");
        }

        /// <summary>Fit and nearest spot ask the helper of the size's square and the movement; a flier asks the terrain.</summary>
        public static void FitAsksTheGame(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            var fake = Setup(terrain);
            Gap64(terrain);
            Expect.True(Paths.CanStand(31f, -200f, 0f), "open ground");
            Expect.Equal(2, fake.LastCells, "a 31 asks the two-cell helper");
            Expect.True(!Paths.CanStand(40f, 32f, 100f), "in the wall");
            Expect.Equal(3, fake.LastCells, "a 40 asks the three-cell helper");
            Expect.True(Paths.CanStand(40f, 32f, 100f, Movement.Amphibious), "an amphibious one floats in it, as the wall's cells float");
            Expect.True(fake.LastMovement == Movement.Amphibious, "with its movement");
            var spot = Paths.NearestSpot(8f, 40f, 100f);
            Expect.True(spot == new Vector2(80f, 112f), "pushed to the nearest free cell's middle, " + spot);
            var tries = fake.Tries;
            Expect.True(Paths.CanStand(31f, 32f, 100f, Movement.Fly), "a flier stands over a wall");
            Expect.Equal(tries, fake.Tries, "a flier asks no helper");
        }

        /// <summary>On open ground the path is the straight line, its length the distance.</summary>
        public static void Open(FakeWorld world)
        {
            Setup(new FakeTerrainWorld());
            var path = Paths.FindPath(31f, -300f, -100f, 300f, 100f);
            Expect.True(path.Reaches, "reaches");
            Expect.Equal(2, path.Points.Count, "start and end");
            Expect.True(path.Points[1] == new Vector2(300f, 100f), "ends at the target");
            Expect.Near(new Vector2(-300f, -100f).DistanceTo(new Vector2(300f, 100f)), path.Length, "length");
        }

        /// <summary>A gap 64 wide lets a 31 straight through and stops a 32, whose path ends at the reachable cell nearest the target.</summary>
        public static void GapBySize(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            Gap64(terrain);
            var small = Paths.FindPath(31f, -200f, 40f, 200f, 40f);
            Expect.True(small.Reaches, "a 31 goes through");
            Expect.Near(400f, small.Length, "straight through");
            var large = Paths.FindPath(32f, -200f, 40f, 200f, 40f);
            Expect.True(!large.Reaches, "a 32 does not");
            var end = large.Points[large.Points.Count - 1];
            Expect.True(end == new Vector2(-48f, 48f), "it ends against the wall, nearest the target: " + end);
        }

        /// <summary>A wall with ground round its ends is walked round; every leg is clear and the path is longer than the line.</summary>
        public static void AroundAWall(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            Wall(terrain, 0, 1, -4, 3, FakeTerrainWorld.NoWalk);
            var path = Paths.FindPath(31f, -200f, 0f, 200f, 0f);
            Expect.True(path.Reaches, "reaches");
            Expect.True(path.Points.Count > 2, "it turns");
            Expect.True(path.Length > 400f && path.Length < 600f, "longer than the line, not far: " + path.Length);
            foreach (var point in path.Points)
            {
                Expect.True(point.X < 0f || point.X >= 64f || point.Y >= 128f || point.Y < -128f, "no point in the wall: " + point);
            }
        }

        /// <summary>A diagonal row of cells touching at corners, across the whole area, cannot be crossed, even by one cell.</summary>
        public static void NoCornerCutting(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            for (var k = -8; k <= 7; k++)
            {
                Wall(terrain, k, k, k, k, FakeTerrainWorld.NoWalk);
            }

            Expect.True(!Paths.FindPath(8f, -64f, 64f, 64f, -64f).Reaches, "a size 8 cannot pass between the corners");
            Expect.True(Paths.FindPath(8f, -64f, 64f, -200f, 200f).Reaches, "on its own side it goes anywhere");
        }

        /// <summary>A target no square can stand on does not reach; one outside the playable area neither.</summary>
        public static void TargetBlocked(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            Wall(terrain, 0, 1, -2, 1, FakeTerrainWorld.NoWalk);
            Expect.True(!Paths.FindPath(31f, -200f, 0f, 32f, 0f).Reaches, "inside the wall");
            Expect.True(!Paths.FindPath(31f, -200f, 0f, 2000f, 0f).Reaches, "outside the area");
            var far = Paths.FindPath(31f, -200f, 0f, -200f, 131088f);
            Expect.True(!far.Reaches, "past what a cell's key holds, where row 4096 would share a key with an open cell");
            Expect.True(far.Points[far.Points.Count - 1].Y <= 256f, "it ends on the map");
        }

        /// <summary>Destructables and buildings come from the item trick, asked once a cell; Refresh asks again.</summary>
        public static void ItemsAndRefresh(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            var blocked = true;
            terrain.Occupied = (x, y) => blocked && x >= 0f && x < 64f;
            Expect.True(!Paths.FindPath(31f, -200f, 0f, 200f, 0f).Reaches, "the trees wall it off");
            var asked = terrain.PlaceCalls;
            Expect.True(asked > 0, "the item was asked");
            Expect.True(!Paths.FindPath(31f, -200f, 0f, 200f, 0f).Reaches, "the same again");
            Expect.Equal(asked, terrain.PlaceCalls, "no cell asked twice");
            blocked = false;
            Expect.True(!Paths.FindPath(31f, -200f, 0f, 200f, 0f).Reaches, "kept until a refresh");
            Paths.Refresh(Bounds.FromCorners(new Vector2(0f, -600f), new Vector2(63f, 600f)));
            Expect.True(Paths.FindPath(31f, -200f, 0f, 200f, 0f).Reaches, "open after the refresh");
        }

        /// <summary>Across a strip of water the whole area high: ground stops, amphibious crosses, float keeps to the water, fly goes straight.</summary>
        public static void Movements(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            Wall(terrain, -16, -1, -8, 7, FakeTerrainWorld.NoFloat);
            Wall(terrain, 4, 15, -8, 7, FakeTerrainWorld.NoFloat);
            Wall(terrain, 0, 3, -8, 7, FakeTerrainWorld.NoWalk);
            Expect.True(!Paths.FindPath(31f, -200f, 0f, 200f, 0f).Reaches, "ground stops at the water");
            Expect.True(Paths.FindPath(31f, -200f, 0f, 200f, 0f, Movement.Amphibious).Reaches, "amphibious crosses");
            Expect.True(Paths.FindPath(31f, 64f, -200f, 64f, 200f, Movement.Float).Reaches, "a ship along the strip");
            Expect.True(!Paths.FindPath(31f, 64f, 0f, -200f, 0f, Movement.Float).Reaches, "a ship not onto land");
            var fly = Paths.FindPath(31f, -200f, 0f, 200f, 0f, Movement.Fly);
            Expect.True(fly.Reaches && fly.Points.Count == 2, "a flier straight over");
        }

        /// <summary>Spots for a group: the point first, then cells around it, no two squares overlapping, none on a unit.</summary>
        public static void Spots(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            var fake = Setup(terrain);
            var spots = Paths.Spots(31f, 0f, 0f, 5);
            Expect.Equal(5, spots.Count, "five");
            Expect.True(spots[0] == new Vector2(0f, 0f), "the point first");
            for (var a = 0; a < spots.Count; a++)
            {
                for (var b = a + 1; b < spots.Count; b++)
                {
                    var apart = Math.Abs(Cells.Of(spots[a].X) - Cells.Of(spots[b].X)) >= 2 || Math.Abs(Cells.Of(spots[a].Y) - Cells.Of(spots[b].Y)) >= 2;
                    Expect.True(apart, "squares apart: " + spots[a] + " " + spots[b]);
                }
            }

            fake.Stand(31f, 0f, 0f);
            Expect.True(Paths.Spots(31f, 0f, 0f, 1)[0] != new Vector2(0f, 0f), "not on a standing unit");
        }

        /// <summary>A blocked cell has the deaths near it watched, and a death the game reports opens the way without a Refresh (decision 247).</summary>
        public static void GameDeaths(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            var fake = Setup(terrain);
            var blocked = true;
            terrain.Occupied = (x, y) => blocked && x >= 0f && x < 64f;
            Expect.True(!Paths.FindPath(31f, -200f, 0f, 200f, 0f).Reaches, "the trees wall it off");
            Expect.True(fake.Watched.Count > 0, "the deaths near the blocked cells are watched");
            Expect.True(fake.Watched[0].X >= 0f && fake.Watched[0].X < 64f, "at a blocked cell: " + fake.Watched[0]);
            blocked = false;
            for (var y = -256f; y <= 256f; y += 512f)
            {
                fake.Changed!(32f, y);
            }

            Expect.True(Paths.FindPath(31f, -200f, 0f, 200f, 0f).Reaches, "open after the deaths");
        }

        /// <summary>Moonwell's own destructable changes and the buildings it takes in and forgets drop the cells round them (decision 247).</summary>
        public static void MoonwellChanges(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            var fake = Setup(terrain);
            Expect.True(Paths.FindPath(8f, -400f, 0f, 400f, 0f).Reaches, "open ground, every cell on the way asked");
            var asked = terrain.PlaceCalls;
            var scope = new TestScope("scope", new List<string>());
            var tree = Destructable.Create(ObjectTypes.FourCC("LTlt"), 0f, 0f, scope);
            Expect.True(Paths.FindPath(8f, -400f, 0f, 400f, 0f).Reaches, "again");
            Expect.True(terrain.PlaceCalls > asked, "a made destructable drops the cells round it");
            asked = terrain.PlaceCalls;
            tree.Kill();
            Paths.FindPath(8f, -400f, 0f, 400f, 0f);
            Expect.True(terrain.PlaceCalls > asked, "a killed one too");
            fake.AllBuildings = true;
            asked = terrain.PlaceCalls;
            var building = Unit.Create(Footman, Player.Get(0), 0f, 0f, Game.Instance);
            Paths.FindPath(8f, -400f, 0f, 400f, 0f);
            Expect.True(terrain.PlaceCalls > asked, "a building taken in drops the cells round it");
            fake.AllBuildings = false;
            asked = terrain.PlaceCalls;
            building.Remove();
            Paths.FindPath(8f, -400f, 0f, 400f, 0f);
            Expect.True(terrain.PlaceCalls > asked, "and again when it goes");
        }

        /// <summary>A wall straight across the area stops walkers until its scope ends; a slanting one, whose cells touch at corners, stops them too; fliers cross both (decision 245).</summary>
        public static void Walls(FakeWorld world)
        {
            Setup(new FakeTerrainWorld());
            var scope = new TestScope("wall", new List<string>());
            Paths.Wall(0f, -300f, 0f, 300f, scope);
            Expect.True(!Terrain.IsWalkable(16f, 100f), "the wall's cells are not walkable");
            Expect.True(Terrain.IsWalkable(48f, 100f), "the cell beside it is");
            Expect.True(!Paths.FindPath(8f, -200f, 0f, 200f, 0f).Reaches, "a walker cannot cross");
            Expect.True(!Paths.FindPath(8f, -200f, 0f, 200f, 0f, Movement.Float).Reaches, "a ship cannot either");
            Expect.True(Paths.FindPath(8f, -200f, 0f, 200f, 0f, Movement.Fly).Reaches, "a flier crosses");
            scope.End();
            Expect.True(Paths.FindPath(8f, -200f, 0f, 200f, 0f).Reaches, "open once the scope ends");
            var slant = new TestScope("slant", new List<string>());
            Paths.Wall(-300f, -300f, 300f, 300f, slant);
            Expect.True(!Paths.FindPath(8f, -200f, 100f, 200f, -100f).Reaches, "a slanting wall stops a size 8");
            Expect.True(Paths.FindPath(8f, -200f, 100f, -300f, 200f).Reaches, "on its own side it goes anywhere");
            slant.End();
            var shallow = new TestScope("shallow", new List<string>());
            Paths.Wall(-440f, -100f, 520f, 50f, shallow);
            Expect.True(Paths.FindPath(8f, 0f, -200f, 0f, 200f).Reaches, "a shallow slant short of the west edge leaves a way round");
            shallow.End();
            var across = new TestScope("across", new List<string>());
            Paths.Wall(-520f, -100f, 520f, 50f, across);
            Expect.True(!Paths.FindPath(8f, 0f, -200f, 0f, 200f).Reaches, "the same slant across the area has no gap");
        }

        /// <summary>A target closed in a box far across a large area is found cut off by the walk from it (J206), without the search going over the whole area, and the route ends outside the box.</summary>
        public static void CutOffIsQuick(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld { AreaMinX = -2048f, AreaMinY = -2048f, AreaMaxX = 2048f, AreaMaxY = 2048f };
            Setup(terrain, 33, -2048f);
            Wall(terrain, 40, 49, 40, 40, FakeTerrainWorld.NoWalk);
            Wall(terrain, 40, 49, 49, 49, FakeTerrainWorld.NoWalk);
            Wall(terrain, 40, 40, 41, 48, FakeTerrainWorld.NoWalk);
            Wall(terrain, 49, 49, 41, 48, FakeTerrainWorld.NoWalk);
            var route = Paths.FindPath(31f, -1900f, -1900f, 1424f, 1424f);
            Expect.True(!route.Reaches, "the box is closed");
            Expect.True(terrain.PlaceCalls < 4000, "far fewer cells asked than the area's 16,384: " + terrain.PlaceCalls);
            var end = route.Points[route.Points.Count - 1];
            Expect.True(end.DistanceTo(new Vector2(1424f, 1424f)) < 300f, "it ends by the box: " + end);
            Expect.True(Paths.FindPath(31f, -1900f, -1900f, 1900f, 1900f).Reaches, "a target outside the box is reached");
        }

        // An area 4,096 across whose only ground is a lane 640 wide: down the west side from the top, round the corner, and
        // east along the bottom, about 6,700 from its start at (-1728, 1900) to the hall's middle at (1664, -1728). The hall
        // takes 8 by 8 cells, columns 48 to 55 and rows -58 to -51.
        private static FakeTerrainWorld LaneToHall()
        {
            var terrain = new FakeTerrainWorld { AreaMinX = -2048f, AreaMinY = -2048f, AreaMaxX = 2048f, AreaMaxY = 2048f };
            Setup(terrain, 33, -2048f);
            Wall(terrain, -44, -44, -44, 63, FakeTerrainWorld.NoWalk);
            Wall(terrain, -44, 63, -44, -44, FakeTerrainWorld.NoWalk);
            terrain.Occupied = (x, y) => x >= 1536f && x < 1792f && y >= -1856f && y < -1600f;
            return terrain;
        }

        /// <summary>A target nothing can stand on, such as a hall, far down a lane with a corner, gives the route to the ground beside it, as an open target there gives one to it, for each square (J206).</summary>
        public static void FarBlocked(FakeWorld world)
        {
            LaneToHall();
            var hall = new Vector2(1664f, -1728f);
            for (var cells = 1; cells <= 4; cells++)
            {
                var size = cells * 16f - 8f;
                Expect.True(Paths.FindPath(size, -1728f, 1900f, 1400f, -1728f).Reaches, "open ground before the hall, size " + size);
                var route = Paths.FindPath(size, -1728f, 1900f, hall.X, hall.Y);
                Expect.True(!route.Reaches, "nothing stands on the hall, size " + size);
                var end = route.Points[route.Points.Count - 1];
                Expect.True(end.DistanceTo(hall) < 180f, "it ends beside the hall, size " + size + ": " + end);
            }
        }

        /// <summary>A target nothing can stand on close by, such as a hall, gives the route to the ground nearest it, on the side it comes from when several sides are as near, with few cells asked (J206).</summary>
        public static void NearBlocked(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            terrain.Occupied = (x, y) => x >= -128f && x < 128f && y >= -128f && y < 128f;
            var west = Paths.FindPath(8f, -400f, 0f, 0f, 0f);
            var end = west.Points[west.Points.Count - 1];
            Expect.True(!west.Reaches && end.X == -144f && Math.Abs(end.Y) == 16f, "from the west it ends on the west side: " + end);
            Expect.True(terrain.PlaceCalls < 400, "few cells asked: " + terrain.PlaceCalls);
            var east = Paths.FindPath(8f, 400f, 0f, 0f, 0f);
            end = east.Points[east.Points.Count - 1];
            Expect.True(end.X == 144f && Math.Abs(end.Y) == 16f, "from the east on the east side: " + end);
            Expect.True(Paths.FindPath(8f, 400f, 0f, 150f, 0f).Reaches, "the ground beside it is reached");
        }

        /// <summary>A target far off and cut off gives the route to the reachable ground nearest it: one in a small closed box, and one in an area too big to go over cell by cell, for which only the edges and the way there are asked (J206).</summary>
        public static void FarCutOff(FakeWorld world)
        {
            var terrain = LaneToHall();
            Wall(terrain, 40, 45, -56, -56, FakeTerrainWorld.NoWalk);
            Wall(terrain, 40, 45, -51, -51, FakeTerrainWorld.NoWalk);
            Wall(terrain, 40, 40, -55, -52, FakeTerrainWorld.NoWalk);
            Wall(terrain, 45, 45, -55, -52, FakeTerrainWorld.NoWalk);
            var box = new Vector2(1376f, -1712f);
            var route = Paths.FindPath(8f, -1728f, 1900f, box.X, box.Y);
            Expect.True(!route.Reaches, "the box is closed");
            var end = route.Points[route.Points.Count - 1];
            Expect.True(end.DistanceTo(box) < 140f, "it ends beside the box: " + end);

            terrain = LaneToHall();
            var inner = Paths.FindPath(8f, -1728f, 1900f, 0f, 1000f);
            Expect.True(!inner.Reaches, "the lane's wall is closed");
            end = inner.Points[inner.Points.Count - 1];
            Expect.True(end.X == -1424f && Math.Abs(end.Y - 1000f) < 32f, "it ends by the wall, straight across from the target: " + end);
            Expect.True(terrain.PlaceCalls < 4000, "far fewer cells asked than the area's 16,384: " + terrain.PlaceCalls);
        }

        /// <summary>A path through places goes through each in order, with no point twice in a row, and is as long as its stretches; fewer than two places fail (J207).</summary>
        public static void ThroughPlaces(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            Wall(terrain, 0, 1, -8, 3, FakeTerrainWorld.NoWalk);
            var places = new List<Vector2> { new Vector2(-400f, -200f), new Vector2(-400f, 100f), new Vector2(-400f, 100f), new Vector2(200f, -200f), new Vector2(400f, 200f) };
            var route = Paths.FindPath(31f, places);
            Expect.True(route.Reaches, "every place is reached");
            Expect.True(route.Points[0] == places[0] && route.Points[1] == places[1], "straight to the first corner");
            Expect.True(route.Points[route.Points.Count - 1] == places[4], "it ends at the last place");
            var corners = 0;
            for (var i = 1; i < route.Points.Count; i++)
            {
                Expect.True(route.Points[i] != route.Points[i - 1], "no point twice in a row: " + route.Points[i]);
                corners += route.Points[i] == places[3] ? 1 : 0;
            }

            Expect.Equal(1, corners, "through the place past the wall, once");
            var round = Paths.FindPath(31f, -400f, 100f, 200f, -200f);
            Expect.True(round.Points.Count > 2, "it goes round the wall");
            Expect.Near(300f + round.Length + places[3].DistanceTo(places[4]), route.Length, "as long as its stretches");

            Paths.UnitTypes("hfoog31,hgryy31");
            var footman = Paths.FindPathFor(Footman, places);
            Expect.True(footman.Reaches && footman.Points.Count == route.Points.Count && footman.Length == route.Length, "a footman's is a 31's");
            Expect.Equal(4, Paths.FindPathFor(ObjectTypes.FourCC("hgry"), places).Points.Count, "a flier goes straight from place to place");
            Expect.Throws<ArgumentException>(() => Paths.FindPath(31f, new List<Vector2> { places[0] }), "one place");
            Expect.Throws<ArgumentException>(() => Paths.FindPathFor(ObjectTypes.FourCC("hkni"), places), "a type not in the table");
        }

        /// <summary>Where a place can't be reached, the path goes to the reachable spot nearest it and on from there, and Reaches is false, whether the place is the last or not (J207).</summary>
        public static void ThroughBlocked(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            terrain.Occupied = (x, y) => x >= -128f && x < 128f && y >= -128f && y < 128f;
            var west = new Vector2(-400f, 0f);
            var hall = new Vector2(0f, 0f);
            var north = new Vector2(-400f, 200f);
            var beside = Paths.FindPath(8f, west.X, west.Y, hall.X, hall.Y);
            var stop = beside.Points[beside.Points.Count - 1];
            var route = Paths.FindPath(8f, new[] { west, hall, north });
            Expect.True(!route.Reaches, "a place between isn't reached");
            Expect.True(stop.X == -144f && route.Points[beside.Points.Count - 1] == stop, "through the ground beside the hall: " + stop);
            Expect.True(route.Points[route.Points.Count - 1] == north, "and on to the last place");
            Expect.Near(beside.Length + stop.DistanceTo(north), route.Length, "straight from there");
            var last = Paths.FindPath(8f, new[] { west, north, hall });
            Expect.True(!last.Reaches, "a lane that ends at a hall");
            Expect.True(last.Points[1] == north && last.Points[last.Points.Count - 1].DistanceTo(hall) < 180f, "ends beside it");
            var there = Paths.FindPath(8f, new[] { stop, hall });
            Expect.True(!there.Reaches && there.Points.Count == 1, "from that spot there is nowhere nearer to go");
            var back = Paths.FindPath(8f, new[] { west, hall, west });
            Expect.True(!back.Reaches, "there and back, the hall between isn't reached");
            Expect.True(back.Points[beside.Points.Count - 1] == stop && back.Points[back.Points.Count - 1] == west, "to the ground beside the hall and back");
            Expect.Near(beside.Length + stop.DistanceTo(west), back.Length, "both ways count");
        }

        /// <summary>Places that are all the same give a route of that one point, which reaches even where nothing can stand, as a route's start isn't checked (J207).</summary>
        public static void ThroughOnePlace(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            terrain.Occupied = (x, y) => x >= -128f && x < 128f && y >= -128f && y < 128f;
            var open = new Vector2(-400f, 0f);
            var route = Paths.FindPath(8f, new[] { open, open, open });
            Expect.True(route.Reaches && route.Points.Count == 1 && route.Points[0] == open && route.Length == 0f, "one point, reached, 0 long");
            var hall = new Vector2(0f, 0f);
            var blocked = Paths.FindPath(8f, new[] { hall, hall });
            Expect.True(blocked.Reaches && blocked.Points.Count == 1 && blocked.Points[0] == hall, "on the hall too");
        }

        /// <summary>A unit's own calls go by its collision size and place.</summary>
        public static void UnitCalls(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            var fake = Setup(terrain);
            Gap64(terrain);
            var unit = Unit.Create(Footman, Player.Get(0), -200f, 40f, Game.Instance);
            Expect.True(unit.CanReach(200f, 40f), "a 31 reaches through the gap");
            fake.Collisions[unit.Handle] = 32f;
            Expect.True(!unit.CanReach(200f, 40f), "a 32 does not");
            Expect.True(unit.FindPath(200f, 40f).Points[0] == new Vector2(-200f, 40f), "from where it stands");
            Expect.True(!unit.CanStand(32f, 100f), "not in the wall");
            Expect.True(unit.NearestSpot(-200f, 40f) == new Vector2(-200f, 40f), "where it stands is free: units are not in the helper's fake");
        }

        /// <summary>A unit type's size and movement come from the table the build writes, and its path is the path of that size and movement; a type not in it fails (decision 396).</summary>
        public static void UnitTypes(FakeWorld world)
        {
            var terrain = new FakeTerrainWorld();
            Setup(terrain);
            Gap64(terrain);
            Paths.UnitTypes("hfoog31,hkniy48.5,hpeaa8,xxx,f32");
            var footman = ObjectTypes.FourCC("hfoo");
            Expect.Near(31f, Paths.CollisionOf(footman), "the footman's size");
            Expect.True(Paths.MovementOf(footman) == Movement.Ground, "the footman walks");
            Expect.Near(48.5f, Paths.CollisionOf(ObjectTypes.FourCC("hkni")), "a size with a fraction");
            Expect.True(Paths.MovementOf(ObjectTypes.FourCC("hkni")) == Movement.Fly, "y flies");
            Expect.True(Paths.MovementOf(ObjectTypes.FourCC("hpea")) == Movement.Amphibious, "a is amphibious");
            Expect.True(Paths.MovementOf(ObjectTypes.FourCC("xxx,")) == Movement.Float, "an id with a comma in it, floating");
            Expect.Near(32f, Paths.CollisionOf(ObjectTypes.FourCC("xxx,")), "and its size");
            var route = Paths.FindPathFor(footman, -200f, 40f, 200f, 40f);
            var bySize = Paths.FindPath(31f, -200f, 40f, 200f, 40f);
            Expect.True(route.Reaches && route.Points.Count == bySize.Points.Count && route.Points[1] == bySize.Points[1], "a 31 goes through the gap, as by size");
            Expect.True(Paths.FindPathFor(ObjectTypes.FourCC("hkni"), -200f, 40f, 200f, 0f).Points.Count == 2, "a flier goes straight");
            Expect.Throws<ArgumentException>(() => Paths.CollisionOf(ObjectTypes.FourCC("hgry")), "a type not in the table");
            Paths.Install(new FakePathingWorld(terrain));
            Expect.Throws<ArgumentException>(() => Paths.MovementOf(footman), "a new install drops the table");
        }

        /// <summary>A unit's own fit and nearest spot leave the unit itself out; another unit, and fit by size, still count it.</summary>
        public static void UnitLeavesItselfOut(FakeWorld world)
        {
            var fake = Setup(new FakeTerrainWorld());
            var unit = Unit.Create(Footman, Player.Get(0), -200f, 40f, Game.Instance);
            fake.Stand(31f, -200f, 40f, unit.Handle);
            fake.Stand(31f, -136f, 40f);
            Expect.True(unit.CanStand(-200f, 40f), "its own place");
            Expect.True(unit.NearestSpot(-200f, 40f) == new Vector2(-200f, 40f), "its own place is its nearest spot");
            Expect.True(unit.CanStand(-232f, 40f), "a step aside, half over its own square");
            Expect.True(!Paths.CanStand(31f, -200f, 40f), "by size the unit is in the way");
            Expect.True(!unit.CanStand(-136f, 40f), "another unit is in the way");
            Expect.True(unit.NearestSpot(-136f, 40f) != new Vector2(-136f, 40f), "another unit moves its nearest spot");
        }
    }
}
