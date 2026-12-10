namespace Moonwell.Testing
{
    /// <summary>Cases for J223 in release/0.32.0: the terrain and pathing packages in a Simulation, on open ground the test shapes.</summary>
    public static class Release032PathingCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        /// <summary>Before InstallPathing the packages are not there; after it, ground is walkable and a path runs straight across open ground.</summary>
        public static void OpenGround(FakeWorld world)
        {
            var sim = Simulation.Start();
            Expect.True(sim.Ground == null, "no ground before InstallPathing");
            var ground = sim.InstallPathing();
            Expect.Same(ground, sim.Ground, "Ground is the installed ground");
            Expect.True(Terrain.IsWalkable(100.0f, 100.0f), "open ground is walkable");
            Expect.True(Terrain.IsBuildable(100.0f, 100.0f), "and buildable");
            var route = Paths.FindPath(31.0f, 0.0f, 0.0f, 500.0f, 0.0f);
            Expect.True(route.Reaches, "the path reaches over open ground");
            Expect.True(route.Length < 520.0f, "and is about straight");
        }

        /// <summary>A wall the test blocks makes the path go through its gap, and a type given to the ground gives FindPathFor its size.</summary>
        public static void WallAndGap(FakeWorld world)
        {
            var sim = Simulation.Start();
            var ground = sim.InstallPathing();
            ground.UnitType("hfoo", 31.0f);
            Expect.Near(31.0f, Paths.CollisionOf(Footman), "the size given for the type");
            ground.Block(0.0f, -2000.0f, 63.0f, -1.0f);
            ground.Block(0.0f, 100.0f, 63.0f, 2000.0f);
            Expect.True(!Terrain.IsWalkable(32.0f, -500.0f), "the wall is not walkable");
            Expect.True(!Paths.CanStand(31.0f, 32.0f, -500.0f), "nothing stands in the wall");
            var route = Paths.FindPathFor(Footman, -300.0f, -300.0f, 400.0f, -300.0f);
            Expect.True(route.Reaches, "the path reaches through the gap");
            Expect.True(route.Length > 1000.0f, "and is much longer than the 700 across");
            ground.Clear(0.0f, -2000.0f, 63.0f, 2000.0f);
            var open = Paths.FindPathFor(Footman, -300.0f, -300.0f, 400.0f, -300.0f);
            Expect.True(open.Length < route.Length, "taking the wall away shortens the path");
        }

        /// <summary>A unit standing on the ground takes its square: a footman cannot stand on another, and the nearest spot is beside it.</summary>
        public static void UnitsStandInTheWay(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.InstallPathing();
            Expect.True(Paths.CanStand(31.0f, 200.0f, 200.0f), "free ground");
            var handle = sim.World.NewUnit(Footman);
            sim.World.MoveUnit(handle, 200.0f, 200.0f);
            Expect.True(!Paths.CanStand(31.0f, 200.0f, 200.0f), "a unit stands there");
            var spot = Paths.NearestSpot(31.0f, 200.0f, 200.0f);
            Expect.True(spot.X != 200.0f || spot.Y != 200.0f, "the nearest spot is beside it");
            Expect.True(Paths.CanStand(31.0f, spot.X, spot.Y), "and fits");
        }
    }
}
