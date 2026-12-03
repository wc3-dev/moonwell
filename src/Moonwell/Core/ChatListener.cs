using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A reaction to every chat line a scope made with <c>Chat((player, text) => ...)</c>: it hears each line any person types, a
    /// command or plain text, on every machine, until it or its scope ends. On one line the chat commands run first, then the
    /// listeners, each the oldest first.
    /// </summary>
    public sealed class ChatListener : Scoped
    {
        private static List<ChatListener>? made;
        private static bool hearing;

        private readonly Action<Player, string> heard;

        private ChatListener(Action<Player, string> heard)
        {
            this.heard = heard;
        }

        /// <summary>How many listeners are kept: those not ended, and those ended while a line is heard.</summary>
        internal static int Count => made?.Count ?? 0;

        /// <summary>Makes a listener in a scope, and listens for every person's chat from the first one on.</summary>
        internal static ChatListener Make(Scope scope, Action<Player, string> heard)
        {
            var listener = new ChatListener(heard);
            if (made == null)
            {
                made = new List<ChatListener>();
            }

            made.Add(listener);
            ChatCommand.Listen();
            scope.Adopt(listener);
            return listener;
        }

        /// <summary>A person typed a chat line: each listener runs, the oldest first, with the text as the game gives it.</summary>
        internal static void Heard(Player from, string text)
        {
            if (made == null)
            {
                return;
            }

            // A listener may make or end listeners: those made during the line wait for the next, and those ended leave after it.
            var count = made.Count;
            hearing = true;
            try
            {
                for (var i = 0; i < count; i++)
                {
                    var listener = made[i];
                    if (listener.HasEnded)
                    {
                        continue;
                    }

                    try
                    {
                        listener.heard(from, text);
                    }
                    catch (Exception error)
                    {
                        Errors.Report("Chat", error);
                    }
                }
            }
            finally
            {
                hearing = false;
            }

            var kept = 0;
            for (var i = 0; i < made.Count; i++)
            {
                if (!made[i].HasEnded)
                {
                    made[kept++] = made[i];
                }
            }

            made.RemoveRange(kept, made.Count - kept);
        }

        /// <summary>Leaves the list of listeners, at once or, while a line is being heard, once it has been.</summary>
        internal override void Finish()
        {
            if (!hearing)
            {
                made?.Remove(this);
            }
        }

        /// <summary>Forgets the listeners; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            made = null;
            hearing = false;
        }
    }
}
