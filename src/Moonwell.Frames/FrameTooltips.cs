using Moonwell.Engine;

namespace Moonwell
{
    public abstract partial class Frame
    {
        /// <summary>A tooltip the game shows while a player's mouse is on the frame: made on the frame's layer for the frame's player (the screen's whole width, beneath the HUD, or over the HUD for a frame added with Screen.AddOver), above the frame unless the map places it (or below it, kept in at the screen's sides, where there is no room as it shows), and ended with the frame; setting another ends the one before. The frame takes the mouse for it, but no event is sent, as listening to the mouse's enter and leave makes a tooltip and the cursor flicker (seen 11-03). Null unless set.</summary>
        [LocalSafe]
        public Tooltip? Tooltip
        {
            get { return tooltip; }
            set
            {
                if (HasEnded || value == tooltip)
                {
                    return;
                }

                if (value != null && (value.Parent != null || value.HasEnded || value == this))
                {
                    Errors.Refuse(Names.NameOf(this) + ".Tooltip", Names.NameOf(value) + " is another frame's, has ended, or is this frame: a tooltip is one frame's, made once");
                    return;
                }

                var wanted = WantsMouse();
                var before = tooltip;
                tooltip = null;
                before?.End();
                if (value == null)
                {
                    if (wanted)
                    {
                        LetMouseGo();
                    }

                    return;
                }

                value.player = player;
                Adopt(value);
                if (value.HasEnded)
                {
                    return;
                }

                tooltip = value;
                if (!wanted)
                {
                    PrepareMouse();
                }

                if (handle != null)
                {
                    MakeTip();
                }
            }
        }

        /// <summary>
        /// Swaps two frames' tooltips without ending them, for a kit slot's SwapWith (mdlsvensson, 11-07): each goes to the other
        /// frame, a made one moved into that frame's slot, and what was tied to the frame it left is tied to the one it joins.
        /// A made tooltip cannot go to a frame not made: that is refused and nothing changes.
        /// </summary>
        internal static void SwapTooltips(Frame a, Frame b)
        {
            var tipA = a.tooltip;
            var tipB = b.tooltip;
            if (a == b || tipA == tipB || a.HasEnded || b.HasEnded)
            {
                return;
            }

            if ((tipA?.handle != null && b.MouseHandle == null) || (tipB?.handle != null && a.MouseHandle == null))
            {
                Errors.Refuse(Names.NameOf(a) + ".SwapWith", "a tooltip on the screen cannot go to a frame that is not: add both to the screen first");
                return;
            }

            a.GiveUpTooltip();
            b.GiveUpTooltip();
            b.TakeTooltip(tipA, a);
            a.TakeTooltip(tipB, b);
        }

        // Out of the tree, but not ended: its game frame stays where it is until the frame it goes to takes it.
        private void GiveUpTooltip()
        {
            var tip = tooltip;
            if (tip == null)
            {
                return;
            }

            tooltip = null;
            Unlink(tip);
            tip.Parent = null;
            if (!WantsMouse())
            {
                LetMouseGo();
            }
        }

        private void TakeTooltip(Tooltip? tip, Frame from)
        {
            if (tip == null)
            {
                return;
            }

            tip.Retie(from, this);
            if (tip.handle == null)
            {
                Tooltip = tip;
                return;
            }

            var wanted = WantsMouse();
            tip.player = player;
            Adopt(tip);
            tooltip = tip;
            if (!wanted)
            {
                PrepareMouse();
            }

            var slot = FramesSystem.SlotFor(MouseHandle!, over);
            FramesSystem.World.ParentFrame(tip.handle, slot);
            tip.parentHandle = slot;
            tip.over = over;
            tip.PlacePoints();
            tip.FadeAgain();
        }

        /// <summary>Makes the tooltip in the slot of the frame's mouse on the frame's layer (mdlsvensson, 11-03: the screen's whole width beneath the HUD, or over the HUD), above the frame unless the map placed it; a tooltip taken away, ended or left by an ended frame leaves the slot showing nothing.</summary>
        private void MakeTip()
        {
            var mouse = MouseHandle;
            if (mouse == null)
            {
                return;
            }

            var tip = tooltip!;
            if (tip.ties == null && tip.filled == null && tip.anchor == FramePoint.Center && tip.offset.X == 0.0f && tip.offset.Y == 0.0f)
            {
                tip.PlaceBy(FramePoint.Bottom, this, FramePoint.Top, 0.0f, Tips.Gap);
                FramesSystem.Tips.Watch(tip);
            }

            tip.over = over;
            tip.MakeTree(FramesSystem.SlotFor(mouse, over), player);
        }
    }
}
