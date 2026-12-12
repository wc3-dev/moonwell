namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>Adds an order by its id in front of a unit's current order and queue: BlzQueueImmediateOrderById.</summary>
        public bool QueueById(unit unit, int id)
        {
            return Natives.BlzQueueImmediateOrderById(unit, id);
        }

        /// <summary>Adds an order by its id, to a place, in front of a unit's current order and queue: BlzQueuePointOrderById.</summary>
        public bool QueueByIdAt(unit unit, int id, float x, float y)
        {
            return Natives.BlzQueuePointOrderById(unit, id, x, y);
        }

        /// <summary>Adds an order by its id, on a widget, in front of a unit's current order and queue: BlzQueueTargetOrderById.</summary>
        public bool QueueByIdOn(unit unit, int id, widget target)
        {
            return Natives.BlzQueueTargetOrderById(unit, id, target);
        }

        /// <summary>Clears a unit's orders: BlzUnitClearOrders.</summary>
        public void ClearOrders(unit unit, bool queuedOnly)
        {
            Natives.BlzUnitClearOrders(unit, queuedOnly);
        }
    }
}
