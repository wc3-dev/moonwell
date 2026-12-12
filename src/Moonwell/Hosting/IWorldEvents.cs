namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Starts delivering this event to Inbound; called once per event.</summary>
        void Listen(GameEvent gameEvent);

        /// <summary>Delivers this destructable's death to Inbound.</summary>
        void WatchDeath(destructable destructable);

        /// <summary>Stops delivering a destructable's death, as it has left the game.</summary>
        void UnwatchDeath(destructable destructable);

        /// <summary>Delivers to Inbound each target the unit picks by itself, until UnwatchAcquire.</summary>
        void WatchAcquire(unit unit);

        /// <summary>Stops delivering the targets a unit picks by itself.</summary>
        void UnwatchAcquire(unit unit);
    }
}
