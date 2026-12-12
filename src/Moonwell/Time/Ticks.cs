using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>One system of a <see cref="Ticks"/>: the action, how often it runs and in which tick of its cycle.</summary>
    public sealed class TickSystem
    {
        internal readonly Action action;
        internal readonly string label;
        private readonly Ticks owner;
        internal bool removed;

        internal TickSystem(Ticks owner, Action action, int every, int offset, string label)
        {
            this.owner = owner;
            this.action = action;
            Every = every;
            Offset = offset;
            this.label = label;
        }

        /// <summary>The system runs at every this many master ticks.</summary>
        public int Every { get; }

        /// <summary>The system runs in the master ticks whose number, counted from 0, leaves this when divided by <see cref="Every"/>.</summary>
        public int Offset { get; }

        /// <summary>Whether Remove has been called, or the Ticks has ended.</summary>
        public bool IsRemoved
        {
            get
            {
                return removed;
            }
        }

        /// <summary>Takes the system out. Inside a tick it still runs in that tick if it comes later in the order; it is gone from the next. Does nothing a second time.</summary>
        public void Remove()
        {
            owner.Remove(this);
        }
    }

    /// <summary>
    /// A deterministic tick scheduler on one master timer: systems that run every n master ticks, staggered by an offset, and a
    /// queue of commands that run at the start of the next tick. Inside a tick the queue runs first, then the systems in the
    /// order they were added. An error in one command or system is reported and the others still run. A scope ends it.
    /// <see cref="Step"/> runs ticks by hand, with no timer and no game time, so a test plays a system without waiting.
    /// </summary>
    public sealed class Ticks : Scoped
    {
        private readonly List<TickSystem> systems = new List<TickSystem>();
        private readonly List<Action> queue = new List<Action>();
        private readonly Dictionary<int, int> added = new Dictionary<int, int>();
        private Timer? timer;
        private bool running;
        private bool over;
        private bool dirty;
        private int index;

        private Ticks(int perSecond)
        {
            PerSecond = perSecond;
        }

        /// <summary>The master ticks in a second.</summary>
        public int PerSecond { get; }

        /// <summary>The number of the tick running, counted from 0; between ticks, how many have run.</summary>
        public int Tick
        {
            get
            {
                return index;
            }
        }

        /// <summary>How many systems are in, not counting one removed.</summary>
        public int SystemCount
        {
            get
            {
                var n = 0;
                for (var i = 0; i < systems.Count; i++)
                {
                    if (!systems[i].removed)
                    {
                        n++;
                    }
                }

                return n;
            }
        }

        /// <summary>How many commands wait for the next tick.</summary>
        public int QueueCount
        {
            get
            {
                return queue.Count;
            }
        }

        /// <summary>Makes a scheduler in the scope on one timer of the game's, <paramref name="perSecond"/> ticks a second (30 by default); it ends with the scope.</summary>
        public static Ticks Create(Scope scope, int perSecond = 30)
        {
            if (perSecond < 1)
            {
                throw new ArgumentException("perSecond must be 1 or more, not " + perSecond);
            }

            var ticks = new Ticks(perSecond);
            scope.Adopt(ticks);
            if (!ticks.HasEnded)
            {
                ticks.timer = scope.OwnEvery(1.0f / perSecond, ticks.Run);
            }

            return ticks;
        }

        /// <summary>
        /// Adds a system that runs at every <paramref name="every"/>th master tick, in the tick whose number leaves
        /// <paramref name="offset"/>. Without an offset (-1) the systems of the same cadence are spread over the cycle in the order
        /// they are added: the first at 0, the next at 1 and so on, round again after <paramref name="every"/>. A system added in a
        /// tick, by a command or a system, first runs in the next. The name labels its errors.
        /// </summary>
        public TickSystem Add(Action system, int every = 1, int offset = -1, string? name = null)
        {
            if (every < 1)
            {
                throw new ArgumentException("every must be 1 or more, not " + every);
            }

            if (offset < -1 || offset >= every)
            {
                throw new ArgumentException("offset must be from 0 to every - 1, or -1 for the next in turn, not " + offset);
            }

            var before = 0;
            added.TryGetValue(every, out before);
            added[every] = before + 1;
            var place = offset >= 0 ? offset : before % every;
            var made = new TickSystem(this, system, every, place, "Ticks." + (name ?? "System"));
            if (over)
            {
                made.removed = true;
            }
            else
            {
                systems.Add(made);
            }

            return made;
        }

        /// <summary>Adds a system that runs <paramref name="perSecond"/> times a second, which must divide <see cref="PerSecond"/> (a 30 Hz master gives 30, 15, 10, 6, 5, 3, 2 and 1).</summary>
        public TickSystem AddRate(Action system, int perSecond, int offset = -1, string? name = null)
        {
            if (perSecond < 1 || PerSecond % perSecond != 0)
            {
                throw new ArgumentException("perSecond must divide " + PerSecond + ", not " + perSecond);
            }

            return Add(system, PerSecond / perSecond, offset, name);
        }

        /// <summary>
        /// Posts a command to run at the start of the next tick, before the systems, in the order posted. One posted from a chat
        /// line, a click, a system or another command waits for the tick after the one running.
        /// </summary>
        public void Post(Action command)
        {
            if (!over)
            {
                queue.Add(command);
            }
        }

        /// <summary>Runs this many ticks now, with no timer: for a test, or a map that runs its own clock. The timer's own ticks and these share the count.</summary>
        public void Step(int count = 1)
        {
            for (var i = 0; i < count; i++)
            {
                Run();
            }
        }

        internal void Remove(TickSystem system)
        {
            if (system.removed)
            {
                return;
            }

            system.removed = true;
            if (running)
            {
                dirty = true;
            }
            else
            {
                systems.Remove(system);
            }
        }

        internal override void Finish()
        {
            over = true;
            timer?.End();
            for (var i = 0; i < systems.Count; i++)
            {
                systems[i].removed = true;
            }

            if (!running)
            {
                systems.Clear();
                queue.Clear();
            }
        }

        private void Run()
        {
            if (over || running)
            {
                return;
            }

            running = true;
            try
            {
                var commands = queue.Count;
                // The systems before the commands run, so one a command adds first runs in the next tick.
                var count = systems.Count;
                for (var i = 0; i < commands && !over; i++)
                {
                    Call(queue[i], "Ticks.Command");
                }

                queue.RemoveRange(0, commands < queue.Count ? commands : queue.Count);
                for (var i = 0; i < count && !over; i++)
                {
                    var system = systems[i];
                    if (index % system.Every == system.Offset)
                    {
                        Call(system.action, system.label);
                    }
                }
            }
            finally
            {
                running = false;
                index++;
                if (over)
                {
                    systems.Clear();
                    queue.Clear();
                }
                else if (dirty)
                {
                    dirty = false;
                    systems.RemoveAll(IsGone);
                }
            }
        }

        private static bool IsGone(TickSystem system)
        {
            return system.removed;
        }

        private static void Call(Action action, string label)
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                Errors.Report(label, error);
            }
        }
    }
}
