using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases that check a frame turned off for one player (SetEnabledFor): what each machine's game frame does, and the guard that drops an event from a player it is off for.</summary>
    public static class EnabledForCases
    {
        private const int Click = 1, Wheel = 6, SliderChanged = 13;

        private const string Footman = @"ReplaceableTextures\CommandButtons\BTNFootman.blp";

        /// <summary>A frame turned off for one player reads off for that player and on for the others, the same on every machine; on the others' machines it takes the mouse still.</summary>
        public static void ReadsPerPlayer(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var button = Screen.Add(new Button { Text = "Orc" }, Game.Instance);
            var fake = frames.FrameOf(button.Handle!);
            Expect.True(button.IsEnabledFor(Player.One) && button.IsEnabledFor(Player.Two), "on for both before");
            button.SetEnabledFor(Player.Two, false);
            Expect.True(button.IsEnabledFor(Player.One), "still on for player one");
            Expect.True(!button.IsEnabledFor(Player.Two), "off for player two");
            Expect.True(button.Enabled, "Enabled reads the shared value");
            Expect.True(fake.Enabled, "player two's turn-off changes nothing on player one's machine");
            button.SetEnabledFor(Player.Two, true);
            Expect.True(button.IsEnabledFor(Player.Two), "on again for player two");
        }

        /// <summary>On the player's own machine the game frame stops taking the mouse; set back on, it takes it again.</summary>
        public static void TurnsOffOnTheirMachine(FakeWorld world)
        {
            world.LocalSlot = 1;
            var frames = FrameCases.Installed();
            var button = Screen.Add(new Button { Text = "Orc" }, Game.Instance);
            var fake = frames.FrameOf(button.Handle!);
            button.SetEnabledFor(Player.One, false);
            Expect.Equal(true, fake.Enabled, "another player's turn-off leaves this machine's frame on");
            button.SetEnabledFor(Player.Two, false);
            Expect.Equal(false, fake.Enabled, "off on player two's machine");
            Expect.True(button.Enabled, "Enabled still reads true");
            button.SetEnabledFor(Player.Two, true);
            Expect.Equal(true, fake.Enabled, "on again");
        }

        /// <summary>Enabled and the per-player state are independent: Enabled false turns it off for all, and Enabled true does not clear a player's off.</summary>
        public static void IndependentOfEnabled(FakeWorld world)
        {
            world.LocalSlot = 1;
            var frames = FrameCases.Installed();
            var button = Screen.Add(new Button { Text = "Orc" }, Game.Instance);
            var fake = frames.FrameOf(button.Handle!);
            button.SetEnabledFor(Player.Two, false);
            button.Enabled = false;
            Expect.True(!button.IsEnabledFor(Player.One) && !button.IsEnabledFor(Player.Two), "Enabled false turns it off for all");
            button.Enabled = true;
            Expect.True(button.IsEnabledFor(Player.One), "on for player one again");
            Expect.True(!button.IsEnabledFor(Player.Two), "still off for player two");
            Expect.Equal(false, fake.Enabled, "and off on player two's machine");
            button.Enabled = false;
            button.SetEnabledFor(Player.Two, true);
            Expect.Equal(false, fake.Enabled, "on for player two but Enabled false: off");
            button.Enabled = true;
            Expect.Equal(true, fake.Enabled, "both on: on");
        }

        /// <summary>A click that arrives from a player the frame is off for (one sent before the turn-off reached every machine) runs nothing, and gives no keyboard back; one from another player runs; Enabled false drops them all.</summary>
        public static void GuardDropsClick(FakeWorld world)
        {
            world.LocalSlot = 1;
            var frames = FrameCases.Installed();
            var button = Screen.Add(new Button { Text = "Orc" }, Game.Instance);
            var fake = frames.FrameOf(button.Handle!);
            var clicked = new List<Player>();
            button.Clicked += who => clicked.Add(who);
            button.SetEnabledFor(Player.Two, false);
            frames.Fire(fake, Click, 1);
            Expect.Equal(0, clicked.Count, "the click from player two, who is off, is dropped");
            Expect.Equal(0, fake.KeyboardReleases, "and gives nothing back");
            frames.Fire(fake, Click, 0);
            Expect.Equal(1, clicked.Count, "the click from player one runs");
            Expect.Same(Player.One, clicked[0], "as player one");
            button.SetEnabledFor(Player.Two, true);
            frames.Fire(fake, Click, 1);
            Expect.Equal(2, clicked.Count, "set back on, player two's click runs");
            button.Enabled = false;
            frames.Fire(fake, Click, 0);
            frames.Fire(fake, Click, 1);
            Expect.Equal(2, clicked.Count, "Enabled false drops a click from anyone");
        }

        /// <summary>The same guard on every machine: a click from the player the frame is off for is dropped on player one's machine too.</summary>
        public static void GuardDropsOnEveryMachine(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var button = Screen.Add(new Button { Text = "Orc" }, Game.Instance);
            var clicked = 0;
            button.Clicked += who => clicked++;
            button.SetEnabledFor(Player.Two, false);
            frames.Fire(frames.FrameOf(button.Handle!), Click, 1);
            Expect.Equal(0, clicked, "dropped on a machine whose own frame stays on");
        }

        /// <summary>The wheel of a label from a player it is off for is dropped as a click is.</summary>
        public static void GuardDropsOtherEvents(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var label = Screen.Add(new Label { Text = "x" }, Game.Instance);
            var turns = 0;
            label.Wheel += (who, n) => turns++;
            label.SetEnabledFor(Player.Two, false);
            frames.Fire(frames.FrameOf(label.Handle!), Wheel, 1, 120.0f);
            Expect.Equal(0, turns, "the wheel from player two is dropped");
            frames.Fire(frames.FrameOf(label.Handle!), Wheel, 0, 120.0f);
            Expect.Equal(1, turns, "and player one's runs");
        }

        /// <summary>A slider's event for a value the map set, dropped by the guard, is no longer waited for, so it does not swallow a later drag to that value.</summary>
        public static void GuardRetiresSliderEcho(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var slider = Screen.Add(new Slider { Max = 10.0f }, Game.Instance, shownTo: Player.One);
            var fake = frames.FrameOf(slider.Handle!);
            var seen = new List<float>();
            slider.ValueChanged += (who, value) => seen.Add(value);
            slider.Value = 5.0f;
            slider.Value = 6.0f;
            slider.SetEnabledFor(Player.One, false);
            frames.Fire(fake, SliderChanged, 0, 5.0f);
            Expect.Equal(0, seen.Count, "the echo of the set, dropped");
            slider.SetEnabledFor(Player.One, true);
            frames.Fire(fake, SliderChanged, 0, 5.0f);
            Expect.Equal("5", string.Join(", ", seen), "a drag to the same value runs");
        }

        /// <summary>An icon button draws its grey look only on the machine of the player it is off for.</summary>
        public static void IconButtonGreyOnTheirMachineOnly(FakeWorld world)
        {
            world.LocalSlot = 1;
            var frames = FrameCases.Installed();
            var button = Screen.Add(new IconButton { Icon = Footman, Width = 0.04f, Height = 0.04f }, Game.Instance);
            var fake = frames.FrameOf(button.Handle!);
            var icon = frames.Frames.Find(f => f.Parent == fake && f.Filled == fake)!;
            button.SetEnabledFor(Player.One, false);
            Expect.Equal(Footman, icon.Texture, "player one's turn-off leaves player two's icon bright");
            Expect.Equal(255, icon.Alpha, "not faded");
            button.SetEnabledFor(Player.Two, false);
            Expect.Equal(@"ReplaceableTextures\CommandButtonsDisabled\DISBTNFootman.blp", icon.Texture, "player two's own is the game's grey copy");
            button.Icon = "x.blp";
            Expect.Equal(Moonwell.IconButton.DisabledAlpha, icon.Alpha, "an icon with no grey copy is faded");
            button.SetEnabledFor(Player.Two, true);
            Expect.Equal(255, icon.Alpha, "bright again");
            Expect.Equal("x.blp", icon.Texture, "with its icon");
        }

        /// <summary>A frame turned off for a player before it is added to the screen is made off on that machine, and so are the frames added to it; one turned off for another player is made on.</summary>
        public static void MadeAfterIsOff(FakeWorld world)
        {
            world.LocalSlot = 1;
            var frames = FrameCases.Installed();
            var panel = new Panel { Template = "" };
            var button = panel.Add(new Button { Text = "Orc" });
            var other = new Button { Text = "Elf" };
            button.SetEnabledFor(Player.Two, false);
            other.SetEnabledFor(Player.One, false);
            Screen.Add(panel, Game.Instance);
            Expect.Equal(false, frames.FrameOf(button.Handle!).Enabled, "made off on player two's machine");
            Screen.Add(other, Game.Instance);
            Expect.Equal(true, frames.FrameOf(other.Handle!).Enabled, "off for another player: made on");
            var again = panel.Add(new Button { Text = "Undead" });
            again.SetEnabledFor(Player.Two, false);
            Expect.Equal(false, frames.FrameOf(again.Handle!).Enabled, "a child added to a made frame, then turned off");
        }

        /// <summary>A frame that ends hands its game frame on without its off state: a new frame is on, and one that is turned off before it is added takes it off again.</summary>
        public static void PoolDoesNotCarryOff(FakeWorld world)
        {
            world.LocalSlot = 1;
            var frames = FrameCases.Installed();
            var old = Screen.Add(new Button { Text = "Orc" }, Game.Instance);
            old.SetEnabledFor(Player.Two, false);
            var handle = old.Handle;
            old.End();
            var next = Screen.Add(new Button { Text = "Elf" }, Game.Instance);
            Expect.Same(handle, next.Handle, "the ended button's game frame given out again");
            Expect.Equal(true, frames.FrameOf(next.Handle!).Enabled, "taken on again");
            Expect.True(next.IsEnabledFor(Player.Two), "and on for player two");
            next.SetEnabledFor(Player.Two, false);
            next.End();
            var third = new Button { Text = "Human" };
            third.SetEnabledFor(Player.Two, false);
            Screen.Add(third, Game.Instance);
            Expect.Same(handle, third.Handle, "given out once more");
            Expect.Equal(false, frames.FrameOf(third.Handle!).Enabled, "off for player two as it was set");
            var icon = Screen.Add(new IconButton { Icon = Footman }, Game.Instance);
            icon.SetEnabledFor(Player.Two, false);
            icon.End();
            var fresh = Screen.Add(new IconButton { Icon = Footman }, Game.Instance);
            var painted = frames.Frames.Find(f => f.Parent == frames.FrameOf(fresh.Handle!) && f.Type == "BACKDROP")!;
            Expect.Equal(Footman, painted.Texture, "a given-out icon button is bright");
            Expect.Equal(255, painted.Alpha, "not faded");
        }

        /// <summary>A panel or an image listened to that is off for a player has its catcher off on their machine, and on with the others'.</summary>
        public static void CatchersFollow(FakeWorld world)
        {
            world.LocalSlot = 1;
            var frames = FrameCases.Installed();
            var image = Screen.Add(new Image { Texture = "x.blp" }, Game.Instance);
            image.Wheel += (who, n) => { };
            var catcher = frames.Frames.Find(f => f.Filled == frames.FrameOf(image.Handle!))!;
            Expect.Equal(true, catcher.Enabled, "on");
            image.SetEnabledFor(Player.Two, false);
            Expect.Equal(false, catcher.Enabled, "off on player two's machine");
            image.SetEnabledFor(Player.Two, true);
            Expect.Equal(true, catcher.Enabled, "on again");
            var panel = Screen.Add(new Panel { Template = "" }, Game.Instance);
            panel.Wheel += (who, n) => { };
            var panelCatcher = frames.Frames.Find(f => f.Filled == frames.FrameOf(panel.Handle!))!;
            Expect.Equal(true, panelCatcher.Enabled, "the panel's on");
            panel.SetEnabledFor(Player.Two, false);
            Expect.Equal(false, panelCatcher.Enabled, "off");
        }

        /// <summary>A turn-off does nothing once the frame has ended.</summary>
        public static void EndedDoesNothing(FakeWorld world)
        {
            FrameCases.Installed();
            var button = Screen.Add(new Button { Text = "Orc" }, Game.Instance);
            button.End();
            button.SetEnabledFor(Player.One, false);
            Expect.True(button.IsEnabledFor(Player.One), "no state kept");
        }
    }
}
