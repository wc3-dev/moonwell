namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Adds an order by its id, with no place and no target, in front of a unit's current order and queue (BlzQueueImmediateOrderById); the game's answer.</summary>
        bool QueueById(unit unit, int id);

        /// <summary>Adds an order by its id, to a place, in front of a unit's current order and queue (BlzQueuePointOrderById); the game's answer.</summary>
        bool QueueByIdAt(unit unit, int id, float x, float y);

        /// <summary>Adds an order by its id, on a widget (a unit, an item or a destructable), in front of a unit's current order and queue (BlzQueueTargetOrderById); the game's answer.</summary>
        bool QueueByIdOn(unit unit, int id, widget target);

        /// <summary>Clears a unit's orders (BlzUnitClearOrders): only the queued ones after the current order when queuedOnly, else the current one too.</summary>
        void ClearOrders(unit unit, bool queuedOnly);
    }
}
