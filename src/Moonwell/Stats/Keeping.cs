namespace Moonwell
{
    /// <summary>What a unit's life or mana does when a step changes its most life or most mana (Unit.Step).</summary>
    public enum Keeping
    {
        /// <summary>The life or mana stays at the same percent of the most, as a set of the base does: 325 of 650 stepped to 750 is 375 of 750, and a full pool stays full.</summary>
        Percent = 0,

        /// <summary>The life or mana stays what it is, and falls to the new most when that is lower: 325 of 650 stepped to 750 is 325 of 750.</summary>
        Amount = 1,

        /// <summary>The life or mana moves by what the most moved: 325 of 650 stepped to 750 is 425 of 750, and stepped to 600 it is 275 of 600. Held between 1 (0 for mana) and the new most.</summary>
        Gain = 2,
    }
}
