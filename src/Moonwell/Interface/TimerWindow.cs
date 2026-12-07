using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// The game's timer window (top right) counting down a Moonwell Timer, in a scope, which ends it when it ends, as End does.
    /// It ends on its own once its timer has ended: a one-shot timer that ran, or one ended or stopped. Given shownTo, it is made
    /// on every machine and shown on that player's only (decision 206). Every read gives what was set or the timer's own, the
    /// same on every machine. A saved game load does nothing to it, as with Board and Dialog: the game's window and its timer
    /// are handles the save keeps. Moonwell's timers run on Moonwell's own scheduler, which the game's window cannot read, so the
    /// window counts on a native timer of its own, set again to the timer's Remaining whenever it is off by more than 0.05 s,
    /// as checked every 0.25 s. That follows a repeating timer into its next interval, Moonwell's time halting in debug mode and
    /// the timer's end. Windows stand in one row at the top right: the first made at the right end, each new one to the left of
    /// the last, not overlapping; when one ends, those made after it move right to close the gap, and a new one goes at the
    /// left end (seen 12-04). When the one at the right end ends or is hidden, the game leaves space there (seen 12-06), so the
    /// others' game windows are ended and made anew in their order, which puts them at the right end again. shortcut: the row is
    /// kept the same on every machine, so for windows shown to one player the right end is the oldest of all, displayed here or
    /// not; what the game leaves for an undisplayed window is unseen. shortcut: what a window reads in the up to 0.25 s between a repeating timer's run and its
    /// follow-up is unseen in the game; check it before a map depends on it.
    /// </summary>
    public sealed class TimerWindow : Scoped
    {
        /// <summary>How often the window checks its timer, in seconds.</summary>
        private const float Follow = 0.25f;

        /// <summary>How far the window's countdown may be off the timer's Remaining before it is set again, in seconds.</summary>
        private const float Drift = 0.05f;

        private readonly Player? shownTo;

        private string title;

        private bool visible = true;

        private Color titleColor = Color.White;

        private Color timeColor = Color.White;

        private bool titleColorSet;

        private bool timeColorSet;

        private timerdialog? handle;

        private Timer? following;

        private Scope? scope;

        private TimerWindow(string title, Timer timer, Player? shownTo)
        {
            this.title = title ?? "";
            Timer = timer;
            this.shownTo = shownTo;
        }

        /// <summary>The title, over the time.</summary>
        [LocalSafe]
        public string Title
        {
            get
            {
                return title;
            }

            set
            {
                if (!HasEnded)
                {
                    title = value ?? "";
                    if (handle != null)
                    {
                        Runtime.World.TitleTimerWindow(handle, title);
                    }
                }
            }
        }

        /// <summary>The timer the window counts down.</summary>
        [LocalSafe]
        public Timer Timer { get; }

        /// <summary>Whether the window shows. Set false, the game's window ends, so the windows made after it close the gap (for the one at the right end the others get new game windows, so their Handle changes), and the Moonwell window waits with its title, colours and player, ending with its timer as a shown one does. Set true, a new game window is made at the left end of the row, as a new one is, counting the timer's time left. A window shown only to a player shows only to them either way. Seen 12-05, the game's own hide and show overlapped.</summary>
        [LocalSafe]
        public bool Visible
        {
            get
            {
                return visible;
            }

            set
            {
                if (HasEnded || value == visible)
                {
                    return;
                }

                visible = value;
                if (!value)
                {
                    Unmake();
                }
                else if (Timer.HasEnded)
                {
                    End();
                }
                else
                {
                    Make();
                }
            }
        }

        /// <summary>The title's colour; white unless set.</summary>
        [LocalSafe]
        public Color TitleColor
        {
            get
            {
                return titleColor;
            }

            set
            {
                titleColor = value;
                titleColorSet = true;
                if (handle != null && !HasEnded)
                {
                    Runtime.World.ColorTimerWindow(handle, true, value);
                }
            }
        }

        /// <summary>The time's colour; white unless set.</summary>
        [LocalSafe]
        public Color TimeColor
        {
            get
            {
                return timeColor;
            }

            set
            {
                timeColor = value;
                timeColorSet = true;
                if (handle != null && !HasEnded)
                {
                    Runtime.World.ColorTimerWindow(handle, false, value);
                }
            }
        }

        /// <summary>The game's timer window, for anything Moonwell does not do; null for one that ended before it was made, and while it is hidden (Visible false), as the game's window is ended then. It is another one after the window at the right end of the row ends or is hidden, so read it anew then.</summary>
        [LocalSafe]
        public timerdialog? Handle => handle;

        /// <summary>
        /// Shows the game's timer window, titled, counting down a Moonwell timer, in a scope, which ends it when it ends, and
        /// returns it. Given shownTo, only that player sees it. In a scope that has ended, or for a timer that has, it ends at once.
        /// </summary>
        public static TimerWindow Show(string title, Timer timer, Scope scope, Player? shownTo = null)
        {
            var made = new TimerWindow(title, timer, shownTo);
            made.Open(scope);
            return made;
        }

        /// <summary>Whether a player sees the window: it is the one it was given to, or everyone's. The same on every machine.</summary>
        [LocalSafe]
        public bool IsShownTo(Player player)
        {
            return shownTo == null || shownTo == player;
        }

        /// <summary>Makes the game's window in the scope, titled and coloured, counting from the timer, and displays it.</summary>
        private void Open(Scope scope)
        {
            scope.Adopt(this);
            if (HasEnded)
            {
                return;
            }

            if (Timer.HasEnded)
            {
                End();
                return;
            }

            this.scope = scope;
            Make();
        }

        /// <summary>Makes the game's window with the title, colours and the timer's time left, starts its check unless it runs already, and displays it: when the window is made and each time it is shown again.</summary>
        private void Make()
        {
            handle = Runtime.World.MakeTimerWindow();
            Runtime.World.TitleTimerWindow(handle, title);
            if (titleColorSet)
            {
                Runtime.World.ColorTimerWindow(handle, true, titleColor);
            }

            if (timeColorSet)
            {
                Runtime.World.ColorTimerWindow(handle, false, timeColor);
            }

            Runtime.World.CountTimerWindow(handle, Timer.Remaining);
            following ??= scope!.OwnEvery(Follow, Check);
            TimerRow.Add(this);
            Display();
        }

        /// <summary>Displays or hides the window on this machine: shown unless hidden, and to this machine's player.</summary>
        private void Display()
        {
            if (handle != null && !HasEnded)
            {
                var here = shownTo == null || Runtime.World.IsLocal(shownTo.Handle);
                Runtime.World.DisplayTimerWindow(handle, visible && here);
            }
        }

        /// <summary>Runs on every machine, as the timer's reads do. Ends the window once the timer has, hidden or not, and sets a shown window's countdown again when it is off from the timer.</summary>
        private void Check()
        {
            if (HasEnded)
            {
                return;
            }

            if (Timer.HasEnded)
            {
                End();
                return;
            }

            if (handle == null)
            {
                return;
            }

            var remaining = Timer.Remaining;
            if (Math.Abs(Runtime.World.TimerWindowLeft(handle) - remaining) > Drift)
            {
                Runtime.World.CountTimerWindow(handle, remaining);
            }
        }

        /// <summary>Takes the game's window off every screen and destroys it and its native timer; nothing while hidden, where there is none. The check goes on, so a hidden window still ends with its timer.</summary>
        private void Unmake()
        {
            if (handle != null)
            {
                Destroy();
                TimerRow.Remove(this);
            }
        }

        /// <summary>Takes the game's window off every screen and destroys it.</summary>
        private void Destroy()
        {
            if (handle != null)
            {
                Runtime.World.DisplayTimerWindow(handle, false);
                Runtime.World.EndTimerWindow(handle);
                handle = null;
            }
        }

        /// <summary>The windows that have a game window, in the order those were made, which is the row from its right end; the same on every machine.</summary>
        internal static class TimerRow
        {
            private static readonly List<TimerWindow> row = new List<TimerWindow>();

            internal static void Reset()
            {
                row.Clear();
            }

            internal static void Add(TimerWindow window)
            {
                row.Add(window);
            }

            /// <summary>Takes out a window whose game window ended. Ending the one at the right end leaves space there (seen 12-06), so the rest are ended and made anew, all in this instant, as new windows were seen to stand from the right end.</summary>
            internal static void Remove(TimerWindow window)
            {
                var at = row.IndexOf(window);
                if (at < 0)
                {
                    return;
                }

                row.RemoveAt(at);
                if (at != 0 || row.Count == 0)
                {
                    return;
                }

                var rest = row.ToArray();
                row.Clear();
                for (var i = 0; i < rest.Length; i++)
                {
                    rest[i].Destroy();
                }

                for (var i = 0; i < rest.Length; i++)
                {
                    rest[i].Make();
                }
            }
        }

        /// <summary>Takes the window off every screen and destroys it and its native timer.</summary>
        internal override void Finish()
        {
            following?.End();
            following = null;
            Unmake();
        }
    }
}
