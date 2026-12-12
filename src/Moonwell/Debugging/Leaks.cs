#if DEBUG
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// Leak tracking in a development build (decision 262): a scope that keeps growing, and ended objects still held. The raw
    /// handle counts are moonwell.lua's (MoonwellHandle*), as only Lua sees the natives.
    /// </summary>
    internal static class Leaks
    {
        /// <summary>The children a scope holds when it is first reported, unless the map sets another (Map.ScopeLeakBudget).</summary>
        internal const int ScopeReportDefault = 500;

        /// <summary>The children a scope holds when it is first reported; it is reported again at each doubling. Read at each add, not copied into a scope, so a scope made before the map's budget was installed uses it too.</summary>
        internal static int ScopeReportAt { get; private set; } = ScopeReportDefault;

        /// <summary>The ended objects still held when they are first reported; again at each doubling.</summary>
        internal const int HeldReportAt = 100;

        /// <summary>The seconds since its end before an object still held counts.</summary>
        internal const float HeldAge = 60.0f;

        /// <summary>The sweeps between two checks of the ended objects: the sweep runs every 0.25 s, so every 10 s.</summary>
        internal const int CheckEverySweeps = 40;

        private static int heldReportAt = HeldReportAt;
        private static int sweeps;

        /// <summary>The ended objects still held at the last check.</summary>
        internal static int Held { get; private set; }

        /// <summary>Forgets every count; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            ScopeReportAt = ScopeReportDefault;
            heldReportAt = HeldReportAt;
            sweeps = 0;
            Held = 0;
            HeldObjects.Reset();
        }

        /// <summary>Takes the map's budget for the scope report; a budget under 1 is reported and the 500 stays.</summary>
        internal static void SetScopeBudget(int budget)
        {
            if (budget < 1)
            {
                Dev.Report("Map.ScopeLeakBudget", "is " + budget + ", which is under 1: the default " + ScopeReportDefault + " is kept");
                return;
            }

            ScopeReportAt = budget;
        }

        /// <summary>Whether a child is a timer of Moonwell's own work (OwnAfter, OwnEvery, OwnClose), which the leak report does not count: they come and go with what Moonwell does for the map.</summary>
        internal static bool IsOwnTimer(Scoped child)
        {
            var timer = child as Timer;
            return timer != null && timer.own;
        }

        /// <summary>
        /// A scope's children reached the count it is reported at, those of Moonwell's own timers left out: reported with what it
        /// holds by kind and, when timers of the map are among them, the line that made the most of them (the report is not
        /// raised at the line that made the newest, which may be any); reported again at twice as many.
        /// </summary>
        internal static void ScopeGrew(Scope scope)
        {
            var held = scope.count - scope.ownCount;
            scope.leakAt = held * 2;
            var label = Names.NameOf(scope) + ".Leak";
            var message = "holds " + DebugPanel.Count(held) + " things it has not ended (" + KindsOf(scope) + "); something made in it is never ended";
            var line = MostMadeLine(scope);
            if (line.Length > 0)
            {
                Errors.Warn(label, new MoonwellException(message + "; most were made at " + line));
                return;
            }

            Dev.Report(label, message);
        }

        /// <summary>"Spells/Rage.cs:12 (480 timers)" for the line that made the most of a scope's timers of the map's own, or empty when none is known (.NET knows no lines).</summary>
        internal static string MostMadeLine(Scope scope)
        {
            var lines = new List<int>();
            var counts = new List<int>();
            for (var k = scope.childSlots.Count - 1; k >= 0; k--)
            {
                var timer = scope.childSlots[k] as Timer;
                if (timer == null || timer.own || timer.madeLine == 0)
                {
                    continue;
                }

                var at = lines.IndexOf(timer.madeLine);
                if (at < 0)
                {
                    lines.Add(timer.madeLine);
                    counts.Add(1);
                }
                else
                {
                    counts[at]++;
                }
            }

            var best = -1;
            for (var i = 0; i < lines.Count; i++)
            {
                if (best < 0 || counts[i] > counts[best])
                {
                    best = i;
                }
            }

            if (best < 0)
            {
                return string.Empty;
            }

            var name = Profiler.LineName(lines[best]);
            return name.Length == 0 ? string.Empty : name + " (" + DebugPanel.Count(counts[best]) + " timers)";
        }

        /// <summary>An actor or component ended: kept weakly, to see whether it is still held a minute on.</summary>
        internal static void Ended(Scoped obj)
        {
            if (obj is Actor || obj is Component)
            {
                HeldObjects.Add(obj, Runtime.World.Now());
            }
        }

        /// <summary>Runs with every sweep: every 10 s it drops a canary and counts the ended objects still held, and reports them at 100 and each doubling, with the tables that hold them when Lua's walk finds them.</summary>
        internal static void Swept()
        {
            sweeps++;
            if (sweeps % CheckEverySweeps != 0)
            {
                return;
            }

            var now = Runtime.World.Now();
            Held = HeldObjects.Count(now, HeldAge);
            HeldObjects.Canary(now);
            if (Held >= heldReportAt)
            {
                heldReportAt = Held * 2;
                // Only at a report: the walk over every table is slow.
                var holders = HeldObjects.Holders();
                Dev.Report("Moonwell.Leak", DebugPanel.Count(Held) + " objects that ended over a minute ago are still held by code (" + HeldObjects.Summary() + (holders.Length > 0 ? "; held by " + holders : string.Empty) + "); let go of what has ended");
            }
        }

        /// <summary>Starts counting the game's handles as natives make and destroy them, before Moonwell makes any: moonwell.debug.lua wraps the natives. .NET has none.</summary>
        /// @CSharpLua.Template = "MoonwellHandlesInstall()"
        internal static void CountHandles()
        {
        }

        /// <summary>"trigger 120, effect 40, location 12": the kinds of handle alive (made less destroyed), the most first; empty in .NET.</summary>
        /// @CSharpLua.Template = "MoonwellHandlesLine()"
        internal static string HandlesLine()
        {
            return string.Empty;
        }

        /// <summary>What a scope holds, by class, the most first: "Timer 480, Effect 20".</summary>
        internal static string KindsOf(Scope scope)
        {
            var names = new List<string>();
            var counts = new List<int>();
            for (var k = scope.childSlots.Count - 1; k >= 0; k--)
            {
                var child = scope.childSlots[k];
                if (child == null || IsOwnTimer(child))
                {
                    continue;
                }

                var name = Names.NameOf(child);
                var at = names.IndexOf(name);
                if (at < 0)
                {
                    names.Add(name);
                    counts.Add(1);
                }
                else
                {
                    counts[at]++;
                }
            }

            return Kinds(names, counts);
        }

        /// <summary>Names and their counts as "Timer 480, Effect 20": the most first, then by name, at most five, and how many other kinds there are.</summary>
        internal static string Kinds(List<string> names, List<int> counts)
        {
            var order = new List<int>();
            for (var i = 0; i < names.Count; i++)
            {
                var at = 0;
                while (at < order.Count && (counts[order[at]] > counts[i] || (counts[order[at]] == counts[i] && string.CompareOrdinal(names[order[at]], names[i]) < 0)))
                {
                    at++;
                }

                order.Insert(at, i);
            }

            var text = string.Empty;
            for (var i = 0; i < order.Count && i < 5; i++)
            {
                text = text + (i > 0 ? ", " : string.Empty) + names[order[i]] + " " + DebugPanel.Count(counts[order[i]]);
            }

            if (order.Count > 5)
            {
                text = text + " and " + (order.Count - 5) + " other kinds";
            }

            return text;
        }
    }
}
#endif
