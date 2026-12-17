namespace Moonwell
{
    /// <summary>Who controls a player slot.</summary>
    public enum Controller
    {
        /// <summary>A person.</summary>
        User = 0,

        /// <summary>A computer.</summary>
        Computer = 1,

        /// <summary>A rescuable player.</summary>
        Rescuable = 2,

        /// <summary>A neutral player.</summary>
        Neutral = 3,

        /// <summary>The creeps.</summary>
        Creep = 4,

        /// <summary>No one.</summary>
        None = 5,
    }
}
