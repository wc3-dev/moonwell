namespace Moonwell
{
    /// <summary>
    /// The game's portrait of the first unit selected, which a map's frame can hold with Fill. The game places the portrait in
    /// a space of its own: its x and width as parts of the whole window's width, 0 at the left edge and 0.8 at the right, in
    /// classic and Reforged graphics alike (seen 11-13 and 14), so Moonwell works out the frame's place and squeezes it for
    /// the window's shape on its player's machine.
    /// </summary>
    public sealed class PortraitPiece : GamePiece
    {
        /// <summary>The map frame the portrait fills; null unless Fill was called.</summary>
        private Frame? filling;

        /// <summary>Whether this machine has stopped the game placing its HUD again, as the portrait moved after it was not seen to vanish (seen 11-13).</summary>
        [MachineLocal]
        internal bool moved;

        /// <summary>The size the game gave the portrait before this machine moved it, read then; 0 by 0 when none could be read.</summary>
        [MachineLocal]
        private float firstWidth, firstHeight;

        [MachineLocal]
        private bool captured;

        private bool pictureVisible = true;

        /// <summary>Whether this machine has the picture scaled to nothing.</summary>
        [MachineLocal]
        private bool pictureOff;

        internal PortraitPiece(Player player, framehandle frame)
            : base(player, new[] { frame })
        {
        }

        /// <summary>Whether the portrait's picture draws on its player's screen; true unless set. The game plays a unit's voice, when it is selected or ordered, only while the portrait shows: hidden with Visible or with the whole HUD, the unit is silent. Set false, the picture goes and the voice stays, as the portrait still shows, at a scale of nothing (heard and seen 11-29). With the whole HUD hidden, set Visible true as well. Set true, the picture comes back.</summary>
        [LocalSafe]
        public bool PictureVisible
        {
            get { return pictureVisible; }
            set
            {
                pictureVisible = value;
                if (Here())
                {
                    ShowPicture();
                }

                FramesSystem.GameUiOf(player).Held();
            }
        }

        /// <summary>Puts the portrait on a map's frame at its place and size, on its player's screen, and again every second, when the window changes size and after a load. Moonwell works out where the frame is from how the map placed it (Anchor and Offset, Add, Fill, Attach to other map frames, sizes); refused for a frame not added yet, or whose place cannot be known: one tied to a piece of the HUD, under one of the game's frames, or with no size. The game has one portrait, so it shows in one frame at a time.</summary>
        public void Fill(Frame other)
        {
            if (other.handle == null)
            {
                Errors.Refuse("Portrait.Fill", Names.NameOf(other) + " is not added yet: add it to the screen first");
                return;
            }

            if (!Placeable(other))
            {
                Errors.Refuse("Portrait.Fill", "where " + Names.NameOf(other) + " is cannot be worked out: it is tied to a piece of the HUD, under one of the game's frames, or has no size");
                return;
            }

            filling = other;
            other.PieceTied(this);
            Place();
            FramesSystem.GameUiOf(player).Held();
        }

        /// <summary>Whether the frame's place can be worked out, the same on every machine: the window may differ by machine, but not the frames' setup.</summary>
        [InStep("asks where the frame is from the frames' setup alone, the same on every machine, not from this machine's window")]
        private static bool Placeable(Frame frame)
        {
            return frame.ScreenPlace(true, out _, out _, out _, out _);
        }

        /// <summary>Places the portrait on its player's machine over the frame it fills: x and width squeezed by 0.8 over the window's width in the game's units.</summary>
        internal void Place()
        {
            if (filling == null || filling.HasEnded || !Here())
            {
                return;
            }

            var world = FramesSystem.World;
            var width = world.ClientWidth();
            var height = world.ClientHeight();
            if (width <= 0 || height <= 0 || !filling.ScreenPlace(false, out var left, out var bottom, out var right, out var top))
            {
                return;
            }

            if (!moved)
            {
                if (!captured)
                {
                    captured = true;
                    firstWidth = world.FrameWidth(frames[0]);
                    firstHeight = world.FrameHeight(frames[0]);
                }

                moved = true;
                FramesSystem.StopAutoPosition();
            }

            var across = 0.6f * width / height;
            var squeeze = 0.8f / across;
            world.ClearFramePoints(frames[0]);
            world.PinFrame(frames[0], (int)FramePoint.Center, ((left + right) / 2.0f - 0.4f + across / 2.0f) * squeeze, (bottom + top) / 2.0f);
            world.SizeFrame(frames[0], (right - left) * squeeze, top - bottom);
        }

        /// <summary>
        /// Gives the portrait back its own place and size in the game and holds it by no frame (since 0.45.0): the game places it as
        /// it does its HUD at the start (auto position is let on, as nothing can ask the game for a frame's points), at the size read
        /// before it was first moved here. It happens by itself when the frame it fills ends. Does nothing for a portrait that fills
        /// no frame; moved again by Fill after. Not inside Local.For.
        /// </summary>
        public void Reset()
        {
            if (filling == null)
            {
                return;
            }

            filling = null;
            if (Here() && moved)
            {
                var world = FramesSystem.World;
                moved = false;
                world.ClearFramePoints(frames[0]);
                if (firstWidth > 0.0f && firstHeight > 0.0f)
                {
                    world.SizeFrame(frames[0], firstWidth, firstHeight);
                }
            }

            FramesSystem.PutHudBack(Here());
            FramesSystem.GameUiOf(player).Held();
        }

        /// <summary>Whether the portrait fills a map frame.</summary>
        internal override bool Tied => filling != null;

        /// <summary>The frame the portrait fills ended: it goes back to its own place.</summary>
        internal override void TargetEnded(Frame frame)
        {
            if (filling == frame)
            {
                Reset();
            }
        }

        /// <summary>Scales the picture to nothing on this machine, or back to its own scale once it was.</summary>
        private void ShowPicture()
        {
            if (pictureVisible && !pictureOff)
            {
                return;
            }

            pictureOff = !pictureVisible;
            FramesSystem.World.ScaleFrame(frames[0], pictureVisible ? 1.0f : 0.00001f);
        }

        /// <summary>Takes the portrait's game frame looked up again after a load, whose size is the game's own again.</summary>
        internal override void Rebind(GamePiece fresh)
        {
            base.Rebind(fresh);
            captured = false;
        }

        /// <summary>Places the portrait and hides its picture again after a load, as the load may give it back as the game starts it.</summary>
        internal override void Restore()
        {
            base.Restore();
            moved = false;
            pictureOff = false;
            ShowPicture();
            Place();
        }

        /// <summary>Places the portrait and hides its picture again, as the game puts it back after a cinematic and when its HUD is placed again.</summary>
        internal override void Hold(GameUi ui)
        {
            ShowPicture();
            Place();
        }
    }
}
