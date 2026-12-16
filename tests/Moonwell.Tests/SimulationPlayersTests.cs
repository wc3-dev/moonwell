namespace Moonwell.Tests
{
    /// <summary>The people a test chooses for a map, the files in front of them, the errors the map reports, and a person who leaves.</summary>
    public class SimulationPlayersTests
    {
        private sealed class Lobby : GameComponent
        {
            public static Lobby? Current;

            public readonly List<string> Left = new List<string>();

            public readonly List<string> Users = new List<string>();

            public readonly Dictionary<int, string?> Read = new Dictionary<int, string?>();

            public Lobby()
            {
                Current = this;
            }

            public override void OnGameStart()
            {
                foreach (var person in Player.Users)
                {
                    var slot = person.Slot;
                    ReadFile(person, "save.txt", text => Read[slot] = text);
                }
            }

            public override void OnLeave(Player leavingPlayer)
            {
                Left.Add(leavingPlayer.Slot + " " + leavingPlayer.SlotState);
                Users.Clear();
                foreach (var person in Player.Users)
                {
                    Users.Add(person.Slot.ToString());
                }
            }
        }

        private sealed class Faulty : GameComponent
        {
            public override void OnGameStart()
            {
                After(1f, () => throw new InvalidOperationException("the boss cannot be made"));
                Errors.Refuse("Label.Size", "set it before adding the label");
            }
        }

        private sealed class CoopMap : Map
        {
            public CoopMap(params GameComponent[] components)
            {
                var blue = new Team("Blue");
                Slots.Add(new Slot(0, blue, Controller.User), new Slot(1, blue, Controller.User), new Slot(2, new Team("Red"), Controller.Computer), new Slot(3, blue, Controller.User));
                foreach (var component in components)
                {
                    Components.Add(component);
                }
            }
        }

        private sealed class BareMap : Map
        {
            public BareMap(params GameComponent[] components)
            {
                foreach (var component in components)
                {
                    Components.Add(component);
                }
            }
        }

        private sealed class OpenMap : Map
        {
            public OpenMap(int count, params StartLocation[] starts)
            {
                Slots.Open(count, starts);
            }
        }

        private static string Persons(Simulation sim)
        {
            return string.Join(",", Player.Users.Select(person => person.Slot));
        }

        /// <summary>People cuts the map's persons to the first n, keeps its computers, and leaves the rest empty.</summary>
        [Fact]
        public void People_cuts_the_maps_persons()
        {
            var sim = Simulation.Start(new CoopMap(new Lobby()), options: new StartOptions { People = 2 });
            Assert.Equal("0,1", Persons(sim));
            Assert.Equal(SlotState.Playing, Player.Get(2).SlotState);
            Assert.Equal(Controller.Computer, Player.Get(2).Controller);
            Assert.Equal(SlotState.Empty, Player.Get(3).SlotState);
            Assert.Throws<ArgumentException>(() => Simulation.Start(new CoopMap(), options: new StartOptions { People = 4 }));
        }

        /// <summary>A map that lists no slots has the people the test gives, in slots 0 up.</summary>
        [Fact]
        public void People_fill_a_map_with_no_slots()
        {
            var sim = Simulation.Start(new BareMap(), options: new StartOptions { People = 3 });
            Assert.Equal("0,1,2", Persons(sim));
            Assert.Equal("0", Persons(Simulation.Start(new BareMap())));
        }

        /// <summary>Slots of the test's own take the map's place.</summary>
        [Fact]
        public void Slots_of_the_tests_own_replace_the_maps()
        {
            var team = new Team("Only");
            var sim = Simulation.Start(new CoopMap(), options: new StartOptions { Slots = new List<Slot> { new Slot(5, team, Controller.User), new Slot(6, team, Controller.User) } });
            Assert.Equal("5,6", Persons(sim));
            Assert.True(Player.Get(5).IsAlly(Player.Get(6)));
        }

        /// <summary>An open lobby starts a person in each of its slots, each alone on a team of their own, so each is an enemy of the others, with the start places the map gave.</summary>
        [Fact]
        public void Open_slots_start_people_who_are_each_on_a_team_of_their_own()
        {
            var sim = Simulation.Start(new OpenMap(4, new StartLocation(-2000, 2000), new StartLocation(2000, 2000)));

            Assert.Equal("0,1,2,3", Persons(sim));
            Assert.Equal(SlotState.Empty, Player.Get(4).SlotState);
            Assert.All(new[] { 0, 1, 2, 3 }, slot => Assert.Equal(Controller.User, Player.Get(slot).Controller));
            Assert.True(Player.One.IsEnemy(Player.Two));
            Assert.True(Player.Three.IsEnemy(Player.Four));
            Assert.NotEqual(Player.One.Team, Player.Two.Team);
            Assert.Equal(-2000f, Player.One.StartX);
            Assert.Equal(2000f, Player.Two.StartX);
        }

        /// <summary>People cuts an open lobby as it cuts the map's persons, and a map with no race given plays Human until a test says other.</summary>
        [Fact]
        public void People_cut_an_open_lobby_and_a_race_is_human_until_the_test_gives_one()
        {
            var sim = Simulation.Start(new OpenMap(4), options: new StartOptions { People = 2 });

            Assert.Equal("0,1", Persons(sim));
            Assert.Equal(SlotState.Empty, Player.Three.SlotState);
            Assert.Equal(Race.Human, Player.One.Race);
        }

        /// <summary>A test says who picked what in the lobby with Slots of its own: a race, a team and a computer for each, in place of the open ones.</summary>
        [Fact]
        public void A_test_gives_the_open_lobbys_races_teams_and_computers_with_slots_of_its_own()
        {
            var allies = new Team("Allies");
            var picked = new List<Slot>
            {
                new Slot(0, allies, Controller.User, Race.Orc),
                new Slot(1, allies, Controller.User, Race.NightElf),
                new Slot(2, new Team("Foes"), Controller.Computer, Race.Undead),
            };

            var sim = Simulation.Start(new OpenMap(4), options: new StartOptions { Slots = picked });

            Assert.Equal("0,1", Persons(sim));
            Assert.Equal(Race.Orc, Player.One.Race);
            Assert.Equal(Race.NightElf, Player.Two.Race);
            Assert.Equal(Race.Undead, Player.Three.Race);
            Assert.Equal(Controller.Computer, Player.Three.Controller);
            Assert.True(Player.One.IsAlly(Player.Two));
            Assert.True(Player.One.IsEnemy(Player.Three));
            Assert.Equal(SlotState.Empty, Player.Four.SlotState);
        }

        /// <summary>The map's other teams are numbered from what its slots name, which an open slot's team, the lobby's, is not part of.</summary>
        [Fact]
        public void Open_slots_name_no_team_of_the_maps()
        {
            var map = new OpenMap(2);
            var team = new Team("Named");
            var sim = Simulation.Start(map, options: new StartOptions { Slots = new List<Slot> { new Slot(0, team, Controller.User) } });

            Assert.Equal(0, team.Number);
        }

        /// <summary>A component made after the map owns the static Current; one given as components: was made before the map's own and loses it.</summary>
        [Fact]
        public void Components_before_the_maps_own_keep_Current()
        {
            Lobby? mine = null;
            var sim = Simulation.Start(new CoopMap(new Lobby()), options: new StartOptions { People = 2, ComponentsBefore = map => new List<GameComponent> { (mine = new Lobby()) } });
            sim.Run(1f);
            Assert.Same(mine, Lobby.Current);
            Assert.Equal(2, mine!.Read.Count);
        }

        /// <summary>Each person's file is read on their machine and answers to every machine: the files given at the start, for each person.</summary>
        [Fact]
        public void Each_person_has_a_file_before_the_start()
        {
            var lobby = new Lobby();
            var files = new Dictionary<int, Dictionary<string, string>>
            {
                [0] = new Dictionary<string, string> { ["save.txt"] = "one" },
                [1] = new Dictionary<string, string> { ["save.txt"] = "two \"quoted\"" },
            };
            var sim = Simulation.Start(new CoopMap(lobby), options: new StartOptions { People = 3, Files = files });
            sim.Run(1f);
            Assert.Equal("one", lobby.Read[0]);
            Assert.Equal("two \"quoted\"", lobby.Read[1]);
            Assert.Null(lobby.Read[3]);
            Assert.Equal("two \"quoted\"", sim.ReadFile(Player.Get(1), "save.txt"));
            Assert.Null(sim.ReadFile(Player.Get(3), "save.txt"));
            Assert.Throws<ArgumentException>(() => Simulation.Start(new CoopMap(), options: new StartOptions { Files = new Dictionary<int, Dictionary<string, string>> { [9] = new Dictionary<string, string>() } }));
        }

        /// <summary>The text of a file the map wrote reads back as written, from the person's own machine.</summary>
        [Fact]
        public void A_written_file_reads_back_as_text()
        {
            var sim = Simulation.Start(new CoopMap(), options: new StartOptions { People = 2 });
            Player.Get(0).Add(new Writer());
            Player.Get(1).Add(new Writer());
            sim.Run(0.1f);
            Assert.Equal("{\"level\":5}", sim.ReadFile(Player.Get(0), "out.txt"));
            // Only a person's own machine writes their file, and this one is player one's.
            Assert.Null(sim.ReadFile(Player.Get(1), "out.txt"));
        }

        private sealed class Writer : PlayerComponent
        {
            protected override void OnAdded()
            {
                PlayerFile.Write(Player, "out.txt", "{\"level\":5}");
            }
        }

        /// <summary>One call makes a person leave: the slot reads Left in OnLeave, the input world lets go, and a request still waiting on them answers null.</summary>
        [Fact]
        public void Leave_does_it_all()
        {
            var lobby = new Lobby();
            var sim = Simulation.Start(new CoopMap(lobby), options: new StartOptions { People = 3 });
            sim.Leave(Player.Get(1));
            Assert.Equal(new[] { "1 Left" }, lobby.Left);
            Assert.Equal(new[] { "0", "3" }, lobby.Users);
            Assert.Equal("0,3", Persons(sim));
            Assert.Throws<ExpectationFailed>(() => sim.Leave(Player.Get(1)));
            Assert.Throws<ExpectationFailed>(() => sim.Leave(Player.Get(2)));
        }

        /// <summary>Every error and refusal is kept whole, and the options make a test fail at once.</summary>
        [Fact]
        public void Errors_are_kept_whole()
        {
            var sim = Simulation.Start(new BareMap(new Faulty()));
            Assert.Equal(1, sim.Errors.Count);
            Assert.True(sim.Errors[0].IsRefusal);
            Assert.Equal("Label.Size", sim.Errors[0].Label);
            Assert.Equal("set it before adding the label", sim.Errors[0].Message);
            sim.Run(2f);
            Assert.Equal(2, sim.Errors.Count);
            Assert.False(sim.Errors[1].IsRefusal);
            Assert.IsType<InvalidOperationException>(sim.Errors[1].Exception);
            Assert.Contains("the boss cannot be made", sim.Errors[1].Text);
            Assert.Single(sim.Errors.From("Label."));
            var failure = Assert.Throws<ExpectationFailed>(() => sim.Errors.ExpectNone());
            Assert.Contains("2 errors were reported", failure.Message);
            sim.Errors.Clear();
            sim.Errors.ExpectNone();
        }

        /// <summary>FailOnError throws from the start, or from the run the report came in, once for each report.</summary>
        [Fact]
        public void FailOnError_fails_at_once()
        {
            var failedStart = Assert.Throws<ExpectationFailed>(() => Simulation.Start(new BareMap(new Faulty()), options: new StartOptions { FailOnError = true }));
            Assert.Contains("set it before adding the label", failedStart.Message);
            var sim = Simulation.Start(new BareMap(new Lobby()), options: new StartOptions { FailOnError = true });
            sim.Run(1f);
            sim.Errors.ExpectNone();
        }
    }
}
