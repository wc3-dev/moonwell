using System;
using System.Collections.Generic;

namespace Moonwell
{
    public partial class Unit
    {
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
            var given = handle;
            if (handle == null)
            {
                handle = Runtime.World.SpawnUnit(owner.Handle, typeId, x, y, facing);
                if (handle == null)
                {
                    throw new MoonwellException("Unit.Create: the game made no unit of type " + Names.IdText(typeId));
                }

                UnitPool.Made(typeId, handle);
            }

            Unit? taken;
            var outer = UnitPool.GivingOut;
            try
            {
                UnitPool.GivingOut = given;
                taken = KnownUnits.TakeIn(handle, scope, true);
            }
            catch
            {
                // A class whose constructor throws leaves no unit in the game that nothing holds.
                Runtime.World.DeleteUnit(handle);
                throw;
            }
            finally
            {
                // What was there before: a unit made inside this one's OnCreated must not clear it.
                UnitPool.GivingOut = outer;
            }

            if (taken == null)
            {
                // A type Moonwell never takes in (a dummy, a package's helper): the unit the game made is removed.
                Runtime.World.DeleteUnit(handle);
                throw new MoonwellException("Unit.Create: " + Names.IdText(typeId) + " is a type Moonwell never takes in (a dummy or a helper of a package), so no unit of it is made");
            }

            var made = taken;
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
