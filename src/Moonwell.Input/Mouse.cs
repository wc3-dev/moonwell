namespace Moonwell
{
    /// <summary>
    /// A player's mouse: the last place in the world its synced events gave, and the buttons they say are down. Get one
    /// with <c>player.Mouse()</c>. The position and the buttons are the same on every machine, so a map reads them
    /// anywhere; the cursor's place on the screen, the unit under it and a button held now are this machine's, and are
    /// read inside <c>Local.For</c>. Those are this machine's cursor whichever player's mouse they are read from: inside
    /// <c>Local.For(Player.One, ...)</c>, <c>Player.Two.Mouse().ScreenX</c> reads Player One's cursor.
    /// </summary>
    public sealed class Mouse
    {
        /// <summary>The buttons the events said are down, indexed by MouseButton (1 to 3).</summary>
        private readonly bool[] down = new bool[4];

        /// <summary>Makes the mouse of a slot.</summary>
        internal Mouse(int slot)
        {
            Slot = slot;
        }

        /// <summary>The slot of the mouse's player.</summary>
        internal int Slot { get; }

        /// <summary>The player of this mouse.</summary>
        [LocalSafe]
        public Player Player => Player.Get(Slot);

        /// <summary>
        /// The x in the world the last mouse event gave, or 0 before one did. Events that read exactly (0, 0), or exactly
        /// the world's top-right corner less 32 on both (what the game gave at times past the map's edge), are not a place
        /// and keep the last position, so the map's exact centre and that corner cannot be read. It does not follow the
        /// camera: the world moves under a still cursor and no event comes. A press over the interface (command card,
        /// minimap, portrait) gives the ground under it. Online, events arrive after the network delay.
        /// </summary>
        [LocalSafe]
        public float X { get; private set; }

        /// <summary>The y in the world the last mouse event gave; see <see cref="X"/> for what it keeps and what it does not follow.</summary>
        [LocalSafe]
        public float Y { get; private set; }

        /// <summary>
        /// The last place in the world a mouse event gave, as a new Vector2 each time it is read (read X and Y in code
        /// that runs often). Zero before the first event over the world. It keeps its last position on a reading of
        /// (0, 0) or of the world's top-right corner less 32, and does not follow a camera move. A press over the
        /// interface (command card, minimap, portrait) gives the ground under it. Online, events arrive after the
        /// network delay.
        /// </summary>
        [LocalSafe]
        public Vector2 Position => new Vector2(X, Y);

        /// <summary>Whether an event has given a position: false until the first event over the world.</summary>
        [LocalSafe]
        public bool HasPosition { get; private set; }

        /// <summary>Whether the events say a button is down: kept from the press and release events, so online it is the network delay behind the physical button. For a hold, not a click: a press and its release can arrive in one instant (seen 10-25), so a check on a timer may never see a quick click down; <c>OnMousePressed</c> hears every click. False for a number that is not one of the three buttons.</summary>
        [LocalSafe]
        public bool IsDown(MouseButton button)
        {
            var number = (int)button;
            if (number < 1 || number > 3)
            {
                return false;
            }

            return down[number];
        }

        /// <summary>The cursor's x on this machine's screen, in pixels, whichever player's mouse it is read from. This machine's alone, so it is read inside Local.For.</summary>
        public int ScreenX
        {
            [MachineLocal]
            get { return InputSystem.World.MouseScreenX(); }
        }

        /// <summary>The cursor's y on this machine's screen, in pixels, whichever player's mouse it is read from. This machine's alone, so it is read inside Local.For.</summary>
        public int ScreenY
        {
            [MachineLocal]
            get { return InputSystem.World.MouseScreenY(); }
        }

        /// <summary>The unit under the cursor on this machine now, whichever player's mouse it is read from; null when no unit is under the cursor, or when Moonwell has not taken that unit in (reading it takes nothing in, as that would change the game on this machine only). This machine's alone, so it is read inside Local.For.</summary>
        public Unit? FocusUnit
        {
            [MachineLocal]
            get
            {
                var handle = InputSystem.World.MouseFocusUnit();
                return handle == null ? null : KnownUnits.Find(handle);
            }
        }

        /// <summary>Whether a button is held on this machine now, whichever player's mouse it is read from, with no network delay (IsDown has it). This machine's alone, so it is read inside Local.For.</summary>
        [MachineLocal]
        public bool IsHeldNow(MouseButton button)
        {
            return InputSystem.World.IsMouseButtonPressed((int)button);
        }

        /// <summary>Puts the player's cursor at a place on the screen, in pixels. It moves only that player's cursor, so it is safe anywhere.</summary>
        [LocalSafe]
        public void SetScreenPosition(int x, int y)
        {
            InputSystem.World.SetMouseScreen(Player.Handle, x, y);
        }

        /// <summary>Shows or hides the player's cursor. It changes only what that player sees, so it is safe anywhere.</summary>
        [LocalSafe]
        public void ShowCursor(bool show)
        {
            InputSystem.World.ShowCursor(Player.Handle, show);
        }

        /// <summary>
        /// Listens for this player's mouse moves until the scope ends (or the returned object's End), so that <c>X</c>, <c>Y</c>
        /// and <c>Position</c> follow the cursor and <c>OnMouseMoved</c> runs for as long as it does, for a player who is aiming
        /// or dragging. The moves are synced events, 120 to 240 a second while the mouse moves, so a map that calls this has the
        /// build leave them off the rest of the time, whatever else its code reads of the mouse; a press still gives its own
        /// place. Several trackers of one player's mouse share the listening, which ends with the last. It starts the game's
        /// events and ends them while the game runs, so it is not for <c>Local.For</c>. Refused and reported, with nothing
        /// listened for, for a player who is not a person playing now, or when the mouse is not installed.
        /// </summary>
        public MouseTracking TrackMoves(Scope scope)
        {
            return MouseTracking.Begin(this, scope);
        }

        /// <summary>The trackers of this mouse; the move events are listened for while it is above 0, unless the package listens for them all through.</summary>
        private int trackers;

        /// <summary>Counts a tracker on, starting the player's move events with the first; false, with the refusal reported, when the player cannot have them.</summary>
        internal bool StartTracking()
        {
            if (!InputSystem.MouseOn || Player.SlotState != SlotState.Playing || Player.Controller != Controller.User)
            {
                Errors.Refuse("Mouse.TrackMoves", "the player is not a person playing now, or the mouse is not installed");
                return false;
            }

            trackers++;
            if (trackers == 1 && InputSystem.TracksOnDemand)
            {
                InputSystem.ListenMoves(Player.Handle);
            }

            return true;
        }

        /// <summary>Counts a tracker off, stopping the player's move events with the last.</summary>
        internal void StopTracking()
        {
            trackers--;
            if (trackers == 0 && InputSystem.TracksOnDemand)
            {
                InputSystem.World.StopMoves(Player.Handle);
            }
        }

        /// <summary>Takes the place an event gave, unless it is (0, 0) or the corner: those readings are not a place.</summary>
        internal void Take(float x, float y, float cornerX, float cornerY)
        {
            if (x == 0f && y == 0f)
            {
                return;
            }

            if (x == cornerX && y == cornerY)
            {
                return;
            }

            X = x;
            Y = y;
            HasPosition = true;
        }

        /// <summary>Whether the debug mode took the left press, so its release runs nothing either.</summary>
        internal bool Taken;

        /// <summary>Marks every button up, for a player who left.</summary>
        internal void LetGoAll()
        {
            for (var i = 0; i < down.Length; i++)
            {
                down[i] = false;
            }

            Taken = false;
        }

        /// <summary>Sets whether the events say a button is down.</summary>
        internal void SetDown(MouseButton button, bool isDown)
        {
            down[(int)button] = isDown;
        }
    }
}
