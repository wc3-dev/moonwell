using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// The buttons of the game's menu (F10) on one player's screen, from player.GameUi().Menu, each one's own MenuButton:
    /// player.GameUi().Menu.SaveGame.Enabled = false greys Save Game for that player only.
    /// </summary>
    public sealed class GameMenu
    {
        internal GameMenu(IReadOnlyList<MenuButton> buttons, MenuText confirmTitle, MenuText confirmMessage)
        {
            Pause = buttons[0];
            SaveGame = buttons[1];
            LoadGame = buttons[2];
            Options = buttons[3];
            Help = buttons[4];
            Tips = buttons[5];
            EndGame = buttons[6];
            Return = buttons[7];
            Restart = buttons[8];
            Quit = buttons[9];
            Exit = buttons[10];
            Previous = buttons[11];
            ConfirmQuit = buttons[12];
            ConfirmCancel = buttons[13];
            ConfirmTitle = confirmTitle;
            ConfirmMessage = confirmMessage;
        }

        /// <summary>The End Game panel's Restart button; the panel opens when End Game is clicked.</summary>
        [LocalSafe]
        public MenuButton Restart { get; }

        /// <summary>The End Game panel's Quit button.</summary>
        [LocalSafe]
        public MenuButton Quit { get; }

        /// <summary>The End Game panel's Exit button.</summary>
        [LocalSafe]
        public MenuButton Exit { get; }

        /// <summary>The End Game panel's Previous button, back to the menu.</summary>
        [LocalSafe]
        public MenuButton Previous { get; }

        /// <summary>The quit confirmation's button that quits, which the End Game panel's Quit and Exit open.</summary>
        [LocalSafe]
        public MenuButton ConfirmQuit { get; }

        /// <summary>The quit confirmation's Cancel button.</summary>
        [LocalSafe]
        public MenuButton ConfirmCancel { get; }

        /// <summary>The quit confirmation's title text.</summary>
        [LocalSafe]
        public MenuText ConfirmTitle { get; }

        /// <summary>The quit confirmation's message text.</summary>
        [LocalSafe]
        public MenuText ConfirmMessage { get; }

        /// <summary>Pause Game.</summary>
        [LocalSafe]
        public MenuButton Pause { get; }

        /// <summary>Save Game.</summary>
        [LocalSafe]
        public MenuButton SaveGame { get; }

        /// <summary>Load Game.</summary>
        [LocalSafe]
        public MenuButton LoadGame { get; }

        /// <summary>Options.</summary>
        [LocalSafe]
        public MenuButton Options { get; }

        /// <summary>Help.</summary>
        [LocalSafe]
        public MenuButton Help { get; }

        /// <summary>Tips.</summary>
        [LocalSafe]
        public MenuButton Tips { get; }

        /// <summary>End Game.</summary>
        [LocalSafe]
        public MenuButton EndGame { get; }

        /// <summary>Return to Game, which also holds Esc: disabled, neither R nor Esc closes the menu (seen 12-04, see MenuButton.Enabled); MW0068 warns of it.</summary>
        [LocalSafe]
        public MenuButton Return { get; }
    }
}
