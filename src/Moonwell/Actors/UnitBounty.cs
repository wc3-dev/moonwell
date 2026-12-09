namespace Moonwell
{
    /// <summary>
    /// What a unit awards for its death in one resource, as the game holds it for that unit now: a base and dice, so the award is
    /// the base plus that many dice of that many sides, from <c>unit.Bounty</c> (gold) and <c>unit.LumberBounty</c>. A value read
    /// when asked, not a view: asking again reads the game again. Every number is 0 for a unit gone from the game and for a unit
    /// whose type awards none.
    /// </summary>
    [LocalSafe]
    public readonly struct UnitBounty
    {
        internal UnitBounty(int baseAmount, int dice, int sides)
        {
            Base = baseAmount;
            Dice = dice;
            Sides = sides;
        }

        /// <summary>The amount awarded before the dice.</summary>
        public int Base { get; }

        /// <summary>How many dice are rolled and added to the base.</summary>
        public int Dice { get; }

        /// <summary>The sides of each die.</summary>
        public int Sides { get; }
    }
}
