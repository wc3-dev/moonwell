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
        private static Simulation Start()
        {
            var sim = Simulation.Start();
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
            Expect.Equal(4, player.FoodUsed, "both food");
            Expect.Equal("start h0pf", string.Join(",", TestLog.Lines), "only the first has started");
            sim.Run(20.0f);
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
            Expect.Equal(6, player.FoodUsed, "both food");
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
            Expect.True(!barracks.Train(FootmanId), "no food left for a Footman");
            player.FoodCap = 6;
            Expect.True(barracks.Train(FootmanId), "a Footman fits when the food does");
            Expect.Equal(6, player.FoodUsed, "the food");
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
    }
}
