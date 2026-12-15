using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>The players cases' game component: keeps who was there at the start and who left, and each person's file as they read it.</summary>
    public sealed class PlayersLobby : GameComponent
    {
        /// <summary>The slot and state of each person who left, in order.</summary>
        public List<string> Left = new List<string>();

        /// <summary>The slots of the people still there after the last leave, split by commas.</summary>
        public string Users = "";

        /// <summary>What each slot's person read of their file, by slot; the text, or "none".</summary>
        public Dictionary<int, string> Read = new Dictionary<int, string>();

        /// <summary>Reads each person's file save.txt.</summary>
        public override void OnGameStart()
        {
            foreach (var person in Player.Users)
            {
                var slot = person.Slot;
                ReadFile(person, "save.txt", text => Read[slot] = text ?? "none");
            }
        }

        /// <summary>Keeps who left and who is left.</summary>
        public override void OnLeave(Player leavingPlayer)
        {
            Left.Add(leavingPlayer.Slot + " " + leavingPlayer.SlotState);
            Users = SimulationPlayersCases.Persons();
        }
    }

    /// <summary>The players cases' player component: writes a file when it is added.</summary>
    public sealed class PlayersWriter : PlayerComponent
    {
        /// <summary>Writes out.txt.</summary>
        protected override void OnAdded()
        {
            PlayerFile.Write(Player, "out.txt", "level 5");
        }
    }

    /// <summary>The players cases' map of four slots: three persons (0, 1 and 3) on Blue and a computer on Red in slot 2.</summary>
    public sealed class PlayersCoopMap : Map
    {
        /// <summary>Lists the slots and the component.</summary>
        public PlayersCoopMap(GameComponent? component = null)
        {
            var blue = new Team("Blue");
            Slots.Add(new Slot(0, blue, Controller.User), new Slot(1, blue, Controller.User), new Slot(2, new Team("Red"), Controller.Computer), new Slot(3, blue, Controller.User));
            if (component != null)
            {
                Components.Add(component);
            }
        }
    }

    /// <summary>The players cases' map with no slots.</summary>
    public sealed class PlayersBareMap : Map
    {
        /// <summary>Adds the component.</summary>
        public PlayersBareMap(GameComponent? component = null)
        {
            if (component != null)
            {
                Components.Add(component);
            }
        }
    }

    /// <summary>The players cases' game component that reports a refusal at the start, and an error a second later.</summary>
    public sealed class PlayersFaulty : GameComponent
    {
        /// <summary>Reports.</summary>
        public override void OnGameStart()
        {
            After(1.0f, () => throw new InvalidOperationException("the boss cannot be made"));
            Errors.Refuse("Label.Size", "set it before adding the label");
        }
    }

    /// <summary>The destructable case's unit component: keeps the target of each order.</summary>
    public sealed class TargetWatch : UnitComponent
    {
        /// <summary>The targets, in order.</summary>
        public List<Widget?> Targets = new List<Widget?>();

        /// <summary>Keeps the target.</summary>
        public override void OnOrdered(Order order)
        {
            Targets.Add(order.Target);
        }
    }

    /// <summary>Cases for what a test chooses of a started map: its people and slots, their files, who leaves, the errors kept, an order on a destructable, and the ground's tiles and blight.</summary>
    public static class SimulationPlayersCases
    {
        /// <summary>The slots of the people playing, split by commas.</summary>
        public static string Persons()
        {
            var text = "";
            foreach (var person in Player.Users)
            {
                text += (text.Length == 0 ? "" : ",") + person.Slot;
            }

            return text;
        }

        /// <summary>People cuts the map's persons to the first n, keeps its computers, and leaves the rest Empty, while the team of every listed slot is still the game's; a map with no slots has the people in slots 0 up.</summary>
        public static void People(FakeWorld world)
        {
            Simulation.Start(new PlayersCoopMap(), 1, null, 0, null, new StartOptions { People = 2 });
            Expect.Equal("0,1", Persons(), "the first two persons");
            Expect.True(Player.Get(2).SlotState == SlotState.Playing && Player.Get(2).Controller == Controller.Computer, "the computer stays");
            Expect.True(Player.Get(3).SlotState == SlotState.Empty, "the third person's slot is empty");
            Expect.True(Player.Get(3).Team != null, "and is on its team");
            Expect.Same(Player.Get(0).Team, Player.Get(3).Team, "Blue, as the map lists it");
            Expect.True(Player.Get(0).Team != Player.Get(2).Team, "and not on the computer's");

            Simulation.Start(new PlayersBareMap(), 1, null, 0, null, new StartOptions { People = 3 });
            Expect.Equal("0,1,2", Persons(), "a map with no slots has them in slots 0 up");
            Simulation.Start(new PlayersBareMap());
            Expect.Equal("0", Persons(), "and one person without the option");
        }

        /// <summary>A size or a number of people that is nonsense is refused at the start, and one of the two sides of the size alone.</summary>
        public static void OptionsRefused(FakeWorld world)
        {
            Expect.True(Refused(new StartOptions { People = -1 }), "people below 0");
            Expect.True(Refused(new StartOptions { People = 9 }), "more people than the map lists");
            Expect.True(Refused(new StartOptions { TilesAcross = 8 }), "a width alone");
            Expect.True(Refused(new StartOptions { TilesUp = 8 }), "a height alone");
            Expect.True(Refused(new StartOptions { TilesAcross = -4, TilesUp = 4 }), "a negative width");
            Expect.True(!Refused(new StartOptions { TilesAcross = 4, TilesUp = 4 }), "both sides");
        }

        private static bool Refused(StartOptions options)
        {
            try
            {
                Simulation.Start(new PlayersCoopMap(), 1, null, 0, null, options);
                return false;
            }
            catch (ArgumentException)
            {
                return true;
            }
        }

        /// <summary>Slots of the test's own take the map's place and ally as their team does.</summary>
        public static void OwnSlots(FakeWorld world)
        {
            var team = new Team("Only");
            var list = new List<Slot>();
            list.Add(new Slot(5, team, Controller.User));
            list.Add(new Slot(6, team, Controller.User));
            Simulation.Start(new PlayersCoopMap(), 1, null, 0, null, new StartOptions { Slots = list });
            Expect.Equal("5,6", Persons(), "the test's persons");
            Expect.True(Player.Get(5).IsAlly(Player.Get(6)), "on one team");
        }

        /// <summary>Each person's file is given before the start and read on their own machine, and a file read back after is the text written; the lines of two people stay apart.</summary>
        public static void Files(FakeWorld world)
        {
            var lobby = new PlayersLobby();
            var files = new Dictionary<int, Dictionary<string, string>>();
            var first = new Dictionary<string, string>();
            first["save.txt"] = "one";
            var second = new Dictionary<string, string>();
            second["save.txt"] = "two";
            files[0] = first;
            files[1] = second;
            var sim = Simulation.Start(new PlayersCoopMap(lobby), 1, null, 0, null, new StartOptions { People = 3, Files = files });
            sim.Run(1.0f);
            Expect.Equal("one", lobby.Read[0], "person one's file");
            Expect.Equal("two", lobby.Read[1], "person two's file");
            Expect.Equal("none", lobby.Read[3], "the third has none");
            Expect.Equal("two", sim.ReadFile(Player.Get(1), "save.txt") ?? "none", "ReadFile on person two's machine");

            sim.WriteFile(Player.Get(3), "save.txt", "three");
            Expect.Equal("three", sim.ReadFile(Player.Get(3), "save.txt") ?? "none", "WriteFile then ReadFile");
            Expect.Equal("one", sim.ReadFile(Player.Get(0), "save.txt") ?? "none", "the others' stay");
        }

        /// <summary>A person's own component writes their file on their machine only.</summary>
        public static void FileWritten(FakeWorld world)
        {
            var sim = Simulation.Start(new PlayersCoopMap(), 1, null, 0, null, new StartOptions { People = 2 });
            Player.Get(0).Add(new PlayersWriter());
            Player.Get(1).Add(new PlayersWriter());
            sim.Run(0.1f);
            Expect.Equal("level 5", sim.ReadFile(Player.Get(0), "out.txt") ?? "none", "the local person's file");
            Expect.Equal("none", sim.ReadFile(Player.Get(1), "out.txt") ?? "none", "another person's is written on their machine");
        }

        /// <summary>A leave does it all: the slot reads Left in OnLeave and the person is no longer a user; a second leave of the same person is refused.</summary>
        public static void Leave(FakeWorld world)
        {
            var lobby = new PlayersLobby();
            var sim = Simulation.Start(new PlayersCoopMap(lobby), 1, null, 0, null, new StartOptions { People = 3 });
            sim.Leave(Player.Get(1));
            Expect.Equal(1, lobby.Left.Count, "one leave");
            Expect.Equal("1 Left", lobby.Left[0], "the slot read Left");
            Expect.Equal("0,3", lobby.Users, "who was left in OnLeave");
            Expect.Equal("0,3", Persons(), "and after");
            var refused = false;
            try
            {
                sim.Leave(Player.Get(1));
            }
            catch (ExpectationFailed)
            {
                refused = true;
            }

            Expect.True(refused, "the same person again is refused");
        }

        /// <summary>Every error and refusal is kept whole, with its time as ToString shows it, and a clear starts the count again.</summary>
        public static void ErrorsKept(FakeWorld world)
        {
            var sim = Simulation.Start(new PlayersBareMap(new PlayersFaulty()));
            Expect.Equal(1, sim.Errors.Count, "the refusal at the start");
            Expect.True(sim.Errors[0].IsRefusal, "is a refusal");
            Expect.Equal("Label.Size", sim.Errors[0].Label, "its label");
            Expect.Equal("set it before adding the label", sim.Errors[0].Message, "its message");
            sim.Run(2.0f);
            Expect.Equal(2, sim.Errors.Count, "and the error of the timer");
            Expect.True(!sim.Errors[1].IsRefusal, "an error");
            Expect.True(sim.Errors[1].Text.Contains("the boss cannot be made"), "keeps its message");
            Expect.Equal(1, sim.Errors.From("Label.").Count, "from a label");
            var text = sim.Errors.ToString();
            Expect.True(text.Contains("2 errors were reported") && text.Contains("the boss cannot be made"), "ToString lists them all");
            sim.Errors.Clear();
            Expect.True(!sim.Errors.Any, "a clear forgets them");
        }

        /// <summary>FailOnError fails the run a report came in, and after a clear fails the next report again, even when fewer have come than before.</summary>
        public static void FailOnError(FakeWorld world)
        {
            var sim = Simulation.Start(new PlayersBareMap(), 1, null, 0, null, new StartOptions { FailOnError = true });
            Game.Instance.After(0.5f, () => Moonwell.Errors.Refuse("Label.Size", "first"));
            Game.Instance.After(0.6f, () => Moonwell.Errors.Refuse("Label.Size", "second"));
            Expect.True(RunFails(sim), "the first report fails the run");
            Expect.Equal(1, sim.Errors.Count, "and is kept");
            sim.Errors.Clear();
            Expect.True(RunFails(sim), "after a clear the next report fails the run again, though as many came before");
            Expect.Equal(1, sim.Errors.Count, "and is the only one kept");
            sim.Errors.Clear();
            Game.Instance.After(0.5f, () => Moonwell.Errors.Refuse("Label.Size", "third"));
            Expect.True(RunFails(sim), "and again");
        }
        private static bool RunFails(Simulation sim)
        {
            try
            {
                sim.Run(1.0f);
                return false;
            }
            catch (ExpectationFailed)
            {
                return true;
            }
        }

        /// <summary>An order on a destructable reaches OnOrdered with it as the target, for the code's own order and for a player's.</summary>
        public static void DestructableTarget(FakeWorld world)
        {
            var sim = Simulation.Start(new PlayersBareMap());
            var watch = new TargetWatch();
            var vein = Destructable.Create(ObjectTypes.FourCC("LTlt"), 100.0f, 0.0f, Game.Instance);
            var hero = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0.0f, 0.0f, Game.Instance);
            hero.Add(watch);
            hero.OrderOn("smart", vein);
            sim.World.PlayerOrdersOn(hero.Handle, "smart", vein.Handle);
            Expect.Equal(2, watch.Targets.Count, "two orders");
            Expect.Same(vein, watch.Targets[0], "the code's order has it as the target");
            Expect.Same(vein, watch.Targets[1], "and a player's");
        }

        /// <summary>The ground of a size the test gives keeps the tile painted on a corner and the blight laid on it, reads the world's own size, and says once when a query is outside it.</summary>
        public static void GroundTilesAndBlight(FakeWorld world)
        {
            var sim = Simulation.Start(new PlayersBareMap(), 1, null, 0, null, new StartOptions { TilesAcross = 4, TilesUp = 3 });
            var bounds = sim.World.WorldBounds();
            Expect.Near(-256.0f, bounds[0], "the left edge");
            Expect.Near(192.0f, bounds[3], "the top edge");
            sim.InstallPathing();
            Expect.True(Terrain.IsInstalled, "the terrain is installed");
            var rock = ObjectTypes.FourCC("Lrok");
            Expect.Equal(0, Terrain.Tile(128.0f, 64.0f), "no tile before");
            Terrain.SetTile(128.0f, 64.0f, rock, 40.0f, Game.Instance);
            Expect.Equal(rock, Terrain.Tile(128.0f, 64.0f), "the painted tile is kept");
            Expect.Equal(0, Terrain.Tile(-128.0f, 64.0f), "and no other");
            Expect.True(!Terrain.IsBlighted(0.0f, 0.0f), "no blight before");
            Terrain.Blight(0.0f, 0.0f, 100.0f, Game.Instance);
            Expect.True(Terrain.IsBlighted(0.0f, 0.0f), "blight laid");
            Expect.True(!Terrain.IsBlighted(200.0f, 150.0f), "and only where it was laid");
            Paths.CanStand(16.0f, 3000.0f, 0.0f);
            Paths.CanStand(16.0f, 4000.0f, 0.0f);
            var lines = 0;
            foreach (var line in sim.World.Printed)
            {
                if (line.Contains("outside the simulated ground"))
                {
                    lines++;
                }
            }

            Expect.Equal(1, lines, "a query outside is said once");
        }

        /// <summary>A round blight takes whole tiles of 128 in the game's steps: 4 tiles up to radius 190, then 22 (the corner two to the right left out), 52, 80, 120, 156, 208 and 256 as the radius rounded to 128 grows from 2 to 8; the nearest corner's half rounds away from 0, and a cleanse of the same radius takes them off.</summary>
        public static void RoundBlightIsASquareOfTiles(FakeWorld world)
        {
            var sim = Simulation.Start(new PlayersBareMap(), 1, null, 0, null, new StartOptions { TilesAcross = 40, TilesUp = 40 });
            sim.InstallPathing();
            var radii = new[] { 16.0f, 100.0f, 160.0f, 190.0f, 192.0f, 300.0f, 320.0f, 400.0f, 450.0f, 500.0f, 600.0f, 800.0f, 900.0f, 1000.0f };
            var tiles = new[] { 4, 4, 4, 4, 22, 22, 52, 52, 80, 80, 120, 156, 208, 256 };
            for (var i = 0; i < radii.Length; i++)
            {
                // Round the centre (100, 40), the nearest corner (128, 0), and as the same shape for a centre on the corner and off both.
                Terrain.Blight(100.0f, 40.0f, radii[i], Game.Instance);
                Expect.Equal(tiles[i], BlightedTiles(), "tiles at radius " + radii[i]);
                Expect.True(Terrain.IsBlighted(100.0f, 40.0f), "holds the place at radius " + radii[i]);
                Terrain.Cleanse(100.0f, 40.0f, radii[i], Game.Instance);
                Expect.Equal(0, BlightedTiles(), "none left after a cleanse at radius " + radii[i]);
                Terrain.Blight(128.0f, 0.0f, radii[i], Game.Instance);
                Expect.Equal(tiles[i], BlightedTiles(), "tiles round a corner at radius " + radii[i]);
                Terrain.Cleanse(128.0f, 0.0f, radii[i], Game.Instance);
                Expect.Equal(0, BlightedTiles(), "none left after a cleanse round a corner at radius " + radii[i]);
            }

            // The square of the smallest: 256 across round the nearest corner (128, 0), and no more.
            Terrain.Blight(100.0f, 40.0f, 100.0f, Game.Instance);
            Expect.True(Terrain.IsBlighted(1.0f, -127.0f) && Terrain.IsBlighted(255.0f, 127.0f), "the square round the nearest corner");
            Expect.True(!Terrain.IsBlighted(-1.0f, 0.0f) && !Terrain.IsBlighted(257.0f, 0.0f), "not beyond its sides");
            Expect.True(!Terrain.IsBlighted(128.0f, -129.0f) && !Terrain.IsBlighted(128.0f, 129.0f), "nor above or below");
            Terrain.Cleanse(100.0f, 40.0f, 100.0f, Game.Instance);

            // At radius 200 the corner two tiles to the right of the centre's is missing, and the one two to the left is not.
            Terrain.Blight(0.0f, 0.0f, 200.0f, Game.Instance);
            Expect.True(!Terrain.IsBlighted(300.0f, 64.0f) && !Terrain.IsBlighted(300.0f, -64.0f), "the hole two tiles to the right");
            Expect.True(Terrain.IsBlighted(-300.0f, 64.0f) && Terrain.IsBlighted(-300.0f, -64.0f), "none to the left");
            Expect.True(Terrain.IsBlighted(64.0f, 300.0f) && Terrain.IsBlighted(64.0f, -300.0f), "none above or below");
            Terrain.Cleanse(0.0f, 0.0f, 200.0f, Game.Instance);

            // A half rounds away from 0: (-64, -64) takes the corner (-128, -128), and (64, 64) takes (128, 128).
            Terrain.Blight(-64.0f, -64.0f, 100.0f, Game.Instance);
            Expect.True(Terrain.IsBlighted(-250.0f, -250.0f) && !Terrain.IsBlighted(10.0f, 10.0f), "a negative half rounds to the corner further out");
            Terrain.Cleanse(-64.0f, -64.0f, 100.0f, Game.Instance);
            Expect.True(!Terrain.IsBlighted(-250.0f, -250.0f), "taken off");
            Terrain.Blight(64.0f, 64.0f, 100.0f, Game.Instance);
            Expect.True(Terrain.IsBlighted(250.0f, 250.0f) && !Terrain.IsBlighted(-10.0f, -10.0f), "a positive half rounds to the corner further out");
            Terrain.Cleanse(64.0f, 64.0f, 100.0f, Game.Instance);
            Expect.Equal(0, BlightedTiles(), "none left");
        }

        /// <summary>The tiles of 128 whose centre reads blighted, over the ground's 5,120 square.</summary>
        private static int BlightedTiles()
        {
            var count = 0;
            for (var column = -20; column < 20; column++)
            {
                for (var row = -20; row < 20; row++)
                {
                    if (Terrain.IsBlighted(column * 128.0f + 64.0f, row * 128.0f + 64.0f))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>The ground of the option's size, kept open with OpenGround (the same ground a map with no pathing from a build has), takes a block, water and a clear: Clear leaves the cells walkable, buildable, flyable and dry again.</summary>
        public static void GroundClearAndOpenGround(FakeWorld world)
        {
            var sim = Simulation.Start(new PlayersBareMap(), 1, null, 0, null, new StartOptions { TilesAcross = 4, TilesUp = 3, OpenGround = true });
            var ground = sim.InstallPathing();
            Expect.True(Terrain.IsWalkable(-250.0f, 0.0f) && Terrain.IsBuildable(-250.0f, 0.0f) && Terrain.IsFlyable(-250.0f, 0.0f) && !Terrain.IsWater(-250.0f, 0.0f), "open to begin with");
            ground.Block(-256.0f, -64.0f, -200.0f, 64.0f);
            Expect.True(!Terrain.IsWalkable(-250.0f, 0.0f) && !Terrain.IsBuildable(-250.0f, 0.0f) && Terrain.IsFlyable(-250.0f, 0.0f), "blocked for walking and building");
            ground.Water(100.0f, 100.0f, 130.0f, 130.0f);
            Expect.True(Terrain.IsWater(110.0f, 110.0f) && !Terrain.IsWalkable(110.0f, 110.0f), "water");
            ground.Clear(-256.0f, -192.0f, 256.0f, 192.0f);
            Expect.True(Terrain.IsWalkable(-250.0f, 0.0f) && Terrain.IsBuildable(-250.0f, 0.0f) && Terrain.IsFlyable(-250.0f, 0.0f) && !Terrain.IsWater(-250.0f, 0.0f), "cleared");
            Expect.True(Terrain.IsWalkable(110.0f, 110.0f) && !Terrain.IsWater(110.0f, 110.0f), "the water cleared");
        }

        /// <summary>A neutral player's slot reads Neutral and Empty, in no list of the playing, also when the test lists it; a person People leaves out keeps the controller User and reads Empty; every listed person plays with no option (seen 12-15).</summary>
        public static void EmptySlotsKeepTheirController(FakeWorld world)
        {
            Simulation.Start(new PlayersCoopMap(), 1, null, 0, null, null);
            Expect.Equal(3, Player.Users.Count, "every listed person plays with no option");
            var own = new List<Slot> { new Slot(0, new Team("A"), Controller.User), new Slot(1, new Team("B"), Controller.User), new Slot(5, new Team("C"), Controller.Neutral) };
            Simulation.Start(new PlayersBareMap(), 1, null, 0, null, new StartOptions { Slots = own });
            Expect.Equal(2, Player.Users.Count, "two persons");
            Expect.True(Player.Get(5).Controller == Controller.Neutral && Player.Get(5).SlotState == SlotState.Empty, "the neutral slot reads Neutral and Empty");
            Expect.True(Player.Playing.Count == 2, "and is not playing");
            Simulation.Start(new PlayersCoopMap(), 1, null, 0, null, new StartOptions { People = 1 });
            Expect.Equal(1, Player.Users.Count, "People = 1 seats one person");
            Expect.True(Player.Get(1).Controller == Controller.User && Player.Get(1).SlotState == SlotState.Empty, "a person left out reads User and Empty");
            Expect.True(Player.Get(3).Controller == Controller.User && Player.Get(3).SlotState == SlotState.Empty, "the last too");
            Expect.True(Player.Get(2).SlotState == SlotState.Playing, "a computer plays");
        }
    }
}
