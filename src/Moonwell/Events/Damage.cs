namespace Moonwell
{
    /// <summary>One damage dealt to a unit: its target, its source when known, its amount, and whether it is an attack. A damage package hands a class of its own that extends it.</summary>
    public class Damage
    {
        /// <summary>Makes the damage of one event.</summary>
        internal Damage(Unit target, Unit? source, float amount, bool isAttack)
        {
            Target = target;
            Source = source;
            Amount = amount;
            IsAttack = isAttack;
        }

        /// <summary>The unit that takes the damage.</summary>
        [LocalSafe]
        public Unit Target { get; }

        /// <summary>The unit that deals the damage; null when it is not known.</summary>
        [LocalSafe]
        public Unit? Source { get; }

        /// <summary>The dummy that dealt the damage for its Source, or for a player, when one did; the spell-buff watch reads the dummy's spells.</summary>
        internal unit? Dummy;

        /// <summary>The amount of the damage; a reaction may change it.</summary>
        [LocalSafe]
        public virtual float Amount { get; set; } = 0.0f;

        /// <summary>The tag the code that dealt the damage gave it (Unit.Damage); null otherwise.</summary>
        [LocalSafe]
        public object? Tag { get; internal set; }

        /// <summary>
        /// Whether the damage is an attack: a unit's own attack, or damage from Unit.Damage called with its attack flag. It does not tell a
        /// spell from other damage that is no attack (cleave, spirit link and thorns are not attacks either), and this class has no damage
        /// type or attack type, so <c>!IsAttack</c> is not "a spell". The damage package's <c>Hit</c> (Moonwell.Damage) has
        /// <c>IsSpell</c>, <c>DamageKind</c> and the attack type.
        /// </summary>
        [LocalSafe]
        public bool IsAttack { get; }

        /// <summary>Whether the damage is one of a hit on everything in an area (Unit.Damage with area: true, and a spell template's area hits); false for a single target's and for damage the game made.</summary>
        [LocalSafe]
        public bool IsArea { get; internal set; }

        /// <summary>How much of its spell's power the damage carries, as the caller of Unit.Damage gave it; 1 for damage the game made.</summary>
        [LocalSafe]
        public float Power { get; internal set; } = 1.0f;
    }
}
