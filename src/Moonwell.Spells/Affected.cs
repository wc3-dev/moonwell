namespace Moonwell.Spells
{
    /// <summary>Whose units a spell template takes by default (<c>Affects</c>), by the side of the caster's player.</summary>
    public enum Affected
    {
        /// <summary>The caster's player's enemies, Neutral Hostile's units among them.</summary>
        Enemies = 0,

        /// <summary>The caster's player's own units, the caster too, and those of players allied to it; Neutral Passive's are left out.</summary>
        Allies = 1,

        /// <summary>Every unit, whoever it belongs to.</summary>
        Everyone = 2,
    }
}
