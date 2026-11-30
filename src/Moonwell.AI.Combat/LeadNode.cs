namespace Moonwell.AI.Combat
{
    /// <summary>Orders a squad's members at each pass, as the squad's Order does, in any brain's tree: Running until it has arrived, then Succeeded. Failed with no place, or no living member outside a transport.</summary>
    internal sealed class LeadNode : Node
    {
        /// <summary>The squad it orders.</summary>
        private readonly Squad squad;

        /// <summary>The order on the way: "move", or "attack" for an attack-move.</summary>
        private readonly string order;

        /// <summary>A lead of a squad.</summary>
        internal LeadNode(Squad squad, string order)
        {
            this.squad = squad;
            this.order = order;
        }

        /// <summary>Gives the members the orders they are due.</summary>
        protected override Status Run()
        {
            if (!squad.HasPlace || !squad.HasAny())
            {
                return Status.Failed;
            }

            squad.Order(order);
            return squad.Arrived ? Status.Succeeded : Status.Running;
        }
    }
}
