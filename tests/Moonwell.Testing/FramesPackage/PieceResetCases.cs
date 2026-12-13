namespace Moonwell.Testing
{
    /// <summary>Cases that check a piece of the game's HUD given back its own place: by Reset, and by itself when the frame it is tied to ends.</summary>
    public static class PieceResetCases
    {
        /// <summary>A command button filling a frame goes back when the frame ends: no points, its own size and scale, auto position let on, nothing tied again after; moved again after, it moves from its own place.</summary>
        public static void ButtonBackWhenTheFrameEnds(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var button = frames.GameFrames["origin 1 2"];
            button.Width = 0.039f;
            button.Height = 0.039f;
            var slot = Screen.Add(new Panel { Width = 0.028f, Height = 0.03f }, Game.Instance);
            var piece = Player.One.GameUi().CommandButtons[2];
            piece.Fill(slot);
            piece.Scale = 0.5f;
            Expect.Equal(1, button.Points.Count, "tied to the slot");
            Expect.Near(0.028f, button.Width, "at its size");
            Expect.Equal(false, frames.AutoPlace, "the game no longer places the HUD");
            slot.End();
            if (button.Points.Count > 0)
            {
                Expect.Same(frames.GameFrames["CommandButton_2"], button.Points[0].Other, "tied to its own holder once the frame ended");
            }

            Expect.Equal(1, frames.GameFrames["CommandButton_2"].Points.Count, "the holder pinned at its slot");
            Expect.Near(0.039f, button.Width, "its own width given back");
            Expect.Near(0.039f, button.Height, "and height");
            Expect.Near(1.0f, button.Scale, "and scale");
            Expect.Near(1.0f, piece.Scale, "Scale reads 1");
            Expect.Equal(true, frames.AutoPlace, "auto position on again: the game places the HUD");
            world.Advance(1.5f);
            Expect.True(button.Points.Count == 0 || button.Points[0].Other == frames.GameFrames["CommandButton_2"], "nothing is tied again to the ended frame");
            var again = Screen.Add(new Panel { Width = 0.03f, Height = 0.03f }, Game.Instance);
            piece.Fill(again);
            Expect.Equal(1, button.Points.Count, "moved again");
            Expect.Near(0.03f, button.Width, "at the new frame's size");
            piece.Reset();
            Expect.True(button.Points.Count == 0 || button.Points[0].Other == frames.GameFrames["CommandButton_2"], "Reset gives it back too");
            Expect.Near(0.039f, button.Width, "at the size from before the first move, not the last");
        }

        /// <summary>The minimap filling a frame, when it ends, is no longer tied to it and is drawn at its own size and scale 1 a moment after; another piece still moved is tied again after the game's turn.</summary>
        public static void MinimapBackWhenTheFrameEnds(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var ring = Screen.Add(new Panel { Width = 0.1f, Height = 0.0690625f }, Game.Instance);
            var other = Screen.Add(new Panel { Width = 0.03f, Height = 0.03f }, Game.Instance);
            var minimap = Player.One.GameUi().Minimap;
            var item = Player.One.GameUi().ItemButtons[0];
            var fake = frames.GameFrames["MiniMapFrame"];
            var stays = frames.GameFrames["origin 7 0"];
            minimap.Fill(ring);
            item.Attach(FramePoint.TopLeft, other, FramePoint.TopLeft);
            world.Advance(0.15f);
            Expect.Near(0.5f, fake.Scale, "scaled to fit");
            Expect.Equal(1, fake.Points.Count, "tied");
            frames.AutoPlaceCalls.Clear();
            ring.End();
            Expect.Equal(1, fake.Points.Count, "one point of its own once the frame ended");
            if (fake.Points.Count > 0)
            {
                Expect.Equal((int)FramePoint.BottomLeft, fake.Points[0].Point, "its bottom left");
                Expect.True(fake.Points[0].Other == null, "pinned to the screen, tied to no frame");
                Expect.Near(MovablePiece.MinimapLeft, fake.Points[0].X, "at its own place, across");
                Expect.Near(MovablePiece.MinimapBottom, fake.Points[0].Y, "and up");
            }
            Expect.Near(1.0f, fake.Scale, "scale 1");
            Expect.Equal(true, frames.AutoPlaceCalls.Count > 0 && frames.AutoPlaceCalls[0], "auto position let on at once, as another piece is moved");
            world.Advance(0.15f);
            Expect.Equal(false, frames.AutoPlace, "and off again, the other piece being moved");
            Expect.Equal(1, stays.Points.Count, "the other piece tied again");
            Expect.Equal(1, fake.Points.Count, "the minimap keeps its own point");
            Expect.Near(0.139375f, fake.Width, "the minimap is given its own size");
            Expect.Equal(true, frames.MinimapDrawn(), "and drawn");
            world.Advance(1.5f);
            Expect.True(fake.Points.Count == 1 && fake.Points[0].Other == null, "nothing tied again later: its own point still");
            var spot = Screen.Add(new Panel { Width = 0.1f, Height = 0.1f }, Game.Instance);
            minimap.Attach(FramePoint.Center, spot, FramePoint.Center);
            Expect.Equal(1, fake.Points.Count, "moved again after a reset");
            other.End();
            world.Advance(0.15f);
            Expect.Equal(false, frames.AutoPlace, "the minimap still moved: auto position stays off");
            spot.End();
            Expect.Equal(true, frames.AutoPlace, "the last piece back: auto position on");
        }

        /// <summary>A piece tied to two frames goes back when the last of them ends, not the first.</summary>
        public static void TwoTiesBackWithTheLast(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var first = Screen.Add(new Panel { Width = 0.1f, Height = 0.1f }, Game.Instance);
            var second = Screen.Add(new Panel { Width = 0.1f, Height = 0.1f }, Game.Instance);
            var piece = Player.One.GameUi().ItemButtons[1];
            var fake = frames.GameFrames["origin 7 1"];
            piece.Attach(FramePoint.TopLeft, first, FramePoint.TopLeft);
            piece.Attach(FramePoint.BottomRight, second, FramePoint.BottomRight);
            first.End();
            Expect.Equal(1, fake.Points.Count, "tied by the frame that lasts alone: no point is left on the ended one");
            second.End();
            Expect.True(fake.Points.Count == 0 || fake.Points[0].Other == frames.GameFrames["InventoryButton_1"], "back in its own holder once the last ended");
            Expect.Equal(true, frames.AutoPlace, "auto position on");
        }

        /// <summary>The portrait filling a frame goes back when the frame ends, at the size it had; Reset does the same; another player's is not touched here.</summary>
        public static void PortraitBackWhenTheFrameEnds(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            frames.WindowWidth = 1200;
            frames.WindowHeight = 900;
            var portrait = frames.GameFrames["origin 16 0"];
            portrait.Width = 0.1f;
            portrait.Height = 0.12f;
            var ring = Screen.Add(new Panel { Width = 0.08f, Height = 0.08f }, Game.Instance);
            var piece = Player.One.GameUi().Portrait;
            piece.Fill(ring);
            Expect.Equal(1, portrait.Points.Count, "placed");
            Expect.Near(0.08f, portrait.Width, "at the frame's size");
            ring.End();
            Expect.Equal(0, portrait.Points.Count, "no points once the frame ended");
            Expect.Near(0.1f, portrait.Width, "its own width");
            Expect.Near(0.12f, portrait.Height, "and height");
            Expect.Equal(true, frames.AutoPlace, "auto position on again");
            world.Advance(1.5f);
            Expect.Equal(0, portrait.Points.Count, "not placed again");
            var next = Screen.Add(new Panel { Width = 0.06f, Height = 0.06f }, Game.Instance);
            piece.Fill(next);
            Expect.Near(0.06f, portrait.Width, "moved again after a reset");
            piece.Reset();
            Expect.Equal(0, portrait.Points.Count, "Reset puts it back");
            Expect.Near(0.1f, portrait.Width, "at the first size");
        }

        /// <summary>With the HUD hidden an item button reads hidden four levels up, and set Visible it is shown with each frame above it the game reads as hidden, so it draws (seen 12-13); one filled into a frame draws too; one set Visible false does not; the game's HUD shown again leaves nothing hidden.</summary>
        public static void ItemButtonsDrawOverAHiddenHud(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var ui = Player.One.GameUi();
            var first = frames.GameFrames["origin 7 0"];
            var second = frames.GameFrames["origin 7 1"];
            var third = frames.GameFrames["origin 7 2"];
            ui.Visible = false;
            world.Advance(0.1f);
            Expect.Equal(false, frames.FrameShown(ui.ItemButtons[0].Handle), "the HUD hidden: the item button reads hidden");
            ui.ItemButtons[0].Visible = true;
            Expect.Equal(true, frames.FrameShown(ui.ItemButtons[0].Handle), "set Visible: it reads shown, with its parents");
            Expect.Equal(false, frames.FrameShown(ui.ItemButtons[1].Handle), "another not set stays hidden");
            var slot = Screen.Add(new Panel { Width = 0.05f, Height = 0.05f }, Game.Instance);
            ui.ItemButtons[1].Fill(slot);
            world.Advance(1.1f);
            Expect.Equal(true, frames.FrameShown(ui.ItemButtons[1].Handle), "one filled into a frame draws with no Visible set");
            ui.ItemButtons[2].Visible = false;
            world.Advance(1.1f);
            Expect.Equal(false, frames.FrameShown(ui.ItemButtons[2].Handle), "one set Visible false stays hidden");
            ui.ItemButtons[0].Visible = false;
            world.Advance(0.1f);
            Expect.Equal(false, first.Shown, "one hidden again is hidden");
            ui.Visible = true;
            world.Advance(0.1f);
            Expect.Equal(false, frames.HudHidden, "the HUD shown again");
        }

        /// <summary>With the HUD hidden, the minimap and the portrait filling a map's frame show over it, as the item buttons do, and nothing is set Visible; one set Visible false stays hidden.</summary>
        public static void FilledPiecesShowOverAHiddenHud(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            frames.WindowWidth = 1200;
            frames.WindowHeight = 900;
            var ui = Player.One.GameUi();
            var minimap = frames.GameFrames["MiniMapFrame"];
            var portrait = frames.GameFrames["origin 16 0"];
            portrait.Width = 0.1f;
            portrait.Height = 0.12f;
            ui.Visible = false;
            minimap.HiddenWithHud = true;
            portrait.HiddenWithHud = true;
            Expect.Equal(false, frames.FrameShown(ui.Minimap.Handle), "the HUD hidden: the minimap reads hidden");
            var ring = Screen.Add(new Panel { Width = 0.1f, Height = 0.0690625f }, Game.Instance);
            var face = Screen.Add(new Panel { Width = 0.08f, Height = 0.08f }, Game.Instance);
            ui.Minimap.Fill(ring);
            ui.Portrait.Fill(face);
            Expect.Equal(true, frames.FrameShown(ui.Minimap.Handle), "the minimap filling a frame shows");
            Expect.Equal(true, frames.FrameShown(ui.Portrait.Handle), "and so does the portrait");
            ui.Minimap.Reset();
            ui.Minimap.Visible = false;
            ui.Minimap.Fill(ring);
            world.Advance(1.1f);
            Expect.Equal(false, frames.FrameShown(ui.Minimap.Handle), "one set Visible false stays hidden");
        }
    }
}
