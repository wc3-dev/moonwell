namespace Moonwell
{
    /// <summary>The game has one screen filter, shared by the fades of the game, of a player and of a cinematic. This counts the fades, so a fade's later end does not take away a newer fade's colour, whoever made it.</summary>
    internal static class ScreenFades
    {
        // No initializer: a type with static setup can stop the script while it loads (StaticSetupTests).
        [InStep("a machine reads the count only against the numbers it handed out itself, to see whether a fade is still its newest, so one that counts a player's fade alone inside Local.For leaves what the others read the same")]
        private static int count;

        // No initializer, as for count.
        [InStep("it holds what this machine drew and only decides what this machine draws")]
        private static int drawn;

        /// <summary>Whether the fade is the last one drawn on this machine; another player's fade, drawn elsewhere, does not count.</summary>
        internal static bool IsOnScreen(int fade)
        {
            return fade == drawn;
        }

        /// <summary>Counts a fade and, when it is drawn on this machine, starts it; returns its number. A machine that does not draw it still counts it, so the counts of the machines that do agree.</summary>
        internal static int Begin(Color color, int fromAlpha, int toAlpha, float seconds, bool draw)
        {
            count++;
            if (draw)
            {
                drawn = count;
                Runtime.World.ScreenFilter(color.R, color.G, color.B, fromAlpha, toAlpha, seconds);
            }

            return count;
        }

        /// <summary>Takes the cover away if this machine draws the fade and has drawn none since.</summary>
        internal static void End(int fade, bool draw)
        {
            if (draw && fade == drawn)
            {
                Runtime.World.EndScreenFilter();
            }
        }

        internal static void Reset()
        {
            count = 0;
            drawn = 0;
        }
    }
}
