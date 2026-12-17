namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The x last read. Internal, as the interactions package reads a unit's place through the natives and keeps it here, as X does.</summary>
        internal float lastX = 0.0f;

        /// <summary>The y last read. Internal, as the interactions package reads a unit's place through the natives and keeps it here, as Y does.</summary>
        internal float lastY = 0.0f;

        /// <summary>The facing last read.</summary>
        internal float lastFacing = 0.0f;

        /// <summary>The value HasCollision last set; the game has none to read.</summary>
        internal bool hasCollision = true;

        /// <summary>The fly height last read or set.</summary>
        internal float lastFlyHeight = 0.0f;

        /// <summary>Whether the unit can show a fly height: it flies, or FlyHeight has done the Amrf trick on it.</summary>
        internal bool flyReady;

        /// <summary>The unit's move speed in the game now (GetUnitMoveSpeed), with the part Moonwell's Stats put on it. 0 once the unit is gone. Setting it (SetUnitMoveSpeed, held to the map's least and most speed) does nothing once the unit is gone. With no modifier on Stat.MoveSpeed it is the game's speed as given. With modifiers on it, the value is the new base and the modifiers stay on top: the game's speed and Get(Stat.MoveSpeed) read the value plus what they add, and GetBase reads the value. When Moonwell owns the stat (SetBase was called for it), setting this sets that base, as SetBase would, and Stats stays in charge. In a declared class's constructor it is not available: set Speed.</summary>
        public float MoveSpeed
        {
            get
            {
                if (Handle == null || IsGone)
                {
                    return 0.0f;
                }

                return Runtime.World.MoveSpeedOf(Handle);
            }

            set
            {
                if (!InGame())
                {
                    return;
                }

                if (stats != null)
                {
                    stats.GameBaseSet(Stat.MoveSpeed, value);
                }
                else
                {
                    if (UnitPool.Needs(this, UnitPool.MoveSpeedKey))
                    {
                        var first = Runtime.World.MoveSpeedOf(Handle);
                        if (UnitPool.SpeedPuttable(first) && UnitPool.Clean(this))
                        {
                            UnitPool.Was(this, UnitPool.MoveSpeedKey, first);
                        }
                        else
                        {
                            UnitPool.Refuse(this, "MoveSpeed (outside 150 to 400, or with a game buff or an item on the unit)");
                        }
                    }

                    Runtime.World.SetMoveSpeed(Handle, value);
                }
            }
        }

        /// <summary>The x of the unit; once the game has removed it, the last x read, which is where it died when Moonwell heard its death since (a death that runs a reaction).</summary>
        [LocalSafe]
        public float X
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.X, nameof(X));
                    return lastX;
                }

                var now = Runtime.World.UnitX(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.X, nameof(X));
                    return lastX;
                }

                if (Local.Depth == 0)
                {
                    lastX = now;
                    Keep(Kept.X);
                }

                return now;
            }
        }

        /// <summary>The y of the unit; once the game has removed it, the last y read, which is where it died when Moonwell heard its death since (a death that runs a reaction).</summary>
        [LocalSafe]
        public float Y
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.Y, nameof(Y));
                    return lastY;
                }

                var now = Runtime.World.UnitY(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.Y, nameof(Y));
                    return lastY;
                }

                if (Local.Depth == 0)
                {
                    lastY = now;
                    Keep(Kept.Y);
                }

                return now;
            }
        }

        /// <summary>Puts the unit at a place at once, through the game's pathing (SetUnitPosition; since 0.67.0, <c>MoveTo</c> before): the game finds a free spot, the unit does not walk there, and its order ends (it is not given another). To make a unit walk, give it an order: <c>OrderAt(Orders.Move, x, y)</c>. <c>PlaceAt</c> puts it at a place with no pathing and keeps its order. Does nothing once the unit is gone.</summary>
        public void Teleport(float x, float y)
        {
            if (InGame())
            {
                // A unit with an order gets a stop event inside the move (game facts 11-03).
                Inbound.CodeOrders++;
                Runtime.World.MoveUnit(Handle, x, y);
                Inbound.CodeOrders--;
            }
        }

        /// <summary>Puts the unit at a place with no pathing and no bounds (SetUnitX and SetUnitY): it may stand where it could not walk, or past the edge of the world, and its order goes on. Keep it inside the map yourself. Does nothing once the unit is gone.</summary>
        public void PlaceAt(float x, float y)
        {
            if (InGame())
            {
                Runtime.World.PlaceUnit(Handle, x, y);
            }
        }

        /// <summary>The unit's facing in degrees, within 0 to 360 (400 reads 40, -90 reads 270). Setting it makes the unit turn over time (SetUnitFacing), at the speed its type's OrientationInterpolation gives, so a read just after still gives the old facing; FaceNow turns at once. Once the game has removed the unit, the last facing read or set, and setting does nothing.</summary>
        [LocalSafe]
        public float Facing
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.Facing, nameof(Facing));
                    return lastFacing;
                }

                var now = Runtime.World.FacingOf(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.Facing, nameof(Facing));
                    return lastFacing;
                }

                if (Local.Depth == 0)
                {
                    lastFacing = now;
                    Keep(Kept.Facing);
                }

                return now;
            }

            set
            {
                if (InGame())
                {
                    lastFacing = value;
                    Keep(Kept.Facing);
                    Runtime.World.TurnUnit(Handle, value);
                }
            }
        }

        /// <summary>Turns the unit to a facing in degrees at once (BlzSetUnitFacingEx), so a read just after gives it. A unit that is walking turns back toward where it walks, and its order goes on. Does nothing once the unit is gone.</summary>
        public void FaceNow(float degrees)
        {
            if (InGame())
            {
                Runtime.World.FaceUnitNow(Handle, degrees);
            }
        }

        /// <summary>How high the unit flies above the ground, set at once (SetUnitFlyHeight with a rate of 0). A unit that does not fly only shows the height once Amrf has been added to it and removed (seen 10-21), so the first set on such a unit does that; reading gives the height set either way. Once the game has removed the unit, the last value read or set, and setting does nothing. In a declared class's constructor, the height every unit of the class flies at (umvh); on a default object, its type's.</summary>
        [LocalSafe]
        public float FlyHeight
        {
            get
            {
                if (Handle == null)
                {
                    return lastFlyHeight;
                }

                if (IsGone)
                {
                    CheckKept(Kept.FlyHeight, nameof(FlyHeight));
                    return lastFlyHeight;
                }

                var now = Runtime.World.FlyHeightOf(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.FlyHeight, nameof(FlyHeight));
                    return lastFlyHeight;
                }

                if (Local.Depth == 0)
                {
                    lastFlyHeight = now;
                    Keep(Kept.FlyHeight);
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    return;
                }

                SetFlyHeight(value, 0.0f);
            }
        }

        /// <summary>Sets how high the unit flies above the ground at <paramref name="rate"/> units a second (0 is at once); adds and removes Amrf on a ground unit the first time so the height shows. Does nothing once the unit is gone.</summary>
        public void SetFlyHeight(float height, float rate = 0.0f)
        {
            if (InGame())
            {
                lastFlyHeight = height;
                Keep(Kept.FlyHeight);
                if (UnitPool.Needs(this, UnitPool.FlyHeightKey))
                {
                    UnitPool.Was(this, UnitPool.FlyHeightKey, Runtime.World.FlyHeightOf(Handle));
                }

                if (!flyReady)
                {
                    flyReady = true;
                    // A unit that flies shows the height as it is; one that has Amrf must not lose it to the remove.
                    if (!Runtime.World.CanFly(Handle))
                    {
                        var crowForm = ObjectTypes.FourCC("Amrf");
                        if (Runtime.World.AbilityLevel(Handle, crowForm) <= 0)
                        {
                            Runtime.World.AddAbility(Handle, crowForm);
                            Runtime.World.RemoveAbility(Handle, crowForm);
                        }
                    }
                }

                Runtime.World.SetFlyHeight(Handle, height, rate);
            }
        }

        /// <summary>Resets the unit's fly height to its type's default (<c>GetUnitDefaultFlyHeight</c>) at <paramref name="rate"/> units a second (0 is at once), without toggling Amrf. Does nothing once the unit is gone.</summary>
        public void ResetFlyHeight(float rate = 0.0f)
        {
            if (InGame())
            {
                var height = Runtime.World.DefaultFlyHeightOf(Handle);
                lastFlyHeight = height;
                Keep(Kept.FlyHeight);
                Runtime.World.SetFlyHeight(Handle, height, rate);
            }
        }

        /// <summary>Whether the unit takes part in pathing, true unless set to false (SetUnitPathing). With false it walks through other units, and does not push or block them. The game has no read for it, so the value is the last one this unit's object set, true for a unit never set. A pooled class's unit has it on again when it is taken from the pool. Setting does nothing once the unit is gone, and the value then stays as set. Pathing off does not let a move order cross trees (seen 09-30).</summary>
        [LocalSafe]
        public bool HasCollision
        {
            get
            {
                return hasCollision;
            }

            set
            {
                if (InGame())
                {
                    hasCollision = value;
                    Runtime.World.SetPathing(Handle, value);
                }
            }
        }
    }
}
