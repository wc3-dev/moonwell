namespace Moonwell.Testing
{
    /// <summary>The screen of the simulation's frames cases: player one's panel with a button and a counter label, made in OnGameStart, and a label and a slider for everyone.</summary>
    public sealed class ScreenStart : GameComponent
    {
        /// <summary>Player one's panel.</summary>
        public Panel? Window;

        /// <summary>The button in it.</summary>
        public Button? Open;

        /// <summary>Its label, which counts the clicks.</summary>
        public Label? Count;

        /// <summary>A label shown to everyone.</summary>
        public Label? Banner;

        /// <summary>A slider shown to everyone, set to 3.</summary>
        public Slider? Volume;

        /// <summary>How many clicks the button took.</summary>
        public int Clicks;

        /// <summary>The player of the last click.</summary>
        public Player? Last;

        /// <summary>Makes the screen, as a map's component does at the start.</summary>
        public override void OnGameStart()
        {
            Window = Screen.Add(new Panel(), this, Player.One);
            Open = Window.Add(new Button { Text = "Open" }, 10.0f, 10.0f, 100.0f, 30.0f);
            Count = Window.Add(new Label { Text = "0" }, 10.0f, 50.0f, 100.0f, 20.0f);
            Banner = Screen.Add(new Label { Text = "Welcome" }, this);
            Volume = Screen.Add(new Slider { Value = 3.0f }, this);
            Open.Clicked += player =>
            {
                Clicks++;
                Last = player;
                Count.Text = Clicks.ToString();
            };
        }
    }

    /// <summary>The simulation's frames cases map: two people, and the screen component.</summary>
    public sealed class ScreenMap : Map
    {
        /// <summary>Lists the two slots and the component.</summary>
        public ScreenMap()
        {
            Slots.Add(new Slot(0, new Team("Blue"), Controller.User), new Slot(1, new Team("Red"), Controller.User));
            Components.Add(new ScreenStart());
        }
    }

    /// <summary>Cases that check the frames world a Simulation installs: frames made at the start, what they read, and clicks.</summary>
    public static class SimulationFramesCases
    {
        /// <summary>A frame a component makes in OnGameStart works in a simulation: its text, value and shown state are readable, and a click by a player runs its reaction with that player.</summary>
        public static void StartScreen(FakeWorld world)
        {
            var sim = Simulation.Start(new ScreenMap());
            var screen = Game.Instance.GetAll<ScreenStart>()[0];
            Expect.Equal("Welcome", sim.Of(screen.Banner!).Text, "a label's text");
            Expect.Equal("Open", sim.Of(screen.Open!).Text, "a button's text");
            Expect.Near(3.0f, sim.Of(screen.Volume!).Value, "a slider's value");
            Expect.True(sim.ShownTo(screen.Banner!, Player.One) && sim.ShownTo(screen.Banner!, Player.Two), "a frame for everyone is shown to both");
            Expect.True(sim.ShownTo(screen.Open!, Player.One), "player one's button is shown to player one");
            Expect.True(!sim.ShownTo(screen.Open!, Player.Two), "and not to player two");
            Expect.True(sim.Of(screen.Open!).Shown, "shown on the local machine, player one's");

            sim.Click(screen.Open!, Player.One);
            Expect.Equal(1, screen.Clicks, "the click ran the reaction");
            Expect.Same(Player.One, screen.Last, "as player one");
            Expect.Equal("1", sim.Of(screen.Count!).Text, "its label changed");
            sim.Run(1.0f);
            sim.Click(screen.Open!, Player.One);
            Expect.Equal("2", sim.Of(screen.Count!).Text, "and again");
        }

        /// <summary>A click by a player who cannot click is refused, as is one on a frame that was not added, hidden, or turned off.</summary>
        public static void ClickRefused(FakeWorld world)
        {
            var sim = Simulation.Start(new ScreenMap());
            var screen = Game.Instance.GetAll<ScreenStart>()[0];
            Expect.Throws<ExpectationFailed>(() => sim.Click(screen.Open!, Player.Two), "another player's button");
            screen.Window!.Visible = false;
            Expect.True(!sim.ShownTo(screen.Open!, Player.One), "a button in a hidden panel is not shown");
            Expect.Throws<ExpectationFailed>(() => sim.Click(screen.Open!, Player.One), "a button in a hidden panel");
            screen.Window.Visible = true;
            screen.Open!.Enabled = false;
            Expect.Throws<ExpectationFailed>(() => sim.Click(screen.Open, Player.One), "a button that takes no mouse");
            Expect.Equal(0, screen.Clicks, "nothing ran");
            Expect.Throws<ExpectationFailed>(() => sim.Of(new Button()), "a frame not added");
        }

        /// <summary>A frame turned off for one player refuses that player's click, takes the others', and drops a raw click in flight from the player, as the guard does on every machine.</summary>
        public static void ClickOffForOnePlayer(FakeWorld world)
        {
            var sim = Simulation.Start();
            var button = Screen.Add(new Button { Text = "Orc" }, Game.Instance);
            var clicked = 0;
            button.Clicked += player => clicked++;
            button.SetEnabledFor(Player.Two, false);
            Expect.Throws<ExpectationFailed>(() => sim.Click(button, Player.Two), "the player it is off for");
            Expect.Equal(0, clicked, "nothing ran");
            sim.Frames.Fire(sim.Of(button), 1, Player.Two.Slot);
            Expect.Equal(0, clicked, "a click in flight from player two is dropped");
            sim.Click(button, Player.One);
            Expect.Equal(1, clicked, "player one's click runs");
            button.SetEnabledFor(Player.Two, true);
            sim.Click(button, Player.Two);
            Expect.Equal(2, clicked, "set back on, player two's runs");
        }

        /// <summary>A click on a panel that has Clicked runs it: the listener is on the panel's catcher, which Click goes by.</summary>
        public static void ClickPanelWithClicked(FakeWorld world)
        {
            var sim = Simulation.Start();
            var panel = Screen.Add(new Panel { Width = 0.1f, Height = 0.1f }, Game.Instance);
            var plain = Screen.Add(new Panel { Width = 0.1f, Height = 0.1f }, Game.Instance);
            Player? clicked = null;
            panel.Clicked += player => clicked = player;
            sim.Click(panel, Player.One);
            Expect.Same(Player.One, clicked, "the panel's Clicked ran with the player");
            Expect.Throws<ExpectationFailed>(() => sim.Click(plain, Player.One), "a panel nothing listens to");
        }

        /// <summary>An empty simulation has the frames world too: a frame made in the case, before any start, is readable and clickable.</summary>
        public static void BeforeStart(FakeWorld world)
        {
            var sim = Simulation.Start();
            var button = Screen.Add(new Button { Text = "Go" }, Game.Instance);
            var clicked = 0;
            button.Clicked += player => clicked++;
            Expect.Equal("Go", sim.Of(button).Text, "the text");
            sim.Click(button, Player.One);
            Expect.Equal(1, clicked, "the click");
        }

        /// <summary>A progress bar is drawn from parts, so the fake frame reads what the map set: its value within the range, and the range itself.</summary>
        public static void ProgressBarValue(FakeWorld world)
        {
            var sim = Simulation.Start();
            var bar = Screen.Add(new ProgressBar { Width = 0.1f, Height = 0.01f }, Game.Instance);
            Expect.Near(0.0f, sim.Of(bar).Value, "empty until set");
            Expect.Near(1.0f, sim.Of(bar).Max, "from 0 to 1 at first");
            bar.Value = 0.25f;
            Expect.Near(0.25f, sim.Of(bar).Value, "what the map set");
            bar.Max = 100.0f;
            bar.Value = 120.0f;
            Expect.Near(100.0f, sim.Of(bar).Value, "within the range, as the bar reads it");
            Expect.Near(100.0f, sim.Of(bar).Max, "the range's end");
            bar.Min = 10.0f;
            bar.Value = 0.0f;
            Expect.Near(10.0f, sim.Of(bar).Value, "and not under its start");
            Expect.Near(10.0f, sim.Of(bar).Min, "the range's start");
        }

        /// <summary>RectOf gives a frame's rectangle from its anchor and offset on the screen's root, which spans the window: a centred frame is at the same place on every aspect, one anchored to the right follows the window's edge.</summary>
        public static void RectOfAnchors(FakeWorld world)
        {
            var sim = Simulation.Start();
            var centred = Screen.Add(new Panel { Width = 0.2f, Height = 0.1f }, Game.Instance);
            var right = Screen.Add(new Panel { Width = 0.2f, Height = 0.1f, Anchor = FramePoint.BottomRight, Offset = new Vector2(-0.01f, 0.02f) }, Game.Instance);
            var square = sim.RectOf(centred);
            Expect.Near(0.3f, square.Left, "centred: left");
            Expect.Near(0.5f, square.Right, "centred: right");
            Expect.Near(0.25f, square.Bottom, "centred: bottom");
            Expect.Near(0.35f, square.Top, "centred: top");
            Expect.Near(0.2f, square.Width, "its width");
            Expect.Near(0.1f, square.Height, "its height");
            var wide = sim.RectOf(centred, 16.0f / 9.0f);
            Expect.Near(0.3f, wide.Left, "centred on a wide screen: left");
            Expect.Near(0.5f, wide.Right, "centred on a wide screen: right");
            var near = sim.RectOf(right);
            Expect.Near(0.59f, near.Left, "anchored right, 4:3: left");
            Expect.Near(0.79f, near.Right, "anchored right, 4:3: right");
            Expect.Near(0.02f, near.Bottom, "bottom");
            Expect.Near(0.12f, near.Top, "top");
            var far = sim.RectOf(right, 16.0f / 9.0f);
            Expect.Near(0.4f + 0.3f * 16.0f / 9.0f - 0.01f, far.Right, "anchored right, 16:9: at the window's edge");
            Expect.True(!sim.RectOf(centred).Overlaps(near), "the two do not overlap");
            Expect.True(sim.RectOf(centred).Overlaps(new ScreenRect(0.4f, 0.3f, 0.6f, 0.4f)), "a rectangle across its corner overlaps it");
        }

        /// <summary>RectOf follows a child's place in its parent, what a frame fills, a tie to another frame, its own Scale, and Screen.AddOver, which spans the 4:3 middle.</summary>
        public static void RectOfParentsFillsAndTies(FakeWorld world)
        {
            var sim = Simulation.Start();
            var parent = Screen.Add(new Panel { Width = 0.2f, Height = 0.1f }, Game.Instance);
            var child = parent.Add(new Panel { Template = "" }, 0.01f, 0.02f, 0.05f, 0.03f);
            var inside = sim.RectOf(child);
            Expect.Near(0.31f, inside.Left, "the child's left");
            Expect.Near(0.36f, inside.Right, "the child's right");
            Expect.Near(0.30f, inside.Bottom, "the child's bottom");
            Expect.Near(0.33f, inside.Top, "the child's top");
            Expect.True(sim.RectOf(parent).Contains(inside), "the parent holds it");

            var cover = Screen.Add(new Panel { Template = "" }, Game.Instance);
            cover.Fill(parent);
            Expect.Near(0.3f, sim.RectOf(cover).Left, "a frame that fills another lies where it does");
            Expect.Near(0.35f, sim.RectOf(cover).Top, "and as high");

            var tied = Screen.Add(new Panel { Width = 0.05f, Height = 0.05f }, Game.Instance);
            tied.Attach(FramePoint.BottomLeft, parent, FramePoint.TopRight, 0.01f, 0.0f);
            Expect.Near(0.51f, sim.RectOf(tied).Left, "a tie: left");
            Expect.Near(0.35f, sim.RectOf(tied).Bottom, "a tie: bottom");
            Expect.Near(0.40f, sim.RectOf(tied).Top, "a tie: top");

            var scaled = Screen.Add(new Panel { Width = 0.2f, Height = 0.1f, Scale = 0.5f }, Game.Instance);
            Expect.Near(0.35f, sim.RectOf(scaled).Left, "scaled by half about its anchor: left");
            Expect.Near(0.45f, sim.RectOf(scaled).Right, "scaled by half about its anchor: right");

            var over = Screen.AddOver(new Panel { Width = 0.2f, Height = 0.1f, Anchor = FramePoint.BottomRight }, Game.Instance);
            Expect.Near(0.8f, sim.RectOf(over, 16.0f / 9.0f).Right, "over the HUD it is in the 4:3 middle on any window");
        }

        /// <summary>RectOf throws, and does not guess, for a frame with no size of its own here, one in a scaled parent, one not added and one that has ended.</summary>
        public static void RectOfRefused(FakeWorld world)
        {
            var sim = Simulation.Start();
            var label = Screen.Add(new Label { Text = "Hello", Width = 0.1f }, Game.Instance);
            Expect.Throws<ExpectationFailed>(() => sim.RectOf(label), "a label has no height of its own");
            var tall = Screen.Add(new Label { Text = "Hello", Width = 0.1f, Height = 0.02f }, Game.Instance);
            Expect.Near(0.02f, sim.RectOf(tall).Height, "a label given both sides has its box");
            var parent = Screen.Add(new Panel { Width = 0.2f, Height = 0.1f, Scale = 0.5f }, Game.Instance);
            var child = parent.Add(new Panel { Template = "" }, 0.01f, 0.02f, 0.05f, 0.03f);
            Expect.Throws<ExpectationFailed>(() => sim.RectOf(child), "a child of a scaled parent");
            Expect.Throws<ExpectationFailed>(() => sim.RectOf(new Panel()), "a frame not added");
            var gone = Screen.Add(new Panel { Width = 0.2f, Height = 0.1f }, Game.Instance);
            gone.End();
            Expect.Throws<ExpectationFailed>(() => sim.RectOf(gone), "a frame that has ended");
            Expect.Throws<ExpectationFailed>(() => sim.RectOf(tall, 0.0f), "an aspect of 0");
        }

        /// <summary>The top bar and the console are the rectangles the game's own art covers, and a panel clear of them does not overlap.</summary>
        public static void RectOfHud(FakeWorld world)
        {
            var sim = Simulation.Start();
            var top = ScreenRect.TopBar(16.0f / 9.0f);
            Expect.Near(0.6f, top.Top, "the top bar is at the top");
            Expect.Near(0.022f, top.Height, "0.022 high");
            Expect.Near(0.4f - 0.3f * 16.0f / 9.0f, top.Left, "across the whole width");
            var console = ScreenRect.Console();
            Expect.Near(0.16f, console.Top, "the console's art reaches 0.16");
            Expect.Near(0.8f, console.Width, "across the 4:3 middle");
            var window = Screen.Add(new Panel { Width = 0.4f, Height = 0.38f, Anchor = FramePoint.Top, Offset = new Vector2(0.0f, -0.05f) }, Game.Instance);
            Expect.True(!sim.RectOf(window).Overlaps(console), "a window hung from the top clears the console");
            Expect.True(!sim.RectOf(window).Overlaps(top), "and the top bar");
            var low = Screen.Add(new Panel { Width = 0.4f, Height = 0.39f }, Game.Instance);
            Expect.True(sim.RectOf(low).Overlaps(console), "a centred window of that height reaches the console");
        }
    }
}
