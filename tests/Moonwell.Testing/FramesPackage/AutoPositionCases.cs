using System;

namespace Moonwell.Testing
{
    /// <summary>
    /// Cases for the game's auto position, which a moved piece of the HUD turns off and a letterbox needs on for its portrait
    /// (J215, decision 406). It goes on only on a screen with a letterbox, so these are also run as two machines.
    /// </summary>
    public static class AutoPositionCases
    {
        private const string InBox = "in its box";

        /// <summary>The minimap moved with Fill.</summary>
        public static void Minimap(FakeWorld world)
        {
            Through(world, (ui, spot) =>
            {
                ui.Minimap.Fill(spot);
                return ui.Minimap;
            });
        }

        /// <summary>The minimap in the kit's cluster.</summary>
        public static void Cluster(FakeWorld world)
        {
            Through(world, (ui, spot) =>
            {
                var cluster = Screen.Add(new MinimapCluster(), Game.Instance, Player.One);
                cluster.Follow(Player.One);
                return ui.Minimap;
            });
        }

        /// <summary>A command button.</summary>
        public static void CommandButton(FakeWorld world)
        {
            Through(world, (ui, spot) =>
            {
                ui.CommandButtons[0].Attach(FramePoint.Center, spot, FramePoint.Center);
                return ui.CommandButtons[0];
            });
        }

        /// <summary>An item button.</summary>
        public static void ItemButton(FakeWorld world)
        {
            Through(world, (ui, spot) =>
            {
                ui.ItemButtons[0].Attach(FramePoint.Center, spot, FramePoint.Center);
                return ui.ItemButtons[0];
            });
        }

        /// <summary>The selection icons.</summary>
        public static void SelectionIcons(FakeWorld world)
        {
            Through(world, (ui, spot) =>
            {
                ui.SelectionIcons.Attach(FramePoint.TopLeft, spot, FramePoint.TopLeft);
                return ui.SelectionIcons;
            });
        }

        /// <summary>The portrait, which is placed again every second, in the letterbox too.</summary>
        public static void Portrait(FakeWorld world)
        {
            Through(world, (ui, spot) =>
            {
                ui.Portrait.Fill(spot);
                return ui.Portrait;
            });
        }

        /// <summary>The portrait and the minimap: the portrait is put back with auto position off too.</summary>
        public static void PortraitAndMinimap(FakeWorld world)
        {
            Through(world, (ui, spot) =>
            {
                ui.Minimap.Fill(spot);
                ui.Portrait.Fill(spot);
                return ui.Portrait;
            });
        }

        /// <summary>A piece first moved in a letterbox leaves auto position as it is until that goes; then it is off, and the next letterbox has it on.</summary>
        public static void FirstMovedInLetterbox(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            var cine = Cinematic.Play(c => Scene(), Game.Instance);
            world.Advance(0.5f);
            Player.One.GameUi().Minimap.Fill(spot);
            FirstMoveThrough(world, frames, cine, Player.One.GameUi().Minimap);
        }

        /// <summary>The portrait first filled in a letterbox, and placed again every second in it, leaves auto position as it is until that goes.</summary>
        public static void PortraitFirstFilledInLetterbox(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            var cine = Cinematic.Play(c => Scene(), Game.Instance);
            world.Advance(0.5f);
            Player.One.GameUi().Portrait.Fill(spot);
            FirstMoveThrough(world, frames, cine, Player.One.GameUi().Portrait);
        }

        /// <summary>A map that has moved nothing never touches auto position: through cinematics, a load, hidden pieces and a minimap scaled in its own place, which is drawn after the letterbox.</summary>
        public static void NothingMoved(FakeWorld world)
        {
            var frames = Start(world, out _);
            var ui = Player.One.GameUi();
            ui.Minimap.Scale = 0.8f;
            ui.CommandButtons[1].Visible = false;
            ui.Portrait.PictureVisible = false;
            world.Advance(1.2f);
            var cine = Cinematic.Play(c => Scene(), Game.Instance);
            world.Advance(1.5f);
            cine.Skip();
            world.Advance(1.5f);
            Expect.Equal(true, frames.MinimapDrawn(), "the scaled minimap drawn after the letterbox");
            Load(world, frames);
            Cinematic.Play(c => Scene(), Game.Instance, Player.Two).Skip();
            Cinematic.Play(c => Scene(), Game.Instance, letterbox: false).Skip();
            world.Advance(1.5f);
            Expect.Equal(0, frames.AutoPlaceCalls.Count, "auto position never touched");
        }

        /// <summary>A minimap scaled in its own place, with a command button moved: it is drawn after the letterbox, and auto position goes on and off as for the button.</summary>
        public static void ScaledMinimapAndMovedButton(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            var ui = Player.One.GameUi();
            ui.Minimap.Scale = 0.8f;
            ui.CommandButtons[0].Attach(FramePoint.Center, spot, FramePoint.Center);
            world.Advance(0.5f);
            var cine = Cinematic.Play(c => Scene(), Game.Instance);
            Expect.Equal(InBox, frames.LetterboxPortrait, "the letterbox's portrait");
            world.Advance(1.5f);
            cine.Skip();
            Expect.Equal(false, frames.AutoPlace, "off as the letterbox goes");
            world.Advance(1.5f);
            Expect.Equal(true, frames.MinimapDrawn(), "the scaled minimap drawn");
            Expect.Near(0.8f, frames.GameFrames["MiniMapFrame"].Scale, "at its scale");
            Expect.Equal(0, frames.GameFrames["MiniMapFrame"].Points.Count, "in its own place");
        }

        /// <summary>Another player's letterbox leaves auto position off on this screen, as it comes, in it and as it goes; so does a cinematic with no letterbox.</summary>
        public static void NoLetterboxHere(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            Player.One.GameUi().Minimap.Fill(spot);
            world.Advance(0.5f);
            var theirs = Cinematic.Play(c => Scene(), Game.Instance, Player.Two);
            Expect.Equal(false, frames.AutoPlace, "off as the other's comes");
            world.Advance(1.5f);
            theirs.Skip();
            world.Advance(1.5f);
            var plain = Cinematic.Play(c => Scene(), Game.Instance, letterbox: false);
            world.Advance(1.5f);
            plain.Skip();
            world.Advance(1.5f);
            Expect.Equal(false, frames.AutoPlace, "off after both");
            Expect.Equal(false, frames.AutoPlaceCalls.Contains(true), "and never on");
        }

        /// <summary>Another player's letterbox that ends, or a cinematic of theirs that starts, while this screen has its own leaves auto position on here.</summary>
        public static void OtherLetterboxInThis(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            Player.One.GameUi().Minimap.Fill(spot);
            var theirs = Cinematic.Play(c => Scene(), Game.Instance, Player.Two);
            world.Advance(0.5f);
            var mine = Cinematic.Play(c => Scene(), Game.Instance, Player.One);
            Expect.Equal(InBox, frames.LetterboxPortrait, "the letterbox's portrait");
            world.Advance(0.5f);
            theirs.Skip();
            Expect.Equal(true, frames.AutoPlace, "on as the other's goes");
            world.Advance(0.5f);
            Cinematic.Play(c => Scene(), Game.Instance, Player.Two);
            world.Advance(0.5f);
            Expect.Equal(true, frames.AutoPlace, "on as another of theirs comes");
            mine.Skip();
            Expect.Equal(false, frames.AutoPlace, "off as this screen's goes");
        }

        /// <summary>A second cinematic soon after the first, while the HUD is still set again every 0.03 s for it: auto position stays on through the second.</summary>
        public static void TwoInARow(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            Player.One.GameUi().Minimap.Fill(spot);
            var first = Cinematic.Play(c => Scene(), Game.Instance);
            world.Advance(1.0f);
            first.Skip();
            world.Advance(0.2f);
            Expect.Equal(false, frames.AutoPlace, "off between them");
            frames.WindowWidth = 1200;
            var second = Cinematic.Play(c => Scene(), Game.Instance);
            Expect.Equal(InBox, frames.LetterboxPortrait, "the second's portrait, in a window of another shape");
            world.Advance(0.5f);
            Expect.Equal(true, frames.AutoPlace, "on, with the first's timer running");
            second.End();
            Expect.Equal(false, frames.AutoPlace, "off as the second is ended");
            world.Advance(1.5f);
            Expect.Equal(false, frames.AutoPlace, "off after both");
        }

        /// <summary>A cinematic that replaces another, and one played as another ends: auto position is off between them, and on in each.</summary>
        public static void Replaced(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            Player.One.GameUi().Minimap.Fill(spot);
            frames.AutoPlaceCalls.Clear();
            Cinematic.Play(c => Scene(), Game.Instance, Player.One);
            world.Advance(0.5f);
            var all = Cinematic.Play(c => Scene(), Game.Instance);
            Expect.Equal(true, frames.AutoPlace, "on in the one for everyone");
            Expect.Equal(true, frames.AutoPlaceCalls.Count > 0 && frames.AutoPlaceCalls[0], "on for the first");
            Expect.Equal(true, frames.AutoPlaceCalls.Contains(false), "off as the first went");
            Cinematic? next = null;
            all.Ended += skipped => next = Cinematic.Play(c => Scene(), Game.Instance);
            world.Advance(0.5f);
            all.Skip();
            Expect.Equal(true, frames.AutoPlace, "on in the one played as it ended");
            world.Advance(0.5f);
            Expect.Equal(true, frames.AutoPlace, "still on");
            next?.Skip();
            Expect.Equal(false, frames.AutoPlace, "off as the last goes");
        }

        /// <summary>A cinematic skipped in the instant it was played leaves auto position off, and the pieces put back with it off.</summary>
        public static void SkippedAtOnce(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            Player.One.GameUi().Minimap.Fill(spot);
            var minimap = frames.FrameOf(Player.One.GameUi().Minimap.Handle);
            frames.AutoPlaceCalls.Clear();
            minimap.Placed = "";
            Cinematic.Play(c => Scene(), Game.Instance).Skip();
            Expect.Equal(true, frames.AutoPlaceCalls.Contains(true), "on for the letterbox");
            Expect.Equal(false, frames.AutoPlace, "off after it");
            Expect.Equal("auto position off", minimap.Placed, "put back after it was turned off");
        }

        /// <summary>A letterbox once the frame a piece was moved to has ended: the piece went back by itself, so auto position is on again and stays on after the letterbox, and the unit's hidden name is moved off the screen again with it on.</summary>
        public static void FrameEnded(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            Player.One.GameUi().CommandButtons[0].Attach(FramePoint.Center, spot, FramePoint.Center);
            spot.End();
            Expect.Equal(true, frames.AutoPlace, "the piece went back: auto position on again");
            Player.One.GameUi().UnitName.Visible = false;
            var name = frames.FrameOf(Player.One.GameUi().UnitName.Handle);
            var cine = Cinematic.Play(c => Scene(), Game.Instance);
            Expect.Equal(InBox, frames.LetterboxPortrait, "the letterbox's portrait");
            world.Advance(1.0f);
            name.Placed = "";
            cine.Skip();
            Expect.Equal(true, frames.AutoPlace, "nothing is moved: on as it goes");
            Expect.Equal("auto position on", name.Placed, "the name moved with it on");
            world.Advance(1.5f);
            Expect.Equal(true, frames.AutoPlace, "still on");
        }

        /// <summary>A load in a letterbox that keeps auto position on, as it was at the save: it stays on until the letterbox goes.</summary>
        public static void LoadInLetterbox(FakeWorld world)
        {
            LoadIn(world, 1.0f, false, false);
        }

        /// <summary>A load in a letterbox with the portrait filled, placed again at the load: auto position stays on until the letterbox goes.</summary>
        public static void LoadInLetterboxWithPortrait(FakeWorld world)
        {
            LoadIn(world, 1.0f, false, true);
        }

        /// <summary>A load while the HUD fades back, which may turn auto position on as the game starts it (not seen): it is off again before the pieces are put back.</summary>
        public static void LoadInFadeBack(FakeWorld world)
        {
            LoadIn(world, 0.2f, true, false);
        }

        /// <summary>A load well after a letterbox, with the portrait filled, which may turn auto position on (not seen): it is off again before the portrait is placed.</summary>
        public static void LoadAfterLetterbox(FakeWorld world)
        {
            LoadIn(world, 2.0f, true, true);
        }

        /// <summary>A load once the frame a piece was moved to has ended: the piece went back by itself, so nothing is moved and the game's auto position stays as the load has it, on, as the unit's hidden name is moved off the screen again.</summary>
        public static void LoadWithFrameEnded(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            Player.One.GameUi().CommandButtons[0].Attach(FramePoint.Center, spot, FramePoint.Center);
            spot.End();
            Player.One.GameUi().UnitName.Visible = false;
            frames.AutoPlaceAtLoad = true;
            Load(world, frames);
            Expect.Equal(true, frames.AutoPlace, "nothing is moved: on after the load");
            Expect.Equal("auto position on", frames.FrameOf(Player.One.GameUi().UnitName.Handle).Placed, "the name moved with it on");
        }

        /// <summary>Cinematics after a load have auto position on, and off again, as before it.</summary>
        public static void CinematicAfterLoad(FakeWorld world)
        {
            var frames = Start(world, out var spot);
            Player.One.GameUi().Minimap.Fill(spot);
            frames.AutoPlaceAtLoad = true;
            Load(world, frames);
            world.Advance(0.5f);
            frames.WindowWidth = 1200;
            var cine = Cinematic.Play(c => Scene(), Game.Instance);
            Expect.Equal(InBox, frames.LetterboxPortrait, "the letterbox's portrait");
            world.Advance(1.0f);
            cine.Skip();
            Expect.Equal(false, frames.AutoPlace, "off as it goes");
        }

        /// <summary>Another game in the same state, as a test or simulation starts: nothing has moved in it, so a cinematic leaves auto position alone.</summary>
        public static void InstalledAgain(FakeWorld world)
        {
            var before = Start(world, out var spot);
            Player.One.GameUi().Minimap.Fill(spot);
            Expect.Equal(false, before.AutoPlace, "off in the first");
            var after = FrameCases.Installed();
            Cinematic.Play(c => Scene(), Game.Instance).Skip();
            world.Advance(1.5f);
            Expect.Equal(0, after.AutoPlaceCalls.Count, "not touched in the next");
        }

        // Player one at this machine, and player two at the second of two (TwinTests), with a frame to move a piece to.
        private static FakeFramesWorld Start(FakeWorld world, out Panel spot)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            frames.WindowWidth = 1600;
            frames.WindowHeight = 900;
            spot = Screen.Add(new Panel { Width = 0.1f, Height = 0.1f }, Game.Instance);
            return frames;
        }

        // Moves a piece before any letterbox, then plays two, the second in a window of another shape.
        private static void Through(FakeWorld world, Func<GameUi, Frame, GamePiece> move)
        {
            var frames = Start(world, out var spot);
            var piece = move(Player.One.GameUi(), spot);
            world.Advance(0.5f);
            Expect.Equal(false, frames.AutoPlace, "off once it has moved");
            var first = Cinematic.Play(c => Scene(), Game.Instance);
            Expect.Equal(InBox, frames.LetterboxPortrait, "the first letterbox's portrait");
            world.Advance(1.5f);
            Expect.Equal(true, frames.AutoPlace, "on in the letterbox, past the HUD's check every second");
            var fake = frames.FrameOf(piece.Handle);
            fake.Placed = "";
            first.Skip();
            Expect.Equal(false, frames.AutoPlace, "off as it goes");
            Expect.Equal("auto position off", fake.Placed, "the piece put back after it was turned off");
            world.Advance(1.5f);
            Expect.Equal(false, frames.AutoPlace, "still off after the fade");
            frames.WindowWidth = 1200;
            world.Advance(0.6f);
            Cinematic.Play(c => Scene(), Game.Instance);
            Expect.Equal(InBox, frames.LetterboxPortrait, "the second's, in a window of another shape");
        }

        // The rest of a letterbox in which a piece was first moved, and the next one.
        private static void FirstMoveThrough(FakeWorld world, FakeFramesWorld frames, Cinematic cine, GamePiece piece)
        {
            world.Advance(1.2f);
            Expect.Equal(0, frames.AutoPlaceCalls.Count, "not touched in the letterbox, past the HUD's check every second");
            var fake = frames.FrameOf(piece.Handle);
            fake.Placed = "";
            cine.Skip();
            Expect.Equal(false, frames.AutoPlace, "off as it goes");
            Expect.Equal("auto position off", fake.Placed, "the piece put back after it was turned off");
            world.Advance(1.5f);
            frames.WindowWidth = 1200;
            Cinematic.Play(c => Scene(), Game.Instance);
            Expect.Equal(InBox, frames.LetterboxPortrait, "the next letterbox's portrait");
        }

        // A load some seconds into a letterbox, or after it went; the portrait is filled, or the minimap.
        private static void LoadIn(FakeWorld world, float at, bool after, bool portrait)
        {
            var frames = Start(world, out var spot);
            GamePiece piece = Player.One.GameUi().Minimap;
            if (portrait)
            {
                piece = Player.One.GameUi().Portrait;
                Player.One.GameUi().Portrait.Fill(spot);
            }
            else
            {
                Player.One.GameUi().Minimap.Fill(spot);
            }

            var cine = Cinematic.Play(c => Scene(), Game.Instance);
            if (after)
            {
                world.Advance(1.0f);
                cine.Skip();
            }

            world.Advance(at);
            if (after)
            {
                frames.AutoPlaceAtLoad = true;
            }

            Load(world, frames);
            var fake = frames.FrameOf(piece.Handle);
            if (after)
            {
                Expect.Equal(false, frames.AutoPlace, "off after the load");
                Expect.Equal("auto position off", fake.Placed, "the piece put back after it was turned off");
                world.Advance(1.5f);
                Expect.Equal(false, frames.AutoPlace, "still off");
                return;
            }

            Expect.Equal(true, frames.AutoPlace, "on after the load, in the letterbox");
            world.Advance(1.2f);
            Expect.Equal(true, frames.AutoPlace, "still on, past the HUD's check every second");
            fake.Placed = "";
            cine.Skip();
            Expect.Equal(false, frames.AutoPlace, "off as the letterbox goes");
            Expect.Equal("auto position off", fake.Placed, "the piece put back after it was turned off");
        }

        private static void Load(FakeWorld world, FakeFramesWorld frames)
        {
            frames.Load();
            Inbound.GameLoaded();
        }

        private static System.Collections.Generic.IEnumerable<Wait> Scene()
        {
            yield return Wait.Seconds(5f);
        }
    }
}
