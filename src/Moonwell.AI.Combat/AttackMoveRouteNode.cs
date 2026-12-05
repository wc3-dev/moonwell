using System;

namespace Moonwell.AI.Combat
{
    /// <summary>Sends the unit along a route by attack-moves once, at its start, and leaves the walking and the fighting to the game: Running while the unit lives, Succeeded once it stands at the last point. Failed for no route, a dead or removed unit, or a refused first order.</summary>
    internal sealed class AttackMoveRouteNode : Node
    {
        /// <summary>Gives the route, read at the node's start.</summary>
        private readonly Func<Route?> route;

        /// <summary>The route the unit was sent along; null when there was none.</summary>
        private Route? sent;

        /// <summary>Whether the game refused the first order.</summary>
        private bool refused;

        /// <summary>A march along the route a function gives.</summary>
        internal AttackMoveRouteNode(Func<Route?> route)
        {
            this.route = route;
        }

        /// <summary>Reads the route and gives the orders: attack-moves to the next point ahead and then to each later point in turn.</summary>
        protected override void Start()
        {
            sent = null;
            refused = false;
            var unit = Unit;
            var now = route();
            if (unit == null || !unit.IsAlive || now == null || now.Points.Count == 0)
            {
                return;
            }

            sent = now;
            refused = AttackMarch.Send(unit, now) == Marched.Refused;
        }

        /// <summary>Gives no order: the game carries the queue. Watches the unit and the last point.</summary>
        protected override Status Run()
        {
            var unit = Unit;
            if (unit == null || !unit.IsAlive || sent == null || refused)
            {
                return Status.Failed;
            }

            var points = sent.Points;
            var last = points[points.Count - 1];
            if (new Vector2(unit.X, unit.Y).DistanceSquaredTo(last) <= UnitBrain.Reached)
            {
                return Status.Succeeded;
            }

            return Status.Running;
        }
    }
}
