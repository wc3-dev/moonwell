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

        /// <summary>Whether the method is running a step now; a sequence ended from inside it lets the method finish the step and disposes it then.</summary>
        private bool running;

        /// <summary>The next step: runs the method up to its next yield, and waits for what it yields; at its end the sequence ends.</summary>
        internal void Next()
        {
            if (ending || HasEnded)
            {
                return;
            }

            var more = false;
            var stepped = false;
            running = true;
            try
            {
                steps ??= source.GetEnumerator();
                more = steps.MoveNext();
                stepped = true;
            }
            finally
            {
                running = false;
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
                // Ended from inside the step: its finally blocks run now, once the step has returned.
                Release();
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

        /// <summary>Lets the method run its finally blocks, unless it is running a step, which disposes it when it returns.</summary>
        internal override void Finish()
        {
            if (!running)
            {
                Release();
            }
        }

        private void Release()
        {
            var done = steps;
            steps = null;
            if (done != null)
            {
                try
                {
                    done.Dispose();
                }
                catch (Exception error)
                {
                    Errors.Report(this, ".Run", error);
                }
            }
        }
    }
}
