using System;
using System.Collections.Generic;
using System.ComponentModel;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>A unit of the game: an object of its declared class, which holds the components the class starts with.</summary>
    public class Unit : Widget
    {
        /// <summary>The table behind UnitHooks, made on first use. A static initializer would not do: CSharp.lua runs it when the class is first indexed, and a map's static Dictionary keyed by Unit does that while the script loads, before this file has its imports.</summary>
        private static HookTable? unitHooks;

        /// <summary>The reactions of units; declared here, so that an override in a subclass is found.</summary>
        internal static HookTable UnitHooks
        {
            get
            {
                if (unitHooks == null)
                {
                    unitHooks = new HookTable(typeof(Unit), new string[] { "OnItemPickedUp", "OnItemDropped", "OnDamaged", "OnDealtDamage", "OnDeath", "OnKill", "OnCast", "OnOrdered", "OnSelected", "OnDeselected", "OnSummon", "OnLoaded", "OnUnloaded", "OnCargoLoaded", "OnCargoUnloaded", "OnItemEquipped", "OnItemUnequipped" }, new int[] { Hook.OnItemPickedUp, Hook.OnItemDropped, Hook.OnDamaged, Hook.OnDealtDamage, Hook.OnDeath, Hook.OnKill, Hook.OnCast, Hook.OnOrdered, Hook.OnSelection, Hook.OnSelection, Hook.OnSummon, Hook.OnTransport, Hook.OnTransport, Hook.OnTransport, Hook.OnTransport, Hook.OnItemPickedUp, Hook.OnItemDropped }, names2: new string[] { "OnResearchStarted", "OnResearchCancelled", "OnResearchFinished", "OnItemSold", "OnItemPawned", "OnUnitSold", "OnStatChanged", "OnConstructionStarted", "OnConstructionCancelled", "OnConstructionFinished", "OnTrained", "OnDelivered", "OnPetChanged", "OnUpgradeStarted", "OnUpgradeCancelled", "OnUpgradeFinished", "OnAttacking", "OnAttacked", "OnItemUsed", "OnCasting", "OnOwnerChanged", "OnCastEnded" }, bits2: new int[] { Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnStatChanged, Hook2.OnConstruction, Hook2.OnConstruction, Hook2.OnConstruction, Hook2.OnTrained, Hook2.OnDelivered, Hook2.OnPetChanged, Hook2.OnUpgrade, Hook2.OnUpgrade, Hook2.OnUpgrade, Hook2.OnAttack, Hook2.OnAttack, Hook2.OnItemUse, Hook2.OnCastStart, Hook2.OnOwnerChange, Hook2.OnCastEnd });
                }

                return unitHooks;
            }
        }

        /// <summary>The reactions of a unit's class: a hero's, which add the hero's own to Unit's, or Unit's.</summary>
        internal static HookTable HooksOf(Unit unit)
        {
            return unit is Hero ? Hero.HeroHooks : UnitHooks;
        }

        /// <summary>The bit mask of the reactions this class overrides, worked out when the unit is taken in.</summary>
        internal int Mask;

        /// <summary>The Hook2 bit mask of the reactions this class overrides, worked out with Mask.</summary>
        internal int Mask2;

        /// <summary>The cast the unit is making now, which ends when its spell ends or its next cast begins; null when none.</summary>
        internal Cast? ActiveCast;

        /// <summary>The cast the unit has started and that has not yet taken effect (decision 225); null when none.</summary>
        internal Cast? Starting;

        /// <summary>The components the class starts with, added in order when the unit enters. Assigning a new list drops what a parent class listed.</summary>
        protected List<UnitComponent> Components { get; set; } = new List<UnitComponent>();

        // The instance fields are internal, not private, as a map's subclass may name a field of its own the same (see Scope).

        /// <summary>The effects, texts, sounds, lightning and minimap icons on the unit that have not ended, which end when it ends; null until the first.</summary>
        internal List<Scoped>? attached;

        /// <summary>The units this unit summoned, oldest first, the dead among them until next read; null when it summoned none.</summary>
        [InStep("Summoning.LivingOf, the only reader, drops the summons that have ended or died before it gives the list, on every machine, so one that drops them first inside Local.For holds what the others hold after their next read")]
        internal List<Unit>? summoned;

        /// <summary>Whether this summon dies when its summoner dies or leaves the game.</summary>
        internal bool diesWithSummoner;

        /// <summary>Whether the unit was taken in before its own entry event arrived, so the map's OnUnitCreated has not run for it: set at a take-in that is not an entry, cleared when the entry arrives (J319). The game fires the world's entry once for a unit, as it comes in, so one taken in long after never has it cleared and runs none.</summary>
        internal bool awaitsEntry;

        /// <summary>Whether the building is being built, from the game's construction events (IsUnderConstruction).</summary>
        internal bool underConstruction;

        /// <summary>The number the unit was given as it was taken in (Serial); 0 until then.</summary>
        internal int serial;

        /// <summary>The unit's pet (J71); null when none.</summary>
        internal Unit? pet;

        /// <summary>The ability objects of the unit, one per ability id, in the order they were first asked for.</summary>
        internal readonly OrderedMap<int, Ability> abilities = new OrderedMap<int, Ability>();

        /// <summary>The game's handle of the unit.</summary>
        [LocalSafe]
        public unit Handle { get; internal set; } = null!;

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

        /// <summary>
        /// The unit a building's rally point is set on (GetUnitRallyUnit), as the game holds it now; null when the rally is on
        /// the ground or not set, when the unit it was on has gone, for a unit that is not a building, and once this unit is gone.
        /// Set it with <c>OrderOn(Orders.SetRally, target)</c>. Not for Local.For code: a unit Moonwell has not seen is taken in.
        /// </summary>
        public Unit? RallyUnit
        {
            get
            {
                if (IsGone)
                {
                    return null;
                }

                return Of(Runtime.World.RallyUnitOf(Handle));
            }
        }

        /// <summary>
        /// Whether the building is being built, from the game's construction events: true from the construction's start
        /// (CONSTRUCT_START) until it finishes or is cancelled, false for any other unit and once the unit is gone. The game has
        /// no read for it, so Moonwell keeps it from the events, and starts listening for them at the first read of this
        /// property on any unit (as a construction reaction does): a building whose construction began before that reads false
        /// until it finishes. Not for Local.For code: the first read registers the game's events, which every machine must do.
        /// Whether a direct read exists is not checked in the game.
        /// </summary>
        public bool IsUnderConstruction
        {
            get
            {
                Events.Listen(GameEvent.Construction);
                return !IsGone && underConstruction;
            }
        }

        /// <summary>The number Moonwell gave the unit when it took it in: 1 for the first unit taken in, 2 for the next, and so on, never reused in a game, and the same on every machine. Units taken in during the map's own start are numbered in the order they were taken in. A unit that is not taken in has none; a default object reads 0. A unit's number is for ordering and for keys: it stays after the unit is gone.</summary>
        [LocalSafe]
        public int Serial => serial;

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
                    stats.SetAcquire(Handle, value);
                }
                else
                {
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
                    Runtime.World.SetResources(Handle, value);
                }
            }
        }

        /// <summary>The default object of the unit's type, as Unreal's class default object: the values its class declares (a type no class of the map's declares, its values as World Editor made them, standard where World Editor left them), the same whatever this unit's are now and once it is gone. One per type, shared by its units, with no handle; it is gone, so its live actions do nothing. A unit that has morphed keeps the default object of the type it came in as, as it keeps its class.</summary>
        [LocalSafe]
        public Unit Default => ObjectTypes.DefaultOf(this, firstTypeId != 0 ? firstTypeId : DeclaredTypeId);

        /// <summary>The default object of the unit's type now, as TypeId reads it: after a morph or a building's upgrade, the new type's, where Default keeps the type the unit came in as. The new type's default is the object of the class the map registered for it, or a standard one, and not necessarily of this unit's class. Once the game has removed the unit, the default object of the type it last had.</summary>
        [LocalSafe]
        public Unit TypeDefault => ObjectTypes.DefaultOf(this, DeclaredTypeId);

        /// <summary>The id of the type whose declared values the unit reads: its type id, else, while its constructor runs, the id its class is registered with, else 0.</summary>
        internal int DeclaredTypeId => TypeId != 0 ? TypeId : ObjectTypes.IdOfClass(this);

        /// <summary>The value the unit's type declares for a field, which a shared member reads when the unit has no handle (in its constructor, and on a default object). Here, the value the build wrote for the map; the standard classes read their own declared values on .NET.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected virtual T DeclaredValue<T>(string field)
        {
            // The build has no world; the classes it reads override this.
#if MOONWELL_LUA
            if (Runtime.World == null)
#else
            if (!Runtime.HasWorld)
#endif
            {
                return default(T)!;
            }

            var value = Runtime.World.TypeValue(DeclaredTypeId, field);
            return value == null ? default(T)! : (T)value;
        }

        /// <summary>Declares the value of a field for the unit's class, which a shared member does when it is set with no handle. Here, nothing: in the game the values are the build's; the standard classes keep them on .NET.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected virtual void Declare(string field, object value)
        {
        }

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

        /// <summary>Adds a unit classification (UnitAddType), such as <see cref="UnitKind.Summoned"/> or <see cref="UnitKind.Worker"/>. Does nothing once the unit is gone.</summary>
        public void AddKind(UnitKind kind)
        {
            if (InGame())
            {
                Runtime.World.AddKind(Handle, kind);
            }
        }

        /// <summary>Takes a unit classification off (UnitRemoveType), such as <see cref="UnitKind.Summoned"/>: a summon that loses it reads <c>IsSummoned</c> false. Does nothing once the unit is gone. A timed life the unit has still ends it, and whether such a unit reads summoned after the kind came off is not checked in the game; nor is whether the game lets every kind come off, or what a unit does that is a structure by its type without <see cref="UnitKind.Structure"/>. The summoned kind is the one a port needs.</summary>
        public void RemoveKind(UnitKind kind)
        {
            if (InGame())
            {
                Runtime.World.RemoveKind(Handle, kind);
            }
        }

        /// <summary>Whether the unit still exists in the game (not ended and GetUnitTypeId != 0).</summary>
        [LocalSafe]
        public bool Exists => Handle != null && InGame();

        /// <summary>The life last read, kept for when the game no longer gives it.</summary>
        internal float lastLife = 0.0f;

        /// <summary>The most life last read.</summary>
        internal float lastMaxLife = 0.0f;

        /// <summary>The mana last read.</summary>
        internal float lastMana = 0.0f;

        /// <summary>The most mana last read.</summary>
        internal float lastMaxMana = 0.0f;

        /// <summary>The x last read. Internal, as the interactions package reads a unit's place through the natives and keeps it here, as X does.</summary>
        internal float lastX = 0.0f;

        /// <summary>The y last read. Internal, as the interactions package reads a unit's place through the natives and keeps it here, as Y does.</summary>
        internal float lastY = 0.0f;

        /// <summary>The facing last read.</summary>
        internal float lastFacing = 0.0f;

        /// <summary>The level last read.</summary>
        internal int lastLevel;

        /// <summary>Whether the unit is paused, as last read or set.</summary>
        internal bool lastPaused;

        /// <summary>Whether the map last set the unit to burst apart at its death; the game has no call to read it.</summary>
        internal bool exploded;

        /// <summary>The scale last read or set.</summary>
        internal float lastScale = 1.0f;

        /// <summary>Whether the scale has been read or set, so that lastScale holds it.</summary>
        internal bool scaleKnown;

        /// <summary>The speed AnimationSpeed last set; the game keeps none to read.</summary>
        internal float animationSpeed = 1.0f;

        /// <summary>The value HasCollision last set; the game has none to read.</summary>
        internal bool hasCollision = true;

        /// <summary>The fly height last read or set.</summary>
        internal float lastFlyHeight = 0.0f;

        /// <summary>The inventory size last read.</summary>
        internal int lastInventorySize;

        /// <summary>The name last set.</summary>
        internal string lastName = "";

        /// <summary>Whether the unit can show a fly height: it flies, or FlyHeight has done the Amrf trick on it.</summary>
        internal bool flyReady;

        /// <summary>Whether a getter that read 0 read it from a unit the game has removed: the game gives 0 for everything then, and the type id 0, before the sweep finds the unit. The getter then keeps the last value instead of the 0.</summary>
        internal bool RemovedByGame()
        {
            return Runtime.World.UnitTypeId(Handle) == 0;
        }

        /// <summary>Whether the unit is still in the game for a setter or an action: neither gone nor removed by the game, before the sweep finds it.</summary>
        internal bool InGame()
        {
            return !IsGone && !RemovedByGame();
        }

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
                    Runtime.World.SetMoveSpeed(Handle, value);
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

        /// <summary>Moves the unit to a place through the game's pathing (SetUnitPosition): the game finds a free spot, and the unit's order ends. Does nothing once the unit is gone.</summary>
        public void MoveTo(float x, float y)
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

        /// <summary>The unit's level; a hero's hero level. Once the game has removed the unit, the last level read. The game has no setter: a set in a declared class's constructor is the level every unit of the class has (ulev), and one on a unit in the game does nothing (the build rejects it). A hero's level is not declared: it starts at 1, which a hero with no handle reads. On a default object, its type's.</summary>
        [LocalSafe]
        public int Level
        {
            get
            {
                if (Handle == null)
                {
                    return this is Hero ? 1 : DeclaredValue<int>("ulev");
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

            set
            {
                if (Handle == null)
                {
                    Declare("ulev", value);
                }
            }
        }

        /// <summary>The unit's name (GetUnitName): a hero's is its type's name, not its proper name (seen 10-21). The game gives it in each player's language, so it is read only inside Local.For. Setting it (BlzSetUnitName) renames this unit only, the same on every machine. Once the game has removed the unit, the last name set (a read keeps nothing, as it differs by machine), and setting does nothing. In a declared class's constructor, the name of the class's type (unam), the same on every machine; on a default object, its type's, empty for a type the build's table does not hold.</summary>
        public string Name
        {
            [MachineLocal]
            get
            {
                if (Handle == null)
                {
                    return DeclaredValue<string>("unam") ?? string.Empty;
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
                    Declare("unam", value);
                    return;
                }

                if (InGame())
                {
                    lastName = value;
                    Keep(Kept.Name);
                    Runtime.World.RenameUnit(Handle, value);
                }
            }
        }

        /// <summary>The last name the map set with Name (since 0.38.0), empty when it set none, kept in Moonwell's own state, so it is the same on every machine and may be read anywhere, in synced code and in Local.For. Name is the game's own, in each player's language, and reads only inside Local.For. A name set only by the game or by a native call is not seen here; a gone unit gives the last name set; in a declared class's constructor, the name the class declares so far.</summary>
        [LocalSafe]
        public string GivenName
        {
            get
            {
                if (Handle == null)
                {
                    return DeclaredValue<string>("unam") ?? string.Empty;
                }

                return lastName;
            }
        }

        /// <summary>The unit's icon: its type's (BlzGetAbilityIcon of TypeId), so a morph changes it, and once the game has removed the unit, the icon of the type it last had. A unit type's icon can differ by graphics mode (Art:sd, Art:hd and Art:de in the game's unitskin.txt) and each machine has its own, so it is read only inside Local.For. In a declared class's constructor, the icon the class declares (uico), set there; the game has no icon per unit, so a set on a unit in the game does nothing. On a default object, its type's.</summary>
        public string Icon
        {
            [MachineLocal]
            get
            {
                if (Handle == null)
                {
                    return DeclaredValue<string>("uico") ?? string.Empty;
                }

                return Runtime.World.IconOf(TypeId);
            }

            set
            {
                if (Handle == null)
                {
                    Declare("uico", value);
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

        /// <summary>Takes off positive and/or negative game buffs of the unit (UnitRemoveBuffs). Does not reach Moonwell's own <see cref="Buff"/> components unless their game buff is removed. Does nothing once the unit is gone.</summary>
        public void RemoveBuffs(bool positive, bool negative)
        {
            if (InGame())
            {
                Runtime.World.RemoveBuffs(Handle, positive, negative);
            }
        }

        /// <summary>Takes off the game's buffs the filters match (UnitRemoveBuffsEx, with the same seven filters in the same order). <c>positive</c> and <c>negative</c> say the polarities taken; with both false nothing is. <c>magic</c> narrows to magic buffs and <c>physical</c> to physical ones, so both true match nothing, and neither takes any buff, those that are neither (a stun, Frost Armor's slow) included. <c>autoDispel</c> narrows to the buffs the game can dispel by itself. <c>aura</c> and <c>timedLife</c> add the auras' buffs and a summon's timed life, which are left alone otherwise; taking a Water Elemental's timed life kills it, and the one UnitApplyTimedLife gives with 'BTLF' is not reached. All seen 12-05. A positive magic buff alone reads <c>RemoveGameBuffs(negative: false, magic: true)</c>. The native does not reach a buff put on by <c>Apply</c>, nor one of Moonwell's classes whose game buff it takes off: that class ends as when the game takes the buff off. Does nothing once the unit is gone.</summary>
        public void RemoveGameBuffs(bool positive = true, bool negative = true, bool magic = false, bool physical = false, bool timedLife = false, bool aura = false, bool autoDispel = false)
        {
            if (InGame())
            {
                Runtime.World.RemoveGameBuffs(Handle, positive, negative, magic, physical, timedLife, aura, autoDispel);
            }
        }

        /// <summary>How many of the game's buffs the filters match (UnitCountBuffsEx), read as <c>RemoveGameBuffs</c> reads them but for one thing: with <c>positive</c> and <c>negative</c> both false the game counts both polarities, where it removes none (seen 12-05). It counts the game's buffs only, not a buff put on by <c>Apply</c>. Reads 0 once the unit is gone.</summary>
        public int CountGameBuffs(bool positive = true, bool negative = true, bool magic = false, bool physical = false, bool timedLife = false, bool aura = false, bool autoDispel = false)
        {
            return InGame() ? Runtime.World.CountGameBuffs(Handle, positive, negative, magic, physical, timedLife, aura, autoDispel) : 0;
        }

        /// <summary>Whether the game's buffs the filters match are on the unit: <c>CountGameBuffs(...) &gt; 0</c>, with the same seven filters. <c>HasGameBuffs(positive: false)</c> asks for harmful (negative) buffs of any kind, <c>HasGameBuffs(negative: false, magic: true)</c> for the positive magic buffs <c>RemoveGameBuffs</c> would dispel. False once the unit is gone.</summary>
        public bool HasGameBuffs(bool positive = true, bool negative = true, bool magic = false, bool physical = false, bool timedLife = false, bool aura = false, bool autoDispel = false)
        {
            return CountGameBuffs(positive, negative, magic, physical, timedLife, aura, autoDispel) > 0;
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

        /// <summary>The size of the unit's model as a factor of its normal size, set on all three axes (SetUnitScale). Until it is set, it reads the scale of the unit's type (0.8 for a footman), which is not 1. Once the game has removed the unit, the last value read or set, and setting does nothing. In a declared class's constructor, the scale every unit of the class starts with (usca); on a default object, its type's.</summary>
        [LocalSafe]
        public float Scale
        {
            get
            {
                if (Handle == null)
                {
                    return DeclaredValue<float>("usca");
                }

                if (IsGone || scaleKnown)
                {
                    CheckKept(Kept.Scale, nameof(Scale));
                    return lastScale;
                }

                var now = Runtime.World.ScaleOf(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.Scale, nameof(Scale));
                    return lastScale;
                }

                if (Local.Depth == 0)
                {
                    lastScale = now;
                    Keep(Kept.Scale);
                    scaleKnown = true;
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    Declare("usca", value);
                    return;
                }

                if (InGame())
                {
                    lastScale = value;
                    Keep(Kept.Scale);
                    scaleKnown = true;
                    Runtime.World.ScaleUnit(Handle, value);
                }
            }
        }

        /// <summary>Puts an effect of a model on the unit, at an attachment point of its model (AttachPoint.Overhead, or any text the game takes), in a scope, and returns it. It follows the unit, stays over its corpse after a death, and ends when the scope ends or the unit ends, whichever is first; at a point the model lacks the game draws nothing. Given shownTo, only that player sees it. On a unit that is gone it ends at once and the game is not asked to make it.</summary>
        public SpecialEffect AddEffect(string model, string point, Scope scope, Player? shownTo = null)
        {
            return SpecialEffect.On(this, model, point, scope, shownTo);
        }

        /// <summary>Puts an icon of a model (MinimapIcon.Boss, or any model path) on the minimap at the unit, in a colour, in a scope, and returns it. It follows the unit and ends when the scope ends or the unit ends, whichever is first. Given shownTo, only that player sees it. On a unit that is gone it ends at once and the game is not asked to make it.</summary>
        public MinimapIcon AddMinimapIcon(string path, Color color, Scope scope, Player? shownTo = null)
        {
            return MinimapIcon.On(this, path, color, scope, shownTo);
        }

        /// <summary>Plays an effect of a model once on the unit, at an attachment point of its model: it is made and ended at once, so its death animation plays. Given shownTo, only that player sees it. Does nothing once the unit is gone.</summary>
        public void PlayEffectOnce(string model, string point, Player? shownTo = null)
        {
            SpecialEffect.PlayOnceOn(this, model, point, shownTo);
        }

        /// <summary>Puts a text over the unit, above its health bar, in a scope, and returns it. It follows the unit, stays over its corpse after a death, shows only to the players who see the unit, and ends when the scope ends or the unit ends, whichever is first. Given shownTo, only that player sees it. On a unit that is gone it ends at once and the game is not asked to make it.</summary>
        public FloatingText AddText(string text, Scope scope, Player? shownTo = null)
        {
            return FloatingText.On(this, text, scope, shownTo);
        }

        /// <summary>Plays a text once over the unit, as a damage number: it starts above the health bar, rises 64 a second, lasts 2 s and fades over the last 1, shown only to the players who see the unit when it is made. Given shownTo, only that player sees it. Does nothing once the unit is gone.</summary>
        public void PopText(string text, Color? color = null, Player? shownTo = null)
        {
            FloatingText.PopOn(this, text, color, shownTo);
        }

        /// <summary>Puts a looping 3D sound on the unit, in a scope, and returns it. It follows the unit, and ends, fading over its FadeOut, when the scope ends or the unit ends, whichever is first. Given heardBy, only that player hears it. On a unit that is gone it ends at once and the game is not asked to make it.</summary>
        public Sound AddSound(string path, Scope scope, Player? heardBy = null)
        {
            return Sound.On(this, path, scope, heardBy);
        }

        /// <summary>Plays a 3D sound once on the unit, which it follows; volume is 0 to 100. Given heardBy, only that player hears it. Does nothing once the unit is gone.</summary>
        public void PlaySound(string path, Player? heardBy = null, float volume = 100.0f)
        {
            Sound.PlayOn(this, path, heardBy, volume);
        }

        /// <summary>Lists an effect, text or sound on the unit, which ends it when the unit ends.</summary>
        internal void Attach(Scoped thing)
        {
            if (attached == null)
            {
                attached = new List<Scoped>();
            }

            attached.Add(thing);
        }

        /// <summary>Takes an ended effect, text or sound off the unit's list.</summary>
        internal void Detach(Scoped thing)
        {
            if (attached != null)
            {
                attached.Remove(thing);
            }
        }

        /// <summary>Tints the unit's model (SetUnitVertexColor); each value is clamped to 0-255, and an alpha of 0 makes the unit and its shadow invisible, though its selection circle and health bar still show. The game keeps no tint to read back. Does nothing once the unit is gone.</summary>
        public void Tint(int red, int green, int blue, int alpha = 255)
        {
            if (InGame())
            {
                Runtime.World.TintUnit(Handle, Clamp(red), Clamp(green), Clamp(blue), Clamp(alpha));
            }
        }

        /// <summary>Draws the model's team-coloured parts in a player colour (SetUnitColor), whoever owns the unit: <c>unit.SetTeamColor(PlayerColor.Blue)</c>. The game keeps no colour to read back. A new <see cref="Owner"/> and a set of the owner's <see cref="Player.Color"/> give the unit that player's colour again. Does nothing once the unit is gone.</summary>
        public void SetTeamColor(PlayerColor color)
        {
            if (InGame())
            {
                Runtime.World.SetUnitTeamColor(Handle, (int)color);
            }
        }

        private static int Clamp(int value)
        {
            return value < 0 ? 0 : value > 255 ? 255 : value;
        }

        /// <summary>Tints the unit's model in a colour, its alpha included; as Tint(red, green, blue, alpha).</summary>
        public void Tint(Color color)
        {
            Tint(color.R, color.G, color.B, color.A);
        }

        /// <summary>Plays an animation of the unit's model by name (SetUnitAnimation): Animation.Attack, or any name the model has with its tags ("attack slam"); a name the model lacks plays its stand. It plays once, then an idle unit stands; a walking unit keeps walking and only stutters. A name picks no variant ("attack 2" is any attack): PlayAnimation(index) does (seen 11-06). Does nothing once the unit is gone.</summary>
        public void PlayAnimation(string name)
        {
            if (InGame())
            {
                Runtime.World.AnimateUnit(Handle, name, false);
            }
        }

        /// <summary>Plays an animation of the unit's model by its index in the model, from 0 (SetUnitAnimationByIndex): the one way to pick a variant, such as the second attack. Indices differ between models. Does nothing once the unit is gone.</summary>
        public void PlayAnimation(int index)
        {
            if (InGame())
            {
                Runtime.World.AnimateUnitByIndex(Handle, index);
            }
        }

        /// <summary>Queues an animation of the unit's model by name, to play after the one playing, a stand's loop included (QueueUnitAnimation, seen 11-06). Does nothing once the unit is gone.</summary>
        public void QueueAnimation(string name)
        {
            if (InGame())
            {
                Runtime.World.AnimateUnit(Handle, name, true);
            }
        }

        /// <summary>The speed of the unit's animations as a factor of the model's own (SetUnitTimeScale): 0.25 plays them at a quarter, 0 holds the unit still mid-animation (seen 11-06). It reads what was set, 1 unless set, as the game keeps none to read. Once the unit is gone, setting does nothing.</summary>
        [LocalSafe]
        public float AnimationSpeed
        {
            get
            {
                return animationSpeed;
            }

            set
            {
                if (InGame())
                {
                    animationSpeed = value;
                    Runtime.World.SetUnitAnimationSpeed(Handle, value);
                }
            }
        }

        /// <summary>Adds a tag to the unit's animations (AddUnitAnimationProperties): AnimationTag.Defend, or any the game takes ("upgrade first"). The unit plays its animations with the tag, a standing footman with Defend its shield raised, until RemoveAnimationTag (seen 11-06). Does nothing once the unit is gone.</summary>
        public void AddAnimationTag(string tag)
        {
            if (InGame())
            {
                Runtime.World.TagUnitAnimation(Handle, tag, true);
            }
        }

        /// <summary>Removes a tag AddAnimationTag added. Does nothing once the unit is gone.</summary>
        public void RemoveAnimationTag(string tag)
        {
            if (InGame())
            {
                Runtime.World.TagUnitAnimation(Handle, tag, false);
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
                    return DeclaredValue<float>("umvh");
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
                    Declare("umvh", value);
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
                    Runtime.World.SetInvulnerable(Handle, value);
                }
            }
        }

        /// <summary>Whether the unit flies (UNIT_TYPE_FLYING), read from the game now; false once the game has removed it. Its fly height is FlyHeight.</summary>
        [LocalSafe]
        public bool IsFlying => !IsGone && Runtime.World.CanFly(Handle);

        /// <summary>Whether the unit is a ground unit (UNIT_TYPE_GROUND), read from the game now; false once the game has removed it. A building is not ground (a barracks and a Town Hall, seen); the game's own answer for a unit that has Amrf is not recorded.</summary>
        [LocalSafe]
        public bool IsGround => !IsGone && Runtime.World.IsGround(Handle);

        /// <summary>The unit's defense (armor) type, read from the game now (UNIT_IF_DEFENSE_TYPE); Normal once the unit is gone. Setting it changes this unit's own type for good (BlzSetUnitIntegerField), not for one hit, and does nothing once the unit is gone. The damage package's Hit.DefenseType reads the same field while a hit is dealt, and a change to it there lasts that hit only; a standard class's DefenseType is its type's, as its AttackCooldown stands beside LiveAttackCooldown.</summary>
        [LocalSafe]
        public DefenseType LiveDefenseType
        {
            get => IsGone ? DefenseType.Normal : TypeCodes.DefenseOf(Runtime.World.DefenseTypeOf(Handle));
            set
            {
                if (InGame())
                {
                    Runtime.World.SetDefenseTypeOf(Handle, TypeCodes.DefenseCode(value));
                }
            }
        }

        /// <summary>The unit's armor as the game reads it now (BlzGetUnitArmor), with what items, auras and Moonwell's Stats put on it; 0 once the unit is gone. Setting it (BlzSetUnitArmor) sets the unit's own base armor. With no stat of Moonwell's on it that is the number read back; with a modifier on Stat.Armor, the value is the new base and the modifiers stay on top, as MoveSpeed works. When Moonwell owns the stat (SetBase was called for it, or the unit's class or type gives a base), setting this sets that base, as SetBase would, and Stats stays in charge. Does nothing once the unit is gone. A standard class's declared Armor is its type's, as its AttackCooldown stands beside LiveAttackCooldown.</summary>
        [LocalSafe]
        public float LiveArmor
        {
            get => IsGone ? 0.0f : Runtime.World.ArmorOf(Handle);
            set
            {
                if (!InGame())
                {
                    return;
                }

                if (stats != null)
                {
                    stats.GameBaseSet(Stat.Armor, value);
                }
                else
                {
                    Runtime.World.SetBaseArmor(Handle, value);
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

        /// <summary>The transport carrying the unit (a zeppelin, a ship, a burrow), or null. Kept from the game's load event and the order the game gives a unit on every way out, so it is the same on every machine (decision 219).</summary>
        [LocalSafe]
        public Unit? Transport => transport;

        /// <summary>The units the transport carries, in the order they were loaded: a new list each time it is read. The game finds no loaded unit around a transport, so this is the way to them.</summary>
        [LocalSafe]
        public List<Unit> Cargo => cargo == null ? new List<Unit>() : new List<Unit>(cargo);

        /// <summary>How much the transport's cargo hold holds (its Cargo Capacity); 0 for a unit without one, or once the unit is gone. Setting it changes this unit's alone.</summary>
        [LocalSafe]
        public int CargoCapacity
        {
            get { return IsGone ? 0 : Runtime.World.CargoCapacity(Handle); }
            set
            {
                if (!IsGone)
                {
                    Runtime.World.SetCargoCapacity(Handle, value);
                }
            }
        }

        /// <summary>Loads a unit into this transport: the unit is ordered to board it, and a zeppelin comes for it; OnCargoLoaded runs once it is aboard. Several in one instant all go in, one after another, and a burrow takes them too (seen 11-24). A ship stays where it is, and the unit walks to the water's edge and is taken in from there (seen 11-25). While the unit boards, its brains send it no orders, and the load the game then gives the transport counts as code's, which full control leaves alone. False when the game refuses the order, as it does for a full transport and a unit too big for the room left (seen 11-25). False, with no order given, for another player's transport, an ally's too: the game takes the order there and loads nothing (seen 11-25), and a development build reports it.</summary>
        public bool Load(Unit cargoUnit)
        {
            // The game answers true for a board on another player's transport, even an ally's with shared and advanced
            // control, and drops the order at once (game facts, 11-25, J182). Checked before the order, so no boarding mark
            // is left behind.
            if (!cargoUnit.IsGone && !IsGone && cargoUnit.Owner.Slot != Owner.Slot)
            {
                Dev.Report(Names.NameOf(this) + ".Load", Names.NameOf(cargoUnit) + " belongs to player " + cargoUnit.Owner.Slot + " and the transport to player " + Owner.Slot + ": the game loads a unit only into its own player's transport, so it was not ordered to board");
                return false;
            }

            // The game's load order on the transport takes one unit at a time, a second replacing the first, and a burrow
            // refuses it; the cargo's board order waits its turn (game facts, 11-24, J176). Marked first, as the game may give
            // the transport its load inside the call (J177, J178).
            cargoUnit.boarding = this;
            var taken = cargoUnit.OrderOn(Orders.Board, this);
            if (!taken && cargoUnit.boarding == this)
            {
                cargoUnit.boarding = null;
            }

            return taken;
        }

        /// <summary>Orders the transport to let one unit out where it is.</summary>
        public bool Unload(Unit cargoUnit)
        {
            return OrderOn("unload", cargoUnit);
        }

        /// <summary>Orders the transport to go to a place and let every unit out there.</summary>
        public bool UnloadAll(float x, float y)
        {
            return OrderAt("unloadall", x, y);
        }

        /// <summary>Gives the unit an order with no place and no target, by the game's order string ("stop", "holdposition"), and returns the game's answer. False, and no call to the game, once the unit is gone.</summary>
        public bool Order(string order)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderUnit(Handle, order);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order to a place, by the game's order string ("move", "attack", "smart"), and returns the game's answer. Note that in the game, "smart" to a point can return false even when the unit takes the order (a simulation returns true). False, and no call to the game, once the unit is gone.</summary>
        public bool OrderAt(string order, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderUnitAt(Handle, order, x, y);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order on a unit, an item or a destructable, by the game's order string ("attack", "smart"), and returns the game's answer. False, and no call to the game, once the unit or the target is gone.</summary>
        public bool OrderOn(string order, Widget target)
        {
            if (IsGone || target.IsGone)
            {
                return false;
            }

            var handle = WidgetHandle(target);
            if (handle == null)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderUnitOn(Handle, order, handle);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order with no place and no target, by the game's order id, for an order that has no string, and returns the game's answer. <c>Orders.NameOf</c> gives the string of an id that has one. False, and no call to the game, once the unit is gone.</summary>
        public bool Order(int orderId)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderById(Handle, orderId);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order to a place, by the game's order id; as <c>Order(int)</c>. In the game, <c>Orders.Smart</c> to a point can return false even when the unit takes the order (a simulation returns true). False, and no call to the game, once the unit is gone.</summary>
        public bool OrderAt(int orderId, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderByIdAt(Handle, orderId, x, y);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order on a unit, an item or a destructable, by the game's order id; as <c>Order(int)</c>. False, and no call to the game, once the unit or the target is gone.</summary>
        public bool OrderOn(int orderId, Widget target)
        {
            if (IsGone || target.IsGone)
            {
                return false;
            }

            var handle = WidgetHandle(target);
            if (handle == null)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderByIdOn(Handle, orderId, handle);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Queues an order with no place and no target, by the game's order string ("stop", "holdposition"), and returns the game's answer. A queued order from code goes in front, not behind as a Shift-click does (seen 12-05): it starts at once, with its order event, and the order the unit was on comes back after it, with its event again, which runs <c>OnOrdered</c> again and counts as given by code when it was, so full control does not take it for a player's (a smart reads as smart and comes back as one, seen 12-06; an order the game read under another id than the one given would not be known, and would count as a player's); of orders queued one after another the last runs first. So to have a unit walk points 1, 2 and 3, give 3 with <c>OrderAt</c>, then <c>QueueAt</c> 2, then 1. On a unit with no order, or one holding its position, it starts as a plain order does, and holding is not taken up again. A queued stop or hold on a busy unit ends in the same instant, and the unit's order comes back. An order not queued drops the queue. False, and no call to the game, once the unit is gone and for a string the game has no id for (the game's queue calls take ids only: <c>Orders.NameOf</c> goes from an id to its string).</summary>
        public bool Queue(string order)
        {
            if (IsGone)
            {
                return false;
            }

            var orderId = Runtime.World.OrderIdOf(order);
            return orderId != 0 && Queue(orderId);
        }

        /// <summary>Queues an order to a place, in front of the unit's order, by the game's order string ("move", "attack", "smart"); as <c>Queue(string)</c>.</summary>
        public bool QueueAt(string order, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            var orderId = Runtime.World.OrderIdOf(order);
            return orderId != 0 && QueueAt(orderId, x, y);
        }

        /// <summary>Queues an order on a unit, an item or a destructable, in front of the unit's order, by the game's order string ("attack", "smart"); as <c>Queue(string)</c>, and false too, with no call to the game, once the target is gone. A queued attack on a living unit drops the orders it went in front of: the unit stands after its target (seen 12-05); smart keeps them. An attack queued on a dead unit goes to its place instead, and smart on one is refused.</summary>
        public bool QueueOn(string order, Widget target)
        {
            if (IsGone || target.IsGone)
            {
                return false;
            }

            var orderId = Runtime.World.OrderIdOf(order);
            return orderId != 0 && QueueOn(orderId, target);
        }

        /// <summary>Queues an order with no place and no target, by the game's order id; as <c>Queue(string)</c>. False, and no call to the game, once the unit is gone.</summary>
        public bool Queue(int orderId)
        {
            if (IsGone)
            {
                return false;
            }

            var level = Inbound.QueueLevel;
            var coming = BeginQueue(orderId, false, out var dropped);
            var taken = Runtime.World.QueueById(Handle, orderId);
            EndQueue(level, coming, dropped, taken);
            return taken;
        }

        /// <summary>Queues an order to a place, by the game's order id; as <c>Queue(string)</c>. False, and no call to the game, once the unit is gone.</summary>
        public bool QueueAt(int orderId, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            var level = Inbound.QueueLevel;
            var coming = BeginQueue(orderId, false, out var dropped);
            var taken = Runtime.World.QueueByIdAt(Handle, orderId, x, y);
            EndQueue(level, coming, dropped, taken);
            return taken;
        }

        /// <summary>Queues an order on a unit, an item or a destructable, by the game's order id; as <c>QueueOn(string, Widget)</c>. False, and no call to the game, once the unit or the target is gone.</summary>
        public bool QueueOn(int orderId, Widget target)
        {
            if (IsGone || target.IsGone)
            {
                return false;
            }

            var handle = WidgetHandle(target);
            if (handle == null)
            {
                return false;
            }

            var aimed = target as Unit;
            var level = Inbound.QueueLevel;
            var coming = BeginQueue(orderId, orderId == AttackOrderId && aimed != null && aimed != this && aimed.IsAlive, out var dropped);
            var taken = Runtime.World.QueueByIdOn(Handle, orderId, handle);
            EndQueue(level, coming, dropped, taken);
            return taken;
        }

        /// <summary>Attack, the game's order id.</summary>
        private const int AttackOrderId = 851983;

        /// <summary>Stop, the game's order id.</summary>
        private const int StopOrderId = 851972;

        /// <summary>Hold position, the game's order id.</summary>
        private const int HoldOrderId = 851993;

        /// <summary>How many orders the unit keeps to know them coming back; the oldest go when more are queued.</summary>
        private const int MaxReturning = 16;

        /// <summary>The orders code queued others in front of, newest last: the one on top is the first the game gives back. Null for none.</summary>
        internal List<ReturningOrder>? returning;

        /// <summary>Whether the last order heard, one that is not instant, was given by code: what the order the unit is on counts as should a queued one go in front of it.</summary>
        internal bool LastHeardFromCode;

        /// <summary>Opens a queue call: the order its event comes inside is from code, and not a plain one, which drops the game's queue. Returns the order the unit is on, to push once the game took the queued one; null for none, for an unknown one, for a queued stop or hold, which end in the same instant, and for an attack on a live unit, which drops the queue: the stack is set aside in <c>dropped</c> for EndQueue, so that a refused one keeps it.</summary>
        private ReturningOrder? BeginQueue(int orderId, bool dropsQueue, out List<ReturningOrder>? dropped)
        {
            dropped = null;
            var now = Runtime.World.CurrentOrderOf(Handle);
            ReturningOrder? coming = null;
            if (dropsQueue)
            {
                dropped = returning;
                returning = null;
            }
            else if (now != 0 && orderId != StopOrderId && orderId != HoldOrderId)
            {
                coming = Remember(now);
            }

            Inbound.CodeOrders++;
            Inbound.QueueLevel = Inbound.CodeOrders;
            return coming;
        }

        /// <summary>Closes a queue call: when the game took the order, the one the unit was on is the first to come back. The stack holds sixteen at most; a unit with more drops its oldest, whose return then counts as it did before.</summary>
        private void EndQueue(int level, ReturningOrder? coming, List<ReturningOrder>? dropped, bool taken)
        {
            Inbound.CodeOrders--;
            Inbound.QueueLevel = level;
            if (!taken && dropped != null)
            {
                returning = dropped;
            }

            if (!taken || coming == null)
            {
                return;
            }

            var list = returning;
            if (list == null)
            {
                list = new List<ReturningOrder>();
                returning = list;
            }

            if (list.Count >= MaxReturning)
            {
                list.RemoveAt(0);
            }

            list.Add(coming);
        }

        /// <summary>What the unit is on, from the last order heard, for the order id the game reads; null when that is not known (the last order kept is not that one: a stop, a toggle).</summary>
        private ReturningOrder? Remember(int currentId)
        {
            if (buildType != 0 && currentId == buildType)
            {
                return new ReturningOrder(currentId, OrderKind.Place, buildX, buildY, null, true, true);
            }

            var last = LastOrder;
            if (last == null || last.Id != currentId)
            {
                return null;
            }

            return new ReturningOrder(last.Id, last.Kind, last.X, last.Y, last.Target == null ? null : WidgetHandle(last.Target), LastHeardFromCode, false);
        }

        /// <summary>Drops the orders the unit is expected to be given back: a plain order, a clearing of orders or an order not foreseen ends the game's queue.</summary>
        internal void ClearReturning()
        {
            returning = null;
        }

        /// <summary>
        /// An order event not inside a call of Moonwell's: when it is the order on top of the stack coming back, the stack gives it up and
        /// the answer is whether that order was from code, and a Build is tracked again; any other event, a player's new order or one not
        /// foreseen, clears the stack and is not from code.
        /// </summary>
        internal bool TakeReturning(int id, OrderKind kind, float x, float y, widget? target)
        {
            var list = returning;
            if (list == null || list.Count == 0)
            {
                return false;
            }

            var top = list[list.Count - 1];
            if (!top.Matches(id, kind, x, y, target))
            {
                returning = null;
                return false;
            }

            list.RemoveAt(list.Count - 1);
            if (top.Build)
            {
                buildType = top.Id;
                buildX = top.X;
                buildY = top.Y;
            }

            return top.FromCode;
        }

        /// <summary>Clears the unit's orders (BlzUnitClearOrders), with no order event: with <c>queuedOnly</c>, those waiting behind the one it carries out, which carries on; without, the one it carries out too. Nothing, and no call to the game, once the unit is gone.</summary>
        public void ClearOrders(bool queuedOnly = false)
        {
            if (IsGone)
            {
                return;
            }

            returning = null;
            Inbound.CodeOrders++;
            Runtime.World.ClearOrders(Handle, queuedOnly);
            Inbound.CodeOrders--;
        }

        /// <summary>Orders the unit, a worker, to build a building of a class at a place, and returns the game's answer, which it gives at once: false where the building can't stand (<c>Paths.CanBuild</c> asks without ordering), for a type the unit can't build and for a paused unit, the unit staying on the order it had, and, with no call to the game, once the unit is gone. With too little gold the game answers true, but the worker doesn't go: its <c>CurrentOrder</c> reads "" just after (seen 11-29). The building stands on its grid, as <c>Paths.BuildPlace</c> gives. The order the game gives a human's worker to raise the building it laid down counts as from code too.</summary>
        public bool Build<T>(float x, float y)
            where T : Unit
        {
            return Build(ObjectTypes.IdOf<T>(), x, y);
        }

        /// <summary>Orders the unit, a worker, to build a building of a type, by its id, at a place; as <c>Build&lt;T&gt;</c>.</summary>
        public bool Build(int typeId, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            // Marked first, as the order's event comes inside the call; a refused one leaves the unit on the order it had.
            var type = buildType;
            var wasX = buildX;
            var wasY = buildY;
            buildType = typeId;
            buildX = x;
            buildY = y;
            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderBuild(Handle, typeId, x, y);
            Inbound.CodeOrders--;
            if (!taken)
            {
                buildType = type;
                buildX = wasX;
                buildY = wasY;
            }

            return taken;
        }

        /// <summary>Has the unit, a building, train a unit of a class, and returns the game's answer. Each order the game takes is one more unit in its queue, seven at most (seen 11-29). False with too little gold, a full queue or a type the building doesn't train, and, with no call to the game, once the building is gone. The building's <c>CurrentOrder</c> stays "" while it trains.</summary>
        public bool Train<T>()
            where T : Unit
        {
            return Train(ObjectTypes.IdOf<T>());
        }

        /// <summary>Has the unit, a building, train a unit of a type, by its id; as <c>Train&lt;T&gt;</c>.</summary>
        public bool Train(int typeId)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderById(Handle, typeId);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Has the unit use an item it carries, with no place and no target, as a click on the item does, and returns the game's answer. False, and no call to the game, once the unit or the item is gone.</summary>
        public bool UseItem(Item item)
        {
            if (IsGone || item.IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.UseItem(Handle, item.Handle);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Has the unit use an item it carries at a place, and returns the game's answer. False, and no call to the game, once the unit or the item is gone.</summary>
        public bool UseItemAt(Item item, float x, float y)
        {
            if (IsGone || item.IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.UseItemAt(Handle, item.Handle, x, y);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Has the unit use an item it carries on a unit, an item or a destructable, and returns the game's answer. False, and no call to the game, once the unit, the item or the target is gone.</summary>
        public bool UseItemOn(Item item, Widget target)
        {
            if (IsGone || item.IsGone || target.IsGone)
            {
                return false;
            }

            var handle = WidgetHandle(target);
            if (handle == null)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.UseItemOn(Handle, item.Handle, handle);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>The game's handle of a unit, an item or a destructable; null for any other widget.</summary>
        private static widget? WidgetHandle(Widget target)
        {
            var unit = target as Unit;
            if (unit != null)
            {
                return unit.Handle;
            }

            var item = target as Item;
            if (item != null)
            {
                return item.Handle;
            }

            var destructable = target as Destructable;
            return destructable != null ? destructable.Handle : null;
        }

        /// <summary>
        /// Casts a spell of a registered class at a unit, item or destructable for this unit, through a hidden dummy that stands at
        /// this unit (decision 169): none of this unit's mana, cooldown or animation is used, and it needn't have the spell. The
        /// spell's buff, hits and kills are this unit's (decision 168), and the cast runs no cast reactions (decision 171). A
        /// spell with no target is cast with the dummy standing at the target. A target in the player's fog is seen for the
        /// instant; an invisible one is refused (decision 186). Ending the scope stops what the dummy still does, a channel.
        /// Returns the game's answer: false for a target the spell can't take, a spell the player hasn't researched (decision
        /// 185, reported in a development build), or a unit that is gone.
        /// </summary>
        public bool CastOn<T>(Widget target, Scope scope, int level = 1)
            where T : Ability => CastOn(ObjectTypes.IdOf<T>(), target, scope, level);

        /// <summary>Casts a spell by its ability id at a unit, item or destructable for this unit, as CastOn&lt;T&gt; does.</summary>
        public bool CastOn(int abilityId, Widget target, Scope scope, int level = 1)
        {
            return !IsGone && Dummies.Cast(this, Owner, abilityId, target, 0.0f, 0.0f, scope, level);
        }

        /// <summary>
        /// Casts a spell of a registered class at a place for this unit, through a hidden dummy that stands at this unit, as
        /// CastOn&lt;T&gt; does; a spell with no target is cast with the dummy standing at the place.
        /// </summary>
        public bool CastAt<T>(float x, float y, Scope scope, int level = 1)
            where T : Ability => CastAt(ObjectTypes.IdOf<T>(), x, y, scope, level);

        /// <summary>Casts a spell by its ability id at a place for this unit, as CastAt&lt;T&gt; does.</summary>
        public bool CastAt(int abilityId, float x, float y, Scope scope, int level = 1)
        {
            return !IsGone && Dummies.Cast(this, Owner, abilityId, null, x, y, scope, level);
        }

        /// <summary>
        /// The unit's last order worth giving again, by a player or by code: a move, an attack, a right-click, a
        /// patrol, holding position, attacking the ground or a spell, not a stop, a toggle, an item's slot or the
        /// game's own orders. The two before it are its <c>Previous</c>; an order that repeats the last one (a Reissue,
        /// the same click again) takes its place. Null until the unit has had one while Moonwell listens for orders,
        /// which it does in a map whose code reads LastOrder or Reissue, or writes an order reaction, and always in a simulation.
        /// </summary>
        [LocalSafe]
        public Order? LastOrder { get; internal set; }

        /// <summary>What the game reads for a patrol under way (seen 11-03), a number with no name.</summary>
        private const int PatrolUnderWay = 851991;

        /// <summary>The game's string of the order the unit carries out now, as the game says (GetUnitCurrentOrder); "" when it is idle or gone, "patrol" for a patrol under way, which the game reads as a number with no name, and the building's four-character id while a worker goes to lay one down (<c>"hhou"</c> for a Farm), which the game reads as the type's id with no name. Compare it with the constants: <c>unit.CurrentOrder == Orders.Move</c>.</summary>
        [LocalSafe]
        public string CurrentOrder
        {
            get
            {
                if (IsGone)
                {
                    return "";
                }

                var id = Runtime.World.CurrentOrderOf(Handle);
                if (id == PatrolUnderWay)
                {
                    return Orders.Patrol;
                }

                return id == 0 ? "" : Orders.NameOf(id);
            }
        }

        /// <summary>The raw order id the unit carries out now (GetUnitCurrentOrder); 0 when idle or gone.</summary>
        [LocalSafe]
        public int CurrentOrderId => IsGone ? 0 : Runtime.World.CurrentOrderOf(Handle);

        /// <summary>Gives the last order again, as after a knockback or a stop of the map's own, and returns the game's answer. False, and no order, for a unit with none, a dead or removed unit, a target that is dead or gone, and a spell already cast.</summary>
        public bool Reissue()
        {
            var last = LastOrder;
            if (last == null || last.Done || last.Name == "" || !IsAlive)
            {
                return false;
            }

            switch (last.Kind)
            {
                case OrderKind.Place:
                    return OrderAt(last.Name, last.X, last.Y);
                case OrderKind.Target:
                    return last.Target != null && Stands(last.Target) && OrderOn(last.Name, last.Target);
                default:
                    return Order(last.Name);
            }
        }

        /// <summary>Whether an order's target is still there to be given the order again.</summary>
        internal static bool Stands(Widget target)
        {
            var unit = target as Unit;
            if (unit != null)
            {
                return unit.IsAlive;
            }

            var destructable = target as Destructable;
            if (destructable != null)
            {
                return destructable.IsAlive;
            }

            return !target.IsGone;
        }

        /// <summary>Whether the game's stunned order came while the unit carried out an order, so that the unit's next order may be the one a stun's end gives back.</summary>
        internal bool StunnedOrderCame;

        /// <summary>The transport carrying the unit, as the load and unload events left it.</summary>
        internal Unit? transport;

        /// <summary>The units the transport carries, in load order; null while it carries none yet.</summary>
        internal List<Unit>? cargo;

        /// <summary>The transport Load sent the unit to board, until it is given another order; null for none. Its brains send no orders while it still boards, and the transport's load on it counts as code's (J177, J178).</summary>
        internal Unit? boarding;

        /// <summary>Whether the unit still boards the transport Load sent it to: the mark is set, it is not aboard, and its order is still board.</summary>
        internal bool IsBoarding => boarding != null && !IsGone && transport == null && Runtime.World.CurrentOrderOf(Handle) == Inbound.BoardOrder;

        /// <summary>The building's type of the Build the unit was given, until it is given another order or the game has it raise the building; 0 for none. The order to raise it counts as code's (J54).</summary>
        internal int buildType;

        /// <summary>The place Build asked for; read only while buildType is set.</summary>
        internal float buildX, buildY;

        /// <summary>Whether the unit let its cargo out as it ended: the game still has it aboard until RemoveUnit returns, so the pool must not keep this unit.</summary>
        internal bool droppedCargo;

        /// <summary>How many of the unit's orders ran their reactions: a count that changes inside an order's reactions means a reaction gave the unit another.</summary>
        internal int OrdersHeard;

        /// <summary>The id of the unit's last order that ran its reactions.</summary>
        internal int LastHeardId;

        /// <summary>The order the unit carries out, to give back when one is refused: the last order kept, until a stop, a build or another order not worth giving again replaced it; instant orders leave it.</summary>
        internal Order? Carried;

        /// <summary>Orders the unit to stop. Does nothing once the unit is gone.</summary>
        public void Stop()
        {
            Order("stop");
        }

        /// <summary>The number of inventory slots of the unit. Once the game has removed the unit, the last size read.</summary>
        [LocalSafe]
        public int InventorySize
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.InventorySize, nameof(InventorySize));
                    return lastInventorySize;
                }

                var now = Runtime.World.InventorySizeOf(Handle);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.InventorySize, nameof(InventorySize));
                    return lastInventorySize;
                }

                if (Local.Depth == 0)
                {
                    lastInventorySize = now;
                    Keep(Kept.InventorySize);
                }

                return now;
            }
        }

        /// <summary>The item in a slot of the unit's inventory, counting from 0; null when the slot is empty, when there is no such slot, and once the unit is gone. Not for Local.For code: an item Moonwell has not seen is taken in (its components and OnCreated run), which must happen on every machine.</summary>
        public Item? ItemIn(int slot)
        {
            if (IsGone || slot < 0 || slot >= InventorySize)
            {
                return null;
            }

            return Item.Of(Runtime.World.ItemInSlot(Handle, slot));
        }

        /// <summary>Gives the unit an item to pick up into its first free slot (a slot a drop freed is filled first), and returns the game's answer. The game counts it as a pick-up, so OnPickedUp and OnItemPickedUp run, inside this call. The answer is false, with no event and the item left where it is, when the inventory is full or the unit has none. Giving an item the unit already holds keeps its slot and runs the drop reactions and then the pick-up reactions (seen; the answer it gives was not recorded). False, and no call to the game, once the unit or the item is gone.</summary>
        public bool Give(Item item)
        {
            return !IsGone && !item.IsGone && Runtime.World.GiveItem(Handle, item.Handle);
        }

        /// <summary>Gives the unit an item into a slot of its inventory, counting from 0, and answers whether it is there. An item the unit does not hold is picked up first, as Give does, so OnPickedUp and OnItemPickedUp run inside this call; then it moves into the slot, which the game does with no event. Onto a taken slot the two items swap, as the game's slot move does. False, and no call to the game, for a slot the inventory does not have, for a full inventory that does not hold the item, and once the unit or the item is gone.</summary>
        public bool Give(Item item, int slot)
        {
            if (IsGone || item.IsGone || slot < 0 || slot >= InventorySize)
            {
                return false;
            }

            if (!Runtime.World.CarriesItem(Handle, item.Handle))
            {
                var free = false;
                for (var i = 0; i < InventorySize && !free; i++)
                {
                    free = Runtime.World.ItemInSlot(Handle, i) == null;
                }

                if (!free || !Runtime.World.GiveItem(Handle, item.Handle) || IsGone || item.IsGone)
                {
                    return false;
                }
            }

            // The slot move fires an order event (852005, game facts 11-03).
            Inbound.CodeOrders++;
            var moved = Runtime.World.MoveItemToSlot(Handle, item.Handle, slot);
            Inbound.CodeOrders--;
            return moved;
        }

        /// <summary>Makes the unit drop an item from its inventory where it stands (UnitRemoveItem). The game counts it as a drop, so OnDropped and OnItemDropped run, inside this call and while the unit still has the item: the item's Carrier is the unit there, and null after the call. Does nothing for an item that lies on the ground, and once the unit or the item is gone. A unit whose inventory drops its items at death (a footman's; a hero's keeps them) drops them as it dies, and the drop reactions run before its OnDeath, with Carrier already null. The items of a unit removed with RemoveUnit leave it inside that call, but the game fires their drop events after the call, while the unit's type id still reads. For a unit Moonwell removed (Remove(), or its scope ending) no drop reaction runs, neither the item's nor the unit's, and its handle makes no second object; for one a native removed, which Moonwell has not noticed yet, the drop reactions run for an object that is about to be swept, with Carrier already null. Seen for a hero, whose items are then removed with it; other units are assumed to do the same.</summary>
        public void Drop(Item item)
        {
            if (!IsGone && !item.IsGone)
            {
                var carry = Runtime.World.CarriesItem(Handle, item.Handle) ? item.carry : null;
                Runtime.World.DropItem(Handle, item.Handle);
                if (carry != null && !carry.HasEnded && !Runtime.World.CarriesItem(Handle, item.Handle))
                {
                    // The drop event came while the unit still had the item, so its carry ends here, inside the call.
                    item.EndCarry(carry);
                }
            }
        }

        /// <summary>The starting components, which the runtime adds in order when the unit enters.</summary>
        internal List<UnitComponent> StartComponents => Components;

        /// <summary>A unit an editor placed in the map, by World Editor's name for it without <c>gg_unit_</c>: its type's id and its number, <c>hfoo_0001</c>. Null when the map has no such unit, or once it has left the game. The build checks a name written as a literal; <c>Placed.Units</c> lists every one.</summary>
        public static Unit? Named(string name)
        {
            return Of(Runtime.World.PlacedUnit(name));
        }

        /// <summary>The object of a game unit: made when the unit is first seen; null for null, for a unit the game has removed, and for one Moonwell has removed, whose handle still reads its type in that frame.</summary>
        public static Unit? Of(unit? handle)
        {
            if (handle == null)
            {
                return null;
            }

            var known = KnownUnits.Find(handle);
            if (known != null)
            {
                return known.RemovedByGame() ? null : known;
            }

            return KnownUnits.TakeIn(handle, null, false);
        }

        /// <summary>The handles a units-in-range read gives, reused by the read that finds it free; a read made while another is using it (from a filter, or from the OnCreated of a unit it takes in) makes its own.</summary>
        private static List<unit>? rangeHandles;

        /// <summary>The units whose origin is within a radius of a place, as the game finds them (GroupEnumUnitsInRange), as a new list; see the form that fills a list. Not for Local.For code.</summary>
        public static List<Unit> InRange(float x, float y, float radius, Func<Unit, bool>? where = null)
        {
            var results = new List<Unit>();
            InRange(x, y, radius, results, where);
            return results;
        }

        /// <summary>Clears the list and fills it with the units whose origin is within a radius of a place, as the game's own query finds them (GroupEnumUnitsInRange, asked of the game now), in the game's order; returns how many. A unit's size does not count, only its origin. Dead units that are not yet gone are in it, so test IsAlive for the living; a unit inside a transport, a Locust unit and a unit hidden with ShowUnit are not (seen; hidden 12-04). A unit killed exploded is still in it in the instant it dies. A unit the game has made that Moonwell has not met is taken in by the read, as Unit.Of does, so this is not for Local.For code; Moonwell's dummies, helper units and pooled units are left out. A negative radius finds nothing. The filter, when given, keeps the units it accepts. It asks the game at each call, which takes in no unit it does not find and is the cheaper read for a few calls (26 microseconds against 126 of a grid search, with 20 units around, seen); the guide says when to use the grid search instead.</summary>
        public static int InRange(float x, float y, float radius, List<Unit> results, Func<Unit, bool>? where = null)
        {
            results.Clear();
            if (radius < 0.0f)
            {
                return 0;
            }

            var handles = rangeHandles ?? new List<unit>();
            rangeHandles = null;
            try
            {
                Runtime.World.UnitsInRange(x, y, radius, handles);
                for (var i = 0; i < handles.Count; i++)
                {
                    var unit = Of(handles[i]);
                    if (unit != null && !unit.IsGone && (where == null || where(unit)))
                    {
                        results.Add(unit);
                    }
                }
            }
            finally
            {
                handles.Clear();
                rangeHandles = handles;
            }

            return results.Count;
        }

        /// <summary>The facing of a unit made without one, in degrees: the game's bj_UNIT_FACING.</summary>
        public const float DefaultFacing = 270.0f;

        /// <summary>
        /// Has the game load a unit type, so the first real unit of it does not stall the game as it is made: a unit of it is
        /// made at (0, 0) for Neutral Passive and removed in the same instant (the way a map preloads), and Moonwell takes none of it
        /// in, so no OnCreated or OnUnitCreated runs for it, none of its events reach the map, and an <c>Area</c> or the
        /// interactions never hear of it. Returns false when the game makes no unit of the type. A hero type is made for the
        /// neutral player the same way. Do it while the map loads, not in the middle of a fight. That a made-and-removed unit loads
        /// the type's model and abilities in a way that shortens the first real unit's creation is not checked in the game.
        /// </summary>
        public static bool Preload(int typeId)
        {
            return KnownUnits.Preload(typeId, Player.NeutralPassive.Handle);
        }

        /// <summary>Has the game load the unit type of a registered class, as <c>Preload(typeId)</c>.</summary>
        public static bool Preload<T>()
            where T : Unit
        {
            return Preload(ObjectTypes.IdOf<T>());
        }

        /// <summary>Creates a unit of a type for its owning player at a place, in a scope, which ends it when it ends, and with a facing (270 degrees without one). Throws a MoonwellException naming the id when the game makes no unit of the type.</summary>
        public static Unit Create(int typeId, Player owner, float x, float y, Scope scope, float facing = DefaultFacing)
        {
            var handle = UnitPool.Take(typeId, owner, x, y, facing);
            if (handle == null)
            {
                handle = Runtime.World.SpawnUnit(owner.Handle, typeId, x, y, facing);
                if (handle == null)
                {
                    throw new MoonwellException("Unit.Create: the game made no unit of type " + Names.IdText(typeId));
                }

                UnitPool.Made(typeId, handle);
            }

            Unit made;
            try
            {
                made = KnownUnits.TakeIn(handle, scope, true)!;
            }
            catch
            {
                // A class whose constructor throws leaves no unit in the game that nothing holds.
                Runtime.World.DeleteUnit(handle);
                throw;
            }
            if (made.Parent == null)
            {
                scope.Adopt(made);
            }

            return made;
        }

        /// <summary>Creates a unit of a registered class for its owning player at a place, in a scope, which ends it when it ends, and with a facing (270 degrees without one).</summary>
        public static T Create<T>(Player owner, float x, float y, Scope scope, float facing = DefaultFacing)
            where T : Unit
        {
            return (T)Create(ObjectTypes.IdOf<T>(), owner, x, y, scope, facing);
        }

        /// <summary>Summons a unit of a registered class for this unit's player at a place (decision 227): it has the summoned type, so dispels hurt it, and with seconds above 0 the game's timed life and its bar, which kills it when it runs out; its Summoner is this unit. It dies when the scope ends, and with diesWithSummoner when this unit dies or leaves the game. A limit above 0 keeps at most that many of the class from this unit: the oldest die. Runs OnSummon and OnUnitSummoned. Throws a MoonwellException when this unit has left the game.</summary>
        public T Summon<T>(float x, float y, float seconds, Scope scope, int limit = 0, bool diesWithSummoner = false, float facing = DefaultFacing)
            where T : Unit
        {
            return (T)Summoning.Make(this, ObjectTypes.IdOf<T>(), x, y, seconds, scope, limit, diesWithSummoner, facing);
        }

        /// <summary>Summons a unit of a type by id, as Summon of a class does.</summary>
        public Unit Summon(int typeId, float x, float y, float seconds, Scope scope, int limit = 0, bool diesWithSummoner = false, float facing = DefaultFacing)
        {
            return Summoning.Make(this, typeId, x, y, seconds, scope, limit, diesWithSummoner, facing);
        }

        /// <summary>The unit that summoned this one, by Summon or by the game's spell (a Water Elemental's Archmage, an illusion's maker); null for a unit nobody summoned. Kept after the summoner dies or leaves.</summary>
        [LocalSafe]
        public Unit? Summoner { get; internal set; }

        /// <summary>The living units this unit summoned, oldest first.</summary>
        [LocalSafe]
        public IReadOnlyList<Unit> Summons => Summoning.LivingOf(this);

        /// <summary>The unit's pet, any unit the map marks as one, summoned or not; null for none, as at first (J71). Its Master is then this unit, and no other's: it stops being its old master's pet. It is null again, with the reactions, once the pet dies or leaves the game; a master that dies keeps its pet. A set that changes it runs OnPetChanged and OnUnitPetChanged. Throws a MoonwellException for the unit itself, a dead or gone pet, and a master that has left the game. It does nothing in the game by itself.</summary>
        [LocalSafe]
        public Unit? Pet
        {
            get { return pet; }
            set { Pets.Set(this, value); }
        }

        /// <summary>The unit this one is the Pet of; null when none, and once this unit dies or either leaves the game.</summary>
        [LocalSafe]
        public Unit? Master { get; internal set; }

        /// <summary>The ability of the unit with an id: one object per id, made by the registered maker or as a plain Ability, in the unit's scope.</summary>
        public Ability AbilityOf(int abilityId)
        {
            if (abilities.TryGetValue(abilityId, out var known))
            {
                return known;
            }

            var maker = ObjectTypes.AbilityMaker(abilityId);
            var made = maker != null ? maker() : new Ability();
            made.Unit = this;
            made.Id = abilityId;
            Adopt(made);
            made.Mask = Hooks.MaskOf(made, Ability.AbilityHooks, out made.Mask2);
            Events.Need(made.Mask, made.Mask2);
            abilities[abilityId] = made;
            Events.AbilitiesListener?.Invoke(this);
            return made;
        }

        /// <summary>The abilities the unit has in the game now, not the ones its type starts with (a declared class's Abilities), as the objects AbilityOf gives, in the game's order: a new list each read, so a loop may add or remove abilities. Moonwell's own helper abilities are left out (a stat's bonus ability, a buff's carrier and game buff), and so are the game buffs a buff class of the map watches. A carried item's ability counts, as the game gives it to the unit; the abilities of the unit's type do too. Makes the object of an ability not asked for before, so it is not for Local.For code. An ability the unit loses or gains through a morph, or another change the game makes itself, is in the list at the next read, but no notice comes for it. Empty once the unit is gone.</summary>
        public IReadOnlyList<Ability> LiveAbilities
        {
            get
            {
                var found = new List<Ability>();
                if (IsGone)
                {
                    return found;
                }

                var ids = Runtime.World.AbilityIdsOf(Handle);
                for (var i = 0; i < ids.Count; i++)
                {
                    if (!ObjectTypes.IsHelperAbility(ids[i]))
                    {
                        found.Add(AbilityOf(ids[i]));
                    }
                }

                return found;
            }
        }

        /// <summary>The ability of the unit of a registered class: the object of that class.</summary>
        public T AbilityOf<T>()
            where T : Ability => (T)AbilityOf(ObjectTypes.IdOf<T>());

        /// <summary>Gives the unit an ability at level 1, made permanent so that a morph keeps it at its level (with permanent false it is not made permanent, and a morph takes it away, as the game's own UnitAddAbility does), and returns the unit's object of it. A hero skill given to a hero runs the learn reactions, as learning it does: the ability's OnLearned, the hero's OnSkillLearned and its components', then the map's OnHeroSkillLearned. A unit that has the ability already keeps it at its level, and nothing runs. Once the unit is gone, the object, and no call to the game.</summary>
        public Ability AddAbility(int abilityId, bool permanent = true)
        {
            var ability = AbilityOf(abilityId);
            if (IsGone || !Runtime.World.AddAbility(Handle, abilityId))
            {
                return ability;
            }

            if (permanent)
            {
                Runtime.World.MakeAbilityPermanent(Handle, abilityId);
            }

            ability.lastLevel = 1;
            Events.AbilitiesListener?.Invoke(this);
            var hero = this as Hero;
            if (hero != null && Runtime.World.IsHeroAbility(Handle, abilityId))
            {
                Inbound.Learned(hero, ability);
            }

            return ability;
        }

        /// <summary>Gives the unit an ability of a registered class, as AddAbility(id, permanent) does, and returns the object of that class.</summary>
        public T AddAbility<T>(bool permanent = true)
            where T : Ability => (T)AddAbility(ObjectTypes.IdOf<T>(), permanent);

        /// <summary>Takes an ability from the unit, one of its type's own too, and answers whether it had it. A cast of the ability that is running ends inside the call, as the game ends the spell. A hero skill taken from a hero runs the ability's OnLost after the removal, and gives no skill point back. The numbers set on it (LiveCooldown, LiveManaCost, LiveRange) go with it, as the game gives it back with its data's (seen 12-02). False, and no call to the game, once the unit is gone.</summary>
        public bool RemoveAbility(int abilityId)
        {
            if (IsGone)
            {
                return false;
            }

            var skill = this is Hero && Runtime.World.IsHeroAbility(Handle, abilityId);
            if (!Runtime.World.RemoveAbility(Handle, abilityId))
            {
                return false;
            }

            if (abilities.TryGetValue(abilityId, out var known))
            {
                known.lastLevel = 0;
                known.ForgetNumbers();
            }

            Events.AbilitiesListener?.Invoke(this);

            if (skill)
            {
                Inbound.Lost(AbilityOf(abilityId));
            }

            return true;
        }

        /// <summary>Takes an ability of a registered class from the unit, as RemoveAbility(id) does.</summary>
        public bool RemoveAbility<T>()
            where T : Ability => RemoveAbility(ObjectTypes.IdOf<T>());

        /// <summary>Whether the unit has an ability: its level is above 0. A carried item's ability counts, as the game gives it to the unit. False once the unit is gone.</summary>
        [LocalSafe]
        public bool HasAbility(int abilityId)
        {
            return !IsGone && Runtime.World.AbilityLevel(Handle, abilityId) > 0;
        }

        /// <summary>Whether the unit has an ability of a registered class, as HasAbility(id) says.</summary>
        [LocalSafe]
        public bool HasAbility<T>()
            where T : Ability => HasAbility(ObjectTypes.IdOf<T>());

        /// <summary>Ends the cooldown of every ability the unit has, and of its items' abilities, at once (UnitResetCooldown). The game leaves 0.01 s on an ability that was cooling (seen 11-21). Does nothing once the unit is gone.</summary>
        public void ResetCooldowns()
        {
            if (InGame())
            {
                Runtime.World.ResetCooldowns(Handle);
            }
        }

        /// <summary>Whether the unit has a game buff with this id now, as the game answers it (GetUnitAbilityLevel of the buff's id): <c>unit.HasGameBuff(ObjectTypes.FourCC("Bclf"))</c>. For a buff of the game's own, a spell's or an aura's, that no map class stands for. False once the unit is gone.</summary>
        [LocalSafe]
        public bool HasGameBuff(int buffId) => !IsGone && Runtime.World.AbilityLevel(Handle, buffId) > 0;

        /// <summary>Whether the unit could cast an ability now: it has it, the map has not disabled it (Ability.Disable), the ability's cooldown is over, and its mana is at least the ability's mana cost at its level, all read from the game. It does not ask whether the unit is stunned, silenced or paused, nor whether a target is in range. False once the game has removed the unit.</summary>
        [LocalSafe]
        public bool CanCast(int abilityId)
        {
            if (IsGone)
            {
                return false;
            }

            if (abilities.TryGetValue(abilityId, out var known) && known.disabled)
            {
                return false;
            }

            var level = Runtime.World.AbilityLevel(Handle, abilityId);
            return level > 0
                && Runtime.World.AbilityCooldownLeft(Handle, abilityId) <= 0.0f
                && Runtime.World.ManaOf(Handle) >= Runtime.World.AbilityManaCost(Handle, abilityId, level - 1);
        }

        /// <summary>
        /// Whether the unit can attack a target when ordered to, as the game decides it: one of its enabled weapons takes the
        /// target by its Targets Allowed (the kind the target is targeted as, vulnerable or not, a hero, a machine, a sapper or an
        /// ancient), read live from the game. An ordered attack takes a unit of any owner, the unit's own too, whatever the list
        /// names, and never a corpse. An ethereal unit attacks nothing; an ethereal target takes only a magic attack, and a unit
        /// immune to spells any but a magic one. False for a unit with no attack, for the unit itself (my call: the game was not
        /// asked), and once either unit is gone. It does not ask the range, whether the owner sees the target, nor a stun or a
        /// pause.
        /// </summary>
        [LocalSafe]
        public bool CanAttack(Unit target)
        {
            if (IsGone || target.IsGone || target == this || !Runtime.World.IsAlive(Handle) || Runtime.World.IsEthereal(Handle))
            {
                return false;
            }

            var ethereal = Runtime.World.IsEthereal(target.Handle);
            var immune = Runtime.World.IsMagicImmune(target.Handle);
            for (var weapon = 0; weapon < 2; weapon++)
            {
                if (!Runtime.World.AttackEnabledOf(Handle, weapon))
                {
                    continue;
                }

                var magic = Runtime.World.AttackTypeOf(Handle, weapon) == MagicAttackType;
                if ((magic ? !immune : !ethereal) && TargetLists.Allows(Runtime.World.AttackTargetsOf(Handle, weapon), this, target, true))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>JASS's ATTACK_TYPE_MAGIC, as the natives read a weapon's attack type (seen 10-20).</summary>
        private const int MagicAttackType = 4;

        /// <summary>Whether the unit could cast an ability of a registered class now, as CanCast(id) says: <c>if (unit.CanCast&lt;StormBolt&gt;())</c>.</summary>
        [LocalSafe]
        public bool CanCast<T>()
            where T : Ability => CanCast(ObjectTypes.IdOf<T>());

        /// <summary>Adds a flat amount to a stat while a scope holds it (decision 221), and returns the modifier, whose End takes it off sooner: Modify(Stat.Armor, 5, heldBy: Item.Carry). A holder that has ended adds nothing, reported in development builds. A group names what it stacks with: modifiers of one group on one stat of this unit stack by the stacking rule (with a group and no rule, Strongest: only the one farthest from no change counts, and when it ends the next does; Refresh: a new one ends the older ones; PerSource: as Refresh among those with the same source; Separate: all add up), and with no group all add up. A rule with no group is reported in development builds and ignored.</summary>
        public Modifier Modify(Stat stat, float amount, Scope heldBy, object? group = null, Stacking? stacking = null, Unit? source = null) => Stats.Add(stat, amount, 0.0f, 1.0f, 0.0f, heldBy, group, stacking, source, "Unit.Modify");

        /// <summary>Adds percents, multipliers and a late flat amount to a stat while a scope holds it (decision 385), and returns the modifier: Modify(Stat.Damage, percent: 20, heldBy: this). The stages are (base + flat) * (1 + the percents added up / 100) * each multiplier + the late flats added up, held to the stat's least and most. Group, stacking and source are as for the flat Modify.</summary>
        public Modifier Modify(Stat stat, Scope heldBy, float percent = 0.0f, float times = 1.0f, float late = 0.0f, object? group = null, Stacking? stacking = null, Unit? source = null) => Stats.Add(stat, 0.0f, percent, times, late, heldBy, group, stacking, source, "Unit.Modify");

        /// <summary>A stat's value now, by the four stages and held to the stat's limits. A game stat Moonwell owns (a base was set for the unit or its type) is Moonwell's total. Another game stat reads what the game shows, less what its items and the game's own bonuses add to damage and attack speed: its percents cover the base as it was at the stat's last change, so what the game added since (strength's life) adds unscaled until the stat next changes; a hero's level-up works it out again; 0 once the unit is gone. Reading makes nothing: a unit that never had a stat set keeps no sheet of them and nothing is made for the read, so it may be done inside Local.For.</summary>
        [LocalSafe]
        public float Get(Stat stat) => stats != null ? stats.Get(stat) : StatSheet.BareGet(this, stat);

        /// <summary>A stat's base, with what its From and Formula give: the unit's own (SetBase), else its type's (Stat.SetBase) by the class it came in as, else the stat's own base. For a game stat nobody set a base for, the game's number less Moonwell's part, read live; once a base is set, Moonwell owns the stat and the base is that number.</summary>
        [LocalSafe]
        public float GetBase(Stat stat) => stats != null ? stats.GetBase(stat) : StatSheet.BareGetBase(this, stat);

        /// <summary>The total less the base: what the modifiers add, as a card's "bonus armor". A game stat's is Moonwell's part.</summary>
        [LocalSafe]
        public float GetBonus(Stat stat) => stats != null ? stats.Get(stat) - stats.GetBase(stat) : StatSheet.BareGet(this, stat) - StatSheet.BareGetBase(this, stat);

        /// <summary>Sets the base of a stat on this unit, which the modifiers then work on. For a game stat, Moonwell owns that stat on this unit from then on: the base is Moonwell's number, the total by the four stages goes to the game (most life and mana, move speed, regeneration and attributes as the unit's own number; armor as its own base armor and damage as its own base damage, the dice kept, with the green bonus for the rest; attack speed as the green bonus), and Get is Moonwell's total. What a game item's own ability adds still shows in the game on top and is not in Get. A hero's level-up puts it again, so what the level added is overwritten.</summary>
        public void SetBase(Stat stat, float value) => Stats.SetBase(stat, value, "Unit.SetBase");

        /// <summary>Adds an amount to the base: a set of the base plus the amount, for a tome or a level. For a game stat nobody set a base for, it starts from the game's present base (less Moonwell's part), and Moonwell owns the stat from then on (see SetBase).</summary>
        public void AddBase(Stat stat, float amount) => Stats.AddBase(stat, amount, "Unit.AddBase");

        /// <summary>
        /// One step on the stat's base, rounded at once: (base + amount) x (1 + percent / 100) x times, a whole number for the most life and mana, the attributes and the damage (the game keeps them whole), and never below 1 for the most life. Two steps of times 0.8 and then 1.12 on 101 give 81 and then 91, where two modifiers
        /// round once at the end and give 90. The step is made once, on the number the unit has now: it is not held and has no scope, and the stat's modifiers stay and work on the new base, so a later upgrade sits on it. What From and Formula add is not stepped.
        /// For a game stat Moonwell owns, the step is its new base; for another, the game's own number moves by the step, and what a level or an item added stays. A game stat that is not a whole number in the game (armor, speeds, regeneration, range) is refused: use SetBase or AddBase.
        /// Keeping says what the unit's life (for the most life) or mana (for the most mana) does, by default staying at the same percent; it does nothing for another stat. A map's own stat is stepped on its base and rounded when it is whole.
        /// </summary>
        public void Step(Stat stat, float amount = 0.0f, float percent = 0.0f, float times = 1.0f, Keeping keeping = Keeping.Percent) => Stats.Step(stat, amount, percent, times, keeping, "Unit.Step");

        /// <summary>Sets the least a stat's total can be on this unit, in place of the stat's own (0 for the game's stats): null for no least, so the total may go below 0, as a building's mana regeneration or an armor. Other stats and other units keep the stat's own. It is not saved (a StatSet keeps bases). ResetLeast takes it off.</summary>
        public void SetLeast(Stat stat, float? least) => Stats.SetLeast(stat, least);

        /// <summary>Takes off the least set for this unit with SetLeast, so the stat's own holds again.</summary>
        public void ResetLeast(Stat stat) => Stats.ResetLeast(stat);

        /// <summary>The modifiers on a stat, a copy in the order they were made, so a loop may end them. Those a stacking rule leaves out are in it; Counts says which.</summary>
        [LocalSafe]
        public IReadOnlyList<Modifier> Modifiers(Stat stat) => stats != null ? stats.Modifiers(stat) : StatSheet.NoModifiers;

        internal StatSheet? stats;

        internal StatSheet Stats => stats ??= new StatSheet(this);

        /// <summary>Adds a component to the unit, and returns it; held by a scope, it also ends when that scope ends (decision 164).</summary>
        public T Add<T>(T component, Scope? heldBy = null)
            where T : UnitComponent => AddComponent(component, heldBy);

        /// <summary>Applies a buff to the unit and returns the buff now on it: a buff of its class already there is refreshed, as its stacking says (it takes the given buff's duration and the source, and keeps its other values and what it has counted), and the given buff is dropped; otherwise the given buff is added and started. A buff that is on a unit already (one that applies itself again in OnExpire) or has ended is left as it is, and the error is reported, in every build. Held by a scope, the buff also ends when its last holder has ended, and an apply from another holder joins it as its stacking says (decision 164); an apply with no holder keeps it on after its holders let go.</summary>
        public T Apply<T>(T buff, Unit? source = null, Scope? heldBy = null)
            where T : Buff
        {
            Dev.Check(buff.Duration >= 0.0f && buff.Tick >= 0.0f, "Unit.Apply: Duration and Tick must be 0 or more");
            if (SpellBuffs.Watches(ObjectTypes.BuffIdOf(buff)))
            {
                Errors.Refuse("Unit.Apply", Names.NameOf(buff) + " is a buff a spell lists, which the game puts on and Moonwell watches for (decision 154), so it is not applied");
                return buff;
            }

            if (heldBy != null && (heldBy.HasEnded || heldBy.childrenEnded))
            {
                // AddComponent reports it and ends the given buff, adding nothing.
                return AddComponent(buff, heldBy);
            }

            // An ended buff, or one on another unit, is reported and left as it is, also where it would refresh one on this unit. One on this unit that applies itself again refreshes itself.
            if ((buff.HasEnded || (buff.actor != null && buff.actor != this)) && Refuses(buff, "Apply"))
            {
                return buff;
            }

            var existing = StackedWith(buff, source);
            if (existing != null && existing.Stacking == Stacking.Strongest)
            {
                existing.Offer(buff, source, heldBy);
                return (T)existing;
            }

            if (existing != null)
            {
                // The holder holds it before OnApply runs, so a holder that ends there leaves it held by this one.
                var timed = existing.expiry != null && !existing.expiry.HasEnded;
                if (heldBy == null)
                {
                    existing.unheld = true;
                }
                else
                {
                    existing.HoldBy(heldBy);
                }

                existing.Refresh(buff, source);

                // A held refresh that ends the duration of an apply with no holder leaves only its holders to keep it on.
                if (heldBy != null && timed && existing.Duration <= 0.0f)
                {
                    existing.unheld = false;
                }

                return (T)existing;
            }

            // A buff on a unit already (one that applies itself again) or one that has ended is reported and left as it is.
            if (Refuses(buff, "Apply"))
            {
                return buff;
            }

            buff.Source = source;
            if (buff.Stacking == Stacking.Strongest)
            {
                // A strongest buff keeps each apply's holder with its strength, which Begin takes.
                AddComponent(buff);
                if (!buff.HasEnded)
                {
                    buff.Begin(heldBy);
                }

                return buff;
            }

            buff.unheld = heldBy == null;
            AddComponent(buff, heldBy);
            if (!buff.HasEnded)
            {
                buff.Begin();
            }

            return buff;
        }

        /// <summary>The buff on the unit that a new apply stacks with, or null: the first of its class for Refresh and Strongest, the first of its class from the same source for PerSource, none for Separate.</summary>
        private Buff? StackedWith(Buff buff, Unit? source)
        {
            if (buff.Stacking == Stacking.Separate)
            {
                return null;
            }

            var found = GetAll<Buff>();
            var key = Names.ClassOf(buff);
            for (var i = 0; i < found.Count; i++)
            {
                var other = found[i];
                if (other.HasEnded || Names.ClassOf(other) != key)
                {
                    continue;
                }

                if (buff.Stacking == Stacking.Refresh || buff.Stacking == Stacking.Strongest || other.Source == source)
                {
                    return other;
                }
            }

            return null;
        }

        /// <summary>
        /// Puts a unit of another type in this unit's place, as Blizzard.j's ReplaceUnitBJ does: a new unit of the type is made
        /// for the same owner, at the same place and facing, in the scope, after this unit is hidden so the game does not push the new
        /// one aside (it stood at 368,528 instead of 300,600 when this one was still shown, seen 12-11); its life and mana are set by <paramref name="state"/>;
        /// a mine's gold goes across; when both are heroes the experience goes across (no effect) and the items are dropped by this
        /// hero and picked up by the new one in slot order; and this unit is removed. Returns the new unit, which is also the one
        /// <c>OnUnitCreated</c> runs for; null when this unit is already gone. When the new unit cannot be made, the exception of
        /// <c>Create</c> reaches the caller and this unit is left as it was, shown or hidden. Nothing else is kept: the game's own answer for a
        /// non-hero replaced by a hero was its life percentage only, with abilities, items, damage, armor and move speed those of
        /// the new type (seen 12-06). The blighted gold mine's special case of ReplaceUnitBJ ('ugol') is not made, and a hidden
        /// unit is removed as any other (the BJ kills it first): neither is checked in the game.
        /// </summary>
        public Unit? Replace(int typeId, Scope scope, ReplaceState state = ReplaceState.Relative)
        {
            if (IsGone)
            {
                return null;
            }

            var life = Life;
            var mostLife = MaxLife;
            var mana = Mana;
            var mostMana = MaxMana;
            var x = X;
            var y = Y;
            var facing = Facing;
            var owner = Owner;
            var wasHidden = IsHidden;
            if (InGame())
            {
                // As ReplaceUnitBJ: hidden first, so the new unit is not pushed aside by this one (seen 12-11).
                Runtime.World.SetUnitShown(Handle, false);
            }

            Unit made;
            try
            {
                made = Create(typeId, owner, x, y, scope, facing);
            }
            catch
            {
                // The game made no unit, which is nil from CreateUnit for a type it cannot make: this one stays, shown or hidden as it was.
                if (InGame())
                {
                    Runtime.World.SetUnitShown(Handle, !wasHidden);
                }

                throw;
            }

            if (state == ReplaceState.Relative)
            {
                if (mostLife > 0.0f)
                {
                    made.Life = life / mostLife * made.MaxLife;
                }

                if (mostMana > 0.0f && made.MaxMana > 0.0f)
                {
                    made.Mana = mana / mostMana * made.MaxMana;
                }
            }
            else if (state == ReplaceState.Absolute)
            {
                made.Life = life;
                if (made.MaxMana > 0.0f)
                {
                    made.Mana = mana;
                }
            }
            else if (state == ReplaceState.Maximum)
            {
                made.Life = made.MaxLife;
                made.Mana = made.MaxMana;
            }

            var gold = Resources;
            if (gold > 0)
            {
                made.Resources = gold;
            }

            if (this is Hero oldHero && made is Hero newHero)
            {
                newHero.AddExperience(oldHero.Experience, false);
                var slots = InventorySize;
                for (var slot = 0; slot < slots; slot++)
                {
                    var carried = ItemIn(slot);
                    if (carried != null)
                    {
                        Drop(carried);
                        made.Give(carried);
                    }
                }
            }

            Remove();
            return made;
        }

        /// <summary>Puts a unit of a registered class in this unit's place, as <c>Replace(typeId, scope, state)</c> does.</summary>
        public T? Replace<T>(Scope scope, ReplaceState state = ReplaceState.Relative)
            where T : Unit
        {
            return (T?)Replace(ObjectTypes.IdOf<T>(), scope, state);
        }

        /// <summary>Removes the unit from the game: it ends, which runs its OnLeave. Does nothing on a default object, which is not in the game.</summary>
        public void Remove()
        {
            if (Handle != null)
            {
                End();
            }
        }

        /// <summary>Runs once, when the unit comes into the game, after its starting components are added.</summary>
        protected virtual void OnCreated()
        {
        }

        /// <summary>Runs when the unit leaves the game, before its components end; HasEnded is still false here. It runs once for each OnCreated: one made in a scope that had already ended, which ends at once, runs neither.</summary>
        protected virtual void OnLeave()
        {
        }

        /// <summary>Runs OnCreated; Units calls it, since a map overrides the hook as protected.</summary>
        internal void CallEnter()
        {
            OnCreated();
        }

        /// <summary>Runs when the unit picks up an item, before the unit's components see it.</summary>
        /// <param name="pickedItem">The item the unit picked up.</param>
        public virtual void OnItemPickedUp(Item pickedItem)
        {
        }

        /// <summary>Runs when the unit drops an item, before the unit's components see it; for the items a dying unit drops, before its OnDeath (see Drop).</summary>
        /// <param name="droppedItem">The item the unit dropped.</param>
        public virtual void OnItemDropped(Item droppedItem)
        {
        }

        /// <summary>Runs when the unit takes damage, before the unit's components see it.</summary>
        public virtual void OnDamaged(Damage damage)
        {
        }

        /// <summary>Runs when the unit deals damage, before the unit's components see it.</summary>
        public virtual void OnDealtDamage(Damage damage)
        {
        }

        /// <summary>Runs when the unit dies, before the unit's components see it; the killer is null when no unit killed it. Death is not an end: the unit lasts until its corpse goes, which can be at any time (it decays, explodes or is raised), so a timer made here with After is the unit's and ends with the corpse; a respawn timer is made on the game: Game.Instance.After(30f, Respawn).</summary>
        /// <param name="killerUnit">The unit whose damage killed it; null when no unit did: Kill() or Life set to 0 from code, timed life running out, or its own damage (seen 10-21).</param>
        public virtual void OnDeath(Unit? killerUnit)
        {
        }

        /// <summary>Runs when the unit kills another, before the unit's components see it.</summary>
        /// <param name="killedUnit">The unit it killed.</param>
        public virtual void OnKill(Unit killedUnit)
        {
        }

        /// <summary>Runs when a spell of the unit takes effect (the game's effect event, not the start of the cast), after the cast's ability has seen it and before the unit's components see it.</summary>
        public virtual void OnCast(Cast cast)
        {
        }

        /// <summary>
        /// Runs when the unit is given an order, by a player or by code (inside the call), before the order is carried out and
        /// before the unit's components hear it. <c>order.Cancel()</c> refuses it; an order given here replaces it. The game's own
        /// orders (the stunned order, the order a stun's end gives back, undefend from a unit that dies, is removed or is paused) and Moonwell's own refusing orders run nothing.
        /// </summary>
        public virtual void OnOrdered(Order order)
        {
        }

        /// <summary>Runs when this unit summons another, by Summon or by the game's spell, before its components see it; the summon's Summoner is already this unit. A summon whose scope had ended, which dies at once, runs none.</summary>
        /// <param name="summonedUnit">The unit summoned.</param>
        public virtual void OnSummon(Unit summonedUnit)
        {
        }

        /// <summary>Runs when this unit's Pet changes, by code or as the pet died or left the game, before its components see it; Pet already reads the new one. Not for a master that has left the game itself.</summary>
        /// <param name="before">Its pet until the change, which may be dead or gone; null when it had none.</param>
        public virtual void OnPetChanged(Unit? before)
        {
        }

        /// <summary>Runs when this unit starts an attack (the game's attacked event, before the damage), before its components and the map's components see it. Not for the unit attacked: that is OnAttacked.</summary>
        /// <param name="target">The unit it attacks.</param>
        public virtual void OnAttacking(Unit target)
        {
        }

        /// <summary>Runs when another unit starts an attack on this one (the game's attacked event, before the damage), after the attacker's own reactions and before this unit's components and the map's components see it.</summary>
        /// <param name="attacker">The unit that attacks it.</param>
        public virtual void OnAttacked(Unit attacker)
        {
        }

        /// <summary>Runs when this unit uses an item (the game's use-item event), before its components and the map's components see it. A powerup the game uses up on pick-up is a pick-up, not a use.</summary>
        /// <param name="item">The item used.</param>
        public virtual void OnItemUsed(Item item)
        {
        }

        /// <summary>Runs when this unit starts to cast a spell (the game's channel event, before its mana, cooldown and effect), after the ability's own OnCasting and before its components and the map's components see it. It runs for every ability, with or without a class, but not for a cast the ability's OnCasting refuses, and not for a dummy's. The cast's Ended says how it ends; OnCast is when it takes effect.</summary>
        /// <param name="cast">The cast that starts.</param>
        public virtual void OnCasting(Cast cast)
        {
        }

        /// <summary>Runs when a cast of this unit ends (the game's end-of-cast event), after the ability's own end and before its components and the map's components see it. It runs for every ability, with or without a class, also for a cast the ability's OnCasting refused, and not for a dummy's. The cast's TookEffect and RanToEnd say how it went; it has not ended yet, so what is made on it can still be read.</summary>
        /// <param name="cast">The cast that ends.</param>
        public virtual void OnCastEnded(Cast cast)
        {
        }

        /// <summary>Runs when this unit changes hands (given away with Owner or SetOwner, charmed, possessed), inside the change and before its components and the map's components see it; Owner already reads the new player. Not when it is given to the player that has it.</summary>
        /// <param name="previous">The player that had it until the change.</param>
        public virtual void OnOwnerChanged(Player previous)
        {
        }

        /// <summary>Runs when this building starts a research, inside the order that starts it, before its components see it (decision 213).</summary>
        /// <param name="upgrade">The upgrade researched: its class's object, or a plain Upgrade of its id.</param>
        public virtual void OnResearchStarted(Upgrade upgrade)
        {
        }

        /// <summary>Runs when this building's research is cancelled, before its components see it.</summary>
        /// <param name="upgrade">The upgrade whose research was cancelled.</param>
        public virtual void OnResearchCancelled(Upgrade upgrade)
        {
        }

        /// <summary>Runs when this building's research finishes, after the upgrade's OnResearched for the new level, before its components see it.</summary>
        /// <param name="upgrade">The upgrade researched.</param>
        public virtual void OnResearchFinished(Upgrade upgrade)
        {
        }

        /// <summary>Runs when this building's construction starts, as its builder lays it down, before its components and the map's components see it (J55). The building has come into the game: its OnCreated has run.</summary>
        public virtual void OnConstructionStarted()
        {
        }

        /// <summary>Runs when this building's construction is cancelled, before its components and the map's components see it; the game removes the building right after.</summary>
        public virtual void OnConstructionCancelled()
        {
        }

        /// <summary>Runs when this building's construction finishes, before its components and the map's components see it. An upgrade (a Town Hall to a Keep) is not a construction and runs none of these; see OnUpgradeFinished.</summary>
        public virtual void OnConstructionFinished()
        {
        }

        /// <summary>Runs when this building starts an upgrade of its own (a Town Hall to a Keep), before its components and the map's components see it. The building still has its old type id.</summary>
        public virtual void OnUpgradeStarted()
        {
        }

        /// <summary>Runs when this building's upgrade is cancelled, before its components and the map's components see it. The building has kept its type id. A building destroyed during its upgrade runs nothing here.</summary>
        public virtual void OnUpgradeCancelled()
        {
        }

        /// <summary>Runs when this building's upgrade finishes, before its components and the map's components see it. It runs on this same object, of the class the building came in as, with TypeId already the new type: a map class for the new type is not made or swapped in, and Default stays the first type's.</summary>
        /// <param name="previousTypeId">The type id the building had before the upgrade: the one it had when Moonwell saw the upgrade start, else the last one Moonwell read; 0 when it knows none (a building it first met at its finish).</param>
        public virtual void OnUpgradeFinished(int previousTypeId)
        {
        }

        /// <summary>Runs when this building finishes training a unit, before its components see it; the trained unit has come into the game (its OnCreated and the map's OnUnitCreated have run).</summary>
        /// <param name="trainedUnit">The unit trained.</param>
        public virtual void OnTrained(Unit trainedUnit)
        {
        }

        /// <summary>Runs when a worker brings gold or lumber in to this building, as the game adds it to the player's gathered gold or lumber, before its components and the map's components see it (J109). The game has no delivery event: Moonwell reads one from the player's gathered gold and lumber and the order back to harvest that the game gives the worker in the same instant (probe, 11-28).</summary>
        /// <param name="worker">The worker that brought it.</param>
        /// <param name="gold">The gold brought in; 0 for lumber.</param>
        /// <param name="lumber">The lumber brought in; 0 for gold.</param>
        public virtual void OnDelivered(Unit worker, int gold, int lumber)
        {
        }

        /// <summary>Runs when this shop sells an item, to a player's click or to IssueNeutralImmediateOrder: inside the game's sale, with the gold and lumber already taken and before the buyer's pick-up, so the item has no owner yet (seen 11-08). Before its components see it (decision 214).</summary>
        /// <param name="item">The item sold.</param>
        /// <param name="buyer">The unit that receives it.</param>
        public virtual void OnItemSold(Item item, Unit buyer)
        {
        }

        /// <summary>Runs when a unit sells an item to this shop: before the seller's drop, and before its gold comes; the game removes the item soon after (seen 11-08). Before its components see it.</summary>
        /// <param name="item">The item sold to the shop.</param>
        /// <param name="seller">The unit that sold it.</param>
        public virtual void OnItemPawned(Item item, Unit seller)
        {
        }

        /// <summary>Runs when this shop sells a unit, as a mercenary camp does, on the game's sale event; how it falls among the new unit's other events is not measured. Before its components see it.</summary>
        /// <param name="soldUnit">The unit sold.</param>
        /// <param name="buyer">The unit that bought it.</param>
        public virtual void OnUnitSold(Unit soldUnit, Unit buyer)
        {
        }

        /// <summary>
        /// Runs when the total of one of the unit's own stats changes, after the game has the new number, before its components and the game's and its player's components see it: its modifiers, its base, or a stat it reads
        /// (From, Formula, CappedBy). It runs once for each change of the total, with before the old total, and not when the total did not change (a modifier a stacking rule leaves out, a value a limit holds). A stat it
        /// reads that changes is announced after this one. It may change stats; a chain of more than 16 nested changes in one instant is reported once and the innermost is not announced (the game drops deeper chains silently). A change the game makes on its own
        /// (a tome, an item's bonus) is seen at the hero's next level-up or the stat's next change; setting a type's base or a stat's Least or Most announces nothing.
        /// </summary>
        /// <param name="stat">The stat whose total changed.</param>
        /// <param name="before">Its total before the change.</param>
        public virtual void OnStatChanged(Stat stat, float before)
        {
        }

        /// <summary>Runs when the unit puts an item into its 3.0 equipment slots, after the item's OnEquipped, before its components see it (decision 215).</summary>
        /// <param name="equippedItem">The item equipped.</param>
        public virtual void OnItemEquipped(Item equippedItem)
        {
        }

        /// <summary>Runs when an item the unit had equipped leaves its equipment slots, after the item's OnUnequipped, before its components see it.</summary>
        /// <param name="unequippedItem">The item unequipped.</param>
        public virtual void OnItemUnequipped(Item unequippedItem)
        {
        }

        /// <summary>Puts an item into the unit's 3.0 equipment slots (UnitEquipItem), from the ground, its six slots or its bag, and answers whether it is equipped. The game fires a pick-up, after a drop when the item was held, so OnPickedUp and then OnEquipped run inside this call (seen 11-08). An item whose slots are full (a third ring) goes to the bag: false. False, and no call, for a unit without the equipment slots (AEqu), and once the unit or the item is gone.</summary>
        public bool Equip(Item item)
        {
            if (IsGone || item.IsGone || BagSizeOrZero() == 0)
            {
                return false;
            }

            Runtime.World.EquipItem(Handle, item.Handle);
            return !item.IsGone && item.InEquipmentSlots();
        }

        /// <summary>Takes an item out of the unit's equipment slots into its bag (UnitUnequipItem): a drop, then a pick-up into the bag, so OnDropped, OnUnequipped and OnPickedUp run inside this call (seen 11-08). Does nothing for an item not equipped, and once the unit or the item is gone.</summary>
        public void Unequip(Item item)
        {
            if (!IsGone && !item.IsGone && item.InEquipmentSlots())
            {
                Runtime.World.UnequipItem(Handle, item.Handle);
            }
        }

        /// <summary>The items in the unit's 3.0 equipment slots, in slot order (head, chest, gloves, boots, two rings, primary, offhand, trinket; seen 11-08): a new list each read, empty for a unit without them and once the unit is gone. Not for Local.For code: an item Moonwell has not seen is taken in, which must happen on every machine.</summary>
        public List<Item> Equipped
        {
            get
            {
                var list = new List<Item>();
                for (var slot = 0; slot < EquipmentSlots && !IsGone; slot++)
                {
                    var item = Item.Of(Runtime.World.ItemInEquipmentSlot(Handle, slot));
                    if (item != null)
                    {
                        list.Add(item);
                    }
                }

                return list;
            }
        }

        /// <summary>The items in the unit's 3.0 bag, in slot order: a new list each read, empty for a unit without one and once the unit is gone. An item's abilities do nothing from the bag (seen 11-03). Not for Local.For code, as Equipped.</summary>
        public List<Item> Bag
        {
            get
            {
                var list = new List<Item>();
                var size = BagSizeOrZero();
                for (var slot = 0; slot < size; slot++)
                {
                    var item = Item.Of(Runtime.World.ItemInBagSlot(Handle, slot));
                    if (item != null)
                    {
                        list.Add(item);
                    }
                }

                return list;
            }
        }

        /// <summary>The 3.0 equipment slots a unit with them has (seen 11-08).</summary>
        private const int EquipmentSlots = 9;

        /// <summary>The size of the unit's 3.0 bag: 30 with AIni (seen 11-08), 0 without one or once the unit is gone.</summary>
        private int BagSizeOrZero()
        {
            return IsGone ? 0 : Runtime.World.BagSizeOf(Handle);
        }

        /// <summary>
        /// Puts an item class on sale in this shop, with a stock count and a most (AddItemToStock), or changes the count of one put
        /// on sale so. The game sells it only from a shop with Sell Items (Asid, as the Marketplace has; a development build reports
        /// one without), and never changes a good of the shop's own data (seen 11-08). A neutral passive shop takes a good sold
        /// out of its stock (Blizzard.j's RemovePurchasedItem, which every map runs), so it does not restock. Does nothing once
        /// the shop is gone.
        /// </summary>
        public void AddStock<T>(int count, int max) where T : Item
        {
            if (IsGone)
            {
                return;
            }

            if (Runtime.World.AbilityLevel(Handle, ObjectTypes.FourCC("Asid")) == 0)
            {
                Dev.Report(Names.NameOf(this) + ".AddStock", "the shop has no Sell Items (Asid), so the game sells nothing added to it");
            }

            Runtime.World.AddStock(Handle, ObjectTypes.IdOf<T>(), count, max);
        }

        /// <summary>Takes an item class put on sale with AddStock off sale in this shop (RemoveItemFromStock); a good of the shop's own data stays. Does nothing once the shop is gone.</summary>
        public void RemoveStock<T>() where T : Item
        {
            if (!IsGone)
            {
                Runtime.World.RemoveStock(Handle, ObjectTypes.IdOf<T>());
            }
        }

        /// <summary>
        /// Has this shop sell an item class to a player, as a click on the shop's button does (IssueNeutralImmediateOrderById), and
        /// returns the game's answer: true when the game took the order, false when it did not (nothing is paid then, and no sale
        /// event runs). The game needs a unit of the player's, with room for the item, beside the shop (taken at 300, refused at 350;
        /// with several near, where they stand decides which one, not their distance or the order they were made, seen 12-05; none other when its slots are full: the sale is refused, seen 12-04), the gold and lumber it costs, the good on sale (one of the shop's data or put on sale by AddStock) with some in
        /// stock, past its stock start delay (counted from the start of the game), and the shop not in its first 2 s. The sale
        /// runs inside the call: the gold and lumber are taken, <see cref="OnItemSold"/> runs, then the buyer picks the item up (seen
        /// 11-08, 11-30). False once the shop is gone.
        /// </summary>
        /// <param name="buyer">The player who buys and pays.</param>
        public bool Sell<T>(Player buyer) where T : Item
        {
            return Sell(ObjectTypes.IdOf<T>(), buyer);
        }

        /// <summary>Has this shop sell a unit class, a mercenary, to a player, as <c>Sell&lt;T&gt;</c> does for an item; the shop must list the unit in its Units Sold (a unit put on sale by code is sold by nobody, seen 11-08). It costs what the unit does (seen 11-08 for a hired mercenary: the cost, then the sale event); it takes its food at once, a hire past the food cap is refused with nothing paid, and it stands beside the shop (seen 12-04). OnUnitSold runs, with the unit made. False once the shop is gone.</summary>
        /// <param name="buyer">The player who buys and pays.</param>
        public bool SellUnit<T>(Player buyer) where T : Unit
        {
            return Sell(ObjectTypes.IdOf<T>(), buyer);
        }

        /// <summary>Has this shop sell the good of a type to a player, by its id, for an object known only from data, an item or a unit; as <c>Sell&lt;T&gt;</c>.</summary>
        /// <param name="typeId">The type id of the item or unit.</param>
        /// <param name="buyer">The player who buys and pays.</param>
        public bool Sell(int typeId, Player buyer)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.BuyFrom(buyer.Handle, Handle, typeId);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Runs when a player selects the unit, before the unit's components see it: a click, a drag, a control group or code, as the game's event says, so a click on a unit already selected runs it again. It comes a moment after Select (0.1 to 0.2 s in single player, the network's delay online), and Selection already holds the unit. A unit the game drops from a selection with no event (it dies, is removed, hidden, gets Locust or changes hands) runs no OnDeselected (decision 203).</summary>
        /// <param name="selectingPlayer">The player who selected it.</param>
        public virtual void OnSelected(Player selectingPlayer)
        {
        }

        /// <summary>Runs when a player deselects the unit, before the unit's components see it; Selection no longer holds it. A click on another unit, a drag or a control group deselects every unit first, even one selected again in the same instant.</summary>
        /// <param name="deselectingPlayer">The player who deselected it.</param>
        public virtual void OnDeselected(Player deselectingPlayer)
        {
        }

        /// <summary>Runs when the unit is loaded into a transport, before the unit's components see it, then the transport's OnCargoLoaded. The unit's place reads where it was loaded until it comes out (seen 11-08).</summary>
        /// <param name="carryingTransport">The transport it is in.</param>
        public virtual void OnLoaded(Unit carryingTransport)
        {
        }

        /// <summary>Runs when the unit comes out of its transport, before the unit's components see it: unloaded, or let out because the transport died or was removed (the game puts it down alive where the transport was; seen 11-08). For a transport Moonwell removes (Remove(), or its scope ending) it runs as the transport begins to end, before its OnLeave, while the game still has the unit aboard: the game puts it down just after (seen 11-09). A unit that dies or leaves the game inside runs none.</summary>
        /// <param name="carryingTransport">The transport it was in.</param>
        public virtual void OnUnloaded(Unit carryingTransport)
        {
        }

        /// <summary>Runs when a unit is loaded into this transport, after the unit and its components saw it, before this unit's components see it.</summary>
        /// <param name="loadedUnit">The unit loaded.</param>
        public virtual void OnCargoLoaded(Unit loadedUnit)
        {
        }

        /// <summary>Runs when a unit comes out of this transport, after the unit and its components saw it, before this unit's components see it; Cargo no longer holds it.</summary>
        /// <param name="unloadedUnit">The unit that came out.</param>
        public virtual void OnCargoUnloaded(Unit unloadedUnit)
        {
        }

        /// <summary>Tells the interactions package, if there is one; runs OnLeave; the components then end, and the unit leaves the game. One that never came in, as one made in a scope that had ended, runs neither, as it ran no OnCreated.</summary>
        protected sealed override void OnEnd()
        {
            if (!entered)
            {
                return;
            }

            if (cargo != null && cargo.Count > 0 && !IsGone)
            {
                Inbound.DropCargo(this);
            }

            Hooks.CallEnding(this);
            try
            {
                OnLeave();
            }
            catch (Exception error)
            {
                Errors.Report(this, ".OnLeave", error);
            }

            if (Events.Wants2(Hook2.OnUnitRemoved))
            {
                KnownUnits.RunRemoved(this);
            }
        }

        /// <summary>Ends the unit's effects, texts, sounds, lightning and minimap icons, removes the unit from the game unless the game has already, and forgets it.</summary>
        internal override void Finish()
        {
            Summoning.SummonerEnds(this);
            if (attached != null)
            {
                var ending = new List<Scoped>(attached);
                for (var i = 0; i < ending.Count; i++)
                {
                    ending[i].End();
                }
            }

            var kept = false;
            if (!IsGone)
            {
                kept = UnitPool.Keep(this);
                if (!kept)
                {
                    Runtime.World.DeleteUnit(Handle);
                }

                IsGone = true;
            }

            Pets.Left(this);
            if (transport != null || cargo != null)
            {
                Inbound.TransportLeft(this);
            }

            KnownUnits.Forget(this, kept);
        }
    }
}
