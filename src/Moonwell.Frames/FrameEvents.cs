using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    public abstract partial class Frame
    {
        /// <summary>Adds a handler, and listens for its kinds of event; nothing once the frame has ended.</summary>
        internal void Subscribe<T>(ref List<T>? handlers, T? handler, int kind, int other)
            where T : class
        {
            if (HasEnded || handler == null)
            {
                return;
            }

            handlers ??= new List<T>();
            handlers.Add(handler);
            Listen(kind);
            Listen(other);
        }

        /// <summary>Takes a handler away.</summary>
        internal void Unsubscribe<T>(List<T>? handlers, T? handler)
            where T : class
        {
            if (handlers != null && handler != null)
            {
                handlers.Remove(handler);
            }
        }

        /// <summary>Listens for a kind of event: the first makes the frame take the mouse; the game frame is registered once it is made.</summary>
        internal void Listen(int kind)
        {
            var first = listened == 0;
            listened |= 1 << kind;
            if (first)
            {
                PrepareMouse();
            }

            if (handle != null)
            {
                FramesSystem.Events.Own(this);
            }
        }

        /// <summary>Makes the frame take the mouse once it is listened to; a kind that does not take it on its own does more.</summary>
        internal virtual void PrepareMouse()
        {
        }

        /// <summary>Runs an event of the frame's for a player: the kinds every frame has here, the rest in the kinds'.</summary>
        internal virtual void Receive(int kind, Player who, float value, string text)
        {
            if (kind == FrameEvents.Wheel)
            {
                Raise(wheeled, who, (int)(value / 120.0f), "Wheel");
            }
        }

        /// <summary>Gives the keyboard back to the game after a click, on the clicking player's machine only (decision 161): a clicked frame keeps it, and the hotkeys stop (seen). Not for a frame the map has turned off, which giving back would turn on again, nor for one that keeps the keyboard (KeepsKeyboard).</summary>
        internal void GiveKeyboardBack(Player who)
        {
            var mouse = MouseHandle;
            if (!keepsKeyboard && mouse != null && Runtime.World.IsLocal(who.Handle) && IsEnabledFor(who))
            {
                FramesSystem.World.ReleaseKeyboard(mouse);
            }
        }

        /// <summary>Runs each handler, in the order added; one that throws is reported with the frame and the event, and the rest still run.</summary>
        internal void Raise(List<Action<Player>>? handlers, Player who, string name)
        {
            if (handlers == null || HasEnded)
            {
                return;
            }

            var now = handlers.ToArray();
            for (var i = 0; i < now.Length; i++)
            {
                try
                {
                    now[i](who);
                }
                catch (Exception error)
                {
                    Errors.Report(this, "." + name, error);
                }
            }
        }

        /// <summary>Runs each handler with a value, as Raise does.</summary>
        internal void Raise<T>(List<Action<Player, T>>? handlers, Player who, T value, string name)
        {
            if (handlers == null || HasEnded)
            {
                return;
            }

            var now = handlers.ToArray();
            for (var i = 0; i < now.Length; i++)
            {
                try
                {
                    now[i](who, value);
                }
                catch (Exception error)
                {
                    Errors.Report(this, "." + name, error);
                }
            }
        }
    }
}
