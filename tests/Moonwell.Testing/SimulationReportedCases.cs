namespace Moonwell.Testing
{
    /// <summary>Cases for what the simulation plays of walking units, on the game's own footman.</summary>
    public static class SimulationReportedCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        private static void Steps(Simulation sim, int count)
        {
            for (var i = 0; i < count; i++)
            {
                sim.Run(0.02f);
            }
        }

        /// <summary>A move goes on at the move speed the unit has at each step: a speed set mid-walk, down or up, is the speed of the steps after it, from where the unit stands, and the walk still ends exactly on the point.</summary>
        public static void WalkFollowsSpeedChange(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            unit.OrderAt("move", 2000.0f, 0.0f); // 270 a second: ceil(2000 x 50 / 270) = 371 steps, ready at 9
            Steps(sim, 50); // 42 walking steps
            var before = unit.X;
            Expect.Near(2000.0f * 42.0f / 371.0f, before, "at 270 after a second"); // 226.42
            unit.MoveSpeed = 150.0f;
            // The next step plans again from there: 1773.58 to go at 150 is ceil(591.19) = 592 steps of 2.996.
            Steps(sim, 50);
            Expect.Near((2000.0f - before) * 50.0f / 592.0f, unit.X - before, "at 150 in the next second"); // 149.80
            unit.MoveSpeed = 300.0f;
            // 1623.8 to go at 300 is ceil(270.6) = 271 steps of 5.99.
            var middle = unit.X;
            Steps(sim, 50);
            Expect.Near((2000.0f - middle) * 50.0f / 271.0f, unit.X - middle, "at 300 after that");
            Expect.True(sim.RunUntil(() => unit.CurrentOrder == "", 10.0f), "it arrives");
            Expect.True(unit.X == 2000.0f && unit.Y == 0.0f, "on the point, not " + unit.X + ", " + unit.Y);
            Expect.Equal(1, sim.OrdersOf(unit), "one order");
        }
    }
}
