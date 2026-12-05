using System.Collections.Generic;
using Moonwell.AI.Combat;

namespace Moonwell.Testing
{
    /// <summary>
    /// Cases for a lane walker that marches by attack-move (ByAttackMove) and the idle re-send (IdleResend), in the fast simulation:
    /// the march with and without an enemy on the way, the queue the game carries, and what the re-send does with idle units, in
    /// batches, throttled, and as walkers and their units end.
    /// </summary>
    public static class AttackMarchCases
    {
        private static readonly int Walker = ObjectTypes.FourCC("s0am");
        private static readonly int Grunt = ObjectTypes.FourCC("s0ag");

        /// <summary>A simulation whose walkers take 4 swings to kill a grunt, which hits back for 5.</summary>
        private static Simulation Start()
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, new UnitNumbers { Life = 400.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 25, AcquisitionRange = 500.0f });
            sim.SetNumbers(Grunt, new UnitNumbers { Life = 100.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 5, AcquisitionRange = 300.0f });
            return sim;
        }

        /// <summary>A route through points given as x, y pairs.</summary>
        private static Route Through(params float[] xy)
        {
            var points = new List<Vector2>();
            for (var i = 0; i < xy.Length; i += 2)
            {
                points.Add(new Vector2(xy[i], xy[i + 1]));
            }

            return new Route(points, true);
        }

        /// <summary>A unit of player one at a place.</summary>
        private static Unit Make(float x, float y)
        {
            return Unit.Create(Walker, Player.One, x, y, Game.Instance);
        }

        /// <summary>A lane walker marching by attack-move on a unit at a place, along a lane of 12,000 so that none arrives in a case.</summary>
        private static LaneWalker March(float y, IdleResend? resend)
        {
            var unit = Make(0.0f, y);
            return unit.Add(new LaneWalker(Through(0.0f, y, 6000.0f, y, 12000.0f, y)) { ByAttackMove = true, Resend = resend });
        }

        /// <summary>Runs the simulation a number of 0.02 s steps.</summary>
        private static void Steps(Simulation sim, int count)
        {
            for (var i = 0; i < count; i++)
            {
                sim.Run(0.02f);
            }
        }

        /// <summary>How many times the world was given an order of a kind, such as "point attack".</summary>
        private static int Given(FakeWorld world, string order)
        {
            var count = 0;
            for (var i = 0; i < world.Orders.Count; i++)
            {
                if (world.Orders[i] == order)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>How many of the walkers' units carry out an order.</summary>
        private static int Busy(List<LaneWalker> walkers)
        {
            var count = 0;
            for (var i = 0; i < walkers.Count; i++)
            {
                if (walkers[i].Unit.CurrentOrder != "")
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// A walker marching by attack-move over a route of four points orders its unit to attack-move to the fourth point and
        /// queues attack-moves to the third and then the second, which it starts on, at its first think; it has no full control; it gives no more orders as
        /// the game walks the unit, which ends at the last point, where the brain gives none either.
        /// </summary>
        public static void AttackMarchWalks(FakeWorld world)
        {
            var sim = Start();
            var unit = Make(0.0f, 0.0f);
            var walker = unit.Add(new LaneWalker(Through(0.0f, 0.0f, 1000.0f, 0.0f, 2000.0f, 0.0f, 3000.0f, 0.0f)) { ByAttackMove = true });
            Expect.True(walker.ByAttackMove && walker.Resend == null, "marching, with no re-send by default");
            Expect.True(!walker.FullControl, "no full control, which would hold the game's own picks");
            Steps(sim, 14);
            Expect.Equal("attack", unit.CurrentOrder, "an attack-move");
            var queued = sim.World.QueueOf(unit.Handle);
            Expect.Equal(2, queued.Length, "the later points wait");
            Expect.Equal("attack", queued[0].Name, "as attack-moves");
            Expect.Equal("attack", queued[1].Name, "both");
            Expect.Near(2000.0f, queued[0].X, "the third point comes back first");
            Expect.Near(3000.0f, queued[1].X, "then the fourth");
            Expect.True(queued[0].IsQueued && !queued[1].IsQueued, "told in order");
            Expect.Equal(1, Given(sim.World, "point attack"), "one order not queued");
            Expect.Equal(2, Given(sim.World, "queue point attack"), "two queued");

            Expect.True(sim.RunUntil(() => unit.X == 3000.0f, 30.0f), "the unit reaches the last point, at " + unit.X);
            sim.Run(1.0f);
            Expect.Equal("", unit.CurrentOrder, "and stands there");
            Expect.Equal(1, Given(sim.World, "point attack"), "the brain gave no order on the way, nor at the end");
            Expect.Equal(2, Given(sim.World, "queue point attack"), "nor queued any");
        }

        /// <summary>A walker begun beside the second point takes the route up as a walker with move orders does: the point it stands at is skipped, and the queue holds the later ones.</summary>
        public static void AttackMarchTakesUpAhead(FakeWorld world)
        {
            var sim = Start();
            var unit = Make(1010.0f, 0.0f);
            unit.Add(new LaneWalker(Through(0.0f, 0.0f, 1000.0f, 0.0f, 2000.0f, 0.0f, 3000.0f, 0.0f)) { ByAttackMove = true });
            Steps(sim, 14);
            Expect.Near(2000.0f, sim.World.OrderPoints[sim.World.OrderPoints.Count - 2], "the order it starts on, queued last, is to the point after the one it stands at");
            Expect.Equal(1, sim.World.QueueOf(unit.Handle).Length, "one waits");
        }

        /// <summary>A grunt beside the lane is fought by the game's attack-move: the brain picks no target and gives no order on a unit, and the walker goes on to the last point.</summary>
        public static void AttackMarchLeavesFightingToTheGame(FakeWorld world)
        {
            var sim = Start();
            var unit = Make(0.0f, 0.0f);
            var walker = unit.Add(new LaneWalker(Through(0.0f, 0.0f, 1500.0f, 0.0f, 3000.0f, 0.0f)) { ByAttackMove = true });
            var grunt = Unit.Create(Grunt, Player.Two, 1500.0f, 100.0f, Game.Instance);
            var picked = false;
            Expect.True(sim.RunUntil(() =>
            {
                picked = picked || walker.Fighter.Target != null;
                return unit.X == 3000.0f;
            }, 60.0f), "the unit reaches the last point, at " + unit.X);
            Expect.True(!grunt.IsAlive, "it killed the grunt on the way");
            Expect.True(unit.Life < 400.0f, "and was hit back");
            Expect.True(!picked, "the brain picked no target");
            for (var i = 0; i < sim.World.Orders.Count; i++)
            {
                Expect.True(!sim.World.Orders[i].StartsWith("target"), "no order on a unit: " + sim.World.Orders[i]);
            }
        }

        /// <summary>With a re-send, a unit whose orders were cleared is sent on within a period, with the rest of the route queued again; without one, it stands.</summary>
        public static void IdleResendSendsOn(FakeWorld world)
        {
            var sim = Start();
            var resend = new IdleResend();
            Expect.Near(0.25f, resend.Period, "a period of 0.25 s");
            Expect.Equal(10, resend.BatchSize, "a batch of 10");
            Expect.Near(1.0f, resend.Throttle, "a throttle of 1 s");
            var with = March(0.0f, resend);
            var without = March(1000.0f, null);
            Steps(sim, 14);
            Expect.True(resend.Running && resend.Walkers == 1, "the timer runs for the one walker that uses it");
            Expect.Equal(2, Given(sim.World, "point attack"), "each gave its first order");

            with.Unit.ClearOrders();
            without.Unit.ClearOrders();
            Expect.Equal("", with.Unit.CurrentOrder, "idle");
            Expect.True(sim.RunUntil(() => with.Unit.CurrentOrder != "", 0.26f), "within a period the unit is sent on");
            Expect.Equal("attack", with.Unit.CurrentOrder, "with an attack-move");
            Expect.Near(6000.0f, sim.World.OrderPoints[sim.World.OrderPoints.Count - 2], "to the next point ahead");
            Expect.Equal(1, sim.World.QueueOf(with.Unit.Handle).Length, "the rest of the route queued again");
            sim.Run(3.0f);
            Expect.Equal("", without.Unit.CurrentOrder, "a unit with no re-send stands");
            Expect.Equal(3, Given(sim.World, "point attack"), "one order more, to the unit with a re-send");
        }

        /// <summary>A batch of 2 sends 2 of 5 idle units in a period, and the next period takes up with the units after them, round and round, so that every idle unit has its turn.</summary>
        public static void IdleResendBatches(FakeWorld world)
        {
            var sim = Start();
            var resend = new IdleResend { BatchSize = 2, Throttle = 0.0f };
            var walkers = new List<LaneWalker>();
            for (var i = 0; i < 5; i++)
            {
                walkers.Add(March(200.0f * i, resend));
            }

            Steps(sim, 14);
            Expect.Equal(5, resend.Walkers, "five use it");
            Expect.Equal(5, Busy(walkers), "all marching");
            for (var i = 0; i < 5; i++)
            {
                walkers[i].Unit.ClearOrders();
            }

            Expect.True(sim.RunUntil(() => Busy(walkers) > 0, 0.3f), "the first period sends");
            Expect.Equal(2, Busy(walkers), "two of five");
            var first = Sent(walkers);
            for (var i = 0; i < 5; i++)
            {
                if (first[i])
                {
                    walkers[i].Unit.ClearOrders();
                }
            }

            Expect.True(sim.RunUntil(() => Busy(walkers) > 0, 0.3f), "the second period sends");
            Expect.Equal(2, Busy(walkers), "two again");
            var second = Sent(walkers);
            var left = -1;
            for (var i = 0; i < 5; i++)
            {
                Expect.True(!(first[i] && second[i]), "the next two, not the two stopped again");
                if (!first[i] && !second[i])
                {
                    left = i;
                }
            }

            Expect.True(left >= 0, "one unit has had no turn");
            for (var i = 0; i < 5; i++)
            {
                if (second[i])
                {
                    walkers[i].Unit.ClearOrders();
                }
            }

            Expect.True(sim.RunUntil(() => Busy(walkers) > 0, 0.3f), "the third period sends");
            Expect.Equal(2, Busy(walkers), "two once more");
            Expect.True(walkers[left].Unit.CurrentOrder != "", "the one that had no turn yet is one of them, as the period takes up where the last left off");
        }

        /// <summary>Which of the walkers' units carry out an order, by place in the list.</summary>
        private static bool[] Sent(List<LaneWalker> walkers)
        {
            var sent = new bool[walkers.Count];
            for (var i = 0; i < walkers.Count; i++)
            {
                sent[i] = walkers[i].Unit.CurrentOrder != "";
            }

            return sent;
        }

        /// <summary>A batch of 0 has no limit.</summary>
        public static void IdleResendNoLimit(FakeWorld world)
        {
            var sim = Start();
            var resend = new IdleResend { BatchSize = 0, Throttle = 0.0f };
            var walkers = new List<LaneWalker>();
            for (var i = 0; i < 12; i++)
            {
                walkers.Add(March(200.0f * i, resend));
            }

            Steps(sim, 14);
            for (var i = 0; i < 12; i++)
            {
                walkers[i].Unit.ClearOrders();
            }

            Expect.True(sim.RunUntil(() => Busy(walkers) > 0, 0.3f), "the first period sends");
            Expect.Equal(12, Busy(walkers), "all twelve");
        }

        /// <summary>A throttle of 2 s holds a unit back that was sent on, though it is idle again at once; it is sent on again once the throttle has passed.</summary>
        public static void IdleResendThrottles(FakeWorld world)
        {
            var sim = Start();
            var resend = new IdleResend { Throttle = 2.0f };
            var walker = March(0.0f, resend);
            Steps(sim, 14);
            walker.Unit.ClearOrders();
            Expect.True(sim.RunUntil(() => walker.Unit.CurrentOrder != "", 0.3f), "sent on");
            var sentAt = sim.World.Now();
            Expect.Equal(2, Given(sim.World, "point attack"), "the first order and the re-send");
            walker.Unit.ClearOrders();
            sim.Run(1.5f);
            Expect.Equal("", walker.Unit.CurrentOrder, "held back 1.5 s after");
            Expect.Equal(2, Given(sim.World, "point attack"), "no order given");
            Expect.True(sim.RunUntil(() => walker.Unit.CurrentOrder != "", 1.0f), "sent on again");
            Expect.True(sim.World.Now() - sentAt >= 1.99f, "not before 2 s: " + (sim.World.Now() - sentAt));
            Expect.Equal(3, Given(sim.World, "point attack"), "the third order");
        }

        /// <summary>The timer runs only while a walker uses the instance: a unit that dies and a brain that is removed are forgotten, and the last stops the timer; a walker added later starts it again.</summary>
        public static void IdleResendForgets(FakeWorld world)
        {
            var sim = Start();
            var resend = new IdleResend();
            var first = March(0.0f, resend);
            var second = March(1000.0f, resend);
            var third = March(2000.0f, resend);
            Steps(sim, 14);
            Expect.True(resend.Running && resend.Walkers == 3, "three use it");
            second.Unit.Kill();
            sim.Run(0.3f);
            Expect.Equal(2, resend.Walkers, "the dead unit's walker is forgotten");
            third.End();
            Expect.Equal(1, resend.Walkers, "a brain that ended leaves at once");
            first.Unit.Kill();
            sim.Run(0.3f);
            Expect.True(!resend.Running && resend.Walkers == 0, "the timer stops with the last");
            March(3000.0f, resend);
            Steps(sim, 14);
            Expect.True(resend.Running && resend.Walkers == 1, "and starts again");
        }
    }
}
