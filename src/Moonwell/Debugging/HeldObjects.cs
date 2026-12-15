#if DEBUG
using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// Ended objects kept weakly, to count those still held (decision 262). The collector runs on what is made, not on time: a
    /// quiet game collected nothing in 90 s (game facts, 11-10). So each check also drops a canary. One canary collected is not
    /// enough: Lua's incremental collector lets an object that ended after it was marked live survive the collection that takes
    /// a canary made after that end. A canary therefore carries the time of the latest canary seen collected when it was made
    /// (its base), and an object counts once a canary has been collected whose base is later than the object's end: the
    /// collection that took that base canary was over or sweeping when this one was made, so this one went in the next, which
    /// began after the object ended, and the object outlived it. In Lua the tables are weak tables in moonwell.debug.lua
    /// (MoonwellHeld*); .NET keeps weak references, so a test can collect.
    /// </summary>
    internal static class HeldObjects
    {
        private static List<WeakReference> objects = new List<WeakReference>();
        private static List<float> endedAt = new List<float>();
        private static List<WeakReference> canaries = new List<WeakReference>();
        private static List<float> canaryAt = new List<float>();
        private static List<float> canaryBase = new List<float>();
        private static float seenAt = float.MinValue;
        private static float confirmedAt = float.MinValue;
        private static string summary = string.Empty;

        /// <summary>Forgets everything; Leaks.Reset calls it.</summary>
        /// @CSharpLua.Template = "MoonwellHeldReset()"
        internal static void Reset()
        {
            objects = new List<WeakReference>();
            endedAt = new List<float>();
            canaries = new List<WeakReference>();
            canaryAt = new List<float>();
            canaryBase = new List<float>();
            seenAt = float.MinValue;
            confirmedAt = float.MinValue;
            summary = string.Empty;
        }

        /// <summary>Keeps an object that ended, weakly, with the time it ended.</summary>
        /// @CSharpLua.Template = "MoonwellHeldAdd({0}, {1})"
        internal static void Add(object obj, float now)
        {
            objects.Add(new WeakReference(obj));
            endedAt.Add(now);
        }

        /// <summary>Drops a canary, held by nothing, at the time, with the time of the latest canary seen collected as its base.</summary>
        /// @CSharpLua.Template = "MoonwellHeldCanary({0})"
        internal static void Canary(float now)
        {
            canaries.Add(new WeakReference(new object()));
            canaryAt.Add(now);
            canaryBase.Add(seenAt);
        }

        /// <summary>How many objects are still held that ended at least age seconds ago and before the base of a canary that has been collected; Summary then names them by class.</summary>
        /// @CSharpLua.Template = "MoonwellHeldCount({0}, {1})"
        internal static int Count(float now, float age)
        {
            for (var i = canaries.Count - 1; i >= 0; i--)
            {
                if (!canaries[i].IsAlive)
                {
                    seenAt = Math.Max(seenAt, canaryAt[i]);
                    confirmedAt = Math.Max(confirmedAt, canaryBase[i]);
                    canaries.RemoveAt(i);
                    canaryAt.RemoveAt(i);
                    canaryBase.RemoveAt(i);
                }
            }

            var names = new List<string>();
            var counts = new List<int>();
            var total = 0;
            for (var i = objects.Count - 1; i >= 0; i--)
            {
                var obj = objects[i].Target;
                if (obj == null)
                {
                    objects.RemoveAt(i);
                    endedAt.RemoveAt(i);
                    continue;
                }

                if (endedAt[i] < confirmedAt && now - endedAt[i] >= age)
                {
                    total++;
                    var name = Names.NameOf(obj);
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
            }

            summary = Leaks.Kinds(names, counts);
            return total;
        }

        /// <summary>The tables that hold the objects the last Count found, each named by its path from the globals, the most first: "held by Map.Units 24 with 78 held through them", and "7 may be held where the walk cannot see" for those it does not find. Lua walks every table reachable from _G (moonwell.debug.lua); .NET has no such walk and gives "" (shortcut: a reflection walk over static fields could name .NET's too, if a case ever needs it).</summary>
        /// @CSharpLua.Template = "MoonwellHeldHolders()"
        internal static string Holders()
        {
            return string.Empty;
        }

        /// <summary>The classes the last Count found, the most first: "Footman 120, Rage 30".</summary>
        /// @CSharpLua.Template = "MoonwellHeldSummary()"
        internal static string Summary()
        {
            return summary;
        }
    }
}
#endif
