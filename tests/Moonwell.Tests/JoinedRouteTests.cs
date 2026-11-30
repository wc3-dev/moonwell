using System.Text;
using Moonwell.AI.Combat;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>Lane walkers in the fast simulation, on .NET, on one route through places, as <c>Paths.FindPath</c> gives it (J207).</summary>
    public class JoinedRouteTests
    {
        private static readonly int Walker = ObjectTypes.FourCC("s0lw");
        private static readonly int Grunt = ObjectTypes.FourCC("s0lg");

        /// <summary>A lane walker with a route for each stretch of its lane, as the guide says: it takes up the next within 64 of the end of the one it walks.</summary>
        private sealed class StretchWalker : LaneWalker
        {
            private readonly List<Route> stretches;
            private int at;

            public StretchWalker(List<Route> stretches)
                : base(stretches[0])
            {
                this.stretches = stretches;
            }

            protected override void Think()
            {
                var points = stretches[at].Points;
                if (at < stretches.Count - 1 && new Vector2(Unit.X, Unit.Y).DistanceTo(points[points.Count - 1]) <= 64.0f)
                {
                    at++;
                    Route = stretches[at];
                }

                base.Think();
            }
        }

        /// <summary>A walker comes within 64 of each place in order, round a right angle, a sharp turn and a way that doubles back 200 away, and, round the two turns, also after a fight with an enemy it meets before half way to the corner.</summary>
        [Theory]
        [InlineData("0,0 1500,0 1500,1500", false)]
        [InlineData("0,0 1500,0 1500,1500", true)]
        [InlineData("0,0 1500,0 100,700", false)]
        [InlineData("0,0 1500,0 100,700", true)]
        [InlineData("0,0 1500,0 1500,200 0,200", false)]
        public void AWalkerPassesEachPlaceOfItsRouteInOrder(string placesText, bool fights)
        {
            var sim = Start();
            var places = placesText.Split(' ').Select(place => place.Split(',')).Select(xy => new Vector2(int.Parse(xy[0]), int.Parse(xy[1]))).ToArray();
            var route = Paths.FindPath(31f, places);
            Assert.True(route.Reaches, "every place is reached");

            var walker = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            walker.Add(new LaneWalker(route));
            var grunt = fights ? Unit.Create(Grunt, Player.Two, 400.0f, 100.0f, Game.Instance) : null;

            PassesInOrder(sim, walker, places);
            Assert.True(grunt == null || !grunt.IsAlive, "it killed the grunt it met");
        }

        /// <summary>A walker with a route for each stretch passes the corner also after a fight with an enemy it meets past half way to it.</summary>
        [Theory]
        [InlineData(1500, 1500)]
        [InlineData(100, 700)]
        public void AWalkerWithARouteForEachStretchPassesItsCornerAfterAFightPastHalfWay(int endX, int endY)
        {
            var sim = Start();
            var places = new[] { new Vector2(0.0f, 0.0f), new Vector2(1500.0f, 0.0f), new Vector2(endX, endY) };
            var stretches = new List<Route>
            {
                Paths.FindPath(31f, 0.0f, 0.0f, 1500.0f, 0.0f),
                Paths.FindPath(31f, 1500.0f, 0.0f, endX, endY),
            };

            var walker = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            walker.Add(new StretchWalker(stretches));
            var grunt = Unit.Create(Grunt, Player.Two, 1100.0f, 100.0f, Game.Instance);

            PassesInOrder(sim, walker, places);
            Assert.False(grunt.IsAlive, "it killed the grunt it met");
        }

        /// <summary>A simulation whose walkers take 4 swings to kill a grunt, which stands still, with flat open ground for the path search.</summary>
        private static Simulation Start()
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, new UnitNumbers { Life = 400.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 25, AcquisitionRange = 300.0f });
            sim.SetNumbers(Grunt, new UnitNumbers { Life = 100.0f, MoveSpeed = 0.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 5, AcquisitionRange = 100.0f });
            InstallPaths();
            return sim;
        }

        // Runs until the walker has come within 64 of each place in order: each is looked for once the one before it is passed.
        private static void PassesInOrder(Simulation sim, Unit walker, Vector2[] places)
        {
            var passed = 0;
            bool PassesAll()
            {
                while (passed < places.Length && new Vector2(walker.X, walker.Y).DistanceTo(places[passed]) <= 64.0f)
                {
                    passed++;
                }

                return passed == places.Length;
            }

            Assert.True(sim.RunUntil(PassesAll, 60.0f), $"it passed {passed} of {places.Length} places in order, and is at {walker.X}, {walker.Y}");
        }

        /// <summary>Flat open ground 8,192 across for the path search.</summary>
        private static void InstallPaths()
        {
            var terrain = new FakeTerrainWorld { AreaMinX = -4000f, AreaMinY = -4000f, AreaMaxX = 4000f, AreaMaxY = 4000f };
            const int corners = 65;
            var text = new StringBuilder();
            for (var k = 0; k < corners * corners; k++)
            {
                text.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(terrain, corners, corners, -4096f, -4096f, text.ToString());
            Paths.Install(new FakePathingWorld(terrain));
        }
    }
}
