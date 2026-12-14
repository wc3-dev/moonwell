using Moonwell.Hosting;

namespace Moonwell
{
    public sealed partial class Player
    {
        /// <summary>
        /// The player's team. Setting it moves the player: it becomes an ally of the new team's players, as the team sets
        /// (shared vision, shared control), and an enemy of the old team's, both ways. A team no slot of the map names is
        /// refused (decision 198).
        /// </summary>
        [LocalSafe]
        public Team Team
        {
            get
            {
                return Moonwell.Team.Of(Runtime.World.TeamOf(Handle));
            }

            set
            {
                if (value.Number < 0)
                {
                    Errors.Refuse(Names.NameOf(this) + ".Team", value.Name + " is not one of the map's teams: no slot of the map names it");
                    return;
                }

                var old = Team;
                Runtime.World.MoveToTeam(Handle, value.Number);
                var playing = Playing;
                for (var i = 0; i < playing.Count; i++)
                {
                    var other = playing[i];
                    var team = other.Team;
                    if (team == value)
                    {
                        SetBothWays(other, value.Gives);
                    }
                    else if (team == old)
                    {
                        SetBothWays(other, Alliance.None);
                    }
                }
            }
        }

        /// <summary>What the player gives another player; the other's alliance with this one can differ.</summary>
        [LocalSafe]
        public Alliance AllianceWith(Player other)
        {
            return (Alliance)Runtime.World.AllianceOf(Handle, other.Handle);
        }

        /// <summary>Sets what the player gives another player, e.g. Alliance.Allied | Alliance.SharedVision; the other's alliance with this one stays.</summary>
        public void SetAlliance(Player other, Alliance alliance)
        {
            Inbound.HoldAlliances();
            try
            {
                Runtime.World.SetAllianceOf(Handle, other.Handle, (int)alliance);
            }
            finally
            {
                Inbound.ReleaseAlliances(this, other);
            }
        }

        /// <summary>Makes the two players allies, both ways, in place of what they gave each other, and lets each see what the other sees with sharedVision; does nothing for the player itself.</summary>
        public void MakeAllies(Player other, bool sharedVision = false)
        {
            SetBothWays(other, sharedVision ? Alliance.Allied | Alliance.SharedVision : Alliance.Allied);
        }

        /// <summary>Makes the two players enemies, both ways, with nothing left between them, shared vision and control included; does nothing for the player itself.</summary>
        public void MakeEnemies(Player other)
        {
            SetBothWays(other, Alliance.None);
        }

        /// <summary>Whether the other player sees what this player sees.</summary>
        [LocalSafe]
        public bool ShowsVisionTo(Player other)
        {
            return AllianceWith(other).HasFlag(Alliance.SharedVision);
        }

        /// <summary>Lets the other player see what this player sees; it goes one way and leaves the alliance as it is, and does nothing for the player itself.</summary>
        public void ShowVisionTo(Player other)
        {
            if (other != this)
            {
                SetAlliance(other, AllianceWith(other) | Alliance.SharedVision);
            }
        }

        /// <summary>Stops the other player seeing what this player sees; it goes one way and leaves the alliance as it is, and does nothing for the player itself.</summary>
        public void HideVisionFrom(Player other)
        {
            if (other != this)
            {
                SetAlliance(other, AllianceWith(other) & ~Alliance.SharedVision);
            }
        }

        /// <summary>Whether the other player controls what this player owns: both the shared control of its units and the advanced control of its buildings are given (<c>Alliance.SharedControl</c> and <c>Alliance.SharedAdvancedControl</c>).</summary>
        [LocalSafe]
        public bool SharesControlWith(Player other)
        {
            var given = AllianceWith(other);
            return given.HasFlag(Alliance.SharedControl) && given.HasFlag(Alliance.SharedAdvancedControl);
        }

        /// <summary>Lets the other player control this player's units and buildings: it gives shared control and advanced control, as World Editor's Shared Control and Shared Advanced Control do. It goes one way and leaves the alliance as it is, and does nothing for the player itself.</summary>
        public void ShareControlWith(Player other)
        {
            if (other != this)
            {
                SetAlliance(other, AllianceWith(other) | Alliance.SharedControl | Alliance.SharedAdvancedControl);
            }
        }

        /// <summary>Takes control of this player's units and buildings from the other player: it ends both kinds, one way, and leaves the alliance as it is. It does nothing for the player itself.</summary>
        public void StopSharingControlWith(Player other)
        {
            if (other != this)
            {
                SetAlliance(other, AllianceWith(other) & ~(Alliance.SharedControl | Alliance.SharedAdvancedControl));
            }
        }

        /// <summary>Whether the game counts the other player as this player's ally.</summary>
        [LocalSafe]
        public bool IsAlly(Player other)
        {
            return Runtime.World.IsAllyOf(Handle, other.Handle);
        }

        /// <summary>Whether the game counts the other player as this player's enemy.</summary>
        [LocalSafe]
        public bool IsEnemy(Player other)
        {
            return Runtime.World.IsEnemyOf(Handle, other.Handle);
        }

        // What the two players give each other, unless they are one player.
        private void SetBothWays(Player other, Alliance alliance)
        {
            if (other != this)
            {
                SetAlliance(other, alliance);
                other.SetAlliance(this, alliance);
            }
        }
    }
}
