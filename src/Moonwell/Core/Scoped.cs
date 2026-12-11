using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>Something a scope holds, and ends when the scope ends or when it ends by itself.</summary>
    public abstract class Scoped
    {
        /// <summary>Internal, as a map's class derives from the ones Moonwell made for it: this, in a map, would have no scope to end it.</summary>
        internal Scoped()
        {
        }

        /// <summary>The scope this object was made in, which ends it when it ends; kept after the object ends.</summary>
        [LocalSafe]
        public Scope? Parent { get; internal set; }

        /// <summary>Whether this object has ended: false inside its OnEnd, OnRemoved and OnLeave, true once its End or removal returns.</summary>
        [LocalSafe]
        public bool HasEnded { get; private set; }

        /// <summary>Its place in its parent's list of children, while it is in it.</summary>
        internal int slot = -1;

        /// <summary>Whether this object is in its parent's list of children.</summary>
        internal bool linked;

        /// <summary>Whether this object is ending; a second End while it runs does nothing.</summary>
        internal bool ending;

        /// <summary>Ends the last of a list, one by one, until it holds count and removes each: the surplus a shrinking count leaves.</summary>
        [InStep("ends only what an earlier call put in the list; a constructor's list holds none of those, so nothing ends while one runs")]
        internal static void EndSurplus<T>(List<T> list, int count)
            where T : Scoped
        {
            while (list.Count > count && list.Count > 0)
            {
                list[list.Count - 1].End();
                list.RemoveAt(list.Count - 1);
            }
        }

        /// <summary>Ends this object once: its own OnEnd, its children, then Finish. The game and the players last the whole game: ending one is refused and reported, in every build.</summary>
        public void End()
        {
            if (ending || HasEnded)
            {
                return;
            }

            if (this is Game || this is Player)
            {
                Errors.Refuse(Names.NameOf(this) + ".End", "the game and the players last the whole game: end the game with Game.Over, take a player out with Win or Lose, or end a scope of your own");
                return;
            }

            ending = true;
            try
            {
                OnEnd();
            }
            catch (Exception error)
            {
                Errors.Report(this, ".OnEnd", error);
            }

            if (this is Scope scope)
            {
                // Set first: a child adopted while they end, from a child's OnRemoved, ends at once, and is not run.
                scope.childrenEnded = true;
                while (scope.NewestChild() != null)
                {
                    var child = scope.NewestChild()!;
                    scope.Unlink(child);
                    child.End();
                }
            }

            try
            {
                Finish();
            }
            catch (Exception error)
            {
                Errors.Report(this, ".Finish", error);
            }

            HasEnded = true;
            if (linked && Parent != null)
            {
                Parent.Unlink(this);
            }
#if DEBUG
            Leaks.Ended(this);
#endif
        }

        /// <summary>Runs when the object ends, before its children end.</summary>
        protected virtual void OnEnd()
        {
        }

        /// <summary>Runs after the children have ended; empty here.</summary>
        internal virtual void Finish()
        {
        }
    }
}
