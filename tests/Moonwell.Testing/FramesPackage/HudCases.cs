namespace Moonwell.Testing
{
    /// <summary>Cases that check the game's HUD as each player's own, from player.GameUi().</summary>
    public static class HudCases
    {
        /// <summary>The install looks up the HUD's frames on every machine and makes no frame; a player's view of it looks nothing up again.</summary>
        public static void LookedUpAtInstall(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            Expect.Equal(104, frames.Lookups, "63 by name (the fourteen menu buttons, their labels and the quit confirmation's texts too), 41 by origin (the game UI too, for the chat box)");
            Expect.True(frames.GameFrames.ContainsKey("MiniMapFrame"), "the minimap by its name");
            Expect.Equal(0, frames.Frames.Count, "no frame made");
            Player.One.GameUi();
            Player.Two.GameUi();
            Expect.Equal(104, frames.Lookups, "no lookup at a player's first use");
            Expect.Same(Player.One.GameUi(), Player.One.GameUi(), "one view per player");
        }

        /// <summary>A player's view of the HUD, first used by a read inside Local.For with nothing listening for a load before, makes nothing on that machine only, so what is made before the view is first used on every machine comes in the same order on each.</summary>
        public static void FirstUsedInLocalFor(FakeWorld world)
        {
            FrameCases.Installed();
            Local.For(Player.One, () =>
            {
                var shown = Player.One.GameUi().Visible;
            });
            Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
            Player.Two.GameUi();
        }

        /// <summary>Views first used in another order on one machine, with a load listened for on all before: what the map sets, and a load, make the same calls on each.</summary>
        public static void FirstUsedInAnotherOrder(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            Player.Three.GameUi();
            Local.For(Player.Two, () =>
            {
                var shown = Player.Two.GameUi().Visible;
            });
            Player.One.GameUi().Minimap.Scale = 0.8f;
            Player.Two.GameUi().Minimap.Scale = 0.9f;
            world.Advance(2.0f);
            frames.Load();
            Inbound.GameLoaded();
            world.Advance(2.0f);
        }

        /// <summary>A piece set for one player changes that player's screen only, and reads what was set everywhere.</summary>
        public static void PieceForOnePlayer(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            Player.Two.GameUi().Minimap.Visible = false;
            Expect.Equal(true, frames.GameFrames["MiniMapFrame"].Shown, "another player's minimap: nothing changes here");
            Expect.Equal(false, Player.Two.GameUi().Minimap.Visible, "reads what was set");
            Player.One.GameUi().Portrait.Visible = false;
            Expect.Equal(false, frames.GameFrames["origin 16 0"].Shown, "this player's portrait hidden");
            Player.One.GameUi().TopBar.Visible = false;
            Expect.Equal(false, frames.GameFrames["ResourceBarFrame"].Shown, "the top bar's numbers");
            Expect.Equal(false, frames.GameFrames["UpperButtonBarFrame"].Shown, "and its buttons");
        }

        /// <summary>A command button is hidden by a scale of nothing, which holds where Visible does not (seen 11-03), and shown at its own scale.</summary>
        public static void CommandButtonByScale(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var button = Player.One.GameUi().CommandButtons[3];
            var fake = frames.GameFrames["origin 1 3"];
            button.Visible = false;
            Expect.Near(0.00001f, fake.Scale, "scaled to nothing");
            Expect.Equal(true, fake.Shown, "not hidden by Visible");
            button.Scale = 1.5f;
            Expect.Near(0.00001f, fake.Scale, "still hidden after a new scale");
            button.Visible = true;
            Expect.Near(1.5f, fake.Scale, "shown at its scale");
            var item = Player.One.GameUi().ItemButtons[2];
            item.Visible = false;
            Expect.Equal(false, frames.GameFrames["origin 7 2"].Shown, "an item button hidden by Visible, which holds (seen 11-05)");
        }

        /// <summary>The whole HUD hidden lets clicks through where the console was, and shown again leaves hidden the pieces the map hid.</summary>
        public static void WholeHud(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var ui = Player.One.GameUi();
            var backdrop = frames.GameFrames["ConsoleUIBackdrop"];
            ui.Portrait.Visible = false;
            ui.Visible = false;
            Expect.Equal(true, frames.HudHidden, "hidden");
            Expect.Near(0.0f, backdrop.Width, "the console's backdrop shrunk");
            Expect.Near(0.0001f, backdrop.Height, "to nothing");
            Expect.Equal(false, ui.Visible, "reads what was set");
            ui.Visible = true;
            Expect.Equal(false, frames.HudHidden, "shown");
            Expect.Near(0.8f, backdrop.Width, "the backdrop's width again");
            Expect.Near(0.13f, backdrop.Height, "and height");
            Expect.Equal(false, frames.GameFrames["origin 16 0"].Shown, "the portrait the map hid stays hidden");
        }

        /// <summary>A movable piece ties itself to a map's frame on its player's machine; the minimap is given the console's backdrop as its parent first; a frame not added yet is refused.</summary>
        public static void MovePiece(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var panel = Screen.Add(new Panel(), Game.Instance);
            var item = Player.One.GameUi().ItemButtons[0];
            item.Attach(FramePoint.TopLeft, panel, FramePoint.TopLeft, 0.01f, -0.01f);
            var fake = frames.GameFrames["origin 7 0"];
            Expect.Equal(1, fake.Points.Count, "its points replaced by one");
            Expect.Same(frames.FrameOf(panel.Handle!), fake.Points[0].Other, "tied to the panel");
            item.Attach(FramePoint.BottomRight, panel, FramePoint.BottomRight);
            Expect.Equal(2, fake.Points.Count, "a second point");
            Player.One.GameUi().Minimap.Attach(FramePoint.BottomLeft, panel, FramePoint.BottomLeft);
            Expect.Same(frames.GameFrames["ConsoleUIBackdrop"], frames.GameFrames["MiniMapFrame"].Parent, "the minimap under the console's backdrop");
            Player.Two.GameUi().ItemButtons[1].Attach(FramePoint.TopLeft, panel, FramePoint.TopLeft);
            Expect.Equal(0, frames.GameFrames["origin 7 1"].Points.Count, "another player's piece: nothing here");
            Player.One.GameUi().CommandButtons[0].Attach(FramePoint.TopLeft, new Panel(), FramePoint.TopLeft);
            Expect.True(world.Logged.Exists(line => line.Contains("not added")), "refused: " + string.Join(" | ", world.Logged));
        }

        /// <summary>Fill puts a piece centred on a map's frame at its size: a button by its size, taken again every second, the minimap by a scale that fits it inside the frame; the selection icons are refused; the minimap is tied again a moment after its scale changes (tied in that instant it drew a white dot, seen 11-13 and 14).</summary>
        public static void FillPiece(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var slot = Screen.Add(new Panel { Width = 0.028f, Height = 0.03f }, Game.Instance);
            Player.One.GameUi().CommandButtons[2].Fill(slot);
            var button = frames.GameFrames["origin 1 2"];
            Expect.Near(0.028f, button.Width, "the slot's width");
            Expect.Near(0.03f, button.Height, "and height");
            Expect.Equal(1, button.Points.Count, "one point");
            Expect.Same(frames.FrameOf(slot.Handle!), First(button)?.Other, "tied to the slot");
            Expect.Equal((int)FramePoint.Center, First(button)?.Point ?? -1, "by its centre");
            Expect.Equal(true, frames.GameFrames["CommandButton_2"].Points.Count > 0, "its holder put off the screen");
            slot.Width = 0.04f;
            world.Advance(1.05f);
            Expect.Near(0.04f, button.Width, "the slot's new width a second later");
            Player.Two.GameUi().ItemButtons[0].Fill(slot);
            Expect.Equal(0, frames.GameFrames["origin 7 0"].Points.Count, "another player's piece: nothing here");
            var ring = Screen.Add(new Panel { Width = 0.1f, Height = 0.0690625f }, Game.Instance);
            var minimap = Player.One.GameUi().Minimap;
            minimap.Fill(ring);
            var fake = frames.GameFrames["MiniMapFrame"];
            Expect.Near(0.5f, fake.Scale, "scaled to fit, by its height here");
            Expect.Near(1.0f, minimap.Scale, "Scale reads what the map set, the same on every machine");
            Expect.Near(0.0f, fake.Width, "never sized");
            Expect.Same(frames.FrameOf(ring.Handle!), First(fake)?.Other, "tied to the frame");
            fake.Points.Clear();
            world.Advance(0.15f);
            Expect.Equal(1, fake.Points.Count, "tied again a moment after Fill");
            minimap.Scale = 0.6f;
            Expect.Near(0.6f, fake.Scale, "a scale set after");
            fake.Points.Clear();
            world.Advance(0.15f);
            Expect.Equal(1, fake.Points.Count, "tied again a moment after the scale, one point");
            Expect.Same(frames.FrameOf(ring.Handle!), First(fake)?.Other, "to the frame");
            fake.Points.Clear();
            world.Advance(1.0f);
            Expect.Equal(1, fake.Points.Count, "and again every second, as in a busy instant the first came too soon (seen 11-18)");
            Player.One.GameUi().SelectionIcons.Fill(ring);
            Expect.True(world.Logged.Exists(line => line.Contains("no size")), "the selection icons refused: " + string.Join(" | ", world.Logged));
        }

        /// <summary>The minimap scaled in its own place, with no Fill or Attach, is drawn again a moment after each scale, back at 1 too and with another scale in between, as its size is given again then (seen 11-30). Another player's is left alone here.</summary>
        public static void MinimapScaledInPlace(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var fake = frames.GameFrames["MiniMapFrame"];
            Player.Two.GameUi().Minimap.Scale = 0.7f;
            world.Advance(1.2f);
            Expect.Equal("1 0 True", fake.Scale + " " + fake.Width + " " + frames.MinimapDrawn(), "another player's: nothing here");
            var minimap = Player.One.GameUi().Minimap;
            minimap.Scale = 0.8f;
            Expect.Near(0.8f, fake.Scale, "scaled at once");
            world.Advance(0.15f);
            Expect.Equal(true, frames.MinimapDrawn(), "drawn a moment later");
            Expect.Near(0.139375f, fake.Width, "given its own width, not a scaled one");
            Expect.Near(0.138125f, fake.Height, "and height");
            Expect.Equal(0, fake.Points.Count, "and not moved");
            minimap.Scale = 1.0f;
            world.Advance(0.15f);
            Expect.Equal(true, frames.MinimapDrawn(), "back at 1 too");
            minimap.Scale = 0.6f;
            world.Advance(0.06f);
            minimap.Scale = 0.9f;
            world.Advance(0.15f);
            Expect.Near(0.9f, fake.Scale, "the last scale");
            Expect.Equal(true, frames.MinimapDrawn(), "drawn after two scales close together");
        }

        /// <summary>Hidden, scaled and shown, the minimap in its own place is drawn; a size given too soon, as in a busy instant (seen with a tie 11-18), comes again within a second.</summary>
        public static void MinimapScaledHiddenAndBusy(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var fake = frames.GameFrames["MiniMapFrame"];
            var minimap = Player.One.GameUi().Minimap;
            minimap.Visible = false;
            minimap.Scale = 0.8f;
            world.Advance(0.5f);
            minimap.Visible = true;
            Expect.Equal(true, fake.Shown && frames.MinimapDrawn(), "shown and drawn");
            fake.ScaledAt = world.Time;
            world.Advance(1.05f);
            Expect.Equal(true, frames.MinimapDrawn(), "its size given again within a second");
        }

        /// <summary>The end of a cinematic, which sets the HUD again every 0.03 s for a second, leaves the minimap scaled in its own place drawn at every instant of it and after, in the player's own cinematic and everyone's.</summary>
        public static void MinimapScaledThroughCinematic(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.User);
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            Player.One.GameUi().Minimap.Scale = 0.8f;
            Player.Two.GameUi().Minimap.Scale = 0.8f;
            world.Advance(1.2f);
            for (var round = 0; round < 3; round++)
            {
                // Player one's, player two's, which sets this HUD again as it comes and goes, and everyone's.
                var shownTo = round == 0 ? Player.One : round == 1 ? Player.Two : null;
                var cine = Cinematic.Play(c => Short(), Game.Instance, shownTo);
                var undrawn = 0;
                for (var step = 0; step < 250; step++)
                {
                    if (step == 120)
                    {
                        cine.Skip();
                    }

                    world.Advance(0.01f);
                    undrawn += frames.MinimapDrawn() ? 0 : 1;
                }

                Expect.Equal(0, undrawn, "steps of 0.01 s it was undrawn, cinematic " + round);
                Expect.Near(0.8f, frames.GameFrames["MiniMapFrame"].Scale, "still at its scale");
            }
        }

        /// <summary>The minimap scaled in its own place and then moved is tied, and tied again, as one moved at once: its size is no longer given.</summary>
        public static void MinimapScaledThenMoved(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var fake = frames.GameFrames["MiniMapFrame"];
            var minimap = Player.One.GameUi().Minimap;
            minimap.Scale = 0.8f;
            world.Advance(0.15f);
            var spot = Screen.Add(new Panel { Width = 0.1f, Height = 0.1f }, Game.Instance);
            minimap.Attach(FramePoint.Center, spot, FramePoint.Center);
            fake.Width = 0.0f;
            minimap.Scale = 0.7f;
            world.Advance(1.2f);
            Expect.Near(0.0f, fake.Width, "never sized once moved");
            Expect.Equal(1, fake.Points.Count, "tied, one point");
            Expect.Equal(true, frames.MinimapDrawn(), "and drawn, by its tie");
        }

        /// <summary>The portrait fills a map's frame where Moonwell works it out to be, its x and width squeezed by 0.8 over the window's width (seen 11-13 and 14), and again when the window changes; a frame tied to a HUD piece is refused; another player's portrait is not touched here.</summary>
        public static void PortraitFill(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            frames.WindowWidth = 1600;
            frames.WindowHeight = 900;
            var ring = Screen.Add(new Panel { Width = 0.08f, Height = 0.08f }, Game.Instance);
            var inner = ring.Add(new Panel { Width = 0.02f, Height = 0.02f, Anchor = FramePoint.TopRight });
            var portrait = frames.GameFrames["origin 16 0"];
            Player.One.GameUi().Portrait.Fill(ring);
            Expect.Equal(1, portrait.Points.Count, "one point");
            Expect.Near(0.4f, First(portrait)?.X ?? 0.0f, "the middle stays the middle");
            Expect.Near(0.3f, First(portrait)?.Y ?? 0.0f, "at the frame's height");
            Expect.Near(0.06f, portrait.Width, "its width squeezed by 0.75 in a 16:9 window");
            Expect.Near(0.08f, portrait.Height, "its height as it is");
            Expect.Equal(false, frames.AutoPlace, "the game no longer places the HUD");
            Player.One.GameUi().Portrait.Fill(inner);
            Expect.Near(0.4225f, First(portrait)?.X ?? 0.0f, "a frame inside another: its place worked out through its parent, squeezed");
            Expect.Near(0.33f, First(portrait)?.Y ?? 0.0f, "up at the parent's top");
            Expect.Near(0.015f, portrait.Width, "its width squeezed");
            frames.WindowWidth = 1200;
            world.Advance(0.6f);
            Expect.Equal(1, portrait.Points.Count, "placed again, one point");
            Expect.Near(0.43f, First(portrait)?.X ?? 0.0f, "in a 4:3 window, unsqueezed");
            Expect.Near(0.02f, portrait.Width, "at the frame's width");
            var tied = Screen.Add(new Panel { Width = 0.05f, Height = 0.05f }, Game.Instance);
            tied.Attach(FramePoint.Center, Player.One.GameUi().Minimap, FramePoint.Center);
            Player.One.GameUi().Portrait.Fill(tied);
            Expect.True(world.Logged.Exists(line => line.Contains("cannot be worked out")), "a frame tied to a HUD piece refused: " + string.Join(" | ", world.Logged));
            Expect.Near(0.43f, First(portrait)?.X ?? 0.0f, "and the portrait stays");
        }

        /// <summary>The portrait's picture is hidden by a scale of nothing with the portrait still shown, which keeps the unit's voice (heard 11-29), set again every second and back at 1; a portrait whose picture was never hidden keeps the game's scale; another player's is not touched here.</summary>
        public static void PortraitPicture(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var portrait = frames.GameFrames["origin 16 0"];
            var piece = Player.One.GameUi().Portrait;
            Player.Two.GameUi().Portrait.PictureVisible = false;
            Expect.Near(1.0f, portrait.Scale, "another player's portrait: nothing changes here");
            Expect.Equal(false, Player.Two.GameUi().Portrait.PictureVisible, "reads what was set");
            portrait.Scale = 0.5f;
            piece.PictureVisible = true;
            Expect.Near(0.5f, portrait.Scale, "a picture never hidden is left as the game has it");
            piece.PictureVisible = false;
            Expect.Near(0.00001f, portrait.Scale, "scaled to nothing");
            Expect.Equal(true, portrait.Shown, "still shown, for the voice");
            Expect.Equal(true, piece.Visible, "and Visible as it was");
            portrait.Scale = 1.0f;
            world.Advance(1.05f);
            Expect.Near(0.00001f, portrait.Scale, "set again every second");
            piece.PictureVisible = true;
            Expect.Near(1.0f, portrait.Scale, "back");
        }

        /// <summary>With the whole HUD hidden, the portrait set Visible shows over it with its picture hidden, as the voice needs (heard 11-29), and so it does after the HUD comes back.</summary>
        public static void PortraitPictureHiddenHud(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var portrait = frames.GameFrames["origin 16 0"];
            var ui = Player.One.GameUi();
            portrait.Shown = false;
            ui.Visible = false;
            ui.Portrait.PictureVisible = false;
            ui.Portrait.Visible = true;
            Expect.Equal(true, frames.HudHidden, "the HUD hidden");
            Expect.Equal(true, portrait.Shown, "the portrait shown over it");
            Expect.Near(0.00001f, portrait.Scale, "with no picture");
            ui.Visible = true;
            Expect.Equal(false, frames.HudHidden, "the HUD back");
            Expect.Near(0.00001f, portrait.Scale, "the picture still hidden");
        }

        /// <summary>A frame added over the minimap before it first moves, by its piece or its name and for any player, is made once the minimap is under the console's backdrop on every machine, as the frames in it are, so they draw past the 4:3 middle once it moves (seen 11-30); a minimap nothing is added over is left alone.</summary>
        public static void FrameOverMinimap(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var minimap = frames.GameFrames["MiniMapFrame"];
            Screen.AddTo(new Image(), Player.One.GameUi().Portrait, Game.Instance);
            Expect.True(minimap.Parent == null, "no parent given while nothing is over it");
            var first = new Image();
            var inside = first.Add(new Image());
            Screen.AddTo(first, Player.Two.GameUi().Minimap, Game.Instance, Player.Two);
            Expect.Same(frames.GameFrames["ConsoleUIBackdrop"], minimap.Parent, "the minimap given its parent here too, for another player's frame");
            Expect.Same(minimap, frames.FrameOf(first.Handle!).Parent, "the frame under the minimap");
            Expect.True(frames.FrameOf(first.Handle!).Wide && frames.FrameOf(inside.Handle!).Wide, "it and the one in it draw past the 4:3 middle");
            var named = Screen.AddTo(new Image(), "MiniMapFrame", Game.Instance);
            Expect.Equal(true, frames.FrameOf(named.Handle!).Wide, "one added by the minimap's name too");
            var calls = minimap.Calls;
            Screen.AddTo(new Image(), Player.One.GameUi().Minimap, Game.Instance);
            Expect.Equal(calls, minimap.Calls, "its parent given once");
            var holder = Screen.Add(new Panel(), Game.Instance);
            Player.One.GameUi().Minimap.Attach(FramePoint.Center, holder, FramePoint.Center);
            Expect.Same(frames.GameFrames["ConsoleUIBackdrop"], minimap.Parent, "moved, under the same parent");
            Expect.Same(frames.FrameOf(holder.Handle!), minimap.Points[0].Other, "tied");
        }

        /// <summary>AddTo makes a frame the child of a game frame that keeps one, as the F10 menu's panel does; under a simple frame, where the game would give it another parent, the frame goes over the HUD and shows and hides with the game frame on each machine, checked every 0.03 s (seen 11-13).</summary>
        public static void AddToGameFrame(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var menu = Screen.AddTo(new Panel { Width = 0.1f, Height = 0.1f }, "EscMenuMainPanel", Game.Instance);
            Expect.Same(frames.GameFrames["EscMenuMainPanel"], frames.FrameOf(menu.Handle!).Parent, "the menu panel's own child");
            var detail = frames.GameFrames["SimpleInfoPanelUnitDetail"];
            detail.Shown = false;
            var ring = Screen.AddTo(new Panel { Width = 0.1f, Height = 0.1f }, "SimpleInfoPanelUnitDetail", Game.Instance);
            var fake = frames.FrameOf(ring.Handle!);
            Expect.Equal("GameUI", Root(fake).Under, "over the HUD, not under the simple frame");
            Expect.Equal(false, fake.Shown, "hidden while the panel is");
            detail.Shown = true;
            world.Advance(0.05f);
            Expect.Equal(true, fake.Shown, "shown with it a moment later");
            ring.Visible = false;
            Expect.Equal(false, fake.Shown, "hidden when set");
            detail.Shown = false;
            world.Advance(0.05f);
            detail.Shown = true;
            world.Advance(0.05f);
            Expect.Equal(false, fake.Shown, "still hidden as set");
            ring.Visible = true;
            Expect.Equal(true, fake.Shown, "shown again");
            var other = Screen.AddTo(new Panel(), "SimpleInfoPanelUnitDetail", Game.Instance, Player.Two);
            Expect.Equal(false, frames.FrameOf(other.Handle!).Shown, "another player's frame stays hidden here");
            var portrait = Screen.AddTo(new Panel(), Player.One.GameUi().Portrait, Game.Instance);
            Expect.Same(frames.GameFrames["origin 16 0"], frames.FrameOf(portrait.Handle!).Parent, "the portrait's own child");
        }

        private static FakeFrame Root(FakeFrame frame)
        {
            while (frame.Parent != null)
            {
                frame = frame.Parent;
            }

            return frame;
        }

        /// <summary>A map's frame ties itself to a piece of the HUD, on each machine to that machine's own.</summary>
        public static void FrameToPiece(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var label = Screen.Add(new Label { Text = "map" }, Game.Instance);
            label.Attach(FramePoint.Bottom, Player.One.GameUi().Minimap, FramePoint.Top, 0.0f, 0.01f);
            var fake = frames.FrameOf(label.Handle!);
            Expect.Equal(1, fake.Points.Count, "one point");
            Expect.Same(frames.GameFrames["MiniMapFrame"], fake.Points[0].Other, "tied to the minimap");
            Expect.Equal(1, fake.Points[0].OtherPoint, "its top");
        }

        /// <summary>A moved command or item button puts the game's button it sat in off the screen at no size, as it takes clicks where it was (seen 11-13), and the first move stops the game placing its HUD again; another player's move changes nothing here.</summary>
        public static void MovedButtonLeavesNothing(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var panel = Screen.Add(new Panel(), Game.Instance);
            Player.Two.GameUi().CommandButtons[4].Attach(FramePoint.Center, panel, FramePoint.Center);
            Expect.Equal(0, frames.GameFrames["CommandButton_4"].Points.Count, "another player's: nothing here");
            Expect.Equal(true, frames.AutoPlace, "the game still places the HUD here");
            Player.One.GameUi().CommandButtons[4].Attach(FramePoint.Center, panel, FramePoint.Center);
            Off(frames.GameFrames["CommandButton_4"], true, "the command button's holder");
            Expect.Same(frames.FrameOf(panel.Handle!), First(frames.GameFrames["origin 1 4"])?.Other, "the button tied to the panel");
            Expect.Equal(false, frames.AutoPlace, "the game no longer places the HUD");
            Player.One.GameUi().ItemButtons[5].Attach(FramePoint.Center, panel, FramePoint.Center);
            Off(frames.GameFrames["InventoryButton_5"], true, "the item button's holder");
            Expect.Equal(0, frames.GameFrames["InventoryButton_4"].Points.Count, "an item button not moved keeps its holder");
            frames.GameFrames["CommandButton_4"].Points.Clear();
            world.Advance(1.05f);
            Off(frames.GameFrames["CommandButton_4"], true, "put off again a second later, as the game puts it back");
        }

        /// <summary>The whole HUD hidden hides the command card's click blocker and puts it off the screen, every second; shown again, the blocker shows (seen 11-13).</summary>
        public static void HiddenHudHidesBlocker(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            Player.Two.GameUi().Visible = false;
            var blocker = frames.GameFrames["ConsoleUI child 5"];
            Expect.Equal(true, blocker.Shown, "another player's HUD: nothing here");
            Player.One.GameUi().Visible = false;
            Expect.Equal(false, blocker.Shown, "hidden");
            Off(blocker, true, "the blocker");
            blocker.Shown = true;
            world.Advance(1.05f);
            Expect.Equal(false, blocker.Shown, "hidden again a second later");
            Player.One.GameUi().Visible = true;
            Expect.Equal(true, blocker.Shown, "shown with the HUD");
        }

        /// <summary>With the whole HUD hidden, item buttons set Visible show alone: their first holder is shown, the inventory's text and cover stay hidden until set Visible too.</summary>
        public static void ItemButtonsAlone(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var ui = Player.One.GameUi();
            ui.Visible = false;
            frames.GameFrames["InventoryButton_0"].Shown = false;
            ui.ItemButtons[3].Visible = true;
            Expect.Equal(true, frames.GameFrames["InventoryButton_0"].Shown, "the first holder shown, which shows the buttons");
            Expect.Equal(0, frames.GameFrames["InventoryText"].Alpha, "the inventory's text see-through");
            Expect.Near(0.00001f, frames.GameFrames["SimpleInventoryCover"].Scale, "the cover scaled to nothing");
            Expect.Equal(true, ui.InventoryText.Visible, "the text reads as set");
            ui.InventoryText.Visible = true;
            Expect.Equal(255, frames.GameFrames["InventoryText"].Alpha, "the text set Visible over the HUD shows");
            ui.InventoryCover.Visible = false;
            ui.Visible = true;
            Expect.Near(0.00001f, frames.GameFrames["SimpleInventoryCover"].Scale, "the cover the map hid stays hidden with the HUD shown");
            ui.InventoryCover.Visible = true;
            Expect.Near(1.0f, frames.GameFrames["SimpleInventoryCover"].Scale, "and shows when set");
        }

        /// <summary>A hero button hidden, or the whole HUD, puts its glow off the screen, as hiding it does not hold (seen 11-12), every second; set Visible again, the glow is put back on its button.</summary>
        public static void GlowsWithHeroButtons(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var ui = Player.One.GameUi();
            ui.HeroButtons[1].Visible = false;
            Off(frames.GameFrames["origin 6 1"], false, "the hidden button's glow");
            Expect.Equal(0, frames.GameFrames["origin 6 0"].Points.Count, "a shown button's glow left alone");
            ui.Visible = false;
            Off(frames.GameFrames["origin 6 0"], false, "every glow with the HUD hidden");
            ui.HeroButtons[0].Visible = true;
            var back = First(frames.GameFrames["origin 6 0"]);
            Expect.Same(frames.GameFrames["origin 3 0"], back?.Other, "the glow put back on its hero button");
            Expect.Equal(4, back?.Point ?? -1, "by its centre");
            frames.GameFrames["origin 6 1"].Points.Clear();
            world.Advance(1.05f);
            Off(frames.GameFrames["origin 6 1"], false, "put off again a second later");
        }

        /// <summary>The selection icons shown over the hidden HUD show the panel alone, moved at no size; one unit's details and name stay hidden until set Visible, the name put back by its .fdf's point.</summary>
        public static void SelectionIconsAlone(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var ui = Player.One.GameUi();
            var panel = frames.GameFrames["parent of SimpleInfoPanelUnitDetail"];
            var spot = Screen.Add(new Panel(), Game.Instance);
            ui.Visible = false;
            panel.Shown = false;
            ui.SelectionIcons.Visible = true;
            Expect.Equal(true, panel.Shown, "the panel shown over the hidden HUD");
            ui.SelectionIcons.Attach(FramePoint.TopLeft, spot, FramePoint.TopRight);
            Expect.Near(0.0001f, panel.Width, "moved at no size");
            Expect.Same(frames.FrameOf(spot.Handle!), First(panel)?.Other, "tied to the map's frame");
            Expect.Near(0.00001f, frames.GameFrames["SimpleInfoPanelUnitDetail child 13"].Scale, "the details hidden");
            Expect.Equal(14, frames.GameFrames["SimpleInfoPanelUnitDetail"].Children.Count, "all 14 looked up");
            var name = frames.GameFrames["SimpleNameValue"];
            Off(name, false, "the name, a String, moved off");
            Expect.Near(0.0f, name.Width, "never sized");
            Expect.Near(1.0f, name.Scale, "never scaled");
            ui.UnitName.Visible = true;
            Expect.Same(frames.GameFrames["SimpleInfoPanelUnitDetail"], First(name)?.Other, "the name put back in the unit details");
            Expect.Equal(1, First(name)?.Point ?? -1, "by its top");
            panel.Points.Clear();
            panel.Shown = false;
            world.Advance(1.05f);
            Expect.Equal(true, panel.Shown, "shown again a second later");
            Expect.Equal(1, panel.Points.Count, "tied again");
            ui.SelectionIcons.Visible = false;
            Expect.Equal(false, panel.Shown, "hidden when set");
        }

        /// <summary>A building's queue: hidden with the HUD by a scale of nothing on the whole building panel, shown when set Visible over it; the building's name goes with UnitName, put back by its .fdf's point in the building panel.</summary>
        public static void BuildQueueAlone(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var ui = Player.One.GameUi();
            var panel = frames.GameFrames["SimpleInfoPanelBuildingDetail 1"];
            var name = frames.GameFrames["SimpleBuildingNameValue 1"];
            ui.Visible = false;
            Expect.Near(0.00001f, panel.Scale, "the building panel hidden with the HUD");
            Off(name, false, "the building's name, a String, moved off");
            ui.BuildQueue.Visible = true;
            Expect.Near(1.0f, panel.Scale, "the queue set Visible over the HUD");
            Expect.Equal(1, name.Points.Count, "the name still off, with UnitName hidden");
            ui.UnitName.Visible = true;
            Expect.Same(panel, First(name)?.Other, "the name put back in the building panel");
            Expect.Equal(1, First(name)?.Point ?? -1, "by its top");
            Expect.Near(1.0f, name.Scale, "the String never scaled");
            panel.Scale = 0.5f;
            world.Advance(1.05f);
            Expect.Near(0.5f, panel.Scale, "a shown queue left as the game has it");
            ui.BuildQueue.Visible = false;
            Expect.Near(0.00001f, panel.Scale, "hidden when set");
        }

        /// <summary>A letterboxed cinematic's end brings back what the map hid of the HUD (seen 11-13), so each player's HUD is set again at its end and every 0.03 s for a second; a cinematic still playing is left alone.</summary>
        public static void AfterCinematic(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var ui = Player.One.GameUi();
            ui.Visible = false;
            ui.Portrait.Visible = false;
            var cine = Cinematic.Play(c => Short(), Game.Instance);
            world.Advance(0.5f);
            frames.HudHidden = false;
            frames.GameFrames["origin 16 0"].Shown = true;
            world.Advance(0.5f);
            Expect.Equal(false, frames.HudHidden, "left alone while the cinematic plays");
            world.Advance(1.05f);
            Expect.Equal(true, cine.HasEnded, "the scene over");
            Expect.Equal(true, frames.HudHidden, "the HUD hidden again at the end");
            Expect.Equal(false, frames.GameFrames["origin 16 0"].Shown, "the portrait the map hid, hidden again");
            frames.GameFrames["origin 16 0"].Shown = true;
            world.Advance(0.1f);
            Expect.Equal(false, frames.GameFrames["origin 16 0"].Shown, "and again soon after, through the fade");
            world.Advance(0.6f);
            frames.GameFrames["origin 16 0"].Shown = true;
            world.Advance(0.1f);
            Expect.Equal(false, frames.GameFrames["origin 16 0"].Shown, "and past it");
            world.Advance(0.5f);
            frames.GameFrames["origin 16 0"].Shown = true;
            world.Advance(0.5f);
            Expect.Equal(true, frames.GameFrames["origin 16 0"].Shown, "not after the first second");
        }

        private static System.Collections.Generic.IEnumerable<Wait> Short()
        {
            yield return Wait.Seconds(2f);
        }

        // Two people, player one at this machine (player two at the second of two, TwinTests), each with the portrait hidden.
        private static FakeFramesWorld TwoHidePortraits(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.User);
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            Player.One.GameUi().Portrait.Visible = false;
            Player.Two.GameUi().Portrait.Visible = false;
            return frames;
        }

        // The game brings the portrait back; 0.1 s on, this machine has hidden it again, or left it alone.
        private static void PortraitBack(FakeWorld world, FakeFramesWorld frames, bool hiddenAgain, string when)
        {
            frames.GameFrames["origin 16 0"].Shown = true;
            world.Advance(0.1f);
            Expect.Equal(!hiddenAgain, frames.GameFrames["origin 16 0"].Shown, "the portrait shown, " + when);
        }

        /// <summary>A letterbox for this machine's player: the HUD is left alone in it and set again for a second after it. Run as two machines, the other player's makes the same timers (J216).</summary>
        public static void CinematicForOnePlayerInStep(FakeWorld world)
        {
            var frames = TwoHidePortraits(world);
            var cine = Cinematic.Play(c => Short(), Game.Instance, Player.One);
            PortraitBack(world, frames, false, "as it comes");
            world.Advance(0.5f);
            PortraitBack(world, frames, false, "in the letterbox");
            world.Advance(1.4f);
            Expect.Equal(true, cine.HasEnded, "the scene over");
            PortraitBack(world, frames, true, "just after it");
            world.Advance(0.5f);
            PortraitBack(world, frames, true, "through the fade");
            world.Advance(0.5f);
            PortraitBack(world, frames, false, "after the second");
        }

        /// <summary>Another player's letterbox sets this machine's HUD again for a second as it comes and as it goes. Run as two machines, that player's makes the same timers (J216).</summary>
        public static void CinematicForOtherPlayerInStep(FakeWorld world)
        {
            var frames = TwoHidePortraits(world);
            var cine = Cinematic.Play(c => Short(), Game.Instance, Player.Two);
            PortraitBack(world, frames, true, "as it comes");
            world.Advance(1.0f);
            PortraitBack(world, frames, false, "a second on");
            world.Advance(0.9f);
            Expect.Equal(true, cine.HasEnded, "the scene over");
            PortraitBack(world, frames, true, "just after it");
            world.Advance(1.0f);
            PortraitBack(world, frames, false, "after the second");
        }

        /// <summary>Everyone's letterbox leaves every HUD alone in it and sets it again for a second after it, with the same timers on two machines.</summary>
        public static void CinematicForEveryoneInStep(FakeWorld world)
        {
            var frames = TwoHidePortraits(world);
            var cine = Cinematic.Play(c => Short(), Game.Instance);
            PortraitBack(world, frames, false, "as it comes");
            world.Advance(2.0f);
            Expect.Equal(true, cine.HasEnded, "the scene over");
            PortraitBack(world, frames, true, "just after it");
            world.Advance(1.0f);
            PortraitBack(world, frames, false, "after the second");
        }

        /// <summary>Letterboxes that come and go while the timers of earlier ones run: the machines' timers stay in step, and none sets the HUD of a player in a letterbox (J216).</summary>
        public static void CinematicsOverlapInStep(FakeWorld world)
        {
            var frames = TwoHidePortraits(world);
            var first = Cinematic.Play(c => Short(), Game.Instance, Player.One);
            world.Advance(2.1f);
            Expect.Equal(true, first.HasEnded, "the first over");
            var theirs = Cinematic.Play(c => Short(), Game.Instance, Player.Two);
            world.Advance(0.2f);
            var second = Cinematic.Play(c => Short(), Game.Instance, Player.One);
            PortraitBack(world, frames, false, "in the second, with the timers of the two before it running");
            second.Skip();
            PortraitBack(world, frames, true, "as it is skipped, with the other's still playing");
            world.Advance(1.2f);
            PortraitBack(world, frames, false, "a second after the skip");
            world.Advance(0.4f);
            Expect.Equal(true, theirs.HasEnded, "the other over");
            PortraitBack(world, frames, true, "as the other's goes");
            world.Advance(1.2f);
            PortraitBack(world, frames, false, "a second after the last");
        }

        /// <summary>Each change of a letterbox, its coming or its going and whoever it is for, makes one timer of about a second, so as many run at once as there were changes in the last second, and all of them end (J216).</summary>
        public static void CinematicChangeTimers(FakeWorld world)
        {
            TwoHidePortraits(world);
            var before = Runtime.Scheduler.Count;
            Cinematic.Play(c => Short(), Game.Instance, Player.One).Skip();
            Cinematic.Play(c => Short(), Game.Instance, Player.Two).Skip();
            world.Advance(0.1f);
            Expect.Equal(4, Runtime.Scheduler.Count - before, "two that came and went");
            world.Advance(1.1f);
            Expect.Equal(0, Runtime.Scheduler.Count - before, "all over a second later");
        }

        // Past the letterbox's fade and the second in which the HUD is set again.
        private const float WellAfter = 1.6f;

        private static int AlphaOf(FakeFramesWorld frames, Frame frame)
        {
            return frames.FrameOf(frame.Handle!).Alpha;
        }

        /// <summary>A letterbox takes the minimap and the frames over it to opacity 0 and then 255 (read 11-30). After it, each has its own again: the outer one, a frame in it that takes the outer one's, one with its own, one in that, and a turned-off button's faded picture. Frames under the screen's roots kept theirs.</summary>
        public static void CinematicKeepsMinimapAlpha(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var outer = new Image { Alpha = 120 };
            var plain = outer.Add(new Image());
            var own = outer.Add(new Image { Alpha = 60 });
            var deep = own.Add(new Image { Alpha = 200 });
            var button = outer.Add(new IconButton { Icon = "rune.blp", Enabled = false });
            Screen.AddTo(outer, Player.One.GameUi().Minimap, Game.Instance);
            var beneath = Screen.Add(new Image { Alpha = 120 }, Game.Instance);
            var over = Screen.AddOver(new Image { Alpha = 120 }, Game.Instance);
            var picture = frames.FrameOf(button.Handle!).Children[0];
            System.Func<string> read = () => AlphaOf(frames, outer) + " " + AlphaOf(frames, plain) + " " + AlphaOf(frames, own) + " " + AlphaOf(frames, deep) + " " + picture.Alpha;
            var set = "120 120 60 200 " + Moonwell.IconButton.DisabledAlpha;
            Expect.Equal(set, read(), "as set");
            var cine = Cinematic.Play(c => Short(), Game.Instance);
            world.Advance(1.5f);
            Expect.Equal("0 0 0 0 0", read(), "gone with the minimap in the letterbox");
            world.Advance(0.6f);
            Expect.Equal(true, cine.HasEnded, "the scene over");
            world.Advance(WellAfter);
            Expect.Equal(255, frames.GameFrames["MiniMapFrame"].Alpha, "the minimap back");
            Expect.Equal(set, read(), "each as set again");
            Expect.Equal("120 120", AlphaOf(frames, beneath) + " " + AlphaOf(frames, over), "beneath and over the HUD, as set");
        }

        // Runs 130 steps of 0.01 s and answers the one in which the frame first reads shown, -1 for none. It must never read shown with an opacity other than its own.
        private static int FirstShown(FakeWorld world, FakeFramesWorld frames, Frame frame, string what, System.Action<int>? before = null)
        {
            var first = -1;
            for (var step = 1; step <= 130; step++)
            {
                before?.Invoke(step);
                world.Advance(0.01f);
                var fake = frames.FrameOf(frame.Handle!);
                if (frames.ReadsShown(fake))
                {
                    first = first < 0 ? step : first;
                    Expect.Equal(frame.Alpha, fake.Alpha, what + ", shown at step " + step + ": its opacity");
                }
            }

            return first;
        }

        // Everyone's letterbox, skipped once it is in.
        private static void LetterboxCame(FakeWorld world, Player? shownTo = null)
        {
            var cine = Cinematic.Play(c => Short(), Game.Instance, shownTo);
            world.Advance(1.2f);
            cine.Skip();
        }

        /// <summary>The game's fade as read on 11-30: both pieces' and their frames' opacity in eight steps over 0.5 s, and when each reads shown. A check of the fake.</summary>
        public static void FadeAsRead(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var minimap = frames.GameFrames["MiniMapFrame"];
            var portrait = frames.GameFrames["origin 16 0"];
            var over = frames.FrameOf(Screen.AddTo(new Image { Alpha = 120 }, Player.One.GameUi().Portrait, Game.Instance).Handle!);
            var read = "";
            System.Action<string> note = now => read += read.EndsWith(now) ? "" : " " + now;
            var cine = Cinematic.Play(c => Short(), Game.Instance);
            for (var step = 0; step < 70; step++)
            {
                world.Advance(0.01f);
                note(minimap.Alpha + "");
            }

            Expect.Equal(" 255 223 191 159 127 95 63 31 0", read, "down, as it comes");
            Expect.Equal(false, frames.ReadsShown(minimap) || frames.ReadsShown(portrait), "both read hidden");
            cine.Skip();
            Expect.Equal("True False", frames.ReadsShown(minimap) + " " + frames.ReadsShown(portrait), "as it goes, only the minimap reads shown");
            read = "";
            for (var step = 0; step < 60; step++)
            {
                world.Advance(0.01f);
                note(minimap.Alpha + "");
                Expect.Equal(minimap.Alpha, portrait.Alpha, "the portrait's opacity, the minimap's");
            }

            Expect.Equal(" 0 31 63 95 127 159 191 223 255", read, "and back up");
            Expect.Equal(false, frames.ReadsShown(portrait), "the portrait not yet");
            world.Advance(0.05f);
            Expect.Equal(true, frames.ReadsShown(portrait) && frames.ReadsShown(over), "a step later");
        }

        /// <summary>Frames over the minimap stay hidden while the HUD fades back after a letterbox, and then show, each with its own opacity from the first instant, whether the game's last step comes early or late (decision 405). One the map hid, and another player's, stay hidden.</summary>
        public static void MinimapFramesWaitForFade(FakeWorld world)
        {
            world.SetSlot(1, SlotState.Playing, Controller.User);
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var ui = Player.One.GameUi();
            var outer = new Image { Alpha = 120 };
            var inside = outer.Add(new Image { Alpha = 60 });
            Screen.AddTo(outer, ui.Minimap, Game.Instance);
            var solid = Screen.AddTo(new Image(), ui.Minimap, Game.Instance);
            var hidden = Screen.AddTo(new Image { Alpha = 90, Visible = false }, ui.Minimap, Game.Instance);
            var theirs = Screen.AddTo(new Image { Alpha = 70 }, Player.Two.GameUi().Minimap, Game.Instance, Player.Two);
            for (var late = 0; late < 2; late++)
            {
                frames.FirstFadeStep = late == 0 ? 0.03f : 0.125f;
                var when = late == 0 ? "an early last step" : "a late last step";
                LetterboxCame(world);
                Expect.Equal(false, frames.ReadsShown(frames.FrameOf(outer.Handle!)) || frames.ReadsShown(frames.FrameOf(solid.Handle!)), when + ": both hidden as it goes");
                var first = FirstShown(world, frames, outer, when, step =>
                {
                    if (step == 45)
                    {
                        Expect.Equal(false, frames.ReadsShown(frames.FrameOf(solid.Handle!)), when + ": a solid one waits too");
                    }
                });
                Expect.True(first > 57 && first < 100, when + ": the outer one shows soon after the fade, at step " + first);
                Expect.Equal("120 60 255", AlphaOf(frames, outer) + " " + AlphaOf(frames, inside) + " " + AlphaOf(frames, solid), when + ": each with its own opacity");
                Expect.Equal(true, frames.ReadsShown(frames.FrameOf(inside.Handle!)) && frames.ReadsShown(frames.FrameOf(solid.Handle!)), when + ": the rest show too");
                Expect.Equal(false, frames.FrameOf(hidden.Handle!).Shown || frames.FrameOf(theirs.Handle!).Shown, when + ": not one the map hid, or another player's");
                world.Advance(1.0f);
            }
        }

        /// <summary>Frames over the portrait, which the game hides with it through the fade, show with it and with their own opacity from the first instant, whether its last step comes early or late.</summary>
        public static void PortraitFramesShowWithOwnAlpha(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var over = Screen.AddTo(new Image { Alpha = 120 }, Player.One.GameUi().Portrait, Game.Instance);
            for (var late = 0; late < 2; late++)
            {
                frames.FirstFadeStep = late == 0 ? 0.03f : 0.125f;
                var when = late == 0 ? "an early last step" : "a late last step";
                LetterboxCame(world);
                var first = FirstShown(world, frames, over, when);
                Expect.True(first > 0, when + ": it shows");
                Expect.Equal(true, frames.ReadsShown(frames.GameFrames["origin 16 0"]), when + ": with the portrait");
                world.Advance(1.0f);
            }
        }

        /// <summary>A frame added or shown over the minimap while the HUD fades back waits for its end and then shows with its own opacity; one hidden meanwhile stays hidden, and an opacity set is the one it has.</summary>
        public static void MinimapFramesChangedInFade(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var minimap = Player.One.GameUi().Minimap;
            var shown = Screen.AddTo(new Image { Alpha = 80, Visible = false }, minimap, Game.Instance);
            var hidden = Screen.AddTo(new Image { Alpha = 90 }, minimap, Game.Instance);
            var faded = Screen.AddTo(new Image { Alpha = 100 }, minimap, Game.Instance);
            Image? added = null;
            LetterboxCame(world);
            world.Advance(0.2f);
            added = Screen.AddTo(new Image { Alpha = 70 }, minimap, Game.Instance);
            shown.Visible = true;
            hidden.Visible = false;
            faded.Alpha = 110;
            var before = frames.ReadsShown(frames.FrameOf(added.Handle!)) || frames.ReadsShown(frames.FrameOf(shown.Handle!)) || frames.ReadsShown(frames.FrameOf(faded.Handle!));
            Expect.Equal(false, before, "none shows in the fade");
            Expect.True(FirstShown(world, frames, added, "added in it") > 37, "shown after the fade");
            Expect.Equal("70 80 110", AlphaOf(frames, added) + " " + AlphaOf(frames, shown) + " " + AlphaOf(frames, faded), "each with its own opacity");
            Expect.Equal(true, frames.FrameOf(shown.Handle!).Shown && frames.FrameOf(faded.Handle!).Shown, "the one shown in it, and the other");
            Expect.Equal(false, frames.FrameOf(hidden.Handle!).Shown, "the one hidden in it");
        }

        /// <summary>A letterbox of this machine's that comes while the HUD fades back keeps the frames over the minimap hidden until its own fade back is over; another player's that comes and goes then changes nothing here.</summary>
        public static void LetterboxInFade(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.User);
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var image = Screen.AddTo(new Image { Alpha = 120 }, Player.One.GameUi().Minimap, Game.Instance);
            LetterboxCame(world, Player.One);
            var alone = FirstShown(world, frames, image, "alone");
            Expect.True(alone > 0, "shown after a fade");
            world.Advance(1.0f);
            LetterboxCame(world, Player.One);
            Cinematic? theirs = null;
            Expect.Equal(alone, FirstShown(world, frames, image, "with another player's", step =>
            {
                if (step == 20)
                {
                    theirs = Cinematic.Play(c => Short(), Game.Instance, Player.Two);
                }
                else if (step == 40)
                {
                    theirs!.Skip();
                }
            }), "the step it shows at, as alone");
            world.Advance(1.0f);
            LetterboxCame(world, Player.One);
            world.Advance(0.2f);
            var again = Cinematic.Play(c => Short(), Game.Instance, Player.One);
            Expect.Equal(-1, FirstShown(world, frames, image, "in the second", null), "hidden through the second, past the first's fade");
            again.Skip();
            Expect.Equal(alone, FirstShown(world, frames, image, "after the second"), "the step it shows at after the second, as alone");
        }

        /// <summary>The fade gives the frames over the portrait its opacity too (read 11-30). After it, each has its own again, as those over the minimap do, also one made during it and for another player.</summary>
        public static void CinematicKeepsPortraitAlpha(FakeWorld world)
        {
            world.SetSlot(1, SlotState.Playing, Controller.User);
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var outer = new Image { Alpha = 120 };
            var own = outer.Add(new Image { Alpha = 60 });
            Screen.AddTo(outer, Player.One.GameUi().Portrait, Game.Instance);
            var theirs = Screen.AddTo(new Image { Alpha = 70 }, Player.Two.GameUi().Portrait, Game.Instance, Player.Two);
            Cinematic.Play(c => Short(), Game.Instance);
            world.Advance(1.5f);
            Expect.Equal("0 0 0", AlphaOf(frames, outer) + " " + AlphaOf(frames, own) + " " + AlphaOf(frames, theirs), "gone with the portrait in the letterbox");
            var late = Screen.AddTo(new Image { Alpha = 90 }, Player.One.GameUi().Portrait, Game.Instance);
            world.Advance(0.6f + WellAfter);
            Expect.Equal(255, frames.GameFrames["origin 16 0"].Alpha, "the portrait back");
            Expect.Equal("120 60 70 90", AlphaOf(frames, outer) + " " + AlphaOf(frames, own) + " " + AlphaOf(frames, theirs) + " " + AlphaOf(frames, late), "each as set again");
        }

        /// <summary>A frame added over the minimap during the letterbox, one added to a frame there, and an opacity set then have their own opacity after it.</summary>
        public static void CinematicKeepsAlphaSetDuring(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var minimap = Player.One.GameUi().Minimap;
            var first = Screen.AddTo(new Image { Alpha = 120 }, minimap, Game.Instance);
            Cinematic.Play(c => Short(), Game.Instance);
            world.Advance(1.0f);
            var late = Screen.AddTo(new Image { Alpha = 90 }, minimap, Game.Instance);
            var inside = first.Add(new Image { Alpha = 70 });
            first.Alpha = 150;
            inside.Alpha = 80;
            world.Advance(1.1f + WellAfter);
            Expect.Equal("150 80 90", AlphaOf(frames, first) + " " + AlphaOf(frames, inside) + " " + AlphaOf(frames, late), "each as last set");
        }

        /// <summary>A second letterbox soon after the first, before the HUD is done being set again, leaves the frames over the minimap with their own opacity after it too.</summary>
        public static void CinematicsInARowKeepMinimapAlpha(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var image = Screen.AddTo(new Image { Alpha = 120 }, Player.One.GameUi().Minimap, Game.Instance);
            Cinematic.Play(c => Short(), Game.Instance);
            world.Advance(2.4f);
            var second = Cinematic.Play(c => Short(), Game.Instance);
            world.Advance(0.2f);
            second.Skip();
            world.Advance(WellAfter);
            Expect.Equal(255, frames.GameFrames["MiniMapFrame"].Alpha, "the minimap back");
            Expect.Equal(120, AlphaOf(frames, image), "the frame as set");
        }

        // Shows and skips this machine's player's letterbox once it is in, runs what comes right after, and answers how many of the 300 steps of 0.01 s it runs the frame takes to have its opacity again; -1 for none. It runs them all, as a second machine (TwinTests) must take the same time.
        private static int StepsToAlpha(FakeWorld world, FakeFramesWorld frames, Frame frame, System.Action<int> after)
        {
            var cine = Cinematic.Play(c => Short(), Game.Instance, Player.One);
            world.Advance(1.2f);
            Expect.Equal(0, AlphaOf(frames, frame), "gone with the minimap");
            cine.Skip();
            var back = -1;
            for (var step = 1; step <= 300; step++)
            {
                after(step);
                world.Advance(0.01f);
                if (back < 0 && AlphaOf(frames, frame) == frame.Alpha)
                {
                    back = step;
                }
            }

            return back;
        }

        /// <summary>Another player's letterbox that comes and goes while this machine's HUD fades back does not delay the opacity of the frames over the minimap, as no letterbox of this machine's went.</summary>
        public static void OtherLetterboxDelaysNoMinimapAlpha(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.User);
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var image = Screen.AddTo(new Image { Alpha = 120 }, Player.One.GameUi().Minimap, Game.Instance);
            var alone = StepsToAlpha(world, frames, image, step => { });
            Expect.True(alone > 0, "back with no other letterbox");
            Cinematic? theirs = null;
            var other = StepsToAlpha(world, frames, image, step =>
            {
                if (step == 20)
                {
                    theirs = Cinematic.Play(c => Short(), Game.Instance, Player.Two);
                }
                else if (step == 40)
                {
                    theirs!.Skip();
                }
            });
            Expect.Equal(alone, other, "steps until it is back, as with no other letterbox");
        }

        /// <summary>However many changes of a letterbox come in a second, each with its own timer (J216), the frames over the minimap are given their opacity, and a button there its picture, as often as after one letterbox.</summary>
        public static void MinimapAlphaOnceAStep(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.User);
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var outer = new Image { Alpha = 120 };
            var inside = outer.Add(new Image { Alpha = 60 });
            var button = outer.Add(new IconButton { Icon = "rune.blp", Enabled = false });
            Screen.AddTo(outer, Player.One.GameUi().Minimap, Game.Instance);

            // Not the outer one's calls, as each change shows or hides that too.
            var fake = frames.FrameOf(inside.Handle!);
            var picture = frames.FrameOf(button.Handle!).Children[0];
            System.Func<System.Action, string> calls = after =>
            {
                var cine = Cinematic.Play(c => Short(), Game.Instance, Player.One);
                world.Advance(1.2f);
                var was = fake.Calls;
                var painted = picture.Calls;
                cine.Skip();
                world.Advance(0.2f);
                after();
                world.Advance(2.5f);
                Expect.Equal("60 " + Moonwell.IconButton.DisabledAlpha, fake.Alpha + " " + picture.Alpha, "both as set");
                return (fake.Calls - was) + " for the image inside, " + (picture.Calls - painted) + " for the button's picture";
            };
            var alone = calls(() => { });
            Expect.Equal(alone, calls(() =>
            {
                Cinematic.Play(c => Short(), Game.Instance, Player.Two).Skip();
                Cinematic.Play(c => Short(), Game.Instance, Player.Two).Skip();
            }), "calls to the game, with another player's that came and went twice");
            Expect.Equal(alone, calls(() =>
            {
                Cinematic.Play(c => Short(), Game.Instance, Player.One).Skip();
                Cinematic.Play(c => Short(), Game.Instance, Player.One).Skip();
            }), "with this machine's that came and went twice more");
        }

        /// <summary>Frames for one player and for everyone over the minimap have their own opacity after everyone's letterbox; another player's letterbox changes none of them here.</summary>
        public static void CinematicKeepsMinimapAlphaForOnePlayer(FakeWorld world)
        {
            world.SetSlot(1, SlotState.Playing, Controller.User);
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var mine = Screen.AddTo(new Image { Alpha = 120 }, Player.One.GameUi().Minimap, Game.Instance, Player.One);
            var theirs = Screen.AddTo(new Image { Alpha = 90 }, Player.Two.GameUi().Minimap, Game.Instance, Player.Two);
            var all = Screen.AddTo(new Image { Alpha = 60 }, "MiniMapFrame", Game.Instance);
            System.Func<string> read = () => AlphaOf(frames, mine) + " " + AlphaOf(frames, theirs) + " " + AlphaOf(frames, all);
            Cinematic.Play(c => Short(), Game.Instance, Player.Two);
            world.Advance(1.0f);
            Expect.Equal("120 90 60", read(), "no letterbox here: left alone");
            world.Advance(1.1f + WellAfter);
            Expect.Equal("120 90 60", read(), "and after it");
            Cinematic.Play(c => Short(), Game.Instance);
            world.Advance(1.0f);
            Expect.Equal("0 0 0", read(), "gone in everyone's");
            world.Advance(1.1f + WellAfter);
            Expect.Equal("120 90 60", read(), "each as set, another player's hidden frame too");
            Expect.Equal(false, frames.FrameOf(theirs.Handle!).Shown, "still hidden here");
        }

#if DEBUG
        /// <summary>The -frames command also walks the simple UI's parent, and writes a frame it reaches a second time once, where it first reached it.</summary>
        public static void FrameTreeSimpleParent(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            var debug = FakeDebugWorld.Install(world);
            var frames = FrameCases.Installed();
            frames.GameChildCounts["origin 18 0"] = 2;
            var parent = frames.FrameOf(frames.OriginFrame(18, 0)!);
            var console = frames.FrameOf(frames.GameFrame("ConsoleUI")!);
            console.Name = "ConsoleUI";
            frames.ChildAt(frames.OriginFrame(18, 0)!, 1);
            parent.Children[1].Name = "SimpleChild";
            parent.Children.Add(console);
            world.Chat(Player.Get(0), "-frames");
            var file = debug.Files["Moonwell\\frames.txt"];
            Expect.True(file.Contains("simple UI parent"), "the root named: " + string.Join(" | ", file));
            Expect.True(file.Contains("    1 SimpleChild 0 by 0"), "its child written: " + string.Join(" | ", file));
            Expect.Equal(1, file.FindAll(line => line.Contains(" ConsoleUI ")).Count, "ConsoleUI reached twice, written once: " + string.Join(" | ", file));
        }
        /// <summary>In a game of several people the -frames command writes a command or item button without asking for its children, which come at another time on each machine and use up a handle id each; with one person it walks them.</summary>
        public static void FrameTreeLeavesTheButtonsOfSeveralPeople(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.User);
            var debug = FakeDebugWorld.Install(world);
            var frames = FrameCases.Installed();
            frames.GameChildCounts["origin 0 0"] = 1;
            frames.GameChildCounts["origin 1 0"] = 2;
            frames.GameChildCounts["origin 7 0"] = 2;
            var root = frames.OriginFrame(0, 0)!;
            frames.ChildAt(root, 0);
            var top = frames.FrameOf(root);
            top.Children.Clear();
            top.Children.Add(frames.FrameOf(frames.OriginFrame(1, 0)!));
            top.Children.Add(frames.FrameOf(frames.OriginFrame(7, 0)!));
            frames.ChildAsked.Clear();
            world.Chat(Player.Get(0), "-frames");
            Expect.Equal(0, frames.ChildAsked.FindAll(name => name == "origin 1 0" || name == "origin 7 0").Count, "no child of a button asked for: " + string.Join(", ", frames.ChildAsked));
            var file = debug.Files["Moonwell\\frames.txt"];
            Expect.True(file.Exists(line => line.Contains("0 ") && line.Contains("by")), "the buttons are written: " + string.Join(" | ", file));
        }

        /// <summary>The -frames command writes the game's frame tree to its own file, as the log keeps too few lines: each frame's index, name, size, whether it shows and its children; the typer is told where.</summary>
        public static void FrameTreeCommand(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            var debug = FakeDebugWorld.Install(world);
            var frames = FrameCases.Installed();
            frames.GameChildCounts["origin 0 0"] = 2;
            var console = frames.FrameOf(frames.ChildAt(frames.GameFrame("origin 0 0")!, 1));
            console.Name = "ConsoleUI";
            console.Width = 0.8f;
            console.Shown = false;
            world.Chat(Player.Get(0), "-frames");
            var file = debug.Files.TryGetValue("Moonwell\\frames.txt", out var lines) ? lines : new System.Collections.Generic.List<string>();
            Expect.Equal("game UI", file.Count > 0 ? file[0] : "(no file)", "the root named first");
            Expect.True(file.Contains("    1 ConsoleUI 0.8 by 0 hidden"), "a child, indented under its root: " + string.Join(" | ", file));
            Expect.True(world.PrintedTexts.Exists(line => line.Contains("frames written to CustomMapData\\Moonwell\\frames.txt")), "the typer told where: " + string.Join(" | ", world.PrintedTexts));
        }
#endif

        /// <summary>A frame's first point; null when it has none, as at a machine where the piece is not moved.</summary>
        private static FakePoint? First(FakeFrame frame)
        {
            return frame.Points.Count > 0 ? frame.Points[0] : null;
        }

        /// <summary>Checks a game frame was put off the screen: one point far above it, at no size when sized.</summary>
        private static void Off(FakeFrame frame, bool sized, string what)
        {
            Expect.Equal(1, frame.Points.Count, what + ": one point");
            if (frame.Points.Count != 1)
            {
                return;
            }

            Expect.True(frame.Points[0].Other == null && frame.Points[0].Y > 1.0f, what + ": off the screen");
            if (sized)
            {
                Expect.Near(0.0001f, frame.Width, what + ": at no size");
            }
        }

        /// <summary>The game's chat messages are hidden and shown for one player by Visible, and stay hidden when the whole HUD is hidden and shown.</summary>
        public static void ChatMessagesVisible(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var chat = frames.GameFrames["origin 13 0"];
            Player.Two.GameUi().ChatMessages.Visible = false;
            Expect.Equal(true, chat.Shown, "another player's chat: nothing changes here");
            Expect.Equal(false, Player.Two.GameUi().ChatMessages.Visible, "reads what was set");
            var ui = Player.One.GameUi();
            Expect.Equal(true, ui.ChatMessages.Visible, "shown unless set");
            ui.ChatMessages.Visible = false;
            Expect.Equal(false, chat.Shown, "this player's chat hidden");
            ui.Visible = false;
            ui.Visible = true;
            Expect.Equal(false, chat.Shown, "still hidden after the HUD is hidden and shown");
            ui.ChatMessages.Visible = true;
            Expect.Equal(true, chat.Shown, "shown again");
        }
    }
}
