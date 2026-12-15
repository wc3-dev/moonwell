namespace Moonwell
{
    /// <summary>
    /// A player's mouse moves listened for, held in a scope: while one is on, that player's move events arrive, so the mouse's
    /// <c>X</c>, <c>Y</c> and <c>Position</c> follow the cursor and <c>OnMouseMoved</c> runs; when the last one of the player's
    /// ends, by End or its scope, the moves are no longer listened for. Made by <see cref="Mouse.TrackMoves"/>.
    /// </summary>
    public sealed class MouseTracking : Scope
    {
        private bool counted;

        private MouseTracking(Mouse mouse)
        {
            Mouse = mouse;
        }

        /// <summary>The mouse whose moves are listened for.</summary>
        [LocalSafe]
        public Mouse Mouse { get; }

        /// <summary>Starts it for a mouse and holds it in the scope; in a scope that has ended, it ends at once and listens for nothing.</summary>
        internal static MouseTracking Begin(Mouse mouse, Scope scope)
        {
            var made = new MouseTracking(mouse);
            scope.Adopt(made);
            if (made.HasEnded)
            {
                return made;
            }

            made.counted = mouse.StartTracking();
            return made;
        }

        /// <summary>Takes this one off the player's count of trackers.</summary>
        internal override void Finish()
        {
            if (counted)
            {
                counted = false;
                Mouse.StopTracking();
            }
        }
    }
}
