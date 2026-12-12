using System;

namespace Moonwell
{
    /// <summary>A building's own upgrade, a Town Hall's tier (Town Hall to Keep): starting, being cancelled or finishing, run on the building, its components and the map's components. The unit keeps its object through it; only its type id changes, when the upgrade finishes.</summary>
    internal static class Upgrading
    {
        /// <summary>The kinds of the game's upgrade events.</summary>
        internal const int Started = 0, Cancelled = 1, Finished = 2;

        /// <summary>A building's upgrade starts, is cancelled or finishes: the building is taken in when Moonwell does not hold it yet, then its reactions run, its components', the game's components' and its owner's. At the start the type id the building has is kept, and the finish gives it as the type the building came from.</summary>
        internal static void FromGame(unit? handle, int kind)
        {
            if (handle == null)
            {
                return;
            }

            var building = KnownUnits.Find(handle) ?? KnownUnits.TakeIn(handle, null, false);
            if (building == null || building.HasEnded)
            {
                return;
            }

            var before = building.upgradedFrom != 0 ? building.upgradedFrom : building.lastTypeId;
            var now = building.TypeId;
            building.upgradedFrom = kind == Started ? now : 0;
            var typedBefore = building.typedFor;
            if (kind == Finished && now != 0 && now != building.typedFor)
            {
                building.Retyped(now);
            }

            // A finish gives the type the building had at the start, else the last type read; when that is the new type too (a building taken in at its finish), there is no earlier one: 0.
            var previous = kind == Finished ? (before != now ? before : 0) : now;
            var slot = building.Owner.Slot;
            if ((building.Mask2 & Hook2.OnUpgrade) != 0)
            {
                try
                {
                    Run(building, kind, previous);
                }
                catch (Exception error)
                {
                    Errors.Report(building, "." + NameOf(kind), error);
                }
            }

            var count = building.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = building.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnUpgrade) == 0)
                {
                    continue;
                }

                try
                {
                    Run(component, kind, previous);
                }
                catch (Exception error)
                {
                    Errors.Report(component, "." + NameOf(kind), error);
                }
            }

            building.EndDispatch();
            Map(Game.Instance, building, kind, previous);
            var player = Player.Existing(slot);
            if (player != null)
            {
                Map(player, building, kind, previous);
            }

            // The type reactions follow the upgrade's own, once: a sweep that had taken the type in earlier left nothing to run.
            if (kind == Finished && typedBefore != 0 && now != 0 && now != typedBefore && !building.HasEnded)
            {
                TypeChanges.Run(building, typedBefore);
            }
        }

        private static void Run(Unit building, int kind, int previous)
        {
            if (kind == Started)
            {
                building.OnUpgradeStarted();
            }
            else if (kind == Cancelled)
            {
                building.OnUpgradeCancelled();
            }
            else
            {
                building.OnUpgradeFinished(previous);
            }
        }

        private static void Run(UnitComponent component, int kind, int previous)
        {
            if (kind == Started)
            {
                component.OnUpgradeStarted();
            }
            else if (kind == Cancelled)
            {
                component.OnUpgradeCancelled();
            }
            else
            {
                component.OnUpgradeFinished(previous);
            }
        }

        /// <summary>Runs an upgrade reaction on the map components of an actor, in add order.</summary>
        private static void Map(Actor actor, Unit building, int kind, int previous)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnUpgrade) == 0)
                {
                    continue;
                }

                try
                {
                    if (kind == Started)
                    {
                        component.OnUpgradeStarted(building);
                    }
                    else if (kind == Cancelled)
                    {
                        component.OnUpgradeCancelled(building);
                    }
                    else
                    {
                        component.OnUpgradeFinished(building, previous);
                    }
                }
                catch (Exception error)
                {
                    Errors.Report(component, "." + NameOf(kind), error);
                }
            }

            actor.EndDispatch();
        }

        private static string NameOf(int kind)
        {
            return kind == Started ? "OnUpgradeStarted" : kind == Cancelled ? "OnUpgradeCancelled" : "OnUpgradeFinished";
        }
    }
}
