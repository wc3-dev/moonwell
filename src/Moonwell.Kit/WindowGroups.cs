using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    /// <summary>The windows that have a Group or close on Esc: one open at a time in a group, for each player, and Esc closing what is open (decision 212).</summary>
    internal static class WindowGroups
    {
        private static readonly List<Window> members = new List<Window>();

        /// <summary>The game the members belong to; a new game (a test's) starts with none, as KitTicks does.</summary>
        private static Game? game;

        /// <summary>Adds a window, once, and has Esc heard when it closes on it.</summary>
        internal static void Join(Window window)
        {
            Renew();
            Sweep();
            if (!members.Contains(window))
            {
                members.Add(window);
            }

            if (window.closesOnEscape)
            {
                FramesSystem.Drags.ListenEscaped(Escaped);
            }
        }

        /// <summary>A window of a group was shown: hides the others of its group that a player of its has on their screen, the ones shown to that player or to everyone.</summary>
        internal static void Opened(Window window)
        {
            Renew();
            Sweep();
            for (var i = members.Count - 1; i >= 0; i--)
            {
                var other = members[i];
                if (other != window && other.group == window.group && other.rooted && other.Visible && Together(other, window))
                {
                    other.Visible = false;
                }
            }
        }

        /// <summary>Whether a player sees both: one is shown to everyone, or both to the same player.</summary>
        private static bool Together(Window one, Window other)
        {
            return one.player == null || other.player == null || one.player == other.player;
        }

        /// <summary>A player pressed Esc: every open window of theirs that closes on it is hidden and runs Closed.</summary>
        private static void Escaped(Player who)
        {
            Renew();
            Sweep();
            var open = new List<Window>();
            for (var i = 0; i < members.Count; i++)
            {
                var window = members[i];
                if (!window.HasEnded && window.closesOnEscape && window.rooted && window.Visible && (window.player == null || window.player == who))
                {
                    open.Add(window);
                }
            }

            for (var i = 0; i < open.Count; i++)
            {
                if (!open[i].HasEnded)
                {
                    open[i].Close(who);
                }
            }
        }

        /// <summary>How many windows it keeps; those that ended are let go at the next Join, Opened or Escaped.</summary>
        internal static int Count => members.Count;

        /// <summary>Lets go of the windows that ended, so a map that makes and ends many keeps only the living.</summary>
        private static void Sweep()
        {
            for (var i = members.Count - 1; i >= 0; i--)
            {
                if (members[i].HasEnded)
                {
                    members.RemoveAt(i);
                }
            }
        }

        private static void Renew()
        {
            if (game != Game.Instance)
            {
                game = Game.Instance;
                members.Clear();
            }
        }
    }
}
