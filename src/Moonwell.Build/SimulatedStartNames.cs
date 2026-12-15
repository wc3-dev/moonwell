#if !MOONWELL_LUA
namespace Moonwell.Build
{
    /// <summary>
    /// The names of the class the build writes into a map's assembly for a simulation to run (<c>SimulatedStart.g.cs</c>), written
    /// once: the build writes the class under these names, and Moonwell.Simulation looks for it in the map's assembly by them.
    /// </summary>
    internal static class SimulatedStartNames
    {
        /// <summary>The class's full name.</summary>
        internal const string Class = "Moonwell.Generated.SimulatedStart";

        /// <summary>The full name of the class that holds the map's <c>Main</c>, <c>MapMain.g.cs</c>.</summary>
        internal const string Main = "Moonwell.Generated.MapMain";

        /// <summary>The constant of <c>MapMain</c> that holds the camera bounds the map's script sets, as the left, bottom, right and top edge separated by commas.</summary>
        internal const string CameraBounds = "CameraBounds";

        /// <summary>The method that installs the hero experience table and the day's hours the map's gameplay constants give, which the game's start applies before anything registers.</summary>
        internal const string Constants = "InstallConstants";

        /// <summary>The method that makes the registrations that name only ids and strings, which the game's registry makes among the others.</summary>
        internal const string Register = "Register";

        /// <summary>The method that gives the pathing package's unit types' table (<c>Paths.UnitTypes</c>'s argument), written only when the build writes that call; a string, as the generated class names nothing outside Moonwell's core assembly.</summary>
        internal const string PathingUnitTypes = "PathingUnitTypes";

        /// <summary>The method that gives the pathing package's building types' table (<c>Paths.Buildings</c>'s argument), written only when the build writes that call.</summary>
        internal const string PathingBuildings = "PathingBuildings";
    }
}
#endif
