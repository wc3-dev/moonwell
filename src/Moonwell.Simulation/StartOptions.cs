using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>What a test chooses for the game <c>Simulation.Start</c> makes of a map, beyond the map itself; every member left at its default starts the map as it is.</summary>
    public sealed class StartOptions
    {
        /// <summary>
        /// How many people play, when the test wants other than what the map lists: the map's slots that a person plays are
        /// cut to the first this many (the others stay empty, as unfilled lobby slots do), and its computers stay. More than the map lists is an
        /// <c>ArgumentException</c>, and so is a number past the game's 24 slots; give <see cref="Slots"/> for more. A map
        /// that lists no slots has one person in slot 0, or this many in slots 0 up, each alone on a team of their own (what the game
        /// does for the teams of such a map is not measured). 0 keeps the map's.
        /// </summary>
        public int People { get; set; }

        /// <summary>Slots of the test's own in place of the map's (<c>Map.Slots</c> is protected): each on its team, as the map's own are set up. <see cref="People"/> cuts them as it cuts the map's. Null keeps the map's.</summary>
        public List<Slot>? Slots { get; set; }

        /// <summary>
        /// Makes components, after the map is made, that are added to the game before the map's own components (or before
        /// those <c>components:</c> gives in their place); the map's stay. They are made after the map's constructor, so
        /// when both make a component of a class that keeps itself in a static <c>Current</c>, the test's is the one that stays there. The rule is:
        /// of every component of a class made in a start, the last made owns <c>Current</c>, and a list given as
        /// <c>components:</c> is made before the map, so its <c>Current</c> is the map's discarded one; use this to put a
        /// component in front of the map's own without that. Null adds none.
        /// </summary>
        public Func<Map, List<GameComponent>>? ComponentsBefore { get; set; }

        /// <summary>
        /// Files that are in front of the people before the game's first instant, as an earlier game of theirs left them:
        /// by slot, then by path under the map's save folder, with the text as <c>PlayerFile.Write</c> takes it. Each
        /// person's <c>Load</c> and <c>ReadFile</c> reads their own, as it does on their machine in the game, and answers
        /// to every machine. A slot no person plays is an <c>ArgumentException</c>. Null puts none.
        /// </summary>
        public Dictionary<int, Dictionary<string, string>>? Files { get; set; }

        /// <summary>
        /// The map's size in tiles across (of 128), when a test wants other than the map's own: the world then runs from half of it
        /// below 0 to half above, as a map made in World Editor does, and the ground is flat and open of that size. 0 takes the
        /// size from the map's last <c>moonwell build</c> (the terrain data it writes into the map's assembly for a map that
        /// references <c>Moonwell.Terrain</c>), else -4096 to 4096 as every simulation had before 0.57.0.
        /// </summary>
        public int TilesAcross { get; set; }

        /// <summary>The map's size in tiles up, as <see cref="TilesAcross"/>.</summary>
        public int TilesUp { get; set; }

        /// <summary>
        /// Whether <c>sim.InstallPathing()</c> keeps the ground open (walkable, flyable and buildable everywhere, with no water) where
        /// the map's own pathing, from its last <c>moonwell build</c>, would shape it. Off by default: the ground is the map's, so a unit
        /// placed in what the real map calls unwalkable ground cannot walk, and a building is refused where the map cannot be built on.
        /// <c>ground.Clear</c> opens one rect only. Has no effect on a map with no pathing from a build, whose ground is open either way.
        /// </summary>
        public bool OpenGround { get; set; }

        /// <summary>Whether a test fails as soon as the map reports an error or refuses a call: the start, <c>Run</c> or <c>RunUntil</c> that the report came in throws <see cref="ExpectationFailed"/> with the lines, once for each report. Off by default, as a map's tests may pass over errors they never looked at; <c>sim.Errors</c> keeps them either way.</summary>
        public bool FailOnError { get; set; }
    }
}
