using System;

namespace Moonwell
{
    /// <summary>The item events: a unit picking up or dropping an item, and the reactions of the item, the unit and the map's components.</summary>
    internal static partial class Inbound
    {
        /// <summary>A unit picks up an item: first of all, before anything else, the stats package's listener hears it (not a powerup); the item becomes the unit's player's, as the game leaves its owner alone (seen 11-02), every item, so one taken in later reads right; a new carry starts, unless the item went into the 3.0 bag (decision 166) or is a powerup the game is using up, which starts no carry and is never asked whether it is bagged or equipped, as the game crashes on that (seen 12-03); then the item's OnPickedUp and components, then the unit's OnItemPickedUp and components, then the game's components' OnItemPickedUp and the unit's player's. For a map component's reaction the unit and the item are taken in whether or not either has a class (the cost is one object for each). A reaction that drops or removes the item ends the pick-up: the reactions after it run nothing. An item or unit that is ending reacts to none.</summary>
        private static void HandlePickedUp(unit u, item i)
        {
            // First of all: a reaction may give the item on, and its next carrier must read the numbers as this pick-up leaves them.
            if (Events.ItemListener != null && !Runtime.World.IsPowerup(i))
            {
                Events.ItemListener(u, i, true);
            }

            var carrierPlayer = Runtime.World.OwnerOf(u);
            if (carrierPlayer != null)
            {
                Runtime.World.SetItemOwner(i, carrierPlayer);
                var known = KnownItems.Find(i);
                if (known != null)
                {
                    known.OwningPlayer = carrierPlayer;
                }
            }

            if (KnownUnits.Find(u) == null && KnownItems.Find(i) == null && ObjectTypes.ItemMaker(Runtime.World.ItemTypeId(i)) == null && !Events.Wants2(Hook2.OnMapItem))
            {
                return;
            }

            var by = Unit.Of(u);
            var picked = Item.Of(i);
            if (by == null || picked == null || by.ending || picked.ending)
            {
                return;
            }

            picked.CarrierUnit = by;
            picked.deathDrop = null;
            if (picked.carry != null)
            {
                picked.carry.End();
                picked.carry = null;
            }

            var powerup = Runtime.World.IsPowerup(i);
            picked.intoBag = !powerup && Runtime.World.IsInBag(i);
            if (!powerup && !picked.intoBag)
            {
                var carry = new Carrying();
                by.Adopt(carry);
                picked.carry = carry;
            }

            var turn = ++picked.moves;
            ItemPickedUp(picked, by, turn);
            UnitItemPickedUp(by, picked, turn);
            MapItemPickedUp(by, picked, turn);
            if (picked.moves == turn && !picked.ending && !by.ending && !powerup && Runtime.World.IsEquipped(i))
            {
                picked.equippedOn = by;
                Equipment(picked, by, true);
            }
        }

        /// <summary>A unit drops an item: first of all, the stats package's listener hears it (not a powerup); then the item's OnDropped and components, then the unit's OnItemDropped and components, then the game's components' OnItemDropped and the unit's player's, then the carry the drop is about ends. The game fires a drop for a move between slots too, and takes a dropped item out of its slot only after the event, so a carry whose unit still has the item in a slot is looked at again a moment later, and ends only if the unit has let go of it by then; Unit.Drop ends it inside its call.</summary>
        private static void HandleDropped(unit u, item i)
        {
            // First of all: a reaction may give the item to another unit, whose pick-up must read the item's own numbers.
            if (Events.ItemListener != null && !Runtime.World.IsPowerup(i))
            {
                Events.ItemListener(u, i, false);
            }

            if (KnownUnits.Find(u) == null && KnownItems.Find(i) == null && ObjectTypes.ItemMaker(Runtime.World.ItemTypeId(i)) == null && !Events.Wants2(Hook2.OnMapItem))
            {
                return;
            }

            // One that is ending reacts to none: the game fires the drop of a carried item inside RemoveItem.
            var by = Unit.Of(u);
            var dropped = Item.Of(i);
            if (by == null || dropped == null || dropped.ending)
            {
                return;
            }

            // Read before the reactions: one may give the item to another unit, whose carry starts inside them.
            var carry = dropped.carry;
            dropped.moves++;
            var before = dropped.deathDrop;
            if (!Runtime.World.IsAlive(u))
            {
                dropped.deathDrop = dropped.PlaceSeenOn(by);
            }

            ItemDropped(dropped, by);
            if (!by.ending)
            {
                UnitItemDropped(by, dropped);
                MapItemDropped(by, dropped);
            }

            if (dropped.equippedOn == by)
            {
                dropped.equippedOn = null;
                if (!dropped.ending)
                {
                    Equipment(dropped, by, false);
                }
            }

            dropped.deathDrop = before;
            if (carry == null || carry.HasEnded)
            {
                return;
            }

            if (!Runtime.World.CarriesItem(u, i))
            {
                dropped.EndCarry(carry);
                return;
            }

            carry.OwnAfter(0.0f, () =>
            {
                if (!Runtime.World.CarriesItem(u, i))
                {
                    dropped.EndCarry(carry);
                }
            });
        }

        /// <summary>Whether a pick-up is over: the item was dropped or picked up again since (its turn moved on), or it is ending.</summary>
        private static bool PickUpOver(Item item, int turn)
        {
            return item.moves != turn || item.ending || item.HasEnded;
        }

        /// <summary>Runs OnPickedUp on an item, then on its components, in add order, until a reaction drops or removes the item.</summary>
        private static void ItemPickedUp(Item item, Unit by, int turn)
        {
            if (!item.HasEnded && (item.Mask & Hook.OnPickedUp) != 0)
            {
                try
                {
                    item.OnPickedUp(by);
                }
                catch (Exception error)
                {
                    Errors.Report(item, ".OnPickedUp", error);
                }
            }

            var count = item.BeginDispatch();
            for (var i = 0; i < count && !PickUpOver(item, turn); i++)
            {
                var component = item.ComponentAt(i) as ItemComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnPickedUp) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnPickedUp(by);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnPickedUp", error);
                }
            }

            item.EndDispatch();
        }

        /// <summary>Runs OnItemPickedUp on a unit, then on its components, in add order, until a reaction drops or removes the item, or ends the unit.</summary>
        private static void UnitItemPickedUp(Unit unit, Item item, int turn)
        {
            if (PickUpOver(item, turn) || unit.ending || unit.HasEnded)
            {
                return;
            }

            if ((unit.Mask & Hook.OnItemPickedUp) != 0)
            {
                try
                {
                    unit.OnItemPickedUp(item);
                }
                catch (Exception error)
                {
                    Errors.Report(unit, ".OnItemPickedUp", error);
                }
            }

            var count = unit.BeginDispatch();
            for (var i = 0; i < count && !PickUpOver(item, turn) && !unit.ending; i++)
            {
                var component = unit.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnItemPickedUp) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnItemPickedUp(item);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnItemPickedUp", error);
                }
            }

            unit.EndDispatch();
        }

        /// <summary>Runs OnItemPickedUp on the game's map components, then on the picking unit's player's, after the item, the unit and their components saw it; none runs once a reaction dropped or removed the item or ended the unit.</summary>
        private static void MapItemPickedUp(Unit unit, Item item, int turn)
        {
            if (!Events.Wants2(Hook2.OnMapItem) || PickUpOver(item, turn) || unit.ending || unit.HasEnded)
            {
                return;
            }

            var slot = unit.Owner.Slot;
            MapItem(Game.Instance, unit, item, true);
            var player = Player.Existing(slot);
            if (player != null && !PickUpOver(item, turn) && !unit.ending)
            {
                MapItem(player, unit, item, true);
            }
        }

        /// <summary>Runs OnItemDropped on the game's map components, then on the dropping unit's player's, after the item, the unit and their components saw it.</summary>
        private static void MapItemDropped(Unit unit, Item item)
        {
            if (!Events.Wants2(Hook2.OnMapItem) || unit.HasEnded)
            {
                return;
            }

            var slot = unit.Owner.Slot;
            MapItem(Game.Instance, unit, item, false);
            var player = Player.Existing(slot);
            if (player != null)
            {
                MapItem(player, unit, item, false);
            }
        }

        /// <summary>Runs OnItemPickedUp (pickedUp) or OnItemDropped on the map components of an actor, in add order.</summary>
        private static void MapItem(Actor actor, Unit unit, Item item, bool pickedUp)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnMapItem) == 0)
                {
                    continue;
                }

                try
                {
                    if (pickedUp)
                    {
                        component.OnItemPickedUp(unit, item);
                    }
                    else
                    {
                        component.OnItemDropped(unit, item);
                    }
                }
                catch (Exception error)
                {
                    Errors.Report(component, pickedUp ? ".OnItemPickedUp" : ".OnItemDropped", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>Runs OnDropped on an item, then on its components, in add order.</summary>
        private static void ItemDropped(Item item, Unit by)
        {
            if (!item.HasEnded && (item.Mask & Hook.OnDropped) != 0)
            {
                try
                {
                    item.OnDropped(by);
                }
                catch (Exception error)
                {
                    Errors.Report(item, ".OnDropped", error);
                }
            }

            var count = item.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = item.ComponentAt(i) as ItemComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnDropped) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnDropped(by);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnDropped", error);
                }
            }

            item.EndDispatch();
        }

        /// <summary>Runs OnItemDropped on a unit, then on its components, in add order.</summary>
        private static void UnitItemDropped(Unit unit, Item item)
        {
            if (!unit.HasEnded && (unit.Mask & Hook.OnItemDropped) != 0)
            {
                try
                {
                    unit.OnItemDropped(item);
                }
                catch (Exception error)
                {
                    Errors.Report(unit, ".OnItemDropped", error);
                }
            }

            var count = unit.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = unit.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnItemDropped) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnItemDropped(item);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnItemDropped", error);
                }
            }

            unit.EndDispatch();
        }
    }
}
