using Moonwell.Hosting;

namespace Moonwell
{
    public sealed partial class Player
    {
        /// <summary>The player in slot 0, the lobby's Player 1. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player One => Get(0);

        /// <summary>The player in slot 1, the lobby's Player 2. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Two => Get(1);

        /// <summary>The player in slot 2, the lobby's Player 3. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Three => Get(2);

        /// <summary>The player in slot 3, the lobby's Player 4. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Four => Get(3);

        /// <summary>The player in slot 4, the lobby's Player 5. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Five => Get(4);

        /// <summary>The player in slot 5, the lobby's Player 6. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Six => Get(5);

        /// <summary>The player in slot 6, the lobby's Player 7. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Seven => Get(6);

        /// <summary>The player in slot 7, the lobby's Player 8. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Eight => Get(7);

        /// <summary>The player in slot 8, the lobby's Player 9. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Nine => Get(8);

        /// <summary>The player in slot 9, the lobby's Player 10. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Ten => Get(9);

        /// <summary>The player in slot 10, the lobby's Player 11. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Eleven => Get(10);

        /// <summary>The player in slot 11, the lobby's Player 12. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Twelve => Get(11);

        /// <summary>The player in slot 12, the lobby's Player 13. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Thirteen => Get(12);

        /// <summary>The player in slot 13, the lobby's Player 14. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Fourteen => Get(13);

        /// <summary>The player in slot 14, the lobby's Player 15. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Fifteen => Get(14);

        /// <summary>The player in slot 15, the lobby's Player 16. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Sixteen => Get(15);

        /// <summary>The player in slot 16, the lobby's Player 17. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Seventeen => Get(16);

        /// <summary>The player in slot 17, the lobby's Player 18. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Eighteen => Get(17);

        /// <summary>The player in slot 18, the lobby's Player 19. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Nineteen => Get(18);

        /// <summary>The player in slot 19, the lobby's Player 20. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Twenty => Get(19);

        /// <summary>The player in slot 20, the lobby's Player 21. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player TwentyOne => Get(20);

        /// <summary>The player in slot 21, the lobby's Player 22. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player TwentyTwo => Get(21);

        /// <summary>The player in slot 22, the lobby's Player 23. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player TwentyThree => Get(22);

        /// <summary>The player in slot 23, the lobby's Player 24. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player TwentyFour => Get(23);

        /// <summary>The player in the game with this colour, the first in slot order; null when nobody in the game has it.</summary>
        [LocalSafe]
        public static Player? ByColor(PlayerColor color)
        {
            var playing = Playing;
            for (var i = 0; i < playing.Count; i++)
            {
                if (playing[i].Color == color)
                {
                    return playing[i];
                }
            }

            return null;
        }

        /// <summary>The player in the game coloured red, the lobby's red; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Red => ByColor(PlayerColor.Red);

        /// <summary>The player in the game coloured blue, the lobby's blue; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Blue => ByColor(PlayerColor.Blue);

        /// <summary>The player in the game coloured cyan, the lobby's teal; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Cyan => ByColor(PlayerColor.Cyan);

        /// <summary>The player in the game coloured purple, the lobby's purple; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Purple => ByColor(PlayerColor.Purple);

        /// <summary>The player in the game coloured yellow, the lobby's yellow; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Yellow => ByColor(PlayerColor.Yellow);

        /// <summary>The player in the game coloured orange, the lobby's orange; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Orange => ByColor(PlayerColor.Orange);

        /// <summary>The player in the game coloured green, the lobby's green; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Green => ByColor(PlayerColor.Green);

        /// <summary>The player in the game coloured pink, the lobby's pink; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Pink => ByColor(PlayerColor.Pink);

        /// <summary>The player in the game coloured light gray, the lobby's gray; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? LightGray => ByColor(PlayerColor.LightGray);

        /// <summary>The player in the game coloured light blue, the lobby's light blue; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? LightBlue => ByColor(PlayerColor.LightBlue);

        /// <summary>The player in the game coloured aqua, the lobby's dark green; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Aqua => ByColor(PlayerColor.Aqua);

        /// <summary>The player in the game coloured brown, the lobby's brown; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Brown => ByColor(PlayerColor.Brown);

        /// <summary>The player in the game coloured maroon, the lobby's maroon; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Maroon => ByColor(PlayerColor.Maroon);

        /// <summary>The player in the game coloured navy, the lobby's navy; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Navy => ByColor(PlayerColor.Navy);

        /// <summary>The player in the game coloured turquoise, the lobby's turquoise; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Turquoise => ByColor(PlayerColor.Turquoise);

        /// <summary>The player in the game coloured violet, the lobby's violet; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Violet => ByColor(PlayerColor.Violet);

        /// <summary>The player in the game coloured wheat, the lobby's wheat; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Wheat => ByColor(PlayerColor.Wheat);

        /// <summary>The player in the game coloured peach, the lobby's peach; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Peach => ByColor(PlayerColor.Peach);

        /// <summary>The player in the game coloured mint, the lobby's mint; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Mint => ByColor(PlayerColor.Mint);

        /// <summary>The player in the game coloured lavender, the lobby's lavender; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Lavender => ByColor(PlayerColor.Lavender);

        /// <summary>The player in the game coloured coal, the lobby's coal; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Coal => ByColor(PlayerColor.Coal);

        /// <summary>The player in the game coloured snow, the lobby's snow; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Snow => ByColor(PlayerColor.Snow);

        /// <summary>The player in the game coloured emerald, the lobby's emerald; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Emerald => ByColor(PlayerColor.Emerald);

        /// <summary>The player in the game coloured peanut, the lobby's peanut; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Peanut => ByColor(PlayerColor.Peanut);

        /// <summary>The neutral hostile player, which owns creeps.</summary>
        [LocalSafe]
        public static Player NeutralAggressive => Get(Runtime.World.NeutralAggressiveSlot());

        /// <summary>The neutral victim player.</summary>
        [LocalSafe]
        public static Player NeutralVictim => Get(Runtime.World.NeutralVictimSlot());

        /// <summary>The neutral extra player.</summary>
        [LocalSafe]
        public static Player NeutralExtra => Get(Runtime.World.NeutralExtraSlot());

        /// <summary>The neutral passive player, which owns critters and shops.</summary>
        [LocalSafe]
        public static Player NeutralPassive => Get(Runtime.World.NeutralPassiveSlot());
    }
}
