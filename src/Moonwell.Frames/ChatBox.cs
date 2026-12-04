using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    /// <summary>
    /// The game's chat box, the edit box a player types a chat line into, from player.GameUi().ChatBox: the text typed so far and
    /// Enter. It is read only: the game gives the box's text to no read and takes none from a set (BlzFrameGetText reads nothing
    /// and BlzFrameSetText changes nothing there, seen 12-03), so the box is followed by the game's events on it, which carry the
    /// whole text after each change. They come for every player's box and are taken as synced, as the frames' events are (not checked with two
    /// players), so Text reads the same on every machine. The box opens with Enter and closes with Enter or Esc, which no event tells; the game's chat event (a scope's
    /// Chat) gives the line sent.
    /// </summary>
    public sealed class ChatBox
    {
        private readonly Player player;

        private string text = "";

        /// <summary>The text before the last change: what Enter sends, as the game clears the box first.</summary>
        private string before = "";

        /// <summary>Whether a change came since the last Enter: every line sent clears the box first (seen, even an empty one), so an Enter with none before it is a second delivery of the same one.</summary>
        private bool armed;

        private List<Action<Player, string>>? textChanged;

        private List<Action<Player, string>>? submitted;

        internal ChatBox(Player player)
        {
            this.player = player;
        }

        /// <summary>What the player has typed in the box so far; empty when it is not open, as it is cleared when a line is sent or Esc closes it. The same on every machine.</summary>
        [LocalSafe]
        public string Text => text;

        /// <summary>Runs when the player changes the text, with the player and the whole text: each letter typed, Backspace, a paste, and the clearing when the line is sent (with nothing). Clearing an empty box runs nothing. Not inside Local.For.</summary>
        public event Action<Player, string>? TextChanged
        {
            add { Add(ref textChanged, value); }
            remove { Remove(textChanged, value); }
        }

        /// <summary>Runs when the player presses Enter to send a line, with the player and the line typed (empty for an empty line), after the text changed to nothing and after the game's chat event for the line. Esc, which only closes the box, runs nothing. Not inside Local.For.</summary>
        public event Action<Player, string>? Submitted
        {
            add { Add(ref submitted, value); }
            remove { Remove(submitted, value); }
        }

        /// <summary>A saved game loaded: the box is the game's again, empty.</summary>
        internal void Forget()
        {
            text = "";
            before = "";
            armed = false;
        }

        /// <summary>The game's event on the box: a change gives the whole text; Enter gives none (seen), so the line is the text before the clearing that came first.</summary>
        internal void Receive(int kind, string eventText)
        {
            if (kind == FrameEvents.TextChanged)
            {
                before = text;
                armed = true;
                if (eventText != text)
                {
                    text = eventText;
                    Raise(textChanged, eventText, "TextChanged");
                }
            }
            else if (kind == FrameEvents.TextEntered && armed)
            {
                armed = false;
                Raise(submitted, eventText.Length > 0 ? eventText : before, "Submitted");
            }
        }

        private static void Add(ref List<Action<Player, string>>? handlers, Action<Player, string>? handler)
        {
            if (handler != null)
            {
                handlers ??= new List<Action<Player, string>>();
                handlers.Add(handler);
            }
        }

        private static void Remove(List<Action<Player, string>>? handlers, Action<Player, string>? handler)
        {
            if (handlers != null && handler != null)
            {
                handlers.Remove(handler);
            }
        }

        /// <summary>Runs each handler, in the order added; one that throws is reported and the rest still run.</summary>
        private void Raise(List<Action<Player, string>>? handlers, string value, string name)
        {
            if (handlers == null)
            {
                return;
            }

            var now = handlers.ToArray();
            for (var i = 0; i < now.Length; i++)
            {
                try
                {
                    now[i](player, value);
                }
                catch (Exception error)
                {
                    Errors.Report("GameUi.ChatBox." + name, error);
                }
            }
        }
    }
}
