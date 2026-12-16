using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// The victory and defeat of a melee game (since 0.63.0), by the game's own rules: a team with no building left loses, and
    /// when the players still in the game have no enemy left in it, they win. A player with buildings and no hall is crippled: it
    /// is warned, a timer window counts 120 seconds, and then it is shown to its enemies (a glimpse of its buildings at that moment, as the game's own does) until it has a hall again. Add it with
    /// <c>Components.Add(new MeleeStart(), new MeleeVictory())</c>. Results are read in <c>HasWon</c> and <c>HasLost</c>. What
    /// stands and what is a hall is asked of <see cref="IsStanding"/> and <see cref="HasHall"/>, so a map with its own rule
    /// overrides those two. A check runs when a building dies, is cancelled, starts, changes hands or changes type, when
    /// an alliance changes, when a player leaves and once two seconds into the game, never on a timer of its own.
    /// </summary>
    public class MeleeVictory : GameComponent
    {
        /// <summary>The seconds a player may be crippled before it is shown to its enemies, as the game's melee does.</summary>
        private const float CrippleSeconds = 120.0f;

        /// <summary>How long the cripple lines stay on screen, in seconds.</summary>
        private const float LineSeconds = 20.0f;

        private bool[] Done { get; } = new bool[Player.MaxSlots];

        private bool[] Crippled { get; } = new bool[Player.MaxSlots];

        private bool[] Exposed { get; } = new bool[Player.MaxSlots];

        private Timer?[] Timers { get; } = new Timer?[Player.MaxSlots];

        private TimerWindow?[] Windows { get; } = new TimerWindow?[Player.MaxSlots];

        private bool Over { get; set; }

        // Set once OnGameStart has read who plays: until then every reaction does nothing, and the check two seconds in
        // reads what it missed.
        private bool Ready { get; set; }

        // Players who left before that, whose units are handed over when it is ready.
        private bool[] Gone { get; } = new bool[Player.MaxSlots];

        // Set while a check hands units over, whose change of owner would ask for a check inside the check.
        private bool Checking { get; set; }

        // Set in a development build when one player alone is in the game: no check is made.
        private bool Held { get; set; }

        /// <summary>
        /// Whether a player still has what keeps its team in the game: a building, one still being built or upgraded too.
        /// Overridden by a map whose rule is another, such as one with a monument that must stand. The default asks the game
        /// for a structure of the player that is alive.
        /// </summary>
        /// <param name="player">A player of the game, in it or gone.</param>
        /// <returns>True while the player holds the team up.</returns>
        protected virtual bool IsStanding(Player player)
        {
            return Holds(player, false);
        }

        /// <summary>
        /// Whether a player has a hall, as a crippled player must get one. The default asks the unit type's classification, not
        /// its class, so a Keep that was a Town Hall is a hall (<see cref="Unit.IsTownHall"/> reads the same). A map whose
        /// halls are not classified so overrides it.
        /// </summary>
        /// <param name="player">A player of the game.</param>
        /// <returns>True while the player has a hall, one still being built or upgraded too.</returns>
        protected virtual bool HasHall(Player player)
        {
            return Holds(player, true);
        }

        // Whether the player has a live structure, a town hall when asked, read from the game's own list of its units.
        private static bool Holds(Player player, bool hall)
        {
            var units = Runtime.World.UnitsOf(player.Handle);
            for (var i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (Runtime.World.IsAlive(unit) && Runtime.World.IsStructure(unit) && (!hall || Runtime.World.IsKind(unit, UnitKind.TownHall)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Marks the slots that do not play as out of the game, and has the first check made two seconds in, as the game's own does.</summary>
        public override void OnGameStart()
        {
            for (var slot = 0; slot < Player.PlayableSlots; slot++)
            {
                var seat = Player.Get(slot);
                Done[slot] = Gone[slot] || seat.SlotState != SlotState.Playing || seat.IsObserver;
            }

            Ready = true;
#if DEBUG
            // A game of one player has nobody to win against, and the game's own start ends it at once with a victory; a development
            // build, which is how a map is started alone, leaves it be, and says so.
            if (MeleeStart.Seated().Count <= 1)
            {
                Held = true;
                Runtime.World.Log("Moonwell.Melee: only one player is in the game, so the victory check is held off; a release build would give it the victory at once, as the game does.");
            }
#endif
            if (!Held)
            {
                for (var slot = 0; slot < Player.PlayableSlots; slot++)
                {
                    if (Gone[slot])
                    {
                        Release(Player.Get(slot));
                    }
                }
            }

            Game.Instance.After(2.0f, CheckAll);
        }

        /// <summary>Checks the owner when a building of it died.</summary>
        public override void OnUnitDied(Unit dyingUnit, Unit? killerUnit)
        {
            if (dyingUnit.IsStructure)
            {
                CheckLost();
            }
        }

        /// <summary>Checks when a building under construction is cancelled.</summary>
        public override void OnConstructionCancelled(Unit building)
        {
            CheckLost();
        }

        /// <summary>Lets a crippled player out of it when it starts a building.</summary>
        public override void OnConstructionStarted(Unit building)
        {
            CheckCrippled();
        }

        /// <summary>Checks both players when a building changes hands.</summary>
        public override void OnUnitOwnerChanged(Unit unit, Player previous)
        {
            if (unit.IsStructure)
            {
                CheckLost();
            }
        }

        /// <summary>Checks the owner when a building changes type, which may have been its hall.</summary>
        public override void OnUnitTypeChanged(Unit unit, int previousTypeId)
        {
            if (unit.IsStructure)
            {
                CheckCrippled();
            }
        }

        /// <summary>Checks when an alliance changes, as the game's own does.</summary>
        public override void OnAllianceChanged(Player givingPlayer, Player receivingPlayer, Alliance before)
        {
            CheckAll();
        }

        /// <summary>
        /// A player left: its units go to its team's other players to control, or to the neutral victim when none is left, as the
        /// game's melee does, and the game is checked.
        /// </summary>
        public override void OnLeave(Player leavingPlayer)
        {
            if (Over || Held || leavingPlayer.IsObserver)
            {
                return;
            }

            if (!Ready)
            {
                Gone[leavingPlayer.Slot] = true;
                return;
            }

            // Out before its units are handed over: the hand-over asks for checks, which must not make it lose.
            var done = Done[leavingPlayer.Slot];
            Done[leavingPlayer.Slot] = true;
            if (!done)
            {
                Release(leavingPlayer);
            }

            CheckAll();
        }

        private void CheckAll()
        {
            CheckLost();
        }

        // The game's check of losers and victors, then of the crippled.
        private void CheckLost()
        {
            if (!Ready || Held)
            {
                return;
            }

            if (!Over && !Checking)
            {
                Checking = true;
                var standing = new bool[Player.PlayableSlots];
                for (var slot = 0; slot < Player.PlayableSlots; slot++)
                {
                    standing[slot] = IsStanding(Player.Get(slot));
                }

                var lost = new List<Player>();
                for (var slot = 0; slot < Player.PlayableSlots; slot++)
                {
                    var player = Player.Get(slot);
                    if (Out(player))
                    {
                        continue;
                    }

                    var team = false;
                    for (var other = 0; other < Player.PlayableSlots && !team; other++)
                    {
                        team = standing[other] && (other == slot || MeleeStart.Allied(player, Player.Get(other)));
                    }

                    if (!team)
                    {
                        Done[slot] = true;
                        lost.Add(player);
                    }
                }

                var winners = Winners();
                for (var i = 0; i < lost.Count; i++)
                {
                    Release(lost[i]);
                    lost[i].Lose();
                }

                if (winners.Count > 0)
                {
                    Over = true;
                    for (var i = 0; i < winners.Count; i++)
                    {
                        Done[winners[i].Slot] = true;
                        winners[i].Win();
                    }
                }

                Checking = false;
            }

            CheckCrippled();
        }

        // Whether the player has a result already or is not in the game, as it was at the start or since.
        private bool Out(Player player)
        {
            return Done[player.Slot] || player.HasWon || player.HasLost || player.HasDrawn || player.SlotState != SlotState.Playing;
        }

        // The players still in the game when none of them has an enemy in it; none when one has.
        private List<Player> Winners()
        {
            var remaining = new List<Player>();
            for (var slot = 0; slot < Player.PlayableSlots; slot++)
            {
                if (!Out(Player.Get(slot)))
                {
                    remaining.Add(Player.Get(slot));
                }
            }

            for (var i = 0; i < remaining.Count; i++)
            {
                for (var j = 0; j < remaining.Count; j++)
                {
                    if (i != j && IsOpponent(remaining[i], remaining[j]))
                    {
                        return new List<Player>();
                    }
                }
            }

            return remaining;
        }

        // The game's rule: allied by both and with allied victory set by both, they are not opponents.
        private static bool IsOpponent(Player player, Player other)
        {
            if (MeleeStart.Allied(player, other) && Runtime.World.StateOf(player.Handle, Hosting.PlayerState.AlliedVictory) == 1
                && Runtime.World.StateOf(other.Handle, Hosting.PlayerState.AlliedVictory) == 1)
            {
                return false;
            }

            return true;
        }

        // A defeated player's units: to its team's other players to control, or to the neutral victim when none is left.
        private void Release(Player player)
        {
            var left = false;
            for (var slot = 0; slot < Player.PlayableSlots; slot++)
            {
                var other = Player.Get(slot);
                if (other != player && MeleeStart.Allied(player, other) && !Out(other))
                {
                    left = true;
                }
            }

            if (left)
            {
                for (var slot = 0; slot < Player.PlayableSlots; slot++)
                {
                    var other = Player.Get(slot);
                    if (other != player && MeleeStart.Allied(player, other))
                    {
                        player.SetAlliance(other, player.AllianceWith(other) | Alliance.SharedVision | Alliance.SharedControl | Alliance.SharedAdvancedControl);
                        other.SetAlliance(player, other.AllianceWith(player) | Alliance.SharedControl);
                    }
                }

                return;
            }

            for (var slot = 0; slot < Player.PlayableSlots; slot++)
            {
                var other = Player.Get(slot);
                if (other == player || MeleeStart.Allied(player, other))
                {
                    var units = other.Units;
                    for (var i = 0; i < units.Count; i++)
                    {
                        units[i].Owner = Player.NeutralVictim;
                    }
                }
            }
        }

        // The game's check of crippled players: a player with buildings and no hall.
        private void CheckCrippled()
        {
            if (!Ready || Held)
            {
                return;
            }

            for (var slot = 0; slot < Player.PlayableSlots; slot++)
            {
                var player = Player.Get(slot);
                var now = !Out(player) && IsStanding(player) && !HasHall(player);
                if (now && !Crippled[slot])
                {
                    Cripple(player);
                }
                else if (!now && Crippled[slot])
                {
                    Recover(player);
                }
            }
        }

        private void Cripple(Player player)
        {
            var slot = player.Slot;
            Crippled[slot] = true;
            var timer = Game.Instance.After(CrippleSeconds, () => Reveal(player));
            Timers[slot] = timer;
            Windows[slot] = TimerWindow.Show(Line(player, "TIMER", "Build a town hall"), timer, Game.Instance, player);
            player.Print(Line(player, "WARNING", "Build a town hall within two minutes or be revealed to your enemies"), LineSeconds);
        }

        private void Recover(Player player)
        {
            var slot = player.Slot;
            Crippled[slot] = false;
            EndTimer(slot);
            var alive = false;
            for (var other = 0; other < Player.PlayableSlots; other++)
            {
                alive = alive || (!Out(Player.Get(other)) && (other == slot || MeleeStart.Allied(player, Player.Get(other))) && IsStanding(Player.Get(other)));
            }

            if (alive)
            {
                player.Print(Runtime.World.LocalizedText(Exposed[slot] ? "CRIPPLE_UNREVEALED" : "CRIPPLE_UNCRIPPLED"), LineSeconds);
            }

            Expose(player, false);
        }

        private void Reveal(Player player)
        {
            var slot = player.Slot;
            if (!Crippled[slot])
            {
                return;
            }

            Windows[slot]?.End();
            Windows[slot] = null;
            Game.Print(Runtime.World.LocalizedText("CRIPPLE_REVEALING_PREFIX") + player.Name + Runtime.World.LocalizedText("CRIPPLE_REVEALING_POSTFIX"), LineSeconds);
            Expose(player, true);
        }

        private void EndTimer(int slot)
        {
            Timers[slot]?.End();
            Timers[slot] = null;
            Windows[slot]?.End();
            Windows[slot] = null;
        }

        // Shows the player to every player in the game who is not on its team, or stops: the game clears first, and so does this.
        private void Expose(Player player, bool on)
        {
            Exposed[player.Slot] = on;
            Runtime.World.ExposePlayer(player.Handle, new List<player>(), false);
            var to = new List<player>();
            for (var slot = 0; slot < Player.PlayableSlots; slot++)
            {
                var other = Player.Get(slot);
                if (other != player && other.SlotState == SlotState.Playing && !other.IsObserver && !MeleeStart.Allied(player, other))
                {
                    to.Add(other.Handle);
                }
            }

            Runtime.World.ExposePlayer(player.Handle, to, on);
        }

        // The race's own line, or the game's for a stock race, or the plain one.
        private string Line(Player player, string kind, string plain)
        {
            var start = Game.Instance.Get<MeleeStart>();
            var race = start != null ? start.StartRaceOf(player) : MeleeRace.Of(player.Race);
            if (race == null)
            {
                return plain;
            }

            var own = kind == "WARNING" ? race.CrippledWarning : race.CrippledTitle;
            if (own != null)
            {
                return own;
            }

            return race.TextKey != null ? Runtime.World.LocalizedText("CRIPPLE_" + kind + "_" + race.TextKey) : plain;
        }
    }
}
