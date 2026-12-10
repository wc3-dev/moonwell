using System;

namespace Moonwell
{
    /// <summary>
    /// A retile in progress: every corner of one tile in an area becomes another tile, worked through in steps of
    /// <c>CornersPerStep</c> corners every 1/32 s, so a map of 480 by 480 (231,000 corners) takes about 5 s and no frame
    /// holds the game up. It ends with its scope, which stops it where it is (what it painted stays), and by itself when it
    /// has been over every corner. Made by <c>GroundTiles.Replace</c>; the same on every machine, as the ground is shared.
    /// </summary>
    public sealed class TileRetile : Scoped
    {
        /// <summary>The seconds between two steps.</summary>
        private const float StepSeconds = 0.03125f;

        /// <summary>The tile whose corners are painted over.</summary>
        private readonly int from;

        private readonly int to;

        private readonly int variation;

        private readonly float left;

        private readonly float bottom;

        private readonly int columns;

        private readonly int rows;

        private readonly int perStep;

        private readonly Action? done;

        private Timer? timer;

        private int next;

        private int painted;

        private TileRetile(int from, int to, int variation, float left, float bottom, int columns, int rows, int perStep, Action? done)
        {
            this.from = from;
            this.to = to;
            this.variation = variation;
            this.left = left;
            this.bottom = bottom;
            this.columns = columns;
            this.rows = rows;
            this.perStep = perStep;
            this.done = done;
        }

        /// <summary>How many corners it looks at in each step.</summary>
        [LocalSafe]
        public int CornersPerStep => perStep;

        /// <summary>How many corners the area holds in all.</summary>
        [LocalSafe]
        public int Corners => columns * rows;

        /// <summary>How many corners it has looked at so far.</summary>
        [LocalSafe]
        public int Examined => next;

        /// <summary>How many corners it has painted so far.</summary>
        [LocalSafe]
        public int Painted => painted;

        /// <summary>Whether it has been over every corner.</summary>
        [LocalSafe]
        public bool IsDone => next >= columns * rows;

        /// <summary>How far it is, 0 to 1.</summary>
        [LocalSafe]
        public float Progress => columns * rows == 0 ? 1.0f : (float)next / (columns * rows);

        /// <summary>
        /// Makes every corner of the whole map that holds the tile <c>from</c> hold <c>to</c>, in a scope, over the next
        /// moments (see the class). <c>variation</c> -1 lets the game pick one. <c>done</c>, when given, is called once, when
        /// the last corner has been looked at. In a scope that has ended nothing is asked of the game.
        /// </summary>
        internal static TileRetile Whole(int from, int to, Scope scope, int variation = -1, int cornersPerStep = 1500, Action? done = null)
        {
            var world = Runtime.World.WorldBounds();
            return Start(from, to, world[0], world[1], world[2], world[3], scope, variation, cornersPerStep, done);
        }

        /// <summary>As <c>Whole</c>, over the corners inside a rect.</summary>
        internal static TileRetile In(int from, int to, float left, float bottom, float right, float top, Scope scope, int variation = -1, int cornersPerStep = 1500, Action? done = null)
        {
            return Start(from, to, left, bottom, right, top, scope, variation, cornersPerStep, done);
        }

        private static TileRetile Start(int from, int to, float left, float bottom, float right, float top, Scope scope, int variation, int cornersPerStep, Action? done)
        {
            Dev.Check(cornersPerStep >= 1, "GroundTiles.Replace: cornersPerStep of 1 or more");
            var world = Runtime.World.WorldBounds();
            var minX = MathF.Max(left, world[0]);
            var minY = MathF.Max(bottom, world[1]);
            var maxX = MathF.Min(right, world[2]);
            var maxY = MathF.Min(top, world[3]);

            // The corners are every 128 from the map's lower left: the first one inside the rect, and how many fit.
            var firstColumn = (int)MathF.Ceiling((minX - world[0]) / 128.0f - 0.001f);
            var firstRow = (int)MathF.Ceiling((minY - world[1]) / 128.0f - 0.001f);
            var lastColumn = (int)MathF.Floor((maxX - world[0]) / 128.0f + 0.001f);
            var lastRow = (int)MathF.Floor((maxY - world[1]) / 128.0f + 0.001f);
            var columns = lastColumn >= firstColumn ? lastColumn - firstColumn + 1 : 0;
            var rows = lastRow >= firstRow ? lastRow - firstRow + 1 : 0;
            var made = new TileRetile(from, to, variation, world[0] + firstColumn * 128.0f, world[1] + firstRow * 128.0f, columns, rows, cornersPerStep < 1 ? 1 : cornersPerStep, done);
            scope.Adopt(made);
            if (!made.HasEnded)
            {
                if (made.IsDone || from == to)
                {
                    made.next = columns * rows;
                    made.Complete();
                }
                else
                {
                    made.timer = Game.Instance.OwnEvery(StepSeconds, made.Step);
                }
            }

            return made;
        }

        /// <summary>Looks at the next corners, row by row from the bottom left, and paints each that holds the old tile.</summary>
        private void Step()
        {
            var total = columns * rows;
            var last = next + perStep;
            if (last > total)
            {
                last = total;
            }

            for (; next < last; next++)
            {
                var x = left + (next % columns) * 128.0f;
                var y = bottom + (next / columns) * 128.0f;
                if (Runtime.World.TileAt(x, y) == from)
                {
                    Runtime.World.PaintTiles(x, y, to, variation, 1, (int)TileShape.Square);
                    painted++;
                }
            }

            if (next >= total)
            {
                Complete();
            }
        }

        /// <summary>Ends the timer and tells the map it is done, once.</summary>
        private void Complete()
        {
            var timer = this.timer;
            this.timer = null;
            if (timer != null)
            {
                timer.End();
            }

            done?.Invoke();
        }

        /// <summary>Stops where it is.</summary>
        internal override void Finish()
        {
            var timer = this.timer;
            this.timer = null;
            if (timer != null)
            {
                timer.End();
            }
        }
    }
}
