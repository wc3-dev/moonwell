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

        /// <summary>The method that installs the hero experience table and the day's hours the map's gameplay constants give, which the game's start applies before anything registers.</summary>
        internal const string Constants = "InstallConstants";

        /// <summary>The method that makes the registrations that name only ids and strings, which the game's registry makes among the others.</summary>
        internal const string Register = "Register";
    }
}
#endif
