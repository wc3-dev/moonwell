using AltarOfKings = Moonwell.Objects.Human.Units.AltarOfKings;
using Barracks = Moonwell.Objects.Human.Units.Barracks;
using Farm = Moonwell.Objects.Human.Units.Farm;
using Footman = Moonwell.Objects.Human.Units.Footman;
using Keep = Moonwell.Objects.Human.Units.Keep;
using Paladin = Moonwell.Objects.Human.Units.Paladin;
using Peasant = Moonwell.Objects.Human.Units.Peasant;
using TownHall = Moonwell.Objects.Human.Units.TownHall;
using Defend = Moonwell.Objects.Human.Upgrades.Defend;
using Moonwell.AI;

namespace Moonwell.Tests;

/// <summary>A computer player's game of twelve minutes on standard types, where every cost, time, food and requirement comes from the object data and none is given by hand.</summary>
public class SimulationLongGameTests
{
    private static int gold;
    private static int lumber;
    private static int refundGold;
    private static int refundLumber;
    private static int footmenOrdered;
    private static int footmenMade;
    private static bool stop;

    private sealed class LongMap : Map
    {
        public LongMap()
        {
            Slots.Add(new Slot(0, new Team("Blue"), Controller.User));
            PlayerComponents.Add(() => new Economy());
        }
    }

    private sealed class MadeCount : GameComponent
    {
        public override void OnTrained(Unit building, Unit trained)
        {
            if (trained is Footman)
            {
                footmenMade++;
            }
        }
    }

    private sealed class Economy : PlayerBrain
    {
        private int nextPeasant;
        private int sites;
        private bool heroOrdered;
        private bool keepOrdered;

        protected override void OnAdded()
        {
            ThinkEvery = 1.0f;
        }

        private bool Order(int cost, int wood, Func<bool> order)
        {
            if (Player.Gold < cost || Player.Lumber < wood)
            {
                return false;
            }

            gold += cost;
            lumber += wood;
            if (order())
            {
                return true;
            }

            gold -= cost;
            lumber -= wood;
            return false;
        }

        private bool Place<T>(Unit worker)
            where T : Unit
        {
            var x = 700.0f + (sites % 6) * 220.0f;
            var y = -500.0f - (sites / 6) * 220.0f;
            sites++;
            return worker.Build<T>(x, y);
        }

        protected override void Think()
        {
            var seconds = (int)Game.Time;
            if (stop)
            {
                return;
            }

            Unit? hall = null, barracks = null, altar = null, idle = null;
            int peasants = 0, footmen = 0, heroes = 0;
            var busy = false;
            foreach (var one in Player.Units)
            {
                if (!one.IsAlive)
                {
                    continue;
                }

                if (one is TownHall || one is Keep)
                {
                    hall = one;
                }
                else if (one is Barracks && one.Life >= one.MaxLife - 1)
                {
                    barracks = one;
                }
                else if (one is AltarOfKings && one.Life >= one.MaxLife - 1)
                {
                    altar = one;
                }
                else if (one is Footman)
                {
                    footmen++;
                }
                else if (one is Paladin)
                {
                    heroes++;
                }
                else if (one is Peasant)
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

            var d = new Barracks().Default;
            var f = new Farm().Default;
            var a = new AltarOfKings().Default;
            if (hall != null && peasants < 3 && seconds >= nextPeasant && Order(new Peasant().Default.GoldCost, new Peasant().Default.LumberCost, () => hall.Train<Peasant>()))
            {
                nextPeasant = seconds + 16;
            }
            else if (idle != null && !busy && barracks == null && Order(d.GoldCost, d.LumberCost, () => Place<Barracks>(idle)))
            {
            }
            else if (idle != null && !busy && barracks != null && altar == null && Order(a.GoldCost, a.LumberCost, () => Place<AltarOfKings>(idle)))
            {
            }
            else if (idle != null && !busy && Player.FoodCap - Player.FoodUsed < 6 && Order(f.GoldCost, f.LumberCost, () => Place<Farm>(idle)))
            {
            }

            var hero = new Paladin().Default;
            if (altar != null && heroes == 0 && !heroOrdered && Order(hero.GoldCost, hero.LumberCost, () => altar.Train<Paladin>()))
            {
                heroOrdered = true;
            }

            if (barracks != null && Player.LevelOf<Defend>() < 1 && Order((int)new Defend().Default.GoldBase, (int)new Defend().Default.LumberBase, () => barracks.Research<Defend>()))
            {
            }

            var keep = new Keep().Default;
            if (hall is TownHall && barracks != null && !keepOrdered && Order(keep.GoldCost, keep.LumberCost, () => hall.Train<Keep>()))
            {
                keepOrdered = true;
            }

            var foot = new Footman().Default;
            if (barracks != null && footmen + footmenOrdered - footmenMade < 8 && footmenOrdered - footmenMade < 2 && Order(foot.GoldCost, foot.LumberCost, () => barracks.Train<Footman>()))
            {
                footmenOrdered++;
            }
        }
    }

    /// <summary>A computer player on the game's own types plays twelve minutes: it trains, builds, researches and upgrades, workers and Footmen and a Farm are killed, and what it spent is what it ordered less what came back, the food used the food of the living and the cap the hall's and the standing Farms'.</summary>
    [Fact]
    public void AComputerPlayerPlaysTwelveMinutesOnTheGamesOwnNumbers()
    {
        gold = lumber = refundGold = refundLumber = footmenOrdered = footmenMade = 0;
        stop = false;
        var sim = Simulation.Start(new LongMap());
        sim.World.RunProduction = true;
        Game.Instance.Add(new MadeCount());
        var player = Player.One;
        player.Gold = 800;
        player.Lumber = 400;
        Unit.Create<TownHall>(player, 0.0f, 0.0f, Game.Instance);
        for (var i = 0; i < 3; i++)
        {
            Unit.Create<Peasant>(player, -200.0f + i * 100.0f, 0.0f, Game.Instance);
        }

        var killedWalker = false;
        var killedBuilder = false;
        var killedFarm = false;
        var footmenKilled = 0;
        var seconds = 0;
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
                stop = true;
            }

            foreach (var one in player.Units)
            {
                if (!one.IsAlive)
                {
                    continue;
                }

                if (!killedWalker && seconds > 150 && one is Peasant && one.CurrentOrderId > 0x01000000)
                {
                    // On its way to a site, with the cost paid: it comes back.
                    var cost = one.CurrentOrderId == ObjectTypes.IdOf<Farm>() ? new Farm().Default : one.CurrentOrderId == ObjectTypes.IdOf<Barracks>() ? new Barracks().Default : new AltarOfKings().Default;
                    refundGold += cost.GoldCost;
                    refundLumber += cost.LumberCost;
                    killedWalker = true;
                    one.Kill();
                }
                else if (!killedBuilder && seconds > 260 && one is Peasant && one.CurrentOrderId == 852024)
                {
                    killedBuilder = true;
                    one.Kill();
                }
                else if (!killedFarm && seconds > 360 && one is Farm && one.Life >= one.MaxLife - 1)
                {
                    killedFarm = true;
                    one.Kill();
                }
                else if (one is Footman && seconds > 200 && seconds % 70 == 0 && footmenKilled < 6 && footmenKilled / 2 == (seconds - 210) / 70)
                {
                    footmenKilled++;
                    one.Kill();
                }
            }
        });
        sim.Run(700.0f);
        Assert.True(killedWalker && killedBuilder && killedFarm);
        int peasants = 0, footmen = 0, heroes = 0, farms = 0, food = 0, barracks = 0, altars = 0;
        foreach (var one in player.Units)
        {
            if (!one.IsAlive)
            {
                continue;
            }

            food += one.FoodUsed;
            peasants += one is Peasant ? 1 : 0;
            footmen += one is Footman ? 1 : 0;
            heroes += one is Paladin ? 1 : 0;
            farms += one is Farm && one.Life >= one.MaxLife - 1 ? 1 : 0;
            barracks += one is Barracks ? 1 : 0;
            altars += one is AltarOfKings ? 1 : 0;
        }

        Assert.Equal(3, peasants);
        Assert.Equal(8, footmen);
        Assert.Equal(1, heroes);
        Assert.Equal(1, barracks);
        Assert.Equal(1, altars);
        Assert.True(farms >= 2, "farms " + farms);
        Assert.Equal(1, player.LevelOf<Defend>());
        Assert.Contains(player.Units, one => one.TypeId == ObjectTypes.IdOf<Keep>());
        Assert.Equal(food, player.FoodUsed);
        Assert.Equal(new Keep().Default.FoodProduced + 6 * farms, player.FoodCap);
        Assert.Equal(gold - refundGold, player.GoldSpent);
        Assert.Equal(lumber - refundLumber, player.LumberSpent);
    }
}
