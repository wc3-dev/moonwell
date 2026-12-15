using Moonwell.AI;
using Moonwell.AI.Combat;
using static Moonwell.AI.Combat.CombatNodes;

namespace Moonwell.Tests
{
    /// <summary>Squads in the fast simulation, on .NET (J103): members stand at spots of their own and march together, ordered from code, from a player brain's tree and from each member's own tree.</summary>
    public class SquadSimulationTests
    {
        private static readonly int Slow = ObjectTypes.FourCC("s0qs");
        private static readonly int Middle = ObjectTypes.FourCC("s0qm");
        private static readonly int Fast = ObjectTypes.FourCC("s0qf");

        /// <summary>A member's own brain, whose tree keeps its place in the squad.</summary>
        private sealed class Soldier : UnitBrain
        {
            private readonly Tree tree;

            public Soldier(Squad squad)
            {
                tree = new Tree(this, KeepPlace(squad));
            }

            protected override void OnAdded()
            {
                ThinkEvery = 0.25f;
            }

            protected override void Think()
            {
                tree.Run();
            }
        }

        /// <summary>A player's brain, whose tree leads the squad.</summary>
        private sealed class Commander : PlayerBrain
        {
            public Status Last;
            private readonly Tree tree;

            public Commander(Squad squad)
            {
                tree = new Tree(this, Lead(squad));
            }

            protected override void OnAdded()
            {
                ThinkEvery = 0.25f;
            }

            protected override void Think()
            {
                Last = tree.Run();
            }
        }

        private static Simulation Start()
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Slow, new UnitNumbers { Life = 100.0f, MoveSpeed = 200.0f });
            sim.SetNumbers(Middle, new UnitNumbers { Life = 100.0f, MoveSpeed = 270.0f });
            sim.SetNumbers(Fast, new UnitNumbers { Life = 100.0f, MoveSpeed = 400.0f });
            return sim;
        }

        /// <summary>Two slow, two middling and two fast units of player 1, in a block near (0, 0).</summary>
        private static Unit[] Six()
        {
            var types = new[] { Slow, Middle, Fast, Fast, Middle, Slow };
            return types.Select((type, i) => Unit.Create(type, Player.One, i % 3 * 128.0f, i / 3 * 128.0f, Game.Instance)).ToArray();
        }

        /// <summary>Runs until the squad has arrived: the widest difference in x on the way, the seconds between the first and the last member at its spot, and the seconds it took.</summary>
        private static (float Spread, float Between, float Time) Arrive(Simulation sim, Squad squad, Unit[] units)
        {
            var spread = 0.0f;
            var first = -1.0f;
            var start = sim.Time;
            Assert.True(sim.RunUntil(() =>
            {
                spread = Math.Max(spread, units.Max(unit => unit.X) - units.Min(unit => unit.X));
                if (first < 0.0f && units.Any(unit => Distance(unit, squad.SpotOf(unit)!.Value) <= 64.0f))
                {
                    first = sim.Time;
                }

                return squad.Arrived;
            }, 60.0f), "the squad arrives");
            return (spread, sim.Time - first, sim.Time - start);
        }

        private static float Distance(Unit unit, Vector2 to)
        {
            return (float)Math.Sqrt(to.DistanceSquaredTo(new Vector2(unit.X, unit.Y)));
        }

        /// <summary>Checks that the units kept together at the slowest's pace: the block is 256 wide, and a member's spot is at most 600, a step and a half, ahead of it.</summary>
        private static void Together((float Spread, float Between, float Time) march)
        {
            Assert.True(march.Spread < 900.0f, "together on the way: " + march.Spread);
            Assert.True(march.Between < 3.0f, "and at the end: " + march.Between + " s");
            // About 4,000 at 200 a second, and 0.16 s for each of 10 orders: nothing else holds up the slowest.
            Assert.True(march.Time < 23.0f, "at the slowest's pace: " + march.Time + " s");
        }

        /// <summary>Units sent to one place each stand at a spot of their own, about 176 apart, with one order each, the one already there left standing with none; a Stand at the same place again changes nothing.</summary>
        [Fact]
        public void ASquadStandsInSpotsAroundAPlace()
        {
            var sim = Start();
            var units = Enumerable.Range(0, 12).Select(i => Unit.Create(Middle, Player.One, i * 100.0f, 0.0f, Game.Instance))
                .Append(Unit.Create(Middle, Player.One, 2000.0f, 10.0f, Game.Instance)).ToArray();
            var squad = new Squad(units);
            squad.Stand(2000.0f, 0.0f);
            Game.Instance.Every(0.25f, () => squad.Order());

            Assert.False(squad.Arrived, "not there yet");
            Assert.True(sim.RunUntil(() => squad.Arrived, 20.0f), "they all get there");
            sim.Run(3.0f);
            for (var i = 0; i < units.Length; i++)
            {
                Assert.Equal("", units[i].CurrentOrder);
                Assert.True(Distance(units[i], new Vector2(2000.0f, 0.0f)) < 2.0f * 176.0f + 1.0f, "in the first two rings");
                for (var j = 0; j < i; j++)
                {
                    Assert.True(Distance(units[i], new Vector2(units[j].X, units[j].Y)) > 165.0f, "units " + i + " and " + j + " apart");
                }
            }

            Assert.Equal(0, sim.OrdersOf(units[12]));
            Assert.All(units.Take(12), unit => Assert.Equal(1, sim.OrdersOf(unit)));
            squad.Stand(2010.0f, 0.0f);
            sim.Run(1.0f);
            Assert.All(units.Take(12), unit => Assert.Equal(1, sim.OrdersOf(unit)));
        }

        /// <summary>Sent straight to their spots the fast arrive seconds before the slow; a squad marching the same way keeps together and arrives together at the slowest's pace.</summary>
        [Fact]
        public void ASquadMarchesAtItsSlowestsPace()
        {
            var sim = Start();
            var units = Six();
            var loose = new Squad(units);
            loose.Stand(4000.0f, 0.0f);
            Game.Instance.Every(0.25f, () => loose.Order());
            var apart = Arrive(sim, loose, units);
            Assert.True(apart.Between > 8.0f, "straight to their spots they arrive one by one: " + apart.Between + " s");

            sim = Start();
            units = Six();
            var squad = new Squad(units);
            squad.March(4000.0f, 0.0f);
            Game.Instance.Every(0.25f, () => squad.Order());
            Together(Arrive(sim, squad, units));
        }

        /// <summary>Each member's own brain keeps its place, through the brain's orders.</summary>
        [Fact]
        public void EachMembersTreeKeepsItsPlace()
        {
            var sim = Start();
            var units = Six();
            var squad = new Squad(units);
            foreach (var unit in units)
            {
                unit.Add(new Soldier(squad));
            }

            squad.March(4000.0f, 0.0f);
            Together(Arrive(sim, squad, units));
        }

        /// <summary>A player's brain leads the squad: its node fails with no place, runs on the way, and succeeds once the squad has arrived.</summary>
        [Fact]
        public void APlayersTreeLeadsTheSquad()
        {
            var sim = Start();
            var units = Six();
            var squad = new Squad(units);
            var commander = Player.One.Add(new Commander(squad));
            sim.Run(0.5f);
            Assert.Equal(Status.Failed, commander.Last);

            squad.March(4000.0f, 0.0f);
            sim.Run(1.0f);
            Assert.Equal(Status.Running, commander.Last);
            Together(Arrive(sim, squad, units));
            sim.Run(0.5f);
            Assert.Equal(Status.Succeeded, commander.Last);
        }

        /// <summary>Along a route that turns back beside itself, the squad keeps together round its turns.</summary>
        [Fact]
        public void ASquadKeepsTogetherAlongARoute()
        {
            var sim = Start();
            var units = Six();
            var squad = new Squad(units);
            squad.March(new Route(new List<Vector2> { new Vector2(0.0f, 0.0f), new Vector2(3000.0f, 0.0f), new Vector2(3000.0f, 1500.0f), new Vector2(0.0f, 1500.0f) }, true));
            Game.Instance.Every(0.25f, () => squad.Order());
            var widest = 0.0f;
            Assert.True(sim.RunUntil(() =>
            {
                for (var i = 0; i < units.Length; i++)
                {
                    for (var j = 0; j < i; j++)
                    {
                        widest = Math.Max(widest, Distance(units[i], new Vector2(units[j].X, units[j].Y)));
                    }
                }

                return squad.Arrived;
            }, 90.0f), "the squad arrives");
            Assert.True(widest < 1000.0f, "together round the turns: " + widest);
            Assert.All(units, unit => Assert.True(unit.Y > 1200.0f && unit.X < 400.0f, "at the route's end"));
        }

        /// <summary>No one waits for a member that died or was taken out, and one added after the arrival gets a free spot.</summary>
        [Fact]
        public void TheDeadAndThoseTakenOutAreNotWaitedFor()
        {
            var sim = Start();
            var units = Six();
            var squad = new Squad(units);
            squad.March(4000.0f, 0.0f);
            Game.Instance.Every(0.25f, () => squad.Order());
            sim.Run(3.0f);
            units[0].Kill();
            Assert.True(squad.Remove(units[5]), "a member is taken out");
            Assert.False(squad.Remove(units[5]), "once");
            Assert.True(sim.RunUntil(() => squad.Arrived, 16.0f), "the rest go on at 270 a second");
            Assert.Equal(5, squad.Count);

            var late = Unit.Create(Fast, Player.One, 3000.0f, 0.0f, Game.Instance);
            squad.Add(late);
            Assert.False(squad.Arrived, "the new one is not there");
            Assert.True(sim.RunUntil(() => squad.Arrived, 10.0f), "it comes to a spot of its own");
            Assert.All(units.Skip(1).Take(4), unit => Assert.NotEqual(squad.SpotOf(unit), squad.SpotOf(late)));
        }

        /// <summary>On a march the faster have the spots in front and the slower those at the back, whichever way it goes.</summary>
        [Fact]
        public void TheFasterMarchInFront()
        {
            Start();
            var units = Six();
            var squad = new Squad(units);
            foreach (var (x, y) in new[] { (4000.0f, 0.0f), (-4000.0f, 0.0f), (0.0f, 4000.0f), (3000.0f, -3000.0f) })
            {
                squad.March(x, y);
                var way = new Vector2(128.0f, 64.0f).DirectionTo(new Vector2(x, y));
                float Front(int unit) => squad.SpotOf(units[unit])!.Value.Dot(way);
                Assert.True(Math.Min(Front(2), Front(3)) > Math.Max(Front(1), Front(4)) - 2.0f, "the fast in front of the middling, to " + x + ", " + y);
                Assert.True(Math.Min(Front(1), Front(4)) > Math.Max(Front(0), Front(5)) - 2.0f, "the slow behind them, to " + x + ", " + y);
            }
        }

        /// <summary>A member that never walks holds the squad up no more than 3 s at each step, and it is no longer waited for once taken out.</summary>
        [Fact]
        public void ASquadGoesOnWithoutOneThatDoesNotMove()
        {
            var sim = Start();
            var units = Six();
            var squad = new Squad(units);
            units[0].MoveSpeed = 0.0f;
            squad.March(1200.0f, 0.0f);
            Game.Instance.Every(0.25f, () => squad.Order());
            Assert.True(sim.RunUntil(() => units.Skip(1).All(unit => Distance(unit, squad.SpotOf(unit)!.Value) <= 64.0f), 20.0f), "the rest come to their spots");
            Assert.False(squad.Arrived, "but the squad has not arrived");
            squad.Remove(units[0]);
            Assert.True(squad.Arrived, "until the one left behind is taken out");
        }

        /// <summary>Fits leaves spots out, those beyond ones that do not fit too, and members with no spot that fits get the place itself.</summary>
        [Fact]
        public void SpotsThatDoNotFitAreLeftOut()
        {
            Start();
            var units = Six();
            var squad = new Squad(units) { Fits = spot => spot.X >= 1000.0f };
            squad.Stand(1000.0f, 0.0f);
            Assert.All(units, unit => Assert.True(squad.SpotOf(unit)!.Value.X >= 1000.0f, "east of the line"));
            Assert.Equal(6, units.Select(unit => squad.SpotOf(unit)!.Value).Distinct().Count());

            // A thin wall, with ground that fits beyond it.
            squad.Fits = spot => spot.X < 1980.0f || spot.X > 2020.0f;
            squad.Stand(1900.0f, 0.0f);
            Assert.All(units, unit => Assert.True(squad.SpotOf(unit)!.Value.X < 1980.0f, "none beyond the wall"));

            squad.Fits = spot => false;
            squad.Stand(3000.0f, 0.0f);
            Assert.All(units, unit => Assert.Equal(new Vector2(3000.0f, 0.0f), squad.SpotOf(unit)));
        }
    }
}
