using System;

namespace Moonwell
{
    /// <summary>Pets (J71): a unit marked as another's, linked both ways, let go when it dies or leaves the game, with the reactions to a change.</summary>
    internal static class Pets
    {
        /// <summary>Gives a master another pet, or none, and runs the reactions: those of the master it is taken from first.</summary>
        internal static void Set(Unit master, Unit? pet)
        {
            var before = master.pet;
            if (pet == before)
            {
                return;
            }

            Unit? old = null;
            if (pet != null)
            {
                if (pet == master)
                {
                    throw new MoonwellException("Unit.Pet: a unit cannot be its own pet");
                }

                if (master.HasEnded || master.IsGone)
                {
                    throw new MoonwellException("Unit.Pet: the master has left the game");
                }

                if (pet.HasEnded || !pet.IsAlive)
                {
                    throw new MoonwellException("Unit.Pet: the pet is dead or has left the game");
                }

                // Its death is heard, so it can be let go.
                Events.Need(Hook.OnDeath);
                old = pet.Master;
                if (old != null)
                {
                    old.pet = null;
                }

                pet.Master = master;
            }

            if (before != null)
            {
                before.Master = null;
            }

            master.pet = pet;
            if (old != null)
            {
                Changed(old, pet);
            }

            Changed(master, before);
        }

        /// <summary>A unit died: it is nobody's pet any more. Its own pet stays its pet, as a hero comes back.</summary>
        internal static void Died(Unit dead)
        {
            if (dead.Master != null)
            {
                Set(dead.Master, null);
            }
        }

        /// <summary>A unit has left the game: it is nobody's pet any more, and its own pet has no master, with no reaction, as the master is gone.</summary>
        internal static void Left(Unit gone)
        {
            Died(gone);
            if (gone.pet != null)
            {
                gone.pet.Master = null;
                gone.pet = null;
            }
        }

        /// <summary>Runs OnPetChanged on the master, then on its components, then OnUnitPetChanged on the game's components, then on the master's player's.</summary>
        private static void Changed(Unit master, Unit? before)
        {
            if (master.HasEnded || !Events.Wants2(Hook2.OnPetChanged))
            {
                return;
            }

            var slot = master.Owner.Slot;
            if ((master.Mask2 & Hook2.OnPetChanged) != 0)
            {
                try
                {
                    master.OnPetChanged(before);
                }
                catch (Exception error)
                {
                    Errors.Report(master, ".OnPetChanged", error);
                }
            }

            var count = master.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = master.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnPetChanged) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnPetChanged(before);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnPetChanged", error);
                }
            }

            master.EndDispatch();
            MapChanged(Game.Instance, master, before);
            var player = Player.Existing(slot);
            if (player != null)
            {
                MapChanged(player, master, before);
            }
        }

        /// <summary>Runs OnUnitPetChanged on the map components of an actor, in add order.</summary>
        private static void MapChanged(Actor actor, Unit master, Unit? before)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnPetChanged) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitPetChanged(master, before);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitPetChanged", error);
                }
            }

            actor.EndDispatch();
        }
    }
}
