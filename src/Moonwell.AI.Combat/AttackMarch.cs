namespace Moonwell.AI.Combat
{
    /// <summary>What the game was given when a unit was sent along a route by attack-moves.</summary>
    internal enum Marched
    {
        /// <summary>The unit stands at the last point already; no order was given.</summary>
        Arrived,

        /// <summary>The unit was ordered along its route, to the next point ahead first.</summary>
        Sent,

        /// <summary>The game refused the first order given.</summary>
        Refused,
    }

    /// <summary>Sends a unit along a route by attack-moves, for the attack-move node and a lane walker's idle re-send, which give the same orders.</summary>
    internal static class AttackMarch
    {
        /// <summary>
        /// Has the unit attack-move to the next point ahead of it, taken as <c>FollowRoute</c> takes up a route, and then to
        /// each later point in turn, so the game carries the unit along the route and picks its targets on the way. The game
        /// puts a queued order from code in front of the others (seen 12-05), so the orders are given from the far end: the
        /// last point as a plain order, which replaces the unit's own order and queue, then each earlier point queued, the
        /// next one last, which is the one the unit starts on. Nothing is given to a unit that stands at the last point.
        /// </summary>
        internal static Marched Send(Unit unit, Route route)
        {
            var points = route.Points;
            var next = Stretches.Ahead(points, unit.X, unit.Y);
            if (next >= points.Count)
            {
                return Marched.Arrived;
            }

            var last = points.Count - 1;
            if (!unit.OrderAt(Orders.Attack, points[last].X, points[last].Y))
            {
                return Marched.Refused;
            }

            for (var i = last - 1; i >= next; i--)
            {
                unit.QueueAt(Orders.Attack, points[i].X, points[i].Y);
            }

            return Marched.Sent;
        }
    }
}
