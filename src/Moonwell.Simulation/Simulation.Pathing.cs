namespace Moonwell
{
    public sealed partial class Simulation
    {
        /// <summary>The ground the terrain and pathing packages run on, once <see cref="InstallPathing"/> has installed them; null before.</summary>
        public SimulatedGround? Ground { get; private set; }

        /// <summary>
        /// Installs the terrain and pathing packages on open ground, so that code that finds paths (<c>Paths.FindPathFor</c>,
        /// <c>Paths.CanStand</c>, <c>Paths.CollisionOf</c>, <c>Terrain.IsWalkable</c> and the rest) runs in the test. A
        /// simulation does not install them by itself, as a map that does not use them would pay for them. Call it once the
        /// game has started, before the code that asks. It returns the ground, to shape with <c>Block</c> and <c>Water</c>;
        /// see <see cref="SimulatedGround"/> for what it answers and leaves out. Calling it again starts the ground afresh.
        /// </summary>
        public SimulatedGround InstallPathing()
        {
            Ground = SimulatedGround.Install(World);
            return Ground;
        }
    }
}
