namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The game's player that owned the unit when it was last read; kept for when the game no longer gives it.</summary>
        internal player owner = null!;

        /// <summary>The player that owns the unit. Setting it takes effect at once and gives the unit the new player's colour (SetUnitOwner), and a dummy whose spell still acts for the unit goes with it. Once the game has removed the unit, the last owner read or set, and setting does nothing.</summary>
        [LocalSafe]
        public Player Owner
        {
            get
            {
                if (!IsGone)
                {
                    var now = Runtime.World.OwnerOf(Handle);
                    if (now != null)
                    {
                        if (Local.Depth != 0)
                        {
                            return Player.Of(now)!;
                        }

                        owner = now;
                    }
                }

                return Player.Of(owner)!;
            }

            set => SetOwner(value, true);
        }

        /// <summary>Gives the unit to <paramref name="newOwner"/>, optionally changing its player colour when <paramref name="changeColor"/> is true; a dummy whose spell still acts for the unit goes with it. Does nothing once the unit is gone.</summary>
        public void SetOwner(Player newOwner, bool changeColor = true)
        {
            if (InGame())
            {
                owner = newOwner.Handle;

                // The game stops a living unit it gives away, inside the call (game facts 11-08).
                Inbound.CodeOrders++;
                Runtime.World.SetOwner(Handle, newOwner.Handle, changeColor);
                Inbound.CodeOrders--;
                Dummies.OwnerChanged(this);
            }
        }

        /// <summary>The level last read.</summary>
        internal int lastLevel;

        /// <summary>The name last set.</summary>
        internal string lastName = "";

        /// <summary>The unit's level; a hero's hero level. Once the game has removed the unit, the last level read. The game has no setter. A unit with no handle, as one a declared class's constructor is making, reads 0; the level its type declares is on its Default.</summary>
        [LocalSafe]
        public int Level
        {
            get
            {
                if (Handle == null)
                {
                    return lastLevel;
                }

                if (IsGone)
                {
                    CheckKept(Kept.Level, nameof(Level));
                    return lastLevel;
                }

                var now = Runtime.World.LevelOf(Handle);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.Level, nameof(Level));
                    return lastLevel;
                }

                if (Local.Depth == 0)
                {
                    lastLevel = now;
                    Keep(Kept.Level);
                }

                return now;
            }
        }

        /// <summary>The unit's name (GetUnitName): a hero's is its type's name, not its proper name (seen 10-21). The game gives it in each player's language, so it is read only inside Local.For. Setting it (BlzSetUnitName) renames this unit only, the same on every machine. Once the game has removed the unit, the last name set (a read keeps nothing, as it differs by machine), and setting does nothing. A unit with no handle reads empty; the name its type declares is on its Default.</summary>
        public string Name
        {
            [MachineLocal]
            get
            {
                if (Handle == null)
                {
                    return lastName;
                }

                if (IsGone)
                {
                    CheckKept(Kept.Name, nameof(Name));
                    return lastName;
                }

                var now = Runtime.World.UnitNameOf(Handle);
                if (string.IsNullOrEmpty(now) && RemovedByGame())
                {
                    CheckKept(Kept.Name, nameof(Name));
                    return lastName;
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    return;
                }

                if (InGame())
                {
                    lastName = value;
                    Keep(Kept.Name);
                    UnitPool.Refuse(this, "Name");
                    Runtime.World.RenameUnit(Handle, value);
                }
            }
        }

        /// <summary>The last name the map set with Name (since 0.38.0), empty when it set none, kept in Moonwell's own state, so it is the same on every machine and may be read anywhere, in synced code and in Local.For. Name is the game's own, in each player's language, and reads only inside Local.For. A name set only by the game or by a native call is not seen here; a gone unit gives the last name set.</summary>
        [LocalSafe]
        public string GivenName
        {
            get
            {
                return lastName;
            }
        }

        /// <summary>The unit's icon: its type's (BlzGetAbilityIcon of TypeId), so a morph changes it, and once the game has removed the unit, the icon of the type it last had. A unit type's icon can differ by graphics mode (Art:sd, Art:hd and Art:de in the game's unitskin.txt) and each machine has its own, so it is read only inside Local.For. The game has no icon per unit, so there is no setter; the icon its type declares is on its Default.</summary>
        public string Icon
        {
            [MachineLocal]
            get
            {
                if (Handle == null)
                {
                    return string.Empty;
                }

                return Runtime.World.IconOf(TypeId);
            }
        }
    }
}
