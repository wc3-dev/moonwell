using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace Moonwell
{
    /// <summary>One error or refusal a simulated game reported, kept whole: the screen line of a release build leaves its message out, and a throttled repeat shows nothing, but each one is here.</summary>
    public sealed class SimulatedError
    {
        internal SimulatedError(string label, Exception exception, string where, bool isRefusal, float time)
        {
            Label = label;
            Exception = exception;
            Where = where;
            IsRefusal = isRefusal;
            Time = time;
        }

        /// <summary>The label the error was reported under: the object's class and member (<c>Camp.OnTick</c>) or the call's name (<c>Label.Size</c>).</summary>
        public string Label { get; }

        /// <summary>The error's whole message.</summary>
        public string Message => Exception.Message;

        /// <summary>The exception: the one the map's code threw, or the one Moonwell raised at a call it refused.</summary>
        public Exception Exception { get; }

        /// <summary>Where it came from, innermost first, one a line: on .NET the methods that were running when it was reported, in Lua the C# locations the log names; empty when none is known.</summary>
        public string Where { get; }

        /// <summary>Whether Moonwell itself saw the mistake and refused a call (a label set too late, a level on an ability not learned), rather than the map's code throwing.</summary>
        public bool IsRefusal { get; }

        /// <summary>The game's seconds when it was reported.</summary>
        public float Time { get; }

        /// <summary>The line as the log has it: <c>Moonwell: Label failed: the message (where)</c>.</summary>
        public string Text => Errors.LogLine(Label, Message, 1, Where);

        /// <summary>The same as <see cref="Text"/>.</summary>
        public override string ToString()
        {
            return Text;
        }
    }

    /// <summary>
    /// Every error and refusal the map's game reported in a simulation, in order, whatever the build and however often the
    /// same one repeated: what the game's screen shows only the first time and every tenth power of. A release build
    /// shows a red line with no message, and this keeps the message. The checks of a development build that a release
    /// build leaves out (<c>Dev.Report</c>) are not here in a release build, as they do not run there.
    /// </summary>
    public sealed class SimulatedErrors : IEnumerable<SimulatedError>
    {
        private readonly List<SimulatedError> reported = new List<SimulatedError>();

        /// <summary>How many were reported.</summary>
        public int Count => reported.Count;

        /// <summary>The error at an index, in the order reported.</summary>
        public SimulatedError this[int index] => reported[index];

        /// <summary>Whether any was reported.</summary>
        public bool Any => reported.Count > 0;

        /// <summary>A copy of the list.</summary>
        public List<SimulatedError> ToList()
        {
            return new List<SimulatedError>(reported);
        }

        /// <summary>The errors whose label starts with the text, as <c>Label.</c> keeps those of a class.</summary>
        public List<SimulatedError> From(string label)
        {
            var found = new List<SimulatedError>();
            for (var i = 0; i < reported.Count; i++)
            {
                if (reported[i].Label.StartsWith(label, StringComparison.Ordinal))
                {
                    found.Add(reported[i]);
                }
            }

            return found;
        }

        /// <summary>Forgets what was reported, so that a later <see cref="ExpectNone"/> or a failing start sees only what comes after it.</summary>
        public void Clear()
        {
            reported.Clear();
            Thrown = 0;
        }

        /// <summary>How many of the reported ones a failing start already threw; a clear starts the count again.</summary>
        internal int Thrown;

        /// <summary>Throws <see cref="ExpectationFailed"/> with every line when anything was reported; the end of a test that wants none.</summary>
        public void ExpectNone()
        {
            if (reported.Count > 0)
            {
                throw new ExpectationFailed(Describe(0));
            }
        }

        /// <summary>Each line of the log, one a line, in order.</summary>
        public override string ToString()
        {
            return Describe(0);
        }

        internal void Add(SimulatedError error)
        {
            reported.Add(error);
        }

        internal string Describe(int from)
        {
            var text = new StringBuilder();
            text.Append(reported.Count - from).Append(reported.Count - from == 1 ? " error was reported" : " errors were reported").Append(':');
            for (var i = from; i < reported.Count; i++)
            {
                text.Append('\n').Append(reported[i].Time.ToString("0.00")).Append(" s ").Append(reported[i].Text);
            }

            return text.ToString();
        }

        /// <summary>The errors in the order reported.</summary>
        public IEnumerator<SimulatedError> GetEnumerator()
        {
            return reported.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
