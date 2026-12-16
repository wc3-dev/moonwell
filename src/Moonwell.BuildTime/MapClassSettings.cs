namespace Moonwell.BuildTime
{
    /// <summary>
    /// What the map's own <c>Map</c> class sets, which a <see cref="BuildCheck"/> reads through <see cref="MapReader.Settings"/>: the
    /// values the build writes over World Editor's when it makes the map. A setting the class leaves alone is empty or null.
    /// </summary>
    public sealed class MapClassSettings
    {
        /// <summary>The map's name; empty when the class sets none.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>The map's author; empty when the class sets none.</summary>
        public string Author { get; init; } = string.Empty;

        /// <summary>The map's description; empty when the class sets none.</summary>
        public string Description { get; init; } = string.Empty;

        /// <summary>The recommended players; empty when the class sets none.</summary>
        public string RecommendedPlayers { get; init; } = string.Empty;

        /// <summary>The playable area the class sets as <c>CameraBounds</c>; null when it sets none, which leaves World Editor's.</summary>
        public MapBounds? CameraBounds { get; init; }

        /// <summary>
        /// The ground tiles the class adds with <c>Tiles.Add</c>, as their four letters (<c>Lgrs</c>), in its order. <see cref="MapReader.Environment"/>
        /// lists them after those of <c>war3map.w3e</c>, as the built map does.
        /// </summary>
        public IReadOnlyList<string> Tiles { get; init; } = Array.Empty<string>();
    }

    /// <summary>A rectangle of the map in world coordinates, such as the playable area the map class sets.</summary>
    /// <param name="Left">The left side.</param>
    /// <param name="Bottom">The bottom side.</param>
    /// <param name="Right">The right side.</param>
    /// <param name="Top">The top side.</param>
    public sealed record MapBounds(float Left, float Bottom, float Right, float Top);

    /// <summary>
    /// A build step that runs once the map's game code has compiled, so that it can read what the map class sets
    /// (<see cref="MapReader.Settings"/>), and the map's ground with the tiles the class adds. It checks: it can <c>Warn</c>,
    /// <c>Fail</c>, <c>Report</c> and <c>Reads</c> as a <see cref="BuildStep"/> does, but it cannot <c>Give</c>, as the game is built
    /// by then. Checks run in the order of their class names, after the build's steps. Since 0.61.0.
    /// </summary>
    public abstract class BuildCheck : BuildStep
    {
    }
}
