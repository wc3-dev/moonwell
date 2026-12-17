namespace Moonwell
{
    /// <summary>
    /// Whether the game has several people, which a few things Moonwell does on every machine depend on: what one machine reads of
    /// the game's own frames or ground may differ from another's, so with several people no machine asks for it. Decided once, by
    /// Runtime.Begin in the game's first instant on every machine (a test that never begins decides at the first ask), from the
    /// players' slots, which every machine reads alike: only a person counts, never a computer, and who leaves later changes
    /// nothing, so every machine keeps the answer it first gave.
    /// </summary>
    internal static class People
    {
        /// <summary>0 before the first ask, 1 for one person (or none), 2 for several.</summary>
        [InStep("set once, from the players' slots, which every machine reads alike; Runtime.Begin asks first, in the game's first instant on every machine, so a GameButton or a raise a map makes inside Local.For finds it decided")]
        private static int decided;

        /// <summary>Whether the game has more than one person playing, decided at the first ask.</summary>
        internal static bool Several()
        {
            if (decided == 0)
            {
                decided = Player.Users.Count > 1 ? 2 : 1;
            }

            return decided == 2;
        }

        /// <summary>Forgets the answer; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            decided = 0;
        }
    }
}
