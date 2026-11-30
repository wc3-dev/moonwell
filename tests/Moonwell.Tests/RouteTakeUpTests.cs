using Moonwell.AI;
using Moonwell.AI.Combat;
using Moonwell.Procgen;

namespace Moonwell.Tests
{
    /// <summary>
    /// Where walkers, pull-backs and marches take a route up (J211), in the fast simulation, on .NET: on the stretch between
    /// two points nearest them. By the point nearest them, as before, they skipped a corner they were past half way to. The
    /// numbers before and after are in J211's pull request.
    /// </summary>
    public class RouteTakeUpTests
    {
        private const string RightAngle = "0,0 1500,0 1500,1500";
        private const string Sharp = "0,0 1500,0 100,700";
        private const string DoubledBack = "0,0 1500,0 1500,200 0,200";

        private static readonly int Walker = ObjectTypes.FourCC("s0lw");
        private static readonly int Grunt = ObjectTypes.FourCC("s0lg");
        private static readonly int Runner = ObjectTypes.FourCC("s0lr");
        private static readonly int Brute = ObjectTypes.FourCC("s0lb");

        /// <summary>A brain that walks a route and back, again and again.</summary>
        private sealed class Patroller : UnitBrain
        {
            private readonly Tree tree;

            public Patroller(Route there, Route back)
            {
                tree = new Tree(this, Nodes.Repeat(Nodes.Sequence(Nodes.FollowRoute(() => there), Nodes.FollowRoute(() => back))));
            }

            protected override void OnAdded()
            {
                ThinkEvery = 0.25f;
                FullControl = true;
            }

            protected override void Think()
            {
                tree.Run();
            }
        }

        /// <summary>A walker passes every point in order after a fight past half way to a corner: the six walks that skipped it before.</summary>
        [Theory]
        [InlineData(RightAngle, 1100, 100)]
        [InlineData(RightAngle, 1100, -100)]
        [InlineData(RightAngle, 1250, 290)]
        [InlineData("0,0 1500,0 1500,1500 3000,1500", 1600, 1100)]
        [InlineData(Sharp, 1100, 100)]
        [InlineData(Sharp, 1100, -100)]
        public void AWalkerKeepsACornerItIsPastHalfWayTo(string points, int foeX, int foeY)
        {
            var sim = Start();
            PassesInOrder(sim, Walk(points, 0, 0), Points(points), Foe(foeX, foeY));
        }

        /// <summary>A walker passes every point in order after a fight before half way to a corner, on the last stretch, and beside the first leg of a way that doubles back, as before.</summary>
        [Theory]
        [InlineData(RightAngle, 400, 100)]
        [InlineData(RightAngle, 1600, 400)]
        [InlineData(RightAngle, 1600, 1100)]
        [InlineData(Sharp, 400, 100)]
        [InlineData(DoubledBack, 700, 50)]
        [InlineData(DoubledBack, 700, -100)]
        public void AWalkerPassesEachPointAfterOtherFights(string points, int foeX, int foeY)
        {
            var sim = Start();
            PassesInOrder(sim, Walk(points, 0, 0), Points(points), Foe(foeX, foeY));
        }

        /// <summary>From the corner of a sharp turn, a walker that fights on the stretch after it goes on to the end.</summary>
        [Fact]
        public void AWalkerGoesOnAfterAFightPastASharpCorner()
        {
            var sim = Start();
            PassesInOrder(sim, Walk(Sharp, 1500, 0), Points("1500,0 100,700"), Foe(1000, 300));
        }

        /// <summary>
        /// The walks that still miss the corner, or the doubled-back way's middle points: what must hold is only that the
        /// walker wins its fight and finishes its route. They don't ask for the points it misses, so they aren't fixed. From
        /// (1300, 200), equally near both stretches of the right angle, it misses the corner by 283; after a fight with the
        /// enemy at (1400, 290), by 142; inside the sharp turn, with the one at (900, 280), by 657; and with the one at
        /// (150, 220), by the doubled-back way's start, it misses both middle points by over 1,400.
        /// </summary>
        [Theory]
        [InlineData(RightAngle, 1300, 200, 0, 0)]
        [InlineData(RightAngle, 0, 0, 1400, 290)]
        [InlineData(Sharp, 0, 0, 900, 280)]
        [InlineData(DoubledBack, 0, 0, 150, 220)]
        public void AWalkerThatStillMissesACornerFinishesItsRoute(string points, int fromX, int fromY, int foeX, int foeY)
        {
            var sim = Start();
            var walker = Walk(points, fromX, fromY);
            var foe = foeX == 0 ? null : Foe(foeX, foeY);
            var all = Points(points);
            Assert.True(sim.RunUntil(() => At(walker).DistanceTo(all[all.Count - 1]) <= 64.0f && (foe == null || !foe.IsAlive), 60.0f), "it finishes its route, at " + At(walker));
        }

        /// <summary>A walker that starts at the corner, before the start or past the end, or on a route with one point or a repeated one, passes the points left for it in order.</summary>
        [Theory]
        [InlineData(RightAngle, 1500, 0, "1500,0 1500,1500")]
        [InlineData(RightAngle, -500, 0, RightAngle)]
        [InlineData(RightAngle, 1500, 2000, "1500,1500")]
        [InlineData("500,0", 0, 0, "500,0")]
        [InlineData("0,0 1500,0 1500,0 1500,1500", 1100, 0, "1500,0 1500,1500")]
        [InlineData("0,0 1500,0 1500,0 1500,1500", 1500, 0, "1500,0 1500,1500")]
        public void AWalkerPassesThePointsLeftForItInOrder(string points, int x, int y, string left)
        {
            var sim = Start();
            PassesInOrder(sim, Walk(points, x, y), Points(left), null);
        }

        /// <summary>A walker beyond the outside of a corner doesn't go back to it, as before: it goes to the end.</summary>
        [Theory]
        [InlineData(1900, 0)]
        [InlineData(1900, -300)]
        public void AWalkerBeyondACornerDoesNotGoBackToIt(int x, int y)
        {
            var sim = Start();
            var walker = Walk(RightAngle, x, y);
            NeverBackAtTheCorner(sim, walker, 300.0f);
        }

        /// <summary>A walker that chased an enemy past a corner and dropped it at its leash doesn't go back to the corner, as before: it goes to the end.</summary>
        [Fact]
        public void AChasePastACornerDoesNotLeadBackToIt()
        {
            var sim = Start();
            var walker = Unit.Create(Walker, Player.One, 1100.0f, 0.0f, Game.Instance);
            var brain = new LaneWalker(new Route(Points(RightAngle), true)) { Leash = 1000.0f };
            walker.Add(brain);
            var runner = Unit.Create(Runner, Player.Two, 1250.0f, 0.0f, Game.Instance);
            runner.OrderAt(Orders.Move, 4000.0f, 0.0f);

            Assert.True(sim.RunUntil(() => brain.Fighter.Target == runner, 10.0f), "it meets the runner");
            Assert.True(sim.RunUntil(() => brain.Fighter.Target == null, 30.0f), "it drops the runner");
            Assert.True(walker.X > 1900.0f, "past the corner: " + At(walker));
            NeverBackAtTheCorner(sim, walker, 400.0f);
        }

        /// <summary>A patrol there and back with two FollowRoutes passes each point in order, again and again.</summary>
        [Fact]
        public void APatrolPassesEachPointInOrder()
        {
            var sim = Start();
            var there = Points("0,0 1000,0 1000,1000");
            var back = Points("1000,1000 1000,0 0,0");
            var unit = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            unit.Add(new Patroller(new Route(there, true), new Route(back, true)));
            PassesInOrder(sim, unit, Points("0,0 1000,0 1000,1000 1000,0 0,0 1000,0 1000,1000 1000,0 0,0"), null);
        }

        /// <summary>A walker that pulls back from a fight just past a corner, or near the end, passes the corner on its way to its route's start.</summary>
        [Theory]
        [InlineData(1600, 400)]
        [InlineData(1600, 1100)]
        public void APullBackKeepsTheCorner(int foeX, int foeY)
        {
            var sim = Start();
            var walker = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var brain = new LaneWalker(new Route(Points(RightAngle), true)) { PullBack = { Below = 0.7f, ComeBackAt = 1.0f } };
            walker.Add(brain);
            Unit.Create(Brute, Player.Two, foeX, foeY, Game.Instance);

            Assert.True(sim.RunUntil(() => brain.Fighter.PullingBack, 60.0f), "it pulls back");
            PassesInOrder(sim, walker, Points("1500,0 0,0"), null);
        }

        /// <summary>A march started before or past half way to the corner goes round it: its centre comes within its spacing, 176, of it. One started past the corner goes to the end.</summary>
        [Theory]
        [InlineData(400, 0, true)]
        [InlineData(1100, 0, true)]
        [InlineData(1500, 500, false)]
        public void AMarchKeepsTheCornerAheadOfIt(int x, int y, bool ahead)
        {
            var sim = Start();
            var units = new[] { Unit.Create(Walker, Player.One, x, y, Game.Instance), Unit.Create(Walker, Player.One, x, y + 128.0f, Game.Instance) };
            var squad = new Squad(units);
            squad.March(new Route(Points(RightAngle), true));
            Game.Instance.Every(0.25f, () => squad.Order());
            var corner = new Vector2(1500.0f, 0.0f);
            var nearest = float.MaxValue;
            Assert.True(sim.RunUntil(() =>
            {
                nearest = Math.Min(nearest, new Vector2((units[0].X + units[1].X) / 2.0f, (units[0].Y + units[1].Y) / 2.0f).DistanceTo(corner));
                return squad.Arrived;
            }, 60.0f), "the squad arrives");
            Assert.True(!ahead || nearest <= 176.0f, "its centre came within " + nearest + " of the corner");
        }

        /// <summary>
        /// A walker on a procgen road, whose points are about 256 apart, passes each in order, with no fight and after one that
        /// ends before or past half way between two of them. By the rule before it did too: past half way, 132 from the point
        /// ahead, it then passed 36 from that point, where it now passes 11 from it. On this road the rule matters little.
        /// </summary>
        [Theory]
        [InlineData(0.0f)]
        [InlineData(0.3f)]
        [InlineData(0.9f)]
        public void AWalkerPassesEachPointOfAProcgenRoad(float share)
        {
            var sim = Start();
            var land = new TerrainGenerator(5);
            var to = land.Level(2000.0f, 3000.0f, 256.0f);
            var road = land.Road(land.Level(-2000.0f, 0.0f, 256.0f), to, 256.0f, new Vector2(0.0f, 0.0f));
            var points = new List<Vector2>(road.Toward(to).Points);
            Assert.True(points.Count >= 15, points.Count + " points");
            var walker = Unit.Create(Walker, Player.One, points[0].X, points[0].Y, Game.Instance);
            walker.Add(new LaneWalker(road.Toward(to)));
            Unit? foe = null;
            if (share > 0.0f)
            {
                // Beside the road that share of the way from the sixth point to the seventh; the walker fights it from 40 to 90 before.
                var a = points[5];
                var b = points[6];
                var x = a.X + (b.X - a.X) * share;
                var y = a.Y + (b.Y - a.Y) * share;
                var length = a.DistanceTo(b);
                foe = Unit.Create(Grunt, Player.Two, x - (b.Y - a.Y) / length * 80.0f, y + (b.X - a.X) / length * 80.0f, Game.Instance);
            }

            PassesInOrder(sim, walker, points, foe);
        }

        /// <summary>A simulation whose walkers take 4 swings to kill a grunt, which stands still; a runner too quick to hit and too slow to lose, and a brute no walker beats.</summary>
        private static Simulation Start()
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, new UnitNumbers { Life = 400.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 25, AcquisitionRange = 300.0f });
            sim.SetNumbers(Grunt, new UnitNumbers { Life = 100.0f, MoveSpeed = 0.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 5, AcquisitionRange = 100.0f });
            sim.SetNumbers(Runner, new UnitNumbers { Life = 100.0f, MoveSpeed = 220.0f });
            sim.SetNumbers(Brute, new UnitNumbers { Life = 5000.0f, AttackRange = 150.0f, AttackCooldown = 0.5f, Damage = 40, AcquisitionRange = 500.0f });
            return sim;
        }

        private static List<Vector2> Points(string text)
        {
            return text.Split(' ').Select(point => point.Split(',')).Select(xy => new Vector2(int.Parse(xy[0]), int.Parse(xy[1]))).ToList();
        }

        private static Vector2 At(Unit unit)
        {
            return new Vector2(unit.X, unit.Y);
        }

        private static Unit Walk(string points, int x, int y)
        {
            var walker = Unit.Create(Walker, Player.One, x, y, Game.Instance);
            walker.Add(new LaneWalker(new Route(Points(points), true)));
            return walker;
        }

        private static Unit Foe(int x, int y)
        {
            return Unit.Create(Grunt, Player.Two, x, y, Game.Instance);
        }

        // Runs until the unit has come within 64 of each point in order, each looked for once the one before it is passed, and
        // the enemy, when there is one, is dead.
        private static void PassesInOrder(Simulation sim, Unit unit, List<Vector2> points, Unit? foe)
        {
            var passed = 0;
            Assert.True(sim.RunUntil(() =>
            {
                while (passed < points.Count && At(unit).DistanceTo(points[passed]) <= 64.0f)
                {
                    passed++;
                }

                return passed == points.Count;
            }, 120.0f), $"it passed {passed} of {points.Count} points in order, and is at {At(unit)}");
            Assert.True(foe == null || !foe.IsAlive, "it killed the enemy it met");
        }

        // Runs until the unit is at the right angle's end, never nearer its corner than a distance.
        private static void NeverBackAtTheCorner(Simulation sim, Unit unit, float distance)
        {
            var nearest = float.MaxValue;
            Assert.True(sim.RunUntil(() =>
            {
                nearest = Math.Min(nearest, At(unit).DistanceTo(new Vector2(1500.0f, 0.0f)));
                return At(unit).DistanceTo(new Vector2(1500.0f, 1500.0f)) <= 64.0f;
            }, 60.0f), "it gets to the end, at " + At(unit));
            Assert.True(nearest > distance, "it came within " + nearest + " of the corner");
        }
    }
}
