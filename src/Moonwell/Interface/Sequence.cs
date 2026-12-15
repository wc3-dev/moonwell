using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A method that yields what it waits for, run in a scope with <c>scope.Run(Steps())</c>: the steps up to each
    /// <c>yield return</c> run at once, then again when what it yielded is over. It is a scope: what is made on it ends with it,
    /// at the method's end, at End, and with the scope that runs it. An error the method throws is reported as one in a timer
    /// is, and ends the sequence.
    /// </summary>
    public sealed class Sequence : Scope
    {
        private readonly IEnumerable<Wait> source;

        private IEnumerator<Wait>? steps;

        internal Sequence(IEnumerable<Wait> source)
        {
            this.source = source;
        }

        /// <summary>The next step: runs the method up to its next yield, and waits for what it yields; at its end the sequence ends.</summary>
        internal void Next()
        {
            if (ending || HasEnded)
            {
                return;
            }

            var more = false;
            var stepped = false;
            try
            {
                steps ??= source.GetEnumerator();
                more = steps.MoveNext();
                stepped = true;
            }
            finally
            {
                // A method that threw ends the sequence too; the scheduler reports the error as one of a timer's. What threw is not disposed.
                if (!more)
                {
                    if (!stepped)
                    {
                        steps = null;
                    }

                    End();
                }
            }

            if (!more || ending || HasEnded)
            {
                return;
            }

            var wait = steps!.Current;
            if (wait == null)
            {
                OwnAfter(0.0f, Next);
                return;
            }

            wait.Await(this, Next);
        }

        /// <summary>Lets the method run its finally blocks.</summary>
        internal override void Finish()
        {
            if (steps != null)
            {
                try
                {
                    steps.Dispose();
                }
                catch (Exception error)
                {
                    Errors.Report(this, ".Run", error);
                }
            }
        }
    }
}
