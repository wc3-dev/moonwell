using System.Collections.Generic;

namespace Moonwell.AI.Combat
{
    /// <summary>
    /// Sends idle lane walkers on again, for lane walkers that march by attack-move: <c>new LaneWalker(route) { ByAttackMove =
    /// true, Resend = resend }</c>. Walkers that share one instance share its timer and its batch. At each period it goes
    /// round the walkers, taking up where the last period left off so that every idle one has its turn, and sends each that
    /// is idle (its unit's <c>CurrentOrder</c> is "") the attack-move to the next point ahead again, the later points queued,
    /// as the walker's first order did, until the batch is full. A walker it sent on is left alone for at least the throttle.
    /// The timer runs while some walker uses the instance; a walker whose unit is gone or whose brain ended is forgotten.
    /// </summary>
    public sealed class IdleResend
    {
        /// <summary>The seconds between two periods; 0.25, the default, also for a value of 0 or less. A change takes hold from the next period.</summary>
        public float Period { get; set; } = 0.25f;

        /// <summary>How many units are sent on at each period, at most; 10, the default. 0 sets no limit.</summary>
        public int BatchSize { get; set; } = 10;

        /// <summary>The least seconds between two re-sends of one unit; 1, the default.</summary>
        public float Throttle { get; set; } = 1.0f;

        /// <summary>The walkers that use the instance, in the order they joined.</summary>
        private readonly List<LaneWalker> walkers = new List<LaneWalker>();

        /// <summary>The shared timer; null while no walker uses the instance.</summary>
        private Timer? timer;

        /// <summary>The seconds the timer runs at.</summary>
        private float running;

        /// <summary>Where the next period takes up in the walkers.</summary>
        private int next;

        /// <summary>A walker starts to use the instance; the first starts the timer.</summary>
        internal void Join(LaneWalker walker)
        {
            if (walkers.Contains(walker))
            {
                return;
            }

            walkers.Add(walker);
            if (timer == null || timer.HasEnded)
            {
                Start();
            }
        }

        /// <summary>A walker stops using the instance; the last stops the timer.</summary>
        internal void Leave(LaneWalker walker)
        {
            var at = walkers.IndexOf(walker);
            if (at < 0)
            {
                return;
            }

            Forget(at);
            if (walkers.Count == 0)
            {
                Stop();
            }
        }

        /// <summary>How many walkers use the instance now; for the cases.</summary>
        internal int Walkers => walkers.Count;

        /// <summary>Whether the timer runs; for the cases.</summary>
        internal bool Running => timer != null && !timer.HasEnded;

        /// <summary>Starts the timer at the period.</summary>
        private void Start()
        {
            running = Period > 0.0f ? Period : 0.25f;
            timer = Game.Instance.OwnEvery(running, Send);
        }

        /// <summary>Ends the timer.</summary>
        private void Stop()
        {
            timer?.End();
            timer = null;
        }

        /// <summary>Takes a walker out of the list, keeping the place the next period takes up at.</summary>
        private void Forget(int at)
        {
            walkers.RemoveAt(at);
            if (at < next)
            {
                next--;
            }
        }

        /// <summary>One period: forgets the walkers that are gone, then sends on idle ones from where the last period stopped, until the batch is full.</summary>
        private void Send()
        {
            for (var i = walkers.Count - 1; i >= 0; i--)
            {
                if (walkers[i].Gone())
                {
                    Forget(i);
                }
            }

            if (walkers.Count == 0)
            {
                Stop();
                return;
            }

            var now = Runtime.World.Now();
            var count = walkers.Count;
            var limit = BatchSize > 0 ? BatchSize : count;
            var sent = 0;
            var start = next >= count ? 0 : next;
            for (var turn = 0; turn < count && sent < limit; turn++)
            {
                var at = (start + turn) % count;
                if (walkers[at].SendOnIfIdle(now, Throttle))
                {
                    sent++;
                }

                next = (at + 1) % count;
            }

            var period = Period > 0.0f ? Period : 0.25f;
            if (period != running && timer != null)
            {
                Stop();
                Start();
            }
        }
    }
}
