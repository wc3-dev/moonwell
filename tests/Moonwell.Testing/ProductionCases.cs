using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases for a simulation that carries out training and research by its clock (sim.World.RunProduction, since 0.62.0), on .NET and in Lua: what each order costs, when it ends, what it refuses and what a cancel, a death and large steps do.</summary>
    public static class ProductionCases
    {
        private static readonly int BarracksId = ObjectTypes.FourCC("h0pb");
        private static readonly int FootmanId = ObjectTypes.FourCC("h0pf");
        private static readonly int KnightId = ObjectTypes.FourCC("h0pk");
        private static readonly int TowerId = ObjectTypes.FourCC("h0pt");
        private static readonly int AltarId = ObjectTypes.FourCC("h0pa");
        private static readonly int HeroId = ObjectTypes.FourCC("H0ph");
        private static readonly int KeepId = ObjectTypes.FourCC("h0pe");
        private static readonly int SwordsId = ObjectTypes.FourCC("R0pu");

        /// <summary>An upgrade class that logs each level it gives.</summary>
        private sealed class Swords : Upgrade
        {
            public override void OnResearched(Player player, int level)
            {
                TestLog.Lines.Add("level " + level);
            }
        }

        /// <summary>A building class that logs its research reactions.</summary>
        private sealed class Forge : Unit
        {
            public override void OnResearchStarted(Upgrade upgrade)
            {
                TestLog.Lines.Add("research started");
            }

            public override void OnResearchCancelled(Upgrade upgrade)
            {
                TestLog.Lines.Add("research cancelled");
            }

            public override void OnResearchFinished(Upgrade upgrade)
            {
                TestLog.Lines.Add("research finished");
            }
        }

        /// <summary>A map component that logs the game's training reactions and a death with the gold the player had then.</summary>
        private sealed class Watch : GameComponent
        {
            public override void OnTrainStarted(Unit building, int typeId)
            {
                TestLog.Lines.Add("start " + Names.IdText(typeId));
            }

            public override void OnTrainCancelled(Unit building, int typeId)
            {
                TestLog.Lines.Add("cancel " + Names.IdText(typeId));
            }

            public override void OnTrained(Unit building, Unit trained)
            {
                TestLog.Lines.Add("trained " + Names.IdText(trained.TypeId) + " " + Names.IdText(building.TypeId));
            }

            public override void OnUnitDied(Unit unit, Unit? killer)
            {
                TestLog.Lines.Add("died " + unit.Owner.Gold);
            }
        }

        /// <summary>A world with a Barracks that trains Footmen and Knights (a Knight needs a Tower) and researches Swords, an Altar that trains a hero, and the types' numbers.</summary>
        private static Simulation Start(Map? map = null)
        {
            var sim = map == null ? Simulation.Start() : Simulation.Start(map);
            sim.World.RunProduction = true;
            sim.SetProduction(BarracksId, new ProductionNumbers { GoldCost = 160, LumberCost = 60, BuildTime = 60, Trains = new[] { FootmanId, KnightId }, Researches = new[] { SwordsId }, UpgradesTo = new int[0] });
            sim.SetProduction(AltarId, new ProductionNumbers { GoldCost = 180, LumberCost = 50, BuildTime = 60, Trains = new[] { HeroId }, Researches = new int[0], UpgradesTo = new int[0] });
            sim.SetProduction(FootmanId, new ProductionNumbers { GoldCost = 135, LumberCost = 0, BuildTime = 20, Food = 2 });
            sim.SetProduction(KnightId, new ProductionNumbers { GoldCost = 245, LumberCost = 60, BuildTime = 30, Food = 4, Requires = new[] { TowerId } });
            sim.SetProduction(HeroId, new ProductionNumbers { GoldCost = 425, LumberCost = 100, BuildTime = 55, Food = 5 });
            sim.SetProduction(TowerId, new ProductionNumbers { GoldCost = 100, LumberCost = 20, BuildTime = 30 });
            sim.SetProduction(KeepId, new ProductionNumbers { GoldCost = 320, LumberCost = 210, BuildTime = 140 });
            sim.SetUpgrade(SwordsId, new UpgradeNumbers
            {
                Levels = 3,
                Gold = new[] { 100, 175, 250 },
                Lumber = new[] { 50, 175, 300 },
                Time = new[] { 60.0f, 75.0f, 90.0f },
                Requires = new[] { new int[0], new[] { KeepId }, new int[0] },
            });
            ObjectTypes.Upgrade(SwordsId, () => new Swords());
            ObjectTypes.Unit(BarracksId, () => new Forge());
            TestLog.Lines.Clear();
            Game.Instance.Add(new Watch());
            return sim;
        }

        private static Player Rich()
        {
            var player = Player.One;
            player.Gold = 2000;
            player.Lumber = 500;
            player.FoodCap = 20;
            return player;
        }

        /// <summary>Training is off unless the switch is set: the order is answered and nothing is paid or made.</summary>
        public static void OffByDefault(FakeWorld world)
        {
            var sim = Simulation.Start();
            Expect.True(!sim.World.RunProduction, "off");
            var player = Rich();
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(barracks.Train(FootmanId), "answered");
            sim.Run(60.0f);
            Expect.Equal(2000, player.Gold, "nothing paid");
            Expect.Equal(1, sim.Alive(player), "nothing made");
        }

        /// <summary>A training takes its gold, its food and its time: paid at the order inside the call, the unit made after 20 s beside the building, the reactions in order, the order left at "".</summary>
        public static void TrainsByTheClock(FakeWorld world)
        {
            var sim = Start();
            var player = Rich();
            var barracks = Unit.Create(BarracksId, player, 640.0f, -320.0f, Game.Instance);
            Expect.True(barracks.Train(FootmanId), "taken");
            Expect.Equal(1865, player.Gold, "the gold at the order");
            Expect.Equal(2, player.FoodUsed, "the food at the order");
            Expect.Equal(135, player.GoldSpent, "counted as spent");
            Expect.Equal("start h0pf", string.Join(",", TestLog.Lines), "started inside the call");
            Expect.Equal("", barracks.CurrentOrder, "the building reads no order");
            sim.Run(19.98f);
            Expect.Equal(1, sim.Alive(player), "not yet");
            sim.Run(0.02f);
            Expect.Equal(2, sim.Alive(player), "made at 20 s");
            Expect.Equal("start h0pf,trained h0pf h0pb", string.Join(",", TestLog.Lines), "the reactions");
            Expect.Equal(1865, player.Gold, "nothing more paid");
            Expect.Equal(2, player.FoodUsed, "the food stays");
        }

        /// <summary>The order after the first waits its turn: paid at its order, started when the first is done, ready a build time later; the eighth order is refused.</summary>
        public static void QueuesOneAtATime(FakeWorld world)
        {
            var sim = Start();
            var player = Rich();
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(barracks.Train(FootmanId), "first");
            Expect.True(barracks.Train(FootmanId), "second");
            Expect.Equal(1730, player.Gold, "both paid at their orders");
            Expect.Equal(2, player.FoodUsed, "only the first one's food, the second takes it as it starts");
            Expect.Equal("start h0pf", string.Join(",", TestLog.Lines), "only the first has started");
            sim.Run(20.0f);
            Expect.Equal(4, player.FoodUsed, "the second's food");
            Expect.Equal("start h0pf,trained h0pf h0pb,start h0pf", string.Join(",", TestLog.Lines), "the second starts as the first is done");
            Expect.Equal(2, sim.Alive(player), "one made");
            sim.Run(19.98f);
            Expect.Equal(2, sim.Alive(player), "the second not yet");
            sim.Run(0.02f);
            Expect.Equal(3, sim.Alive(player), "the second at 40 s");
            for (var i = 0; i < 7; i++)
            {
                Expect.True(barracks.Train(FootmanId), "queue place " + (i + 1));
            }

            Expect.True(!barracks.Train(FootmanId), "the eighth is refused");
        }

        /// <summary>A cancel takes the last entry and gives back what it cost with the cancel reaction before the gold; one for nothing under way answers true.</summary>
        public static void CancelGivesBack(FakeWorld world)
        {
            var sim = Start();
            var player = Rich();
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(barracks.Cancel(), "idle answers true");
            Expect.Equal(2000, player.Gold, "and changes nothing");
            barracks.Train(FootmanId);
            Unit.Create(TowerId, player, 300.0f, 0.0f, Game.Instance);
            barracks.Train(KnightId);
            Expect.Equal(1620, player.Gold, "both paid");
            Expect.Equal(2, player.FoodUsed, "the Footman's food, the Knight waits for its own");
            Expect.Equal(440, player.Lumber, "the Knight's lumber");
            TestLog.Lines.Clear();
            Expect.True(barracks.Cancel(), "cancel");
            Expect.Equal("cancel h0pk", string.Join(",", TestLog.Lines), "the last entry");
            Expect.Equal(1865, player.Gold, "its gold back");
            Expect.Equal(500, player.Lumber, "its lumber back");
            Expect.Equal(2, player.FoodUsed, "its food back");
            sim.Run(20.0f);
            Expect.Equal(3, sim.Alive(player), "the first still trains");
            Expect.Equal(135, player.GoldSpent, "only the footman is spent");
            barracks.Train(FootmanId);
            barracks.Cancel();
            Expect.Equal(135, player.GoldSpent, "a cancelled one is not spent");
        }

        /// <summary>The game's refusals: a type the building does not train, a missing requirement, too little gold, lumber or food, a tech limit; each takes nothing and answers false.</summary>
        public static void RefusesAsTheGameDoes(FakeWorld world)
        {
            var sim = Start();
            var player = Player.One;
            player.Gold = 300;
            player.Lumber = 50;
            player.FoodCap = 5;
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(!barracks.Train(HeroId), "a type it does not train");
            Expect.True(!barracks.Train(KnightId), "a Knight needs a Tower");
            Unit.Create(TowerId, player, 300.0f, 0.0f, Game.Instance);
            Expect.True(!barracks.Train(KnightId), "not enough lumber");
            player.Lumber = 100;
            Expect.True(barracks.Train(KnightId), "now taken");
            Expect.Equal(55, player.Gold, "paid");
            Expect.Equal(40, player.Lumber, "the lumber");
            Expect.True(!barracks.Train(FootmanId), "no gold for a Footman");
            player.Gold = 500;
            Expect.True(!barracks.Train(KnightId), "no lumber or food for another Knight");
            Expect.Equal(500, player.Gold, "a refusal takes nothing");
            var other = Unit.Create(BarracksId, player, 500.0f, 0.0f, Game.Instance);
            Expect.True(!other.Train(FootmanId), "an idle building refuses a Footman with no food for it");
            Expect.True(barracks.Train(FootmanId), "a Footman behind the Knight is taken, and waits");
            Expect.Equal(4, player.FoodUsed, "only the Knight's food");
            sim.World.SetTechMax(player.Handle, FootmanId, 1);
            player.FoodCap = 20;
            Expect.True(!barracks.Train(FootmanId), "a limit of 1 with one waiting");
        }

        /// <summary>A hero takes a hero token when the player has one and costs no gold; without one it costs its gold, lumber and food.</summary>
        public static void HeroTokens(FakeWorld world)
        {
            var sim = Start();
            var player = Rich();
            player.HeroTokens = 1;
            var altar = Unit.Create(AltarId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(altar.Train(HeroId), "the first hero");
            Expect.Equal(2000, player.Gold, "no gold with a token");
            Expect.Equal(0, player.HeroTokens, "the token");
            Expect.True(altar.Cancel(), "cancel");
            Expect.Equal(1, player.HeroTokens, "the token back");
            Expect.Equal(2000, player.Gold, "no gold back");
            player.HeroTokens = 0;
            Expect.True(altar.Train(HeroId), "with no token");
            Expect.Equal(1575, player.Gold, "its gold");
            Expect.Equal(400, player.Lumber, "its lumber");
            sim.Run(55.0f);
            Expect.Equal(2, sim.Alive(player), "the hero after 55 s");
        }

        /// <summary>A research takes the cost of the level it gains, runs the building's reactions, and ends with the level and the upgrade's OnResearched; a level past the last, a missing requirement and an upgrade the building does not list are refused.</summary>
        public static void ResearchesByLevel(FakeWorld world)
        {
            var sim = Start();
            var player = Rich();
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(barracks.Research<Swords>(), "level 1");
            Expect.Equal(1900, player.Gold, "100 gold");
            Expect.Equal(450, player.Lumber, "50 lumber");
            Expect.Equal("research started", string.Join(",", TestLog.Lines), "started inside the call");
            Expect.True(!barracks.Research<Swords>(), "not twice at once");
            sim.Run(59.98f);
            Expect.Equal(0, player.LevelOf<Swords>(), "not yet");
            sim.Run(0.02f);
            Expect.Equal(1, player.LevelOf<Swords>(), "level 1 at 60 s");
            Expect.Equal("research started,level 1,research finished", string.Join(",", TestLog.Lines), "the level first, then the building");
            Expect.True(!barracks.Research<Swords>(), "level 2 needs a Keep");
            Unit.Create(KeepId, player, 400.0f, 0.0f, Game.Instance);
            Expect.True(barracks.Research<Swords>(), "level 2");
            Expect.Equal(1725, player.Gold, "175 gold");
            Expect.Equal(275, player.Lumber, "175 lumber");
            Expect.True(barracks.Cancel(), "cancel it");
            Expect.Equal(1900, player.Gold, "all of it back");
            Expect.Equal(450, player.Lumber, "lumber back");
            Expect.True(barracks.Research<Swords>(), "again");
            sim.Run(75.0f);
            Expect.Equal(2, player.LevelOf<Swords>(), "level 2");
            player.Gold = 5000;
            Expect.True(!barracks.Research<Swords>(), "level 3 needs nothing here but the lumber of 300");
        }

        /// <summary>A building that is killed gives back its queue before its death event and with no cancel event; one that is removed gives it back too.</summary>
        public static void DeathGivesBack(FakeWorld world)
        {
            var sim = Start();
            var player = Rich();
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            barracks.Train(FootmanId);
            barracks.Train(FootmanId);
            barracks.Research<Swords>();
            Expect.Equal(1630, player.Gold, "paid");
            TestLog.Lines.Clear();
            barracks.Kill();
            Expect.Equal("died 2000", string.Join(",", TestLog.Lines), "the gold was back at the death event, and no cancel event");
            Expect.Equal(0, player.FoodUsed, "the food");
            sim.Run(60.0f);
            Expect.Equal(0, sim.Alive(player), "nothing came of it");
            var second = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            second.Train(FootmanId);
            Expect.Equal(1865, player.Gold, "paid again");
            second.Remove();
            Expect.Equal(2000, player.Gold, "removed gives it back");
        }

        /// <summary>Steps of any size give the same: 60 s in one run and in 60 runs make the same units at the same times.</summary>
        public static void LargeStepsAreTheSame(FakeWorld world)
        {
            var one = Timeline(true);
            var many = Timeline(false);
            Expect.Equal(one, many, "the same timeline");
            Expect.True(one.Length > 0, "something happened");
        }

        private static string Timeline(bool whole)
        {
            var sim = Start();
            var player = Rich();
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            barracks.Train(FootmanId);
            barracks.Train(FootmanId);
            barracks.Train(FootmanId);
            var seen = new List<string>();
            Game.Instance.Every(0.5f, () => seen.Add(sim.Alive(player) + "@" + sim.Time));
            if (whole)
            {
                sim.Run(60.0f);
            }
            else
            {
                for (var i = 0; i < 60; i++)
                {
                    sim.Run(1.0f);
                }
            }

            return string.Join(",", TestLog.Lines) + "|" + string.Join(",", seen);
        }

        /// <summary>A hand-played finish still works beside the clock, and a type with no numbers makes the simulation say so.</summary>
        public static void HandPlayedAndUnknown(FakeWorld world)
        {
            var sim = Start();
            var player = Rich();
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            var hand = Unit.Create(FootmanId, player, 10.0f, 0.0f, Game.Instance);
            sim.World.FinishTraining(barracks.Handle, hand.Handle);
            Expect.Equal("trained h0pf h0pb", string.Join(",", TestLog.Lines), "the hand-played finish");
            var stranger = Unit.Create(ObjectTypes.FourCC("h0px"), player, 0.0f, 0.0f, Game.Instance);
            Expect.Throws<System.InvalidOperationException>(() => stranger.Train(FootmanId), "a building whose type is not known");
            sim.SetProduction(ObjectTypes.FourCC("h0py"), new ProductionNumbers { Trains = new[] { ObjectTypes.FourCC("h0pz") } });
            var lacking = Unit.Create(ObjectTypes.FourCC("h0py"), player, 0.0f, 0.0f, Game.Instance);
            Expect.Throws<System.InvalidOperationException>(() => lacking.Train(ObjectTypes.FourCC("h0pz")), "a unit whose cost is not known");
        }

        private static readonly int PeasantId = ObjectTypes.FourCC("h0pp");
        private static readonly int PeonId = ObjectTypes.FourCC("o0pp");
        private static readonly int AcolyteId = ObjectTypes.FourCC("u0pp");
        private static readonly int FarmId = ObjectTypes.FourCC("h0pm");
        private static readonly int HallId = ObjectTypes.FourCC("h0pl");

        /// <summary>A map component that logs the construction reactions with the life of the building and the gold then.</summary>
        private sealed class Site : GameComponent
        {
            /// <summary>The building whose construction started last.</summary>
            public static Unit? Last;

            public override void OnConstructionStarted(Unit building)
            {
                Last = building;
                TestLog.Lines.Add("started " + (int)building.Life + " " + building.Owner.Gold);
            }

            public override void OnConstructionCancelled(Unit building)
            {
                TestLog.Lines.Add("cancelled " + building.Owner.Gold);
            }

            public override void OnConstructionFinished(Unit building)
            {
                TestLog.Lines.Add("finished " + (int)building.Life);
            }

            public override void OnUpgradeStarted(Unit building)
            {
                TestLog.Lines.Add("upgrade started");
            }

            public override void OnUpgradeCancelled(Unit building)
            {
                TestLog.Lines.Add("upgrade cancelled");
            }

            public override void OnUpgradeFinished(Unit building, int previousTypeId)
            {
                TestLog.Lines.Add("upgrade finished " + Names.IdText(building.TypeId) + " from " + Names.IdText(previousTypeId));
            }
        }

        /// <summary>The world of the training cases with a worker of each race that builds a Farm (80 gold, 20 lumber, 35 s, 6 food, 500 life), a Hall that upgrades to a Keep, and the workers' numbers.</summary>
        private static Simulation StartBuilding(Map? map = null)
        {
            var sim = Start(map);
            foreach (var worker in new[] { PeasantId, PeonId, AcolyteId })
            {
                var race = worker == PeasantId ? BuilderRace.Human : worker == PeonId ? BuilderRace.Orc : BuilderRace.Undead;
                sim.SetProduction(worker, new ProductionNumbers { GoldCost = 75, LumberCost = 0, BuildTime = 15, Food = 1, Builds = new[] { FarmId, TowerId }, Race = race });
                sim.SetNumbers(worker, new UnitNumbers { Life = 220.0f, MoveSpeed = 220.0f });
            }

            sim.SetProduction(FarmId, new ProductionNumbers { GoldCost = 80, LumberCost = 20, BuildTime = 35, FoodMade = 6 });
            sim.SetProduction(TowerId, new ProductionNumbers { GoldCost = 100, LumberCost = 20, BuildTime = 30, Requires = new[] { KeepId } });
            sim.SetNumbers(FarmId, new UnitNumbers { Life = 500.0f });
            sim.SetProduction(HallId, new ProductionNumbers { GoldCost = 385, LumberCost = 205, BuildTime = 150, Trains = new[] { PeasantId }, Researches = new int[0], UpgradesTo = new[] { KeepId } });
            sim.SetProduction(KeepId, new ProductionNumbers { GoldCost = 320, LumberCost = 210, BuildTime = 140, FoodMade = 12, Trains = new[] { PeasantId }, Researches = new int[0], UpgradesTo = new int[0] });
            Game.Instance.Add(new Site());
            return sim;
        }

        /// <summary>A Peasant walks to the site, pays when the order is taken, starts the building 60 from the site with a tenth of its life, works on it until the 35 s are done, and reads the repair order meanwhile.</summary>
        public static void HumanBuilds(FakeWorld world)
        {
            var sim = StartBuilding();
            var player = Rich();
            var peasant = Unit.Create(PeasantId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(peasant.Build(FarmId, 600.0f, 0.0f), "taken");
            Expect.Equal(1920, player.Gold, "the gold at the order");
            Expect.Equal(480, player.Lumber, "the lumber at the order");
            Expect.Equal(80, player.GoldSpent, "counted as spent");
            Expect.Equal(1, sim.Alive(player), "nothing stands yet");
            sim.Run(2.0f);
            Expect.Equal(1, sim.Alive(player), "still walking");
            sim.Run(1.0f);
            Expect.Equal(2, sim.Alive(player), "the building has started");
            Expect.Equal("started 50 1920", string.Join(",", TestLog.Lines), "its life then and the gold");
            Expect.Equal(852024, peasant.CurrentOrderId, "the peasant repairs");
            Expect.True(peasant.X > 520.0f && peasant.X < 545.0f, "60 from the site: " + peasant.X);
            Expect.Equal(80, player.GoldSpent, "the start takes nothing more");
            sim.Run(17.5f);
            Expect.True(sim.Alive(player) == 2 && TestLog.Lines.Count == 1, "not finished");
            sim.Run(18.0f);
            Expect.Equal("started 50 1920,finished 500", string.Join(",", TestLog.Lines), "finished with its whole life");
            Expect.Equal(26, player.FoodCap, "the food it makes");
            Expect.Equal(0, peasant.CurrentOrderId, "the peasant is free");
        }

        /// <summary>A worker with too little gold has its order taken and never goes; one stopped before it starts gets everything back before the stop; and a request the worker or the player cannot meet is refused.</summary>
        public static void BuildRefusalsAndRefunds(FakeWorld world)
        {
            var sim = StartBuilding();
            var player = Player.One;
            player.Gold = 50;
            player.Lumber = 100;
            var peasant = Unit.Create(PeasantId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(peasant.Build(FarmId, 600.0f, 0.0f), "answered true for want of gold");
            Expect.Equal(0, peasant.CurrentOrderId, "and reads no order");
            sim.Run(10.0f);
            Expect.Equal(1, sim.Alive(player), "nothing built");
            Expect.Equal(50, player.Gold, "nothing paid");
            Expect.True(!peasant.Build(HallId, 600.0f, 0.0f), "a type the worker does not list");
            Expect.True(!peasant.Build(TowerId, 600.0f, 0.0f), "a Tower needs a Keep");
            player.Gold = 500;
            Expect.True(peasant.Build(FarmId, 600.0f, 0.0f), "taken");
            Expect.Equal(420, player.Gold, "paid");
            peasant.Stop();
            Expect.Equal(500, player.Gold, "the cost back at the stop");
            Expect.Equal(100, player.Lumber, "and the lumber");
            Expect.Equal(0, player.GoldSpent, "not counted as spent");
            sim.Run(10.0f);
            Expect.Equal(1, sim.Alive(player), "no building came");
            Expect.True(peasant.Build(FarmId, 600.0f, 0.0f), "again");
            peasant.Kill();
            Expect.Equal(500, player.Gold, "a worker that is killed gives it back");
        }

        /// <summary>A cancel on a rising building gives 75 % back first, then the building dies, then the cancel reaction runs; a building killed while it rises gives nothing back; both leave the worker free.</summary>
        public static void RisingBuildingEnds(FakeWorld world)
        {
            var sim = StartBuilding();
            var player = Rich();
            var peasant = Unit.Create(PeasantId, player, 0.0f, 0.0f, Game.Instance);
            peasant.Build(FarmId, 300.0f, 0.0f);
            sim.Run(5.0f);
            var farm = Site.Last;
            Expect.True(farm != null, "it rises");
            TestLog.Lines.Clear();
            Expect.True(farm!.Cancel(), "cancel");
            Expect.Equal(1980, player.Gold, "75 % of 80 back");
            Expect.Equal("died 1980,cancelled 1980", string.Join(",", TestLog.Lines), "the refund came before both reactions");
            Expect.Equal(20, player.GoldSpent, "a fourth of it was spent");
            Expect.True(!farm.IsAlive, "the building is gone");
            Expect.Equal(0, peasant.CurrentOrderId, "the peasant is free");
            Expect.Equal(20, player.FoodCap, "no food was made");
            peasant.Build(FarmId, 300.0f, 0.0f);
            sim.Run(5.0f);
            var second = Site.Last;
            Expect.Equal(1900, player.Gold, "paid again");
            second!.Kill();
            Expect.Equal(1900, player.Gold, "a building killed while it rises gives nothing");
            sim.Run(40.0f);
            Expect.Equal(20, player.FoodCap, "and makes no food");
        }

        /// <summary>A Peasant that leaves its building stops it rising until it is on the repair order again; a Peon is hidden inside until it is done and comes out reading no order; an Acolyte is free after a second and the building rises alone.</summary>
        public static void WorkersByRace(FakeWorld world)
        {
            var sim = StartBuilding();
            var player = Rich();
            var peasant = Unit.Create(PeasantId, player, 0.0f, 0.0f, Game.Instance);
            peasant.Build(FarmId, 300.0f, 0.0f);
            sim.Run(5.0f);
            var farm = Site.Last!;
            sim.Run(8.0f);
            var life = farm.Life;
            Expect.True(life > 100.0f, "it grows");
            peasant.OrderAt(Orders.Move, 0.0f, 500.0f);
            sim.Run(5.0f);
            Expect.Near(life, farm.Life, "it stops rising while the peasant is away");
            Expect.True(peasant.OrderOn(Orders.Repair, farm), "repair takes it up again");
            sim.Run(10.0f);
            Expect.True(farm.Life > life + 10.0f, "it rises again");
            var peon = Unit.Create(PeonId, player, 0.0f, 1000.0f, Game.Instance);
            peon.Build(FarmId, 300.0f, 1000.0f);
            sim.Run(5.0f);
            Expect.True(peon.IsHidden, "the Peon is inside");
            sim.Run(36.0f);
            Expect.True(!peon.IsHidden, "and out when it is done");
            Expect.Equal(0, peon.CurrentOrderId, "reading no order");
            var acolyte = Unit.Create(AcolyteId, player, 0.0f, 2000.0f, Game.Instance);
            acolyte.Build(FarmId, 300.0f, 2000.0f);
            sim.Run(1.6f);
            Expect.True(acolyte.CurrentOrderId != 0, "the Acolyte reads the building's type just after it starts");
            sim.Run(1.0f);
            Expect.Equal(0, acolyte.CurrentOrderId, "and is free a second on");
            Expect.True(!acolyte.IsHidden, "in view all along");
        }

        /// <summary>A hall's upgrade takes its cost at the order, fires the upgrade reactions, keeps its type until the time is up, refuses training meanwhile, and gives back 75 % of the cost when it is cancelled (the refund first), nothing when the hall is killed.</summary>
        public static void BuildingUpgrades(FakeWorld world)
        {
            var sim = StartBuilding();
            var player = Rich();
            var hall = Unit.Create(HallId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(hall.Train(KeepId), "the upgrade is ordered by the new type");
            Expect.Equal(1680, player.Gold, "paid");
            Expect.Equal(290, player.Lumber, "paid");
            Expect.Equal("upgrade started", string.Join(",", TestLog.Lines), "the start reaction");
            Expect.True(!hall.Train(PeasantId), "no training while it upgrades");
            Expect.True(hall.Cancel(), "cancel");
            Expect.Equal(1920, player.Gold, "75 % back");
            Expect.Equal(447, player.Lumber, "157 of 210 back");
            Expect.Equal("upgrade started,upgrade cancelled", string.Join(",", TestLog.Lines), "the cancel reaction");
            Expect.Equal(HallId, hall.TypeId, "the type never changed");
            hall.Train(KeepId);
            sim.Run(139.98f);
            Expect.Equal(HallId, hall.TypeId, "not yet");
            sim.Run(0.02f);
            Expect.Equal(KeepId, hall.TypeId, "a Keep at 140 s");
            Expect.Equal("upgrade started,upgrade cancelled,upgrade started,upgrade finished h0pe from h0pl", string.Join(",", TestLog.Lines), "the finish reaction sees the new type");
            Expect.Equal(32, player.FoodCap, "the Keep makes 12 where the Hall made none");
            Expect.True(hall.Train(PeasantId), "training again");
        }

        /// <summary>A queued unit takes its food as it starts and waits at the front of the queue while the cap is full, then begins when it rises, its time counted from then.</summary>
        public static void WaitsForFood(FakeWorld world)
        {
            var sim = Start();
            var player = Rich();
            player.FoodCap = 2;
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            Expect.True(barracks.Train(FootmanId), "first");
            Expect.True(barracks.Train(FootmanId), "second, taken at 2 of 2");
            sim.Run(25.0f);
            Expect.Equal(2, sim.Alive(player), "one made");
            Expect.Equal(2, player.FoodUsed, "the second has not begun");
            player.FoodCap = 4;
            sim.Run(19.98f);
            Expect.Equal(2, sim.Alive(player), "it begins when the cap allows");
            sim.Run(0.1f);
            Expect.Equal(3, sim.Alive(player), "and takes its 20 s from then");
            Expect.Equal(4, player.FoodUsed, "food");
        }

        /// <summary>An Acolyte lays down a second building of the type as soon as it is free, and a Peasant that left its building does so too; a building that loses its worker to another build does not take the new build with it when it dies.</summary>
        public static void WorkersTakeNewBuilds(FakeWorld world)
        {
            var sim = StartBuilding();
            var player = Rich();
            var acolyte = Unit.Create(AcolyteId, player, 0.0f, 2000.0f, Game.Instance);
            acolyte.Build(FarmId, 300.0f, 2000.0f);
            sim.Run(2.7f);
            Expect.True(acolyte.Build(FarmId, 300.0f, 2300.0f), "a second Farm from the free Acolyte");
            sim.Run(3.0f);
            Expect.Equal(3, sim.Alive(player), "the Acolyte and two Farms");
            Expect.Equal(1840, player.Gold, "both paid");
            sim.Run(40.0f);
            Expect.Equal(32, player.FoodCap, "both stand");
            var peasant = Unit.Create(PeasantId, player, 0.0f, 0.0f, Game.Instance);
            peasant.Build(FarmId, 300.0f, 0.0f);
            sim.Run(5.0f);
            var a = Site.Last!;
            sim.Run(3.0f);
            var lifeA = a.Life;
            peasant.OrderAt(Orders.Move, 0.0f, 500.0f);
            Expect.True(peasant.Build(FarmId, 300.0f, 500.0f), "a second Farm from a Peasant that left the first");
            var gold = player.Gold;
            sim.Run(5.0f);
            var b = Site.Last!;
            Expect.True(b != a, "the second building rose");
            Expect.Near(lifeA, a.Life, "the first stands still while its Peasant raises the second");
            a.Kill();
            sim.Run(3.0f);
            Expect.Equal(gold, player.Gold, "the first one's death takes nothing from the second build");
            Expect.Equal(852024, peasant.CurrentOrderId, "the Peasant is still on the second");
            sim.Run(40.0f);
            Expect.Equal(500, (int)b.Life, "the second Farm stands");
        }

        /// <summary>A building rises while any worker is repairing it: one whose Peasant died waits for another, and two workers give the same speed as one.</summary>
        public static void AnyWorkerKeepsItRising(FakeWorld world)
        {
            var sim = StartBuilding();
            var player = Rich();
            var first = Unit.Create(PeasantId, player, 0.0f, 0.0f, Game.Instance);
            var second = Unit.Create(PeasantId, player, 0.0f, 100.0f, Game.Instance);
            first.Build(FarmId, 300.0f, 0.0f);
            sim.Run(5.0f);
            var farm = Site.Last!;
            first.Kill();
            var life = farm.Life;
            sim.Run(5.0f);
            Expect.Near(life, farm.Life, "nobody repairs it, so it waits");
            Expect.True(second.OrderOn(Orders.Repair, farm), "another Peasant is sent");
            var before = farm.Life;
            sim.Run(5.0f);
            var one = farm.Life - before;
            Expect.True(one > 10.0f, "it rises again");
            var helper = Unit.Create(PeasantId, player, 0.0f, 200.0f, Game.Instance);
            helper.OrderOn(Orders.Repair, farm);
            before = farm.Life;
            sim.Run(5.0f);
            Expect.Near(one, farm.Life - before, "a second worker gives the same speed");
            sim.Run(40.0f);
            Expect.Equal(500, (int)farm.Life, "it stands");
            Expect.Equal(0, second.CurrentOrderId, "the workers are free");
            Expect.Equal(0, helper.CurrentOrderId, "both of them");
            Expect.Equal(26, player.FoodCap, "and it gives its food");
        }

        /// <summary>With production on, a unit made adds its food and a standing Farm its cap to what a test set; a death or a removal takes them off, a change of owner moves them, a rising Farm gives no cap, and a trained unit's food is counted once.</summary>
        public static void FoodFollowsTheUnits(FakeWorld world)
        {
            var sim = StartBuilding();
            var player = Player.One;
            player.Gold = 5000;
            player.Lumber = 5000;
            player.FoodCap = 100;
            var other = Player.Two;
            var footman = Unit.Create(FootmanId, player, 0.0f, 0.0f, Game.Instance);
            Expect.Equal(2, player.FoodUsed, "a Footman made");
            footman.Kill();
            Expect.Equal(0, player.FoodUsed, "dead, it holds none");
            var second = Unit.Create(FootmanId, player, 0.0f, 0.0f, Game.Instance);
            second.Remove();
            Expect.Equal(0, player.FoodUsed, "removed, none");
            var hero = Unit.Create(HeroId, player, 0.0f, 0.0f, Game.Instance);
            Expect.Equal(5, player.FoodUsed, "a hero");
            hero.Kill();
            Expect.Equal(0, player.FoodUsed, "a dead hero holds none");
            var farm = Unit.Create(FarmId, player, 400.0f, 0.0f, Game.Instance);
            Expect.Equal(106, player.FoodCap, "a Farm made on top of the cap set by hand");
            farm.Kill();
            Expect.Equal(100, player.FoodCap, "lost");
            var moved = Unit.Create(FootmanId, player, 0.0f, 0.0f, Game.Instance);
            var farm2 = Unit.Create(FarmId, player, 400.0f, 400.0f, Game.Instance);
            moved.SetOwner(other);
            farm2.SetOwner(other);
            Expect.Equal("0/100", player.FoodUsed + "/" + player.FoodCap, "the first player's");
            Expect.Equal("2/6", other.FoodUsed + "/" + other.FoodCap, "the second's, whose cap was never set by hand");
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            barracks.Train(FootmanId);
            Expect.Equal(2, player.FoodUsed, "the training's food");
            sim.Run(20.0f);
            Expect.Equal(2, player.FoodUsed, "counted once when the unit is made");
            var peasant = Unit.Create(PeasantId, player, 0.0f, 300.0f, Game.Instance);
            Expect.Equal(3, player.FoodUsed, "a Peasant");
            peasant.Build(FarmId, 300.0f, 300.0f);
            sim.Run(5.0f);
            Expect.Equal(100, player.FoodCap, "a rising Farm gives no cap");
            Site.Last!.Kill();
            Expect.Equal(100, player.FoodCap, "and takes none when it dies");
            peasant.Build(FarmId, 300.0f, 600.0f);
            sim.Run(45.0f);
            Expect.Equal(106, player.FoodCap, "a standing one gives 6");
            Site.Last!.Kill();
            Expect.Equal(100, player.FoodCap, "and takes them off");
            player.FoodUsed = 50;
            Unit.Create(FootmanId, player, 0.0f, 0.0f, Game.Instance);
            Expect.Equal(52, player.FoodUsed, "a number set by hand is built on");
        }

                /// <summary>What the long game's brain and its tests have paid and been given back, by the brain's own count.</summary>
        private static class Ledger
        {
            public static int Gold;
            public static int Lumber;
            public static int RefundGold;
            public static int RefundLumber;
            public static bool Stop;
            public static int FootmenOrdered;
            public static int FootmenMade;
        }

        /// <summary>Counts the Footmen the game made, which the brain reads as it would count its orders still waiting.</summary>
        private sealed class MadeCount : GameComponent
        {
            public override void OnTrained(Unit building, Unit trained)
            {
                if (trained.TypeId == FootmanId)
                {
                    Ledger.FootmenMade++;
                }
            }
        }

        /// <summary>The map of the long game: one slot, the economy of a computer player on it.</summary>
        private sealed class LongMap : Map
        {
            public LongMap()
            {
                Slots.Add(new Slot(0, MarchMap.Blue, Controller.User));
                PlayerComponents.Add(() => new Economy());
            }
        }

        /// <summary>A computer player as a map writes one: three Peasants, farms when the food runs short, a barracks, an altar and its hero, research, a hall's upgrade, and Footmen to twelve.</summary>
        private sealed class Economy : Moonwell.AI.PlayerBrain
        {
            private int seconds;
            private int nextPeasant;
            private int sites;
            private bool keepOrdered;
            private bool heroOrdered;

            protected override void OnAdded()
            {
                ThinkEvery = 1.0f;
            }

            /// <summary>Gives an order when the player can pay for it, and keeps the cost in the ledger only when the game took the order.</summary>
            private bool Order(int gold, int lumber, System.Func<bool> order)
            {
                if (!Pay(gold, lumber))
                {
                    return false;
                }

                if (order())
                {
                    return true;
                }

                Ledger.Gold -= gold;
                Ledger.Lumber -= lumber;
                return false;
            }

            private bool Pay(int gold, int lumber)
            {
                if (Player.Gold < gold || Player.Lumber < lumber)
                {
                    return false;
                }

                Ledger.Gold += gold;
                Ledger.Lumber += lumber;
                return true;
            }

            protected override void Think()
            {
                seconds = (int)Game.Time;
                if (Ledger.Stop)
                {
                    return;
                }

                Unit? hall = null;
                Unit? barracks = null;
                Unit? altar = null;
                Unit? idle = null;
                var peasants = 0;
                var footmen = 0;
                var heroes = 0;
                var busy = false;
                foreach (var one in Player.Units)
                {
                    if (!one.IsAlive)
                    {
                        continue;
                    }

                    if (one.TypeId == HallId || one.TypeId == KeepId)
                    {
                        hall = one;
                    }
                    else if (one.TypeId == BarracksId && one.Life >= 500.0f)
                    {
                        barracks = one;
                    }
                    else if (one.TypeId == AltarId && one.Life >= 500.0f)
                    {
                        altar = one;
                    }
                    else if (one.TypeId == FootmanId)
                    {
                        footmen++;
                    }
                    else if (one.TypeId == HeroId)
                    {
                        heroes++;
                    }
                    else if (one.TypeId == PeasantId)
                    {
                        peasants++;
                        if (one.CurrentOrderId != 0)
                        {
                            busy = true;
                        }
                        else
                        {
                            idle = one;
                        }
                    }
                }

                if (hall != null && peasants < 3 && seconds >= nextPeasant && Order(75, 0, () => hall.Train(PeasantId)))
                {
                    nextPeasant = seconds + 16;
                }
                else if (idle != null && !busy && barracks == null && Player.Gold >= 240 && Order(160, 60, () => Place(idle, BarracksId)))
                {
                }
                else if (idle != null && !busy && barracks != null && altar == null && Player.Gold >= 300 && Order(180, 50, () => Place(idle, AltarId)))
                {
                }
                else if (idle != null && !busy && Player.FoodCap - Player.FoodUsed < 6 && Order(80, 20, () => Place(idle, FarmId)))
                {
                }

                if (altar != null && heroes == 0 && !heroOrdered && Pay(425, 100))
                {
                    heroOrdered = altar.Train(HeroId);
                    if (!heroOrdered)
                    {
                        Ledger.Gold -= 425;
                        Ledger.Lumber -= 100;
                    }
                }

                if (barracks != null && Player.LevelOf<Swords>() < 1 && Pay(100, 50) && !barracks.Research<Swords>())
                {
                    Ledger.Gold -= 100;
                    Ledger.Lumber -= 50;
                }

                if (hall != null && barracks != null && !keepOrdered && hall.TypeId == HallId && Player.LevelOf<Swords>() >= 1 && Pay(320, 210))
                {
                    keepOrdered = true;
                    if (!hall.Train(KeepId))
                    {
                        keepOrdered = false;
                        Ledger.Gold -= 320;
                        Ledger.Lumber -= 210;
                    }
                }

                if (barracks != null && hall != null && hall.TypeId == KeepId && Player.LevelOf<Swords>() == 1 && Pay(175, 175) && !barracks.Research<Swords>())
                {
                    Ledger.Gold -= 175;
                    Ledger.Lumber -= 175;
                }

                if (barracks != null && footmen + Ledger.FootmenOrdered - Ledger.FootmenMade < 12 && Ledger.FootmenOrdered - Ledger.FootmenMade < 2 && Pay(135, 0))
                {
                    if (barracks.Train(FootmanId))
                    {
                        Ledger.FootmenOrdered++;
                    }
                    else
                    {
                        Ledger.Gold -= 135;
                    }
                }
            }

            private bool Place(Unit worker, int typeId)
            {
                var x = 700.0f + (sites % 6) * 220.0f;
                var y = -500.0f - (sites / 6) * 220.0f;
                sites++;
                if (worker.Build(typeId, x, y))
                {
                    return true;
                }

                return false;
            }
        }

        /// <summary>A computer player's game of twelve minutes with production on, by a brain written as a map writes one, with gold given at a steady rate, Footmen killed at times, a builder killed on its way and another under way, and a Farm killed: what is made, what was spent and what the food reads at the end.</summary>
        public static void LongGame(FakeWorld world)
        {
            Ledger.Gold = 0;
            Ledger.Lumber = 0;
            Ledger.RefundGold = 0;
            Ledger.RefundLumber = 0;
            Ledger.Stop = false;
            Ledger.FootmenOrdered = 0;
            Ledger.FootmenMade = 0;
            var sim = StartBuilding(new LongMap());
            sim.SetProduction(HallId, new ProductionNumbers { GoldCost = 385, LumberCost = 205, BuildTime = 150, FoodMade = 12, Trains = new[] { PeasantId }, Researches = new int[0], UpgradesTo = new[] { KeepId } });
            sim.SetProduction(PeasantId, new ProductionNumbers { GoldCost = 75, LumberCost = 0, BuildTime = 15, Food = 1, Builds = new[] { FarmId, BarracksId, AltarId }, Race = BuilderRace.Human });
            sim.SetProduction(BarracksId, new ProductionNumbers { GoldCost = 160, LumberCost = 60, BuildTime = 40, Trains = new[] { FootmanId }, Researches = new[] { SwordsId }, UpgradesTo = new int[0] });
            sim.SetProduction(AltarId, new ProductionNumbers { GoldCost = 180, LumberCost = 50, BuildTime = 40, Trains = new[] { HeroId }, Researches = new int[0], UpgradesTo = new int[0] });
            sim.SetNumbers(BarracksId, new UnitNumbers { Life = 500.0f });
            sim.SetNumbers(AltarId, new UnitNumbers { Life = 500.0f });
            sim.SetNumbers(FootmanId, new UnitNumbers { Life = 420.0f, MoveSpeed = 270.0f });
            sim.SetNumbers(HeroId, new UnitNumbers { Life = 600.0f, MoveSpeed = 300.0f });
            Game.Instance.Add(new MadeCount());
            var player = Player.One;
            player.Gold = 600;
            player.Lumber = 300;
            Unit.Create(HallId, player, 0.0f, 0.0f, Game.Instance);
            for (var i = 0; i < 3; i++)
            {
                Unit.Create(PeasantId, player, -200.0f + i * 100.0f, 0.0f, Game.Instance);
            }

            var seconds = 0;
            var killedWalker = false;
            var killedBuilder = false;
            var killedFarm = false;
            var footmenKilled = 0;
            Game.Instance.Every(1.0f, () =>
            {
                seconds++;
                if (seconds < 660)
                {
                    player.Gold += 12;
                    player.Lumber += 3;
                }

                if (seconds == 660)
                {
                    Ledger.Stop = true;
                }

                foreach (var one in player.Units)
                {
                    if (!one.IsAlive)
                    {
                        continue;
                    }

                    if (!killedWalker && seconds > 150 && one.TypeId == PeasantId && one.CurrentOrderId != 0 && one.CurrentOrderId != 852024 && Site.Last != null && one.CurrentOrderId > 0x01000000)
                    {
                        // A worker that has paid and has not started: its cost comes back.
                        var cost = one.CurrentOrderId == FarmId ? 80 : one.CurrentOrderId == BarracksId ? 160 : 180;
                        var lumber = one.CurrentOrderId == FarmId ? 20 : one.CurrentOrderId == BarracksId ? 60 : 50;
                        killedWalker = true;
                        Ledger.RefundGold += cost;
                        Ledger.RefundLumber += lumber;
                        one.Kill();
                    }
                    else if (!killedBuilder && seconds > 260 && one.TypeId == PeasantId && one.CurrentOrderId == 852024)
                    {
                        killedBuilder = true;
                        one.Kill();
                    }
                    else if (!killedFarm && seconds > 360 && one.TypeId == FarmId && one.Life >= 500.0f)
                    {
                        killedFarm = true;
                        one.Kill();
                    }
                    else if (one.TypeId == FootmanId && seconds > 200 && seconds % 70 == 0 && footmenKilled < 6 && footmenKilled / 2 == (seconds - 210) / 70)
                    {
                        footmenKilled++;
                        one.Kill();
                    }
                }
            });
            sim.Run(700.0f);
            Expect.True(killedWalker, "a worker was killed on its way to a site");
            Expect.True(killedBuilder, "a worker was killed under way");
            Expect.True(killedFarm, "a Farm was killed");
            var peasants = 0;
            var footmen = 0;
            var farms = 0;
            var hero = 0;
            var food = 0;
            var barracks = 0;
            var altars = 0;
            var halls = 0;
            foreach (var one in player.Units)
            {
                if (!one.IsAlive)
                {
                    continue;
                }

                if (one.TypeId == PeasantId)
                {
                    peasants++;
                    food += 1;
                }
                else if (one.TypeId == FootmanId)
                {
                    footmen++;
                    food += 2;
                }
                else if (one.TypeId == HeroId)
                {
                    hero++;
                    food += 5;
                }
                else if (one.TypeId == FarmId && one.Life >= 500.0f)
                {
                    farms++;
                }
                else if (one.TypeId == BarracksId)
                {
                    barracks++;
                }
                else if (one.TypeId == AltarId)
                {
                    altars++;
                }
                else if (one.TypeId == HallId || one.TypeId == KeepId)
                {
                    halls++;
                }
            }

            Expect.Equal(3, peasants, "three Peasants, the dead ones replaced");
Expect.Equal(12, footmen, "twelve Footmen stand again after the six killed");
            Expect.Equal(1, hero, "the hero");
            Expect.Equal(1, barracks, "a barracks");
            Expect.Equal(1, altars, "an altar");
            Expect.Equal(1, halls, "the hall");
            Expect.True(farms >= 2, "farms stand: " + farms);
            Expect.Equal(2, player.LevelOf<Swords>(), "both levels researched");
            Expect.Equal(KeepId, FindHall(player), "the hall is a Keep");
            Expect.Equal(food, player.FoodUsed, "the food used is the food of the living");
            Expect.Equal(12 + 6 * farms, player.FoodCap, "the cap is the hall's and the standing farms'");
            Expect.Equal(Ledger.Gold - Ledger.RefundGold, player.GoldSpent, "the gold spent is what was ordered less what came back");
            Expect.Equal(Ledger.Lumber - Ledger.RefundLumber, player.LumberSpent, "the lumber spent is what was ordered less what came back");
        }

        private static int FindHall(Player player)
        {
            foreach (var one in player.Units)
            {
                if (one.IsAlive && (one.TypeId == HallId || one.TypeId == KeepId))
                {
                    return one.TypeId;
                }
            }

            return 0;
        }

        /// <summary>A game component that makes a hall, five Peasants and a hero as a map's own start does.</summary>
        private sealed class StartingUnits : GameComponent
        {
            public override void OnGameStart()
            {
                Unit.Create(HallId, Player.One, 0.0f, 0.0f, Game.Instance);
                for (var i = 0; i < 5; i++)
                {
                    Unit.Create(PeasantId, Player.One, -200.0f + i * 50.0f, 0.0f, Game.Instance);
                }

                Unit.Create(HeroId, Player.One, 0.0f, 300.0f, Game.Instance);
            }
        }

        /// <summary>The map of the starting-units case: two slots and the start above.</summary>
        private sealed class StartingMap : Map
        {
            public StartingMap()
            {
                Slots.Add(new Slot(0, MarchMap.Blue, Controller.User), new Slot(1, MarchMap.Red, Controller.User));
                Components.Add(new StartingUnits());
            }
        }

        /// <summary>The units a map's own start made count when the switch is set, once, however often it is turned off and on; an upgrade, a death and a change of owner afterwards move the food and the cap.</summary>
        public static void StandingUnitsCountWhenSwitchedOn(FakeWorld world)
        {
            var sim = Simulation.Start(new StartingMap());
            sim.SetProduction(HallId, new ProductionNumbers { GoldCost = 385, LumberCost = 205, BuildTime = 150, FoodMade = 12, Trains = new[] { PeasantId }, Researches = new int[0], UpgradesTo = new[] { KeepId } });
            sim.SetProduction(KeepId, new ProductionNumbers { GoldCost = 320, LumberCost = 210, BuildTime = 140, FoodMade = 14, Trains = new[] { PeasantId }, Researches = new int[0], UpgradesTo = new int[0] });
            sim.SetProduction(PeasantId, new ProductionNumbers { GoldCost = 75, LumberCost = 0, BuildTime = 15, Food = 1 });
            sim.SetProduction(HeroId, new ProductionNumbers { GoldCost = 425, LumberCost = 100, BuildTime = 55, Food = 5 });
            var player = Player.One;
            player.Gold = 2000;
            player.Lumber = 500;
            Expect.Equal(7, sim.Alive(player), "the map's start made a hall, five Peasants and a hero");
            Expect.Equal("0/0", player.FoodUsed + "/" + player.FoodCap, "nothing counts while the switch is off");
            sim.World.RunProduction = true;
            Expect.Equal("10/12", player.FoodUsed + "/" + player.FoodCap, "five Peasants and the hero, and the hall's cap");
            sim.World.RunProduction = false;
            sim.World.RunProduction = true;
            Expect.Equal("10/12", player.FoodUsed + "/" + player.FoodCap, "turned off and on, they count once");
            Unit hall = null!;
            Unit hero = null!;
            Unit peasant = null!;
            foreach (var one in player.Units)
            {
                if (one.TypeId == HallId)
                {
                    hall = one;
                }
                else if (one.TypeId == HeroId)
                {
                    hero = one;
                }
                else if (one.TypeId == PeasantId)
                {
                    peasant = one;
                }
            }

            Expect.True(hall.Train(KeepId), "the hall upgrades");
            sim.Run(140.0f);
            Expect.Equal("10/14", player.FoodUsed + "/" + player.FoodCap, "the Keep makes 14");
            peasant.Kill();
            Expect.Equal(9, player.FoodUsed, "a dead Peasant holds none");
            hero.SetOwner(Player.Two);
            Expect.Equal("4/14", player.FoodUsed + "/" + player.FoodCap, "the hero left");
            Expect.Equal(5, Player.Two.FoodUsed, "and is the other player's");
            sim.World.RunProduction = false;
            Unit.Create(PeasantId, player, 0.0f, 600.0f, Game.Instance);
            Expect.Equal(4, player.FoodUsed, "off, a unit made counts nothing");
            sim.World.RunProduction = true;
            Expect.Equal(5, player.FoodUsed, "and is counted when it is turned on again");
        }

        /// <summary>A game component whose reaction to a Footman's coming in makes a Peasant or kills the Footman.</summary>
        private sealed class Reacting : GameComponent
        {
            public static int Mode;

            public override void OnUnitCreated(Unit created)
            {
                if (Mode == 1 && created.TypeId == FootmanId)
                {
                    Unit.Create(PeasantId, created.Owner, 0.0f, 500.0f, Game.Instance);
                }
                else if (Mode == 2 && created.TypeId == FootmanId)
                {
                    created.Kill();
                }
            }
        }

        /// <summary>A trained unit's food is counted before the map's reaction to it runs: a reaction that makes a unit has it counted, and one that kills the trained unit gives its food back.</summary>
        public static void ReactionsSeeTheFoodRight(FakeWorld world)
        {
            var sim = Start();
            var player = Rich();
            var barracks = Unit.Create(BarracksId, player, 0.0f, 0.0f, Game.Instance);
            Game.Instance.Add(new Reacting());
            sim.SetProduction(PeasantId, new ProductionNumbers { GoldCost = 75, LumberCost = 0, BuildTime = 15, Food = 1 });
            Reacting.Mode = 1;
            barracks.Train(FootmanId);
            sim.Run(20.0f);
            Expect.Equal(3, player.FoodUsed, "the Footman's 2 and the Peasant its reaction made");
            Reacting.Mode = 2;
            barracks.Train(FootmanId);
            sim.Run(20.0f);
            Expect.Equal(3, player.FoodUsed, "a Footman killed as it came in gave its food back");
            Reacting.Mode = 0;
        }
    }
}
