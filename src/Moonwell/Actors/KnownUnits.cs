using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    /// <summary>The units the runtime holds: the object of each game unit, found by its handle, and the live ones in order.</summary>
    internal static class KnownUnits
    {
        /// <summary>The object of each unit the runtime holds, keyed by the game's handle; a lookup only.</summary>
        private static Dictionary<unit, Unit> known = new Dictionary<unit, Unit>();

        /// <summary>The units the runtime holds, in the order they were taken in.</summary>
        internal static LiveSet<Unit> Live = new LiveSet<Unit>();

        /// <summary>The handles of the units the runtime removed whose type id still read when they ended, as the game's does in the frame of RemoveUnit, in the order removed: TakeIn does not take one in again, so an event the game fires after the removal (an item's drop, the enter of a unit made in the same instant) makes no second object. Only the handle is kept, not the ended object, so Moonwell holds no ended unit however long the game keeps its type id (J184). The sweep forgets each once its type id reads 0.</summary>
        private static OrderedSet<unit> removed = new OrderedSet<unit>();

        /// <summary>The units whose class's constructor threw, which are not taken in again, so it does not run at each of their events; the sweep forgets each once its type id reads 0.</summary>
        private static HashSet<unit> failed = new HashSet<unit>();

        /// <summary>Whether every unit that enters the map is taken in, as the interactions package asks once units are tracked; otherwise only a unit of a registered type, or every unit while something wants OnUnitCreated.</summary>
        internal static bool EveryUnit;

        /// <summary>The serial the last unit taken in was given (Unit.Serial); 0 before any.</summary>
        private static int lastSerial;

        /// <summary>How many preloads are making a unit now: a unit the game makes meanwhile is not taken in.</summary>
        private static int preloading;

        /// <summary>The object of a game unit when the runtime holds it; null otherwise.</summary>
        internal static Unit? Find(unit? handle)
        {
            // An event can come with no unit (the game gave none): nothing is known of it, and a table asked for a nil key throws.
            if (handle == null)
            {
                return null;
            }

            if (known.TryGetValue(handle, out var found))
            {
                return found;
            }

            return null;
        }

        /// <summary>The unit a long-lived holder kept by its handle and serial (Unit.Serial; 0 for none), for a holder that must not keep an ended unit alive: null once the unit has ended, or when its handle has been given to another unit.</summary>
        internal static Unit? Find(unit? handle, int serial)
        {
            var found = Find(handle);
            return found != null && found.serial == serial ? found : null;
        }

        /// <summary>Takes a game unit in: makes its object, adds its starting components, and runs OnCreated, and the map's OnUnitCreated when the unit is coming into the game (entering: it enters, Unit.Create made it, or it is there at the start), not for a unit taken in long after it came in. A unit another reaction to its own entry (an area's enter trigger) takes in first, with entering false, still runs OnUnitCreated once, when its entry arrives, after that reaction (HandleEntered), as the game runs one event's triggers in no fixed order. An illusion is taken in as a plain unit, not as its type's class, with no starting components and no OnCreated (decision 77).</summary>
        internal static Unit? TakeIn(unit handle, Scope? scope, bool entering)
        {
            var existing = Find(handle);
            if (existing != null)
            {
                return existing;
            }

            // A unit a preload is making is never taken in: the game may tell of its entry before the call returns.
            if (preloading > 0)
            {
                return null;
            }

            // A unit the runtime removed is not taken in again, though its type id still reads in that frame, nor one the pool keeps.
            if (removed.Contains(handle) || failed.Contains(handle) || UnitPool.Holds(handle))
            {
                return null;
            }

            // A dummy or a package's helper is never a map's unit (B13): map code never meets one.
            var typeId = Runtime.World.UnitTypeId(handle);
            if (typeId == 0 || ObjectTypes.IsHelper(typeId))
            {
                return null;
            }

            var illusion = Runtime.World.IsIllusion(handle);
            var maker = illusion ? null : ObjectTypes.UnitMaker(typeId);
            Unit made;
            try
            {
                made = maker != null ? maker() : Plain(Runtime.World.IsHero(handle));
            }
            catch
            {
                failed.Add(handle);
                throw;
            }

            made.Handle = handle;
            made.serial = ++lastSerial;
            made.TypeId = typeId;
            made.firstTypeId = typeId;
            made.typedFor = typeId;
            made.IsIllusion = illusion;
            made.owner = Runtime.World.OwnerOf(handle);
            known[handle] = made;
            PathingHook.UnitChanged?.Invoke(handle);
            Live.Add(made);
            scope?.Adopt(made);
            made.Mask = Hooks.MaskOf(made, Unit.HooksOf(made), out made.Mask2);
            Events.Need(made.Mask, made.Mask2);
            if (made is Hero hero)
            {
                hero.leveledTo = Runtime.World.LevelOf(handle);
                hero.lastLevel = hero.leveledTo;
                hero.Keep(Kept.Level);
            }

            var typed = Stat.WithTypeBase(made);
            if (typed.Count > 0)
            {
                made.Stats.PutTyped(typed);
            }

            for (var i = 0; i < made.StartComponents.Count; i++)
            {
                made.Add(made.StartComponents[i]);
            }

            // From here the unit has come in: its OnLeave and the ending listeners run when it ends. One that ended before
            // (an owner that has ended ends it at once) runs neither OnCreated nor OnLeave.
            if (!made.HasEnded)
            {
                made.entered = true;
            }

            if (!made.HasEnded && !illusion)
            {
                try
                {
                    made.CallEnter();
                }
                catch (Exception error)
                {
                    Errors.Report(made, ".OnCreated", error);
                }
            }

            if (!entering && !made.HasEnded)
            {
                made.awaitsEntry = true;
            }

            if (entering)
            {
                RunCreated(made);
            }

            if (!made.HasEnded)
            {
                Hooks.CallTakenIn(made);
            }
#if DEBUG
            if (!made.HasEnded)
            {
                DebugSession.UnitTakenIn(made);
            }
#endif

            return made;
        }

        /// <summary>Runs the map's OnUnitCreated for a unit that has come into the game, on the game's components and then on its owner's player's. TakeIn calls it for a unit that enters, and HandleEntered for one another reaction took in first. Nothing runs when no component wants it or the unit has ended.</summary>
        internal static void RunCreated(Unit made)
        {
            if (!Events.Wants(Hook.OnUnitCreated) || made.HasEnded)
            {
                return;
            }

            EnterComponents(Game.Instance, made);
            var player = Player.Existing(made.Owner.Slot);
            if (player != null && !made.HasEnded && !made.ending)
            {
                EnterComponents(player, made);
            }
        }

        /// <summary>The object of a unit whose type no class is registered for: a Hero for a hero, a Unit for any other.</summary>
        internal static Unit Plain(bool hero)
        {
            return hero ? new Hero() : new Unit();
        }

        /// <summary>Has each known hero's level-up reactions run to its level now: Events calls it as it starts listening for level-ups, since the levels gained before ran none.</summary>
        internal static void RememberLevels()
        {
            for (var i = 0; i < Live.Count; i++)
            {
                if (Live[i] is Hero hero && !hero.IsGone)
                {
                    hero.leveledTo = Runtime.World.LevelOf(hero.Handle);
                }
            }
        }

        /// <summary>Forgets a unit that is ending, as it leaves the game, so that its handle makes no object again. A handle whose type id still reads (the runtime removed the unit in this frame) is kept in removed until the sweep reads its type id 0.</summary>
        internal static void Forget(Unit unit, bool kept = false)
        {
            Live.Remove(unit);
            if (unit.Handle == null)
            {
                return;
            }

            known.Remove(unit.Handle);
            PathingHook.UnitChanged?.Invoke(unit.Handle);
            // A unit the pool keeps is taken in again, as a new object, when Unit.Create gives it out.
            if (!kept && Runtime.World.UnitTypeId(unit.Handle) != 0)
            {
                removed.Add(unit.Handle);
            }
        }

        /// <summary>Forgets the handles of the units the runtime removed whose type id now reads 0; the sweep calls it.</summary>
        internal static void ForgetRemoved()
        {
            for (var i = removed.Count - 1; i >= 0; i--)
            {
                var handle = removed[i];
                if (Runtime.World.UnitTypeId(handle) == 0)
                {
                    removed.Remove(handle);
                }
            }

            if (failed.Count > 0)
            {
                failed.RemoveWhere(handle => Runtime.World.UnitTypeId(handle) == 0);
            }
        }

        /// <summary>From now on takes in every unit that enters the map, and takes in now each unit in the world the runtime does not hold: units the game makes with no Moonwell code (trained, summoned, made by a native) are known from then on. The interactions package calls it when units are first asked for, which is synced code, so every machine takes in the same units.</summary>
        internal static void TakeInEveryUnit()
        {
            EveryUnit = true;
            var handles = Runtime.World.UnitsInWorld();
            for (var i = 0; i < handles.Count; i++)
            {
                if (Find(handles[i]) != null)
                {
                    continue;
                }

                try
                {
                    TakeIn(handles[i], null, false);
                }
                catch (Exception error)
                {
                    Errors.Report("Moonwell.TakeIn", error);
                }
            }
        }

        /// <summary>Has the game load a unit type: a unit of it is made for the owner at (0, 0) and removed at once, and none of Moonwell's takes it in; false when the game makes none. The handle is marked removed before the game's entry event can arrive (it comes after the call returns, seen 10-17), and nothing is taken in while it is made.</summary>
        internal static bool Preload(int typeId, player owner)
        {
            unit? made;
            preloading++;
            try
            {
                made = Runtime.World.SpawnUnit(owner, typeId, 0.0f, 0.0f, 0.0f);
                if (made != null)
                {
                    removed.Add(made);
                    Runtime.World.DeleteUnit(made);
                }
            }
            finally
            {
                preloading--;
            }

            return made != null;
        }

        /// <summary>Forgets every unit; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            lastSerial = 0;
            preloading = 0;
            known.Clear();
            Live.Clear();
            removed.Clear();
            failed.Clear();
            EveryUnit = false;
        }

        /// <summary>Runs OnUnitCreated on the map components of an actor, in add order.</summary>
        private static void EnterComponents(Actor actor, Unit unit)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count && !unit.HasEnded && !unit.ending; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnUnitCreated) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitCreated(unit);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitCreated", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>Runs the map's OnUnitRemoved for a unit leaving the game, on the game's components and then on its owner's player's.</summary>
        internal static void RunRemoved(Unit removedUnit)
        {
            RemoveComponents(Game.Instance, removedUnit);
            var owner = Player.Of(removedUnit.owner);
            if (owner != null)
            {
                var player = Player.Existing(owner.Slot);
                if (player != null)
                {
                    RemoveComponents(player, removedUnit);
                }
            }
        }

        /// <summary>Runs OnUnitRemoved on the map components of an actor, in add order.</summary>
        private static void RemoveComponents(Actor actor, Unit unit)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnUnitRemoved) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitRemoved(unit);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitRemoved", error);
                }
            }

            actor.EndDispatch();
        }
    }
}
