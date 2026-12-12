using System;

namespace Moonwell
{
    /// <summary>A unit's type changing (a morph, a building's upgrade): the unit's stats are made the new type's and its reactions run, on its class, its components, the game's components and its owner's. The unit keeps its object through it.</summary>
    internal static class TypeChanges
    {
        /// <summary>Looks at a unit's type now, on an event that already reads the new type: when it differs from the type Moonwell last worked the unit out for, the change is taken in. Does nothing for a unit that is gone (type 0).</summary>
        internal static void Note(Unit? unit)
        {
            if (unit == null || unit.HasEnded || unit.IsGone || unit.Handle == null)
            {
                return;
            }

            var now = Runtime.World.UnitTypeId(unit.Handle);
            if (now != 0 && now != unit.typedFor)
            {
                unit.NoteType(now);
            }
        }

        /// <summary>Runs the type reactions for a unit that was of type previous: the unit's class, its components, the game's components, then its owner's.</summary>
        internal static void Run(Unit unit, int previous)
        {
            if (!Events.Wants2(Hook2.OnTypeChange) || unit.HasEnded)
            {
                return;
            }

            var slot = unit.Owner.Slot;
            if ((unit.Mask2 & Hook2.OnTypeChange) != 0)
            {
                try
                {
                    unit.OnTypeChanged(previous);
                }
                catch (Exception error)
                {
                    Errors.Report(unit, ".OnTypeChanged", error);
                }
            }

            var count = unit.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = unit.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnTypeChange) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnTypeChanged(previous);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnTypeChanged", error);
                }
            }

            unit.EndDispatch();
            Map(Game.Instance, unit, previous);
            var player = Player.Existing(slot);
            if (player != null)
            {
                Map(player, unit, previous);
            }
        }

        /// <summary>Runs OnUnitTypeChanged on the map components of an actor, in add order.</summary>
        private static void Map(Actor actor, Unit unit, int previous)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnTypeChange) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitTypeChanged(unit, previous);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitTypeChanged", error);
                }
            }

            actor.EndDispatch();
        }
    }
}
