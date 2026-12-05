namespace Moonwell.AI.Combat
{
    /// <summary>What the game was given when a unit was sent along a route by attack-moves.</summary>
    internal enum Marched
    {
        /// <summary>The unit stands at the last point already; no order was given.</summary>
        Arrived,

        /// <summary>The unit was ordered to the next point ahead, the later points queued after it.</summary>
        Sent,

        /// <summary>The game refused the order to the next point.</summary>
        Refused,
    }

    /// <summary>Sends a unit along a route by attack-moves, for the attack-move node and a lane walker's idle re-send, which give the same orders.</summary>
    internal static class AttackMarch
    {
        /// <summary>
        /// Orders the unit with an attack-move to the next point ahead of it, taken as <c>FollowRoute</c> takes up a route, and
        /// queues an attack-move to each later point after it, so the game carries the unit along the route and picks its
        /// targets on the way. The unit's own order and queue before are replaced, as an order not queued replaces them. Nothing
        /// is given to a unit that stands at the last point.
        /// </summary>
        internal static Marched Send(Unit unit, Route route)
        {
            var points = route.Points;
            var next = Stretches.Ahead(points, unit.X, unit.Y);
            if (next >= points.Count)
            {
                return Marched.Arrived;
            }

            if (!unit.OrderAt(Orders.Attack, points[next].X, points[next].Y))
            {
                return Marched.Refused;
            }

            for (var i = next + 1; i < points.Count; i++)
            {
                unit.QueueAt(Orders.Attack, points[i].X, points[i].Y);
            }

            return Marched.Sent;
        }
    }
}
