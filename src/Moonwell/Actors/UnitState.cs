using Moonwell.Hosting;

namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>
        /// Whether the building is being built, from the game's construction events: true from the construction's start
        /// (CONSTRUCT_START) until it finishes or is cancelled, false for any other unit and once the unit is gone. The game has
        /// no read for it, so Moonwell keeps it from the events: the build sees a read of this property in the map's code and
        /// starts listening for constructions when the map starts, so the map's first building reads true too. Not for
        /// Local.For code. Whether a direct read exists is not checked in the game. The game's enter event for a building a
        /// worker has just started comes before its construction start (seen 12-13 on 0.45.0, an isolated map), so inside
        /// <c>OnUnitCreated</c> and the building's <c>OnCreated</c> this reads false, and it reads true from
        /// <c>OnConstructionStarted</c> on (a read 0.5 s after the building came in read true); read it there, or a tick
        /// later. How long the game takes between the two events was not measured. A probe that settles it logs, for the same
        /// building, the game time and this read in <c>OnUnitCreated</c>, in <c>OnConstructionStarted</c> and every 0.1 s after,
        /// and whether any native the game answers for a building under construction already differs at the enter event.
        /// </summary>
        public bool IsUnderConstruction
        {
            get
            {
                Events.Listen(GameEvent.Construction);
                return !IsGone && underConstruction;
            }
        }

        /// <summary>Whether the unit is paused, as last read or set.</summary>
        internal bool lastPaused;

        /// <summary>Whether the unit is paused (PauseUnit), a flag and not a count. A paused unit takes no orders (they answer false) and stays where it is, but its stand animation goes on. Once the game has removed the unit, the last value read or set, and setting does nothing.</summary>
        [LocalSafe]
        public bool IsPaused
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.IsPaused, nameof(IsPaused));
                    return lastPaused;
                }

#if DEBUG
                // A halt's hold is the debug mode's, not the map's: the map reads the pause it set itself.
                if (DebugSession.HoldsPause(Handle, out var wanted))
                {
                    return wanted;
                }
#endif
                var now = Runtime.World.IsPausedUnit(Handle);
                if (!now && RemovedByGame())
                {
                    CheckKept(Kept.IsPaused, nameof(IsPaused));
                    return lastPaused;
                }

                if (Local.Depth == 0)
                {
                    lastPaused = now;
                    Keep(Kept.IsPaused);
                }

                return now;
            }

            set
            {
                if (InGame())
                {
                    lastPaused = value;
                    Keep(Kept.IsPaused);
                    if (UnitPool.Needs(this, UnitPool.PausedKey))
                    {
                        UnitPool.Was(this, UnitPool.PausedKey, 0.0f);
                    }

#if DEBUG
                    if (DebugSession.WantPause(Handle, value))
                    {
                        return;
                    }
#endif
                    Runtime.World.SetPaused(Handle, value);
                    if (!value)
                    {
                        Inbound.NoteUnpaused(Handle);
                    }
                }
            }
        }

        /// <summary>Whether the unit is hidden (IsUnitHidden); setting it is ShowUnit. A hidden unit is not drawn or selectable and blocks no unit, and the runtime's speech, pushes and interactions skip it; a region's enter and leave events do not fire for the hiding or the showing, and a unit in a transport stays aboard (seen 10-25, 11-09). False once the unit is gone, and setting does nothing. A pooled class's unit is shown again when it is taken from the pool.</summary>
        [LocalSafe]
        public bool IsHidden
        {
            get
            {
                return !IsGone && Runtime.World.IsHidden(Handle);
            }

            set
            {
                if (InGame())
                {
                    Runtime.World.SetUnitShown(Handle, !value);
                }
            }
        }

        /// <summary>Whether the unit is invulnerable (BlzIsUnitInvulnerable); setting it is SetUnitInvulnerable, which the game takes with no Avul on the unit (seen 11-08). An invulnerable unit takes no damage and no spell it is not meant to, but Kill and setting its Life still kill it. False once the unit is gone, and setting does nothing.</summary>
        [LocalSafe]
        public bool IsInvulnerable
        {
            get
            {
                return !IsGone && Runtime.World.IsInvulnerable(Handle);
            }

            set
            {
                if (InGame())
                {
                    if (UnitPool.Needs(this, UnitPool.InvulnerableKey))
                    {
                        UnitPool.Was(this, UnitPool.InvulnerableKey, Runtime.World.IsInvulnerable(Handle) ? 1.0f : 0.0f);
                    }

                    Runtime.World.SetInvulnerable(Handle, value);
                }
            }
        }
    }
}
