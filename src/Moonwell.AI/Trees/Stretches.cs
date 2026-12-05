using System;
using System.Collections.Generic;

namespace Moonwell.AI
{
    /// <summary>
    /// The stretches of a route, the straight lines between its points, for where a unit takes a route up (J211): on the
    /// stretch nearest it, so it goes to that stretch's end, or back to its start. By the point nearest it, a unit past half
    /// way to a corner skipped that corner.
    /// </summary>
    internal static class Stretches
    {
        /// <summary>The index of the point that starts the stretch nearest a place, the later of those equally near or the earlier; 0 for a route of one point. Beyond a corner's outside both its stretches are equally near, at the corner, so a unit that has gone past it doesn't go back to it.</summary>
        internal static int Nearest(IReadOnlyList<Vector2> points, float x, float y, bool later)
        {
            var nearest = 0;
            var best = float.MaxValue;
            for (var i = 0; i < points.Count - 1; i++)
            {
                var distance = Squared(x, y, points[i], points[i + 1]);
                if (distance < best || (later && distance == best))
                {
                    best = distance;
                    nearest = i;
                }
            }

            return nearest;
        }

        /// <summary>The index of the point a unit at a place takes a route up at: the end of the stretch nearest it, the later of two equally near, with the points within <c>UnitBrain.Reached</c> of it skipped in turn; the number of points when it has reached the last.</summary>
        internal static int Ahead(IReadOnlyList<Vector2> points, float x, float y)
        {
            var next = Math.Min(Nearest(points, x, y, true) + 1, points.Count - 1);
            var at = new Vector2(x, y);
            while (next < points.Count && at.DistanceSquaredTo(points[next]) <= UnitBrain.Reached)
            {
                next++;
            }

            return next;
        }

        /// <summary>The distance squared from a place to the nearest place on the straight stretch between two points.</summary>
        internal static float Squared(float x, float y, Vector2 from, Vector2 to)
        {
            var dx = to.X - from.X;
            var dy = to.Y - from.Y;
            var length = dx * dx + dy * dy;
            var along = length > 0f ? Math.Clamp(((x - from.X) * dx + (y - from.Y) * dy) / length, 0f, 1f) : 0f;

            // At its end the point itself, with no rounding, so two stretches that meet there are equally near it.
            var ex = (along == 1f ? to.X : from.X + along * dx) - x;
            var ey = (along == 1f ? to.Y : from.Y + along * dy) - y;
            return ex * ex + ey * ey;
        }
    }
}
