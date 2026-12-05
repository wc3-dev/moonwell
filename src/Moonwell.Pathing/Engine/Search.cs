using System.Collections.Generic;

namespace Moonwell.Engine
{
    /// <summary>
    /// The path search: A* over the game's 32 cells for a square of some cells, eight ways, never between two cells that
    /// touch only at a corner (the game's walkers don't, probe 11-09). Units are not in it (decision 244). The cell path is
    /// then cut to its turns: a turn is kept only where the straight line past it is not clear for the square. A target that
    /// cannot be reached gives the path to the reachable cell nearest it, however far off it is (J206). A target the square
    /// cannot stand on, such as a building's middle, is searched for from both ends, which share what they find (J225). Its
    /// costs, distances and line checks are whole numbers, so .NET, desktop Lua and the game's Lua, whose floats round toward
    /// zero, choose the same cells and give the same route (J210: summed in floats, the rounding broke ties between paths
    /// that cost the same, differently in each).
    /// </summary>
    internal sealed class Search
    {
        /// <summary>The cost of a step to a cell beside, and across a corner: 99 / 70 is the square root of 2 to within 0.01%.</summary>
        private const int Straight = 70;
        private const int Diagonal = 99;

        /// <summary>How far from a target the square cannot stand on Around looks for a cell it can, in cells.</summary>
        private const int AroundRings = 16;

        private readonly Dictionary<int, bool> fits = new Dictionary<int, bool>();
        private readonly Dictionary<int, bool> open = new Dictionary<int, bool>();
        private readonly int cells;
        private readonly Movement movement;
        private readonly int startKey;

        private Search(int cells, Movement movement, int startKey)
        {
            this.cells = cells;
            this.movement = movement;
            this.startKey = startKey;
        }

        /// <summary>A path for a square of so many cells from one point to another.</summary>
        internal static Route Find(int cells, Movement movement, float fromX, float fromY, float toX, float toY)
        {
            return Find(cells, movement, fromX, fromY, toX, toY, false);
        }

        /// <summary>A path for a square of so many cells from one point to another; with walkEach, the turns found by walking every line from a turn with Clear, one after another, as before J173: the reference the band's shortcut is tested against (J181).</summary>
        internal static Route Find(int cells, Movement movement, float fromX, float fromY, float toX, float toY, bool walkEach)
        {
            var points = new List<Vector2> { new Vector2(fromX, fromY) };
            if (movement == Movement.Fly)
            {
                points.Add(new Vector2(toX, toY));
                return new Route(points, Terrain.IsFlyable(toX, toY));
            }

            var start = Cells.Key(Cells.Of(fromX), Cells.Of(fromY));
            var goal = Cells.Key(Cells.Of(toX), Cells.Of(toY));
            var search = new Search(cells, movement, start);
            search.Aim(toX, toY);
            var end = search.Run(goal, toX, toY, out var reached);
            var keys = new List<int>();
            for (var key = end; key != start; key = search.came[key])
            {
                keys.Add(key);
            }

            keys.Add(start);
            keys.Reverse();
            var last = reached ? new Vector2(toX, toY) : Middle(end);
            if (keys.Count == 1)
            {
                if (reached)
                {
                    points.Add(last);
                }

                return new Route(points, reached);
            }

            // A turn is kept at the cell before the first one the line from the last turn is not clear to (J173). The lines from
            // one turn are tested a chunk of cells at a time, the chunk doubling while they are clear, through Blocked.
            var anchor = points[0];
            var i = 2;
            var chunk = FirstChunk;
            while (i < keys.Count)
            {
                var to = System.Math.Min(i + chunk - 1, keys.Count - 1);
                var blocked = walkEach ? search.Walked(anchor, keys, last, i, to) : search.Blocked(anchor, keys, last, i, to);
                if (blocked < 0)
                {
                    i = to + 1;
                    chunk *= 2;
                    continue;
                }

                anchor = Middle(keys[blocked - 1]);
                points.Add(anchor);
                i = blocked + 1;
                chunk = FirstChunk;
            }

            points.Add(last);
            search.Straighten(points);
            return new Route(points, reached);
        }

        /// <summary>The cells of the path whose lines from a turn are first tested together.</summary>
        private const int FirstChunk = 8;

        /// <summary>The widest a band round a line is let grow before its lines are tested in parts: 4 cells.</summary>
        private const float BandCap = 128f;

        /// <summary>How far a cell Clear asks can lie from its line: a step of at most 8 each way across a corner asks the two cells beside it, and under 1.5 for the ends cut to whole units and the band's rounding.</summary>
        private const float BandMargin = 10f;

        /// <summary>
        /// The first of the path's cells from one to another whose line from the anchor is not clear (Clear), or -1 when all are.
        /// The lines all lie within the band round the line to the last of them, as wide as the farthest of their ends is from
        /// it: when every cell the band touches fits, so does every cell Clear asks on them, and they are clear without walking
        /// each (J173: walking each made a route 5,000 long about 50,000 steps). Else the cells are halved and each half tested
        /// so, down to two, which are walked.
        /// </summary>
        private int Blocked(Vector2 anchor, List<int> keys, Vector2 last, int from, int to)
        {
            var end = Point(keys, last, to);
            var width = 0f;
            for (var j = from; j <= to; j++)
            {
                var distance = FromLine(Point(keys, last, j), anchor, end);
                if (distance > width || float.IsNaN(distance))
                {
                    width = distance;
                }
            }

            // A NaN point keeps the width NaN, which fails the cap, so its lines are walked.
            if (width <= BandCap && BandFits(anchor, end, width + BandMargin))
            {
                return -1;
            }

            if (to - from < 2)
            {
                return Walked(anchor, keys, last, from, to);
            }

            var half = (from + to) / 2;
            var first = Blocked(anchor, keys, last, from, half);
            return first >= 0 ? first : Blocked(anchor, keys, last, half + 1, to);
        }

        /// <summary>The first of the path's cells from one to another whose line from the anchor is not clear, walking each line with Clear; -1 when all are.</summary>
        private int Walked(Vector2 anchor, List<int> keys, Vector2 last, int from, int to)
        {
            for (var j = from; j <= to; j++)
            {
                if (!Clear(anchor, Point(keys, last, j)))
                {
                    return j;
                }
            }

            return -1;
        }

        // The point of the path at one of its cells: the cell's middle, or for the last the route's end.
        private static Vector2 Point(List<int> keys, Vector2 last, int index)
        {
            return index == keys.Count - 1 ? last : Middle(keys[index]);
        }

        // How far a point is from the line between two others.
        private static float FromLine(Vector2 point, Vector2 a, Vector2 b)
        {
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var length = dx * dx + dy * dy;
            var t = length > 0f ? ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / length : 0f;
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            var ex = point.X - a.X - t * dx;
            var ey = point.Y - a.Y - t * dy;
            return System.MathF.Sqrt(ex * ex + ey * ey);
        }

        /// <summary>Whether the square fits in every cell that has a point within a distance of the line between two points: a column at a time, the rows from the line's lowest to its highest in the columns' reach, widened by the distance.</summary>
        private bool BandFits(Vector2 a, Vector2 b, float distance)
        {
            var left = System.Math.Min(a.X, b.X);
            var right = System.Math.Max(a.X, b.X);
            var lastCol = Cells.Of(right + distance);
            for (var col = Cells.Of(left - distance); col <= lastCol; col++)
            {
                var x0 = System.Math.Max(col * Cells.Size - distance, left);
                var x1 = System.Math.Min(col * Cells.Size + Cells.Size + distance, right);
                var y0 = a.Y;
                var y1 = b.Y;
                if (b.X != a.X)
                {
                    y0 = a.Y + (b.Y - a.Y) * (x0 - a.X) / (b.X - a.X);
                    y1 = a.Y + (b.Y - a.Y) * (x1 - a.X) / (b.X - a.X);
                }

                var lastRow = Cells.Of(System.Math.Max(y0, y1) + distance);
                for (var row = Cells.Of(System.Math.Min(y0, y1) - distance); row <= lastRow; row++)
                {
                    if (!Fits(Cells.Key(col, row)))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>The cell each cell of the path was reached from, toward the start.</summary>
        private Dictionary<int, int> came = new Dictionary<int, int>();

        // The cell the path ends in. The A* goes to the target's cell, or, when the square cannot stand there, to the cells
        // nearest the target where it can. While it goes, a walk from its goal toward the start finds out whether the two are
        // cut off from each other. When they are, or no cell near the target fits, a walk from the start gives the reachable
        // cells nearest the target, and the A* goes to those. So a target that cannot be reached costs the edges the walks go
        // along and a path to the ground nearest it, not all the ground there is (J206).
        private int Run(int goal, float toX, float toY, out bool reached)
        {
            reached = false;
            var goals = new List<int>();
            if (Fits(goal))
            {
                goals.Add(goal);
            }
            else
            {
                Around(goal, goals);
            }

            if (goals.Count > 0)
            {
                var end = Fits(goal) ? Forward(goals, true) : Both(goals);
                if (end >= 0)
                {
                    reached = end == goal;
                    return end;
                }
            }

            var walk = new EdgeWalk(this, startKey, goal);
            while (!walk.Step())
            {
            }

            // The walk is back where it met the wall between the two. The reachable cell nearest the target is beside that
            // wall, so one more time round gives it.
            goals.Clear();
            var best = int.MaxValue;
            do
            {
                walk.Follow();
                best = Nearer(walk.Key, best, goals);
            }
            while (!walk.IsRound);

            // No cell is near a target that is no number or infinitely far.
            return goals.Count == 0 ? startKey : Forward(goals, false);
        }

        /// <summary>Gives the cells nearest the target where the square fits, all that are equally near: none when there is none within AroundRings cells.</summary>
        private void Around(int goal, List<int> nearest)
        {
            var col = Cells.ColOf(goal);
            var row = Cells.RowOf(goal);
            var best = int.MaxValue;
            for (var ring = 1; ring <= AroundRings || nearest.Count > 0; ring++)
            {
                // A ring's cells are at least this far from the target, so a ring farther than the nearest found has none as
                // near. Both sides are 256 times a square of a distance: Nearer's measure is the square's 16th less the
                // target's quarters' squares over 256.
                var least = 16 * (ring * 32 - 16);
                if (nearest.Count > 0 && least * least > 4096 * best + 16 * (aimX * aimX + aimY * aimY))
                {
                    return;
                }

                for (var i = -ring; i <= ring; i++)
                {
                    var step = i == -ring || i == ring ? 1 : ring * 2;
                    for (var j = -ring; j <= ring; j += step)
                    {
                        var key = Cells.Key(col + i, row + j);
                        if (Fits(key))
                        {
                            best = Nearer(key, best, nearest);
                        }
                    }
                }
            }
        }

        /// <summary>The farthest a target's cell is counted from the middle of the map, in cells: twice the largest map's half, and near enough that Nearer's sums stay within the game's 32-bit integers.</summary>
        private const int AimReach = 1920;

        /// <summary>The target's cell, for Nearer, and how many quarters of a unit its middle lies past the target each way: aimed is false for a target that is no number or infinitely far.</summary>
        private bool aimed;
        private int aimCol;
        private int aimRow;
        private int aimX;
        private int aimY;

        // Takes the target for Nearer, cut to quarters of a unit (J210).
        private void Aim(float toX, float toY)
        {
            aimed = !float.IsNaN(toX) && !float.IsNaN(toY) && !float.IsInfinity(toX) && !float.IsInfinity(toY);
            if (aimed)
            {
                AimAt(toX, out aimCol, out aimX);
                AimAt(toY, out aimRow, out aimY);
            }
        }

        // A coordinate's cell, held within AimReach, and how many quarters of a unit the cell's middle lies past it: the
        // product by 4 is exact in every float, so its floor is the same in every host.
        private static void AimAt(float coordinate, out int cell, out int quarters)
        {
            const float reach = AimReach * Cells.Size;
            coordinate = coordinate < -reach ? -reach : coordinate > reach ? reach : coordinate;
            cell = Cells.Of(coordinate);
            quarters = 64 - ((int)System.MathF.Floor(coordinate * 4f) - cell * 128);
        }

        // Keeps a cell in a list of the cells nearest the target when it is as near as those in it, and it alone when it is
        // nearer, and gives the nearest's measure. The measure is the square of the distance in quarters of a unit, less the
        // target's quarters' squares, which are the same for every cell, over 256: with the cell n cells from the target's
        // and the target a quarters before its cell's middle, 64 n squared and n times a, both ways. It is in whole numbers, so .NET, desktop
        // Lua and the game's Lua, whose floats round toward zero, find the same cells as near (J210). No cell is near a
        // target that is no number or infinitely far.
        private int Nearer(int key, int best, List<int> nearest)
        {
            if (!aimed)
            {
                return best;
            }

            var cols = Cells.ColOf(key) - aimCol;
            var rows = Cells.RowOf(key) - aimRow;
            var distance = 64 * (cols * cols + rows * rows) + cols * aimX + rows * aimY;
            if (distance < best)
            {
                nearest.Clear();
                nearest.Add(key);
                return distance;
            }

            if (distance == best && !IsIn(key, nearest))
            {
                nearest.Add(key);
            }

            return best;
        }

        // Whether a cell is in a short list.
        private static bool IsIn(int key, List<int> keys)
        {
            for (var i = 0; i < keys.Count; i++)
            {
                if (keys[i] == key)
                {
                    return true;
                }
            }

            return false;
        }

        // The A* from the start to some cells, with a walk from the first of them that finds them cut off, or none: the
        // cell it ends in, or -1.
        private int Forward(List<int> goals, bool walk)
        {
            var star = new Star(this, Start(), goals, walk ? new EdgeWalk(this, goals[0], startKey) : null);
            while (!star.Step())
            {
            }

            came = star.Came;
            return star.End;
        }

        /// <summary>
        /// A search for a target the square can't stand on from both ends: an A* from the start to the cells beside it, and
        /// one from them back to the start, which share what they find. When a side takes a cell the other has a cost for, the
        /// two costs make a way from the start to the target; the cheapest is kept with the cell it meets at (the first found
        /// of equal ones). The search ends when that way costs no more than the higher of the two sides' least scores (cost so
        /// far and Estimate): a cheaper way would have a first cell on one side that the side has not yet taken, with the
        /// cost of that side's best way to it, and its score would be no more than the cheaper way's, as the Estimate never
        /// overestimates and falls by no more than a step costs. So the way kept is the shortest, and the path is the start's
        /// side to the cell they meet at and the target's side on from it.
        /// The side to take a cell is the one whose least score is higher, and where they are the same the sides turn. Such
        /// a target is mostly a building with others round it, and an A* toward it takes every cell that looks nearer than
        /// the way round them, which at the end of a far search is much of the ground between: on a map's lanes, a search to a
        /// hall past its barracks and towers 9,000 away took 6,283 cells from the start, and 384 from the hall; with a wall
        /// 4,000 long between, 14,725 from the start and 21,600 from the hall. A side's score rises once it meets what is in its
        /// way, and the side whose score is higher is mostly the one nearer it, with less ground to fill. So the search takes
        /// about the cells of that end alone, and not twice those of the quicker end, as taking a cell each in turn does (J225).
        /// </summary>
        private int Both(List<int> goals)
        {
            // shortcut: no bound on the cells taken beyond the quicker end's when the end nearer what is in the way is the slower, as
            // a turn each would have (twice); on the big map's wall and the lanes, none is slower. Revisit if a map's search shows one.
            var start = Start();
            var forward = new Star(this, start, goals, new EdgeWalk(this, goals[0], startKey));
            var backward = new Star(this, goals, start, new EdgeWalk(this, startKey, goals[0]));
            forward.Other = backward;
            backward.Other = forward;
            meetCost = int.MaxValue;
            meetKey = -1;
            if (IsIn(startKey, goals))
            {
                meetCost = 0;
                meetKey = startKey;
            }

            var turn = 0;
            while (true)
            {
                // A side that has taken all it can reach has no score: when no way has been met, the ends are cut off.
                var scoreForward = forward.Least();
                var scoreBackward = backward.Least();
                if (scoreForward == int.MaxValue || scoreBackward == int.MaxValue)
                {
                    if (meetCost == int.MaxValue)
                    {
                        return -1;
                    }

                    break;
                }

                if (meetCost <= (scoreForward > scoreBackward ? scoreForward : scoreBackward))
                {
                    break;
                }

                var useForward = scoreForward > scoreBackward || (scoreForward == scoreBackward && (turn++ & 1) == 0);
                if ((useForward ? forward : backward).Advance())
                {
                    return -1;
                }
            }

            // The links from the start to the meeting cell, and from it on to the cell beside the target.
            came = new Dictionary<int, int>();
            var end = meetKey;
            for (var key = meetKey; key != startKey; key = forward.Came[key])
            {
                came[key] = forward.Came[key];
            }

            for (var key = meetKey; backward.Came.TryGetValue(key, out var next); key = next)
            {
                came[next] = key;
                end = next;
            }

            return end;
        }

        /// <summary>The cost of the cheapest way Both has met so far, and the cell it meets at.</summary>
        private int meetCost;
        private int meetKey;

        // The start's cell, alone in a list.
        private List<int> Start()
        {
            return new List<int> { startKey };
        }

        /// <summary>Whether the square fits with its centre in a cell; the start's cell always does, as the unit is there.</summary>
        private bool Fits(int key)
        {
            if (key == startKey)
            {
                return true;
            }

            if (!fits.TryGetValue(key, out var fit))
            {
                fit = true;
                var col = Cells.ColOf(key) - cells / 2;
                var row = Cells.RowOf(key) - cells / 2;
                for (var i = col; i < col + cells && fit; i++)
                {
                    for (var j = row; j < row + cells && fit; j++)
                    {
                        fit = Open(Cells.Key(i, j));
                    }
                }

                fits[key] = fit;
            }

            return fit;
        }

        // Whether one cell is open, asked once a search: neighbouring squares share most of their cells.
        private bool Open(int key)
        {
            if (!open.TryGetValue(key, out var answer))
            {
                answer = Cells.Open(Cells.ColOf(key), Cells.RowOf(key), movement);
                open[key] = answer;
            }

            return answer;
        }

        /// <summary>
        /// Whether the square can go straight from one point to another: every cell its centre passes fits, checked at most
        /// every 8 along the line, and a step across a corner needs both cells beside it. Worked out in whole numbers from the
        /// points cut to whole units, so .NET, desktop Lua and the game's Lua, whose floats round toward zero, ask the same
        /// cells (J210).
        /// </summary>
        private bool Clear(Vector2 from, Vector2 to)
        {
            var fromX = Whole(from.X);
            var fromY = Whole(from.Y);
            var dx = Whole(to.X) - fromX;
            var dy = Whole(to.Y) - fromY;

            // An eighth of the way across and along together: no step goes farther than 8, nor more than 8 either way, so
            // into at most the next cell each way.
            var steps = ((dx < 0 ? -dx : dx) + (dy < 0 ? -dy : dy) + 7) / 8;
            var span = 32 * steps;
            var col = Cells.Of(fromX);
            var row = Cells.Of(fromY);

            // Where the centre is in its cell, in steps' parts of a unit: each step adds the way across and along.
            var inCol = (fromX - col * 32) * steps;
            var inRow = (fromY - row * 32) * steps;
            for (var s = 1; s <= steps; s++)
            {
                var nextCol = col;
                var nextRow = row;
                inCol += dx;
                if (inCol >= span)
                {
                    inCol -= span;
                    nextCol++;
                }
                else if (inCol < 0)
                {
                    inCol += span;
                    nextCol--;
                }

                inRow += dy;
                if (inRow >= span)
                {
                    inRow -= span;
                    nextRow++;
                }
                else if (inRow < 0)
                {
                    inRow += span;
                    nextRow--;
                }

                if (nextCol == col && nextRow == row)
                {
                    continue;
                }

                if (!Fits(Cells.Key(nextCol, nextRow)))
                {
                    return false;
                }

                if (nextCol != col && nextRow != row && (!Fits(Cells.Key(nextCol, row)) || !Fits(Cells.Key(col, nextRow))))
                {
                    return false;
                }

                col = nextCol;
                row = nextRow;
            }

            return true;
        }

        /// <summary>How far from the middle of the map Clear takes a point, in units: far past every map, and near enough that its sums stay within the game's 32-bit integers.</summary>
        private const float WholeReach = 1048576f;

        // A coordinate cut to a whole unit below it, held within WholeReach; a coordinate that is no number is held at its least.
        private static int Whole(float coordinate)
        {
            return coordinate >= WholeReach ? (int)WholeReach : coordinate > -WholeReach ? (int)System.MathF.Floor(coordinate) : -(int)WholeReach;
        }

        /// <summary>
        /// Drops each turn the turns either side of it see each other past (Clear), from the first on (J210). The turns are
        /// kept at the cell before the first one the last turn doesn't see, so where the cells bend toward a corner before
        /// they go on past it, a turn would stay that a straight line passes; which way the cells bend is the A*'s choice
        /// between paths that cost the same.
        /// </summary>
        private void Straighten(List<Vector2> points)
        {
            var k = 1;
            while (k < points.Count - 1)
            {
                if (Clear(points[k - 1], points[k + 1]))
                {
                    points.RemoveAt(k);
                }
                else
                {
                    k++;
                }
            }
        }

        /// <summary>
        /// The octile distance between two cells, which never overestimates the eight-way cost, and between cells beside each
        /// other falls by no more than the step costs, as Diagonal is no more than twice Straight (a consistent estimate, which
        /// Both's end relies on).
        /// </summary>
        private static int Estimate(int from, int to)
        {
            var dx = System.Math.Abs(Cells.ColOf(from) - Cells.ColOf(to));
            var dy = System.Math.Abs(Cells.RowOf(from) - Cells.RowOf(to));
            var low = dx < dy ? dx : dy;
            var high = dx < dy ? dy : dx;
            return low * Diagonal + (high - low) * Straight;
        }

        /// <summary>The least Estimate to any of some cells, which never overestimates the cost to the nearest.</summary>
        private static int Estimate(int from, List<int> to)
        {
            var least = Estimate(from, to[0]);
            for (var i = 1; i < to.Count; i++)
            {
                var estimate = Estimate(from, to[i]);
                if (estimate < least)
                {
                    least = estimate;
                }
            }

            return least;
        }

        private static Vector2 Middle(int key)
        {
            return new Vector2(Cells.Middle(Cells.ColOf(key)), Cells.Middle(Cells.RowOf(key)));
        }

        /// <summary>
        /// An A* from some cells to others, a cell at a time: it ends at the one of the others it comes to first, or with -1
        /// when none can be reached. A walk, when given, from one of the others toward the first, takes a step for each cell
        /// the A* takes, until it is on a cell the A* has taken, so both are on the same ground, or finds them cut off from
        /// each other, which ends the A* with -1. Of cells that score the same it takes the one estimated nearest a goal
        /// first, so it goes on toward it rather than widen what it has taken (J210: on open ground, a far search takes few
        /// more cells than its path).
        /// </summary>
        private sealed class Star
        {
            private readonly Search search;
            private readonly List<int> goals;
            private readonly Dictionary<int, int> cost = new Dictionary<int, int>();
            private readonly HashSet<int> closed = new HashSet<int>();
            private readonly Heap heap = new Heap();
            private EdgeWalk? walk;

            /// <summary>The A* the other way, when Both runs the two together: a cell with a cost in both is a way through.</summary>
            internal Star? Other { get; set; }

            internal Star(Search search, List<int> sources, List<int> goals, EdgeWalk? walk)
            {
                this.search = search;
                this.goals = goals;
                this.walk = walk;
                foreach (var source in sources)
                {
                    cost[source] = 0;
                    var first = Estimate(source, goals);
                    heap.Push(source, first, first);
                }
            }

            /// <summary>The cell each cell it has seen was best reached from.</summary>
            internal Dictionary<int, int> Came { get; } = new Dictionary<int, int>();

            /// <summary>The goal it ended at, or -1 when none can be reached; read once Step is true.</summary>
            internal int End { get; private set; } = -1;

            /// <summary>Takes the next cell: true once it has ended.</summary>
            internal bool Step()
            {
                while (heap.Count > 0)
                {
                    var key = heap.Pop();
                    if (!closed.Add(key))
                    {
                        continue;
                    }

                    if (IsIn(key, goals))
                    {
                        End = key;
                        return true;
                    }

                    if (CutOff())
                    {
                        return true;
                    }

                    Open(key);
                    return false;
                }

                return true;
            }

            /// <summary>The least score of the cells it has not taken, or int.MaxValue when there are none: cells it has taken that are still on the heap are dropped.</summary>
            internal int Least()
            {
                while (heap.Count > 0 && closed.Contains(heap.TopKey))
                {
                    heap.Pop();
                }

                return heap.Count > 0 ? heap.TopScore : int.MaxValue;
            }

            /// <summary>Takes the next cell, with no goal to end at, for Both: true when its walk shows the two ends cut off.</summary>
            internal bool Advance()
            {
                while (heap.Count > 0)
                {
                    var key = heap.Pop();
                    if (!closed.Add(key))
                    {
                        continue;
                    }

                    if (CutOff())
                    {
                        return true;
                    }

                    Open(key);
                    return false;
                }

                return false;
            }

            // Takes a step of the walk, while it has one: true when that shows the two ends cut off.
            private bool CutOff()
            {
                if (walk == null)
                {
                    return false;
                }

                if (closed.Contains(walk.Key))
                {
                    walk = null;
                    return false;
                }

                return walk.Step();
            }

            // Puts the cells beside one it has taken on the heap, or lowers their cost.
            private void Open(int key)
            {
                var col = Cells.ColOf(key);
                var row = Cells.RowOf(key);

                // The cells beside it, asked once: a step across a corner needs the two of them it passes (J173).
                var here = cost[key];
                var west = search.Fits(Cells.Key(col - 1, row));
                var east = search.Fits(Cells.Key(col + 1, row));
                var south = search.Fits(Cells.Key(col, row - 1));
                var north = search.Fits(Cells.Key(col, row + 1));
                for (var i = -1; i <= 1; i++)
                {
                    for (var j = -1; j <= 1; j++)
                    {
                        if (i == 0 && j == 0)
                        {
                            continue;
                        }

                        var next = Cells.Key(col + i, row + j);
                        if (closed.Contains(next))
                        {
                            continue;
                        }

                        var diagonal = i != 0 && j != 0;
                        var beside = i < 0 ? west : east;
                        var above = j < 0 ? south : north;
                        var fits = diagonal ? search.Fits(next) && beside && above : i != 0 ? beside : above;
                        if (!fits)
                        {
                            continue;
                        }

                        var g = here + (diagonal ? Diagonal : Straight);
                        if (!cost.TryGetValue(next, out var old) || g < old)
                        {
                            cost[next] = g;
                            Came[next] = key;
                            var rest = Estimate(next, goals);
                            heap.Push(next, g + rest, rest);

                            // A cell the other side has a cost for is a way through; the first of equal ones is kept.
                            if (Other != null && Other.cost.TryGetValue(next, out var through) && g + through < search.meetCost)
                            {
                                search.meetCost = g + through;
                                search.meetKey = next;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// A walk from a cell toward another, a step at a time, that finds out whether the square can get there (Lumelsky and
        /// Stepanov's Bug1, on cells). It goes toward it while it can. Where something is in its way, it goes all the way round
        /// its edge, keeping it on its right, and on from the edge's cell nearest the target, unless the same thing is in the
        /// way there. Then that thing is between the two: a way past it would come to a cell of its edge nearer still.
        /// Distances are counted in cells, so a step toward the target is always nearer. It steps through cells' sides only,
        /// which gets to the same cells as the A*, whose steps across a corner need both cells beside them. It asks only the
        /// cells along its way and the edges it meets, and goes round each at most once.
        /// </summary>
        private sealed class EdgeWalk
        {
            private readonly Search search;
            private readonly int toCol;
            private readonly int toRow;
            private int col;
            private int row;

            /// <summary>The way it faces along an edge, one cell along the columns or the rows; 0 and 0 while it is on none.</summary>
            private int wayCol;
            private int wayRow;

            /// <summary>Where it met the edge, and the way it faced.</summary>
            private int metCol;
            private int metRow;
            private int metWayCol;
            private int metWayRow;

            /// <summary>The edge's cell nearest the target so far, the square of its distance in cells, and whether what it goes round is in the way there.</summary>
            private int nearCol;
            private int nearRow;
            private int near;
            private bool nearBlocked;

            internal EdgeWalk(Search search, int from, int to)
            {
                this.search = search;
                col = Cells.ColOf(from);
                row = Cells.RowOf(from);
                toCol = Cells.ColOf(to);
                toRow = Cells.RowOf(to);
            }

            /// <summary>The cell it is at.</summary>
            internal int Key => Cells.Key(col, row);

            /// <summary>Whether it is back where it met the edge, facing as it did.</summary>
            internal bool IsRound => col == metCol && row == metRow && wayCol == metWayCol && wayRow == metWayRow;

            /// <summary>Takes a step, or a turn along an edge: true when that shows the target cut off, and it is then back where it met what is between. Not for a walk already at its target.</summary>
            internal bool Step()
            {
                if (wayCol == 0 && wayRow == 0)
                {
                    Head();
                    return false;
                }

                Follow();
                Note();
                if (!IsRound)
                {
                    return false;
                }

                if (nearBlocked)
                {
                    return true;
                }

                col = nearCol;
                row = nearRow;
                wayCol = 0;
                wayRow = 0;
                return false;
            }

            /// <summary>Goes one on along the edge: round an outer corner, straight on, or at an inner corner a turn left where it is.</summary>
            internal void Follow()
            {
                var rightCol = wayRow;
                var rightRow = -wayCol;
                if (!search.Fits(Cells.Key(col + wayCol, row + wayRow)))
                {
                    wayCol = -rightCol;
                    wayRow = -rightRow;
                    return;
                }

                col += wayCol;
                row += wayRow;
                if (search.Fits(Cells.Key(col + rightCol, row + rightRow)))
                {
                    col += rightCol;
                    row += rightRow;
                    wayCol = rightCol;
                    wayRow = rightRow;
                }
            }

            // A step toward the target, along the longer way first, or the start of an edge when neither is free.
            private void Head()
            {
                var cols = toCol - col;
                var rows = toRow - row;
                var stepCol = cols > 0 ? 1 : cols < 0 ? -1 : 0;
                var stepRow = rows > 0 ? 1 : rows < 0 ? -1 : 0;
                var across = System.Math.Abs(cols) >= System.Math.Abs(rows);
                if (Go(across ? stepCol : 0, across ? 0 : stepRow) || Go(across ? 0 : stepCol, across ? stepRow : 0))
                {
                    return;
                }

                // It faces left of the cell in its way, which is then on its right.
                wayCol = across ? 0 : -stepRow;
                wayRow = across ? stepCol : 0;
                metCol = col;
                metRow = row;
                metWayCol = wayCol;
                metWayRow = wayRow;
                near = int.MaxValue;
                Note();
            }

            // Steps to the next cell some way, when the way is not 0 and the square fits there.
            private bool Go(int stepCol, int stepRow)
            {
                if ((stepCol == 0 && stepRow == 0) || !search.Fits(Cells.Key(col + stepCol, row + stepRow)))
                {
                    return false;
                }

                col += stepCol;
                row += stepRow;
                return true;
            }

            // Keeps the edge's cell nearest the target, and whether what is on its right there is toward the target.
            private void Note()
            {
                var cols = toCol - col;
                var rows = toRow - row;
                var distance = cols * cols + rows * rows;
                var blocked = wayRow * cols - wayCol * rows > 0;
                if (distance < near)
                {
                    near = distance;
                    nearCol = col;
                    nearRow = row;
                    nearBlocked = blocked;
                }
                else if (blocked && col == nearCol && row == nearRow)
                {
                    nearBlocked = true;
                }
            }
        }

        /// <summary>
        /// A binary heap of cell keys, least score first and of equal scores the least rest (the estimate). A key moving up or down is held aside and put once where it stops,
        /// with the same comparisons as swapping it each step, so keys come off in the same order. In Lua its lists are read
        /// and written in their slots (At, Put, Append, Drop), with no bounds check and no version: they never hold null, no
        /// foreach walks them, and every index is below the count (J173: the lists' checked reads and writes were most of a
        /// search round a wall).
        /// </summary>
        private sealed class Heap
        {
            private readonly List<int> keys = new List<int>();
            private readonly List<int> scores = new List<int>();
            private readonly List<int> rests = new List<int>();
            private int count;

            internal int Count => count;

            /// <summary>The key of the least score; not for an empty heap.</summary>
            internal int TopKey => At(keys, 0);

            /// <summary>The least score; not for an empty heap.</summary>
            internal int TopScore => At(scores, 0);

            internal void Push(int key, int score, int rest)
            {
                var keys = this.keys;
                var scores = this.scores;
                var rests = this.rests;
                var i = count++;
                Append(keys, i, key);
                Append(scores, i, score);
                Append(rests, i, rest);
                while (i > 0)
                {
                    var parent = (i - 1) / 2;
                    var parentScore = At(scores, parent);
                    var parentRest = At(rests, parent);
                    if (parentScore < score || (parentScore == score && parentRest <= rest))
                    {
                        break;
                    }

                    Put(keys, i, At(keys, parent));
                    Put(scores, i, parentScore);
                    Put(rests, i, parentRest);
                    i = parent;
                }

                Put(keys, i, key);
                Put(scores, i, score);
                Put(rests, i, rest);
            }

            internal int Pop()
            {
                var keys = this.keys;
                var scores = this.scores;
                var rests = this.rests;
                var top = At(keys, 0);
                var last = --count;
                var key = At(keys, last);
                var score = At(scores, last);
                var rest = At(rests, last);
                Drop(keys, last);
                Drop(scores, last);
                Drop(rests, last);
                if (last == 0)
                {
                    return top;
                }

                var i = 0;
                while (true)
                {
                    var left = i * 2 + 1;
                    var least = -1;
                    var leastScore = score;
                    var leastRest = rest;
                    if (left < last)
                    {
                        var s = At(scores, left);
                        var r = At(rests, left);
                        if (s < leastScore || (s == leastScore && r < leastRest))
                        {
                            least = left;
                            leastScore = s;
                            leastRest = r;
                        }
                    }

                    var right = left + 1;
                    if (right < last)
                    {
                        var s = At(scores, right);
                        var r = At(rests, right);
                        if (s < leastScore || (s == leastScore && r < leastRest))
                        {
                            least = right;
                            leastScore = s;
                            leastRest = r;
                        }
                    }

                    if (least < 0)
                    {
                        break;
                    }

                    Put(keys, i, At(keys, least));
                    Put(scores, i, leastScore);
                    Put(rests, i, leastRest);
                    i = least;
                }

                Put(keys, i, key);
                Put(scores, i, score);
                Put(rests, i, rest);
                return top;
            }

            // Raw: the slot of a List item in Lua. Safe: the index is below the count and the item a number.
            /// <summary>The item at an index below the count.</summary>
            /// @CSharpLua.Template = "{0}[({1}) + 1]"
            internal static T At<T>(List<T> list, int index)
            {
                return list[index];
            }

            // Raw: a write to the slot of a List item in Lua, with no version counted. Safe: the index is below the count.
            /// <summary>Sets the item at an index below the count.</summary>
            /// @CSharpLua.Template = "{0}[({1}) + 1] = {2}"
            internal static void Put<T>(List<T> list, int index, T item)
            {
                list[index] = item;
            }

            // Raw: a write to the slot after the last in Lua, with no version counted. Safe: the index is the count, so the
            // table keeps no hole.
            /// <summary>Adds an item at the end of a list whose count is index.</summary>
            /// @CSharpLua.Template = "{0}[({1}) + 1] = {2}"
            internal static void Append<T>(List<T> list, int index, T item)
            {
                list.Add(item);
            }

            // Raw: the last slot cleared in Lua, with no version counted. Safe: the index is the last, so the table keeps no hole.
            /// <summary>Takes the last item, at index, off a list.</summary>
            /// @CSharpLua.Template = "{0}[({1}) + 1] = nil"
            internal static void Drop<T>(List<T> list, int index)
            {
                list.RemoveAt(index);
            }
        }
    }
}
