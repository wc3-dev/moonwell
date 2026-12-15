using System;

namespace Moonwell
{
    /// <summary>The death events: a destructable or a unit dying, and the reactions of the dying, the killer and the map's components.</summary>
    internal static partial class Inbound
    {
        /// <summary>A destructable dies: its type's OnDeath, then its components' OnDeath; one that is ending reacts to none, since the game fires the death event inside RemoveDestructable.</summary>
        private static void HandleDestructableDied(destructable d)
        {
            var dead = Destructable.Of(d);
            if (dead == null || dead.ending || dead.opening)
            {
                return;
            }

            if (!dead.HasEnded && (dead.Mask & Hook.OnDeath) != 0)
            {
                try
                {
                    dead.OnDeath();
                }
                catch (Exception error)
                {
                    Errors.Report(dead, ".OnDeath", error);
                }
            }

            var count = dead.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = dead.ComponentAt(i) as DestructableComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnDeath) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnDeath();
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnDeath", error);
                }
            }

            dead.EndDispatch();
        }

        /// <summary>A unit dies: its type's OnDeath and components, then the killer's OnKill and components, then the map's and the players' reactions, then the buffs a death ends end, of those on the unit as it died; a killer equal to the dying unit counts as none, and a dummy is the unit it casts for, or none for a player's cast (decisions 168, 172).</summary>
        private static void HandleDied(unit dying, unit? killer)
        {
            if (dying == null)
            {
                // The game gave this event no dying unit: there is nothing to react to.
                Errors.NoUnit("died", 0.0f, killer);
                return;
            }

            Events.DeathListener?.Invoke(dying);
            unit? slain = killer == dying ? null : killer;
            var byDummy = slain != null && Dummies.IsDummy(slain);
            Unit? slayer = byDummy ? Dummies.CastFor(slain!) : null;
            var knownSlayer = byDummy ? slayer != null : slain != null && KnownUnits.Find(slain) != null;
            if (KnownUnits.Find(dying) == null && !knownSlayer && !Events.Wants(Hook.OnUnitDied))
            {
                return;
            }

            // One that is ending reacts to none: it is leaving, not dying, and its OnLeave has run.
            var dead = Unit.Of(dying);
            if (dead == null || dead.ending)
            {
                return;
            }

            // Where it died is kept, for a reaction's timer that first reads it once the corpse is gone (decision 270).
            dead.lastX = Runtime.World.UnitX(dying);
            dead.lastY = Runtime.World.UnitY(dying);
            dead.Keep(Kept.X | Kept.Y);

            // The buffs the death ends are those on the unit now, which see it; one its reactions apply stays.
            var buffs = dead.GetAll<Buff>();
            var applied = Buff.AppliesOf(buffs);
            if (!byDummy)
            {
                slayer = slain == null ? null : Unit.Of(slain);
            }

            // A dummy's cast for the dying unit itself is its own damage, which kills with no killer.
            if (slayer == dead)
            {
                slayer = null;
            }

            var deadSlot = dead.Owner.Slot;
            var slayerSlot = slayer == null ? -1 : slayer.Owner.Slot;
            Dying(dead, slayer);
            if (slayer != null)
            {
                Killing(slayer, dead);
            }

            MapDied(Game.Instance, dead, slayer);
            var first = Player.Existing(deadSlot);
            if (first != null)
            {
                MapDied(first, dead, slayer);
            }

            if (slayer != null)
            {
                var second = Player.Existing(slayerSlot);
                if (second != null && slayerSlot != deadSlot)
                {
                    MapDied(second, dead, slayer);
                }
            }

            Buff.EndOnDeath(buffs, applied);
            Summoning.SummonerEnds(dead);
            Pets.Died(dead);
        }

        /// <summary>Runs OnDeath on a unit, then on its components, in add order. Death is not an end: the unit and its corpse go on until it leaves the game, so what should outlast the corpse, such as a respawn timer, names another scope.</summary>
        private static void Dying(Unit dead, Unit? killer)
        {
            if (!dead.HasEnded && (dead.Mask & Hook.OnDeath) != 0)
            {
                try
                {
                    dead.OnDeath(killer);
                }
                catch (Exception error)
                {
                    Errors.Report(dead, ".OnDeath", error);
                }
            }

            var count = dead.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = dead.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnDeath) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnDeath(killer);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnDeath", error);
                }
            }

            dead.EndDispatch();
        }

        /// <summary>Runs OnKill on a unit, then on its components, in add order.</summary>
        private static void Killing(Unit slayer, Unit victim)
        {
            if (!slayer.HasEnded && (slayer.Mask & Hook.OnKill) != 0)
            {
                try
                {
                    slayer.OnKill(victim);
                }
                catch (Exception error)
                {
                    Errors.Report(slayer, ".OnKill", error);
                }
            }

            var count = slayer.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = slayer.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnKill) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnKill(victim);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnKill", error);
                }
            }

            slayer.EndDispatch();
        }

        /// <summary>Runs OnUnitDied on the map components of an actor, in add order.</summary>
        private static void MapDied(Actor actor, Unit dying, Unit? killer)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnUnitDied) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitDied(dying, killer);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitDied", error);
                }
            }

            actor.EndDispatch();
        }
    }
}
