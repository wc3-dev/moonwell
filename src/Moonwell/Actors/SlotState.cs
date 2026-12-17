namespace Moonwell
{
    /// <summary>Whether a player slot is in the game: empty, playing, or left.</summary>
    public enum SlotState
    {
        /// <summary>No one is in the slot.</summary>
        Empty = 0,

        /// <summary>A person or a computer plays in the slot.</summary>
        Playing = 1,

        /// <summary>The slot's player has left the game.</summary>
        Left = 2,
    }
}
