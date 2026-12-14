using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The events the world delivers to the runtime, and what the runtime does with each.</summary>
    internal static partial class Inbound
    {
        /// <summary>The damage Unit.Damage is dealing, whose event keeps the damage it makes; null outside the call.</summary>
        private static Dealing? dealing;
        /// <summary>
        /// Runs OnGameStart on the game's components, then on each existing player's, in slot order; then, while that added
        /// components to any of them, goes round again with the new ones only, in the same order, so a component added during the
        /// start is started once wherever it was added from.
        /// </summary>
        internal static void GameStarted()
        {
            var started = new HashSet<MapComponent>();
            var again = true;
            while (again)
            {
                again = StartComponents(Game.Instance, started);
                for (var slot = 0; slot < Player.MaxSlots; slot++)
                {
                    var existing = Player.Existing(slot);
                    if (existing != null && StartComponents(existing, started))
                    {
                        again = true;
                    }
                }
            }
        }

        /// <summary>A unit enters the map: it is taken in when its type is registered, when a component wants to hear of entries, or once the interactions package tracks units (KnownUnits.EveryUnit). A hero is also taken in while a component wants OnHeroLevelUp, so its level is known before its first level-up. A unit another reaction to its own entry took in first (an area's enter trigger, which the game may run before this one) runs the map's OnUnitCreated now, once, after that reaction; the game fires the entry once for a unit, so one taken in long after never does.</summary>
        private static void HandleEntered(unit handle)
        {
            var known = KnownUnits.Find(handle);
            if (known != null)
            {
                if (known.awaitsEntry)
                {
                    known.awaitsEntry = false;
                    KnownUnits.RunCreated(known);
                }

                return;
            }

            if (KnownUnits.EveryUnit || ObjectTypes.UnitMaker(Runtime.World.UnitTypeId(handle)) != null || Events.Wants(Hook.OnUnitCreated)
                || (Events.Wants(Hook.OnHeroLevelUp) && Runtime.World.IsHero(handle)))
            {
                KnownUnits.TakeIn(handle, null, true);
            }
        }

        /// <summary>
        /// Runs OnGameStart on the map components of an actor, in add order, those added during the dispatch too, as they come:
        /// every other dispatch leaves them to the next, as they did not exist when the event happened, but a component added
        /// at the start is part of it. Those already started (the set) are passed over, so each is started once however many
        /// rounds GameStarted makes. True when it started any.
        /// </summary>
        private static bool StartComponents(Actor actor, HashSet<MapComponent> started)
        {
            var any = false;
            actor.BeginDispatch();
            for (var i = 0; i < actor.SlotCount(); i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnGameStart) == 0)
                {
                    continue;
                }

                if (!started.Add(component))
                {
                    continue;
                }

                any = true;
                try
                {
                    component.OnGameStart();
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnGameStart", error);
                }
            }

            actor.EndDispatch();
            return any;
        }
    }
}
