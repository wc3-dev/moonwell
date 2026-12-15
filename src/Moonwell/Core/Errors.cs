using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Moonwell
{
    /// <summary>Reports an error from a hook to the screen and the log, and throttles an error that repeats.</summary>
    internal static class Errors
    {
        /// <summary>How many distinct errors are remembered; every error past them is counted together, under one count.</summary>
        private const int MaxKeys = 100;

        /// <summary>How many times each remembered error has happened, keyed by its label and message.</summary>
        [InStep("only decides whether this machine prints and logs an error again; an error inside Local.For is reported on that machine alone (Local.For), and nothing that changes the game reads the count")]
        private static readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        /// <summary>How many errors have happened that are not remembered, as a hundred other errors came first: one count for them all, so a storm of errors whose messages change is throttled too and does not write the log file at every error.</summary>
        [InStep("only decides whether this machine prints and logs an error again, as counts does")]
        private static int unremembered;

        /// <summary>Told of every error reported, before it is shown or throttled: the label, the error, and whether Moonwell itself saw the mistake (a refusal) rather than code throwing. A Simulation sets it, to keep what the map reported and to catch a raw native's failure in the map's code. Reset clears it.</summary>
        internal static Action<string, Exception, bool>? Reported;

        /// <summary>Reports an error from a hook, shown at its first time and then at every power of ten. An error past the hundred remembered is shown, with no count, at the first time and every power of ten of the count of all such errors.</summary>
        internal static void Report(string label, Exception error)
        {
            Report(label, error, null, true);
        }

        /// <summary>Reports an error from a member of an object, labelled with the object's class and the member (".OnTick"). In a development build with the debug mode on, its first showing halts and selects the object (decision 265).</summary>
        internal static void Report(object subject, string member, Exception error)
        {
            Report(Names.NameOf(subject) + member, error, subject, true);
        }

        /// <summary>Reports a mistake Moonwell itself saw, as Report does, but never halts the debug mode: only code that threw does (the gate of 11-10, where a leak report halted the game).</summary>
        internal static void Warn(string label, Exception error)
        {
            Report(label, error, null, false);
        }

        /// <summary>Reports a mistake Moonwell itself saw in a member of an object, as Report does, but never halts the debug mode.</summary>
        internal static void Warn(object subject, string member, Exception error)
        {
            Report(Names.NameOf(subject) + member, error, subject, false);
        }

        private static void Report(string label, Exception error, object? subject, bool halts)
        {
#if DEBUG
            const bool release = false;
#else
            const bool release = true;
#endif
            Reported?.Invoke(label, error, !halts);
            var where = Where(error);
            var key = label + "\n" + error.Message + "\n" + First(where);
            var times = 1;
            var first = false;
            bool shows;
            if (counts.TryGetValue(key, out var seen))
            {
                times = seen + 1;
                counts[key] = times;
                shows = ShowsAt(times);
            }
            else if (counts.Count < MaxKeys)
            {
                counts[key] = 1;
                shows = true;
                first = true;
            }
            else
            {
                unremembered++;
                shows = ShowsAt(unremembered);
            }

            if (shows)
            {
                Runtime.World.Print(ScreenLine(label, error.Message, times, release, where));
                Runtime.World.Log(LogLine(label, error.Message, times, where));
            }
            if (first && halts)
            {
                FirstShown(subject);
            }
        }

        /// <summary>
        /// Reports an error raised before the runtime ran, while the map loads (the map class's constructor): it is written to the log
        /// at once, and shown on the screen at the game's first moment, as the game shows nothing a map prints while it loads. Not
        /// throttled, and it halts nothing.
        /// </summary>
        internal static void ReportEarly(string label, Exception error)
        {
#if DEBUG
            const bool release = false;
#else
            const bool release = true;
#endif
            Reported?.Invoke(label, error, false);
            var where = Where(error);
            Runtime.World.Log(LogLine(label, error.Message, 1, where));
            var line = ScreenLine(label, error.Message, 1, release, where);
            Engine.NativeWorld.Later(() => Runtime.World.Print(line));
        }

        /// <summary>An error's first showing, in a development build: the debug mode may halt on it; a release build leaves the call out.</summary>
        [Conditional("DEBUG")]
        [InStep("the debug mode halts at an error shown on every machine, so every machine halts; one shown inside Local.For halts none (DebugSession.ErrorShown)")]
        private static void FirstShown(object? subject)
        {
#if DEBUG
            DebugSession.ErrorShown(subject);
#endif
        }

#if DEBUG
        /// <summary>Whether an event with no unit was told this game.</summary>
        private static bool noUnitTold;
#endif

        /// <summary>
        /// In a development build, once for each game, a line that the game gave an event no unit (a damage event with no target, a
        /// death with no dying unit), with what is known of it: the stage, the amount, the source's name and the game time. The
        /// event is let pass by; a release build says nothing.
        /// </summary>
        [Conditional("DEBUG")]
        internal static void NoUnit(string stage, float amount, unit? source)
        {
#if DEBUG
            if (noUnitTold)
            {
                return;
            }

            noUnitTold = true;
            var from = source == null ? "no source" : Runtime.World.UnitNameOf(source);
            Runtime.World.Print("Moonwell: the game gave a " + stage + " event no unit, let pass (amount " + amount + ", source " + from + ", at " + Game.Time + " s); it is told once for each game");
            Runtime.World.Log("Moonwell: note: the game gave a " + stage + " event no unit, let pass (amount " + amount + ", source " + from + ", at " + Game.Time + " s)");
#endif
        }

        /// <summary>Tells something that is no mistake, once: a plain line on the screen, not the red one of an error, and one in the log. A repeat of the same text is left out.</summary>
        internal static void Note(string message)
        {
            var key = "note\n" + message;
            if (counts.ContainsKey(key) || counts.Count >= MaxKeys)
            {
                return;
            }

            counts[key] = 1;
            Runtime.World.Print("Moonwell: " + message);
            Runtime.World.Log("Moonwell: note: " + message);
        }

        /// <summary>Reports a call the runtime refuses, in every build, as an error raised at the call, so the log names the map's line: one of the few checks whose failure would freeze the game or break Moonwell's own lists (decision 74). The caller then leaves things as they were.</summary>
        internal static void Refuse(string label, string message)
        {
            try
            {
                throw new MoonwellException(message);
            }
            catch (MoonwellException error)
            {
                Warn(label, error);
            }
        }

        /// <summary>Forgets every error count; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            counts.Clear();
            unremembered = 0;
#if DEBUG
            noUnitTold = false;
#endif
            Reported = null;
        }

        /// <summary>
        /// The C# locations an error was raised at, innermost first, one a line; empty when none is known. In Lua MoonwellWhere
        /// (moonwell.lua) reads what the exception's traceback recorded; .NET has none.
        /// </summary>
        /// @CSharpLua.Template = "MoonwellWhere({0})"
        internal static string Where(Exception error)
        {
            return string.Empty;
        }

        /// <summary>The line appended to the log for an error, with every location an error's Where gave.</summary>
        internal static string LogLine(string label, string message, int times, string where)
        {
            var line = Head(label, times) + ": " + message;
            if (where.Length == 0)
            {
                return line;
            }

            var newline = where.IndexOf('\n');
            if (newline < 0)
            {
                return line + " (" + where + ")";
            }

            return line + " (" + where.Substring(0, newline) + ", from " + where.Substring(newline + 1).Replace("\n", ", ") + ")";
        }

        /// <summary>The line shown on the screen for an error, with its innermost location; a release build leaves the message out.</summary>
        internal static string ScreenLine(string label, string message, int times, bool release, string where)
        {
            var first = First(where);
            var location = first.Length == 0 ? string.Empty : " (" + first + ")";
            if (release)
            {
                return "|cffff4040" + Head(label, times) + "|r" + location;
            }

            return "|cffff4040" + Head(label, times) + ":|r " + message + location;
        }

        /// <summary>Whether an error that has happened this many times is shown: 1, 10, 100, 1000 and every power of ten.</summary>
        internal static bool ShowsAt(int times)
        {
            if (times < 1)
            {
                return false;
            }

            var rest = times;
            while (rest % 10 == 0)
            {
                rest /= 10;
            }

            return rest == 1;
        }

        /// <summary>The innermost of the locations, or empty.</summary>
        private static string First(string where)
        {
            var newline = where.IndexOf('\n');
            return newline < 0 ? where : where.Substring(0, newline);
        }

        /// <summary>The start of an error's line, with the count once it has repeated.</summary>
        private static string Head(string label, int times)
        {
            if (times == 1)
            {
                return "Moonwell: " + label + " failed";
            }

            return "Moonwell: " + label + " failed " + times + " times";
        }
    }
}
