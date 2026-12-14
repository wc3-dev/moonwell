namespace Moonwell.Testing
{
    /// <summary>Cases for the physics package in a Simulation (J600): a lifted unit falling and landing, a missile reaching a unit, and a wall met, on the open ground InstallPathing gives, with the default step of 1/32 second.</summary>
    public static class SimulatedPhysicsCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        /// <summary>Makes a footman of the game at a place, and takes it in.</summary>
        private static Unit UnitAt(Simulation sim, float x, float y)
        {
            var handle = sim.World.NewUnit(Footman);
            sim.World.MoveUnit(handle, x, y);
            return Unit.Of(handle)!;
        }

        /// <summary>Places a shot with a unit and a wall contact at a place with a velocity along x, and gives it back.</summary>
        private static Shot ShotAt(float x, float y, float z, float vx, Contact wall)
        {
            var shot = new Shot();
            shot.WallContact = wall;
            Missile.Create(shot, x, y, z, Game.Instance);
            shot.VX = vx;
            return shot;
        }

        /// <summary>Push(0, 0, 400) on a footman: its fly height rises to about 100 and falls back to 0 under Physics.Gravity, the push ends after about a second, and it does not move along the ground.</summary>
        public static void BodyFallsAndLands(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.InstallPathing();
            var unit = UnitAt(sim, 512.0f, 512.0f);
            unit.Push(0.0f, 0.0f, 400.0f);
            Expect.True(unit.IsPushed(), "it is pushed");
            var peak = 0.0f;
            var steps = 0;
            for (var i = 0; i < 64 && unit.IsPushed(); i++)
            {
                sim.World.Advance(Interactions.Step);
                steps++;
                if (unit.FlyHeight > peak)
                {
                    peak = unit.FlyHeight;
                }
            }

            Expect.True(peak > 99.0f && peak < 101.0f, "it rises to 400 * 400 / (2 * 800), was " + peak);
            Expect.True(steps >= 32 && steps <= 33, "it is down after a second, within a step; " + steps + " steps");
            Expect.True(!unit.IsPushed(), "the push has ended");
            Expect.Near(0.0f, unit.FlyHeight, "on the ground");
            Expect.Near(512.0f, unit.X, "x kept");
            Expect.Near(512.0f, unit.Y, "y kept");
        }

        /// <summary>A knockback moves the unit along the ground by the distance, the simulation's own place for it.</summary>
        public static void KnockbackMovesTheUnit(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.InstallPathing();
            var unit = UnitAt(sim, 512.0f, 512.0f);
            unit.Knockback(0.0f, 300.0f, 0.5f);
            for (var i = 0; i < 64 && unit.IsPushed(); i++)
            {
                sim.World.Advance(Interactions.Step);
            }

            Expect.True(!unit.IsPushed(), "the knockback has ended");
            Expect.True(unit.X > 750.0f && unit.X < 830.0f, "it went about 300 along x, was " + unit.X);
            Expect.Near(512.0f, unit.Y, "y kept");
        }

        /// <summary>A shot flying along x at the height of a footman's middle meets it once, as a unit, short of its middle.</summary>
        public static void MissileReachesAUnit(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.InstallPathing();
            var target = UnitAt(sim, 600.0f, 512.0f);
            var shot = ShotAt(0.0f, 512.0f, 60.0f, 800.0f, Contact.None);
            for (var i = 0; i < 96 && shot.Impacts.Count < 1; i++)
            {
                sim.World.Advance(Interactions.Step);
            }

            Expect.Equal(1, shot.Impacts.Count, "it met something");
            Expect.Same(target, shot.Met[0], "the footman is the impact's Other");
            Expect.Equal((int)ImpactKind.Unit, (int)shot.Impacts[0].Kind, "as a unit");
            Expect.True(shot.Impacts[0].X > 500.0f && shot.Impacts[0].X < 600.0f, "short of the footman's middle, was " + shot.Impacts[0].X);
        }

        /// <summary>A shot flying along x into a wall with WallContact Bounce meets the wall once and goes back.</summary>
        public static void MissileMeetsAWall(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.InstallPathing();
            var wall = Wall.Create(600.0f, 200.0f, 600.0f, 800.0f, Game.Instance);
            var shot = ShotAt(400.0f, 500.0f, 100.0f, 600.0f, Contact.Bounce);
            for (var i = 0; i < 64 && shot.Impacts.Count < 1; i++)
            {
                sim.World.Advance(Interactions.Step);
            }

            Expect.Equal(1, shot.Impacts.Count, "it met the wall");
            Expect.Same(wall, shot.Met[0], "the wall is the impact's Other");
            Expect.Equal((int)ImpactKind.Wall, (int)shot.Impacts[0].Kind, "of a wall");
            Expect.True(shot.VX < 0.0f, "it goes back, at " + shot.VX);
        }
    }
}
