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
        /// see <see cref="SimulatedGround"/> for what it answers and leaves out. Calling it again starts the ground afresh. On .NET a
        /// game started with a map has the unit types' and building types' tables of the map's last build in it, when its code asks
        /// where a building fits or a type's size; what the test gives with <c>UnitType</c> and <c>Building</c> comes on top.
        /// </summary>
        public SimulatedGround InstallPathing()
        {
            Ground = SimulatedGround.Install(World);
#if !MOONWELL_LUA
            // After the install, which clears the types: the map's last build's tables, before anything the test gives by hand.
            Ground.TakeInBuilt(builtStart);
#endif
            return Ground;
        }
    }
}
