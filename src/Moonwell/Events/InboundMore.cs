using System;

namespace Moonwell
{
    /// <summary>The reactions to a unit starting an attack, using an item, starting to cast, changing hands and a hero's revive.</summary>
    internal static partial class Inbound
    {
        /// <summary>A unit starts an attack (the game's attacked event, before the damage): the attacker's OnAttacking and its components', the attacked unit's OnAttacked and its components', then the map's and the players' OnUnitAttacked.</summary>
        internal static void Attacked(unit? attackerHandle, unit? targetHandle)
        {
            Enter("OnAttacked", targetHandle);
            HandleAttacked(attackerHandle, targetHandle);
            Leave();
        }

        /// <summary>A unit uses an item.</summary>
        internal static void ItemUsed(unit? handle, item? itemHandle)
        {
            Enter("OnItemUsed", handle);
            HandleItemUsed(handle, itemHandle);
            Leave();
        }

        /// <summary>A hero's revive finishes.</summary>
        internal static void Revived(unit? handle)
        {
            Enter("OnRevived", handle);
            HandleRevived(handle);
            Leave();
        }

        /// <summary>A unit changes hands, given away by code, charmed or possessed: its busy dummies go with it (the dummy design's call 11), then its reactions run.</summary>
        internal static void OwnerChanged(unit handle, player? previous)
        {
            Enter("OnOwnerChanged", handle);
            HandleOwnerChanged(handle, previous);
            Leave();
        }

        private static void HandleAttacked(unit? attackerHandle, unit? targetHandle)
        {
            if (attackerHandle == null || targetHandle == null)
            {
                return;
            }

            if (KnownUnits.Find(attackerHandle) == null && KnownUnits.Find(targetHandle) == null && !Events.Wants2(Hook2.OnAttack))
            {
                return;
            }

            var attacker = Unit.Of(attackerHandle);
            var target = Unit.Of(targetHandle);
            if (attacker == null || target == null || attacker.ending || target.ending)
            {
                return;
            }

            var attackerSlot = attacker.Owner.Slot;
            var targetSlot = target.Owner.Slot;
            if ((attacker.Mask2 & Hook2.OnAttack) != 0)
            {
                try
                {
                    attacker.OnAttacking(target);
                }
                catch (Exception error)
                {
                    Errors.Report(attacker, ".OnAttacking", error);
                }
            }

            var count = attacker.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = attacker.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnAttack) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnAttacking(target);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnAttacking", error);
                }
            }

            attacker.EndDispatch();
            if (!target.HasEnded && (target.Mask2 & Hook2.OnAttack) != 0)
            {
                try
                {
                    target.OnAttacked(attacker);
                }
                catch (Exception error)
                {
                    Errors.Report(target, ".OnAttacked", error);
                }
            }

            count = target.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = target.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnAttack) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnAttacked(attacker);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnAttacked", error);
                }
            }

            target.EndDispatch();
            MapAttacked(Game.Instance, attacker, target);
            var first = Player.Existing(attackerSlot);
            if (first != null)
            {
                MapAttacked(first, attacker, target);
            }

            if (targetSlot != attackerSlot)
            {
                var second = Player.Existing(targetSlot);
                if (second != null)
                {
                    MapAttacked(second, attacker, target);
                }
            }
        }

        /// <summary>Runs OnUnitAttacked on the map components of an actor, in add order.</summary>
        private static void MapAttacked(Actor actor, Unit attacker, Unit target)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnAttack) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitAttacked(attacker, target);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitAttacked", error);
                }
            }

            actor.EndDispatch();
        }

        private static void HandleItemUsed(unit? handle, item? itemHandle)
        {
            if (handle == null || itemHandle == null)
            {
                return;
            }

            if (KnownUnits.Find(handle) == null && !Events.Wants2(Hook2.OnItemUse | Hook2.OnRevive))
            {
                return;
            }

            var user = Unit.Of(handle);
            var used = Item.Of(itemHandle);
            if (user == null || used == null || user.ending)
            {
                return;
            }

            var slot = user.Owner.Slot;

            // The game removes a perishable item whose last charge a use took after the event's handlers have run, so in them the item is
            // still there, its type id set and its charges 0 (seen 12-14). That reading of 0 is the only sign here; whether the item goes
            // is told by its type id once it reads 0, after the reactions (see below).
            var emptied = !used.IsGone && Runtime.World.ChargesOf(itemHandle) == 0;
            if (user is Hero rising && Events.Wants2(Hook2.OnRevive) && IsReincarnation(used))
            {
                WatchReincarnation(rising);
            }

            if ((user.Mask2 & Hook2.OnItemUse) != 0)
            {
                try
                {
                    user.OnItemUsed(used);
                }
                catch (Exception error)
                {
                    Errors.Report(user, ".OnItemUsed", error);
                }
            }

            var count = user.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = user.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnItemUse) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnItemUsed(used);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnItemUsed", error);
                }
            }

            user.EndDispatch();
            MapItemUsed(Game.Instance, user, used);
            var player = Player.Existing(slot);
            if (player != null)
            {
                MapItemUsed(player, user, used);
            }

            if (emptied)
            {
                // The game takes the item after this event returns, still inside the use: a no-target use's call ends it as it returns
                // (Unit.UseItem), and for a use that comes later in the game's time (a cast) this timer, at the next tick, finds the type id 0.
                // An item the game keeps (not perishable, or with no charges at all) reads its type id still, and stays.
                Game.Instance.After(0.0f, used.EndIfUsedUp);
            }
        }

        /// <summary>Runs OnItemUsed on the map components of an actor, in add order.</summary>
        private static void MapItemUsed(Actor actor, Unit user, Item used)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnItemUse) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnItemUsed(user, used);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnItemUsed", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>Runs the reactions to a cast's start on the caster, its components, the game's components and the caster's player's, after the ability's OnCasting did not refuse it.</summary>
        private static void CastStarted(Unit caster, Cast cast)
        {
            var slot = caster.Owner.Slot;
            if (!caster.HasEnded && (caster.Mask2 & Hook2.OnCastStart) != 0)
            {
                try
                {
                    caster.OnCasting(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(caster, ".OnCasting", error);
                }
            }

            var count = caster.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = caster.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnCastStart) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnCasting(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnCasting", error);
                }
            }

            caster.EndDispatch();
            MapCasting(Game.Instance, cast);
            var player = Player.Existing(slot);
            if (player != null)
            {
                MapCasting(player, cast);
            }
        }

        /// <summary>Runs OnUnitCasting on the map components of an actor, in add order.</summary>
        private static void MapCasting(Actor actor, Cast cast)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnCastStart) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitCasting(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitCasting", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>Runs the reactions to a cast's end on the caster, its components, the game's components and the caster's player's, before the cast ends.</summary>
        private static void CastEnded(Unit caster, Cast cast)
        {
            if (!Events.Wants2(Hook2.OnCastEnd))
            {
                return;
            }

            var slot = caster.Owner.Slot;
            if (!caster.HasEnded && (caster.Mask2 & Hook2.OnCastEnd) != 0)
            {
                try
                {
                    caster.OnCastEnded(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(caster, ".OnCastEnded", error);
                }
            }

            var count = caster.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = caster.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnCastEnd) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnCastEnded(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnCastEnded", error);
                }
            }

            caster.EndDispatch();
            MapCastEnded(Game.Instance, cast);
            var player = Player.Existing(slot);
            if (player != null)
            {
                MapCastEnded(player, cast);
            }
        }

        /// <summary>Runs OnUnitCastEnded on the map components of an actor, in add order.</summary>
        private static void MapCastEnded(Actor actor, Cast cast)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnCastEnd) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitCastEnded(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitCastEnded", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>The ability an Ankh of Reincarnation gives its carrier.</summary>
        private static readonly int ReincarnationAbility = ObjectTypes.FourCC("AIrc");

        /// <summary>The item type of an Ankh of Reincarnation.</summary>
        private static readonly int AnkhItem = ObjectTypes.FourCC("ankh");

        /// <summary>How often a reincarnating hero is looked at, in seconds.</summary>
        private const float ReincarnationStep = 0.25f;

        /// <summary>How many looks a reincarnating hero gets before Moonwell gives up: 12 s, where the game gave the hero back within 6 s (seen 12-09).</summary>
        private const int ReincarnationLooks = 48;

        /// <summary>Whether a used item is one that brings its carrier back: an Ankh of Reincarnation, by its type or by the ability it gives.</summary>
        private static bool IsReincarnation(Item used)
        {
            var handle = used.Handle;
            return Runtime.World.ItemTypeId(handle) == AnkhItem || Runtime.World.ItemHasAbility(handle, ReincarnationAbility);
        }

        /// <summary>Starts to look at a hero that used a reincarnation item: the game fires no revive event for it, so a hero that is dead and then reads alive again, within a few seconds, is taken as revived, and the reactions to a revive run for it. The look ends when the hero is back, when it is gone, after 12 s, or when the game's own revive event comes first.</summary>
        private static void WatchReincarnation(Hero hero)
        {
            hero.StopReincarnation();
            var sawDead = !hero.IsAlive;
            var looks = 0;
            hero.reincarnation = hero.OwnEvery(ReincarnationStep, () =>
            {
                looks++;
                if (hero.HasEnded || hero.ending || looks > ReincarnationLooks)
                {
                    hero.StopReincarnation();
                    return;
                }

                if (!hero.IsAlive)
                {
                    sawDead = true;
                    return;
                }

                if (sawDead)
                {
                    hero.StopReincarnation();
                    HandleRevived(hero.Handle);
                }
            });
        }

        private static void HandleRevived(unit? handle)
        {
            if (handle == null || (KnownUnits.Find(handle) == null && !Events.Wants2(Hook2.OnRevive)))
            {
                return;
            }

            var hero = Unit.Of(handle) as Hero;
            if (hero == null || hero.ending)
            {
                return;
            }

            hero.StopReincarnation();
            var slot = hero.Owner.Slot;
            if ((hero.Mask2 & Hook2.OnRevive) != 0)
            {
                try
                {
                    hero.OnRevived();
                }
                catch (Exception error)
                {
                    Errors.Report(hero, ".OnRevived", error);
                }
            }

            var count = hero.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = hero.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnRevive) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnRevived();
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnRevived", error);
                }
            }

            hero.EndDispatch();
            MapRevived(Game.Instance, hero);
            var player = Player.Existing(slot);
            if (player != null)
            {
                MapRevived(player, hero);
            }
        }

        /// <summary>Runs OnHeroRevived on the map components of an actor, in add order.</summary>
        private static void MapRevived(Actor actor, Hero hero)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnRevive) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnHeroRevived(hero);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnHeroRevived", error);
                }
            }

            actor.EndDispatch();
        }

        private static void HandleOwnerChanged(unit handle, player? previousHandle)
        {
            var changed = KnownUnits.Find(handle);
            if (changed != null)
            {
                Dummies.OwnerChanged(changed);
            }

            if (previousHandle == null || !Events.Wants2(Hook2.OnOwnerChange))
            {
                return;
            }

            changed ??= Unit.Of(handle);
            var previous = Player.Of(previousHandle);
            if (changed == null || previous == null || changed.ending)
            {
                return;
            }

            var slot = changed.Owner.Slot;
            if (slot == previous.Slot)
            {
                return;
            }

            if ((changed.Mask2 & Hook2.OnOwnerChange) != 0)
            {
                try
                {
                    changed.OnOwnerChanged(previous);
                }
                catch (Exception error)
                {
                    Errors.Report(changed, ".OnOwnerChanged", error);
                }
            }

            var count = changed.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = changed.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnOwnerChange) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnOwnerChanged(previous);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnOwnerChanged", error);
                }
            }

            changed.EndDispatch();
            MapOwnerChanged(Game.Instance, changed, previous);
            var now = Player.Existing(slot);
            if (now != null)
            {
                MapOwnerChanged(now, changed, previous);
            }

            var before = Player.Existing(previous.Slot);
            if (before != null)
            {
                MapOwnerChanged(before, changed, previous);
            }
        }

        /// <summary>Runs OnUnitOwnerChanged on the map components of an actor, in add order.</summary>
        private static void MapOwnerChanged(Actor actor, Unit unit, Player previous)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnOwnerChange) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitOwnerChanged(unit, previous);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitOwnerChanged", error);
                }
            }

            actor.EndDispatch();
        }
    }
}
