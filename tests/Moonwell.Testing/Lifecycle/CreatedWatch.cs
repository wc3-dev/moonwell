using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>A game component that keeps every unit OnUnitCreated is given, in turn.</summary>
    public sealed class CreatedWatch : GameComponent
    {
        /// <summary>The units OnUnitCreated was given.</summary>
        public readonly List<Unit> Seen = new List<Unit>();

        /// <summary>What IsIllusion read for each unit, as OnUnitCreated was given it.</summary>
        public readonly List<bool> Illusions = new List<bool>();

        /// <summary>Keeps the unit.</summary>
        public override void OnUnitCreated(Unit createdUnit)
        {
            Seen.Add(createdUnit);
            Illusions.Add(createdUnit.IsIllusion);
        }
    }
}
