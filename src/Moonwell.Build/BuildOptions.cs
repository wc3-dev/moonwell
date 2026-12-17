namespace Moonwell.Build
{
    /// <summary>What a build is asked to do.</summary>
    public sealed class BuildOptions
    {
        /// <summary>True for a release build (RELEASE in place of DEBUG, comments removed); false for a development build.</summary>
        public bool Release { get; init; }

        /// <summary>Called with each step's name as it starts (<c>Compile C#</c>, <c>Read objects</c>, <c>Compile to Lua</c>, <c>Pack the map</c>), for the tool's progress.</summary>
        public Action<string>? Step { get; init; }

        /// <summary>Optional path for the built map archive; null writes to the project's default <c>build\&lt;Name&gt;.w3x</c>.</summary>
        public string? Output { get; init; }

        /// <summary>True to run the unused-object check even when an imported map has an unreadable old script.</summary>
        public bool CheckUnused { get; init; }

        /// <summary>True to say the warning of a game other than the one Moonwell's data was made from once for the process, not at each build: <c>moonwell watch</c> builds again and again.</summary>
        public bool SayGameVersionOnce { get; init; }

        /// <summary>
        /// The version the map's Moonwell packages must have: null for this build's own, <see cref="PackageSources.ToolVersion"/>.
        /// The tests set it for the packages they pack with a version of their own.
        /// </summary>
        internal string? PackageVersion { get; init; }
    }
}
