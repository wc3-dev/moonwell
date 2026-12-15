using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    public sealed partial class Player
    {
        /// <summary>Whether the slot is in the game: empty, playing, or left.</summary>
        [LocalSafe]
        public SlotState SlotState => (SlotState)Runtime.World.SlotStateOf(Handle);

        /// <summary>Who controls the slot: a person, a computer, or another kind.</summary>
        [LocalSafe]
        public Controller Controller => (Controller)Runtime.World.ControllerOf(Handle);

        /// <summary>
        /// Sets who controls the slot (SetPlayerController): a person, a computer, rescuable, neutral, creep or none. Only the
        /// controller changes: the slot's state, its units, its alliances and its name stay, and nothing tells the map. What the
        /// game does with a slot that was a person's, or one that is empty, is not checked in the game; seating a computer
        /// player is done by the map's slots and the build, not here.
        /// </summary>
        public void SetController(Controller controller)
        {
            Runtime.World.SetControllerOf(Handle, (int)controller);
        }

        /// <summary>
        /// Sets only the number of the player's team (SetPlayerTeam), where <c>Team</c> also moves the player's alliances to
        /// match the new team's. The game's call changes the number and no alliance and fires no alliance event (seen 11-06), so
        /// the player's allies and enemies stay as they were, and <c>Team</c> reads another team afterwards (one the map's slots
        /// do not name reads as no team). Use it for a game whose alliances the map sets itself.
        /// </summary>
        public void SetTeamNumber(int team)
        {
            Runtime.World.MoveToTeam(Handle, team);
        }

        /// <summary>The players in the game, people and computers, in slot order: a new list each time it is read.</summary>
        [LocalSafe]
        public static List<Player> Playing => InGame(false);

        /// <summary>The players in the game that a person controls, in slot order: a new list each time it is read.</summary>
        [LocalSafe]
        public static List<Player> Users => InGame(true);

        /// <summary>The player's name.</summary>
        [LocalSafe]
        public string Name
        {
            get { return Runtime.World.NameOf(Handle); }
            set { Runtime.World.Rename(Handle, value); }
        }

        /// <summary>The player's name in the player's colour, for a line such as "Thrall has fallen".</summary>
        [LocalSafe]
        public string ColoredName => Name.Colored(Moonwell.Color.Of(Color));

        /// <summary>The player's colour; setting it also recolours the units the player has.</summary>
        [LocalSafe]
        public PlayerColor Color
        {
            get { return (PlayerColor)Runtime.World.ColorOf(Handle); }
            set { Runtime.World.Recolor(Handle, (int)value); }
        }

        /// <summary>Whether the player has won, by Win or Game.Over. Moonwell keeps it, as the game has no read of a player's result, so a victory the game gives by itself is not seen.</summary>
        [LocalSafe]
        public bool HasWon { get; private set; }

        /// <summary>Whether the player has lost, by Lose or Game.Over; kept by Moonwell, as HasWon is. A loser's SlotState turns Left, as a player's who quit does.</summary>
        [LocalSafe]
        public bool HasLost { get; private set; }

        /// <summary>Whether the player has drawn, by Draw or Game.Draw; kept by Moonwell, as HasWon is. A player who drew has left the game as neutral: its SlotState turns Left.</summary>
        [LocalSafe]
        public bool HasDrawn { get; private set; }

        /// <summary>Whether the player has won, lost or drawn, by Win, Lose, Draw or Game.Over.</summary>
        internal bool HasResult => HasWon || HasLost || HasDrawn;

        /// <summary>Whether the result boxes pause a game with one person, as the game's own do; Game.PauseOnResult sets it (false is true here), and Runtime.Reset clears it.</summary>
        internal static bool KeepRunning;

        /// <summary>
        /// Takes the player out of the game as a winner, as World Editor's Victory does. A person sees the victory box, which
        /// pauses a single-player game, and its Continue ends their game, with the score screen unless scores is false; without
        /// the dialog it ends at once. The others play on. A player who has won or lost already, or is not in the game, is
        /// refused (decision 197). A slot the map seats a computer in takes a result as a player does; an empty one is refused.
        /// Game.PauseOnResult false shows the "was victorious" line as in a game of several people, but the person's own box
        /// still stops a single-player game (seen 12-04), as any shown dialog does (seen 11-07). With dialog false there is no box, and
        /// the person's game ends at once; to keep it running, the map shows its own result and calls Win later.
        /// </summary>
        public void Win(bool dialog = true, bool scores = true)
        {
            if (TakesResult("Win", Outcome.Won))
            {
                Runtime.World.Win(Handle, dialog, scores, !KeepRunning);
            }
        }

        /// <summary>
        /// Takes the player out of the game as a loser, as World Editor's Defeat does: its slot turns Left, its units stay, and
        /// OnLeave does not run. A person sees the defeat box with the message, or the game's own words without one; in single
        /// player it pauses the game and offers Restart. The others play on. A player who has won or lost already, or is not in
        /// the game, is refused (decision 197). Game.PauseOnResult false is unseen for the person's own defeat box; it is a dialog,
        /// so it is expected to stop the game the same way, and Lose has no dialog argument to avoid it.
        /// </summary>
        public void Lose(string message = "")
        {
            if (TakesResult("Lose", Outcome.Lost))
            {
                Runtime.World.Lose(Handle, message, !KeepRunning);
            }
        }

        /// <summary>
        /// Takes the player out of the game as neither winner nor loser, as RemovePlayerPreserveUnitsBJ with a neutral result
        /// does: its slot turns Left and its units stay. The person sees a "Game over." box with OK, and the game runs on (seen 12-04). It is the call for a draw, and for one player's
        /// game ending with their units kept; OnLeave does not run. The same refusals as Win and Lose apply.
        /// </summary>
        public void Draw()
        {
            if (TakesResult("Draw", Outcome.Drawn))
            {
                Runtime.World.Draw(Handle);
            }
        }

        private enum Outcome
        {
            Won,
            Lost,
            Drawn,
        }

        /// <summary>The race the player plays.</summary>
        [LocalSafe]
        public Race Race => (Race)Runtime.World.RaceOf(Handle);

        /// <summary>Whether the player is an observer, who watches the game with no units of their own (IsPlayerObserver).</summary>
        [LocalSafe]
        public bool IsObserver => Runtime.World.IsObserverOf(Handle);

        /// <summary>How hard the game's AI plays a computer's slot (GetAIDifficulty); null for a slot a computer does not control.</summary>
        [LocalSafe]
        public AIDifficulty? Difficulty => Controller == Controller.Computer ? (AIDifficulty?)Runtime.World.DifficultyOf(Handle) : null;

        // Whether the player can take a result: in the game, and none taken yet; it is taken if so.
        private bool TakesResult(string action, Outcome outcome)
        {
            if (HasResult)
            {
                Errors.Refuse(Names.NameOf(this) + "." + action, "the player has won or lost already");
                return false;
            }

            // A slot nobody plays but the map seats a computer in is played by the map, and CustomVictoryBJ takes it as it takes any.
            var seated = SlotState == SlotState.Empty && Controller == Controller.Computer;
            if (SlotState != SlotState.Playing && !seated)
            {
                Errors.Refuse(Names.NameOf(this) + "." + action, "the player is not in the game");
                return false;
            }

            if (outcome == Outcome.Won)
            {
                HasWon = true;
            }
            else if (outcome == Outcome.Lost)
            {
                HasLost = true;
            }
            else
            {
                HasDrawn = true;
            }

            return true;
        }

        // The playing players of the slots a person or computer can have, people only when asked.
        private static List<Player> InGame(bool usersOnly)
        {
            var found = new List<Player>();
            for (var slot = 0; slot < PlayableSlots; slot++)
            {
                var player = Get(slot);
                if (player.SlotState == SlotState.Playing && (!usersOnly || player.Controller == Controller.User))
                {
                    found.Add(player);
                }
            }

            return found;
        }
    }
}
