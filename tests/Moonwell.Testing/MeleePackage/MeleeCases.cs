using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>A map of two players, a person of the Humans and a computer of the Orcs, a long way apart.</summary>
    public sealed class MeleeMap : Map
    {
        /// <summary>Makes the map.</summary>
        public MeleeMap()
        {
            Slots.Add(
                new Slot(0, new Team("West"), Controller.User, Race.Human) { Start = new StartLocation(-2000.0f, 0.0f) },
                new Slot(1, new Team("East"), Controller.Computer, Race.Orc) { Start = new StartLocation(2000.0f, 0.0f) });
        }
    }

    /// <summary>A map of two teams of two, who win together.</summary>
    public sealed class MeleeTeamsMap : Map
    {
        /// <summary>Makes the map.</summary>
        public MeleeTeamsMap()
        {
            var west = new Team("West") { AlliedVictory = true };
            var east = new Team("East") { AlliedVictory = true };
            Slots.Add(
                new Slot(0, west, Controller.User, Race.Human) { Start = new StartLocation(-2000.0f, 500.0f) },
                new Slot(1, west, Controller.User, Race.Orc) { Start = new StartLocation(-2000.0f, -500.0f) },
                new Slot(2, east, Controller.User, Race.Undead) { Start = new StartLocation(2000.0f, 500.0f) },
                new Slot(3, east, Controller.Computer, Race.NightElf) { Start = new StartLocation(2000.0f, -500.0f) });
        }
    }

    /// <summary>A map of two teams of two, one of two people and one of two computers, who win together.</summary>
    public sealed class MeleeComputersMap : Map
    {
        /// <summary>Makes the map.</summary>
        public MeleeComputersMap()
        {
            var west = new Team("West") { AlliedVictory = true };
            var east = new Team("East") { AlliedVictory = true };
            Slots.Add(
                new Slot(0, west, Controller.User, Race.Human) { Start = new StartLocation(-2000.0f, 500.0f) },
                new Slot(1, west, Controller.User, Race.Orc) { Start = new StartLocation(-2000.0f, -500.0f) },
                new Slot(2, east, Controller.Computer, Race.Undead) { Start = new StartLocation(2000.0f, 500.0f) },
                new Slot(3, east, Controller.Computer, Race.NightElf) { Start = new StartLocation(2000.0f, -500.0f) });
        }
    }

    /// <summary>A map of one person alone.</summary>
    public sealed class MeleeLoneMap : Map
    {
        /// <summary>Makes the map.</summary>
        public MeleeLoneMap()
        {
            Slots.Add(new Slot(0, new Team("West"), Controller.User, Race.Human) { Start = new StartLocation(-2000.0f, 0.0f) });
        }
    }

    /// <summary>A start that gives the Night Elf computer no race, so no start.</summary>
    public sealed class NoElfStart : MeleeStart
    {
        /// <summary>The lobby's race, but none for the Night Elves.</summary>
        protected override MeleeRace? RaceOf(Player player)
        {
            return player.Race == Race.NightElf ? null : base.RaceOf(player);
        }
    }

    /// <summary>A map component that counts the units sold.</summary>
    public sealed class SaleWatcher : GameComponent
    {
        /// <summary>How many sales it heard.</summary>
        public int Heard { get; set; }

        /// <summary>Counts the sale.</summary>
        public override void OnUnitSold(Unit soldUnit, Unit sellingShop, Unit buyingUnit)
        {
            Heard++;
        }
    }

    /// <summary>A race of the map's own, with a start that is not the game's.</summary>
    public sealed class OwnRaceStart : MeleeStart
    {
        /// <summary>The race of the map's own for the Orc slot, the lobby's for the rest.</summary>
        protected override MeleeRace? RaceOf(Player player)
        {
            if (player.Race == Race.Orc)
            {
                return new MeleeRace
                {
                    Hall = ObjectTypes.FourCC("h0hl"),
                    Worker = ObjectTypes.FourCC("h0wk"),
                    Workers = 2,
                    Others = new[] { ObjectTypes.FourCC("h0dg") },
                    Heroes = new[] { ObjectTypes.FourCC("H0hr") },
                    Ai = "own.ai",
                    CrippledWarning = "Raise a hall",
                };
            }

            return base.RaceOf(player);
        }
    }

    /// <summary>Cases for the melee start and victory (since 0.63.0), on .NET and in Lua.</summary>
    public static class MeleeCases
    {
        private static int Id(string code) => ObjectTypes.FourCC(code);

        /// <summary>The world of the melee cases: the map's two players, and what each type is.</summary>
        private static Simulation Start(Map map)
        {
            var sim = Simulation.Start(map, components: new List<GameComponent>());
            foreach (var hall in new[] { "htow", "hkee", "hcas", "ogre", "ostr", "ofrt", "unpl", "unp1", "unp2", "etol", "etoa", "etoe", "h0hl" })
            {
                sim.SetNumbers(Id(hall), new UnitNumbers { Life = 1000.0f, Kinds = new[] { UnitKind.Structure, UnitKind.TownHall } });
            }

            foreach (var building in new[] { "hbar", "ngol", "egol", "ugol", "ohun", "hhou" })
            {
                sim.SetNumbers(Id(building), new UnitNumbers { Life = 500.0f, Kinds = new[] { UnitKind.Structure } });
            }

            foreach (var other in new[] { "hpea", "opeo", "uaco", "ugho", "ewsp", "h0wk", "h0dg", "nshe", "stwp" })
            {
                sim.SetNumbers(Id(other), new UnitNumbers { Life = 100.0f, MoveSpeed = 220.0f });
            }

            return sim;
        }

        // The start of the game, as the game starts a melee map: run once, on the map's two players.
        private static MeleeStart Begin(Simulation sim, MeleeStart? start = null)
        {
            var made = start ?? new MeleeStart();
            Game.Instance.Add(made);
            made.OnGameStart();
            return made;
        }

        private static MeleeVictory Judge()
        {
            var victory = new MeleeVictory();
            Game.Instance.Add(victory);
            victory.OnGameStart();
            return victory;
        }

        private static Unit? Find(Player player, string code)
        {
            var units = player.Units;
            for (var i = 0; i < units.Count; i++)
            {
                if (units[i].TypeId == Id(code))
                {
                    return units[i];
                }
            }

            return null;
        }

        private static int Count(Player player, string code)
        {
            var count = 0;
            var units = player.Units;
            for (var i = 0; i < units.Count; i++)
            {
                if (units[i].TypeId == Id(code))
                {
                    count++;
                }
            }

            return count;
        }

        private static string Where(Player player, string code)
        {
            var found = new List<string>();
            var units = player.Units;
            for (var i = 0; i < units.Count; i++)
            {
                if (units[i].TypeId == Id(code))
                {
                    found.Add(((int)System.Math.Round(units[i].X)) + " " + ((int)System.Math.Round(units[i].Y)));
                }
            }

            found.Sort(string.CompareOrdinal);
            return string.Join(",", found);
        }

        /// <summary>With no mine near, the Humans and the Orcs start as the game's start does: the hall at the place, five workers in a row 224 south, a token, 500 and 150, and the limits.</summary>
        public static void StartsWithNoMine(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            Begin(sim);
            var human = Player.One;
            var orc = Player.Two;
            Expect.Equal("-2000 0", Where(human, "htow"), "the hall at the start place");
            Expect.Equal("-1872 -224,-1936 -224,-2000 -224,-2064 -224,-2128 -224", Where(human, "hpea"), "five Peasants in a row 224 south");
            Expect.Equal("2000 0", Where(orc, "ogre"), "the Great Hall");
            Expect.Equal("1872 -224,1936 -224,2000 -224,2064 -224,2128 -224", Where(orc, "opeo"), "five Peons");
            Expect.Equal(500, human.Gold, "gold");
            Expect.Equal(150, human.Lumber, "lumber");
            Expect.Equal(1, human.HeroTokens, "a hero token");
            Expect.Equal(3, human.MaxHeroes, "three heroes");
            Expect.Equal(1, human.MaxAllowed(Id("Hamg")), "one Archmage");
            Expect.Equal(1, orc.MaxAllowed(Id("Nbrn")), "one of a tavern hero");
            Expect.Near(8.0f, Game.TimeOfDay, "eight o'clock");
            Expect.True(Find(human, "htow")!.HasAbility(Id("Amic")), "the Town Hall has the Call to Arms");
            Expect.True(!Find(orc, "ogre")!.HasAbility(Id("Amic")), "the Great Hall has not");
            Expect.Equal("ai 1 orc.ai", string.Join(",", sim.World.MeleeLog), "the computer's script");
        }

        /// <summary>The Undead without a mine have three Acolytes and a Ghoul in the row, blight 768 round the start place, and the Night Elves five Wisps with the Tree of Life at the place.</summary>
        public static void UndeadAndElvesWithNoMine(FakeWorld world)
        {
            var sim = Start(new MeleeTeamsMap());
            Begin(sim);
            var undead = Player.Three;
            var elf = Player.Four;
            Expect.Equal("2000 500", Where(undead, "unpl"), "the Necropolis");
            Expect.Equal(3, Count(undead, "uaco"), "the Acolytes");
            Expect.Equal("2096 276", Where(undead, "ugho"), "the Ghoul at the end of the row");
            Expect.Equal(1, Count(elf, "etol"), "the Tree of Life");
            Expect.Equal("2000 -500", Where(elf, "etol"), "at the start place");
            Expect.Equal(5, Count(elf, "ewsp"), "five Wisps");
            Expect.Equal("blight 2 2000 500 768", sim.World.MeleeLog[0], "the blight");
            Expect.Equal("ai 3 elf.ai", sim.World.MeleeLog[1], "the Night Elf computer's script");
        }

        /// <summary>A mine near: the workers stand 320 from it toward the hall (the game's own numbers, seen with a mine 640 and 256 from the place), and the hall stays at the place.</summary>
        public static void StartsByAMine(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            Unit.Create(Id("ngol"), Player.NeutralPassive, -1360.0f, 256.0f, Game.Instance).Resources = 12500;
            Begin(sim);
            var human = Player.One;
            Expect.Equal("-2000 0", Where(human, "htow"), "the hall at the place");
            var wants = new List<string> { "-1657 201", "-1593 147", "-1721 147", "-1619 73", "-1696 73" };
            var found = Where(human, "hpea").Split(',');
            Expect.Equal(5, found.Length, "five Peasants");
            var have = new List<string>(found);
            for (var i = 0; i < wants.Count; i++)
            {
                var want = wants[i].Split(' ');
                var close = false;
                for (var j = 0; j < have.Count && !close; j++)
                {
                    var at = have[j].Split(' ');
                    close = System.Math.Abs(int.Parse(at[0]) - int.Parse(want[0])) <= 2 && System.Math.Abs(int.Parse(at[1]) - int.Parse(want[1])) <= 2;
                }

                Expect.True(close, "a Peasant near " + wants[i] + " among " + Where(human, "hpea"));
            }
        }

        /// <summary>The Undead by a mine replace it with a haunted one of the same gold and put the blight round their workers; the Ghoul stands 288 from the hall toward the mine and is let go from its post.</summary>
        public static void UndeadByAMine(FakeWorld world)
        {
            var sim = Start(new MeleeTeamsMap());
            Unit.Create(Id("ngol"), Player.NeutralPassive, 2640.0f, 756.0f, Game.Instance).Resources = 7000;
            Begin(sim);
            var undead = Player.Three;
            Expect.Equal(0, Count(Player.NeutralPassive, "ngol"), "the mine is gone");
            var haunted = Find(undead, "ugol");
            Expect.True(haunted != null, "a haunted mine of the Undead");
            Expect.Equal(7000, haunted!.Resources, "with the same gold");
            Expect.Equal("2640 756", ((int)haunted.X) + " " + ((int)haunted.Y), "in the same place");
            Expect.Equal(1, Count(undead, "ugho"), "a Ghoul");
            var ghoul = Find(undead, "ugho")!;
            Expect.True(System.Math.Abs(ghoul.X - 2267.4f) < 0.5f, "the Ghoul's x " + ghoul.X);
            Expect.True(System.Math.Abs(ghoul.Y - 607.0f) < 0.5f, "the Ghoul's y " + ghoul.Y);
            Expect.Equal("blight 2 2343 637 768", sim.World.MeleeLog[0], "the blight round the workers");
        }

        /// <summary>Each step turns off: nothing is set, cleared or made, and a limit the map set lower stays.</summary>
        public static void StepsTurnOff(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            var neutral = Unit.Create(Id("nshe"), Player.NeutralPassive, -1500.0f, 0.0f, Game.Instance);
            Player.One.MaxHeroes = 2;
            Player.One.SetMaxAllowed(Id("Hamg"), 0);
            Begin(sim, new MeleeStart { TimeOfDay = null, HeroLimit = null, HeroTypeLimit = null, Gold = null, Lumber = null, ClearRadius = null, Units = false, Computers = false });
            Expect.Equal(0, Player.One.Gold, "no gold");
            Expect.Equal(0, Player.One.Units.Count, "no units");
            Expect.Equal(0, Player.One.HeroTokens, "no token");
            Expect.Equal(2, Player.One.MaxHeroes, "the limit as it was");
            Expect.True(!neutral.IsGone, "the critter stays");
            Expect.Equal(0, sim.World.MeleeLog.Count, "nothing asked of the game");
            var other = new MeleeStart();
            Game.Instance.Add(other);
            Player.One.SetMaxAllowed(Id("Hamg"), 0);
            other.OnGameStart();
            Expect.Equal(0, Player.One.MaxAllowed(Id("Hamg")), "a limit the map set lower stays");
            Expect.True(neutral.IsGone, "the critter within 1500 of a start is removed");
        }

        /// <summary>The map's own race starts as it says: its hall, two workers and the others beside them, a script, and the game's own for the rest.</summary>
        public static void StartsARaceOfItsOwn(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            Begin(sim, new OwnRaceStart());
            Expect.Equal("2000 0", Where(Player.Two, "h0hl"), "the own hall");
            Expect.Equal("1936 -224,2000 -224", Where(Player.Two, "h0wk"), "two workers in a row with the others");
            Expect.Equal("2064 -224", Where(Player.Two, "h0dg"), "and the other");
            Expect.Equal("ai 1 own.ai,release h0dg", string.Join(",", sim.World.MeleeLog), "its script, and the other let go from its post");
            Expect.Equal("-2000 0", Where(Player.One, "htow"), "the Humans as the game has them");
            Expect.Equal(1, Player.Two.MaxAllowed(Id("H0hr")), "its hero is limited to one");
        }

        /// <summary>The first trained hero gets a Scroll of Town Portal and the second does not.</summary>
        public static void GivesOneTownPortal(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            var start = Begin(sim);
            var altar = Unit.Create(Id("hbar"), Player.One, 0.0f, 0.0f, Game.Instance);
            var first = Unit.Create(Id("Hamg"), Player.One, 10.0f, 0.0f, Game.Instance);
            var second = Unit.Create(Id("Hpal"), Player.One, 20.0f, 0.0f, Game.Instance);
            start.OnTrained(altar, first);
            start.OnTrained(altar, second);
            Expect.True(first.ItemIn(0) != null, "the first has one");
            Expect.True(second.ItemIn(0) == null, "the second has none");
        }

        /// <summary>A whole short game: a start, a few minutes, a hall lost, crippled, a hall again, the last building lost, and the win.</summary>
        public static void PlaysAWholeGame(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            sim.World.RunProduction = true;
            sim.SetProduction(Id("hpea"), new ProductionNumbers { GoldCost = 75, BuildTime = 15, Food = 1, Builds = new[] { Id("hbar"), Id("htow") }, Race = BuilderRace.Human });
            sim.SetProduction(Id("hbar"), new ProductionNumbers { GoldCost = 160, LumberCost = 60, BuildTime = 20 });
            sim.SetProduction(Id("htow"), new ProductionNumbers { GoldCost = 385, LumberCost = 205, BuildTime = 30, FoodMade = 12 });
            Begin(sim);
            Judge();
            var west = Player.One;
            var east = Player.Two;
            west.FoodCap = 20;
            sim.Run(5.0f);
            west.Gold = 2000;
            west.Lumber = 1000;
            var peasant = Find(west, "hpea")!;
            Expect.True(peasant.Build(Id("hbar"), -1700.0f, 500.0f), "a barracks");
            sim.Run(60.0f);
            Expect.Equal(1, Count(west, "hbar"), "it stands");
            Expect.True(!west.HasLost && !east.HasWon, "nothing decided");
            Find(west, "htow")!.Kill();
            Expect.True(!west.HasLost, "a barracks is left: not lost");
            Expect.Equal(0, CountLog(sim.World, "expose 0 to 1 on"), "not yet shown to anyone");
            sim.Run(60.0f);
            Expect.True(peasant.Build(Id("htow"), -1700.0f, -500.0f), "a new hall");
            sim.Run(5.0f);
            Expect.Equal(1, CountLog(sim.World, "expose 0 to 1 off"), "a hall again: not crippled");
            sim.Run(100.0f);
            Expect.Equal(0, CountLog(sim.World, "expose 0 to 1 on"), "built again before the 120 s: never shown");
            Expect.True(!west.HasLost, "still playing");
            var halls = west.Units;
            for (var i = 0; i < halls.Count; i++)
            {
                if (halls[i].IsStructure)
                {
                    halls[i].Kill();
                }
            }

            Expect.True(west.HasLost, "the last building lost");
            Expect.True(east.HasWon, "the computer wins");
        }

        /// <summary>A player with buildings and no hall is shown to its enemies after 120 s, and not before; a hall again hides it.</summary>
        public static void CrippledIsRevealed(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            Begin(sim);
            Judge();
            var west = Player.One;
            Unit.Create(Id("hbar"), west, 0.0f, 0.0f, Game.Instance);
            Find(west, "htow")!.Kill();
            sim.Run(119.0f);
            Expect.Equal(0, CountLog(sim.World, "expose 0 to 1 on"), "not at 119 s");
            sim.Run(2.0f);
            Expect.Equal(1, CountLog(sim.World, "expose 0 to 1 on"), "at 120 s");
            Unit.Create(Id("htow"), west, 100.0f, 0.0f, Game.Instance);
            Find(west, "hbar")!.Kill();
            Expect.Equal(1, CountLog(sim.World, "expose 0 to 1 off"), "hidden again");
            Expect.True(!west.HasLost, "a hall is a building");
        }

        private static int CountLog(FakeWorld world, string line)
        {
            var count = 0;
            for (var i = 0; i < world.MeleeLog.Count; i++)
            {
                if (world.MeleeLog[i] == line)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>A building cancelled or given away is counted: the owner loses with its last building.</summary>
        public static void LastBuildingGivenAway(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            Begin(sim);
            Judge();
            var hall = Find(Player.One, "htow")!;
            hall.Owner = Player.Two;
            Expect.True(Player.One.HasLost, "no building left");
            Expect.True(Player.Two.HasWon, "the other wins");

        }

        /// <summary>A computer that loses its buildings loses, and the person wins.</summary>
        public static void ComputerLoses(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            Begin(sim);
            Judge();
            Find(Player.Two, "ogre")!.Kill();
            Expect.True(Player.Two.HasLost, "the computer is out");
            Expect.True(Player.One.HasWon, "the person wins");
        }

        /// <summary>Two teams of two: one player of a team out of buildings does not lose it; the whole team does, and the other team's two players win together.</summary>
        public static void TeamsWinTogether(FakeWorld world)
        {
            var sim = Start(new MeleeTeamsMap());
            Begin(sim);
            Judge();
            Find(Player.One, "htow")!.Kill();
            Expect.True(!Player.One.HasLost, "the ally still has buildings");
            Find(Player.Two, "ogre")!.Kill();
            Expect.True(Player.One.HasLost && Player.Two.HasLost, "the whole team is out");
            Expect.True(Player.Three.HasWon && Player.Four.HasWon, "the other team wins together");
        }

        /// <summary>A hero hired at a tavern gets the scroll as a trained one does, and the count of heroes that get one is shared by both.</summary>
        public static void HiredHeroGetsTheScroll(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            var start = Begin(sim);
            var tavern = Unit.Create(Id("hbar"), Player.One, 0.0f, 0.0f, Game.Instance);
            var hired = Unit.Create(Id("Hamg"), Player.One, 10.0f, 0.0f, Game.Instance);
            var trained = Unit.Create(Id("Hpal"), Player.One, 20.0f, 0.0f, Game.Instance);
            start.OnUnitSold(hired, tavern, hired);
            start.OnTrained(tavern, trained);
            Expect.True(hired.ItemIn(0) != null, "the hired hero has one");
            Expect.True(trained.ItemIn(0) == null, "the one count is used");
        }

        /// <summary>A map's component hears a unit sold at any shop, as it hears an item sold.</summary>
        public static void SoldUnitIsHeard(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            var watcher = new SaleWatcher();
            Game.Instance.Add(watcher);
            var shop = Unit.Create(Id("hhou"), Player.One, 0.0f, 0.0f, Game.Instance);
            Unit.Create(Id("Hamg"), Player.One, 50.0f, 0.0f, Game.Instance);
            var mercenary = Id("hfoo");
            sim.World.SetSold(shop.Handle, mercenary, 1, isUnit: true);
            sim.World.SetCost(mercenary, 10);
            Player.One.Gold = 100;
            Expect.True(shop.Sell(mercenary, Player.One), "sold");
            Expect.Equal(1, watcher.Heard, "the map heard it");
        }

        /// <summary>An observer gets no start, no defeat and no say in who is left.</summary>
        public static void ObserverIsLeftOut(FakeWorld world)
        {
            var sim = Start(new MeleeTeamsMap());
            sim.World.SetObserver(3, true);
            Begin(sim);
            Judge();
            Expect.Equal(0, Player.Four.Units.Count, "no start for the observer");
            Find(Player.Three, "unpl")!.Kill();
            Expect.True(Player.Three.HasLost, "the last player of the other team is out");
            Expect.True(Player.One.HasWon && Player.Two.HasWon, "the team wins with no observer in the way");
            Expect.True(!Player.Four.HasLost && !Player.Four.HasWon, "the observer has no result");
        }
        /// <summary>A person who leaves is out as a loser, and what is left of the game is checked.</summary>
        public static void LeaverIsOut(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            Begin(sim);
            Judge();
            sim.Leave(Player.One);
            Expect.True(Player.Two.HasWon, "the computer is the last");
        }

        // The reported refusals and errors of the game so far: the lines the game's log holds that say a call failed.
        private static int Refusals(FakeWorld world)
        {
            var count = 0;
            for (var i = 0; i < world.Logged.Count; i++)
            {
                if (world.Logged[i].Contains("failed"))
                {
                    count++;
                }
            }

            return count;
        }

        private static bool HasResult(Player player)
        {
            return player.HasWon || player.HasLost || player.HasDrawn;
        }

        // Both components added in the order given, then started in it, as the game starts the map's components.
        private static void StartBoth(MeleeStart start, MeleeVictory victory, bool victoryFirst)
        {
            if (victoryFirst)
            {
                Game.Instance.Add(victory);
                Game.Instance.Add(start);
                victory.OnGameStart();
                start.OnGameStart();
            }
            else
            {
                Game.Instance.Add(start);
                Game.Instance.Add(victory);
                start.OnGameStart();
                victory.OnGameStart();
            }
        }

        private static void ComputersAllied(bool victoryFirst)
        {
            var sim = Start(new MeleeComputersMap());
            StartBoth(new MeleeStart(), new MeleeVictory(), victoryFirst);
            Expect.Equal(0, Refusals(sim.World), "no refusal reported at the start");
            for (var slot = 0; slot < 4; slot++)
            {
                Expect.True(!HasResult(Player.Get(slot)), "nobody has a result at the start, slot " + slot);
            }

            sim.Run(3.0f);
            Expect.Equal(0, Refusals(sim.World), "no refusal reported by the check two seconds in");
            for (var slot = 0; slot < 4; slot++)
            {
                Expect.True(!HasResult(Player.Get(slot)), "the game goes on, slot " + slot);
            }

            Find(Player.Three, "unpl")!.Kill();
            Expect.True(!Player.Three.HasLost, "the ally still has buildings");
            Find(Player.Four, "etol")!.Kill();
            Expect.True(Player.Three.HasLost && Player.Four.HasLost, "both computers lose");
            Expect.True(Player.One.HasWon && Player.Two.HasWon, "the other team wins");
            Expect.Equal(0, Refusals(sim.World), "no refusal reported at the end");
        }

        /// <summary>Two computers on one team, the start before the victory: the alliance the start gives them is no check, nobody loses at the start, and the game ends when their buildings are gone.</summary>
        public static void ComputersAlliedAtStart(FakeWorld world)
        {
            ComputersAllied(false);
        }

        /// <summary>The same with the victory added before the start.</summary>
        public static void ComputersAlliedVictoryFirst(FakeWorld world)
        {
            ComputersAllied(true);
        }

        /// <summary>What happens before the victory has read who plays does nothing: a building lost, a building given away and a player who leaves are all met by the check two seconds in, and the leaver is not counted as playing.</summary>
        public static void ReactionsBeforeItsStartDoNothing(FakeWorld world)
        {
            var sim = Start(new MeleeComputersMap());
            var start = new MeleeStart();
            var victory = new MeleeVictory();
            Game.Instance.Add(start);
            Game.Instance.Add(victory);
            start.OnGameStart();
            Find(Player.Four, "etol")!.Kill();
            Find(Player.Three, "unpl")!.Owner = Player.One;
            sim.Leave(Player.Two);
            Expect.Equal(0, Refusals(sim.World), "no refusal reported");
            for (var slot = 0; slot < 4; slot++)
            {
                Expect.True(!HasResult(Player.Get(slot)), "no result before it started, slot " + slot);
            }

            victory.OnGameStart();
            sim.Run(3.0f);
            Expect.Equal(0, Refusals(sim.World), "no refusal reported by the check two seconds in");
            Expect.True(Player.Three.HasLost && Player.Four.HasLost, "the computers had nothing left of their own");
            Expect.True(Player.One.HasWon, "the person who stayed wins");
            Expect.True(!HasResult(Player.Two), "the leaver has no result of its own");
        }

        /// <summary>A computer taken out of the game while it plays is not made to lose, and the rest goes on.</summary>
        public static void RemovedSlotIsNotMadeToLose(FakeWorld world)
        {
            var sim = Start(new MeleeComputersMap());
            StartBoth(new MeleeStart(), new MeleeVictory(), false);
            sim.World.SetSlot(3, SlotState.Left, Controller.Computer);
            Find(Player.Four, "etol")!.Kill();
            Expect.Equal(0, Refusals(sim.World), "no refusal reported");
            Expect.True(!Player.Four.HasLost, "no result for a slot that is not in the game");
            Expect.True(!HasResult(Player.Three), "its ally plays on");
            Find(Player.Three, "unpl")!.Kill();
            Expect.True(Player.Three.HasLost, "the last computer is out");
            Expect.True(!HasResult(Player.Four), "and the slot that is not in the game has no result");
            Expect.True(Player.One.HasWon && Player.Two.HasWon, "the other team wins");
            Expect.Equal(0, Refusals(sim.World), "no refusal reported at the end");
        }

        /// <summary>A computer whose race gives no start has no building: nothing is refused, its team stays while its ally has one, and goes out with the ally's last.</summary>
        public static void ComputerWithNoStartLoses(FakeWorld world)
        {
            var sim = Start(new MeleeComputersMap());
            StartBoth(new NoElfStart(), new MeleeVictory(), false);
            Expect.Equal(0, Count(Player.Four, "etol"), "no building for it");
            sim.Run(3.0f);
            Expect.Equal(0, Refusals(sim.World), "no refusal reported");
            Expect.True(!HasResult(Player.Four), "its ally has buildings, so the team stays");
            Expect.True(!HasResult(Player.Three) && !HasResult(Player.One), "the rest plays on");
            Find(Player.Three, "unpl")!.Kill();
            Expect.True(Player.Three.HasLost && Player.Four.HasLost, "the team is out with its last building");
            Expect.True(Player.One.HasWon && Player.Two.HasWon, "the other team wins");
        }

        /// <summary>A person who leaves with no ally left hands the buildings to the neutral victim without a refusal, and the other wins.</summary>
        public static void LeaverIsNotRefused(FakeWorld world)
        {
            var sim = Start(new MeleeMap());
            Begin(sim);
            Judge();
            sim.Leave(Player.One);
            Expect.Equal(0, Refusals(sim.World), "no refusal reported");
            Expect.True(Player.Two.HasWon, "the computer is the last");
        }

        /// <summary>One person alone: no check is made, whatever is lost, cancelled or started, and nobody is crippled.</summary>
        public static void LonePlayerIsHeldEveryWay(FakeWorld world)
        {
            var sim = Start(new MeleeLoneMap());
            Begin(sim);
            var victory = Judge();
            var west = Player.One;
            var barracks = Unit.Create(Id("hbar"), west, 0.0f, 0.0f, Game.Instance);
            var printed = sim.World.PrintedTexts.Count;
            Find(west, "htow")!.Kill();
            victory.OnConstructionStarted(barracks);
            victory.OnUnitTypeChanged(barracks, Id("hbar"));
            victory.OnConstructionCancelled(barracks);
            Expect.Equal(printed, sim.World.PrintedTexts.Count, "nobody is warned of a missing hall");
            sim.Run(3.0f);
            Expect.Equal(printed, sim.World.PrintedTexts.Count, "and not by the check two seconds in");
            barracks.Kill();
            Expect.True(!west.HasLost && !west.HasWon, "the lone player has no result");
            sim.Leave(west);
            Expect.Equal(0, Refusals(sim.World), "no refusal reported");
        }
    }
}
