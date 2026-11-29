namespace Moonwell.AI.Combat
{
    /// <summary>
    /// Takes a member of a squad where the squad has it go, through its own brain: Succeeded once within 64 of its spot;
    /// Running on the way, while it waits for those behind, and while it boards or is in a transport. Failed for a unit that
    /// is dead, removed or no member, a squad with no place, a refused order, or a unit idle short of where it goes just
    /// after the order, which the squad then doesn't wait for.
    /// </summary>
    internal sealed class KeepPlaceNode : Node
    {
        /// <summary>The squad it walks with.</summary>
        private readonly Squad squad;

        /// <summary>The order on the way: "move", or "attack" for an attack-move.</summary>
        private readonly string order;

        /// <summary>A member's walk with its squad.</summary>
        internal KeepPlaceNode(Squad squad, string order)
        {
            this.squad = squad;
            this.order = order;
        }

        /// <summary>Orders the unit on, or to stop while it waits; the brain drops what it repeats.</summary>
        protected override Status Run()
        {
            var unit = Unit;
            if (unit == null || !unit.IsAlive)
            {
                return Status.Failed;
            }

            squad.CountWays();
            var member = squad.Of(unit);
            if (member == null || !squad.HasPlace)
            {
                return Status.Failed;
            }

            // Out of a transport or revived since the last count: its spot comes with the next.
            if (!Squad.Counts(member) || !member.HasSpot)
            {
                return Status.Running;
            }

            if (Squad.IsThere(member))
            {
                return Status.Succeeded;
            }

            if (member.Waits)
            {
                return Order(Orders.Stop) ? Status.Running : Status.Failed;
            }

            // The brain drops a jammed unit's repeats, so its last order is forgotten for one more try.
            if (squad.TriesAgain(member))
            {
                tree!.unitBrain!.sentOrder = null;
            }

            var to = squad.Heading(member);
            if (!OrderAt(order, to.X, to.Y) || unit.CurrentOrder == "")
            {
                Squad.SetStuck(member);
                return Status.Failed;
            }

            return Status.Running;
        }
    }
}
