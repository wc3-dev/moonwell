using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases for Ticks, the deterministic tick scheduler (J537): cadence and offsets, the start-of-tick queue, removal, errors, determinism and the master timer.</summary>
    public static class TicksCases
    {
        private static Ticks Make(out TestScope scope, int perSecond = 30)
        {
            scope = new TestScope("ticks", new List<string>());
            return Ticks.Create(scope, perSecond);
        }

        /// <summary>Systems every 1, 3 and 30 ticks run that often over 90 ticks; a rate that divides the master gives the same cadence.</summary>
        public static void Cadence(FakeWorld world)
        {
            var ticks = Make(out _);
            var a = 0;
            var b = 0;
            var c = 0;
            var d = 0;
            ticks.Add(() => { a++; });
            ticks.Add(() => { b++; }, 3);
            ticks.Add(() => { c++; }, 30);
            ticks.AddRate(() => { d++; }, 10);
            ticks.Step(90);
            Expect.Equal(90, a, "every tick");
            Expect.Equal(30, b, "every 3rd");
            Expect.Equal(3, c, "every 30th");
            Expect.Equal(30, d, "10 a second is every 3rd");
            Expect.Equal(90, ticks.Tick, "ticks run");
            Expect.Throws<ArgumentException>(() => ticks.AddRate(() => { }, 7), "7 does not divide 30");
            Expect.Throws<ArgumentException>(() => ticks.Add(() => { }, 0), "every 0");
            Expect.Throws<ArgumentException>(() => ticks.Add(() => { }, 3, 3), "offset past the cycle");
        }

        /// <summary>Explicit offsets pick the tick; without one, systems of the same cadence are spread in add order and wrap round; inside a tick they run in add order.</summary>
        public static void Offsets(FakeWorld world)
        {
            var ticks = Make(out _);
            var trace = new List<string>();
            ticks.Add(() => { trace.Add(ticks.Tick + "a"); }, 3);
            ticks.Add(() => { trace.Add(ticks.Tick + "b"); }, 3);
            ticks.Add(() => { trace.Add(ticks.Tick + "c"); }, 3);
            ticks.Add(() => { trace.Add(ticks.Tick + "d"); }, 3);
            ticks.Add(() => { trace.Add(ticks.Tick + "e"); }, 3, 2);
            ticks.Step(6);
            Expect.Equal("0a 0d 1b 2c 2e 3a 3d 4b 5c 5e", string.Join(" ", trace), "a, b, c at 0, 1, 2; d wraps to 0; e is at 2");
        }

        /// <summary>A command posted in a tick, or between ticks, runs at the start of the next, in post order, before the systems; one it posts waits another tick.</summary>
        public static void QueueOrder(FakeWorld world)
        {
            var ticks = Make(out _);
            var trace = new List<string>();
            ticks.Add(() =>
            {
                trace.Add("sys" + ticks.Tick);
                if (ticks.Tick == 0)
                {
                    ticks.Post(() => { trace.Add("late"); });
                }
            });
            ticks.Post(() => { trace.Add("first"); ticks.Post(() => { trace.Add("chained"); }); });
            ticks.Post(() => { trace.Add("second"); });
            Expect.Equal(2, ticks.QueueCount, "two wait");
            ticks.Step(1);
            Expect.Equal("first second sys0", string.Join(" ", trace), "tick 0: queue, then systems");
            ticks.Step(1);
            Expect.Equal("first second sys0 chained late sys1", string.Join(" ", trace), "tick 1: what tick 0 posted, in post order");
            Expect.Equal(0, ticks.QueueCount, "empty");
        }

        /// <summary>A system removed in a tick still runs in it when it comes later in the order, and never again; removing twice does nothing.</summary>
        public static void RemovalDuringTick(FakeWorld world)
        {
            var ticks = Make(out _);
            var trace = new List<string>();
            TickSystem? later = null;
            ticks.Add(() => { trace.Add("a"); later!.Remove(); });
            later = ticks.Add(() => { trace.Add("b"); });
            ticks.Add(() => { trace.Add("c"); });
            ticks.Step(2);
            Expect.Equal("a b c a c", string.Join(" ", trace), "b ran in tick 0 and not in tick 1");
            Expect.True(later.IsRemoved, "marked");
            Expect.Equal(2, ticks.SystemCount, "two left");
            later.Remove();
            var self = 0;
            TickSystem? once = null;
            once = ticks.Add(() => { self++; once!.Remove(); });
            ticks.Step(3);
            Expect.Equal(1, self, "a system that removes itself runs once");
        }

        /// <summary>A system added in a tick first runs in the next one.</summary>
        public static void AddDuringTick(FakeWorld world)
        {
            var ticks = Make(out _);
            var ran = 0;
            var added = false;
            ticks.Add(() =>
            {
                if (!added)
                {
                    added = true;
                    ticks.Add(() => { ran++; });
                }
            });
            ticks.Step(1);
            Expect.Equal(0, ran, "not in the tick it was added in");
            ticks.Step(1);
            Expect.Equal(1, ran, "in the next");
        }

        /// <summary>A system a command adds first runs in the tick after the command, as one a system adds does.</summary>
        public static void AddInCommand(FakeWorld world)
        {
            var ticks = Make(out _);
            var seen = new List<int>();
            ticks.Post(() => { ticks.Add(() => { seen.Add(ticks.Tick); }); });
            ticks.Step(2);
            Expect.Equal("1", string.Join(" ", seen), "not in the tick of the command");

            var every = new List<int>();
            ticks.Post(() => { ticks.Add(() => { every.Add(ticks.Tick); }, 3, 2); });
            ticks.Step(6);
            Expect.Equal("5", string.Join(" ", every), "tick 2 is the command's own, so the first turn is tick 5");
        }

        /// <summary>An error in a command or a system is reported and the others still run; the failing one runs again next time.</summary>
        public static void ErrorsDoNotStopOthers(FakeWorld world)
        {
            var ticks = Make(out _);
            var after = 0;
            ticks.Post(() => { throw new InvalidOperationException("bad command"); });
            ticks.Add(() => { throw new InvalidOperationException("bad system"); }, 1, -1, "Targeting");
            ticks.Add(() => { after++; });
            ticks.Step(2);
            Expect.Equal(2, after, "the system after the failing one ran in both ticks");
            var joined = string.Join(" | ", world.Logged);
            Expect.True(joined.Contains("Ticks.Command"), "the command's error is named: " + joined);
            Expect.True(joined.Contains("Ticks.Targeting"), "the system's error is named: " + joined);
        }

        /// <summary>Two runs of the same setup give the same trace, with systems, offsets, a queue and a timer of the game's.</summary>
        public static void Deterministic(FakeWorld world)
        {
            var first = Trace(world);
            var second = Trace(world);
            Expect.True(first.Length > 100, "a trace of some length: " + first.Length);
            Expect.Equal(first, second, "the same trace");
        }

        private static string Trace(FakeWorld world)
        {
            var ticks = Make(out var scope);
            var trace = new System.Text.StringBuilder();
            var seed = 7;
            ticks.Add(() =>
            {
                seed = (seed * 31 + 11) % 1009;
                trace.Append("m").Append(seed).Append(' ');
                if (seed % 5 == 0)
                {
                    var posted = seed;
                    ticks.Post(() => { trace.Append("q").Append(posted).Append(' '); });
                }
            });
            ticks.AddRate(() => { trace.Append("t").Append(ticks.Tick).Append(' '); }, 10);
            ticks.AddRate(() => { trace.Append("u").Append(ticks.Tick).Append(' '); }, 10);
            ticks.AddRate(() => { trace.Append("i").Append(ticks.Tick).Append(' '); }, 5);
            world.Advance(2.01f);
            scope.End();
            return trace.ToString();
        }

        /// <summary>The master timer ticks 30 times a second by default, any rate that is given otherwise, and stops when the scope ends.</summary>
        public static void MasterTimer(FakeWorld world)
        {
            var ticks = Make(out var scope);
            var ran = 0;
            ticks.Add(() => { ran++; });
            world.Advance(1.01f);
            Expect.Equal(30, ran, "30 in a second");
            Expect.Equal(30, ticks.PerSecond, "the default rate");
            var other = Ticks.Create(scope, 10);
            var slow = 0;
            other.Add(() => { slow++; });
            world.Advance(1.01f);
            Expect.Equal(10, slow, "10 in a second");
            scope.End();
            Expect.True(ticks.HasEnded && other.HasEnded, "ended with the scope");
            world.Advance(1.0f);
            Expect.Equal(60, ran, "no more after the end");
            ticks.Post(() => { ran = -1; });
            ticks.Step(1);
            Expect.Equal(60, ran, "an ended Ticks takes no commands");
        }

        /// <summary>A scope that ends in a tick stops the rest of that tick.</summary>
        public static void EndInsideTick(FakeWorld world)
        {
            var ticks = Make(out var scope);
            var ran = 0;
            ticks.Add(() => { scope.End(); });
            ticks.Add(() => { ran++; });
            world.Advance(0.2f);
            Expect.Equal(0, ran, "nothing after the end");
            Expect.Equal(0, ticks.SystemCount, "no systems");
        }
    }
}
