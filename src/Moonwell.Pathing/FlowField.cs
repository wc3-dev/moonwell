using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    /// <summary>
    /// A distance field over a <see cref="Grid2D"/>: for each open cell the length of the shortest way to a goal, and the
    /// step a unit takes to follow it. Made from one or more goal cells (<see cref="To(Grid2D, int)"/>), or through
    /// ordered waypoints (<see cref="Through"/>): one field, a leg, for each waypoint, so a creep walks to waypoint 1, then
    /// 2, and so on to the goal, whichever cell it starts in. A unit keeps its own leg number and asks
    /// <see cref="Advance"/> when it stands in a waypoint's cell.
    /// <para>
    /// Eight ways: a step to a cell beside costs 70, a diagonal one 99 (the square root of 2 to within 0.01%), whole numbers
    /// as <c>Paths.FindPath</c>'s search uses, so every machine builds the same field and no float rounding breaks a tie.
    /// A diagonal step needs the two cells beside it open, so no unit squeezes between two blocks that touch at a corner.
    /// Of equal ways a cell's step is the first in the order east, north, west, south, north east, north west, south west,
    /// south east. The field is plain arrays: a query allocates nothing (the Direction and the Bounds
    /// overloads make a vector in Lua).
    /// </para>
    /// The field is a picture of the grid when it was made; after the grid changes <see cref="IsStale"/> says so and the
    /// field is made again (<see cref="WouldBlock(int, int, int, int, int, int)"/> answers before the change, without making it).
    /// </summary>
    public sealed class FlowField
    {
        /// <summary>What a step to a cell beside costs in <see cref="Distance"/>.</summary>
        public const int StraightCost = 70;

        /// <summary>What a diagonal step costs: 99 / 70 is the square root of 2 to within 0.01%.</summary>
        public const int DiagonalCost = 99;

        /// <summary>What <see cref="Distance"/> gives for a cell no way leads from, and <see cref="Next"/> for a cell with no step.</summary>
        public const int None = -1;

        private readonly Grid2D grid;
        private readonly int cells;
        private readonly int[][] goals;
        private readonly int[] distances;
        private readonly int[] steps;
        private readonly bool[] tail;
        private readonly int builtAt;

        // The queue and marks of the heap and of WouldBlock's search, kept so a later call allocates nothing.
        private int[] heapDistance = new int[0];
        private int[] heapCell = new int[0];
        private int[] queue = new int[0];
        private int[] seen = new int[0];
        private int[] goalSeen = new int[0];
        private int mark;

        private FlowField(Grid2D grid, int[][] goals)
        {
            this.grid = grid;
            this.goals = goals;
            cells = grid.Count;
            builtAt = grid.Version;
            distances = new int[goals.Length * cells];
            steps = new int[goals.Length * cells];
            tail = new bool[goals.Length + 1];
            for (var leg = 0; leg < goals.Length; leg++)
            {
                Fill(leg);
            }

            tail[goals.Length] = true;
            for (var leg = goals.Length - 1; leg >= 1; leg--)
            {
                var waypoint = goals[leg - 1][0];
                tail[leg] = tail[leg + 1] && waypoint >= 0 && waypoint < cells && distances[leg * cells + waypoint] >= 0;
            }
        }

        /// <summary>How many legs: 1 for a field to goals, the waypoints' count for <see cref="Through"/>.</summary>
        public int Legs => goals.Length;

        /// <summary>The grid the field was made from.</summary>
        public Grid2D Grid => grid;

        /// <summary>Whether the grid has changed since the field was made, so its answers are those of the old ground.</summary>
        public bool IsStale => grid.Version != builtAt;

        /// <summary>The field to one goal cell. A goal that is blocked or outside the grid reaches nothing.</summary>
        public static FlowField To(Grid2D grid, int goal)
        {
            return new FlowField(grid, new[] { new[] { goal } });
        }

        /// <summary>The field to a goal at a column and row.</summary>
        public static FlowField To(Grid2D grid, int col, int row)
        {
            return To(grid, grid.Index(col, row));
        }

        /// <summary>The field to several goal cells at once: each cell leads to the nearest of them.</summary>
        /// <exception cref="ArgumentException">There are no goals.</exception>
        public static FlowField To(Grid2D grid, IReadOnlyList<int> goals)
        {
            if (goals.Count == 0)
            {
                throw new ArgumentException("a field needs at least one goal", nameof(goals));
            }

            var list = new int[goals.Count];
            for (var i = 0; i < list.Length; i++)
            {
                list[i] = goals[i];
            }

            return new FlowField(grid, new[] { list });
        }

        /// <summary>
        /// The fields for a path through places in order: a leg for each cell, the last the goal. A unit starts on leg 0,
        /// follows <see cref="Next"/> with its leg, and asks <see cref="Advance"/> to go on to the next leg when it stands
        /// in the waypoint's cell. A waypoint that is blocked or outside the grid reaches nothing, as a goal does: no cell
        /// <see cref="Reaches(int, int)"/> through it, and its own leg has no distance.
        /// </summary>
        /// <exception cref="ArgumentException">There are no waypoints.</exception>
        public static FlowField Through(Grid2D grid, IReadOnlyList<int> waypoints)
        {
            if (waypoints.Count == 0)
            {
                throw new ArgumentException("a path needs at least one waypoint, its goal", nameof(waypoints));
            }

            var legs = new int[waypoints.Count][];
            for (var i = 0; i < legs.Length; i++)
            {
                legs[i] = new[] { waypoints[i] };
            }

            return new FlowField(grid, legs);
        }

        /// <summary>The length of the shortest way from a cell to the leg's goal, in <see cref="StraightCost"/>s per cell (70 a cell beside, 99 across a corner); 0 in a goal cell; -1 where no way leads, or outside the grid.</summary>
        public int Distance(int cell, int leg = 0)
        {
            return cell < 0 || cell >= cells ? None : distances[leg * cells + cell];
        }

        /// <summary>The length of the way from a cell to the leg's goal in world units: the cell size times <see cref="Distance"/> over <see cref="StraightCost"/>; -1 where no way leads.</summary>
        public float Length(int cell, int leg = 0)
        {
            var distance = Distance(cell, leg);
            return distance < 0 ? -1f : distance * grid.CellSize / StraightCost;
        }

        /// <summary>The cell to step to from a cell on a leg; -1 in a goal cell, where no way leads and outside the grid.</summary>
        public int Next(int cell, int leg = 0)
        {
            return cell < 0 || cell >= cells ? None : steps[leg * cells + cell];
        }

        /// <summary>The step from a cell on a leg as one of the eight (0 east, 1 north, 2 west, 3 south, 4 north east, 5 north west, 6 south west, 7 south east), -1 where there is none.</summary>
        public int Step(int cell, int leg = 0)
        {
            var next = Next(cell, leg);
            if (next < 0)
            {
                return None;
            }

            var dx = grid.ColOf(next) - grid.ColOf(cell);
            var dy = grid.RowOf(next) - grid.RowOf(cell);
            for (var i = 0; i < 8; i++)
            {
                if (GridSteps.X[i] == dx && GridSteps.Y[i] == dy)
                {
                    return i;
                }
            }

            return None;
        }

        /// <summary>The way a unit at a point goes: a vector of length 1 toward the middle of the next cell on the leg, or the zero vector in a goal cell, where no way leads and outside the grid.</summary>
        public Vector2 Direction(float x, float y, int leg = 0)
        {
            var next = Next(grid.IndexAt(x, y), leg);
            if (next < 0)
            {
                return new Vector2(0f, 0f);
            }

            var dx = grid.CenterX(grid.ColOf(next)) - x;
            var dy = grid.CenterY(grid.RowOf(next)) - y;
            var length = MathF.Sqrt(dx * dx + dy * dy);
            return length < 0.0001f ? new Vector2(0f, 0f) : new Vector2(dx / length, dy / length);
        }

        /// <summary>The leg a unit goes on with: the next one when its cell is the leg's waypoint (as often as that holds, for waypoints in the same cell), the same one otherwise and at the last.</summary>
        public int Advance(int cell, int leg)
        {
            while (leg < goals.Length - 1 && cell == goals[leg][0] && Distance(cell, leg) == 0)
            {
                leg++;
            }

            return leg;
        }

        /// <summary>Whether a path leads from a cell through the rest of the legs to the goal.</summary>
        public bool Reaches(int from, int leg = 0)
        {
            return Distance(from, leg) >= 0 && tail[leg + 1];
        }

        /// <summary>Whether a path leads from the cell that holds a point through every leg to the goal.</summary>
        public bool Reaches(float x, float y)
        {
            return Reaches(grid.IndexAt(x, y));
        }

        /// <summary>
        /// Whether blocking a rectangle of cells (cols by rows from a corner cell, a building's footprint) would leave no path
        /// from a cell through the legs to the goal: the tower defense rule that refuses a building which closes the maze.
        /// The grid is not changed. It follows the field's own way from the cell, and when the footprint is nowhere on it
        /// (nor beside a diagonal step of it) the way is still open and the answer costs a step per cell of the way; only
        /// when it touches the way does it search the grid again, once for each leg, a breadth-first search that stops at the
        /// leg's goal. A cell already without a path answers true. A grid changed since the field was made
        /// (<see cref="IsStale"/>) is always searched.
        /// </summary>
        public bool WouldBlock(int col, int row, int cols, int rows, int from, int leg = 0)
        {
            if (from < 0 || from >= cells)
            {
                return true;
            }

            if (!IsStale)
            {
                if (!Reaches(from, leg))
                {
                    return true;
                }

                if (!OnTheWay(col, row, cols, rows, from, leg))
                {
                    return false;
                }
            }

            return !StillReaches(col, row, cols, rows, from, leg);
        }

        /// <summary>Whether blocking every cell an area covers (see <see cref="Grid2D.Cover"/>) would leave no path from a cell; as the cells' overload.</summary>
        public bool WouldBlock(Bounds area, int from, int leg = 0)
        {
            grid.Cover(area, out var col, out var row, out var cols, out var rows);
            return WouldBlock(col, row, cols, rows, from, leg);
        }

        // Whether the footprint touches the way from a cell down the legs: a cell of it, or a cell beside a diagonal step.
        private bool OnTheWay(int col, int row, int cols, int rows, int from, int leg)
        {
            var cell = from;
            for (var l = leg; l < goals.Length; l++)
            {
                while (true)
                {
                    var c = grid.ColOf(cell);
                    var r = grid.RowOf(cell);
                    if (Inside(c, r, col, row, cols, rows))
                    {
                        return true;
                    }

                    var next = steps[l * cells + cell];
                    if (next < 0)
                    {
                        break;
                    }

                    var dx = grid.ColOf(next) - c;
                    var dy = grid.RowOf(next) - r;
                    if (dx != 0 && dy != 0 && (Inside(c + dx, r, col, row, cols, rows) || Inside(c, r + dy, col, row, cols, rows)))
                    {
                        return true;
                    }

                    cell = next;
                }
            }

            return false;
        }

        // The breadth-first search for each leg on the grid as it is with the footprint blocked.
        private bool StillReaches(int col, int row, int cols, int rows, int from, int leg)
        {
            if (queue.Length != cells)
            {
                queue = new int[cells];
                seen = new int[cells];
                goalSeen = new int[cells];
                mark = 0;
            }

            var start = from;
            for (var l = leg; l < goals.Length; l++)
            {
                var reached = Search(col, row, cols, rows, start, l);
                if (reached < 0)
                {
                    return false;
                }

                start = reached;
            }

            return true;
        }

        // The goal of a leg a breadth-first search from a cell reaches around a footprint, or -1. Cells are visited in a fixed order.
        // A goal is a cell of the leg's goals as the grid is now, not a cell the field gave the distance 0 when it was made.
        private int Search(int col, int row, int cols, int rows, int start, int leg)
        {
            if (Inside(grid.ColOf(start), grid.RowOf(start), col, row, cols, rows) || grid.IsBlockedIndex(start))
            {
                return -1;
            }

            mark++;
            foreach (var goal in goals[leg])
            {
                if (goal >= 0 && goal < cells)
                {
                    goalSeen[goal] = mark;
                }
            }

            var head = 0;
            var tailAt = 0;
            queue[tailAt++] = start;
            seen[start] = mark;
            while (head < tailAt)
            {
                var cell = queue[head++];
                if (goalSeen[cell] == mark)
                {
                    return cell;
                }

                var c = grid.ColOf(cell);
                var r = grid.RowOf(cell);
                for (var d = 0; d < 8; d++)
                {
                    var dx = GridSteps.X[d];
                    var dy = GridSteps.Y[d];
                    var n = grid.Index(c + dx, r + dy);
                    if (n < 0 || seen[n] == mark || !Passes(c, r, d, col, row, cols, rows))
                    {
                        continue;
                    }

                    seen[n] = mark;
                    queue[tailAt++] = n;
                }
            }

            return -1;
        }

        // Whether a step is allowed with a footprint blocked as well as the grid's blocks.
        private bool Passes(int c, int r, int direction, int col, int row, int cols, int rows)
        {
            var dx = GridSteps.X[direction];
            var dy = GridSteps.Y[direction];
            if (grid.IsBlocked(c + dx, r + dy) || Inside(c + dx, r + dy, col, row, cols, rows))
            {
                return false;
            }

            return direction < 4 || (!grid.IsBlocked(c + dx, r) && !Inside(c + dx, r, col, row, cols, rows) && !grid.IsBlocked(c, r + dy) && !Inside(c, r + dy, col, row, cols, rows));
        }

        private static bool Inside(int c, int r, int col, int row, int cols, int rows)
        {
            return c >= col && c < col + cols && r >= row && r < row + rows;
        }

        // The distances to a leg's goals by Dijkstra's search on a binary heap of (distance, cell), then each cell's step.
        private void Fill(int leg)
        {
            var offset = leg * cells;
            for (var i = 0; i < cells; i++)
            {
                distances[offset + i] = None;
                steps[offset + i] = None;
            }

            var size = 0;
            if (heapCell.Length == 0)
            {
                heapDistance = new int[cells * 2];
                heapCell = new int[cells * 2];
            }

            foreach (var goal in goals[leg])
            {
                if (goal >= 0 && goal < cells && !grid.IsBlockedIndex(goal) && distances[offset + goal] != 0)
                {
                    distances[offset + goal] = 0;
                    size = Push(size, 0, goal);
                }
            }

            while (size > 0)
            {
                var distance = heapDistance[0];
                var cell = heapCell[0];
                size = Pop(size);
                if (distance != distances[offset + cell])
                {
                    continue;
                }

                var c = grid.ColOf(cell);
                var r = grid.RowOf(cell);
                for (var d = 0; d < 8; d++)
                {
                    if (!grid.CanStep(c, r, d))
                    {
                        continue;
                    }

                    var n = (r + GridSteps.Y[d]) * grid.Width + c + GridSteps.X[d];
                    var through = distance + (d < 4 ? StraightCost : DiagonalCost);
                    if (distances[offset + n] == None || through < distances[offset + n])
                    {
                        distances[offset + n] = through;
                        size = Push(size, through, n);
                    }
                }
            }

            for (var cell = 0; cell < cells; cell++)
            {
                var own = distances[offset + cell];
                if (own <= 0)
                {
                    continue;
                }

                var c = grid.ColOf(cell);
                var r = grid.RowOf(cell);
                for (var d = 0; d < 8; d++)
                {
                    if (!grid.CanStep(c, r, d))
                    {
                        continue;
                    }

                    var n = (r + GridSteps.Y[d]) * grid.Width + c + GridSteps.X[d];
                    if (distances[offset + n] >= 0 && distances[offset + n] + (d < 4 ? StraightCost : DiagonalCost) == own)
                    {
                        steps[offset + cell] = n;
                        break;
                    }
                }
            }
        }

        private int Push(int size, int distance, int cell)
        {
            if (size == heapCell.Length)
            {
                var biggerDistance = new int[size * 2];
                var biggerCell = new int[size * 2];
                for (var i = 0; i < size; i++)
                {
                    biggerDistance[i] = heapDistance[i];
                    biggerCell[i] = heapCell[i];
                }

                heapDistance = biggerDistance;
                heapCell = biggerCell;
            }

            var at = size;
            while (at > 0)
            {
                var parent = (at - 1) / 2;
                if (heapDistance[parent] < distance || (heapDistance[parent] == distance && heapCell[parent] <= cell))
                {
                    break;
                }

                heapDistance[at] = heapDistance[parent];
                heapCell[at] = heapCell[parent];
                at = parent;
            }

            heapDistance[at] = distance;
            heapCell[at] = cell;
            return size + 1;
        }

        private int Pop(int size)
        {
            size--;
            var distance = heapDistance[size];
            var cell = heapCell[size];
            var at = 0;
            while (true)
            {
                var child = at * 2 + 1;
                if (child >= size)
                {
                    break;
                }

                if (child + 1 < size && (heapDistance[child + 1] < heapDistance[child] || (heapDistance[child + 1] == heapDistance[child] && heapCell[child + 1] < heapCell[child])))
                {
                    child++;
                }

                if (distance < heapDistance[child] || (distance == heapDistance[child] && cell <= heapCell[child]))
                {
                    break;
                }

                heapDistance[at] = heapDistance[child];
                heapCell[at] = heapCell[child];
                at = child;
            }

            if (size > 0)
            {
                heapDistance[at] = distance;
                heapCell[at] = cell;
            }

            return size;
        }
    }
}
