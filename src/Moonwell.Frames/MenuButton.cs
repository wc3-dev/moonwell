namespace Moonwell
{
    /// <summary>
    /// One of the buttons of the game's menu (F10) on one player's screen, from player.GameUi().Menu: what the map sets
    /// changes only that player's menu, and lasts until set again, as a camera's does. Reads give what was set, the same
    /// on every machine; setting is not allowed inside Local.For. The game keeps what is set across the menu's closing
    /// and opening again, in single player (seen 12-04), so it is set at once and again only after a saved game loads.
    /// Visible hides or shows the button (a button hidden before the menu first opened, and one hidden while it was open,
    /// read hidden when it opened, seen 12-04; a hidden button leaves its gap, as the others keep their places, seen). A hidden or disabled button's
    /// hotkey does nothing (S for Save Game, R for Return, seen 12-04); the hotkey belongs to the button, not its label, so
    /// a relabelled button keeps its letter. A button the game lacks in a mode takes what is set and does nothing.
    /// </summary>
    public sealed class MenuButton : GamePiece
    {
        /// <summary>The frame that draws the button's label, its child; the game reads the same label from the button and from it, and a label set on either reads back on both (seen 12-04).</summary>
        private framehandle? label;

        private bool enabled = true;

        private string text = "";

        /// <summary>Whether the map has set Enabled or Text, so this machine does not touch the button until then.</summary>
        private bool touched;

        /// <summary>The game's own label of the button as this machine reads it, with its hotkey letter marked in colour (like "|CffffffffS|Rave Game"); it differs by the game's language. Null until the first label is set here, and after a load.</summary>
        [MachineLocal]
        private string? gameText;

        internal MenuButton(Player player, framehandle? button, framehandle? label)
            : base(player, new[] { button! })
        {
            this.label = label;
        }

        /// <summary>Whether the player can click the button; true unless set. Disabled, the game's button reads disabled and is kept so, and its hotkey does nothing, and it draws greyed with its letter still marked (seen 12-04). Return disabled takes Esc with it: in single player neither R nor Esc then closed the menu, and the game stayed paused (seen 12-04), so give the player a way back before disabling Return: a click event on another of the menu's buttons that enables Return again and clicks it closed the menu (seen 12-04; click events run while the menu pauses the game, key events do not). Setting Enabled on Return to anything but true is warning MW0068.</summary>
        [LocalSafe]
        public bool Enabled
        {
            get { return enabled; }
            set
            {
                enabled = value;
                touched = true;
                if (Here())
                {
                    Apply();
                }
            }
        }

        /// <summary>The button's label; empty, the game's own, unless set. Set empty again, the game's own label, as this machine read it before the first set, is put back. A label set reads back on the game's button as set, and draws in plain yellow with no letter marked (seen 12-04). The button keeps its hotkey whatever its label says (Return labelled "Back to it" still closed on R, seen 12-04).</summary>
        [LocalSafe]
        public string Text
        {
            get { return text; }
            set
            {
                text = value ?? "";
                touched = true;
                if (Here())
                {
                    Apply();
                }
            }
        }

        internal override void Rebind(GamePiece fresh)
        {
            base.Rebind(fresh);
            label = ((MenuButton)fresh).label;
            gameText = null;
        }

        internal override void Restore()
        {
            base.Restore();
            if (touched)
            {
                Apply();
            }
        }

        /// <summary>Shows or hides the button on this machine; nothing where the game has none.</summary>
        internal override void Show(bool shown)
        {
            if (frames[0] != null)
            {
                FramesSystem.World.ShowFrame(frames[0], shown);
            }
        }

        /// <summary>Sets the button's enabled state and label on this machine.</summary>
        private void Apply()
        {
            if (frames[0] == null)
            {
                return;
            }

            var world = FramesSystem.World;
            world.EnableFrame(frames[0], enabled);
            var target = label ?? frames[0];
            if (gameText == null && text.Length > 0)
            {
                gameText = world.FrameText(target);
            }

            if (text.Length > 0)
            {
                world.WriteFrameText(target, text);
            }
            else if (gameText != null)
            {
                world.WriteFrameText(target, gameText);
            }
        }
    }
}
