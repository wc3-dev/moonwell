namespace Moonwell
{
    /// <summary>A frame of the game's found by its name and create context (GameUi.Find), or as another's parent (GamePiece.Parent), looked up again when a saved game loads.</summary>
    public sealed class FoundPiece : GamePiece
    {
        private readonly string name;

        private readonly int context;

        /// <summary>The piece this is the parent of; null for one found by name.</summary>
        private readonly FoundPiece? child;

        /// <summary>This piece's own parent piece, once asked for.</summary>
        internal FoundPiece? parent;

        /// <summary>The frame's parent in the game, as a piece of its own; null when the game gives none. Not inside Local.For, as the first lookup of a frame's parent gives it a handle; the game crashed on the parent of some of its frames (seen 10-15), so ask only for a frame known to be safe.</summary>
        public FoundPiece? Parent => FramesSystem.GameUiOf(player).ParentOf(this);

        internal FoundPiece(Player player, string name, int context, framehandle frame)
            : base(player, new[] { frame })
        {
            this.name = name;
            this.context = context;
        }

        internal FoundPiece(Player player, FoundPiece child, framehandle frame)
            : base(player, new[] { frame })
        {
            name = "";
            context = 0;
            this.child = child;
        }

        /// <summary>Looks the game's frame up again after a load, on every machine, the children's parents after the children.</summary>
        internal void Look()
        {
            var world = FramesSystem.World;
            var again = child == null ? world.GameFrame(name, context) : world.ParentOf(child.frames[0]);
            if (again != null)
            {
                frames[0] = again;
            }
        }
    }
}
