namespace Moonwell
{
    /// <summary>
    /// A small unit frame that follows a unit's Pet, of the UI kit's HUD (J71), to stand under the master's own frame: it
    /// shows the pet, another one when Pet changes, and hides while there is none, as when the pet died or left the game. It is laid out by
    /// Compact() and Clickable, so a click selects the pet; a map may change both.
    /// </summary>
    public class PetFrame : UnitFrame
    {
        internal Unit? followed;

        internal bool reading;

        /// <summary>Makes a frame that follows no one yet, to be added to the screen or to another frame.</summary>
        public PetFrame()
        {
            Compact();
            Clickable = true;
        }

        /// <summary>The unit whose pet the frame follows; null when none.</summary>
        [LocalSafe]
        public Unit? Followed => followed;

        /// <summary>Follows a unit's Pet from now on, read 20 times a second; null follows no one and hides the frame. A master that leaves the game has no pet.</summary>
        public void Follow(Unit? master)
        {
            if (HasEnded)
            {
                return;
            }

            followed = master;
            Read();
            if (master != null && !reading)
            {
                reading = true;
                KitTicks.Join(ReadAgain);
            }
        }

        private bool ReadAgain()
        {
            if (HasEnded || followed == null)
            {
                reading = false;
                return false;
            }

            Read();
            return true;
        }

        private void Read()
        {
            var pet = followed?.Pet;
            if (pet != Unit)
            {
                Show(pet);
            }
        }
    }
}
