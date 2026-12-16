namespace Moonwell
{
    /// <summary>
    /// What a unit type costs, how long it takes and what a building of it does, for a simulation that runs production
    /// (<c>sim.World.RunProduction</c>, since 0.62.0). On .NET a type with none given reads these from its object data; in
    /// Lua there is no object data, so a test gives them with <c>sim.SetProduction</c>. A number left at -1 or an
    /// array left null is not known, and the simulation says so (an <c>InvalidOperationException</c> naming the type) where
    /// it needs it, as a guess of 0 would be wrong.
    /// </summary>
    public sealed class ProductionNumbers
    {
        /// <summary>The gold the type costs; -1 when not known.</summary>
        public int GoldCost = -1;

        /// <summary>The lumber the type costs; -1 when not known.</summary>
        public int LumberCost = -1;

        /// <summary>The seconds the type takes to train or to build; -1 when not known.</summary>
        public float BuildTime = -1.0f;

        /// <summary>The food a unit of the type uses; -1 takes the <c>Food</c> of the type's <c>UnitNumbers</c>, and fails where there are none.</summary>
        public int Food = -1;

        /// <summary>The food a building of the type gives the player once it stands; 0 for a type that gives none.</summary>
        public int FoodMade;

        /// <summary>The unit types a building of the type trains, an altar's heroes too; null when not known, an empty array for none.</summary>
        public int[]? Trains;

        /// <summary>The upgrades a building of the type researches; null when not known, an empty array for none.</summary>
        public int[]? Researches;

        /// <summary>The types the owner must have (or an upgrade at level 1 or more) before the type can be trained or built; null or empty for none.</summary>
        public int[]? Requires;

        /// <summary>The types that count as this one where a type requires it, as World Editor's Dependency Equivalents; null or empty for none.</summary>
        public int[]? Equivalents;

        /// <summary>The building types a building of the type upgrades to; null or empty for none.</summary>
        public int[]? UpgradesTo;

        /// <summary>The building types a worker of the type builds; null when not known, an empty array for none.</summary>
        public int[]? Builds;

        /// <summary>The race of a worker of the type, which decides what it does while it builds; <c>Unknown</c> when not known.</summary>
        public BuilderRace Race;
    }

    /// <summary>The race of a worker, which decides what the game's worker does while its building rises (since 0.62.0).</summary>
    public enum BuilderRace
    {
        /// <summary>Not known: an order to build says so.</summary>
        Unknown,

        /// <summary>A Peasant works at its building until it is done, and the building rises only while it does.</summary>
        Human,

        /// <summary>A Peon goes into the building and comes out when it is done.</summary>
        Orc,

        /// <summary>An Acolyte lays the building down and is free a second later; the building rises alone.</summary>
        Undead,

        /// <summary>A Wisp goes into the building and comes out when it is done.</summary>
        NightElf,
    }

    /// <summary>
    /// An upgrade's levels with the cost, time and requirements of each, for a simulation that runs production (since 0.62.0).
    /// On .NET an upgrade with none given reads them from its object data; in Lua a test gives them with
    /// <c>sim.SetUpgrade</c>. Each array has one entry for each level, level 1 first.
    /// </summary>
    public sealed class UpgradeNumbers
    {
        /// <summary>The number of levels.</summary>
        public int Levels = 1;

        /// <summary>The gold each level costs.</summary>
        public int[] Gold = new int[0];

        /// <summary>The lumber each level costs.</summary>
        public int[] Lumber = new int[0];

        /// <summary>The seconds each level takes.</summary>
        public float[] Time = new float[0];

        /// <summary>The types the owner must have before each level (the upgrade ids count at level 1 or more); null or an empty entry for none.</summary>
        public int[][]? Requires;
    }
}
