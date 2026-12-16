using System.Collections.Generic;

namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>Set by a member whose change the pool cannot put back: the unit is removed when it ends, not kept (UnitPool).</summary>
        internal bool poolRefuses;

        /// <summary>The value a member changed on this unit, as it was before the first change in this life, by the key of UnitPool's put-back list; null until a change on a unit of a pooled type.</summary>
        internal Dictionary<int, float>? poolWas;

        /// <summary>The level an ability of the unit's type had before the first level change by code, by ability id.</summary>
        internal OrderedMap<int, int>? poolLevels;

        /// <summary>The abilities code gave the unit, which the pool takes off when the unit is kept.</summary>
        internal List<int>? poolAdded;

        /// <summary>The abilities whose cooldown code started, which the pool ends again.</summary>
        internal List<int>? poolCooled;

#if DEBUG
        /// <summary>The first member that marked the unit, for the development build's note when it is removed instead of kept.</summary>
        internal string? poolWhy;
#endif
    }
}
