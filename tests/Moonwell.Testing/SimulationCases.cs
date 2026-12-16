using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>A unit component that keeps each hit its unit takes: the amount, and how many were attacks.</summary>
    public sealed class HitLog : UnitComponent
    {
        /// <summary>The amount of each hit, in order.</summary>
        public List<float> Amounts = new List<float>();

        /// <summary>How many of the hits were attacks.</summary>
        public int Attacks;

        /// <summary>The simulation's time when the unit died, as a case notes it.</summary>
        public float DiedAt;

        /// <summary>Keeps the hit.</summary>
        public override void OnDamaged(Damage damage)
        {
            Amounts.Add(damage.Amount);
            if (damage.IsAttack)
            {
                Attacks++;
            }
        }
    }

    /// <summary>The unit class of the map-start case, registered by hand.</summary>
    public sealed class Marcher : Unit
    {
    }

    /// <summary>The map-start case's game component: counts the game's starts, and makes a Marcher for player one 0.1 s after the start.</summary>
    public sealed class MarchStart : GameComponent
    {
        /// <summary>How many times the game started.</summary>
        public int Starts;

        /// <summary>The Marcher it made; null until then.</summary>
        public Unit? Made;

        /// <summary>Counts the start and makes the Marcher a moment later: the case gives its type numbers after Start returns.</summary>
        public override void OnGameStart()
        {
            Starts++;
            After(0.1f, () =>
            {
                Made = Unit.Create(SimulationCases.MarcherType, Player.One, 0.0f, 0.0f, Game.Instance);
            });
        }
    }

    /// <summary>The last-order case's player brain: at its first think it orders the worker to move, at its next to harvest the mine.</summary>
    public sealed class HarvestOrderBrain : Moonwell.AI.PlayerBrain
    {
        /// <summary>The worker to order.</summary>
        public static Unit? Worker;

        /// <summary>The mine to harvest.</summary>
        public static Unit? Mine;

        /// <summary>How many orders it has given.</summary>
        private int ordered;

        /// <summary>Thinks at once.</summary>
        protected override void OnAdded()
        {
            ThinkEvery = 0.02f;
        }

        /// <summary>Gives the orders, one a think, when the case has set its units.</summary>
        protected override void Think()
        {
            if (Worker == null || Mine == null || ordered > 1)
            {
                return;
            }

            ordered++;
            if (ordered == 1)
            {
                Worker.OrderAt(Orders.Move, 100f, 0f);
            }
            else
            {
                Worker.OrderOn(Orders.Harvest, Mine);
            }
        }
    }

    /// <summary>The last-order case's map: one playing slot, with the brain on it.</summary>
    public sealed class HarvestMap : Map
    {
        /// <summary>Lists the slot and the brain.</summary>
        public HarvestMap()
        {
            Slots.Add(new Slot(0, MarchMap.Blue, Controller.User));
            PlayerComponents.Add(() => new HarvestOrderBrain());
        }
    }

    /// <summary>The map-start case's player component, on each playing slot.</summary>
    public sealed class MarchSeat : PlayerComponent
    {
    }

    /// <summary>The map-start case's map: slots 0 and 2 on Blue, slot 1 an orc computer on Red, a game component and a player component.</summary>
    public sealed class MarchMap : Map
    {
        /// <summary>The team of slots 0 and 2.</summary>
        public static readonly Team Blue = new Team("Blue");

        /// <summary>The team of slot 1.</summary>
        public static readonly Team Red = new Team("Red");

        /// <summary>Lists the slots and the components.</summary>
        public MarchMap()
        {
            Slots.Add(new Slot(0, Blue, Controller.User), new Slot(1, Red, Controller.Computer, Race.Orc), new Slot(2, Blue, Controller.Computer));
            Components.Add(new MarchStart());
            PlayerComponents.Add(() => new MarchSeat());
        }
    }

    /// <summary>The map-components case's game component, given in place of the map's own: counts the game's starts.</summary>
    public sealed class StandInStart : GameComponent
    {
        /// <summary>How many times the game started.</summary>
        public int Starts;

        /// <summary>Counts the start.</summary>
        public override void OnGameStart()
        {
            Starts++;
        }
    }

    /// <summary>The interactions case's aura: 300 around its holder, ticking every half second, counting its meetings and partings.</summary>
    public sealed class SimulatedAura : Interaction<Unit, Unit>
    {
        /// <summary>How many pairs met.</summary>
        public int Meets;

        /// <summary>How many pairs parted.</summary>
        public int Parts;

        /// <summary>A range of 300 and a tick of 0.5 s.</summary>
        public SimulatedAura()
        {
            Range = 300.0f;
            Tick = 0.5f;
        }

        /// <summary>Counts the meeting.</summary>
        public override void OnMeet(Pair pair)
        {
            Meets++;
        }

        /// <summary>Counts the parting.</summary>
        public override void OnPart(Pair pair)
        {
            Parts++;
        }
    }

    /// <summary>A unit component that orders a walker to walk the first time its unit is hit, inside the damage reaction.</summary>
    public sealed class OrderOnHit : UnitComponent
    {
        /// <summary>The unit to order; null once ordered.</summary>
        public Unit? Walker;

        /// <summary>Orders the walker to (250, 500), once.</summary>
        public override void OnDamaged(Damage damage)
        {
            if (Walker != null)
            {
                Walker.OrderAt("move", 250.0f, 500.0f);
                Walker = null;
            }
        }
    }

    /// <summary>A unit component that counts its unit's deaths and keeps the last killer.</summary>
    public sealed class DeathCount : UnitComponent
    {
        /// <summary>How many times its unit died.</summary>
        public int Deaths;

        /// <summary>The last killer.</summary>
        public Unit? Killer;

        /// <summary>Counts the death.</summary>
        public override void OnDeath(Unit? killerUnit)
        {
            Deaths++;
            Killer = killerUnit;
        }
    }

    /// <summary>
    /// Cases for the fast simulation (decisions 312 to 314 and 355): its steps, the hold, walking, fighting, acquiring, seeds,
    /// the read-outs, the order names and casts. Each case starts its own simulation, which installs a fresh fake world, and makes its units with
    /// Unit.Create so the play seeds them. Every expected number follows the play's rules: an order is stamped with the next
    /// play step and stands the unit 8 steps from it; a walk of d at speed s takes ceil(d x 50 / s) steps.
    /// </summary>
    public static class SimulationCases
    {
        private static readonly int Walker = ObjectTypes.FourCC("s0wk");
        private static readonly int Unplayed = ObjectTypes.FourCC("s0un");
        private static readonly int Numbered = ObjectTypes.FourCC("s0sd");
        private static readonly int Attacker = ObjectTypes.FourCC("s0at");
        private static readonly int Target = ObjectTypes.FourCC("s0tg");
        private static readonly int OtherTarget = ObjectTypes.FourCC("s0ot");
        private static readonly int Bolt = ObjectTypes.FourCC("A0sb");
        private static readonly int Flames = ObjectTypes.FourCC("A0sf");

        /// <summary>The type of the map-start case's Marcher.</summary>
        public static readonly int MarcherType = ObjectTypes.FourCC("s0mr");

        /// <summary>Runs the simulation one 0.02 s step at a time.</summary>
        private static void Steps(Simulation sim, int count)
        {
            for (var i = 0; i < count; i++)
            {
                sim.Run(0.02f);
            }
        }

        /// <summary>Makes a unit of a type for a player at a place, in the game's scope.</summary>
        private static Unit Make(int typeId, Player owner, float x, float y)
        {
            return Unit.Create(typeId, owner, x, y, Game.Instance);
        }

        /// <summary>Gives units collision size 0, so that the ranges of their fights are centre to centre as these cases count them: the play adds both collision sizes to a range (seen 12-14).</summary>
        public static void NoSizes(Simulation sim, params Unit[] units)
        {
            foreach (var unit in units)
            {
                sim.World.CollisionSizes[unit.Handle] = 0.0f;
            }
        }

        /// <summary>A walker: 270 a second, no attack.</summary>
        private static UnitNumbers WalkerNumbers()
        {
            return new UnitNumbers { Life = 100.0f, MoveSpeed = 270.0f };
        }

        /// <summary>Run(0.1) runs 5 steps and Run(0) none; RunUntil stops at the step its check holds, or after its steps. Within a step Moonwell's timers run before the play: an order given in a timer at step 8 is stamped 8, one given between runs after step 8 is stamped 9, as when each starts walking shows.</summary>
        public static void StepsInOrder(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var first = Make(Walker, Player.One, 0.0f, 0.0f);
            var second = Make(Walker, Player.One, 0.0f, 1000.0f);
            var ticks = 0;
            Game.Instance.Every(0.02f, () =>
            {
                ticks++;
                if (ticks == 8)
                {
                    first.OrderAt("move", 500.0f, 0.0f);
                }
            });

            sim.Run(0.1f);
            Expect.Near(0.1f, sim.Time, "0.1 s is 5 steps"); // 100 ms / 20 ms
            Expect.Equal(5, ticks, "the timer ran at each of the 5 steps");
            sim.Run(0.0f);
            Expect.Near(0.1f, sim.Time, "Run(0) runs no step");
            Expect.Equal(5, ticks, "and no timer");
            Expect.True(sim.RunUntil(() => true, 1.0f), "a check that holds at once gives true");
            Expect.Near(0.1f, sim.Time, "before any step");

            // Steps 6 to 8: the timer's 8th run, at step 8 before the play, orders first: stamped 8, ready at 16 (8 + 8).
            Steps(sim, 3);
            // Between runs: stamped 9, ready at 17 (9 + 8).
            second.OrderAt("move", 500.0f, 1000.0f);
            Steps(sim, 7); // steps 9 to 15
            Expect.Near(0.0f, first.X, "first stands steps 8 to 15");
            Steps(sim, 1); // step 16; a walk of 500 at 270 is ceil(500 x 50 / 270) = ceil(92.59) = 93 steps
            Expect.Near(500.0f * 1.0f / 93.0f, first.X, "first's first walking step is 16"); // 5.38
            Expect.Near(0.0f, second.X, "second still stands at 16");
            Steps(sim, 1); // step 17
            Expect.Near(500.0f * 2.0f / 93.0f, first.X, "first's second walking step"); // 10.75
            Expect.Near(500.0f * 1.0f / 93.0f, second.X, "second's first walking step is 17");
            Expect.Near(0.16f, sim.StoodOf(first), "first stood 8 steps"); // 8 x 0.02
            Expect.Near(0.16f, sim.StoodOf(second), "second stood 8 steps");

            Expect.True(sim.RunUntil(() => ticks >= 20, 1.0f), "a check that comes to hold gives true");
            Expect.Equal(20, ticks, "at the step it holds");
            Expect.Near(0.4f, sim.Time, "step 20"); // 20 / 50
            Expect.True(!sim.RunUntil(() => false, 0.1f), "a check that never holds gives false");
            Expect.Near(0.5f, sim.Time, "after its 5 steps"); // step 25
        }

        /// <summary>An order stands the unit 8 steps (0.15 s rounded as brain ticks are) and is counted; a repeat restarts the hold and is counted too; an order the fake does not know, as a spell's order of an ability the unit lacks, is neither.</summary>
        public static void Hold(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var first = Make(Walker, Player.One, 0.0f, 0.0f);
            first.OrderAt("move", 500.0f, 0.0f); // stamped 1, ready at 9: stands steps 1 to 8
            Steps(sim, 20);
            Expect.Equal(1, sim.OrdersOf(first), "one order");
            Expect.Near(0.16f, sim.StoodOf(first), "stood 8 steps"); // 8 x 0.02
            Expect.Near(500.0f * 12.0f / 93.0f, first.X, "then walked steps 9 to 20"); // 12 of ceil(500 x 50 / 270) = 93

            var second = Make(Walker, Player.One, 0.0f, 1000.0f);
            second.OrderAt("move", 500.0f, 1000.0f); // after step 20: stamped 21, ready at 29
            Steps(sim, 4); // steps 21 to 24 stood
            second.OrderAt("move", 500.0f, 1000.0f); // the repeat after step 24: stamped 25, ready at 33
            Steps(sim, 20); // steps 25 to 32 stood, 33 to 44 walked
            Expect.Equal(2, sim.OrdersOf(second), "the repeat is counted");
            Expect.Near(0.24f, sim.StoodOf(second), "and restarts the hold"); // 4 + 8 = 12 steps x 0.02
            Expect.Near(500.0f * 12.0f / 93.0f, second.X, "walking from step 33, not 29"); // 12 steps; from 29 it would be 16

            var walked = first.X;
            Expect.Near(500.0f * 36.0f / 93.0f, walked, "first walks on"); // steps 9 to 44
            first.OrderAt("blink", 0.0f, 0.0f); // the unit has no ability cast with "blink": an order the fake does not know, which leaves the unit idle
            Steps(sim, 10);
            Expect.Equal(1, sim.OrdersOf(first), "an order the fake does not know is not counted");
            Expect.Near(0.16f, sim.StoodOf(first), "nor held");
            Expect.Equal("", first.CurrentOrder, "the unit is idle");
            Expect.Near(walked, first.X, "and stands");
        }

        /// <summary>A unit of a type with numbers reads them through Moonwell's own members; a type with no numbers is left to the fake: not seeded, counted, held or moved.</summary>
        public static void Seeded(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Numbered, new UnitNumbers { Life = 420.0f, MoveSpeed = 290.0f, Armor = 3.0f, AttackRange = 100.0f, AttackCooldown = 1.5f, Damage = 12, DamageDice = 2, DamageSides = 4 });
            var unit = Make(Numbered, Player.One, 0.0f, 0.0f);
            Expect.Near(420.0f, unit.Life, "life");
            Expect.Near(420.0f, unit.MaxLife, "max life");
            Expect.Near(290.0f, unit.Get(Stat.MoveSpeed), "move speed");
            Expect.Near(3.0f, unit.Get(Stat.Armor), "armor");
            Expect.Near(17.0f, unit.Get(Stat.Damage), "damage, the middle of 12 + 2d4"); // 12 + 2 x (4 + 1) / 2

            var plain = Make(Unplayed, Player.One, 0.0f, 500.0f);
            Expect.Near(0.0f, plain.Life, "a type with no numbers is not seeded: the fake's 0");
            plain.OrderAt("move", 300.0f, 500.0f);
            Steps(sim, 30);
            Expect.Equal(0, sim.OrdersOf(plain), "nor counted");
            Expect.Near(0.0f, sim.StoodOf(plain), "nor held");
            Expect.Near(0.0f, plain.X, "nor moved");
            Expect.Equal("move", plain.CurrentOrder, "its order is the fake's, as before");
        }

        /// <summary>A move walks straight in ceil(d x 50 / speed) steps from its ready step, part way at a middle step, exactly on the point at the last, idle in that same step; a move of 0 arrives at its first ready step.</summary>
        public static void Walk(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var unit = Make(Walker, Player.One, 100.0f, 200.0f);
            // 300 by 400 is 500 away: ceil(500 x 50 / 270) = ceil(92.59) = 93 steps; ready at 9, so it walks steps 9 to 101.
            unit.OrderAt("move", 400.0f, 600.0f);
            Steps(sim, 54); // 54 - 8 = 46 walking steps
            Expect.Near(100.0f + 300.0f * 46.0f / 93.0f, unit.X, "part way: x"); // 248.39
            Expect.Near(200.0f + 400.0f * 46.0f / 93.0f, unit.Y, "part way: y"); // 397.85
            Expect.Equal("move", unit.CurrentOrder, "still moving");
            Steps(sim, 46); // step 100: 92 of 93
            Expect.Near(100.0f + 300.0f * 92.0f / 93.0f, unit.X, "a step short at 100"); // 396.77
            Expect.Equal("move", unit.CurrentOrder, "still moving at 100");
            Steps(sim, 1); // step 101: 93 of 93
            Expect.True(unit.X == 400.0f && unit.Y == 600.0f, "exactly on the point at step 101, not " + unit.X + ", " + unit.Y);
            Expect.Equal("", unit.CurrentOrder, "idle in that same step");
            Expect.Near(2.02f, sim.Time, "at 2.02 s"); // 101 / 50

            var still = Make(Walker, Player.One, -500.0f, 0.0f);
            still.OrderAt("move", -500.0f, 0.0f); // after step 101: stamped 102, ready at 110
            Steps(sim, 8); // steps 102 to 109 stood
            Expect.Equal("move", still.CurrentOrder, "held to step 109");
            Steps(sim, 1); // step 110
            Expect.Equal("", still.CurrentOrder, "a move of 0 arrives at its first ready step");
            Expect.True(still.X == -500.0f && still.Y == 0.0f, "where it stood");
            Expect.True(unit.X == 400.0f && unit.Y == 600.0f, "the first stays on its point");
        }

        /// <summary>
        /// A queued order starts at once and the order the unit was on waits behind it, to come back, with its event, as a fresh
        /// order stood 8 steps, in the step the walk before it arrives; so orders queued one after another run newest first. The
        /// last comes back as one with nothing behind it. An idle unit starts a queued order at once. The orders are counted as
        /// any are.
        /// </summary>
        public static void QueueRuns(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var unit = Make(Walker, Player.One, 0.0f, 0.0f);
            unit.OrderAt("move", 0.0f, 270.0f);
            Expect.True(unit.QueueAt(Orders.Move, 270.0f, 270.0f), "queued");
            Expect.True(unit.QueueAt(Orders.Move, 270.0f, 0.0f), "and another"); // stamped 1, ready at 9; 50 steps, 9 to 58
            Expect.Equal(2, sim.World.QueueOf(unit.Handle).Length, "two wait");
            Expect.Near(0.0f, unit.LastOrder!.Y, "the last queued is the one it is on");
            Expect.Equal(3, sim.OrdersOf(unit), "each was heard as it was given");
            Steps(sim, 57);
            Expect.Near(270.0f * 49.0f / 50.0f, unit.X, "it walks the last queued");
            Steps(sim, 1); // step 58
            Expect.True(unit.X == 270.0f && unit.Y == 0.0f, "it arrives at 58");
            Expect.Equal("move", unit.CurrentOrder, "and has the order behind in that same step");
            Expect.Equal(1, sim.World.QueueOf(unit.Handle).Length, "one waits");
            Expect.Near(270.0f, unit.LastOrder!.Y, "its event was heard again");
            Expect.True(unit.LastOrder!.IsQueued, "told as one with an order behind it");
            Expect.Equal(4, sim.OrdersOf(unit), "it is counted");
            Steps(sim, 8); // steps 59 to 66 stood
            Expect.Near(0.0f, unit.Y, "it stands 8 steps first");
            Steps(sim, 1); // step 67
            Expect.Near(270.0f / 50.0f, unit.Y, "then walks");
            Steps(sim, 49); // step 116
            Expect.True(unit.X == 270.0f && unit.Y == 270.0f, "it arrives at 116");
            Expect.Equal("move", unit.CurrentOrder, "and has the first order again in that same step");
            Expect.Equal(0, sim.World.QueueOf(unit.Handle).Length, "nothing waits");
            Expect.Near(0.0f, unit.LastOrder!.X, "its event was heard");
            Expect.True(!unit.LastOrder!.IsQueued, "told as one with nothing behind it");
            Steps(sim, 58); // step 174
            Expect.True(unit.X == 0.0f && unit.Y == 270.0f, "it arrives at 174");
            Expect.Equal("", unit.CurrentOrder, "and is idle");
            Expect.Equal(5, sim.OrdersOf(unit), "five events");

            var idle = Make(Walker, Player.One, 0.0f, 1000.0f);
            Expect.True(idle.QueueAt(Orders.Move, 270.0f, 1000.0f), "queued on an idle unit"); // after step 174: stamped 175
            Expect.Equal("move", idle.CurrentOrder, "it starts at once");
            Expect.Equal(0, sim.World.QueueOf(idle.Handle).Length, "nothing waits");
            Expect.Equal(1, sim.OrdersOf(idle), "and is counted");
        }

        /// <summary>ClearOrders(true) drops the orders waiting and the walk goes on; ClearOrders() also ends the walk where the unit is; an order not queued drops them, and a waiting order on a unit that died by the time it comes back is skipped.</summary>
        public static void QueueClears(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var kept = Make(Walker, Player.One, 0.0f, 0.0f);
            kept.OrderAt("move", 0.0f, 270.0f);
            kept.QueueAt(Orders.Move, 270.0f, 270.0f);
            kept.QueueAt(Orders.Move, 270.0f, 0.0f);
            Steps(sim, 20);
            kept.ClearOrders(true);
            Expect.Equal(0, sim.World.QueueOf(kept.Handle).Length, "the queue is empty");
            Expect.Equal("move", kept.CurrentOrder, "the walk goes on");
            Steps(sim, 38); // step 58
            Expect.True(kept.X == 270.0f && kept.Y == 0.0f, "to its end");
            Expect.Equal("", kept.CurrentOrder, "where it stays");
            Steps(sim, 60);
            Expect.True(kept.X == 270.0f && kept.Y == 0.0f, "no next order started");

            var stopped = Make(Walker, Player.One, 0.0f, 500.0f);
            stopped.OrderAt("move", 270.0f, 500.0f);
            stopped.QueueAt(Orders.Move, 270.0f, 770.0f);
            Steps(sim, 20); // 12 walking steps
            var x = stopped.X;
            var y = stopped.Y;
            Expect.True(x > 0.0f && x < 270.0f, "walking");
            stopped.ClearOrders();
            Expect.Equal("", stopped.CurrentOrder, "idle at once");
            Expect.Equal(0, sim.World.QueueOf(stopped.Handle).Length, "no queue");
            Steps(sim, 100);
            Expect.Near(x, stopped.X, "it stands where it was");
            Expect.Near(y, stopped.Y, "and goes nowhere");
            Expect.Equal(2, sim.OrdersOf(stopped), "no order started after the two given");

            var replaced = Make(Walker, Player.One, 0.0f, -500.0f);
            replaced.OrderAt("move", 270.0f, -500.0f);
            replaced.QueueAt(Orders.Move, 270.0f, 0.0f);
            Steps(sim, 2);
            replaced.OrderAt("move", 100.0f, -500.0f);
            Expect.Equal(0, sim.World.QueueOf(replaced.Handle).Length, "an order not queued drops the queue");
            Steps(sim, 100);
            Expect.True(replaced.X == 100.0f && replaced.Y == -500.0f, "it walks the new order and ends there");
            Expect.Equal("", replaced.CurrentOrder, "idle");
            Expect.Equal(3, sim.OrdersOf(replaced), "the three given; the dropped one never came back");

            var follower = Make(Walker, Player.One, 0.0f, 2000.0f);
            var friend = Make(Walker, Player.One, 500.0f, 2000.0f);
            follower.OrderAt("move", 270.0f, 2270.0f);
            follower.QueueOn(Orders.Move, friend);
            follower.QueueAt(Orders.Move, 270.0f, 2000.0f);
            Expect.Equal(2, sim.World.QueueOf(follower.Handle).Length, "two wait");
            friend.Kill();
            Steps(sim, 58);
            Expect.True(follower.X == 270.0f && follower.Y == 2000.0f, "it arrives");
            Expect.Equal(0, sim.World.QueueOf(follower.Handle).Length, "the order on the dead unit is skipped");
            Expect.Near(2270.0f, follower.LastOrder!.Y, "and the one behind it came back");
        }

        /// <summary>The queued orders the game refuses are false, with no event and nothing queued: the order id 0, any order to a paused or a dead unit, and a spell the played unit has no ability for.</summary>
        public static void QueueRefused(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var unit = Make(Walker, Player.One, 0.0f, 0.0f);
            unit.OrderAt(Orders.Move, 270.0f, 0.0f);
            Expect.True(!unit.Queue(0), "order id 0");
            Expect.True(!unit.QueueAt(0, 1.0f, 2.0f), "at a place");
            Expect.True(!unit.QueueOn(0, unit), "on a unit");
            Expect.True(!unit.QueueOn(852092, unit), "a spell the unit has no ability for");

            sim.World.SetAbilityOrder(Bolt, "thunderbolt");
            unit.MaxMana = 100.0f;
            unit.Mana = 100.0f;
            unit.AddAbility(Bolt);
            var bolt = unit.AbilityOf(Bolt);
            bolt.LiveManaCost = 50;
            bolt.StartCooldown(5.0f);
            Expect.True(!unit.QueueOn("thunderbolt", unit), "a spell on cooldown");
            bolt.ResetCooldown();
            unit.Mana = 40.0f;
            Expect.True(!unit.QueueOn("thunderbolt", unit), "a spell the unit is short of mana for");

            sim.World.SetPaused(unit.Handle, true);
            Expect.True(!unit.QueueAt(Orders.Move, 1.0f, 2.0f), "on a paused unit");
            sim.World.SetPaused(unit.Handle, false);
            Expect.Equal(0, sim.World.QueueOf(unit.Handle).Length, "nothing queued");
            Expect.Equal("move", unit.CurrentOrder, "the order goes on");
            Expect.Equal(1, sim.OrdersOf(unit), "with no event but the first");

            var corpse = Make(Walker, Player.One, 0.0f, 500.0f);
            corpse.Kill();
            Expect.True(!corpse.QueueAt(Orders.Move, 1.0f, 2.0f), "on a dead unit");
            Expect.Equal(0, sim.World.QueueOf(corpse.Handle).Length, "nothing queued on it");
        }

        /// <summary>A paused unit answers false to every immediate order but a stop, by string and by id, to a place and on a unit: no order is given and no event comes, and once unpaused the same order is taken. A stop answers true with its event and leaves the unit's current order as it was, the stunned order (seen 12-15).</summary>
        public static void OrderRefusedPaused(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var unit = Make(Walker, Player.One, 0.0f, 0.0f);
            var other = Make(Walker, Player.Two, 500.0f, 0.0f);
            unit.IsPaused = true;
            Expect.True(!unit.OrderAt(Orders.Move, 100.0f, 0.0f), "a place order");
            Expect.True(!unit.Order(Orders.HoldPosition), "a hold position");
            Expect.True(!unit.OrderOn(Orders.Attack, other), "a target order");
            Expect.True(!unit.OrderAt(851986, 100.0f, 0.0f), "a place order by id");
            Expect.True(!unit.Order(851993), "a hold position by id");
            Expect.True(!unit.OrderOn(851983, other), "a target order by id");
            Expect.Equal(0, sim.OrdersOf(unit), "no order event");
            Expect.True(unit.LastOrder == null, "no order given");

            unit.IsPaused = false;
            Expect.True(unit.OrderAt(Orders.Move, 1000.0f, 0.0f), "taken once unpaused");
            Expect.Equal(1, sim.OrdersOf(unit), "with its event");

            unit.IsPaused = true;
            Expect.True(unit.Order(Orders.Stop), "a stop is taken");
            Expect.True(unit.Order(851972), "and by id");
            Expect.Equal(851973, unit.CurrentOrderId, "the current order stays the stunned order, which a paused unit reads");
        }

        /// <summary>A dead unit answers false to every immediate order, a stop too, with no event and no order (seen 12-15).</summary>
        public static void OrderRefusedDead(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var unit = Make(Walker, Player.One, 0.0f, 0.0f);
            var other = Make(Walker, Player.Two, 500.0f, 0.0f);
            unit.Kill();
            Expect.True(!unit.Order(Orders.Stop), "a stop");
            Expect.True(!unit.Order(851972), "a stop by id");
            Expect.True(!unit.OrderAt(Orders.Move, 100.0f, 0.0f), "a place order");
            Expect.True(!unit.OrderOn(Orders.Attack, other), "a target order");
            Expect.True(!unit.OrderAt(851986, 100.0f, 0.0f), "a place order by id");
            Expect.True(!unit.OrderOn(851983, other), "a target order by id");
            Expect.Equal(0, sim.OrdersOf(unit), "no order event");
            Expect.Equal("", unit.CurrentOrder, "no current order");
        }

        /// <summary>A stunned unit takes an order and its event, does nothing while stunned and carries out the last order given when the stun ends; a build order is refused (seen 12-15).</summary>
        public static void OrderToStunnedUnit(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var unit = Make(Walker, Player.One, 0.0f, 0.0f);
            sim.World.GameBuffs.Give(unit.Handle, ObjectTypes.FourCC("BPSE"), 2.0f);
            Expect.True(unit.OrderAt(Orders.Move, 1000.0f, 0.0f), "a move is taken");
            Expect.True(unit.OrderAt(Orders.Move, 0.0f, 1000.0f), "and a second");
            Expect.Equal(2, sim.OrdersOf(unit), "each with its event");
            Expect.True(!sim.World.OrderBuild(unit.Handle, ObjectTypes.FourCC("hhou"), 300.0f, 300.0f), "a build order is refused");
            Expect.Equal(2, sim.OrdersOf(unit), "with no event");
            sim.Run(1.0f);
            Expect.True(unit.X == 0.0f && unit.Y == 0.0f, "it does not move while stunned");
            sim.Run(2.0f);
            Expect.True(unit.Y > 0.0f && unit.X == 0.0f, "the last order runs when the stun ends");
        }

        /// <summary>The simulation keeps a unit's LastOrder for every kind of order though the map never reads it: a place, a target, none, and each by id.</summary>
        public static void LastOrderKept(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 100.0f, MoveSpeed = 200.0f });
            var unit = Make(Attacker, Player.One, 10.0f, 20.0f);
            var enemy = Make(Target, Player.Two, 3000.0f, 4000.0f);
            Expect.True(unit.LastOrder == null, "none before an order");

            unit.OrderAt(Orders.Attack, 300.0f, 400.0f);
            var place = unit.LastOrder!;
            Expect.Equal("attack", place.Name, "a place order's name");
            Expect.True(place.Kind == OrderKind.Place, "its kind");
            Expect.Near(300.0f, place.X, "its X");
            Expect.Near(400.0f, place.Y, "its Y");

            unit.OrderOn(Orders.Attack, enemy);
            var target = unit.LastOrder!;
            Expect.True(target.Kind == OrderKind.Target, "a target order's kind");
            Expect.Same(enemy, target.Target, "its target");
            Expect.Near(3000.0f, target.X, "its X");
            Expect.Same(place, target.Previous, "and the order before it");

            unit.Order(Orders.HoldPosition);
            var none = unit.LastOrder!;
            Expect.Equal("holdposition", none.Name, "an order with no place and no target");
            Expect.True(none.Kind == OrderKind.None, "its kind");
            Expect.Near(10.0f, none.X, "the unit's X");

            unit.OrderAt(851986, 70.0f, 80.0f);
            Expect.Equal("move", unit.LastOrder!.Name, "a place order by id");
            Expect.Near(80.0f, unit.LastOrder!.Y, "its Y");
            unit.OrderOn(851983, enemy);
            Expect.Same(enemy, unit.LastOrder!.Target, "a target order by id");
            Expect.Equal(851983, unit.LastOrder!.Id, "its id");
            unit.Order(851993);
            Expect.Equal("holdposition", unit.LastOrder!.Name, "an order by id with no place and no target");
        }

        /// <summary>An attack chases to its range, swings every cooldown with no randomness and armor 0, kills at a known step with Moonwell's death reactions naming the attacker, and the attacker is idle the step after.</summary>
        public static void Duel(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 100.0f, MoveSpeed = 300.0f, AttackRange = 128.0f, AttackCooldown = 1.0f, Damage = 10, DamageDice = 1, DamageSides = 1 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 50.0f, MoveSpeed = 200.0f });
            var attacker = Make(Attacker, Player.One, 0.0f, 0.0f);
            var target = Make(Target, Player.Two, 400.0f, 0.0f);
            var killer = attacker.Add(new CreditEars());
            var dying = target.Add(new CreditEars());
            NoSizes(sim, attacker, target);
            attacker.OrderOn("attack", target); // stamped 1, ready at 9
            // It chases 6 a step (300 / 50) from step 9: 400 - 6 x 45 = 130 away at step 53, then max(128, 124) = 128 at 54.
            Steps(sim, 54);
            Expect.Near(272.0f, attacker.X, "chased to its range"); // 400 - 128
            Expect.Near(50.0f, target.Life, "no swing while chasing");
            Steps(sim, 1); // step 55: in range, a swing of 10 + 1d1 = 11
            Expect.Near(39.0f, target.Life, "the first swing at step 55"); // 50 - 11
            // Swings every StepsOf(1.0) = 50 steps: 105, 155, 205, 255 leave 28, 17, 6, then -5, which kills at 255.
            Expect.True(sim.RunUntil(() => !target.IsAlive, 10.0f), "the target dies");
            Expect.Near(5.1f, sim.Time, "at step 255"); // 255 / 50
            Expect.Equal(5, dying.Taken, "after five hits");
            Expect.Same(attacker, dying.Killer, "its OnDeath names the attacker");
            Expect.Same(target, killer.Killed, "the attacker's OnKill runs");
            Expect.Equal("attack", attacker.CurrentOrder, "the attacker notices at its next step");
            Steps(sim, 1); // step 256
            Expect.Equal("", attacker.CurrentOrder, "idle at step 256");
            Expect.Near(272.0f, attacker.X, "where it fought");
        }

        /// <summary>One swing of 100 on armor 2 and on armor -2 deals the game's 89.29 and 111.64, as an attack.</summary>
        public static void Armor(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 100.0f, MoveSpeed = 300.0f, AttackRange = 200.0f, AttackCooldown = 2.0f, Damage = 100 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f, Armor = 2.0f });
            sim.SetNumbers(OtherTarget, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f, Armor = -2.0f });
            var first = Make(Attacker, Player.One, 0.0f, 0.0f);
            var second = Make(Attacker, Player.One, 0.0f, 1000.0f);
            var armored = Make(Target, Player.Two, 100.0f, 0.0f);
            var bare = Make(OtherTarget, Player.Two, 100.0f, 1000.0f);
            var armoredHits = armored.Add(new HitLog());
            var bareHits = bare.Add(new HitLog());
            first.OrderOn("attack", armored);
            second.OrderOn("attack", bare);
            Steps(sim, 9); // both ready at 9 and in range (100 of 200), so both swing at 9
            Expect.Equal(1, armoredHits.Amounts.Count, "one swing on armor 2");
            Expect.Near(89.2857f, armoredHits.Amounts[0], "100 on armor 2"); // 100 x (1 - 0.12 / 1.12), the game's 89.29
            Expect.Near(910.7143f, armored.Life, "its life"); // 1000 - 89.2857
            Expect.Equal(1, armoredHits.Attacks, "dealt as an attack");
            Expect.Equal(1, bareHits.Amounts.Count, "one swing on armor -2");
            Expect.Near(111.64f, bareHits.Amounts[0], "100 on armor -2"); // 100 x (2 - 0.94^2) = 100 x 1.1164
            Expect.Near(888.36f, bare.Life, "its life"); // 1000 - 111.64
        }

        /// <summary>A fight with dice gives the same hits and death for the same seed, and others for another seed; each swing is 5 plus two draws of new Dice(seed).Int(1, 6), in swing order.</summary>
        public static void Seed(FakeWorld world)
        {
            var once = Fight(1);
            var again = Fight(1);
            var other = Fight(3);

            // Dice(1) draws 2, 6, 5, 1, 1, 4, 3, 4: swings of 13, 11, 10, 12, then 12, 10, 15, 15, 11, 13, 15, 11, 11, 16, 14
            // make 189 after 15, so the 16th (14) kills the 200.
            Expect.Equal(16, once.Amounts.Count, "seed 1 kills in 16 swings");
            Expect.Near(13.0f, once.Amounts[0], "seed 1's first swing"); // 5 + 2 + 6
            Expect.Near(11.0f, once.Amounts[1], "its second"); // 5 + 5 + 1
            Expect.Near(10.0f, once.Amounts[2], "its third"); // 5 + 1 + 4
            Expect.Near(7.68f, once.DiedAt, "at step 384"); // swings every 25 steps from 9: 9 + 25 x 15 = 384, / 50
            Expect.Equal(once.Amounts.Count, again.Amounts.Count, "the same seed, the same swings");
            for (var i = 0; i < once.Amounts.Count; i++)
            {
                Expect.Near(once.Amounts[i], again.Amounts[i], "the same seed's swing " + i);
            }

            Expect.Near(once.DiedAt, again.DiedAt, "and the same death");

            // Dice(3) draws 4, 6, 4, 1, 1, 2, 6, 1: swings of 15, 10, 8, 12, then 12, 15, 12, 13, 15, 14, 11, 16, 9, 14, 9, 9
            // make 194 after 16, so the 17th (14) kills.
            Expect.Equal(17, other.Amounts.Count, "seed 3 kills in 17 swings");
            Expect.Near(15.0f, other.Amounts[0], "another seed, another first swing"); // 5 + 4 + 6
            Expect.Near(8.18f, other.DiedAt, "at step 409"); // 9 + 25 x 16 = 409, / 50
            DrawnInOrder(once, 1);
            DrawnInOrder(other, 3);
        }

        /// <summary>One attacker of 5 + 2d6 every 0.5 s, in range, against 200 life with armor 0, under a seed, until the death.</summary>
        private static HitLog Fight(int seed)
        {
            var sim = Simulation.Start(seed);
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 100.0f, MoveSpeed = 300.0f, AttackRange = 200.0f, AttackCooldown = 0.5f, Damage = 5, DamageDice = 2, DamageSides = 6 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 200.0f, MoveSpeed = 200.0f });
            var attacker = Make(Attacker, Player.One, 0.0f, 0.0f);
            var target = Make(Target, Player.Two, 100.0f, 0.0f);
            var hits = target.Add(new HitLog());
            attacker.OrderOn("attack", target); // ready at 9, in range: swings at 9, 34, 59, ...
            Expect.True(sim.RunUntil(() => !target.IsAlive, 20.0f), "the target dies with seed " + seed);
            hits.DiedAt = sim.Time;
            return hits;
        }

        /// <summary>Checks each hit against 5 plus two draws of the seed's own dice, in order, as the play draws them.</summary>
        private static void DrawnInOrder(HitLog hits, int seed)
        {
            var dice = new Dice(seed);
            for (var i = 0; i < hits.Amounts.Count; i++)
            {
                var raw = 5 + dice.Int(1, 6) + dice.Int(1, 6);
                Expect.Near(raw, hits.Amounts[i], "seed " + seed + "'s swing " + i);
            }
        }

        /// <summary>An idle unit attacks the nearest enemy within its acquisition range, skipping one beyond it, an ally and Neutral Passive, silently: no order call, no order event, not counted, not held.</summary>
        public static void Acquire(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10, AcquisitionRange = 500.0f });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            Player.One.MakeAllies(Player.Three);
            var heard = Game.Instance.Add(new OrderedGame());
            var guard = Make(Attacker, Player.One, 0.0f, 0.0f);
            var near = Make(Target, Player.Two, 400.0f, 0.0f);
            var far = Make(Target, Player.Two, -600.0f, 0.0f);
            var ally = Make(Target, Player.Three, 0.0f, 100.0f);
            var passive = Make(Target, Player.NeutralPassive, 0.0f, -50.0f);
            NoSizes(sim, guard, near, far, ally, passive);
            // Step 1: the nearest enemy within 500 is near (400); the ally (100), Neutral Passive (50) and far (600) are not.
            Steps(sim, 1);
            Expect.Equal("attack", guard.CurrentOrder, "it acquires near");
            Expect.Equal(0, sim.OrdersOf(guard), "not counted");
            Expect.Near(0.0f, sim.StoodOf(guard), "nor held");
            Expect.Equal(0, sim.World.Orders.Count, "no order call");
            Expect.True(heard.Heard == null, "and no order event");
            // From step 2 it chases 6 a step: max(100, 400 - 6 x 50) = 100 away at step 51.
            Steps(sim, 50);
            Expect.Near(300.0f, guard.X, "it chased near to its range"); // 400 - 100
            Expect.Near(1000.0f, near.Life, "no swing yet");
            Steps(sim, 1); // step 52: a swing of 10
            Expect.Near(990.0f, near.Life, "near takes the swing");
            Expect.Near(1000.0f, far.Life, "far is left");
            Expect.Near(1000.0f, ally.Life, "the ally is left");
            Expect.Near(1000.0f, passive.Life, "Neutral Passive is left");
        }

        /// <summary>An attack order to a point fights an enemy met on the way, then walks on and ends on the point, idle; the fight is no order.</summary>
        public static void AttackMove(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 0.5f, Damage = 50, AcquisitionRange = 300.0f });
            sim.SetNumbers(Target, new UnitNumbers { Life = 120.0f, MoveSpeed = 200.0f });
            var raider = Make(Attacker, Player.One, 0.0f, 0.0f);
            var foe = Make(Target, Player.Two, 610.0f, 0.0f);
            NoSizes(sim, raider, foe);
            // Ready at 9. A walk of 764 is ceil(764 x 50 / 300) = ceil(127.33) = 128 steps of 5.96875 (exact in floats):
            // 304.41 at step 59 (51 steps), 305.59 from the foe; 310.375 at step 60 (52 steps), 299.625 from it, within 300.
            raider.OrderAt("attack", 764.0f, 0.0f);
            // Step 61 finds it and chases 6 a step: 299.625 - 6 x 33 = 101.625 at step 93, then 100 away (at 510) at step 94.
            // Swings of 50 at 95, 120 and 145 (cooldown 25 steps) leave 70, 20, then -30, which kills at 145.
            Expect.True(sim.RunUntil(() => !foe.IsAlive, 10.0f), "the foe met on the way dies");
            Expect.Near(2.9f, sim.Time, "at step 145"); // 145 / 50
            Expect.Near(510.0f, raider.X, "where it fought, short of the point"); // 610 - 100
            Expect.Equal("attack", raider.CurrentOrder, "still on its way");
            // From step 146 it walks on: 254 to go, ceil(254 x 50 / 300) = ceil(42.33) = 43 steps, arriving at 146 + 42 = 188.
            Expect.True(sim.RunUntil(() => raider.CurrentOrder == "", 10.0f), "it arrives");
            Expect.Near(3.76f, sim.Time, "at step 188"); // 188 / 50
            Expect.True(raider.X == 764.0f && raider.Y == 0.0f, "on the point, not " + raider.X + ", " + raider.Y);
            Expect.Equal(1, sim.OrdersOf(raider), "the fight on the way is no order");
        }

        /// <summary>Hold position never moves, though an enemy is within its acquisition range, and swings only at one within its attack range, every cooldown.</summary>
        public static void HoldPosition(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 150.0f, AttackCooldown = 1.0f, Damage = 20, AcquisitionRange = 1000.0f });
            sim.SetNumbers(Target, new UnitNumbers { Life = 100.0f, MoveSpeed = 200.0f });
            var holder = Make(Attacker, Player.One, 0.0f, 0.0f);
            var away = Make(Target, Player.Two, 400.0f, 0.0f);
            holder.Order("holdposition"); // ready at 9
            Steps(sim, 60);
            Expect.True(holder.X == 0.0f && holder.Y == 0.0f, "it never moves to one 400 away");
            Expect.Near(100.0f, away.Life, "nor swings at one beyond its range of 150");
            var close = Make(Target, Player.Two, 100.0f, 0.0f); // after step 60, 100 away
            Steps(sim, 1); // step 61: a swing of 20 at the nearest within 150
            Expect.Near(80.0f, close.Life, "it swings at one in range"); // 100 - 20
            Steps(sim, 49); // step 110; the next swing is at 61 + StepsOf(1.0) = 111
            Expect.Near(80.0f, close.Life, "not before its cooldown");
            Steps(sim, 1); // step 111
            Expect.Near(60.0f, close.Life, "the second swing at step 111"); // 80 - 20
            Expect.True(holder.X == 0.0f && holder.Y == 0.0f, "still where it stood");
            Expect.Near(100.0f, away.Life, "the one away is untouched");
            Expect.Equal("", holder.CurrentOrder, "it keeps holding, its order reading 0 as the game's does");
            Expect.Equal(1, sim.OrdersOf(holder), "one order");
        }

        /// <summary>A stop leaves the unit idle and standing; it is counted and held like any order, and after the hold the idle unit acquires an enemy near.</summary>
        public static void Stop(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10, AcquisitionRange = 500.0f });
            sim.SetNumbers(Target, new UnitNumbers { Life = 100.0f, MoveSpeed = 200.0f });
            var unit = Make(Attacker, Player.One, 0.0f, 0.0f);
            unit.OrderAt("move", 1000.0f, 0.0f); // ready at 9; ceil(1000 x 50 / 300) = ceil(166.67) = 167 steps
            Steps(sim, 20); // 12 walking steps
            var stood = 1000.0f * 12.0f / 167.0f; // 71.86
            Expect.Near(stood, unit.X, "walking");
            unit.Order("stop"); // stamped 21, ready at 29
            Expect.Equal("", unit.CurrentOrder, "idle at once");
            Make(Target, Player.Two, 400.0f, 0.0f); // 328.14 away, within 500
            Steps(sim, 8); // steps 21 to 28, held
            Expect.Equal("", unit.CurrentOrder, "it acquires nothing while held");
            Expect.Near(stood, unit.X, "and stands");
            Steps(sim, 1); // step 29
            Expect.Equal("attack", unit.CurrentOrder, "after the hold it acquires the enemy near");
            Expect.Equal(2, sim.OrdersOf(unit), "the stop is counted");
            Expect.Near(0.32f, sim.StoodOf(unit), "and held"); // 8 + 8 = 16 steps x 0.02
            Expect.Near(stood, unit.X, "it moves only from step 30");
        }

        /// <summary>Start(map) starts the map as the game would: its slots playing on their teams, its game component started once, its player component on each playing slot, and the units its code makes played.</summary>
        public static void MapStart(FakeWorld world)
        {
            var sim = Simulation.Start(new MarchMap());
            ObjectTypes.Unit<Marcher>(MarcherType, () => new Marcher());
            sim.SetNumbers(MarcherType, new UnitNumbers { Life = 100.0f, MoveSpeed = 250.0f });
            Expect.True(Player.One.SlotState == SlotState.Playing && Player.Two.SlotState == SlotState.Playing && Player.Three.SlotState == SlotState.Playing, "the three slots play");
            Expect.True(Player.Four.SlotState != SlotState.Playing, "a slot the map does not list does not");
            Expect.True(Player.Two.Controller == Controller.Computer && Player.Two.Race == Race.Orc, "slot 1 is an orc computer");
            Expect.True(Player.One.IsAlly(Player.Three) && Player.Three.IsAlly(Player.One), "Blue's slots are allies");
            Expect.True(Player.One.IsEnemy(Player.Two) && Player.Two.IsEnemy(Player.Three), "Red is their enemy");
            Expect.Equal(1, Player.One.GetAll<MarchSeat>().Count, "player one's component");
            Expect.Equal(1, Player.Two.GetAll<MarchSeat>().Count, "player two's");
            Expect.Equal(1, Player.Three.GetAll<MarchSeat>().Count, "player three's");
            Expect.Equal(0, Player.Four.ComponentCount, "none for a slot not playing");
            var start = Game.Instance.GetAll<MarchStart>()[0];
            Expect.Equal(1, start.Starts, "the game started");

            Steps(sim, 5); // the Marcher is made at 0.1 s, in step 5's timers
            Expect.True(start.Made is Marcher, "the start made a Marcher");
            var marcher = start.Made!;
            Expect.Near(100.0f, marcher.Life, "seeded from its numbers");
            marcher.OrderAt("move", 250.0f, 0.0f); // stamped 6, ready at 14; ceil(250 x 50 / 250) = 50 steps, 14 to 63
            Steps(sim, 33); // steps 6 to 38: 25 walking steps
            Expect.Near(125.0f, marcher.X, "it walks"); // 250 x 25 / 50
            Expect.True(sim.RunUntil(() => marcher.CurrentOrder == "", 2.0f), "and arrives");
            Expect.Near(1.26f, sim.Time, "at step 63"); // 63 / 50
            Expect.Equal(1, start.Starts, "the game started once");
        }

        /// <summary>Start(map, components) starts the components given in place of the map's own, each hearing OnGameStart once; the map's slots and player components stay, and an empty list starts none.</summary>
        public static void MapComponents(FakeWorld world)
        {
            var standIn = new StandInStart();
            Simulation.Start(new MarchMap(), components: new List<GameComponent> { standIn });
            Expect.Equal(1, standIn.Starts, "the given component started once");
            Expect.Equal(1, Game.Instance.GetAll<StandInStart>().Count, "on the game");
            Expect.Equal(0, Game.Instance.GetAll<MarchStart>().Count, "the map's own is left out");
            Expect.Equal(1, Player.Two.GetAll<MarchSeat>().Count, "the map's player components stay");
            Expect.True(Player.One.IsAlly(Player.Three) && Player.One.IsEnemy(Player.Two), "and its teams");

            Simulation.Start(new MarchMap(), components: new List<GameComponent>());
            Expect.True(Game.Instance.GetAll<StandInStart>().Count == 0 && Game.Instance.GetAll<MarchStart>().Count == 0, "an empty list starts none");
            Expect.Equal(1, Player.One.GetAll<MarchSeat>().Count, "the player components still");
        }

        /// <summary>A map started with its own components keeps the order a player brain gave a unit as its LastOrder when the order is worth giving again (a move is), and not a harvest, which is not.</summary>
        public static void BrainOrderIsKept(FakeWorld world)
        {
            var sim = Simulation.Start<HarvestMap>(components: new List<GameComponent>());
            var worker = Unit.Of(sim.World.NewUnit(ObjectTypes.FourCC("hpea"), 0))!;
            var mine = Unit.Of(sim.World.NewUnit(ObjectTypes.FourCC("ngol"), 15))!;
            sim.World.PlaceUnit(mine.Handle, 900f, 0f);
            HarvestOrderBrain.Worker = worker;
            HarvestOrderBrain.Mine = mine;
            sim.Run(0.04f);
            Expect.True(worker.LastOrder != null, "the brain's move is kept");
            Expect.Equal(Orders.Move, worker.LastOrder!.Name, "it is the move");
            sim.Run(0.5f);
            HarvestOrderBrain.Worker = null;
            HarvestOrderBrain.Mine = null;
            Expect.Equal(Orders.Harvest, worker.CurrentOrder, "the worker harvests");
            Expect.Equal(Orders.Move, worker.LastOrder!.Name, "the harvest is not worth giving again: the move stays the last");
        }

        /// <summary>Find answers from the simulated units: those in range, alive and shown, at the place they walked to.</summary>
        public static void FindsUnits(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var near = Make(Walker, Player.One, 100.0f, 0.0f);
            var far = Make(Walker, Player.Two, 1000.0f, 0.0f);
            var found = Find.InRange<Unit>(0.0f, 0.0f, 300.0f);
            Expect.True(found.Count == 1 && found[0] == near, "the near unit alone, not " + found.Count);
            Expect.True(Find.Closest<Unit>(1000.0f, 0.0f, 100.0f) == far, "the far one where it stands");

            far.OrderAt("move", 200.0f, 0.0f);
            Expect.True(sim.RunUntil(() => far.CurrentOrder == "", 5.0f), "it walks in");
            sim.Run(0.2f); // past a CellCheck
            Expect.Equal(2, Find.InRange<Unit>(0.0f, 0.0f, 300.0f).Count, "both once it stands at 200");
            near.Kill();
            sim.Run(0.2f);
            found = Find.InRange<Unit>(0.0f, 0.0f, 300.0f);
            Expect.True(found.Count == 1 && found[0] == far, "the dead one has no place");
        }

        /// <summary>An interaction meets a unit that walks into its range and parts from it when it walks out.</summary>
        public static void Interacts(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, WalkerNumbers());
            var holder = Make(Walker, Player.One, 0.0f, 0.0f);
            var other = Make(Walker, Player.Two, 1000.0f, 0.0f);
            var aura = holder.Interact(new SimulatedAura(), Game.Instance);
            sim.Run(1.0f);
            Expect.Equal(0, aura.Meets, "none while it is 1000 away");

            other.OrderAt("move", 200.0f, 0.0f);
            Expect.True(sim.RunUntil(() => other.CurrentOrder == "", 5.0f), "it walks in");
            sim.Run(1.0f); // two ticks
            Expect.Equal(1, aura.Meets, "met once within 300");
            Expect.Equal(0, aura.Parts, "and not parted");

            other.OrderAt("move", 1000.0f, 0.0f);
            Expect.True(sim.RunUntil(() => other.CurrentOrder == "", 5.0f), "it walks out");
            sim.Run(1.0f);
            Expect.Equal(1, aura.Parts, "parted once it left");
        }

        /// <summary>Alive counts the units a player owns that the fake made, alive and not removed, before and after a death and a removal.</summary>
        public static void Alive(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Target, new UnitNumbers { Life = 100.0f, MoveSpeed = 200.0f });
            var mine = Make(Target, Player.One, 0.0f, 0.0f);
            Make(Target, Player.One, 100.0f, 0.0f);
            var theirs = Make(Target, Player.Two, 0.0f, 500.0f);
            Make(Unplayed, Player.Two, 100.0f, 500.0f);
            Steps(sim, 1);
            Expect.Equal(2, sim.Alive(Player.One), "player one's two");
            Expect.Equal(2, sim.Alive(Player.Two), "player two's two, the one with no numbers too");
            Expect.Equal(0, sim.Alive(Player.Three), "none for a player with no units");
            mine.Kill();
            Expect.Equal(1, sim.Alive(Player.One), "one after a death");
            theirs.Remove();
            Expect.Equal(1, sim.Alive(Player.Two), "one after a removal");
            Steps(sim, 1);
            Expect.Equal(1, sim.Alive(Player.One), "the dead stay out");
            Expect.Equal(1, sim.Alive(Player.Two), "the removed stay out");
        }

        /// <summary>Smart on an enemy attacks it; on an ally it walks to where the ally stood when ordered; on a point it walks there.</summary>
        public static void Smart(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            var hunter = Make(Attacker, Player.One, 0.0f, 0.0f);
            var enemy = Make(Target, Player.Two, 300.0f, 0.0f);
            var follower = Make(Attacker, Player.One, 0.0f, 1000.0f);
            var friend = Make(Target, Player.One, 0.0f, 1250.0f);
            var walker = Make(Attacker, Player.One, 0.0f, 2000.0f);
            NoSizes(sim, hunter, enemy);
            hunter.OrderOn("smart", enemy); // each stamped 1, ready at 9
            follower.OrderOn("smart", friend);
            friend.PlaceAt(500.0f, 1250.0f); // the friend leaves; the follower walks to where it stood
            walker.OrderAt("smart", 300.0f, 2000.0f);

            // The hunter chases 6 a step from 9: 300 - 6 x 33 = 102 away at step 41, then max(100, 96) = 100 at 42.
            Steps(sim, 42);
            Expect.Near(200.0f, hunter.X, "the hunter chased to its range");
            Expect.Near(1000.0f, enemy.Life, "no swing while chasing");
            Steps(sim, 1); // step 43
            Expect.Near(990.0f, enemy.Life, "smart on an enemy attacks it");
            Expect.Equal("smart", hunter.CurrentOrder, "with the smart order");

            // The follower walks 250 at 300: ceil(250 x 50 / 300 - 0.0001) = ceil(41.67) = 42 steps, 9 to 50.
            Steps(sim, 7); // step 50
            Expect.True(follower.X == 0.0f && follower.Y == 1250.0f, "smart on an ally walks to where it stood, not " + follower.X + ", " + follower.Y);
            Expect.Equal("", follower.CurrentOrder, "and ends there");
            Expect.Near(1000.0f, friend.Life, "the ally is not attacked");

            // The walker walks 300 at 300: ceil(50 - 0.0001) = 50 steps, 9 to 58.
            Steps(sim, 7); // step 57
            Expect.Equal("smart", walker.CurrentOrder, "smart on a point walks");
            Steps(sim, 1); // step 58
            Expect.True(walker.X == 300.0f && walker.Y == 2000.0f, "to the point, not " + walker.X + ", " + walker.Y);
            Expect.Equal("", walker.CurrentOrder, "and ends there");
        }

        /// <summary>An attack ends when its target is removed.</summary>
        public static void RemovedTarget(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 150.0f, AttackCooldown = 1.0f, Damage = 10 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            var attacker = Make(Attacker, Player.One, 0.0f, 0.0f);
            var target = Make(Target, Player.Two, 100.0f, 0.0f);
            attacker.OrderOn("attack", target); // ready at 9, in range (100 of 150): a swing at 9, the next at 59
            Steps(sim, 20);
            Expect.Near(990.0f, target.Life, "one swing");
            Expect.Equal("attack", attacker.CurrentOrder, "attacking");
            target.Remove();
            Steps(sim, 1); // step 21
            Expect.Equal("", attacker.CurrentOrder, "the attack ends when its target is removed");
            Expect.Equal(0, sim.Alive(Player.Two), "the target is gone");
        }

        /// <summary>An order given in a damage reaction inside a swing is stamped with the next step: the unit stands exactly 8 steps, though the play reaches it later in the same step.</summary>
        public static void ReactionOrder(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 150.0f, AttackCooldown = 2.0f, Damage = 10 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            sim.SetNumbers(Walker, WalkerNumbers());
            var attacker = Make(Attacker, Player.One, 0.0f, 0.0f);
            var target = Make(Target, Player.Two, 100.0f, 0.0f);
            var walker = Make(Walker, Player.One, 0.0f, 500.0f); // made after the attacker: the play reaches it after the swing
            target.Add(new OrderOnHit { Walker = walker });
            attacker.OrderOn("attack", target); // ready at 9; its swing at 9 orders the walker, stamped 10, ready at 18
            Steps(sim, 17);
            Expect.Equal("move", walker.CurrentOrder, "ordered in the reaction");
            Expect.Near(0.0f, walker.X, "it stands steps 10 to 17");
            Steps(sim, 1); // step 18; a walk of 250 at 270 is ceil(250 x 50 / 270 - 0.0001) = ceil(46.30) = 47 steps
            Expect.Near(250.0f * 1.0f / 47.0f, walker.X, "it walks from step 18"); // 5.32
            Expect.Near(0.16f, sim.StoodOf(walker), "it stood exactly 8 steps"); // 8 x 0.02
            Expect.Equal(1, sim.OrdersOf(walker), "one order");
        }

        /// <summary>Three attackers on one target all swing; its death fires once, and all three are idle the step after.</summary>
        public static void ManyAttackers(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 150.0f, AttackCooldown = 1.0f, Damage = 10 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 55.0f, MoveSpeed = 200.0f });
            var first = Make(Attacker, Player.One, 0.0f, 0.0f);
            var second = Make(Attacker, Player.One, 0.0f, 100.0f); // 141.4 from the target, in range
            var third = Make(Attacker, Player.One, 0.0f, -100.0f);
            var target = Make(Target, Player.Two, 100.0f, 0.0f);
            var hits = target.Add(new HitLog());
            var deaths = target.Add(new DeathCount());
            first.OrderOn("attack", target); // all ready at 9
            second.OrderOn("attack", target);
            third.OrderOn("attack", target);
            Steps(sim, 9); // step 9: 55 - 10 x 3 = 25
            Expect.Equal(3, hits.Amounts.Count, "all three swing at 9");
            Expect.Near(25.0f, target.Life, "25 left");
            Steps(sim, 50); // step 59: 15, 5, then the third's -5 kills
            Expect.True(!target.IsAlive, "the target dies at 59");
            Expect.Equal(6, hits.Amounts.Count, "after six swings");
            Expect.Equal(1, deaths.Deaths, "its death fires once");
            Expect.Same(third, deaths.Killer, "the third swing killed");
            Expect.Equal("attack", first.CurrentOrder, "the first notices at its next step");
            Steps(sim, 1); // step 60
            Expect.Equal("", first.CurrentOrder, "the first is idle");
            Expect.Equal("", second.CurrentOrder, "the second is idle");
            Expect.Equal("", third.CurrentOrder, "the third is idle");
            Steps(sim, 60);
            Expect.Equal(6, hits.Amounts.Count, "and nothing swings at the dead");
            Expect.Equal(1, deaths.Deaths, "which dies once");
        }

        /// <summary>The map's own random numbers (Game.Random) repeat for the same seed: they are new Dice(seed + 1)'s.</summary>
        public static void MapDraws(FakeWorld world)
        {
            var first = Draws(5);
            var again = Draws(5);
            var other = Draws(6);
            var dice = new Dice(6);
            var differs = false;
            for (var i = 0; i < first.Count; i++)
            {
                Expect.Equal(dice.Int(1, 1000000), first[i], "seed 5's draw " + i + " is Dice(6)'s");
                Expect.Equal(first[i], again[i], "the same seed, the same draw " + i);
                differs = differs || first[i] != other[i];
            }

            Expect.True(differs, "another seed draws others");
        }

        /// <summary>Five of the map's draws from 1 to 1000000 in a simulation started with a seed.</summary>
        private static List<int> Draws(int seed)
        {
            Simulation.Start(seed);
            var drawn = new List<int>();
            for (var i = 0; i < 5; i++)
            {
                drawn.Add(Game.Random.Int(1, 1000000));
            }

            return drawn;
        }

        /// <summary>A cast with no target is counted and held, ends at the unit's first ready step, and the unit then acquires an enemy.</summary>
        public static void SpellEnds(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10, AcquisitionRange = 500.0f });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            sim.World.SetAbilityOrder(Flames, "immolation");
            var caster = Make(Attacker, Player.One, 0.0f, 0.0f);
            caster.AddAbility(Flames);
            caster.Order("immolation"); // stamped 1, ready at 9
            Make(Target, Player.Two, 300.0f, 0.0f);
            Steps(sim, 8);
            Expect.Equal("immolation", caster.CurrentOrder, "held to step 8");
            Steps(sim, 1); // step 9
            Expect.Equal("", caster.CurrentOrder, "the spell order ends at its first ready step");
            Steps(sim, 1); // step 10
            Expect.Equal("attack", caster.CurrentOrder, "then the unit acquires");
            Expect.Equal(1, sim.OrdersOf(caster), "the spell is counted");
            Expect.Near(0.16f, sim.StoodOf(caster), "and held");
        }

        /// <summary>The fake's order ids are the game's (seen 11-14): its OrderId in any case, 0 for a string the game read 0 for and for one it does not know, "challengingcall" giving taunt's id; its OrderId2String the game's name. Off the play, an order is the unit's current one. A string the game has no order for, and none of the unit's abilities has, answers false and changes nothing.</summary>
        public static void OrderNames(FakeWorld world)
        {
            var unit = world.NewUnit(Numbered);
            Expect.Equal(851971, Ordered(world, unit, "smart"), "the first base order");
            Expect.Equal(852711, Ordered(world, unit, "witheringfire"), "the last spell order");
            Expect.Equal(852095, Ordered(world, unit, "ThunderBolt"), "in any case");
            Expect.Equal(852551, Ordered(world, unit, "Carrionscarabs"), "as the ability data writes it");
            Expect.Equal("carrionscarabs", world.OrderName(852551), "named in lower case");
            Expect.Equal(852520, Ordered(world, unit, "challengingcall"), "taunt's id");
            Expect.Equal("taunt", world.OrderName(852520), "named taunt");
            var idle = world.NewUnit(Numbered);
            Expect.True(!world.OrderUnit(idle, "manashield"), "a string the game read 0 for is refused");
            Expect.Equal(0, world.CurrentOrderOf(idle), "and leaves the unit idle");
            Expect.True(!world.OrderUnitAt(idle, "mvoe", 10.0f, 10.0f), "a string the game does not know is refused too");
            Expect.True(!world.OrderUnitOn(idle, "mvoe", unit), "at a target as well");
            Expect.Equal(0, world.CurrentOrderOf(idle), "the unit still idle");
            Expect.True(!world.OrderUnit(unit, "mvoe") && world.CurrentOrderOf(unit) == 852520, "a busy unit goes on with what it was doing");
            var own = ObjectTypes.FourCC("A0N1");
            world.SetAbilityOrder(own, "mycast");
            world.SetAbilityLevel(idle, own, 1);
            Expect.True(world.OrderUnit(idle, "MyCast"), "the order string of an ability the unit has is taken, in any case");
            Expect.Equal(0, world.CurrentOrderOf(idle), "with the id 0 the game's table gives it");
            Expect.Equal("holybolt", world.OrderName(852092), "a spell's name");
            Expect.Equal("", world.OrderName(0), "no name for 0");
        }

        /// <summary>The id a unit reads after an order with no target.</summary>
        private static int Ordered(FakeWorld world, unit unit, string order)
        {
            world.OrderUnit(unit, order);
            return world.CurrentOrderOf(unit);
        }

        /// <summary>
        /// A cast of an ability the unit has, by its order string in any case, is taken with its order event, counted and held 8
        /// steps like any order (decision 314); at its first ready step its cooldown starts and its mana cost is spent, those of
        /// the ability's level on the unit, and the unit is left idle, as the game leaves it at a cast's end (seen 11-14); it
        /// acquires the step after. What the spell does is the game's.
        /// </summary>
        public static void Cast(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10, AcquisitionRange = 500.0f });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            sim.World.SetAbilityOrder(Bolt, "thunderbolt");
            var heard = Game.Instance.Add(new OrderedGame());
            var caster = Make(Attacker, Player.One, 0.0f, 0.0f);
            var foe = Make(Target, Player.Two, 300.0f, 0.0f);
            caster.MaxMana = 200.0f;
            caster.Mana = 120.0f;
            caster.AddAbility(Bolt);
            var bolt = caster.AbilityOf(Bolt);
            bolt.LiveCooldown = 9.0f;
            bolt.LiveManaCost = 75;
            bolt.Level = 2;
            bolt.LiveCooldown = 6.0f;
            bolt.LiveManaCost = 50;

            Expect.True(caster.OrderOn("ThunderBolt", foe), "taken"); // stamped 1, ready at 9
            Expect.Equal("thunderbolt", caster.CurrentOrder, "the unit carries the cast");
            Expect.Equal("thunderbolt", heard.Heard == null ? "" : heard.Heard.Name, "with its order event");
            Steps(sim, 8);
            Expect.Equal("thunderbolt", caster.CurrentOrder, "held to step 8");
            Expect.Near(120.0f, caster.Mana, "nothing spent in the hold");
            Expect.Near(0.0f, bolt.CooldownLeft, "nor its cooldown started");
            Steps(sim, 1); // step 9
            Expect.Equal("", caster.CurrentOrder, "it goes off at its first ready step, leaving the unit idle");
            Expect.Near(70.0f, caster.Mana, "the cost of its level 2 spent"); // 120 - 50
            Expect.Near(6.0f, bolt.CooldownLeft, "the cooldown of its level 2 started");
            Expect.Equal(1, sim.OrdersOf(caster), "the cast is counted");
            Expect.Near(0.16f, sim.StoodOf(caster), "and held");
            Steps(sim, 1); // step 10
            Expect.Equal("attack", caster.CurrentOrder, "then the unit acquires");
            Expect.Near(1000.0f, foe.Life, "and the spell did nothing to the foe");
        }

        /// <summary>An ability class that logs its reactions and keeps what its caster had when its effect came.</summary>
        private sealed class SpyBolt : Ability
        {
            /// <summary>Whether OnCasting refuses the cast.</summary>
            public bool Refuse;

            /// <summary>The caster's mana and the ability's cooldown left when OnCast ran, and the cast's target.</summary>
            public float ManaAtCast;
            public float CooldownAtCast;
            public Unit? TargetAtCast;

            public override void OnCasting(Cast cast)
            {
                TestLog.Lines.Add("casting");
                if (Refuse)
                {
                    cast.Refuse("no");
                }
            }

            public override void OnCast(Cast cast)
            {
                TestLog.Lines.Add("cast");
                ManaAtCast = cast.Caster.Mana;
                CooldownAtCast = CooldownLeft;
                TargetAtCast = cast.Target;
            }

            public override void OnFinished(Cast cast)
            {
                TestLog.Lines.Add("finished");
            }
        }

        /// <summary>With PlaySpellEvents set, an ordered cast fires the ability class's OnCasting, OnCast and OnFinished in the step it goes off, in the game's order, with the mana spent and the cooldown started by the effect and the order's target; nothing runs in the hold, and the cast is left idle as before.</summary>
        public static void CastEvents(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            sim.World.SetAbilityOrder(Bolt, "thunderbolt");
            sim.World.PlaySpellEvents = true;
            ObjectTypes.Ability(Bolt, () => new SpyBolt());
            TestLog.Lines.Clear();
            var caster = Make(Attacker, Player.One, 0.0f, 0.0f);
            var foe = Make(Target, Player.Two, 300.0f, 0.0f);
            caster.MaxMana = 200.0f;
            caster.Mana = 120.0f;
            var bolt = (SpyBolt)caster.AddAbility(Bolt);
            bolt.LiveCooldown = 6.0f;
            bolt.LiveManaCost = 50;

            Expect.True(caster.OrderOn("thunderbolt", foe), "taken");
            Steps(sim, 8);
            Expect.Equal("", string.Join(",", TestLog.Lines), "nothing in the hold");
            Steps(sim, 1);
            Expect.Equal("casting,cast,finished", string.Join(",", TestLog.Lines), "the channel, the effect and the finish, once each, in order");
            Expect.Near(70.0f, bolt.ManaAtCast, "the cost already spent at the effect");
            Expect.Near(6.0f, bolt.CooldownAtCast, "and the cooldown already started");
            Expect.Same(foe, bolt.TargetAtCast, "the effect has the order's target");
            Expect.Equal("", caster.CurrentOrder, "the unit is idle");
            Steps(sim, 20);
            Expect.Equal(3, TestLog.Lines.Count, "and the events do not come again");
        }

        /// <summary>A refusal in OnCasting stops an ordered cast with nothing spent and no effect, when PlaySpellEvents is set; with it unset the same cast fires no event and spends as before.</summary>
        public static void CastEventsRefusedAndOff(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            sim.World.SetAbilityOrder(Bolt, "thunderbolt");
            ObjectTypes.Ability(Bolt, () => new SpyBolt());
            TestLog.Lines.Clear();
            var caster = Make(Attacker, Player.One, 0.0f, 0.0f);
            var foe = Make(Target, Player.Two, 300.0f, 0.0f);
            caster.MaxMana = 200.0f;
            caster.Mana = 120.0f;
            var bolt = (SpyBolt)caster.AddAbility(Bolt);
            bolt.LiveCooldown = 6.0f;
            bolt.LiveManaCost = 50;

            caster.OrderOn("thunderbolt", foe);
            Steps(sim, 9);
            Expect.Equal("", string.Join(",", TestLog.Lines), "off: no spell event");
            Expect.Near(70.0f, caster.Mana, "off: the cost is spent as before");

            sim.World.PlaySpellEvents = true;
            bolt.Refuse = true;
            bolt.ResetCooldown();
            caster.Mana = 120.0f;
            caster.OrderOn("thunderbolt", foe);
            Steps(sim, 9);
            Expect.Equal("casting", string.Join(",", TestLog.Lines), "on: the refused cast hears its channel only");
            Expect.Near(120.0f, caster.Mana, "and spends nothing");
            Expect.Near(0.0f, bolt.CooldownLeft, "and starts no cooldown");
        }

        /// <summary>A cast while its ability's cooldown runs, or with mana below its cost, is refused as the game refuses it (seen 11-14): false, with no order event, not counted or held, and the unit's attack goes on; with mana at the cost it is taken.</summary>
        public static void CastRefused(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 150.0f, AttackCooldown = 1.0f, Damage = 10 });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            sim.World.SetAbilityOrder(Bolt, "thunderbolt");
            var caster = Make(Attacker, Player.One, 0.0f, 0.0f);
            var foe = Make(Target, Player.Two, 100.0f, 0.0f);
            caster.MaxMana = 100.0f;
            caster.Mana = 100.0f;
            caster.AddAbility(Bolt);
            var bolt = caster.AbilityOf(Bolt);
            bolt.LiveManaCost = 50;
            caster.OrderOn("attack", foe); // ready at 9, in range: swings at 9 and 59
            Steps(sim, 20);
            Expect.Near(990.0f, foe.Life, "one swing");
            var heard = Game.Instance.Add(new OrderedGame());

            bolt.StartCooldown(5.0f);
            Expect.True(!caster.OrderOn("thunderbolt", foe), "refused while its cooldown runs");
            bolt.ResetCooldown();
            caster.Mana = 40.0f;
            Expect.True(!caster.OrderOn("thunderbolt", foe), "refused with 40 mana for a cost of 50");
            Expect.True(heard.Heard == null, "no order event");
            Expect.Equal("attack", caster.CurrentOrder, "the attack goes on");
            Expect.Equal(1, sim.OrdersOf(caster), "neither is counted");
            Steps(sim, 39); // step 59
            Expect.Near(980.0f, foe.Life, "nor held: the second swing at 59");
            Expect.Near(0.16f, sim.StoodOf(caster), "the attack's hold alone");
            Expect.Near(40.0f, caster.Mana, "and nothing spent");

            caster.Mana = 50.0f;
            Expect.True(caster.OrderOn("thunderbolt", foe), "taken with mana at its cost");
            Expect.Equal(2, sim.OrdersOf(caster), "and counted");
        }

        /// <summary>Moonwell's casting dummy is never acquired, though nearest and played, and Alive leaves it out.</summary>
        public static void NoDummy(FakeWorld world)
        {
            var sim = Simulation.Start();
            var dummyType = ObjectTypes.FourCC("s0dm");
            ObjectTypes.DummyType(dummyType);
            sim.SetNumbers(Attacker, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10, AcquisitionRange = 500.0f });
            sim.SetNumbers(Target, new UnitNumbers { Life = 1000.0f, MoveSpeed = 200.0f });
            sim.SetNumbers(dummyType, new UnitNumbers { Life = 100.0f });
            var guard = Make(Attacker, Player.One, 0.0f, 0.0f);
            var dummy = sim.World.SpawnUnit(sim.World.PlayerAt(1), dummyType, 100.0f, 0.0f, 0.0f); // as Moonwell's pool makes one
            var enemy = Make(Target, Player.Two, 400.0f, 0.0f);
            Steps(sim, 1);
            Expect.Equal("attack", guard.CurrentOrder, "it acquires the enemy at 400, not the dummy at 100");
            Steps(sim, 51); // chases from step 2, 100 away at 51, a swing at 52 (as in Acquire)
            Expect.Near(990.0f, enemy.Life, "the enemy takes the swing");
            Expect.Near(100.0f, sim.World.LifeOf(dummy), "the dummy takes none");
            Expect.Equal(1, sim.Alive(Player.Two), "Alive leaves the dummy out");
        }

        /// <summary>A unit put elsewhere mid-walk (PlaceAt, as a knockback) walks on from where it stands, with a new plan.</summary>
        public static void Replan(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, new UnitNumbers { Life = 100.0f, MoveSpeed = 250.0f });
            var unit = Make(Walker, Player.One, 0.0f, 0.0f);
            unit.OrderAt("move", 500.0f, 0.0f); // ready at 9; ceil(500 x 50 / 250 - 0.0001) = 100 steps
            Steps(sim, 20); // 12 walking steps
            Expect.Near(60.0f, unit.X, "walking"); // 500 x 12 / 100
            unit.PlaceAt(0.0f, 300.0f);
            // Step 21 plans again from (0, 300): sqrt(500^2 + 300^2) = 583.10, ceil(583.10 x 50 / 250 - 0.0001) = ceil(116.62) = 117 steps.
            Steps(sim, 1);
            Expect.Near(500.0f * 1.0f / 117.0f, unit.X, "from where it stands: x"); // 4.27
            Expect.Near(300.0f - 300.0f * 1.0f / 117.0f, unit.Y, "and y"); // 297.44
            Expect.True(sim.RunUntil(() => unit.CurrentOrder == "", 5.0f), "it arrives");
            Expect.Near(2.74f, sim.Time, "at step 137"); // 21 + 116, / 50
            Expect.True(unit.X == 500.0f && unit.Y == 0.0f, "on the point, not " + unit.X + ", " + unit.Y);
            Expect.Equal(1, sim.OrdersOf(unit), "one order");
        }
    }
}
