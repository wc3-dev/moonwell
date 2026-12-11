namespace Moonwell.Testing
{
    /// <summary>Cases that check the buttons of the game's menu (F10) as each player's own, from player.GameUi().Menu.</summary>
    public static class MenuCases
    {
        /// <summary>A button set for one player changes that player's menu only, and reads what was set everywhere: Enabled, Text and Visible.</summary>
        public static void ButtonsForOnePlayer(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var menu = Player.One.GameUi().Menu;
            Expect.Equal(true, menu.SaveGame.Enabled, "enabled unless set");
            Expect.Equal("", menu.SaveGame.Text, "the game's own label unless set");
            Expect.Equal(true, menu.SaveGame.Visible, "shown unless set");
            menu.SaveGame.Enabled = false;
            menu.Tips.Visible = false;
            menu.Options.Text = "Settings";
            Expect.Equal(false, frames.GameFrames["SaveGameButton"].Enabled, "Save Game greyed on this machine");
            Expect.Equal(false, frames.GameFrames["TipsButton"].Shown, "Tips hidden");
            Expect.Equal("Settings", frames.GameFrames[Label("OptionsButton")].Text, "Options relabelled");
            Expect.Equal(true, frames.GameFrames["LoadGameButton"].Enabled, "another button left alone");
            Expect.Equal(false, menu.SaveGame.Enabled, "reads what was set");
            Expect.Equal("Settings", menu.Options.Text, "and the text");
            Expect.Equal(false, menu.Tips.Visible, "and Visible");

            Player.Two.GameUi().Menu.EndGame.Enabled = false;
            Player.Two.GameUi().Menu.Return.Text = "Back";
            Expect.Equal(true, frames.GameFrames["EndGameButton"].Enabled, "another player's setting: nothing here");
            Expect.Equal("|CffffffffR|Return to Game", frames.GameFrames[Label("ReturnButton")].Text, "nor a label");
            Expect.Equal(false, Player.Two.GameUi().Menu.EndGame.Enabled, "read everywhere");
        }

        /// <summary>The same set seen from the other player's machine changes that machine's frames.</summary>
        public static void OnTheOtherMachine(FakeWorld world)
        {
            world.LocalSlot = 1;
            var frames = FrameCases.Installed();
            Player.One.GameUi().Menu.SaveGame.Enabled = false;
            Expect.Equal(true, frames.GameFrames["SaveGameButton"].Enabled, "player one's setting does nothing on player two's machine");
            Player.Two.GameUi().Menu.SaveGame.Enabled = false;
            Expect.Equal(false, frames.GameFrames["SaveGameButton"].Enabled, "player two's does");
        }

        /// <summary>A label set empty again gives the game's own label back, as read on this machine at the first set.</summary>
        public static void TextGivenBack(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            frames.GameFrames[Label("HelpButton")].Text = "Hilfe";
            var help = Player.One.GameUi().Menu.Help;
            help.Text = "Need help?";
            Expect.Equal("Need help?", frames.GameFrames[Label("HelpButton")].Text, "relabelled");
            help.Text = "";
            Expect.Equal("Hilfe", frames.GameFrames[Label("HelpButton")].Text, "this machine's own label back");
            Expect.Equal("", help.Text, "reads empty");
        }

        /// <summary>The game keeps what is set across the menu's closing and opening (seen 12-04), so each is written once, and nothing is written every second.</summary>
        public static void SetOnceAndKept(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var menu = Player.One.GameUi().Menu;
            menu.SaveGame.Enabled = false;
            menu.Pause.Visible = false;
            menu.LoadGame.Text = "Resume";
            var save = frames.GameFrames["SaveGameButton"];
            var pause = frames.GameFrames["PauseButton"];
            var load = frames.GameFrames[Label("LoadGameButton")];
            var calls = save.Calls + pause.Calls + load.Calls;
            world.Advance(3.0f);
            Expect.Equal(calls, save.Calls + pause.Calls + load.Calls, "nothing written again");
            Expect.Equal(false, save.Enabled, "still disabled");
            Expect.Equal(false, pause.Shown, "still hidden");
            Expect.Equal("Resume", load.Text, "still relabelled");
        }

        /// <summary>A button the map never set is never touched, even while another button is set: the game's own state stays.</summary>
        public static void UntouchedLeftAlone(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            Player.One.GameUi().Menu.SaveGame.Enabled = false;
            frames.GameFrames["PauseButton"].Enabled = false;
            frames.GameFrames["TipsButton"].Shown = false;
            world.Advance(2.0f);
            Expect.Equal(false, frames.GameFrames["PauseButton"].Enabled, "the game disabled Pause itself: kept");
            Expect.Equal(false, frames.GameFrames["TipsButton"].Shown, "and hid Tips: kept");
        }

        /// <summary>A button the game lacks takes what is set and does nothing.</summary>
        public static void ButtonTheGameLacks(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = new FakeFramesWorld();
            frames.MissingGameFrames.Add("PauseButton");
            frames.Follow(FakeWorld.Latest!);
            FramesSystem.Install(frames);
            var pause = Player.One.GameUi().Menu.Pause;
            pause.Enabled = false;
            pause.Visible = false;
            pause.Text = "Wait";
            world.Advance(2.0f);
            Expect.Equal(false, pause.Enabled, "reads what was set");
            Expect.Equal("Wait", pause.Text, "and the text");
            Expect.Equal(false, frames.GameFrames.ContainsKey("PauseButton"), "the game has no such frame");
        }

        /// <summary>A saved game's load gives the game's menu back, and the player's machine sets it as the map left it.</summary>
        public static void AfterLoad(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var menu = Player.One.GameUi().Menu;
            menu.SaveGame.Enabled = false;
            menu.Tips.Visible = false;
            menu.Options.Text = "Settings";
            Player.Two.GameUi().Menu.EndGame.Enabled = false;

            frames.Load();
            Inbound.GameLoaded();

            Expect.Equal(false, frames.GameFrames["SaveGameButton"].Enabled, "Save Game greyed again");
            Expect.Equal(false, frames.GameFrames["TipsButton"].Shown, "Tips hidden again");
            Expect.Equal("Settings", frames.GameFrames[Label("OptionsButton")].Text, "Options relabelled again");
            Expect.Equal(true, frames.GameFrames["EndGameButton"].Enabled, "another player's button: nothing set here");
            menu.Options.Text = "";
            Expect.Equal("|CffffffffO|Rptions", frames.GameFrames[Label("OptionsButton")].Text, "the game's label back after a load too");
        }

        /// <summary>The game's menu frames are not found at the load event (seen 12-11): nothing is set then, and once they are found, within 0.1 s here, every piece the map set is set again on the player's machine. The fake world cannot show the game's own values coming back over what was set, only that the sets are made after the frames exist.</summary>
        public static void AfterLoadWhenFramesAreLate(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var menu = Player.One.GameUi().Menu;
            menu.SaveGame.Enabled = false;
            menu.Tips.Visible = false;
            menu.Options.Text = "Settings";
            menu.ConfirmTitle.Text = "Sure?";

            frames.Load();
            foreach (var name in Names())
            {
                frames.MissingGameFrames.Add(name);
            }

            Inbound.GameLoaded();
            Expect.Equal(false, menu.SaveGame.Enabled, "reads what was set at the load");
            world.Advance(0.25f);
            Expect.Equal(false, frames.GameFrames.ContainsKey("SaveGameButton"), "the frames are still not there, and nothing was made of them");

            frames.MissingGameFrames.Clear();
            world.Advance(0.15f);
            Expect.Equal(false, frames.GameFrames["SaveGameButton"].Enabled, "Save Game greyed once the frames exist");
            Expect.Equal(false, frames.GameFrames["TipsButton"].Shown, "Tips hidden");
            Expect.Equal("Settings", frames.GameFrames[Label("OptionsButton")].Text, "Options relabelled");
            Expect.Equal("Sure?", frames.GameFrames["ConfirmQuitTitleText"].Text, "the confirm title");
            Expect.Equal(true, frames.GameFrames["LoadGameButton"].Enabled, "another button left alone");

            menu.Options.Text = "";
            Expect.Equal("|CffffffffO|Rptions", frames.GameFrames[Label("OptionsButton")].Text, "the game's own label back, read fresh after the load");

            frames.GameFrames["SaveGameButton"].Enabled = true;
            world.Advance(6.0f);
            Expect.Equal(true, frames.GameFrames["SaveGameButton"].Enabled, "set once, not every step: the retry ends after finding them");
        }

        private static System.Collections.Generic.IEnumerable<string> Names()
        {
            foreach (var name in new[] { "PauseButton", "SaveGameButton", "LoadGameButton", "OptionsButton", "HelpButton", "TipsButton", "EndGameButton", "ReturnButton", "RestartButton", "QuitButton", "ExitButton", "PreviousButton", "ConfirmQuitQuitButton", "ConfirmQuitCancelButton" })
            {
                yield return name;
                yield return Label(name);
            }

            yield return "ConfirmQuitTitleText";
            yield return "ConfirmQuitMessageText";
        }

        /// <summary>A name of the frame that draws a button's label.</summary>
        private static string Label(string button)
        {
            return button + "Text";
        }
    }
}
