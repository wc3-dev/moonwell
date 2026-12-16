using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>A game component that logs each key with the modifiers the keyboard holds at it, as "pressed Q shift" and "released Q".</summary>
    public sealed class ModifierKeys : GameComponent, IKeyWatch
    {
        private readonly List<string> log;

        /// <summary>Makes a component that logs into a case's log.</summary>
        public ModifierKeys(List<string> log)
        {
            this.log = log;
        }

        /// <summary>Logs the press and the modifiers.</summary>
        public void OnKeyPressed(Keyboard keyboard, Key key)
        {
            log.Add("pressed " + LogKeyGame.Name(key) + (keyboard.Shift ? " shift" : "") + (keyboard.Control ? " ctrl" : "") + (keyboard.Alt ? " alt" : ""));
        }

        /// <summary>Logs the release and the modifiers.</summary>
        public void OnKeyReleased(Keyboard keyboard, Key key)
        {
            log.Add("released " + LogKeyGame.Name(key) + (keyboard.Shift ? " shift" : "") + (keyboard.Control ? " ctrl" : "") + (keyboard.Alt ? " alt" : ""));
        }
    }

    /// <summary>Two people and a computer, a game component and each person's own that log keys and mouse, and one that logs the modifiers.</summary>
    public sealed class InputMap : Map
    {
        /// <summary>Lists the slots and the components, which log into the lists given.</summary>
        public InputMap(List<string> log, List<string> modifiers)
        {
            Slots.Add(new Slot(0, new Team("Blue"), Controller.User), new Slot(1, new Team("Red"), Controller.User), new Slot(2, new Team("Orc"), Controller.Computer));
            Components.Add(new LogKeyGame(log, "game"));
            Components.Add(new LogMouseGame(log, "game"));
            Components.Add(new ModifierKeys(modifiers));
            PlayerComponents.Add(() => new LogKeyPlayer(log, "own"));
            PlayerComponents.Add(() => new LogMousePlayer(log, "own"));
        }
    }

    /// <summary>Two people, the first starting at a place of the map's own.</summary>
    public sealed class StartedMap : Map
    {
        /// <summary>Lists the slots.</summary>
        public StartedMap()
        {
            Slots.Add(new Slot(0, new Team("Blue"), Controller.User) { Start = new StartLocation(1536f, -1024f) }, new Slot(1, new Team("Red"), Controller.User));
        }
    }

    /// <summary>Cases that check the input world a Simulation installs: the keys and the mouse a test sends, and each player's camera.</summary>
    public static class SimulationInputCases
    {
        private static List<string> modifiers = new List<string>();

        /// <summary>Starts the map and installs the input world (a game started on .NET has installed it by itself; Lua cannot read the map's code).</summary>
        private static Simulation Start(List<string> log, bool moves = true)
        {
            modifiers = new List<string>();
            var sim = Simulation.Start(new InputMap(log, modifiers));
            sim.InstallInput(true, true, moves);
            return sim;
        }

        private static string Joined(List<string> log)
        {
            return string.Join("|", log);
        }

        /// <summary>A tap reaches the game's components first and the player's own after, press then release, and the keyboard reads the key down between them.</summary>
        public static void PressRunsTheReactions(FakeWorld world)
        {
            var log = new List<string>();
            var sim = Start(log);
            sim.Press(Player.One, Key.W);
            Expect.Equal("game pressed W|own pressed W of 1|game released W|own released W of 1", Joined(log), "the reactions");
            Expect.True(!Player.One.Keyboard().IsDown(Key.W), "up after the tap");
            var held = true;
            sim.KeyDown(Player.Two, Key.A);
            Expect.True(Player.Two.Keyboard().IsDown(Key.A), "player two's key is down");
            Expect.True(!Player.One.Keyboard().IsDown(Key.A), "and not player one's");
            Local.For(Player.One, () => held = Player.One.Keyboard().IsHeldNow(Key.A));
            Expect.True(!held, "the local machine holds nothing of player two's");
        }

        /// <summary>A tap with modifiers holds them first, as the game sends it: the modifier key's own press, the key, its release, then the modifier's, with the keyboard's modifiers at each.</summary>
        public static void PressWithModifiers(FakeWorld world)
        {
            var log = new List<string>();
            var sim = Start(log);
            sim.Press(Player.One, Key.Q, shift: true, ctrl: true);
            Expect.Equal("pressed LeftShift shift|pressed LeftCtrl shift ctrl|pressed Q shift ctrl|released Q shift ctrl|released LeftCtrl shift|released LeftShift", Joined(modifiers), "the keys and their modifiers");
            Expect.True(!Player.One.Keyboard().Shift, "no Shift after");
        }

        /// <summary>A held key's press runs once while it repeats as time passes, it reads down until its release, and the release comes when the key is let go.</summary>
        public static void HeldKeyRepeats(FakeWorld world)
        {
            var log = new List<string>();
            var sim = Start(log);
            sim.KeyDown(Player.One, Key.W);
            var held = false;
            Local.For(Player.One, () => held = Player.One.Keyboard().IsHeldNow(Key.W));
            Expect.True(held, "the machine holds it");
            sim.Run(3f);
            Expect.Equal("game pressed W|own pressed W of 1", Joined(log), "the repeats ran nothing");
            Expect.True(Player.One.Keyboard().IsDown(Key.W), "still down");
            sim.KeyUp(Player.One, Key.W);
            Expect.Equal("game pressed W|own pressed W of 1|game released W|own released W of 1", Joined(log), "the release");
            Expect.Throws<ExpectationFailed>(() => sim.KeyUp(Player.One, Key.W), "a key not held has no release");
            sim.Run(1f);
            Expect.Equal(4, log.Count, "the package's check sent no message for a key let go");
        }

        /// <summary>A key held when the game loses the keyboard is let go with no event, and the package's check finds it: its release comes after two quarter seconds and the sync delay; nothing arrives while the keyboard is lost.</summary>
        public static void LostKeyboard(FakeWorld world)
        {
            var log = new List<string>();
            var sim = Start(log);
            sim.KeyDown(Player.One, Key.W);
            sim.LoseFocus(Player.One);
            var held = true;
            Local.For(Player.One, () => held = Player.One.Keyboard().IsHeldNow(Key.W));
            Expect.True(!held, "the machine holds nothing");
            Expect.True(Player.One.Keyboard().IsDown(Key.W), "the events still say it is down");
            sim.Press(Player.One, Key.A);
            Expect.Equal(2, log.Count, "no key arrives while the game has no keyboard");
            sim.Run(0.3f);
            Expect.True(Player.One.Keyboard().IsDown(Key.W), "one check is not enough");
            sim.Run(0.7f);
            Expect.Equal("game pressed W|own pressed W of 1|game released W|own released W of 1", Joined(log), "the release came by the check");
            Expect.True(!Player.One.Keyboard().IsDown(Key.W), "up now");
            sim.RegainFocus(Player.One);
            sim.Press(Player.One, Key.A);
            Expect.Equal(8, log.Count, "keys arrive again");
        }

        /// <summary>Enter opens the chat box (its press arrives, its release does not) and nothing arrives while it is open; the Enter that closes it sends only a release.</summary>
        public static void ChatBoxTakesTheKeys(FakeWorld world)
        {
            var log = new List<string>();
            var sim = Start(log);
            sim.Press(Player.One, Key.Enter);
            Expect.Equal("game pressed 13|own pressed 13 of 1", Joined(log), "the press that opens the box");
            Expect.True(sim.IsChatOpen(Player.One), "the box is open");
            Expect.True(!sim.IsChatOpen(Player.Two), "player two's is not");
            sim.Press(Player.One, Key.A);
            Expect.Equal(2, log.Count, "typing fires nothing");
            sim.Press(Player.Two, Key.A);
            Expect.Equal(6, log.Count, "another person's keys arrive");
            sim.Run(1f);
            Expect.Equal(8, log.Count, "the Enter let go while the box took the keys is released by the check");
            sim.Press(Player.One, Key.Enter);
            Expect.True(!sim.IsChatOpen(Player.One), "the box is closed");
            Expect.Equal(8, log.Count, "the closing Enter runs nothing: the package has it up");
            sim.Press(Player.One, Key.A);
            Expect.Equal(12, log.Count, "keys arrive again");
        }

        /// <summary>The input is refused where the game would send none: a computer's slot, a person who left, a key the build registers no event for, and a map whose code names no keyboard.</summary>
        public static void KeysRefused(FakeWorld world)
        {
            var log = new List<string>();
            var sim = Start(log);
            Expect.Throws<ExpectationFailed>(() => sim.Press(Player.Get(2), Key.W), "a computer");
            Expect.Throws<ExpectationFailed>(() => sim.Press(Player.Get(5), Key.W), "an empty slot");
            Expect.Throws<ExpectationFailed>(() => sim.Press(Player.One, (Key)16), "the plain Shift (code 16), which the game never sends");
            sim.KeyDown(Player.Two, Key.W);
            sim.World.SetSlot(1, SlotState.Left, Controller.User);
            Expect.True(!Player.Two.Keyboard().IsDown(Key.W), "the person who left holds no key");
            Expect.Throws<ExpectationFailed>(() => sim.Press(Player.Two, Key.W), "a person who left");
            Expect.Equal(2, log.Count, "nothing came of the refused presses");
            var quiet = Simulation.Start(new InputMap(new List<string>(), new List<string>()));
            quiet.InstallInput(false, true, true);
            Expect.Throws<ExpectationFailed>(() => quiet.Press(Player.One, Key.W), "no keyboard installed");
        }

        /// <summary>A click on the ground is a move, a press and a release at the place; the mouse's position is the place, and (0, 0) is not one.</summary>
        public static void ClickOnTheGround(FakeWorld world)
        {
            var log = new List<string>();
            var sim = Start(log);
            sim.ClickGround(Player.One, 100f, 200f);
            Expect.Equal("game moved|own moved|game pressed Left|own pressed Left|game released Left|own released Left", Joined(log), "a move, a press and a release");
            Expect.Near(100f, Player.One.Mouse().X, "the mouse's x");
            Expect.Near(200f, Player.One.Mouse().Y, "the mouse's y");
            Expect.True(!Player.One.Mouse().IsDown(MouseButton.Left), "up after the click");
            Expect.True(!Player.Two.Mouse().HasPosition, "another person's mouse has no place");
            sim.ClickGround(Player.One, 0f, 0f, MouseButton.Right);
            Expect.Near(100f, Player.One.Mouse().X, "(0, 0) is not a place: the last one is kept");
        }

        /// <summary>A press that is held reads down until its release; a move changes the place; a map that reads no mouse position has no moves.</summary>
        public static void HeldButtonAndMoves(FakeWorld world)
        {
            var log = new List<string>();
            var sim = Start(log);
            sim.PressMouse(Player.One, 10f, 20f, MouseButton.Middle);
            Expect.True(Player.One.Mouse().IsDown(MouseButton.Middle), "down");
            sim.MoveMouse(Player.One, 30f, 40f);
            Expect.Near(30f, Player.One.Mouse().X, "the move's x");
            sim.ReleaseMouse(Player.One, 30f, 40f, MouseButton.Middle);
            Expect.True(!Player.One.Mouse().IsDown(MouseButton.Middle), "up");
            Expect.Throws<ExpectationFailed>(() => sim.ReleaseMouse(Player.One, 0f, 0f, MouseButton.Middle), "a button not held");
            log.Clear();
            var still = Start(log, false);
            still.ClickGround(Player.One, 5f, 6f);
            Expect.Equal("game pressed Left|own pressed Left|game released Left|own released Left", Joined(log), "no moves are listened for");
            Expect.Throws<ExpectationFailed>(() => still.MoveMouse(Player.One, 1f, 2f), "a move nothing registers");
            Expect.Throws<ExpectationFailed>(() => still.ClickGround(Player.Get(2), 1f, 2f), "a computer");
            var tracking = Player.One.Mouse().TrackMoves(Game.Instance);
            still.MoveMouse(Player.One, 7f, 8f);
            Expect.Near(7f, Player.One.Mouse().X, "a move arrives while the player's moves are tracked");
            tracking.End();
            Expect.Throws<ExpectationFailed>(() => still.MoveMouse(Player.One, 1f, 2f), "none once the tracker ended");
        }

        /// <summary>The cursor's screen place and the unit under it are this machine's: a test sets them for a player, and they read inside Local.For for the local player; outside it the read is reported, as the analyzer refuses it.</summary>
        public static void CursorReads(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var unit = Unit.Of(sim.World.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            sim.PlaceCursor(Player.One, 320, 240);
            sim.Hover(Player.One, unit);
            sim.PlaceCursor(Player.Two, 1, 2);
            var x = 0;
            Unit? under = null;
            Local.For(Player.One, () =>
            {
                x = Player.Two.Mouse().ScreenX;
                under = Player.Two.Mouse().FocusUnit;
            });
            Expect.Equal(320, x, "the local player's cursor, whichever mouse it is read from");
            Expect.Same(unit, under, "the unit under it");
            Expect.True(!Reported(sim, "outside Local.For"), "nothing reported inside Local.For");
            var outside = Player.One.Mouse().ScreenX;
            Expect.Equal(320, outside, "the read still gives the local player's");
            Expect.True(Reported(sim, "outside Local.For"), "a read outside Local.For is reported");
        }

        private static bool Reported(Simulation sim, string reason)
        {
            for (var i = 0; i < sim.World.Logged.Count; i++)
            {
                if (sim.World.Logged[i].Contains(reason))
                {
                    return true;
                }
            }

            return false;
        }

#if DEBUG
        /// <summary>A development build reports an angle of attack that looks up from under the ground, from a set and from a created setup, once for each line, and says nothing for the game's own 304 or a level one.</summary>
        public static void CameraAngleUnderTheGroundIsSaid(FakeWorld world)
        {
            var sim = Start(new List<string>());
            Player.One.Camera().SetAngleOfAttack(304f);
            Player.One.Camera().SetAngleOfAttack(360f - 40f);
            Player.One.Camera().SetAngleOfAttack(0f);
            Player.One.Camera().SetAngleOfAttack(15f);
            CameraSetup.Create(0f, 0f, angle: 300f);
            CameraSetup.Create(0f, 0f);
            Expect.Equal(0, sim.Errors.Count, "a view that looks down says nothing");
            Player.One.Camera().SetAngleOfAttack(50f);
            Expect.Equal(1, sim.Errors.From("Camera.SetAngleOfAttack").Count, "a set that looks up is said");
            Expect.True(sim.Errors[0].Message.Contains("looks up from under the ground") && sim.Errors[0].Message.Contains("310"), "with what to write: " + sim.Errors[0].Message);
            CameraSetup.Create(0f, 0f, angle: 56f);
            Expect.Equal(1, sim.Errors.From("CameraSetup.Create").Count, "a created setup is said");
            Expect.Equal(2, sim.Errors.Count, "and nothing else");
        }
#endif

        /// <summary>A camera starts with the numbers the game gave, a set or a pan shows at once to the test and to the game's own read in the next instant, and a change with seconds glides.</summary>
        public static void CameraSetPanAndGlide(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var camera = sim.CameraOf(Player.One);
            Expect.Near(2000f, camera.Distance, "the start distance");
            Expect.Near(5300f, camera.FarZ, "the start far clip");
            Expect.Near(10f, camera.ZOffset, "the start height offset");
            Player.One.Camera().SetDistance(2500f);
            Player.One.Camera().PanTo(300f, 400f, 0f);
            Expect.Near(2500f, camera.Distance, "the distance set");
            Expect.Near(300f, camera.TargetX, "the target's x");
            Expect.Near(400f, camera.TargetY, "the target's y");
            var before = -1f;
            Local.For(Player.One, () => before = Player.One.Camera().TargetX);
            Expect.Near(0f, before, "the game's own read gives the old place in the same instant");
            sim.Run(0.1f);
            var after = -1f;
            Local.For(Player.One, () => after = Player.One.Camera().TargetX);
            Expect.Near(300f, after, "and the new one by the next frame");
            Player.One.Camera().PanTo(1300f, 400f, 2f);
            Player.One.Camera().SetRotation(180f, 2f);
            sim.Run(1f);
            Expect.Near(800f, camera.TargetX, "half way along a pan of two seconds");
            Expect.Near(135f, camera.Rotation, "and half way round");
            sim.Run(1.1f);
            Expect.Near(1300f, camera.TargetX, "at the place");
            Expect.Near(180f, camera.Rotation, "and turned");
        }

        /// <summary>Each player has a camera of their own: a change for one does not move another's, and a read inside Local.For is the local player's.</summary>
        public static void CamerasPerPlayer(FakeWorld world)
        {
            var sim = Start(new List<string>());
            Player.One.Camera().SetDistance(1000f);
            Player.Two.Camera().SetDistance(3000f);
            Expect.Near(1000f, sim.CameraOf(Player.One).Distance, "player one's");
            Expect.Near(3000f, sim.CameraOf(Player.Two).Distance, "player two's");
            sim.Run(0.1f);
            var read = 0f;
            Local.For(Player.One, () => read = Player.Two.Camera().Distance);
            Expect.Near(1000f, read, "a read of player two's camera inside player one's block is player one's");
            var ran = false;
            Local.For(Player.Two, () => ran = true);
            Expect.True(!ran, "player two's block does not run on player one's machine");
            Expect.True(!Reported(sim, "outside Local.For"), "nothing reported inside Local.For");
            var outside = Player.One.Camera().Distance;
            Expect.Near(1000f, outside, "a read outside Local.For gives the local player's");
            Expect.True(Reported(sim, "outside Local.For"), "and is reported");
        }

        /// <summary>A lock on a unit keeps the target on it with its offset until a stop or a pan; a pan or a stop ends it.</summary>
        public static void CameraFollowsAUnit(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var handle = sim.World.NewUnit(ObjectTypes.FourCC("hfoo"));
            sim.World.PlaceUnit(handle, 100f, 50f);
            var unit = Unit.Of(handle)!;
            var camera = sim.CameraOf(Player.One);
            Player.One.Camera().Follow(unit, new Vector2(10f, 20f));
            Expect.Same(unit, camera.Following, "the unit followed");
            Expect.Near(110f, camera.TargetX, "the target is on the unit and its offset");
            Expect.Near(70f, camera.TargetY, "the target's y");
            Expect.Near(20f, camera.FollowOffset.Y, "the offset");
            sim.World.PlaceUnit(handle, 300f, 0f);
            Expect.Near(310f, camera.TargetX, "it goes with the unit");
            Player.One.Camera().StopFollowing();
            Expect.True(camera.Following == null, "no longer locked");
            sim.World.PlaceUnit(handle, 900f, 0f);
            Expect.Near(310f, camera.TargetX, "and stays where it was");
            Player.One.Camera().Follow(unit);
            Player.One.Camera().PanTo(5f, 6f, 0f);
            Expect.True(camera.Following == null, "a pan ends a lock");
            Expect.Near(5f, camera.TargetX, "at the place panned to");
        }

        /// <summary>Bounds hold the camera's target in a rect, and ResetBounds gives the map's back: the fake world's less 512 at the sides and 256 above and below.</summary>
        public static void CameraBounds(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var camera = sim.CameraOf(Player.One);
            Expect.Near(-3584f, camera.Bounds.Min.X, "the map's left");
            Expect.Near(-3840f, camera.Bounds.Min.Y, "the map's bottom");
            Player.One.Camera().SetBounds(Bounds.FromCorners(new Vector2(-500f, -400f), new Vector2(500f, 400f)));
            Player.One.Camera().PanTo(2000f, -2000f, 0f);
            Expect.Near(500f, camera.TargetX, "held at the right edge");
            Expect.Near(-400f, camera.TargetY, "and the bottom");
            Expect.Near(-500f, camera.Bounds.Min.X, "the bounds set");
            Player.One.Camera().ResetBounds();
            Expect.Near(-3584f, camera.Bounds.Min.X, "the map's again");
            Expect.Near(3840f, camera.Bounds.Max.Y, "the map's top");
        }

        /// <summary>A camera made in code applies over its seconds: the fields it sets glide to its numbers and the target to its place.</summary>
        public static void CameraAppliesASetup(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var setup = CameraSetup.Create(300f, 400f, distance: 1650f, angle: 300f, rotation: 180f);
            Player.One.Camera().Apply(setup, 2f);
            var camera = sim.CameraOf(Player.One);
            sim.Run(1f);
            Expect.Near(1825f, camera.Distance, "half way from 2000 to 1650");
            Expect.Near(150f, camera.TargetX, "the target half way");
            sim.Run(1.1f);
            Expect.Near(1650f, camera.Distance, "the setup's distance");
            Expect.Near(300f, camera.AngleOfAttack, "its angle of attack");
            Expect.Near(180f, camera.Rotation, "its rotation");
            Expect.Near(400f, camera.TargetY, "its place");
            Expect.Throws<ArgumentException>(() => CameraSetup.Named("Intro"), "a World Editor camera the simulation does not have");
        }

        /// <summary>A camera starts looking at its player's start location, as the slot sets it; a slot with none starts at the middle.</summary>
        public static void CameraStartsAtTheStartLocation(FakeWorld world)
        {
            var sim = Simulation.Start(new StartedMap());
            sim.InstallInput(true, true, true);
            var camera = sim.CameraOf(Player.One);
            Expect.Near(1536f, camera.TargetX, "the start location's x");
            Expect.Near(-1024f, camera.TargetY, "the start location's y");
            var read = -1f;
            Local.For(Player.One, () => read = Player.One.Camera().TargetX);
            Expect.Near(1536f, read, "and the game's own read");
            Expect.Near(0f, sim.CameraOf(Player.Two).TargetX, "a slot that sets none starts at the middle");
        }

        /// <summary>A field set with no seconds reads new in the same call, where the target's place reads the old one until the next frame.</summary>
        public static void CameraFieldsAreNewAtOnce(FakeWorld world)
        {
            var sim = Start(new List<string>());
            Player.One.Camera().SetDistance(1200f);
            Player.One.Camera().SetRoll(30f);
            Player.One.Camera().PanTo(300f, 400f, 0f);
            Player.One.Camera().SetFarZ(4000f, 2f);
            var distance = -1f;
            var roll = -1f;
            var farZ = -1f;
            var x = -1f;
            Local.For(Player.One, () =>
            {
                distance = Player.One.Camera().Distance;
                roll = Player.One.Camera().Roll;
                farZ = Player.One.Camera().FarZ;
                x = Player.One.Camera().TargetX;
            });
            Expect.Near(1200f, distance, "a distance set with no seconds");
            Expect.Near(30f, roll, "a roll set with no seconds");
            Expect.Near(5300f, farZ, "a far clip set with seconds starts from the old one");
            Expect.Near(0f, x, "the target's x is the old place");
            sim.Run(0.1f);
            Local.For(Player.One, () => x = Player.One.Camera().TargetX);
            Expect.Near(300f, x, "and new by the next frame");
        }

        /// <summary>A pan with seconds goes towards the place it was given and the camera is held in its bounds at each read, so it reaches the bound before its seconds are up.</summary>
        public static void CameraPanGoesTowardsTheUnclampedPlace(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var camera = sim.CameraOf(Player.One);
            Player.One.Camera().SetBounds(Bounds.FromCorners(new Vector2(0f, 0f), new Vector2(2816f, 2816f)));
            Player.One.Camera().PanTo(4000f, 100f, 4f);
            sim.Run(1f);
            Expect.Near(1000f, camera.TargetX, "a quarter of the way to 4000");
            Expect.Near(25f, camera.TargetY, "and of the way to 100");
            sim.Run(2f);
            Expect.Near(2816f, camera.TargetX, "held at the bound at 3 s, not at 3/4 of it");
            sim.Run(2f);
            Expect.Near(2816f, camera.TargetX, "and still there at the end");
            Expect.Near(100f, camera.TargetY, "while y arrived");
        }

        /// <summary>Reset ends a lock on a unit and the target stays; a setup that names only its place gives every other field its own number, but the distance.</summary>
        public static void CameraResetEndsAFollowAndASetupNamesEveryField(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var handle = sim.World.NewUnit(ObjectTypes.FourCC("hfoo"));
            sim.World.PlaceUnit(handle, 100f, 50f);
            var unit = Unit.Of(handle)!;
            var camera = sim.CameraOf(Player.One);
            Player.One.Camera().Follow(unit);
            sim.World.PlaceUnit(handle, 300f, 0f);
            Player.One.Camera().Reset(2f);
            Expect.True(camera.Following == null, "Reset ends the lock");
            sim.World.PlaceUnit(handle, 900f, 0f);
            sim.Run(2.1f);
            Expect.Near(300f, camera.TargetX, "the target stays where it was");
            Player.One.Camera().SetDistance(3000f);
            Player.One.Camera().SetAngleOfAttack(280f);
            Player.One.Camera().SetRotation(180f);
            Player.One.Camera().SetRoll(15f);
            Player.One.Camera().SetFieldOfView(80f);
            Player.One.Camera().SetFarZ(4000f);
            Player.One.Camera().SetZOffset(200f);
            Player.One.Camera().Apply(CameraSetup.Create(-300f, -200f), 0f);
            Expect.Near(3000f, camera.Distance, "a setup that names no distance leaves it");
            Expect.Near(304f, camera.AngleOfAttack, "the angle of attack a setup has");
            Expect.Near(90f, camera.Rotation, "its rotation");
            Expect.Near(0f, camera.Roll, "its roll");
            Expect.Near(70f, camera.FieldOfView, "its field of view");
            Expect.Near(5400f, camera.FarZ, "its far clip");
            Expect.Near(0f, camera.ZOffset, "its height offset");
            Expect.Near(-300f, camera.TargetX, "and its place");
        }

        /// <summary>Reset puts the game camera's numbers back and ends a camera model; the locks, the hotkey lock and a shake are kept for the test to read, and a shake with seconds ends by itself.</summary>
        public static void CameraLocksShakeAndReset(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var camera = sim.CameraOf(Player.One);
            Expect.True(camera.ZoomedByInput && camera.RotatedByInput && camera.HotkeyLockAllowed, "the player's own input has the camera at the start");
            Player.One.Camera().LockZoom();
            Player.One.Camera().LockRotation();
            Player.One.Camera().AllowHotkeyLock(false);
            Expect.True(!camera.ZoomedByInput && !camera.RotatedByInput && !camera.HotkeyLockAllowed, "the locks");
            Player.One.Camera().UnlockZoom();
            Expect.True(camera.ZoomedByInput, "the zoom given back");
            Player.One.Camera().Shake(3f, 2f);
            Expect.Near(3f, camera.ShakeStrength, "the shake");
            Player.One.Camera().PlayModel("Objects\\CinematicCameras\\CameraZoomInMid.mdx");
            Expect.Equal("Objects\\CinematicCameras\\CameraZoomInMid.mdx", camera.Model, "the model playing");
            Player.One.Camera().SetDistance(3000f);
            sim.Run(2.5f);
            Expect.Near(0f, camera.ShakeStrength, "the shake ended by itself");
            Player.One.Camera().Reset();
            Expect.True(camera.Model == null, "the model ended");
            Expect.Near(2000f, camera.Distance, "the game camera's distance");
        }

        /// <summary>A follow camera takes the player's input and locks the camera on its unit, and gives them back when it ends.</summary>
        public static void FollowCameraTakesTheInput(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var handle = sim.World.NewUnit(ObjectTypes.FourCC("hfoo"));
            sim.World.PlaceUnit(handle, 100f, 50f);
            var unit = Unit.Of(handle)!;
            var follow = TopDownCamera.Start(Player.One, unit, Game.Instance, distance: 1500f);
            var camera = sim.CameraOf(Player.One);
            sim.Run(0.5f);
            Expect.Same(unit, camera.Following, "locked on the unit");
            Expect.Near(1500f, camera.Distance, "at its distance");
            Expect.True(!camera.ZoomedByInput && !camera.RotatedByInput && !camera.TiltedByInput, "the input is the camera's");
            Expect.Near(100f, camera.TargetX, "on the unit");
            follow.End();
            Expect.True(camera.Following == null, "let go");
            Expect.True(camera.ZoomedByInput && camera.RotatedByInput && camera.TiltedByInput, "the input is the player's again");
        }

        private static IEnumerable<Wait> Moves(Cinematic cine)
        {
            cine.Camera().PanTo(800f, 600f, 2f);
            cine.Camera().SetDistance(1000f, 2f);
            yield return Wait.Seconds(2f);
            cine.Camera().Reset();
        }

        /// <summary>A scene that moves the camera moves each watcher's own: with the seconds it gave, and the game camera back at its end; a person who does not watch is left alone.</summary>
        public static void CinematicMovesTheWatchers(FakeWorld world)
        {
            var sim = Start(new List<string>());
            var cine = Cinematic.Play(Moves, Game.Instance, shownTo: Player.Two);
            sim.Run(1.5f);
            var two = sim.CameraOf(Player.Two);
            Expect.True(two.TargetX > 0f && two.TargetX < 800f, "player two's camera is on its way: " + two.TargetX);
            Expect.Near(0f, sim.CameraOf(Player.One).TargetX, "player one does not watch, so their camera stays");
            Expect.Near(2000f, sim.CameraOf(Player.One).Distance, "and its distance");
            sim.Run(3f);
            Expect.True(cine.HasEnded, "the scene ended");
            Expect.Near(2000f, two.Distance, "the game camera's distance is back");
            Expect.Near(800f, two.TargetX, "the target stays where the scene left it");
        }

        /// <summary>Installing the input world again starts afresh and leaves one check of the keyboard: a key let go unseen is released once.</summary>
        public static void InstallAgain(FakeWorld world)
        {
            var log = new List<string>();
            var sim = Start(log);
            Player.One.Camera().SetDistance(3000f);
            sim.InstallInput();
            Expect.Near(2000f, sim.CameraOf(Player.One).Distance, "a fresh camera");
            sim.KeyDown(Player.One, Key.W);
            sim.LoseFocus(Player.One);
            sim.Run(2f);
            Expect.Equal("game pressed W|own pressed W of 1|game released W|own released W of 1", Joined(log), "one release");
        }

        /// <summary>The camera of a game started with no input world is refused with the way to install it.</summary>
        public static void NoInputWorld(FakeWorld world)
        {
            var sim = Simulation.Start();
            Expect.Throws<ExpectationFailed>(() => sim.CameraOf(Player.One), "no input world");
            Expect.Throws<ExpectationFailed>(() => sim.Press(Player.One, Key.W), "no input world for a key");
            Expect.Throws<InvalidOperationException>(() => Player.One.Camera().SetDistance(1f), "the package's own refusal");
        }
    }
}
