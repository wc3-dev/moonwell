using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>One timer's place in the scheduler's heap: when it is due, its creation sequence, and the timer.</summary>
    internal sealed class TimerEntry
    {
        /// <summary>The game time the timer is due.</summary>
        internal readonly float due = 0.0f;

        /// <summary>The due time in whole milliseconds, rounded: the heap's order before the sequence.</summary>
        internal readonly float millisecond = 0.0f;

        /// <summary>The order the timer was started in; a repeating timer keeps its number at each next run, as the game's periodic timer keeps its place.</summary>
        internal readonly int sequence;

        /// <summary>The timer this entry is for; null once it ended while the entry waited in the heap, so the entry holds neither the timer nor its scope until its due time.</summary>
        internal Timer? timer;

        /// <summary>Whether the timer closes something (Timer.closing): it comes after the others due in the same millisecond.</summary>
        internal readonly bool closing = false;

        /// <summary>Makes an entry for a timer.</summary>
        internal TimerEntry(float due, int sequence, Timer timer)
        {
            this.due = due;
            millisecond = MathF.Floor(due * 1000.0f + 0.5f);
            this.sequence = sequence;
            this.timer = timer;
            closing = timer.closing;
        }
    }

    /// <summary>Runs the timers in due order, on one wake request to the world.</summary>
    internal sealed class Scheduler
    {
        /// <summary>How many timer runs one instant (one wake) may have; the next is a runaway, reported, and the rest wait (decision 76).</summary>
        private const int RunawayRuns = 10000;

        /// <summary>The seconds the timers still due after a runaway wait, so the game goes on: 1/32 s.</summary>
        private const float RunawayWait = 1.0f / 32.0f;

        /// <summary>The binary min-heap of timers, ordered by due time in whole milliseconds and then by the order they were scheduled in.</summary>
        private readonly List<TimerEntry> heap = new List<TimerEntry>();

        /// <summary>The sequence the next timer added gets.</summary>
        private int nextSequence;

        /// <summary>How many entries the heap holds, an ended timer's too until it leaves.</summary>
        internal int Count => heap.Count;

        /// <summary>How many entries in the heap are of timers that ended before they were due.</summary>
        private int dead;

        /// <summary>Whether a timer's action is running, so its due time is the least the clock reads.</summary>
        private bool running;

        /// <summary>The due time of the timer that is running; meaningful only while running.</summary>
        private float runDue;

        /// <summary>
        /// The game time as the timers and Game.Time read it: the world's time, but never less than the due time of the timer
        /// that is running. A wake runs the timers due within 0.001 s of the time it came at, so a timer due a little after the
        /// wake would read a time before its own due time, and a map's check against the time it waited for (<c>lockEnd - Game.Time &gt; 0</c>)
        /// would stay true in its run.
        /// </summary>
        internal float Now()
        {
            var now = Runtime.World.Now();
            return running && runDue > now ? runDue : now;
        }

#if !MOONWELL_LUA
        /// <summary>Told of each timer started, on .NET only: the twin run sets it, as a start asks the world for nothing unless the timer is the next due. Null otherwise.</summary>
        internal static Action<Timer>? Started;
#endif

        /// <summary>Counts a timer that ended while it waited in the heap: once they are more than half of it, the next Add takes them out, so an ended timer and what its action holds do not stay until its due time.</summary>
        internal void Ended()
        {
            dead++;
        }

        /// <summary>Puts a timer in the heap, and asks the world to wake when it is the next due. In a development build, a timer started inside Local.For is reported (Local.Changed).</summary>
        internal void Add(Timer timer)
        {
#if DEBUG
            if (Local.Depth > 0)
            {
                Local.Changed("a timer was started");
            }
#endif
#if !MOONWELL_LUA
            Started?.Invoke(timer);
#endif
            if (dead > 64 && dead * 2 > heap.Count)
            {
                Compact();
            }

            var entry = new TimerEntry(timer.due, nextSequence, timer);
            nextSequence++;
            Push(entry);
            timer.entry = entry;
            timer.queued = true;
            if (heap[0] == entry)
            {
                var wait = entry.due - Runtime.World.Now();
                if (wait < 0.0f)
                {
                    wait = 0.0f;
                }

                Runtime.World.WakeIn(wait);
            }
        }

        /// <summary>
        /// Runs every timer that is due, those made by the runs included (After(0) inside a timer runs in the same instant, as the
        /// game's own 0 s timer does), then asks the world to wake for the next one. More than RunawayRuns runs in one wake is a
        /// runaway, a timer that keeps starting itself, say: it is reported, naming the scope of the timer that would have run
        /// next, and the timers still due wait RunawayWait, so the game never freezes. In a development build, a timer that halts
        /// Moonwell's clock ends the run, and the timers due after it wait for the next step, and while the debug mode is on the
        /// run is timed for its statistics.
        /// </summary>
        internal void Wake()
        {
            var now = Runtime.World.Now();
            var runs = 0;
            var runaway = false;
#if DEBUG
            var wasHalted = Runtime.Clock.IsHalted;
            // While the debug mode is on, the wake is timed with os.clock for its statistics.
            var timed = DebugSession.IsOn;
            var started = timed ? DebugSession.Clock() : 0.0f;
#endif
            while (heap.Count > 0 && heap[0].due <= now + 0.001f)
            {
#if DEBUG
                if (!wasHalted && Runtime.Clock.IsHalted)
                {
                    break;
                }
#endif
                var entry = heap[0];
                var timer = entry.timer;
                if (timer == null || timer.HasEnded)
                {
                    Pop();
                    dead--;
                    continue;
                }

                if (runs == RunawayRuns)
                {
                    runaway = true;
                    Errors.Warn(timer.Parent!, ".Timer", new MoonwellException("more than 10000 timer runs in one instant; the rest wait 1/32 s"));
                    break;
                }

                Pop();
                runs++;
                var ranDue = timer.due;
                if (timer.IsPeriodic)
                {
                    // Before the run, as the game's periodic timer is, so Remaining inside it is the time to the next run and a timer
                    // the run ends is already queued. It keeps its place among timers due with it, as the game's does: a timer started
                    // after it, even during its run, still runs after it.
                    MoveOn(timer);
                    var next = new TimerEntry(timer.due, entry.sequence, timer);
                    timer.entry = next;
                    Push(next);
                    timer.queued = true;
                }

                var wasRunning = running;
                var wasDue = runDue;
                running = true;
                runDue = ranDue;
                try
                {
                    Run(timer);
                }
                finally
                {
                    running = wasRunning;
                    runDue = wasDue;
                }

                if (!timer.IsPeriodic)
                {
                    timer.End();
                }
            }

#if DEBUG
            if (timed)
            {
                DebugStats.TimersRan(DebugSession.Clock() - started);
            }
#endif
            if (runaway)
            {
                Runtime.World.WakeIn(RunawayWait);
            }
            else
            {
                Rearm();
            }
        }

#if DEBUG
        /// <summary>The live timers due soonest, at most so many, the soonest first, in the order they run: -timers.</summary>
        internal List<Timer> Next(int most)
        {
            var next = new List<TimerEntry>();
            for (var i = 0; i < heap.Count; i++)
            {
                var entry = heap[i];
                if (entry.timer == null || entry.timer.HasEnded)
                {
                    continue;
                }

                var at = next.Count;
                while (at > 0 && Before(entry, next[at - 1]))
                {
                    at--;
                }

                if (at < most)
                {
                    next.Insert(at, entry);
                    if (next.Count > most)
                    {
                        next.RemoveAt(most);
                    }
                }
            }

            var timers = new List<Timer>();
            for (var i = 0; i < next.Count; i++)
            {
                timers.Add(next[i].timer!);
            }

            return timers;
        }
#endif

        /// <summary>Drops the ended timers from the top, and asks the world to wake for the next one, if any is left.</summary>
        internal void Rearm()
        {
            while (heap.Count > 0 && (heap[0].timer == null || heap[0].timer!.HasEnded))
            {
                Pop();
                dead--;
            }

            if (heap.Count > 0)
            {
                Runtime.World.WakeIn(heap[0].due - Runtime.World.Now());
            }
        }

        /// <summary>
        /// Moves a repeating timer on to its next run: due a whole number of intervals after its start, never before the run it
        /// moves on from. Late in a game a float moves in steps (0.0005 s from about 68 minutes); worked out from the start, the
        /// rounding of each due time stays within one step, and an interval shorter than a step gives runs that share an instant.
        /// In the game's own Lua an addition drops what is below two steps (seen 10-27), so there a due time can be up to two
        /// steps early, and runs share an instant from an interval of two steps.
        /// </summary>
        private static void MoveOn(Timer timer)
        {
            timer.intervals++;
            var next = timer.start + timer.intervals * timer.Interval;
            if (next > timer.due)
            {
                timer.due = next;
            }
        }

        /// <summary>Calls a timer's action, and reports an error it throws.</summary>
        private static void Run(Timer timer)
        {
            var reactor = timer.Parent!;
            timer.ran = true;
            try
            {
#if DEBUG
                Profiler.RunTimer(timer);
#else
                timer.action();
#endif
            }
            catch (Exception error)
            {
                Errors.Report(reactor, ".Timer", error);
            }
        }

        /// <summary>
        /// Whether the first entry comes before the second: by due time in whole milliseconds, then a timer that closes something
        /// (a buff's expiry) after the rest, then by the order they were started in, so timers due in the same millisecond run in
        /// the order they were started (a repeating timer keeps the place of its start, as the game's does). Milliseconds are a
        /// fixed grid, so the order is transitive, which a tolerance between two due times is not; the tolerance is only in what
        /// is due (Wake).
        /// </summary>
        private static bool Before(TimerEntry first, TimerEntry second)
        {
            if (first.millisecond != second.millisecond)
            {
                return first.millisecond < second.millisecond;
            }

            if (first.closing != second.closing)
            {
                return second.closing;
            }

            return first.sequence < second.sequence;
        }

        /// <summary>Takes the entries of ended timers out of the heap; the order of the rest stays, as it is by due time and creation.</summary>
        private void Compact()
        {
            var kept = new List<TimerEntry>();
            for (var i = 0; i < heap.Count; i++)
            {
                if (heap[i].timer != null && !heap[i].timer!.HasEnded)
                {
                    kept.Add(heap[i]);
                }
            }

            heap.Clear();
            dead = 0;
            for (var i = 0; i < kept.Count; i++)
            {
                Push(kept[i]);
            }
        }

        /// <summary>Adds an entry at the end of the heap and moves it up to its place.</summary>
        private void Push(TimerEntry entry)
        {
            heap.Add(entry);
            var index = heap.Count - 1;
            while (index > 0)
            {
                var parent = (index - 1) / 2;
                if (!Before(heap[index], heap[parent]))
                {
                    break;
                }

                Swap(index, parent);
                index = parent;
            }
        }

        /// <summary>Takes the first entry out of the heap and moves the last one up to its place.</summary>
        private TimerEntry Pop()
        {
            var top = heap[0];
            if (top.timer != null)
            {
                top.timer.queued = false;
            }

            var last = heap.Count - 1;
            heap[0] = heap[last];
            heap.RemoveAt(last);
            var index = 0;
            var count = heap.Count;
            while (true)
            {
                var left = index * 2 + 1;
                if (left >= count)
                {
                    break;
                }

                var smallest = left;
                var right = left + 1;
                if (right < count && Before(heap[right], heap[left]))
                {
                    smallest = right;
                }

                if (!Before(heap[smallest], heap[index]))
                {
                    break;
                }

                Swap(index, smallest);
                index = smallest;
            }

            return top;
        }

        /// <summary>Exchanges two entries of the heap.</summary>
        private void Swap(int first, int second)
        {
            var held = heap[first];
            heap[first] = heap[second];
            heap[second] = held;
        }
    }
}
