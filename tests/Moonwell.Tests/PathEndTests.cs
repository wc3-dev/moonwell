using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell.Tests;

/// <summary>
/// Where a path ends (J206), against every cell the square can get to, found one after another: at the target when that is
/// one of them, else in one of those nearest it. On PathBandTests' mazes, up to so full of blocked cells that many targets
/// are blocked or closed in, for each square from one cell to four.
/// </summary>
public class PathEndTests
{
    private const int Mazes = 120;
    private const int RoutesPerMaze = 12;

    [Fact]
    public void A_path_ends_at_its_target_or_in_the_reachable_cell_nearest_it_on_random_mazes()
    {
        var reached = 0;
        var blocked = 0;
        var cutOff = 0;
        for (var seed = 1; seed <= Mazes; seed++)
        {
            var random = new Random(seed);
            PathBandTests.Maze(random, seed % 2 == 0 ? 0.14 : 0.45);
            for (var k = 0; k < RoutesPerMaze; k++)
            {
                var cells = 1 + random.Next(4);
                var fromX = PathBandTests.Coordinate(random);
                var fromY = PathBandTests.Coordinate(random);

                // Some targets lie outside the playable area.
                var outside = random.Next(8) == 0 ? 1200f : 0f;
                var toX = PathBandTests.Coordinate(random) + outside;
                var toY = PathBandTests.Coordinate(random);
                var where = $"seed {seed}, route {k}: {cells} cells from {fromX},{fromY} to {toX},{toY}";
                var start = (Cells.Of(fromX), Cells.Of(fromY));
                var goal = (Cells.Of(toX), Cells.Of(toY));
                var ground = Ground(start, cells);

                var route = Search.Find(cells, Movement.Ground, fromX, fromY, toX, toY);

                var last = route.Points[route.Points.Count - 1];
                var end = (Cells.Of(last.X), Cells.Of(last.Y));
                Assert.True(ground.Contains(goal) == route.Reaches, $"{where}: reaches {route.Reaches}");
                Assert.True(ground.Contains(end), $"{where}: ends on other ground, at {last}");
                if (route.Reaches)
                {
                    Assert.True(last == new Vector2(toX, toY), $"{where}: ends at {last}");
                    reached++;
                    continue;
                }

                var nearest = double.MaxValue;
                foreach (var cell in ground)
                {
                    nearest = Math.Min(nearest, Distance(cell, toX, toY));
                }

                Assert.True(Distance(end, toX, toY) <= nearest + 0.01, $"{where}: ends {Distance(end, toX, toY)} from the target, not {nearest}, at {last}");
                if (Fits(goal, cells))
                {
                    cutOff++;
                }
                else
                {
                    blocked++;
                }
            }
        }

        // Enough of each kind, or the comparison shows little.
        Assert.True(reached >= 200 && blocked >= 200 && cutOff >= 50, $"{reached} reached, {blocked} blocked, {cutOff} cut off");
    }

    // Every cell the square gets to from one, by steps through cells' sides: a step across a corner needs both cells beside it.
    private static HashSet<(int Col, int Row)> Ground((int Col, int Row) start, int cells)
    {
        var ground = new HashSet<(int Col, int Row)> { start };
        var left = new Queue<(int Col, int Row)>();
        left.Enqueue(start);
        while (left.Count > 0)
        {
            var (col, row) = left.Dequeue();
            foreach (var next in new[] { (col + 1, row), (col - 1, row), (col, row + 1), (col, row - 1) })
            {
                if (!ground.Contains(next) && Fits(next, cells))
                {
                    ground.Add(next);
                    left.Enqueue(next);
                }
            }
        }

        return ground;
    }

    private static bool Fits((int Col, int Row) at, int cells)
    {
        for (var i = 0; i < cells; i++)
        {
            for (var j = 0; j < cells; j++)
            {
                if (!Cells.Open(at.Col - cells / 2 + i, at.Row - cells / 2 + j, Movement.Ground))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static double Distance((int Col, int Row) cell, float x, float y)
    {
        var dx = Cells.Middle(cell.Col) - (double)x;
        var dy = Cells.Middle(cell.Row) - (double)y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
