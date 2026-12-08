namespace Moonwell
{
    /// <summary>
    /// A text of the game's menu on one player's screen, from player.GameUi().Menu: what the map sets changes only that
    /// player's menu, and lasts until set again, as a MenuButton's does. Reads give what was set, the same on every
    /// machine; setting is not allowed inside Local.For. A text the game lacks takes what is set and does nothing.
    /// </summary>
    public sealed class MenuText : GamePiece
    {
        private string text = "";

        /// <summary>The game's own text as this machine reads it; null until the first text is set here, and after a load.</summary>
        [MachineLocal]
        private string? gameText;

        internal MenuText(Player player, framehandle? frame)
            : base(player, new[] { frame! })
        {
        }

        /// <summary>The text; empty, the game's own, unless set. Set empty again, the game's own text, as this machine read it before the first set, is put back.</summary>
        [LocalSafe]
        public string Text
        {
            get { return text; }
            set
            {
                text = value ?? "";
                if (Here())
                {
                    Apply();
                }
            }
        }

        internal override void Rebind(GamePiece fresh)
        {
            base.Rebind(fresh);
            gameText = null;
        }

        internal override void Restore()
        {
            base.Restore();
            if (text.Length > 0)
            {
                Apply();
            }
        }

        /// <summary>Shows or hides the text on this machine; nothing where the game has none.</summary>
        internal override void Show(bool shown)
        {
            if (frames[0] != null)
            {
                FramesSystem.World.ShowFrame(frames[0], shown);
            }
        }

        private void Apply()
        {
            if (frames[0] == null)
            {
                return;
            }

            var world = FramesSystem.World;
            if (gameText == null && text.Length > 0)
            {
                gameText = world.FrameText(frames[0]);
            }

            if (text.Length > 0)
            {
                world.WriteFrameText(frames[0], text);
            }
            else if (gameText != null)
            {
                world.WriteFrameText(frames[0], gameText);
            }
        }
    }
}
