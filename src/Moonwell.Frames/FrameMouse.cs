using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    public abstract partial class Frame
    {
        /// <summary>Whether the frame takes the mouse for everyone, so a click on it stops there; true unless set, and false for a label. A read is the same on every machine. Set to false it turns the frame off for every player; set to true it turns it on for all but a player SetEnabledFor turned it off for. To turn it off for one player use SetEnabledFor, as setting this inside Local.For is refused. Not inside Local.For.</summary>
        [LocalSafe]
        public bool Enabled
        {
            get { return enabled; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                enabled = value;
                if (handle != null)
                {
                    TakeMouse(EnabledHere());
                }
            }
        }

        /// <summary>Whether the frame takes the mouse for a player: Enabled, and not turned off for that player by SetEnabledFor. The same on every machine.</summary>
        [LocalSafe]
        public bool IsEnabledFor(Player player)
        {
            return enabled && (offFor & (1 << player.Slot)) == 0;
        }

        /// <summary>
        /// Turns the frame off for one player, or on again, the same on every machine: the way to turn a shared frame off for one
        /// player, as Enabled set inside Local.For is refused (it would leave the other machines' guard thinking the frame is on). On
        /// that player's machine the frame stops taking the mouse (an icon button draws its grey look); on the others nothing changes
        /// on screen. It is independent of Enabled: Enabled false turns the frame off for all, and Enabled true does not turn it on
        /// for a player turned off here. Only the frame itself is turned off, not its children. A click, wheel turn or edit the player
        /// sent before the turn-off reached every machine is dropped on every machine, so it does not run the choice (a race screen
        /// that turns a player's choices off once they pick). Does nothing once the frame has ended. Not inside Local.For.
        /// </summary>
        public void SetEnabledFor(Player player, bool enabled)
        {
            if (HasEnded)
            {
                return;
            }

            var bit = 1 << player.Slot;
            offFor = enabled ? offFor & ~bit : offFor | bit;
            if (handle != null && Runtime.World.IsLocal(player.Handle))
            {
                TakeMouse(EnabledHere());
            }
        }

        /// <summary>Whether the game's frame takes the mouse on this machine: Enabled, and not turned off for this machine's player. Worked out at each use, as it differs between machines.</summary>
        internal bool EnabledHere()
        {
            if (!enabled)
            {
                return false;
            }

            if (offFor == 0)
            {
                return true;
            }

            for (var slot = 0; slot < Player.MaxSlots; slot++)
            {
                if ((offFor & (1 << slot)) != 0 && Runtime.World.IsLocal(Player.Get(slot).Handle))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>A chance for a kind to keep its books when the guard drops an event: a value the map set, whose event came back after the frame was turned off, is no longer waited for.</summary>
        internal virtual void EventDropped(int kind, float value, string text)
        {
        }

        /// <summary>Whether a button, an icon button or a check box keeps the keyboard after a click. Unless set, it gives the keyboard back to the game on the clicking player's machine, so the hotkeys go on, and its tooltip and the cursor blink once (seen); set, nothing blinks, and the game's hotkeys stop until the player clicks the world (seen in the game, 11-03). False unless set.</summary>
        [LocalSafe]
        public bool KeepsKeyboard
        {
            get { return keepsKeyboard; }
            set { keepsKeyboard = value; }
        }

        /// <summary>Runs when a player turns the mouse wheel over the frame, with the player and the notches, up positive. A frame listened to takes the mouse, so a click on it stops there (decision 158). There are no events for the mouse coming onto a frame or going off it: listening for them makes the cursor and a tooltip flicker (seen 11-03). Not inside Local.For.</summary>
        public event Action<Player, int>? Wheel
        {
            add { Subscribe(ref wheeled, value, FrameEvents.Wheel, FrameEvents.Wheel); }
            remove { Unsubscribe(wheeled, value); }
        }

        internal bool draggable;

        internal string dragIcon = "";

        internal List<Action<Player, Frame>>? dropped;

        /// <summary>Whether a player can pick the frame up with a click, to drop it on a frame listened to for Dropped with another click (decision 210); false unless set. While it is held, its DragIcon follows that player's cursor, on their screen only. Right-click, Esc, a click on it again or a left click on anything else puts it back. A click that picks up or drops runs nothing else, as Clicked does not. A frame with no icon to draw, as an icon button with none, is not picked up: its click is a click.</summary>
        [LocalSafe]
        public bool Draggable
        {
            get { return draggable; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                draggable = value;
                if (value)
                {
                    Listen(FrameEvents.Click);
                    FramesSystem.Drags.Listen();
                }
            }
        }

        /// <summary>The texture that follows the cursor while the frame is held, the frame's size or 0.04 square; empty unless set, which draws an icon button's Icon or an image's Texture.</summary>
        [LocalSafe]
        public string DragIcon
        {
            get { return dragIcon; }
            set { dragIcon = value; }
        }

        /// <summary>Runs when a player drops a frame they hold on this one, with the player and the frame dropped; the frame dropped is put back first, and a click that drops runs nothing else. Synced: a handler may change the game. Not inside Local.For.</summary>
        public event Action<Player, Frame>? Dropped
        {
            add
            {
                Subscribe(ref dropped, value, FrameEvents.Click, FrameEvents.Click);
                FramesSystem.Drags.Listen();
            }

            remove { Unsubscribe(dropped, value); }
        }

        /// <summary>Makes the drags listen when the frame is draggable or has Dropped handlers, as its game frame is made or found: that happens on every machine, so the triggers land on every machine even when Draggable was set inside Local.For.</summary>
        private void ListenForDrags()
        {
            if (draggable || (dropped != null && dropped.Count > 0))
            {
                FramesSystem.Drags.Listen();
            }
        }

        /// <summary>The texture that follows the cursor while the frame is held.</summary>
        internal virtual string DragTexture()
        {
            return dragIcon;
        }

        /// <summary>Whether the frame takes the mouse for the map's sake: it is listened to, has a tooltip, or is set to catch clicks.</summary>
        internal bool WantsMouse()
        {
            return listened != 0 || tooltip != null || catchesClicks;
        }

        /// <summary>Sets whether the frame catches the clicks on it: its catcher, an empty text over it, is made or turned on, or let go once nothing else wants the mouse.</summary>
        internal void CatchClicks(bool value)
        {
            if (HasEnded || value == catchesClicks)
            {
                return;
            }

            var wanted = WantsMouse();
            catchesClicks = value;
            if (value && !wanted)
            {
                PrepareMouse();
            }
            else if (!value && wanted)
            {
                LetMouseGo();
            }
        }

        /// <summary>Gives the game again whether the frame takes the mouse once nothing the map set wants it, so a catcher over an empty panel or an image lets clicks through again.</summary>
        private void LetMouseGo()
        {
            if (handle != null && !WantsMouse())
            {
                TakeMouse(EnabledHere());
            }
        }

        /// <summary>The game's frame that takes the frame's mouse and gets its events: its own, or a catcher over it; null until there is one.</summary>
        internal virtual framehandle? MouseHandle => handle;

        /// <summary>Gives the game whether the frame takes the mouse.</summary>
        internal virtual void TakeMouse(bool on)
        {
            FramesSystem.World.EnableFrame(handle!, on);
        }
    }
}
