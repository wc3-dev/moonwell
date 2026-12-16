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
    }
}
