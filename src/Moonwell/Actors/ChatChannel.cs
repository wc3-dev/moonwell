namespace Moonwell
{
    /// <summary>The channel a chat line shows as coming through, for <c>Player.ShowChat</c>: the tag the game puts before the sender's name.</summary>
    public enum ChatChannel
    {
        /// <summary>A line to everyone: "[All]".</summary>
        All = 0,

        /// <summary>A line to allies: "[Allies]".</summary>
        Allies = 1,

        /// <summary>A line to observers: "[Observers]".</summary>
        Observers = 2,

        /// <summary>A private line to one player: "[Private]".</summary>
        Private = 3,
    }
}
