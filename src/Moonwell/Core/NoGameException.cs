#if !MOONWELL_LUA
using System;

namespace Moonwell
{
    /// <summary>
    /// Thrown on .NET when code reaches for the game while there is none: the build constructs the map's classes (the map
    /// class, the declared objects and the components they make) before any game exists. The build names the class and
    /// the line that made the call, by this type's name. The game's Lua has no such check, as it always has a game.
    /// </summary>
    internal sealed class NoGameException : InvalidOperationException
    {
        public NoGameException(string what)
            : base(what + " is not there: no game exists while the build constructs the map's classes")
        {
            What = what;
        }

        /// <summary>What was reached for: the game's world, or Game.Instance.</summary>
        public string What { get; }
    }
}
#endif
