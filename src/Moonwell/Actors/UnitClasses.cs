using System.ComponentModel;

namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The type id last read from the game, kept for when the game no longer gives it.</summary>
        internal int lastTypeId;

        /// <summary>The type id the game read when the unit was taken in, which picked its class and is the type of its Default: TypeId follows a morph, this does not. 0 for an object with no handle.</summary>
        internal int firstTypeId;

        /// <summary>The type id the unit's per-type stat bases (Stat.SetBase and SetBases by type id) were last worked out for: the type it came in as, then the type it has after each morph Moonwell noticed (Retyped). 0 for an object with no handle.</summary>
        internal int typedFor;

        /// <summary>The type id the unit had when its building upgrade started; 0 while none runs, or when Moonwell did not see it start.</summary>
        internal int upgradedFrom;

        /// <summary>Takes a morph or an upgrade in: the unit's per-type stat bases are now the new type's row, put in the game and announced where they differ from the old type's. Run by the sweep, so within a quarter of a second of the game's change, and by a building's upgrade finish.</summary>
        internal void Retyped(int newTypeId)
        {
            var changing = Stat.TypeBaseChanges(this, newTypeId);
            if (changing.Count == 0)
            {
                typedFor = newTypeId;
                return;
            }

            Stats.Retype(this, newTypeId, changing);
        }

        /// <summary>Takes a type the game now reads in: the stats are made the new type's (Retyped), then the type reactions run with the type before. Run by the sweep and by the events that already read the new type; the type kept in typedFor makes one change run once.</summary>
        internal void NoteType(int newTypeId)
        {
            TypeId = newTypeId;
            if (newTypeId == typedFor)
            {
                return;
            }

            var previous = typedFor;
            Retyped(newTypeId);
            if (previous != 0)
            {
                TypeChanges.Run(this, previous);
            }
        }

        /// <summary>The unit's type id, as the game reads it now. A morph (Bear Form, Metamorphosis) changes it when its morph time is up, and a building's upgrade when it finishes. The unit keeps the class it came in as, with that class's reactions, components, declared fields and Default. Once the game has removed the unit, the type it last had.</summary>
        [LocalSafe]
        public int TypeId
        {
            get
            {
                if (Handle != null && !IsGone)
                {
                    var now = Runtime.World.UnitTypeId(Handle);
                    if (now != 0)
                    {
                        if (Local.Depth != 0)
                        {
                            return now;
                        }

                        lastTypeId = now;
                    }
                }

                return lastTypeId;
            }

            internal set
            {
                lastTypeId = value;
            }
        }

        /// <summary>Whether the unit is an illusion (Mirror Image, a Wand of Illusion), as the game read it when the unit was taken in. An illusion has its hero's type id but is taken in as a plain unit, not as the hero's class: it has none of the class's starting components and runs no OnCreated. Map-wide reactions (OnUnitCreated, OnUnitDied) still see it.</summary>
        [LocalSafe]
        public bool IsIllusion { get; internal set; }

        /// <summary>Whether the unit is a building (UNIT_TYPE_STRUCTURE), as its type's object data says, read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsStructure => !IsGone && Runtime.World.IsStructure(Handle);

        /// <summary>Whether the unit is a worker (UNIT_TYPE_PEON): its type's classification has Worker, read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsWorker => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Worker);

        /// <summary>Whether the unit is a town hall (UNIT_TYPE_TOWNHALL): its type's classification has TownHall, read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsTownHall => !IsGone && Runtime.World.IsKind(Handle, UnitKind.TownHall);

        /// <summary>Whether the unit is a summon (UNIT_TYPE_SUMMONED): its type's classification has Summoned, or it was summoned in play (Summon, a timed life), read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsSummoned => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Summoned);

        /// <summary>Whether the unit is mechanical (UNIT_TYPE_MECHANICAL): its type's classification has Mechanical, read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsMechanical => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Mechanical);

        /// <summary>Whether the unit is undead (UNIT_TYPE_UNDEAD): its type's classification has Undead, read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsUndead => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Undead);

        /// <summary>Whether the unit is an ancient (UNIT_TYPE_ANCIENT): its type's classification has Ancient, read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsAncient => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Ancient);

        /// <summary>Whether the unit is a giant (UNIT_TYPE_GIANT): its type's classification has Giant, read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsGiant => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Giant);

        /// <summary>Whether the unit is a tauren (UNIT_TYPE_TAUREN): its type's classification has Tauren, read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsTauren => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Tauren);

        /// <summary>Whether the unit is suicidal, a sapper (UNIT_TYPE_SAPPER): its type's classification has Suicidal, read from the game now; false once the game has removed it.</summary>
        [LocalSafe]
        public bool IsSuicidal => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Suicidal);

        /// <summary>Whether the unit attacks from range (UNIT_TYPE_RANGED_ATTACKER), as the game reads it from the unit's attack now; false once the game has removed it. In a simulation, one of its type's enabled attacks has a weapon type other than Normal. A unit with a melee and a ranged attack, as a Gargoyle, reads both (seen 12-05).</summary>
        [LocalSafe]
        public bool IsRanged => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Ranged);

        /// <summary>Whether the unit attacks in melee (UNIT_TYPE_MELEE_ATTACKER), as the game reads it from the unit's attack now; false once the game has removed it. In a simulation, one of its type's enabled attacks has a Normal weapon type, and a unit with no enabled attack is neither melee nor ranged.</summary>
        [LocalSafe]
        public bool IsMelee => !IsGone && Runtime.World.IsKind(Handle, UnitKind.Melee);

        /// <summary>Whether the unit attacks ground (UNIT_TYPE_ATTACKS_GROUND), as the game reads it from the unit's attacks now; false once the game has removed it. In a simulation, an enabled attack's targets allow Ground.</summary>
        [LocalSafe]
        public bool AttacksGround => !IsGone && Runtime.World.IsKind(Handle, UnitKind.AttacksGround);

        /// <summary>Whether the unit attacks air (UNIT_TYPE_ATTACKS_FLYING), as the game reads it from the unit's attacks now; false once the game has removed it. In a simulation, an enabled attack's targets allow Air.</summary>
        [LocalSafe]
        public bool AttacksAir => !IsGone && Runtime.World.IsKind(Handle, UnitKind.AttacksAir);

        /// <summary>Whether the unit is immune to spells now (UNIT_TYPE_MAGIC_IMMUNE), as Spell Immunity, Avatar and a Serpent Ward give it (seen 11-28); false once the game has removed it. A magic attack does not hurt it and most spells cannot target it (see <see cref="CanAttack"/> and <see cref="Ability.CanTarget"/>).</summary>
        [LocalSafe]
        public bool IsSpellImmune => !IsGone && Runtime.World.IsMagicImmune(Handle);

        /// <summary>The size of the unit's collision circle in game units, read from the game now (BlzGetUnitCollisionSize): the number its pathing takes a square of cells from (a footman reads 31, seen 11-09); 0 once the game has removed it. Read only: the game has no set for it. A standard class's declared CollisionSize is its type's, as its AttackCooldown stands beside LiveAttackCooldown.</summary>
        [LocalSafe]
        public float LiveCollisionSize => IsGone ? 0.0f : Runtime.World.CollisionSizeOf(Handle);

        /// <summary>Whether a player can select the unit, as the game reads it now (BlzIsUnitSelectable); false once the game has removed it. What it reads for a unit with Locust or a hidden one is not checked in the game.</summary>
        [LocalSafe]
        public bool IsSelectable => !IsGone && Runtime.World.IsSelectable(Handle);

        /// <summary>The food the unit uses, read from the game now (GetUnitFoodUsed): its type's food cost; 0 once the game has removed it.</summary>
        [LocalSafe]
        public int FoodUsed => IsGone ? 0 : Runtime.World.FoodUsedOf(Handle);

        /// <summary>The gold the unit awards when it dies, as the game holds it now (UNIT_IF_GOLD_BOUNTY_AWARDED_BASE, _NUMBER_OF_DICE and _SIDES_PER_DIE): its base, dice and sides. Read only. All 0 once the game has removed the unit. A standard class's declared GoldBountyAwardedBase, GoldBountyAwardedNumberOfDice and GoldBountyAwardedSidesPerDie are its type's.</summary>
        [LocalSafe]
        public UnitBounty Bounty => IsGone ? new UnitBounty(0, 0, 0) : new UnitBounty(Runtime.World.BountyOf(Handle, false, 0), Runtime.World.BountyOf(Handle, false, 1), Runtime.World.BountyOf(Handle, false, 2));

        /// <summary>The lumber the unit awards when it dies, read as Bounty reads the gold (UNIT_IF_LUMBER_BOUNTY_AWARDED_BASE, _NUMBER_OF_DICE and _SIDES_PER_DIE).</summary>
        [LocalSafe]
        public UnitBounty LumberBounty => IsGone ? new UnitBounty(0, 0, 0) : new UnitBounty(Runtime.World.BountyOf(Handle, true, 0), Runtime.World.BountyOf(Handle, true, 1), Runtime.World.BountyOf(Handle, true, 2));

        /// <summary>The seconds between the unit's attacks with its first weapon, read from the game now (BlzGetUnitAttackCooldown): its own cooldown, which attack speed bonuses do not shorten; 0 once the game has removed it. A standard class's declared AttackCooldown is its type's, as an ability's LiveCooldown stands beside its Cooldown.</summary>
        [LocalSafe]
        public float LiveAttackCooldown => IsGone ? 0.0f : Runtime.World.AttackCooldownOf(Handle);

        /// <summary>How far the unit looks for an enemy to attack when idle, its acquisition range read from the game now (GetUnitAcquireRange); 0 once the game has removed it. An attack range raised past it through Stat.AttackRange raises it too, and reads as the raised number while that holds; a set then is the number that comes back when the raise ends. The game takes a set above 50 only. A standard class's declared AcquisitionRange is its type's. Once the game has removed the unit, a set does nothing.</summary>
        [LocalSafe]
        public float AcquireRange
        {
            get => IsGone ? 0.0f : Runtime.World.AcquireRangeOf(Handle);
            set
            {
                if (IsGone)
                {
                    return;
                }

                if (stats != null)
                {
                    UnitPool.Refuse(this, "AcquireRange with the unit's stats used");
                    stats.SetAcquire(Handle, value);
                }
                else
                {
                    if (UnitPool.Needs(this, UnitPool.AcquireKey))
                    {
                        // The game takes a set above 50 only, so a range at 50 or below could not be put back.
                        var now = Runtime.World.AcquireRangeOf(Handle);
                        if (now > 50.0f && UnitPool.Clean(this))
                        {
                            UnitPool.Was(this, UnitPool.AcquireKey, now);
                        }
                        else
                        {
                            UnitPool.Refuse(this, "AcquireRange (at 50 or below, or with a game buff or an item on the unit)");
                        }
                    }

                    Runtime.World.SetAcquireRange(Handle, value);
                }
            }
        }

        /// <summary>One of the unit's two weapons, 0 for the first and 1 for the second (any other number is the second): its base damage, dice, cooldown and attack range, read and set (UnitWeapon). A view of the game's numbers, read each time.</summary>
        [LocalSafe]
        public UnitWeapon Weapon(int index) => new UnitWeapon(this, index == 0 ? 0 : 1);

        /// <summary>The gold a gold mine holds, read from the game now and set (GetResourceAmount, SetResourceAmount); 0 for a unit that holds none. A mine made in play starts with its Gold Mine ability's Max Gold. Once the game has removed the unit, 0, and setting does nothing.</summary>
        [LocalSafe]
        public int Resources
        {
            get => IsGone ? 0 : Runtime.World.ResourcesOf(Handle);
            set
            {
                if (!IsGone)
                {
                    UnitPool.Refuse(this, "Resources");
                    Runtime.World.SetResources(Handle, value);
                }
            }
        }

        /// <summary>The default of the unit's type, as Unreal's class default object: the values its class declares (a type no class of the map's declares, its values as World Editor made them, standard where World Editor left them), the same whatever this unit's are now and once it is gone. Values only, not a unit: the unit's own members are always the unit's. One per type, shared by its units. A unit that has morphed keeps the default of the type it came in as, as it keeps its class. For a class of Moonwell.Objects, its kind base types it with every field of the kind (<c>StandardUnit.Fields</c>), which the class's constructor sets.</summary>
        [LocalSafe]
        public UnitDefault Default => ObjectTypes.DefaultOf(this, firstTypeId != 0 ? firstTypeId : DeclaredTypeId);

        /// <summary>The default of the unit's type now, as TypeId reads it: after a morph or a building's upgrade, the new type's, where Default keeps the type the unit came in as. The new type's default is the one of the class the map registered for it, or a standard one, and not necessarily of this unit's class. Once the game has removed the unit, the default of the type it last had.</summary>
        [LocalSafe]
        public UnitDefault TypeDefault => ObjectTypes.DefaultOf(this, DeclaredTypeId);

        /// <summary>The default of a unit's type as <c>Unit.DefaultOf&lt;Champion&gt;()</c> gives it: the values the class declares, the same as the Default of each of its units. One per class, read from the object the class's constructor ran on when the class was registered: a read runs no constructor (a class that is never registered has its constructor run once, at the first read). A class of Moonwell.Objects has its kind base's <c>DefaultOf</c>, which gives every field of the kind.</summary>
        [LocalSafe]
        [InStep("the map's analyzer follows the class's constructor where DefaultOf<T>() is read inside Local.For, as it follows a new, for a class with no [ObjectId] (SyncAnalyzer.DefaultMade)")]
        public static UnitDefault DefaultOf<T>()
            where T : Unit, new()
        {
            return (UnitDefault)ObjectTypes.DefaultOf<T>();
        }

        /// <summary>The id of the type whose declared values the unit reads: its type id, else, while its constructor runs, the id its class is registered with, else 0.</summary>
        internal int DeclaredTypeId => TypeId != 0 ? TypeId : ObjectTypes.IdOfClass(this);

        /// <summary>The default a class of Moonwell.Objects gives, which its kind base overrides; null for any other class, whose default is read from the type id. Not for a map's code.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected internal virtual UnitDefault? DeclaredDefault()
        {
            return null;
        }

        /// <summary>Adds a unit classification (UnitAddType), such as <see cref="UnitKind.Summoned"/> or <see cref="UnitKind.Worker"/>. Does nothing once the unit is gone.</summary>
        public void AddKind(UnitKind kind)
        {
            if (InGame())
            {
                UnitPool.Refuse(this, "AddKind");
                Runtime.World.AddKind(Handle, kind);
            }
        }

        /// <summary>Takes a unit classification off (UnitRemoveType), such as <see cref="UnitKind.Summoned"/>: a summon that loses it reads <c>IsSummoned</c> false. Does nothing once the unit is gone. A timed life the unit has still ends it, and whether such a unit reads summoned after the kind came off is not checked in the game; nor is whether the game lets every kind come off, or what a unit does that is a structure by its type without <see cref="UnitKind.Structure"/>. The summoned kind is the one a port needs.</summary>
        public void RemoveKind(UnitKind kind)
        {
            if (InGame())
            {
                UnitPool.Refuse(this, "RemoveKind");
                Runtime.World.RemoveKind(Handle, kind);
            }
        }

        /// <summary>Whether the unit flies (UNIT_TYPE_FLYING), read from the game now; false once the game has removed it. Its fly height is FlyHeight.</summary>
        [LocalSafe]
        public bool IsFlying => !IsGone && Runtime.World.CanFly(Handle);

        /// <summary>Whether the unit is a ground unit (UNIT_TYPE_GROUND), read from the game now; false once the game has removed it. A building is not ground (a barracks and a Town Hall, seen); the game's own answer for a unit that has Amrf is not recorded.</summary>
        [LocalSafe]
        public bool IsGround => !IsGone && Runtime.World.IsGround(Handle);
    }
}
