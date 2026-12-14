using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>A piece of the game's HUD that the map can also move and scale: the minimap, a command button, an item button or the selection panel's icons (moved, seen 10-15, 11-05 and 11-13).</summary>
    public sealed class MovablePiece : GamePiece
    {
        /// <summary>A command button's hiding: Visible false on one does not hold past the next selection, a scale of nothing does (seen 11-03).</summary>
        private readonly bool hiddenByScale;

        /// <summary>Whether the piece is the minimap, which is moved under another parent (FramesSystem.WidenMinimap).</summary>
        private readonly bool minimap;

        /// <summary>The game's SIMPLEBUTTON the piece sits in, CommandButton_N or InventoryButton_N: moving the piece leaves it behind taking clicks, so it is put off the screen with the first move, and again every second (seen 11-13); null for the others.</summary>
        private framehandle? holder;

        /// <summary>The selection panel's way: moved at no size, as given a size it takes clicks over all of it (seen 11-13), and placed again every second, with Visible set again while it shows over the hidden HUD.</summary>
        private readonly bool atNoSize;

        /// <summary>The size the piece draws at whatever size it is given, so Fill scales it: the minimap's, 0.139375 by 0.138125 (read 11-13); 0 for a piece that takes a size.</summary>
        private readonly float drawnWidth, drawnHeight;

        /// <summary>The map frame the piece fills, centred on it at its size; null unless Fill was called.</summary>
        private Frame? filling;

        /// <summary>How long after a scale change the minimap is first tied again: scaled in the instant it was tied, it drew only a white dot, and tied a 0.1 s later it drew whole (seen 11-13 and 14). In a busy instant 0.6 s into a game that tie came too soon and one 5 s later drew it (seen 11-18), so the hold ties it again every second as well.</summary>
        private const float RetieAfter = 0.1f;

        /// <summary>The scale Fill gave the minimap on this machine, from a size the game may give only here; 0 until then, and after a load. Scale reads what the map set, the same everywhere.</summary>
        [MachineLocal]
        private float fitted;

        /// <summary>The points tied to map frames, in the order given, to be tied again when a saved game loads; null until the first Attach.</summary>
        private List<Tie>? ties;

        internal float scale = 1.0f;

        /// <summary>The scale this machine last gave the minimap in its own place; 0 for none, and after a load. Given its size at scale 1 in a later instant, it draws at its scale: scaled, it is not drawn until then (seen 11-30).</summary>
        [MachineLocal]
        private float scaledInPlace;

        /// <summary>Whether the piece has been moved on this machine; written on its player's machine only, and again after a load.</summary>
        [MachineLocal]
        internal bool moved;

        /// <summary>The size the game gave the piece before this machine first moved it, read then; 0 by 0 when it gave none to read. Reset gives it back. Looked up again with the frame after a load.</summary>
        [MachineLocal]
        private float firstWidth, firstHeight;

        [MachineLocal]
        private bool captured;

        /// <summary>A button's own place, its holder's bottom left from the bottom left of the 4:3 area and its side, in the game's units; the side is 0 for a piece with none. The side and the steps between buttons are read from the FDFs (see GameUi.Movable); the first button's corner is measured, as the engine places the bars, not the FDF: first from a picture of the game's own HUD in a window 1900 by 1013 (12-13), then against a difference picture of a reset HUD and the game's own at 1900x1013 in classic and Reforged and at 1280x720 (12-14), within a pixel.</summary>
        private readonly float homeX, homeY, homeSide;

        internal MovablePiece(Player player, framehandle frame, bool hiddenByScale, bool minimap, framehandle? holder = null, bool atNoSize = false, float drawnWidth = 0.0f, float drawnHeight = 0.0f, float homeX = 0.0f, float homeY = 0.0f, float homeSide = 0.0f)
            : base(player, new[] { frame })
        {
            this.homeX = homeX;
            this.homeY = homeY;
            this.homeSide = homeSide;
            this.drawnWidth = drawnWidth;
            this.drawnHeight = drawnHeight;
            this.hiddenByScale = hiddenByScale;
            this.minimap = minimap;
            this.holder = holder;
            this.atNoSize = atNoSize;
        }

        /// <summary>The piece's scale, which sizes it; 1 unless set. A moved minimap is tied again a moment after and every second, as scaled in the instant it was tied it draws only a white dot (seen 11-13, 14 and 18).</summary>
        [LocalSafe]
        public float Scale
        {
            get { return scale; }
            set
            {
                scale = value;
                if (Here() && (visible || !hiddenByScale))
                {
                    GiveScale();
                }

                if (drawnWidth > 0.0f)
                {
                    Game.Instance.After(RetieAfter, Retie);
                    FramesSystem.HoldHud();
                }
            }
        }

        /// <summary>Gives the game the piece's scale on this machine, and notes it for the minimap in its own place.</summary>
        private void GiveScale()
        {
            FramesSystem.World.ScaleFrame(frames[0], scale);
            if (drawnWidth > 0.0f && ties == null)
            {
                scaledInPlace = scale;
            }
        }

        /// <summary>Puts the piece on a map's frame, centred, at the frame's size, in place of its ties: a command or item button takes the size, and the minimap, which draws at one size (about 0.139 square) and only scales, is scaled to fit inside the frame. The size is the frame's Width and Height, or what the game gives it when they are not set, and is taken again every second. The selection icons move at no size, so Fill is refused for them; as Attach, the frame must be added first.</summary>
        public void Fill(Frame other)
        {
            if (atNoSize)
            {
                Errors.Refuse("GamePiece.Fill", "the selection icons move at no size: tie them with Attach");
                return;
            }

            if (other.handle == null)
            {
                Errors.Refuse("GamePiece.Fill", Names.NameOf(other) + " is not added yet: add it to the screen first");
                return;
            }

            filling = other;
            ties = new List<Tie> { new Tie(FramePoint.Center, other, null, FramePoint.Center, 0.0f, 0.0f) };
            other.PieceTied(this);
            if (Here())
            {
                Capture();
                Fit(true);
            }

            if (drawnWidth > 0.0f)
            {
                Game.Instance.After(RetieAfter, Retie);
            }

            FramesSystem.GameUiOf(player).Held();
        }

        /// <summary>Sizes the piece to the frame it fills on this machine, the minimap by its scale before it is tied, and ties it when asked.</summary>
        private void Fit(bool tie)
        {
            var world = FramesSystem.World;
            var width = filling!.width > 0.0f ? filling.width : world.FrameWidth(filling.handle!);
            var height = filling.height > 0.0f ? filling.height : world.FrameHeight(filling.handle!);
            if (drawnWidth > 0.0f)
            {
                var fits = System.Math.Min(width / drawnWidth, height / drawnHeight);
                if (fits > 0.0f && fits != fitted)
                {
                    fitted = fits;
                    world.ScaleFrame(frames[0], fits);
                    tie = true;
                }
            }
            else if (width > 0.0f && height > 0.0f)
            {
                // A frame placed by points can read no size at first (seen 11-05): sized a second later.
                world.SizeFrame(frames[0], width, height);
            }

            if (tie)
            {
                if (moved)
                {
                    world.ClearFramePoints(frames[0]);
                }

                TieAll();
            }
        }

        /// <summary>Ties a point of the piece to a point of a map's frame, moved by an offset, in place of where the game puts it; another Attach adds a point. The frame must be added first; the piece moves on its player's screen only, and the first move stops the game placing its HUD again when the window changes. The selection icons are moved at no size, so every point is the same: a group's icons draw up and left of it, one unit's name on it (seen 11-13).</summary>
        public void Attach(FramePoint point, Frame other, FramePoint otherPoint, float x = 0.0f, float y = 0.0f)
        {
            if (other.handle == null)
            {
                Errors.Refuse("GamePiece.Attach", Names.NameOf(other) + " is not added yet: add it to the screen first");
                return;
            }

            ties ??= new List<Tie>();
            ties.Add(new Tie(point, other, null, otherPoint, x, y));
            other.PieceTied(this);
            if (Here())
            {
                Tie(ties[ties.Count - 1]);
            }

            FramesSystem.GameUiOf(player).Held();
        }

        /// <summary>The minimap's own place, its bottom left corner from the bottom left of the 4:3 area, in the game's units: read from UI\FrameDef\UI\MiniMapFrame.fdf, frame "MiniMapFrame" (SetPoint BOTTOMLEFT to "ConsoleBottomBar" BOTTOMLEFT, 0.009375, 0.006875; ConsoleBottomBar is 0.8 wide and sits at the bottom of the 4:3 area, ConsoleUI.fdf). It is within a pixel of what was measured from a picture in a window 1900 by 1013 (0.0097, 0.0070); the file has one entry for classic and Reforged graphics and every race. Not checked in a window wider than 16:9.</summary>
        internal const float MinimapLeft = 0.009375f, MinimapBottom = 0.006875f;

        /// <summary>Whether the piece is tied to a map frame, with Fill or Attach.</summary>
        internal override bool Tied => ties != null;

        /// <summary>Reads the size the game gave the piece, once, before this machine moves it.</summary>
        private void Capture()
        {
            if (captured)
            {
                return;
            }

            captured = true;
            firstWidth = FramesSystem.World.FrameWidth(frames[0]);
            firstHeight = FramesSystem.World.FrameHeight(frames[0]);
        }

        /// <summary>
        /// Gives the piece back its own place, size and scale in the game and ties it to no frame (since 0.45.0): what Fill and Attach
        /// and Scale did is undone, Scale reads 1, and the game places the piece as it does its HUD at the start (auto position
        /// is let on, as nothing can ask the game for a frame's points). The size is the one read before the first move here,
        /// and the minimap's is its own drawn size, given a moment after, at its own place, which is given as points of its own. It happens by itself when every frame the piece is
        /// tied to has ended. A piece moved again after a reset moves from its own place. Not inside Local.For.
        /// </summary>
        public void Reset()
        {
            var tied = ties != null;
            if (!tied && scale == 1.0f)
            {
                return;
            }

            ties = null;
            filling = null;
            scale = 1.0f;
            fitted = 0.0f;
            if (Here())
            {
                var world = FramesSystem.World;
                if (moved)
                {
                    moved = false;
                    world.ClearFramePoints(frames[0]);
                    if (minimap)
                    {
                        // Auto position on does not place a minimap moved with Fill: it stayed black with a stray dot (seen 12-13). It is put at its own place, as seen in a window 1900 by 1013, from the bottom left of the 4:3 area.
                        world.PinFrame(frames[0], (int)FramePoint.BottomLeft, MinimapLeft, MinimapBottom);
                    }

                    if (holder != null && homeSide > 0.0f)
                    {
                        // The holder the game put off the screen goes back to the place of its slot, and the button back in it. Auto position on does not place a moved piece (as for the minimap), so the button stayed where Fill put it (seen 12-13).
                        world.ClearFramePoints(holder);
                        world.PinFrame(holder, (int)FramePoint.BottomLeft, homeX, homeY);
                        world.SizeFrame(holder, homeSide, homeSide);
                        world.PlaceFrame(frames[0], (int)FramePoint.Center, holder, (int)FramePoint.Center, 0.0f, 0.0f);
                        world.SizeFrame(frames[0], homeSide, homeSide);
                    }
                    else if (drawnWidth <= 0.0f && firstWidth > 0.0f && firstHeight > 0.0f)
                    {
                        world.SizeFrame(frames[0], firstWidth, firstHeight);
                    }
                }

                if (visible || !hiddenByScale)
                {
                    GiveScale();
                }
            }

            if (drawnWidth > 0.0f)
            {
                Game.Instance.After(RetieAfter, Retie);
            }

            if (tied)
            {
                FramesSystem.PutHudBack(Here());
            }

            FramesSystem.GameUiOf(player).Held();
        }

        /// <summary>A frame the piece is tied to ended: its ties to it go, and with none left the piece is back in its place.</summary>
        internal override void TargetEnded(Frame frame)
        {
            if (ties == null)
            {
                return;
            }

            for (var i = ties.Count - 1; i >= 0; i--)
            {
                if (ties[i].Other == frame)
                {
                    ties.RemoveAt(i);
                }
            }

            if (filling == frame)
            {
                filling = null;
            }

            if (ties.Count == 0)
            {
                Reset();
            }
            else if (moved && Here())
            {
                // The point tied to the ended frame goes; the others are given again.
                FramesSystem.World.ClearFramePoints(frames[0]);
                TieAll();
            }
        }

        /// <summary>Gives the game one point on this machine, moving the piece out of the game's place the first time.</summary>
        private void Tie(Tie tie)
        {
            var world = FramesSystem.World;
            if (!moved)
            {
                Capture();
                moved = true;
                FramesSystem.StopAutoPosition();
                if (minimap)
                {
                    FramesSystem.WidenMinimap();
                }

                if (holder != null)
                {
                    Engine.HudFrames.Off(world, holder, true);
                }

                world.ClearFramePoints(frames[0]);
            }

            world.PlaceFrame(frames[0], (int)tie.Point, tie.Other!.handle!, (int)tie.OtherPoint, tie.X, tie.Y);
            if (atNoSize)
            {
                world.SizeFrame(frames[0], 0.0001f, 0.0001f);
            }
        }

        /// <summary>Draws the minimap again on its player's machine, from a timer made on every machine after a scale set, Fill or a load, and from the hold every second, as how late it must come is not known (seen with a tie 11-18): ties a moved one again, while a frame it is tied to lasts, and gives one scaled in its own place its size at scale 1, which does not move it.</summary>
        private void Retie()
        {
            if (ties == null)
            {
                if (scaledInPlace > 0.0f && Here())
                {
                    FramesSystem.World.SizeFrame(frames[0], drawnWidth, drawnHeight);
                }

                return;
            }

            if (!moved || !Here() || ties == null || !ties.Exists(tie => !tie.Other!.HasEnded && tie.Other.handle != null))
            {
                return;
            }

            FramesSystem.World.ClearFramePoints(frames[0]);
            TieAll();
        }

        /// <summary>Takes the piece's game frame and its holder, looked up again.</summary>
        internal override void Rebind(GamePiece fresh)
        {
            base.Rebind(fresh);
            holder = ((MovablePiece)fresh).holder;
            scaledInPlace = 0.0f;
            captured = false;
            if (drawnWidth > 0.0f && scale != 1.0f)
            {
                // Here, as this runs on every machine and Restore on one: the timer must be on all.
                Game.Instance.After(RetieAfter, Retie);
            }
        }

        /// <summary>Sets the piece's look again, and ties it again to the map frames it was tied to that have not ended, made again by now.</summary>
        internal override void Restore()
        {
            base.Restore();
            // This also runs every 0.03 s after a letterbox. The minimap in its own place is scaled again only when this machine
            // has not given it this scale since a load, as a scale given again may undraw it (not seen).
            if (scale != 1.0f && (visible || !hiddenByScale) && (ties != null || scaledInPlace != scale))
            {
                GiveScale();
            }

            moved = false;
            fitted = 0.0f;
            TieAll();
            if (filling != null && !filling.HasEnded && filling.handle != null)
            {
                Fit(false);
            }
        }

        /// <summary>Puts the holder off the screen again, and the selection panel back where it was tied, shown or hidden as set, as the game puts them back (seen 11-13).</summary>
        internal override void Hold(GameUi ui)
        {
            if (!Here())
            {
                return;
            }

            var world = FramesSystem.World;
            if (moved && holder != null)
            {
                Engine.HudFrames.Off(world, holder, true);
            }

            if (filling != null && !filling.HasEnded && filling.handle != null)
            {
                Fit(false);
            }

            if (drawnWidth > 0.0f)
            {
                Retie();
            }

            if (!atNoSize)
            {
                return;
            }

            if (!visible || (!ui.Visible && overHud))
            {
                Show(visible);
            }

            if (moved)
            {
                world.ClearFramePoints(frames[0]);
                TieAll();
            }
        }

        private void TieAll()
        {
            if (ties == null)
            {
                return;
            }

            for (var i = 0; i < ties.Count; i++)
            {
                if (!ties[i].Other!.HasEnded && ties[i].Other!.handle != null)
                {
                    Tie(ties[i]);
                }
            }
        }

        /// <summary>Shows or hides the piece on this machine; a command button by its scale.</summary>
        internal override void Show(bool shown)
        {
            if (hiddenByScale)
            {
                FramesSystem.World.ScaleFrame(frames[0], shown ? scale : 0.00001f);
                return;
            }

            base.Show(shown);
        }
    }
}
