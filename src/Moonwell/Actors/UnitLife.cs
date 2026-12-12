namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The life last read, kept for when the game no longer gives it.</summary>
        internal float lastLife = 0.0f;

        /// <summary>The most life last read.</summary>
        internal float lastMaxLife = 0.0f;

        /// <summary>The mana last read.</summary>
        internal float lastMana = 0.0f;

        /// <summary>The most mana last read.</summary>
        internal float lastMaxMana = 0.0f;

        /// <summary>Whether the map last set the unit to burst apart at its death; the game has no call to read it.</summary>
        internal bool exploded;

        /// <summary>The unit's life; a value above the most life is clamped to it, and setting it to 0.405 or less kills the unit (0.406 does not) (the death event runs inside the call, with life 0). Once the game has removed the unit, the last life read or set, and setting does nothing.</summary>
        [LocalSafe]
        public float Life
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.Life, nameof(Life));
                    return lastLife;
                }

                var now = Runtime.World.LifeOf(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.Life, nameof(Life));
                    return lastLife;
                }

                if (Local.Depth == 0)
                {
                    lastLife = now;
                    Keep(Kept.Life);
                }

                return now;
            }

            set
            {
                if (InGame())
                {
                    // The game clamps to the most life, so that is what a removed unit gives back.
                    var most = MaxLife;
                    lastLife = value <= 0.405f ? 0.0f : (value < most ? value : most);
                    Keep(Kept.Life);
                    Runtime.World.SetLife(Handle, value);
                }
            }
        }

        /// <summary>The most life the unit can have, a whole number (BlzSetUnitMaxHP; SetUnitState does not change it). The life stays unless the new most is below it, and then falls to it. Once the game has removed the unit, the last value read or set, and setting does nothing. In a declared class's constructor, the most life every unit of the class starts with (uhpm); on a default object, its type's.</summary>
        [LocalSafe]
        public float MaxLife
        {
            get
            {
                if (Handle == null)
                {
                    return DeclaredValue<int>("uhpm");
                }

                if (IsGone)
                {
                    CheckKept(Kept.MaxLife, nameof(MaxLife));
                    return lastMaxLife;
                }

                var now = Runtime.World.MaxLifeOf(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.MaxLife, nameof(MaxLife));
                    return lastMaxLife;
                }

                if (Local.Depth == 0)
                {
                    lastMaxLife = now;
                    Keep(Kept.MaxLife);
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    Declare("uhpm", (int)value);
                    return;
                }

                if (InGame())
                {
                    // The game keeps the whole number, and lowers the life to it.
                    lastMaxLife = (int)value;
                    Keep(Kept.MaxLife);
                    if (lastLife > lastMaxLife)
                    {
                        lastLife = lastMaxLife;
                    }

                    Runtime.World.SetMaxLife(Handle, value);
                }
            }
        }

        /// <summary>The unit's mana; a value above the most mana is clamped to it, and a unit without mana reads 0 and ignores a set. Once the game has removed the unit, the last mana read or set, and setting does nothing. In a declared class's constructor, the mana every unit of the class starts with (umpi); on a default object, its type's.</summary>
        [LocalSafe]
        public float Mana
        {
            get
            {
                if (Handle == null)
                {
                    return DeclaredValue<int>("umpi");
                }

                if (IsGone)
                {
                    CheckKept(Kept.Mana, nameof(Mana));
                    return lastMana;
                }

                var now = Runtime.World.ManaOf(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.Mana, nameof(Mana));
                    return lastMana;
                }

                if (Local.Depth == 0)
                {
                    lastMana = now;
                    Keep(Kept.Mana);
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    Declare("umpi", (int)value);
                    return;
                }

                if (InGame())
                {
                    // The game clamps to the most mana (0 for a unit without mana), so that is what a removed unit gives back.
                    var most = MaxMana;
                    lastMana = value < most ? value : most;
                    Keep(Kept.Mana);
                    if (lastMana < 0.0f)
                    {
                        lastMana = 0.0f;
                    }

                    Runtime.World.SetMana(Handle, value);
                }
            }
        }

        /// <summary>The most mana the unit can have, a whole number (BlzSetUnitMaxMana; SetUnitState does not change it). The mana stays unless the new most is below it, and then falls to it. Once the game has removed the unit, the last value read or set, and setting does nothing. In a declared class's constructor, the most mana every unit of the class starts with (umpm); on a default object, its type's.</summary>
        [LocalSafe]
        public float MaxMana
        {
            get
            {
                if (Handle == null)
                {
                    return DeclaredValue<int>("umpm");
                }

                if (IsGone)
                {
                    CheckKept(Kept.MaxMana, nameof(MaxMana));
                    return lastMaxMana;
                }

                var now = Runtime.World.MaxManaOf(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.MaxMana, nameof(MaxMana));
                    return lastMaxMana;
                }

                if (Local.Depth == 0)
                {
                    lastMaxMana = now;
                    Keep(Kept.MaxMana);
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    Declare("umpm", (int)value);
                    return;
                }

                if (InGame())
                {
                    // The game keeps the whole number, and lowers the mana to it.
                    lastMaxMana = (int)value;
                    Keep(Kept.MaxMana);
                    if (lastMana > lastMaxMana)
                    {
                        lastMana = lastMaxMana;
                    }

                    Runtime.World.SetMaxMana(Handle, value);
                }
            }
        }

        /// <summary>Whether the unit is alive; false once the game has removed the unit.</summary>
        [LocalSafe]
        public bool IsAlive => !IsGone && Runtime.World.IsAlive(Handle);

        /// <summary>Kills the unit through the game (KillUnit): the game delivers the death as for any other, with no killer, so OnDeath runs once, inside this call. Does nothing once the unit is gone.</summary>
        public void Kill()
        {
            if (InGame())
            {
                Runtime.World.SlayUnit(Handle);

                // The game leaves the life 0 (seen), so a unit that is killed and then removed reads 0, not the life it had;
                // read it, as a hero may have been revived inside the death event, unless OnDeath removed the unit.
                Keep(Kept.Life);
                lastLife = IsGone ? 0.0f : Life;
            }
        }

        /// <summary>Kills the unit as <c>Kill()</c> does, after setting <see cref="Explodes"/> to <paramref name="explode"/>, as Blizzard.j's ExplodeUnitBJ does (SetUnitExploded, then KillUnit): true has the unit burst apart as it dies, false has it fall as usual. Does nothing once the unit is gone.</summary>
        public void Kill(bool explode)
        {
            if (InGame())
            {
                Explodes = explode;
                Kill();
            }
        }

        /// <summary>Whether the unit bursts apart as it dies (SetUnitExploded): what the map last set, false until it sets one. The game has no call to read the flag, so this is the map's own record. The flag changes only the death of a unit that leaves a corpse: a unit that leaves none (a Water Elemental, a Flying Machine, a Wisp, a Goblin Sapper) goes when its death time ends, whatever the flag says (seen 12-05). Once the game has removed the unit, the last value set, and setting does nothing.</summary>
        [LocalSafe]
        public bool Explodes
        {
            get { return exploded; }
            set
            {
                if (InGame())
                {
                    exploded = value;
                    Runtime.World.SetExploded(Handle, value);
                }
            }
        }

        /// <summary>Gives the unit the game's timed life for so many seconds, with the bar over its head (UnitApplyTimedLife with the buff BTLF), as a summon has: when it runs out the unit dies with no killer, so OnDeath and the death reactions run, and it decays like any corpse. The unit reads IsSummoned from then on (seen 11-08). A second call does not restart the time: the unit dies at the earlier of the two ends (seen 12-04). Seconds of 0 or less, and a unit that is gone, do nothing. Summon with seconds does this for the unit it makes.</summary>
        public void Expire(float seconds)
        {
            Expire(seconds, ObjectTypes.FourCC("BTLF"));
        }

        /// <summary>Gives the unit the game's timed life for so many seconds under <paramref name="buffId"/> (UnitApplyTimedLife). Seconds of 0 or less, and a unit that is gone, do nothing.</summary>
        public void Expire(float seconds, int buffId)
        {
            if (seconds > 0.0f && InGame())
            {
                Runtime.World.ApplyTimedLife(Handle, seconds, buffId);
            }
        }
    }
}
