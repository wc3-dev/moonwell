using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell.Engine
{
    /// <summary>
    /// Drag and drop (decision 210): a click picks up a draggable frame, and a click on a frame listened to for Dropped drops
    /// it there. Right-click, Esc or a left click on anything else puts it back. A frame gives no mouse down or up (seen
    /// 11-07), so a drag is two clicks. The picks, drops and put-backs come from synced events, the same on every machine;
    /// the icon that follows the cursor is made on every machine, shown and moved on the dragger's alone. It is two game
    /// frames, of which one shows at a time: one over the HUD, where a frame is squashed or not drawn past the 4:3 middle, and
    /// one on the whole width, which draws whole there, but beneath the HUD (J81, seen 11-30).
    /// </summary>
    internal sealed class Drags
    {
        /// <summary>A player's icon: its two game frames, and which shows on this machine.</summary>
        private sealed class Icon
        {
            internal readonly framehandle Over;

            internal readonly framehandle Wide;

            /// <summary>The one that shows on this machine; null when neither does, as on every machine but the dragger's.</summary>
            [MachineLocal]
            internal framehandle? Shown;

            internal Icon(framehandle over, framehandle wide)
            {
                Over = over;
                Wide = wide;
            }
        }

        /// <summary>How often the icon follows the cursor, in seconds.</summary>
        internal const float FollowEvery = 1.0f / 32.0f;

        /// <summary>The icon's side when the frame held has no size of the map's.</summary>
        internal const float IconSize = 0.04f;

        /// <summary>How long a left release waits for a click on a frame before it puts the frame back: the click comes in the same instant as the release (seen 11-07).</summary>
        internal const float ClickWait = 0.1f;

        /// <summary>The frame each player holds, by slot.</summary>
        private readonly Dictionary<int, Frame> held = new Dictionary<int, Frame>();

        /// <summary>Each player's icon, by slot, made at their first pick.</summary>
        private Dictionary<int, Icon> icons = new Dictionary<int, Icon>();

        /// <summary>The slots whose left release waits for a click.</summary>
        private readonly HashSet<int> released = new HashSet<int>();

        private bool listening;

        private bool listeningEscape;

        /// <summary>What hears every player's Esc besides the put-back, with the player; null when nothing does.</summary>
        private Action<Player>? escaped;

        private Timer? follow;

        /// <summary>Listens for every player's mouse releases and Esc, once: at the first draggable frame or drop target. Does nothing inside Local.For and leaves the listening undone, as the triggers it makes would exist on that machine only; a frame that is draggable or has Dropped handlers asks again when its game frame is made, on every machine, and a later call outside a local block listens.</summary>
        internal void Listen()
        {
            if (listening || Local.Depth > 0)
            {
                return;
            }

            listening = true;
            FramesSystem.World.ListenMouseUp(MouseUp);
            ListenEsc();
        }

        /// <summary>Has every player's Esc run the handler, after the put-back, from now on; the one handler a map's window group gives. Listens for Esc at once, apart from the mouse: a call inside Local.For only keeps the handler, and the next call outside listens.</summary>
        internal void ListenEscaped(Action<Player> handler)
        {
            escaped = handler;
            if (Local.Depth == 0)
            {
                ListenEsc();
            }
        }

        /// <summary>One trigger for Esc, made once.</summary>
        private void ListenEsc()
        {
            if (listeningEscape)
            {
                return;
            }

            listeningEscape = true;
            FramesSystem.World.ListenEscape(Escape);
        }

        /// <summary>The frame a player holds; null when none.</summary>
        internal Frame? HeldBy(Player who)
        {
            return held.TryGetValue(who.Slot, out var frame) ? frame : null;
        }

        /// <summary>A player clicked a frame: true when the drag took the click (a pick, a drop or a put-back on the frame held), so nothing else runs.</summary>
        internal bool Clicked(Frame frame, Player who)
        {
            released.Remove(who.Slot);
            if (!held.TryGetValue(who.Slot, out var holding))
            {
                if (!CanPick(frame))
                {
                    return false;
                }

                Pick(frame, who);
                return true;
            }

            if (frame == holding)
            {
                PutBack(who);
                return true;
            }

            if (frame.dropped != null && frame.dropped.Count > 0)
            {
                PutBack(who);
                frame.Raise(frame.dropped, who, holding, "Dropped");
                return true;
            }

            if (CanPick(frame))
            {
                Pick(frame, who);
                return true;
            }

            PutBack(who);
            return false;
        }

        /// <summary>Whether a click picks the frame up: it is draggable and has an icon to draw under the cursor, so an empty slot only takes drops.</summary>
        private static bool CanPick(Frame frame)
        {
            return frame.draggable && frame.DragTexture() != "";
        }

        /// <summary>A saved game loaded and took the icons: every drag is put back, and the icons are made anew at the next pick.</summary>
        internal void Loaded()
        {
            held.Clear();
            released.Clear();
            icons = new Dictionary<int, Icon>();
            follow?.End();
            follow = null;
        }

        private void Pick(Frame frame, Player who)
        {
            var world = FramesSystem.World;
            var icon = IconOf(who);
            world.PaintFrame(icon.Over, frame.DragTexture());
            world.PaintFrame(icon.Wide, frame.DragTexture());
            held[who.Slot] = frame;
            if (Runtime.World.IsLocal(who.Handle))
            {
                Place(icon, frame);
            }

            follow ??= Game.Instance.Every(FollowEvery, Follow);
        }

        private void PutBack(Player who)
        {
            released.Remove(who.Slot);
            if (!held.Remove(who.Slot))
            {
                return;
            }

            Show(icons[who.Slot], null);
            if (held.Count == 0)
            {
                follow?.End();
                follow = null;
            }
        }

        /// <summary>A player's icon, made on every machine at that player's first pick, a synced event, so the handles stay in step.</summary>
        private Icon IconOf(Player who)
        {
            if (icons.TryGetValue(who.Slot, out var icon))
            {
                return icon;
            }

            icon = new Icon(Made(FramesSystem.OverRoot), Made(FramesSystem.ScreenRoot));
            icons[who.Slot] = icon;
            return icon;
        }

        /// <summary>One of an icon's frames, hidden: a BACKDROP, which lets clicks through (seen 11-03), above the other frames of its layer.</summary>
        private static framehandle Made(framehandle root)
        {
            var world = FramesSystem.World;
            var made = world.MakeFrame("BACKDROP", "", root)!;
            world.LevelFrame(made, 100);
            world.ShowFrame(made, false);
            return made;
        }

        /// <summary>Shows one of an icon's frames on this machine in place of the other, or neither.</summary>
        private static void Show(Icon icon, framehandle? shown)
        {
            if (icon.Shown == shown)
            {
                return;
            }

            if (shown != null)
            {
                FramesSystem.World.ShowFrame(shown, true);
            }

            if (icon.Shown != null)
            {
                FramesSystem.World.ShowFrame(icon.Shown, false);
            }

            icon.Shown = shown;
        }

        /// <summary>Puts the icon under this machine's cursor: the frame over the HUD while all of it is within the 4:3 middle (x 0 to 0.8), else the one on the whole width. Where the cursor is not known, as in a minimised window, it stays as it was.</summary>
        private static void Place(Icon icon, Frame frame)
        {
            if (!FramesSystem.CursorAt(out var cursor))
            {
                return;
            }

            var x = cursor.X;
            var y = cursor.Y;
            var halfWidth = (frame.width > 0.0f ? frame.width : IconSize) / 2.0f;
            var halfHeight = (frame.height > 0.0f ? frame.height : IconSize) / 2.0f;
            var shown = x - halfWidth < 0.0f || x + halfWidth > 0.8f ? icon.Wide : icon.Over;
            FramesSystem.World.SpanFrame(shown, x - halfWidth, y - halfHeight, x + halfWidth, y + halfHeight);
            Show(icon, shown);
        }

        /// <summary>On every machine: puts back what a player holds once it has ended, and moves this machine's player's icon.</summary>
        private void Follow()
        {
            for (var slot = 0; slot < Player.PlayableSlots; slot++)
            {
                if (!held.TryGetValue(slot, out var frame))
                {
                    continue;
                }

                var who = Player.Get(slot);
                if (frame.HasEnded)
                {
                    PutBack(who);
                }
                else if (Runtime.World.IsLocal(who.Handle))
                {
                    Place(icons[slot], frame);
                }
            }
        }

        private void MouseUp()
        {
            var world = FramesSystem.World;
            var who = Player.Of(world.EventPlayer());
            if (who == null || !held.ContainsKey(who.Slot))
            {
                return;
            }

            if (!world.EventLeftButton())
            {
                PutBack(who);
                return;
            }

            released.Add(who.Slot);
            Game.Instance.After(ClickWait, () =>
            {
                if (released.Contains(who.Slot))
                {
                    PutBack(who);
                }
            });
        }

        private void Escape()
        {
            var who = Player.Of(FramesSystem.World.EventPlayer());
            if (who != null)
            {
                PutBack(who);
                escaped?.Invoke(who);
            }
        }
    }
}
