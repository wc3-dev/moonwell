namespace Moonwell
{
    /// <summary>The game: the actor of the components that react to the map as a whole, and the scope of what lasts the whole game.</summary>
    public sealed class Game : Actor
    {
        /// <summary>Makes the game of a runtime; Runtime.Reset does.</summary>
        internal Game()
        {
        }

#if MOONWELL_LUA
        /// <summary>The game of this runtime; set by Runtime.Reset.</summary>
        [LocalSafe]
        public static Game Instance { get; internal set; } = null!;

        /// <summary>The game of this runtime; null before Runtime.Reset made one.</summary>
        internal static Game? Current => Instance;
#else
        private static Game? instance;

        /// <summary>The game of this runtime; set by Runtime.Reset. While the build constructs the map's classes there is none, and reading it fails the build with the line that read it.</summary>
        [LocalSafe]
        public static Game Instance
        {
            get => instance ?? throw new NoGameException("Game.Instance");
            internal set => instance = value;
        }

        /// <summary>The game of this runtime; null while there is none, as while the build constructs the map's classes.</summary>
        internal static Game? Current => instance;
#endif

        private static Dice? random;

        /// <summary>Random numbers from the game's own generator, the same on every machine: Game.Random.Int(1, 6). Not inside Local.For, where only one machine would draw.</summary>
        [LocalSafe]
        public static Dice Random => random ??= Dice.OfGame();

        /// <summary>Shows a line to every player, for the seconds, or for the game's own time without them; it changes nothing in the game.</summary>
        [LocalSafe]
        public static void Print(string text, float seconds = -1.0f)
        {
            Runtime.World.PrintToAll(text, seconds);
        }

        /// <summary>The rect of the whole map, as the game gives it (GetWorldBounds), read each time. A region named "World"; where the maths package is used it converts to <c>Bounds</c>. The same on every machine.</summary>
        [LocalSafe]
        public static PlacedRegion WorldBounds
        {
            get
            {
                var world = Runtime.World.WorldBounds();
                return new PlacedRegion("World", world[0], world[1], world[2], world[3]);
            }
        }

        /// <summary>
        /// Whether this machine is watching a replay. A live game is not one on any machine; a replay has one viewer, whose
        /// machine reads true. The game gives no flag for it: Moonwell finds out at the start of the game, when the value each
        /// person's machine shares comes back changed, so it reads false until that answer is in, a moment after the start.
        /// It differs between machines in that moment, so it is read inside Local.For.
        /// </summary>
        [MachineLocal]
        public static bool IsReplay => ReplayGuard.IsReplay;

        /// <summary>Writes a line to the log,Documents\Warcraft III\CustomMapData\Moonwell\log.txt, with Moonwell's errors; it changes nothing in the game.</summary>
        [LocalSafe]
        public static void Log(string text)
        {
            Runtime.World.Log(text);
        }

        /// <summary>Whether the log file is written at every line, so a crash to the desktop loses none of it. True in a development build, where a line costs 6.5 to 23 ms (the more lines the log holds, up to its 200, the more): a map that logs many lines a second sets it false, and the file is then written at most once a second, as in a release build. A release build can set it true to find a crash.</summary>
        [LocalSafe]
        public static bool LogAtOnce
        {
            get => Runtime.World.LogAtOnce;
            set => Runtime.World.LogAtOnce = value;
        }

        /// <summary>The seconds since the game started, on Moonwell's clock: in a development build it halts and changes speed with the debug mode, as timers do. Inside a timer's run it is never less than the time the timer was due.</summary>
        [LocalSafe]
        public static float Time => Runtime.Scheduler.Now();

        /// <summary>The time of day in hours, from 0 up to the day's 24 (or the map's own number): 6.5 is 6:30. A time set outside them wraps into them. A time set across dawn or dusk runs the game components' OnDawn or OnDusk.</summary>
        [LocalSafe]
        public static float TimeOfDay
        {
            get
            {
                return Runtime.World.HourOfDay();
            }

            set
            {
                var hours = value % DayConstants.Hours;
                if (hours < 0.0f)
                {
                    hours += DayConstants.Hours;
                }

                Runtime.World.SetHourOfDay(hours);
                DayChange.Check();
            }
        }

        /// <summary>Whether it is day: from dawn (6:00) up to dusk (18:00), or the map's own hours.</summary>
        [LocalSafe]
        public static bool IsDay
        {
            get
            {
                var hours = TimeOfDay;
                var dawn = DayConstants.Dawn;
                var dusk = DayConstants.Dusk;
                return dawn <= dusk ? hours >= dawn && hours < dusk : hours >= dawn || hours < dusk;
            }
        }

        /// <summary>How fast the time of day goes: 1 is the game's own, an hour every 20 s; 2 is twice as fast, 0 stops it and below 0 runs it backward.</summary>
        [LocalSafe]
        public static float DaySpeed
        {
            get { return Runtime.World.DayScale(); }
            set { Runtime.World.SetDayScale(value); }
        }

        /// <summary>Whether the time of day stands still; it goes on at its speed when set back to false.</summary>
        [LocalSafe]
        public static bool DayStopped
        {
            get { return Runtime.World.IsDayStopped(); }
            set { Runtime.World.StopDay(value); }
        }

        /// <summary>
        /// Ends the game: the team's players in the game win and every other player in the game loses, as Win and Lose do, the
        /// losers first. A player who has won or lost already is left as they are (decision 197).
        /// </summary>
        public static void Over(Team winners, bool dialog = true, bool scores = true)
        {
            Finish(null, winners, dialog, scores);
        }

        /// <summary>Ends the game with one winner, as in a free-for-all: every other player in the game loses, as Over with a team does.</summary>
        public static void Over(Player winner, bool dialog = true, bool scores = true)
        {
            Finish(winner, null, dialog, scores);
        }

        /// <summary>Ends the game as a draw: every player in the game takes the neutral end of Player.Draw, in slot order, their units kept. A player who has won or lost already is left as they are.</summary>
        public static void Draw()
        {
            var playing = Player.Playing;
            for (var i = 0; i < playing.Count; i++)
            {
                if (!playing[i].HasResult)
                {
                    playing[i].Draw();
                }
            }
        }

        /// <summary>
        /// Whether the victory and defeat boxes pause a game with one person, as the game's own do; true unless set. False has the
        /// game's functions act as in a game of several people (the "was victorious" line shows), but it does not stop the pause:
        /// a shown dialog pauses a single-player game (seen 11-07), and the result boxes are dialogs (seen 12-04). To keep the game
        /// running, let the map show its own result with frames and call Win later; Win(dialog: false) shows no box but ends the
        /// person's game at once. Draw keeps the game running behind its box.
        /// </summary>
        public static bool PauseOnResult
        {
            get { return !Player.KeepRunning; }
            set { Player.KeepRunning = !value; }
        }

        // Loses every player in the game who is not a winner, then wins the winners; one with a result already is left as it is.
        private static void Finish(Player? winner, Team? winners, bool dialog, bool scores)
        {
            var playing = Player.Playing;
            for (var pass = 0; pass < 2; pass++)
            {
                for (var i = 0; i < playing.Count; i++)
                {
                    var player = playing[i];
                    var wins = player == winner || (winners != null && player.Team == winners);
                    if (player.HasResult || wins != (pass == 1))
                    {
                        continue;
                    }

                    if (wins)
                    {
                        player.Win(dialog, scores);
                    }
                    else
                    {
                        player.Lose();
                    }
                }
            }
        }

        /// <summary>Whether the fog of war is on, for every player; true unless set. Off, every player sees all the ground they have explored; the black mask still covers the rest.</summary>
        [LocalSafe]
        public static bool Fog
        {
            get { return Runtime.World.IsFogOn(); }
            set { Runtime.World.SetFogOn(value); }
        }

        /// <summary>Whether the black mask covers the ground a player has not explored, for every player; true unless set. Off, that ground shows as fog.</summary>
        [LocalSafe]
        public static bool BlackMask
        {
            get { return Runtime.World.IsBlackMaskOn(); }
            set { Runtime.World.SetBlackMaskOn(value); }
        }

        /// <summary>Pings the minimap for every player, in white, for the seconds; it changes nothing in the game. PingStyle.Attack is the game's red warning ping.</summary>
        [LocalSafe]
        public static void Ping(float x, float y, float seconds = 3.0f, PingStyle style = PingStyle.Simple)
        {
            Ping(x, y, Color.White, seconds, style);
        }

        /// <summary>Pings the minimap for every player in a colour, as Ping does. A pure red (255, 0, 0) is drawn as 254, 0, 0, as Blizzard.j does, as the game would make it the warning ping; PingStyle.Attack is that ping, whatever the colour.</summary>
        [LocalSafe]
        public static void Ping(float x, float y, Color color, float seconds = 3.0f, PingStyle style = PingStyle.Simple)
        {
            if (style == PingStyle.Attack)
            {
                Runtime.World.Ping(x, y, seconds, 255, 0, 0, false);
                return;
            }

            var red = color.R == 255 && color.G == 0 && color.B == 0 ? 254 : color.R;
            Runtime.World.Ping(x, y, seconds, red, color.G, color.B, style == PingStyle.Flashy);
        }

        private bool covered;

        /// <summary>Hides the game's HUD and covers the screen black, as the map class's StartHidden has the runtime do at its start, before the game has drawn; Reveal takes both away.</summary>
        internal void Cover()
        {
            covered = true;
            Runtime.World.HideOriginFrames(true);
            ScreenFades.Begin(Color.Black, 255, 255, 0.0f, true);
        }

        /// <summary>Takes away what the map class's StartHidden put up: shows the game's whole HUD and uncovers every player's screen from black over the seconds (0 is at once). <c>yield return</c> waits for it. It does nothing when the map did not start hidden or has revealed already. Seconds must be 0 or more. A map that hides the HUD itself, with GameUi.Visible, does so again after it.</summary>
        public static Wait Reveal(float seconds = 0.0f)
        {
            Dev.Check(seconds >= 0.0f, "Game.Reveal: seconds must be 0 or more");
            if (!Instance.covered)
            {
                return Wait.Seconds(0.0f);
            }

            Instance.covered = false;
            Runtime.World.HideOriginFrames(false);
            return FadeIn(seconds);
        }
        /// <summary>Covers every player's screen with a colour, black unless given (its alpha <c>Color.A</c> sets the end opacity from 0 clear to 255 solid), over the seconds (0 is at once), and it stays covered until FadeIn. It draws no letterbox or portrait, and the HUD stays over it. <c>yield return</c> waits for it. Seconds must be 0 or more. The game has one screen filter, shared with a cinematic's fades: the newest fade wins.</summary>
        public static Wait FadeOut(float seconds, Color? color = null)
        {
            Dev.Check(seconds >= 0.0f, "Game.FadeOut: seconds must be 0 or more");
            var target = color ?? Color.Black;
            ScreenFades.Begin(target, 0, target.A, seconds, true);
            return Wait.Seconds(seconds);
        }

        /// <summary>Uncovers every player's screen over the seconds (0 is at once), from a colour, black unless given (its alpha <c>Color.A</c> sets the starting opacity), and then takes the cover away; a fade started since is left as it is. A round start can fade in from black. <c>yield return</c> waits for it. Seconds must be 0 or more.</summary>
        public static Wait FadeIn(float seconds, Color? color = null)
        {
            Dev.Check(seconds >= 0.0f, "Game.FadeIn: seconds must be 0 or more");
            var source = color ?? Color.Black;
            var fade = ScreenFades.Begin(source, source.A, 0, seconds, true);
            Instance.OwnAfter(seconds, () => ScreenFades.End(fade, true));
            return Wait.Seconds(seconds);
        }

        /// <summary>Adds a component to the game, and returns it; held by a scope, it also ends when that scope ends (decision 164).</summary>
        public T Add<T>(T component, Scope? heldBy = null) where T : GameComponent => AddComponent(component, heldBy);
    }
}
