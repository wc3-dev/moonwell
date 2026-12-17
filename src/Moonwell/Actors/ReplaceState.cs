namespace Moonwell
{
    /// <summary>How <see cref="Unit.Replace(int, Scope, ReplaceState)"/> sets the new unit's life and mana, as Blizzard.j's bj_UNIT_STATE_METHOD_ constants do.</summary>
    public enum ReplaceState
    {
        /// <summary>The new unit has the same share of its most life as the old had of its most, and the same share of its most mana when both have mana (bj_UNIT_STATE_METHOD_RELATIVE).</summary>
        Relative = 0,

        /// <summary>The new unit has the old unit's life, and its mana when it has mana (bj_UNIT_STATE_METHOD_ABSOLUTE); the game holds a life above the new most to it.</summary>
        Absolute = 1,

        /// <summary>The new unit keeps the life and mana a unit of its type is made with (bj_UNIT_STATE_METHOD_DEFAULTS).</summary>
        Defaults = 2,

        /// <summary>The new unit has its most life and its most mana (bj_UNIT_STATE_METHOD_MAXIMUM).</summary>
        Maximum = 3,
    }
}
