using System.Collections.Generic;

namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Makes a multiboard, not displayed.</summary>
        multiboard MakeBoard();

        /// <summary>Sets a multiboard's rows and columns.</summary>
        void SizeBoard(multiboard board, int rows, int columns);

        /// <summary>Sets a multiboard's title.</summary>
        void TitleBoard(multiboard board, string title);

        /// <summary>Writes a cell: its text, its icon (none when empty, with no eye icon), its text's colour and its width.</summary>
        void WriteCell(multiboard board, int row, int column, string text, string icon, Color color, float width);

        /// <summary>On this machine: displays a multiboard or hides it.</summary>
        void DisplayBoard(multiboard board, bool shown);

        /// <summary>Destroys a multiboard.</summary>
        void EndBoard(multiboard board);

        /// <summary>On this machine: whether the game's tooltip for a button shows.</summary>
        bool TooltipShown();

        /// <summary>Makes a leaderboard, not displayed.</summary>
        leaderboard MakeLeaderboard();

        /// <summary>Sets a leaderboard's title and rows, row n keyed to slot n (a slot never has two), sorted by value, highest first, and sized to them.</summary>
        void WriteLeaderboard(leaderboard board, string title, List<string> labels, List<int> values);

        /// <summary>Makes a leaderboard a player's: PlayerSetLeaderboard, on every machine.</summary>
        void GiveLeaderboard(player player, leaderboard board);

        /// <summary>On this machine: displays a leaderboard or hides it.</summary>
        void DisplayLeaderboard(leaderboard board, bool shown);

        /// <summary>Destroys a leaderboard.</summary>
        void EndLeaderboard(leaderboard board);

        /// <summary>Makes a dialog with its message.</summary>
        dialog MakeDialog(string message);

        /// <summary>Adds a button, whose click runs clicked with the clicking player, a synced event.</summary>
        void AddDialogButton(dialog dialog, string text, int hotkey, System.Action<player> clicked);

        /// <summary>Shows a dialog to a player or hides it from them: DialogDisplay, on every machine.</summary>
        void DisplayDialog(player player, dialog dialog, bool shown);

        /// <summary>Destroys a dialog and its buttons' triggers.</summary>
        void EndDialog(dialog dialog);

        /// <summary>Makes a timer window on a native timer of its own, not started and not displayed: CreateTimer and CreateTimerDialog.</summary>
        timerdialog MakeTimerWindow();

        /// <summary>Starts the window's timer, once, at the seconds: TimerStart, with no callback, which the window counts down from.</summary>
        void CountTimerWindow(timerdialog window, float seconds);

        /// <summary>The seconds the window's timer has left: TimerGetRemaining.</summary>
        float TimerWindowLeft(timerdialog window);

        /// <summary>Sets a timer window's title.</summary>
        void TitleTimerWindow(timerdialog window, string title);

        /// <summary>Sets the colour of a timer window's title, or of its time.</summary>
        void ColorTimerWindow(timerdialog window, bool title, Color color);

        /// <summary>On this machine: displays a timer window or hides it.</summary>
        void DisplayTimerWindow(timerdialog window, bool shown);

        /// <summary>Destroys a timer window and its native timer.</summary>
        void EndTimerWindow(timerdialog window);
    }
}
