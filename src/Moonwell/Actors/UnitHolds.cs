namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The bit of holdBits for a stun.</summary>
        internal const int StunBit = 1;

        /// <summary>The bit of holdBits for a root.</summary>
        internal const int RootBit = 2;

        /// <summary>Which of a stun and a root are on the unit, for the reads that must cost nothing in a map that has none.</summary>
        internal int holdBits;

        /// <summary>
        /// Whether the unit is stunned by <c>Stun</c>: false for a unit the game stunned (Storm Bolt) or the map paused.
        /// </summary>
        [LocalSafe]
        public bool IsStunned => (holdBits & StunBit) != 0;

        /// <summary>Whether the unit is rooted by <c>Root</c>: false for a unit the game ensnared.</summary>
        [LocalSafe]
        public bool IsRooted => (holdBits & RootBit) != 0;

        /// <summary>
        /// Stuns the unit for a time and/or while a scope lasts, with the game's own hold, so that the map's pause
        /// (<c>IsPaused</c>) is left as it is: the unit stands still and shows the game's stun stars over its head, its
        /// current order reads as a stun's, and a brain thinks no more until it ends. An order it is given meanwhile is
        /// taken and waits: at the end the last of them is carried out, and with none the unit goes on with the order it
        /// had. A swing under way is dropped and a channel under way ends. Cooldowns, buffs and timed life run on. A
        /// second stun does not add up: the unit is stunned until the last of its stuns ends. It ends sooner when the
        /// unit dies, and a unit's <c>CrowdControlReduction</c> shortens the time. With no seconds and no scope nothing is
        /// done; with only a scope, it lasts until the scope ends. A Storm Bolt on the unit, and the map's pause, hold
        /// it on their own, and each lets go on its own. Does nothing once the unit is gone.
        /// </summary>
        public void Stun(float seconds, Unit? source = null, Scope? heldBy = null)
        {
            if (InGame() && (seconds > 0.0f || heldBy != null))
            {
                Apply(new Stunned(seconds), source, heldBy);
            }
        }

        /// <summary>
        /// Roots the unit for a time and/or while a scope lasts, as <c>Stun</c> does, but it still attacks and casts: it
        /// walks no more (its prop window is 0), and the game's ensnare shows at its feet. A walking order is taken and
        /// not carried out while it lasts, and the unit still turns to attack and casts at a target in range. A place the
        /// map gives the unit (<c>X</c>, <c>Y</c>, <c>Teleport</c>, <c>PlaceAt</c>), or a push, is kept. A brain's move order
        /// to a place is refused while it lasts. Does nothing once the unit is gone.
        /// </summary>
        public void Root(float seconds, Unit? source = null, Scope? heldBy = null)
        {
            if (InGame() && (seconds > 0.0f || heldBy != null))
            {
                Apply(new Rooted(seconds), source, heldBy);
            }
        }
    }
}
