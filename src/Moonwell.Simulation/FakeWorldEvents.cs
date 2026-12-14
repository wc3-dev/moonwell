using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's event watches, as IWorldEvents declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Records that the runtime asked to hear an event, once.</summary>
        void IWorld.Listen(GameEvent gameEvent)
        {
            if (!Listening.Contains(gameEvent))
            {
                Listening.Add(gameEvent);
            }
        }

        /// <summary>Records that the runtime asked to hear a destructable's death, once.</summary>
        public void WatchDeath(destructable destructable)
        {
            if (!Watched.Contains(destructable))
            {
                Watched.Add(destructable);
            }
        }

        /// <summary>Stops delivering a destructable's death.</summary>
        public void UnwatchDeath(destructable destructable)
        {
            Watched.Remove(destructable);
        }

        /// <summary>Records the watch of a unit's acquire event.</summary>
        public void WatchAcquire(unit unit)
        {
            NoteGone(unit);
            AcquireWatched.Add(unit);
        }

        /// <summary>Ends every watch of a unit's acquire event, as destroying its trigger does; the unit itself is not touched.</summary>
        public void UnwatchAcquire(unit unit)
        {
            for (var i = AcquireWatched.Count - 1; i >= 0; i--)
            {
                if (AcquireWatched[i] == unit)
                {
                    AcquireWatched.RemoveAt(i);
                }
            }
        }
    }
}
