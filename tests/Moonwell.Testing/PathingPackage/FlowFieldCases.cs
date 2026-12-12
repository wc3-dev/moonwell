namespace Moonwell.Testing
{
    /// <summary>Cases for J536: Grid2D and FlowField in the pathing package, on small grids whose fields are worked out by hand, and on a game's pathing in a simulation.</summary>
    public static class FlowFieldCases
    {
        private const int S = FlowField.StraightCost;
        private const int D = FlowField.DiagonalCost;

        /// <summary>A grid maps points to cells and back, takes blocks as cells, footprints and bounds, and counts what is blocked.</summary>
        public static void GridBasics(FakeWorld world)
        {
            var grid = Grid2D.Empty(-128.0f, 64.0f, 4, 3, 64.0f);
            Expect.Equal(12, grid.Count, "cells");
            Expect.Equal(0, grid.ColAt(-128.0f), "left edge is column 0");
            Expect.Equal(3, grid.ColAt(127.9f), "just inside the right edge");
            Expect.Equal(-1, grid.ColAt(-128.1f), "left of the grid is below 0");
            Expect.Equal(2, grid.RowAt(200.0f), "row of y 200");
            Expect.Near(-96.0f, grid.CenterX(0), "column 0's middle");
            Expect.Near(96.0f, grid.CenterY(0), "row 0's middle");
            Expect.Equal(5, grid.IndexAt(-60.0f, 150.0f), "the index of column 1, row 1 is row * 4 + col");
            Expect.Equal(-1, grid.IndexAt(500.0f, 100.0f), "no index outside");
            Expect.True(grid.IsBlocked(-1, 0), "outside is blocked");
            Expect.True(grid.IsBlocked(4, 0), "past the right is blocked");
            Expect.True(!grid.IsBlocked(0, 0), "a new grid is open");
            grid.Block(1, 1);
            Expect.True(grid.IsBlocked(1, 1), "blocked");
            Expect.True(grid.IsBlocked(-60.0f, 150.0f), "blocked by point");
            Expect.Equal(1, grid.BlockedCount, "one blocked");
            grid.Block(1, 1);
            Expect.Equal(1, grid.BlockedCount, "blocking again counts once");
            var version = grid.Version;
            grid.Block(1, 1);
            Expect.Equal(version, grid.Version, "a block that changes nothing does not move the version");
            grid.Open(1, 1);
            Expect.Equal(0, grid.BlockedCount, "opened");
            grid.Block(2, 1, 5, 5);
            Expect.Equal(4, grid.BlockedCount, "a footprint is cut at the grid's edge: columns 2 and 3, rows 1 and 2");
            grid.Open(2, 1, 1, 2);
            Expect.Equal(2, grid.BlockedCount, "a footprint opened");
            // 64 by 64 of bounds exactly on a cell covers that cell and no neighbour.
            grid.Block(Bounds.FromCorners(new Vector2(-128.0f, 64.0f), new Vector2(0.0f, 128.0f)));
            Expect.True(grid.IsBlocked(0, 0) && grid.IsBlocked(1, 0), "bounds cover two cells along x");
            Expect.True(!grid.IsBlocked(2, 0), "and not the one the edge touches");
            Expect.True(!grid.IsBlocked(0, 1), "or the row above");
            // Empty over bounds covers all of them: a strip past a whole cell takes one more, an exact multiple takes none.
            var exact = Grid2D.Empty(Bounds.FromCorners(new Vector2(0.0f, 0.0f), new Vector2(128.0f, 64.0f)), 64.0f);
            Expect.Equal(2, exact.Width, "128 across is exactly 2 cells");
            Expect.Equal(1, exact.Height, "64 up is exactly 1 cell");
            var strip = Grid2D.Empty(Bounds.FromCorners(new Vector2(0.0f, 0.0f), new Vector2(64.005f, 64.0f)), 64.0f);
            Expect.Equal(2, strip.Width, "a strip of 0.005 past one cell needs a second");
            Expect.True(strip.IndexAt(64.002f, 32.0f) >= 0, "a point in the strip is inside the grid");
            // Far from 0 a float sum of whole cells is a hair over: the grid must not take a cell more for it.
            var far = 1952.6615f;
            var fuzzy = Grid2D.Empty(Bounds.FromCorners(new Vector2(far, 0.0f), new Vector2(far + 4 * 32.0f, 32.0f)), 32.0f);
            Expect.Equal(4, fuzzy.Width, "four cells of 32 from a bound far from 0");
            Expect.True(fuzzy.IndexAt(far + 127.0f, 16.0f) >= 0, "and the last of them covers its edge");
        }

        /// <summary>On open ground the field is the octile distance, a unit steps diagonally first, and the goal has no step.</summary>
        public static void OpenGround(FakeWorld world)
        {
            var grid = Grid2D.Empty(0.0f, 0.0f, 5, 5, 64.0f);
            var field = FlowField.To(grid, 4, 4);
            Expect.Equal(0, field.Distance(grid.Index(4, 4)), "the goal");
            Expect.Equal(4 * D, field.Distance(grid.Index(0, 0)), "four diagonal steps");
            Expect.Equal(4 * S, field.Distance(grid.Index(0, 4)), "four straight steps");
            Expect.Equal(2 * D + S, field.Distance(grid.Index(1, 2)), "two diagonals and a straight");
            Expect.Equal(grid.Index(1, 1), field.Next(grid.Index(0, 0)), "diagonal toward the goal");
            Expect.Equal(-1, field.Next(grid.Index(4, 4)), "no step in the goal");
            Expect.Equal(-1, field.Next(-3), "no step outside");
            Expect.Equal(-1, field.Distance(99), "no distance outside");
            Expect.Equal(4, field.Step(grid.Index(0, 0)), "north east");
            Expect.Equal(0, field.Step(grid.Index(2, 4)), "east");
            Expect.True(field.Reaches(grid.Index(0, 0)), "reaches");
            Expect.Near(4.0f * 64.0f * D / S, field.Length(grid.Index(0, 0)), "length in world units");
            var direction = field.Direction(10.0f, 10.0f);
            Expect.Near(0.7071f, direction.X, "direction x");
            Expect.Near(0.7071f, direction.Y, "direction y");
            var none = field.Direction(4.0f * 64.0f + 10.0f, 4.0f * 64.0f + 10.0f);
            Expect.True(none.X == 0.0f && none.Y == 0.0f, "no direction in the goal");
        }

        /// <summary>A diagonal step needs both cells beside it open: two blocks touching at a corner are not squeezed through.</summary>
        public static void DiagonalCornerRule(FakeWorld world)
        {
            var closed = Grid2D.Empty(0.0f, 0.0f, 2, 2, 64.0f);
            closed.Block(1, 0);
            closed.Block(0, 1);
            var field = FlowField.To(closed, 1, 1);
            Expect.Equal(-1, field.Distance(closed.Index(0, 0)), "two blocks touching at a corner shut the way");
            Expect.True(!field.Reaches(closed.Index(0, 0)), "and it does not reach");

            var one = Grid2D.Empty(0.0f, 0.0f, 2, 2, 64.0f);
            one.Block(1, 0);
            var around = FlowField.To(one, 1, 1);
            Expect.Equal(2 * S, around.Distance(one.Index(0, 0)), "round the open side: two straight steps, not the diagonal");
            Expect.True(!one.CanStep(0, 0, 4), "the diagonal is refused with one side blocked");
            Expect.True(!one.CanStep(0, 1, 7), "and from the other side");
            Expect.True(one.CanStep(0, 0, 1), "a straight step is allowed");
            Expect.True(!one.CanStep(0, 0, 0), "into a block is not");
        }

        /// <summary>A field to several goals leads each cell to the nearest; a blocked goal reaches nothing.</summary>
        public static void SeveralGoals(FakeWorld world)
        {
            var grid = Grid2D.Empty(0.0f, 0.0f, 7, 1, 64.0f);
            var field = FlowField.To(grid, new[] { grid.Index(0, 0), grid.Index(6, 0) });
            Expect.Equal(S, field.Distance(grid.Index(1, 0)), "next to the left goal");
            Expect.Equal(3 * S, field.Distance(grid.Index(3, 0)), "the middle is three from either");
            Expect.Equal(grid.Index(4, 0), field.Next(grid.Index(3, 0)), "the middle is as far from both: east comes before west");
            Expect.Equal(grid.Index(6, 0), field.Next(grid.Index(5, 0)), "the right side leads right");
            Expect.Equal(grid.Index(0, 0), field.Next(grid.Index(1, 0)), "the left side leads left");
            grid.Block(0, 0);
            var shut = FlowField.To(grid, 0, 0);
            Expect.True(!shut.Reaches(grid.Index(3, 0)), "a blocked goal reaches nothing");
            Expect.True(!FlowField.To(grid, -5).Reaches(grid.Index(3, 0)), "a goal outside the grid reaches nothing");
        }

        /// <summary>Of equal ways the step is the first of east, north, west, south, then the diagonals; and two fields built alike are the same.</summary>
        public static void TiesAndSameField(FakeWorld world)
        {
            var grid = Grid2D.Empty(0.0f, 0.0f, 5, 5, 64.0f);
            grid.Block(2, 2);
            var first = FlowField.To(grid, 4, 2);
            var second = FlowField.To(grid, 4, 2);
            for (var cell = 0; cell < grid.Count; cell++)
            {
                Expect.Equal(first.Next(cell), second.Next(cell), "the same step in cell " + cell);
                Expect.Equal(first.Distance(cell), second.Distance(cell), "the same distance in cell " + cell);
            }

            // From (0, 2) round the block at (2, 2): up and over, or down and under, the same length. Of the two diagonals north east comes first.
            Expect.Equal(grid.Index(1, 3), first.Next(grid.Index(0, 2)), "north east before south east");
            Expect.Equal(2 * D + 2 * S, first.Distance(grid.Index(0, 2)), "two diagonals and two straights round the block");
        }

        /// <summary>Through waypoints a unit visits each in order, whichever way it started, and Advance moves it to the next leg.</summary>
        public static void Waypoints(FakeWorld world)
        {
            var grid = Grid2D.Empty(0.0f, 0.0f, 7, 5, 64.0f);
            var field = FlowField.Through(grid, new[] { grid.Index(3, 4), grid.Index(6, 0) });
            Expect.Equal(2, field.Legs, "two legs");
            Expect.True(field.Reaches(grid.Index(0, 2)), "reaches through both");
            var cell = grid.Index(0, 2);
            var leg = 0;
            var visited = false;
            var steps = 0;
            while (field.Next(cell, leg) >= 0 || leg < field.Legs - 1)
            {
                var next = field.Next(cell, leg);
                if (next >= 0)
                {
                    cell = next;
                }

                leg = field.Advance(cell, leg);
                if (cell == grid.Index(3, 4))
                {
                    visited = true;
                    Expect.Equal(1, leg, "on waypoint 1 the unit is on leg 1");
                }

                steps++;
                Expect.True(steps < 100, "the walk ends");
            }

            Expect.True(visited, "the walk went through the waypoint");
            Expect.Equal(grid.Index(6, 0), cell, "and ended in the goal");
            Expect.Equal(0, field.Advance(grid.Index(1, 1), 0), "off the waypoint, the leg stays");
            Expect.Equal(1, field.Advance(grid.Index(6, 0), 1), "at the last leg it stays");
            // The waypoint is off the straight way, so the way through is longer than the direct one.
            var expected = FlowField.To(grid, 3, 4).Distance(grid.Index(0, 2)) + FlowField.To(grid, 6, 0).Distance(grid.Index(3, 4));
            Expect.True(expected > FlowField.To(grid, 6, 0).Distance(grid.Index(0, 2)), "the way through is longer than the direct one");
            Expect.Equal(expected, field.Distance(grid.Index(0, 2), 0) + field.Distance(grid.Index(3, 4), 1), "each leg's field gives its stretch");
        }

        /// <summary>A waypoint that cannot be reached, or cannot be left for the goal, makes the whole path unreachable.</summary>
        public static void WaypointCutOff(FakeWorld world)
        {
            var grid = Grid2D.Empty(0.0f, 0.0f, 5, 3, 64.0f);
            for (var row = 0; row < 3; row++)
            {
                grid.Block(2, row);
            }

            var cut = FlowField.Through(grid, new[] { grid.Index(1, 1), grid.Index(4, 1) });
            Expect.True(!cut.Reaches(grid.Index(0, 1)), "the wall between the waypoint and the goal");
            Expect.Equal(S, cut.Distance(grid.Index(0, 1), 0), "but the first leg's field is there");
            Expect.True(!cut.Reaches(grid.Index(3, 1), 0), "from beyond the wall the waypoint is out of reach");
            Expect.True(cut.Reaches(grid.Index(4, 1), 1), "in the goal cell on the last leg");
            // A waypoint outside the grid reaches nothing, as a last goal does; it is no error.
            var line = Grid2D.Empty(0.0f, 0.0f, 3, 1, 64.0f);
            var lost = FlowField.Through(line, new[] { 3, 1 });
            Expect.True(!lost.Reaches(0), "no path through a waypoint outside the grid");
            Expect.True(!lost.Reaches(0, 0), "not from the first leg");
            Expect.True(lost.Reaches(1, 1), "the last leg on its own still leads to its goal");
            Expect.True(!lost.Reaches(2, 0), "nor from another cell");
            Expect.Equal(FlowField.None, lost.Distance(0, 0), "the first leg has no goal");
            Expect.Equal(0, lost.Advance(0, 0), "a unit stays on a leg whose waypoint cannot be reached");
            Expect.True(lost.WouldBlock(2, 0, 1, 1, 0), "a path that was never there is blocked");
            Expect.True(!FlowField.To(line, 3).Reaches(0), "as an invalid last goal");
        }

        /// <summary>WouldBlock: a footprint far from the way is allowed, one on the only gap closes the maze, one on one of two ways is allowed, and the grid is not touched.</summary>
        public static void WouldBlockCases(FakeWorld world)
        {
            // A wall in column 3 with gaps at rows 1 and 5; a creep from (0, 3) to (6, 3).
            var grid = Grid2D.Empty(0.0f, 0.0f, 7, 7, 64.0f);
            for (var row = 0; row < 7; row++)
            {
                if (row != 1 && row != 5)
                {
                    grid.Block(3, row);
                }
            }

            var field = FlowField.To(grid, 6, 3);
            var from = grid.Index(0, 3);
            Expect.True(field.Reaches(from), "the maze is open");
            var version = grid.Version;
            Expect.True(!field.WouldBlock(5, 5, 1, 1, from), "a footprint nowhere near");
            Expect.True(!field.WouldBlock(3, 5, 1, 1, from), "the other gap blocked: the first is still open");
            Expect.True(!field.WouldBlock(3, 1, 1, 1, from), "or this one");
            Expect.Equal(version, grid.Version, "the grid was not changed");
            // Close one gap in the grid, then the other would close the maze.
            grid.Block(3, 5);
            var narrowed = FlowField.To(grid, 6, 3);
            Expect.True(narrowed.WouldBlock(3, 1, 1, 1, from), "the last gap closes the maze");
            Expect.True(narrowed.WouldBlock(2, 0, 2, 3, from), "a footprint over the gap, a cell wider");
            Expect.True(!narrowed.WouldBlock(0, 5, 2, 2, from), "a footprint off the way, in a dead end");
            Expect.True(narrowed.WouldBlock(6, 3, 1, 1, from), "the goal covered");
            Expect.True(narrowed.WouldBlock(0, 3, 1, 1, from), "the start covered");
            Expect.True(!narrowed.WouldBlock(Bounds.FromCorners(new Vector2(0.0f, 0.0f), new Vector2(64.0f, 64.0f)), from), "bounds as cells");
            Expect.True(!narrowed.IsStale, "not stale yet");
            grid.Block(5, 0);
            Expect.True(narrowed.IsStale, "stale after the grid changed");
            Expect.True(narrowed.WouldBlock(3, 1, 1, 1, from), "a stale field is still answered, by search");
            Expect.True(!narrowed.WouldBlock(5, 6, 1, 1, from), "and allowed where it is");
            // A goal that was blocked when the field was made and is open again: the stale field still finds it.
            var reopened = Grid2D.Empty(0.0f, 0.0f, 3, 2, 64.0f);
            reopened.Block(2, 0);
            var old = FlowField.To(reopened, 2);
            reopened.Open(2, 0);
            Expect.True(!old.WouldBlock(1, 1, 1, 1, 0), "a footprint that leaves a straight path to the reopened goal");
            Expect.True(!FlowField.To(reopened, 2).WouldBlock(1, 1, 1, 1, 0), "as a fresh field says");
            Expect.True(old.WouldBlock(1, 0, 1, 2, 0), "a footprint across the grid still closes it");
        }

        /// <summary>WouldBlock through waypoints checks every leg: closing the way from waypoint 1 to the goal closes the maze.</summary>
        public static void WouldBlockWaypoints(FakeWorld world)
        {
            var grid = Grid2D.Empty(0.0f, 0.0f, 9, 3, 64.0f);
            for (var row = 0; row < 3; row++)
            {
                if (row != 1)
                {
                    grid.Block(6, row);
                }
            }

            var field = FlowField.Through(grid, new[] { grid.Index(3, 0), grid.Index(8, 1) });
            var from = grid.Index(0, 2);
            Expect.True(field.Reaches(from), "reaches");
            Expect.True(!field.WouldBlock(1, 2, 1, 1, from), "a footprint beside the way");
            Expect.True(field.WouldBlock(6, 1, 1, 1, from), "the gap on the second leg");
            Expect.True(field.WouldBlock(3, 0, 1, 1, from), "the waypoint itself");
            Expect.True(field.WouldBlock(6, 1, 1, 1, grid.Index(3, 0), 1), "from the waypoint on leg 1 the gap closes it too");
        }

        /// <summary>A grid from the game's pathing: a cell is blocked when any 32 cell in it is, and a building placed later is blocked in with Block.</summary>
        public static void FromGamePathing(FakeWorld world)
        {
            var sim = Simulation.Start();
            var ground = sim.InstallPathing();
            ground.Block(64.0f, 64.0f, 95.0f, 95.0f);
            ground.Block(192.0f, 0.0f, 223.0f, 31.0f);
            var area = Bounds.FromCorners(new Vector2(0.0f, 0.0f), new Vector2(256.0f, 256.0f));
            var grid = Grid2D.FromPathing(area);
            Expect.Equal(4, grid.Width, "256 across at 64");
            Expect.Equal(4, grid.Height, "256 high at 64");
            Expect.Near(64.0f, grid.CellSize, "the default cell size");
            Expect.True(grid.IsBlocked(1, 1), "the block in the middle of cell (1,1) blocks it");
            Expect.True(grid.IsBlocked(3, 0), "a block on a quarter of the cell blocks it");
            Expect.Equal(2, grid.BlockedCount, "and nothing else");
            var field = FlowField.To(grid, 3, 3);
            Expect.True(field.Reaches(grid.Index(0, 0)), "the open ground reaches");
            var wide = Grid2D.FromPathing(area, 128.0f);
            Expect.Equal(2, wide.Width, "128 cells, two across");
            Expect.Equal(2, wide.BlockedCount, "both blocks fall in a cell");
            var odd = Grid2D.FromPathing(Bounds.FromCorners(new Vector2(0.0f, 0.0f), new Vector2(200.0f, 100.0f)));
            Expect.Equal(4, odd.Width, "an area not a whole number of cells gets the cells that cover it");
            Expect.Equal(2, odd.Height, "also in height");
        }

        /// <summary>The example of the guide: a creep follows the field to the goal, and a building that would close the maze is refused.</summary>
        public static void CreepAndBuilding(FakeWorld world)
        {
            var grid = Grid2D.Empty(0.0f, 0.0f, 8, 8, 64.0f);
            // A wall of towers across column 4 from row 0 to 6, the gap at row 7.
            grid.Block(4, 0, 1, 7);
            var field = FlowField.To(grid, 7, 0);
            var x = grid.CenterX(0);
            var y = grid.CenterY(0);
            var steps = 0;
            while (field.Next(grid.IndexAt(x, y)) >= 0 && steps < 100)
            {
                var way = field.Direction(x, y);
                var next = field.Next(grid.IndexAt(x, y));
                x = grid.CenterX(grid.ColOf(next));
                y = grid.CenterY(grid.RowOf(next));
                Expect.True(way.X * way.X + way.Y * way.Y > 0.99f, "a unit vector");
                steps++;
            }

            Expect.Equal(grid.Index(7, 0), grid.IndexAt(x, y), "the creep reached the goal");
            Expect.Equal(16, steps, "seven steps up to the gap, one in, one out, seven down");
            Expect.True(field.WouldBlock(4, 7, 1, 1, grid.Index(0, 0)), "a tower in the gap is refused");
            Expect.True(!field.WouldBlock(1, 1, 2, 2, grid.Index(0, 0)), "a tower on the open side is allowed");
            Expect.True(!field.WouldBlock(6, 3, 2, 2, grid.Index(0, 0)), "and past the wall");
        }

        /// <summary>A serpentine maze of 128 by 128 cells builds, the one way through it is long, and a plug in it closes it.</summary>
        public static void BigSerpentine(FakeWorld world)
        {
            var grid = FlowMeasure.Serpentine(128);
            var field = FlowField.To(grid, 127, 127);
            Expect.True(field.Reaches(grid.Index(0, 0)), "the maze is open");
            Expect.True(field.Distance(grid.Index(0, 0)) > 7000 * S, "and long");
            Expect.True(field.WouldBlock(10, 0, 1, 1, grid.Index(0, 0)), "a plug in the first run closes it");
            Expect.True(!field.WouldBlock(10, 1, 1, 1, grid.Index(0, 0)), "a plug in the wall's own cell is allowed");
        }
    }
}
