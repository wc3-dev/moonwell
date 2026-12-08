using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases for a label's outline, a panel's click, the menu's End Game panel and quit confirmation, the game's frames found by name, and a button shown as selected.</summary>
    public static class FramesRowsCases
    {
        private const int Click = 1;

        /// <summary>A label with an Outline draws eight copies in the outline's colour under its text, which they follow in text, alignment, alpha and visibility; colour codes in the text stay out of the copies.</summary>
        public static void LabelOutline(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var label = Screen.Add(new Label { Text = "12", Outline = new Color(255, 0, 0), Alignment = FramePoint.Center }, Game.Instance);
            var fake = frames.FrameOf(label.Handle!);
            Expect.Equal(9, fake.Children.Count, "eight copies and the face");
            Expect.Equal("", fake.Text, "the label's own frame draws no text");
            Expect.Equal("12", fake.Children[8].Text, "the face draws the text");
            for (var i = 0; i < 8; i++)
            {
                Expect.Equal("|cffff000012|r", fake.Children[i].Text, "copy " + i + " in the outline's colour");
            }

            label.Text = "|cff00ff00A|rB";
            Expect.Equal("|cff00ff00A|rB", fake.Children[8].Text, "the face keeps the codes");
            Expect.Equal("|cffff0000AB|r", fake.Children[0].Text, "the copies lose them");
            label.Color = new Color(0, 0, 255);
            Expect.Equal("|cffff0000AB|r", fake.Children[3].Text, "the colour moves the face only");
            Expect.Equal(2, fake.Children[3].Points.Count, "two points each");
            Expect.Near(-Label.RimOffset, fake.Children[3].Points[0].X, "a copy a little to the left");
            Expect.Near(Label.RimOffset, fake.Children[2].Points[0].Y, "a copy a little up");
            label.Alpha = 90;
            Expect.Equal(90, fake.Children[5].Alpha, "the copies fade with it");
            label.Visible = false;
            Expect.Equal(false, frames.ReadsShown(fake.Children[5]), "and hide with it");
            label.Text = "";
            Expect.Equal("", fake.Children[0].Text, "no text, no copies' text");
        }

        /// <summary>A label with no Outline is one frame, as before, and takes a kept label's frame only of its own kind.</summary>
        public static void LabelWithoutOutline(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var plain = Screen.Add(new Label { Text = "x" }, Game.Instance);
            Expect.Equal(0, frames.FrameOf(plain.Handle!).Children.Count, "no copies");
            Expect.Equal("x", frames.FrameOf(plain.Handle!).Text, "the text on its own frame");
            var outlined = Screen.Add(new Label { Text = "y", Outline = Color.Black }, Game.Instance);
            outlined.End();
            plain.End();
            var next = Screen.Add(new Label { Text = "z" }, Game.Instance);
            Expect.Equal(0, frames.FrameOf(next.Handle!).Children.Count, "not the outlined one's frame");
            var again = Screen.Add(new Label { Text = "w", Outline = Color.Black }, Game.Instance);
            Expect.Equal(9, frames.FrameOf(again.Handle!).Children.Count, "an outlined label takes the outlined frame back");
            Expect.Equal("w", frames.FrameOf(again.Handle!).Children[8].Text, "and writes it");
        }

        /// <summary>A panel listened to for Clicked runs it with the clicking player, on its catcher, which an empty panel gets.</summary>
        public static void PanelClicked(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var clicks = new List<int>();
            var panel = Screen.Add(new Panel { Template = "" }, Game.Instance);
            panel.Clicked += who => clicks.Add(who.Slot);
            Expect.True(panel.MouseHandle != null, "listened to, it takes the mouse");
            frames.Fire(frames.FrameOf(panel.MouseHandle!), Click, 1);
            Expect.Equal(1, clicks.Count, "one click");
            Expect.Equal(1, clicks[0], "by player two");
            var framed = Screen.Add(new Panel(), Game.Instance);
            framed.Clicked += who => clicks.Add(10 + who.Slot);
            frames.Fire(frames.FrameOf(framed.MouseHandle!), Click, 0);
            Expect.Equal(10, clicks[1], "a panel with a look too");
        }

        /// <summary>The End Game panel's buttons and the quit confirmation's buttons and texts are each player's own, as the menu's.</summary>
        public static void MenuEndGamePanel(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var menu = Player.One.GameUi().Menu;
            menu.Quit.Enabled = false;
            menu.Restart.Visible = false;
            menu.ConfirmCancel.Text = "Stay";
            Expect.Equal(false, frames.GameFrames["QuitButton"].Enabled, "Quit greyed");
            Expect.Equal(false, frames.GameFrames["RestartButton"].Shown, "Restart hidden");
            Expect.Equal("Stay", frames.GameFrames["ConfirmQuitCancelButtonText"].Text, "Cancel relabelled");
            Expect.Equal(true, frames.GameFrames["ExitButton"].Enabled, "Exit left alone");
            frames.GameFrames["ConfirmQuitMessageText"].Text = "Really?";
            menu.ConfirmMessage.Text = "Leave the mission?";
            Expect.Equal("Leave the mission?", frames.GameFrames["ConfirmQuitMessageText"].Text, "the message set");
            menu.ConfirmMessage.Text = "";
            Expect.Equal("Really?", frames.GameFrames["ConfirmQuitMessageText"].Text, "the game's own message back");
            Player.Two.GameUi().Menu.Exit.Enabled = false;
            Expect.Equal(true, frames.GameFrames["ExitButton"].Enabled, "another player's setting does nothing here");
            frames.Load();
            Inbound.GameLoaded();
            Expect.Equal(false, frames.GameFrames["QuitButton"].Enabled, "Quit greyed again after a load");
        }

        /// <summary>A game frame found by name and context is one piece for the same ask, null when the game has none, hides with Visible, and gives its parent.</summary>
        public static void FindGameFrames(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var ui = Player.One.GameUi();
            FoundPiece dialog = ui.Find("ScriptDialog", 7)!;
            Expect.True(ui.Find("ScriptDialog", 7) != null, "found");
            Expect.Same(dialog, ui.Find("ScriptDialog", 7), "the same piece again");
            Expect.True(ui.Find("ScriptDialog", 8) != dialog, "another context, another piece");
            dialog.Visible = false;
            Expect.Equal(false, frames.GameFrames["ScriptDialog 7"].Shown, "hidden");
            FoundPiece parent = dialog.Parent!;
            Expect.True(dialog.Parent != null, "has a parent");
            Expect.Same(parent, dialog.Parent, "the same parent again");
            Expect.Same(frames.GameFrames["ScriptDialog 7"].Parent, frames.FrameOf(parent.Handle), "the game's parent");
            frames.MissingGameFrames.Add("Nothing");
            Expect.True(ui.Find("Nothing") == null, "none where the game has none");
            frames.Load();
            Inbound.GameLoaded();
            Expect.Equal(false, frames.GameFrames["ScriptDialog 7"].Shown, "hidden again after a load");
        }

        /// <summary>An action button Selected draws a frame of four edges in the theme's texture, which Selected = false hides; a button never selected makes none.</summary>
        public static void ActionButtonSelected(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var button = Screen.Add(new ActionButton(), Game.Instance);
            var before = frames.FrameOf(button.Handle!).Children.Count;
            Expect.Equal(false, button.Selected, "not unless set");
            button.Selected = true;
            var fake = frames.FrameOf(button.Handle!);
            Expect.Equal(before + 4, fake.Children.Count, "four edges made");
            for (var i = before; i < fake.Children.Count; i++)
            {
                Expect.Equal(Kit.Theme.Selected, fake.Children[i].Texture, "the theme's texture");
                Expect.Equal(true, fake.Children[i].Shown, "shown");
            }

            button.Selected = false;
            for (var i = before; i < fake.Children.Count; i++)
            {
                Expect.Equal(false, fake.Children[i].Shown, "hidden again");
            }

            button.Selected = true;
            Expect.Equal(before + 4, fake.Children.Count, "no more made");
            Expect.Equal(true, fake.Children[before].Shown, "shown again");
        }
    }
}
