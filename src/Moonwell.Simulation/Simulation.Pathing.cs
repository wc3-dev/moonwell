using System;

namespace Moonwell
{
    public sealed partial class Simulation
    {
        /// <summary>The map's own ground from its last build, when the world takes its size from it; null for the open ground of a given or default size.</summary>
        private MapGround? mapGround;

        /// <summary>Whether the ground keeps open where the map's pathing file would shape it (<see cref="StartOptions.OpenGround"/>).</summary>
        private bool openGround;

        /// <summary>Sets the world's size before anything reads it: the options' tiles, else the map's terrain data the build wrote (the same file the game's start installs the terrain package from), else the default.</summary>
        private void TakeInSize(Map map, StartOptions? options)
        {
            mapGround = null;
            openGround = options != null && options.OpenGround;
            if (options != null && (options.TilesAcross != 0 || options.TilesUp != 0))
            {
                if (options.TilesAcross <= 0 || options.TilesUp <= 0)
                {
                    throw new ArgumentException("StartOptions.TilesAcross is " + options.TilesAcross + " and TilesUp " + options.TilesUp + ": give both, 1 or more, or neither for the map's own size", nameof(options));
                }

                var halfAcross = options.TilesAcross * 64f;
                var halfUp = options.TilesUp * 64f;
                World.SetWorldBounds(-halfAcross, -halfUp, halfAcross, halfUp);
                return;
            }

#if !MOONWELL_LUA
            mapGround = MapGround.Read(map.GetType().Assembly);
            if (mapGround != null)
            {
                World.SetWorldBounds(mapGround.Left, mapGround.Bottom, mapGround.Left + (mapGround.Columns - 1) * 128f, mapGround.Bottom + (mapGround.Rows - 1) * 128f);
            }
#endif
        }

        /// <summary>The ground the terrain and pathing packages run on, once <see cref="InstallPathing"/> has installed them; null before.</summary>
        public SimulatedGround? Ground { get; private set; }

        /// <summary>
        /// Installs the terrain and pathing packages on open ground, so that code that finds paths (<c>Paths.FindPathFor</c>,
        /// <c>Paths.CanStand</c>, <c>Paths.CollisionOf</c>, <c>Terrain.IsWalkable</c> and the rest) runs in the test. A
        /// simulation installs them by itself at the start of a map that references the physics package (the Spells package
        /// does), and not for any other, which would pay for them for nothing. Call it for the rest once the game has started,
        /// before the code that asks; for a map that has them, it starts the ground afresh (<see cref="Ground"/> is the new one). It returns the ground, to shape with <c>Block</c> and <c>Water</c>;
        /// see <see cref="SimulatedGround"/> for what it answers and leaves out. Calling it again starts the ground afresh. On .NET a
        /// game started with a map has the unit types' and building types' tables of the map's last build in it, when its code asks
        /// where a building fits or a type's size; what the test gives with <c>UnitType</c> and <c>Building</c> comes on top.
        /// </summary>
        public SimulatedGround InstallPathing()
        {
            Ground = SimulatedGround.Install(World, mapGround, openGround);
#if !MOONWELL_LUA
            // After the install, which clears the types: the map's last build's tables, before anything the test gives by hand.
            Ground.TakeInBuilt(builtStart);
#endif
            return Ground;
        }
    }
}
