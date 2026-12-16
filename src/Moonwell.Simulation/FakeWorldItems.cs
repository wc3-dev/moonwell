using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's items, as IWorldItems declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The charges of each item, 1 until set.</summary>
        private readonly Dictionary<item, int> itemCharges = new Dictionary<item, int>();

        /// <summary>The items that started with their type's charges: a use of one takes a charge off.</summary>
        private readonly HashSet<item> chargedFromType = new HashSet<item>();

        /// <summary>The items whose type is perishable (a hand-set type value "iper", else the object data's): the use that takes the last charge removes the item.</summary>
        private readonly HashSet<item> perishables = new HashSet<item>();

        /// <summary>
        /// Gives a new item the charges its type declares, as the game's CreateItem does: a Potion of Healing 1, a Wand of Negation
        /// 3, a Claws of Attack 0 (seen 10-21), and a map's class with <c>Default.Charges = 3</c> 3. A type set with SetTypeValue
        /// ("iuse") gives that; else, while a Simulation plays on .NET, the object data's. A type with neither keeps the 1 an item
        /// reads until set.
        /// </summary>
        private void SeedCharges(item made, int typeId)
        {
            int? charges = null;
            if (TypeValue(typeId, "iuse") is int set)
            {
                charges = set;
            }
#if !MOONWELL_LUA
            else if (playing)
            {
                charges = ObjectNumbers.ChargesOf(typeId);
            }
#endif
            if (charges != null)
            {
                itemCharges[made] = charges.Value;
                chargedFromType.Add(made);
                bool? perishable = null;
                if (TypeValue(typeId, "iper") is bool flag)
                {
                    perishable = flag;
                }
#if !MOONWELL_LUA
                else if (playing)
                {
                    perishable = ObjectNumbers.PerishableOf(typeId);
                }
#endif
                if (perishable == true)
                {
                    perishables.Add(made);
                }
            }
        }

        /// <summary>Makes an item at the place; null for a type in Unmakeable, as the game's CreateItem gives for a type it cannot make.</summary>
        public item SpawnItem(int typeId, float x, float y)
        {
            if (Unmakeable.Contains(typeId))
            {
                return null!;
            }

            var created = NewItem(typeId);
            PutItemPlace(created, new float[] { x, y });
            return created;
        }

        private readonly Dictionary<item, string> itemNames = new Dictionary<item, string>();

        /// <summary>The name of an item: the one set with RenameItem, else its type's name (<see cref="ObjectNameOf"/>); empty once it is removed or vanished.</summary>
        public string ItemNameOf(item item)
        {
            if (vanishedItems.Contains(item))
            {
                return "";
            }

            return itemNames.TryGetValue(item, out var name) ? name : ObjectNameOf(ItemTypeId(item));
        }

        /// <summary>Sets the name of an item, and records an item call "rename".</summary>
        public void RenameItem(item item, string name)
        {
            NoteGoneItem(item);
            ItemCalls.Add("rename");
            itemNames[item] = name;
        }

        private readonly Dictionary<item, string> itemTooltips = new Dictionary<item, string>();

        private readonly Dictionary<item, string> itemExtendedTooltips = new Dictionary<item, string>();

        /// <summary>The tooltip set on an item with SetItemTooltip, else its type's as the declared values hold it (seen 12-16: the text of a shop button); empty once it is removed or vanished.</summary>
        public string ItemTooltipOf(item item)
        {
            if (vanishedItems.Contains(item))
            {
                return "";
            }

            return itemTooltips.TryGetValue(item, out var text) ? text : DeclaredText(ItemTypeId(item), "utip");
        }

        /// <summary>Sets the tooltip of an item, and records an item call "tooltip".</summary>
        public void SetItemTooltip(item item, string text)
        {
            NoteGoneItem(item);
            ItemCalls.Add("tooltip");
            itemTooltips[item] = text;
        }

        /// <summary>The extended tooltip set on an item with SetItemExtendedTooltip, else its type's as the declared values hold it; empty once it is removed or vanished.</summary>
        public string ItemExtendedTooltipOf(item item)
        {
            if (vanishedItems.Contains(item))
            {
                return "";
            }

            return itemExtendedTooltips.TryGetValue(item, out var text) ? text : DeclaredText(ItemTypeId(item), "utub");
        }

        /// <summary>Sets the extended tooltip of an item, and records an item call "tooltip extended".</summary>
        public void SetItemExtendedTooltip(item item, string text)
        {
            NoteGoneItem(item);
            ItemCalls.Add("tooltip extended");
            itemExtendedTooltips[item] = text;
        }

        /// <summary>The type id of an item; 0 once it is removed or vanished.</summary>
        public int ItemTypeId(item item)
        {
            Refuse();
            if (itemTypes.TryGetValue(item, out var typeId))
            {
                return typeId;
            }

            return 0;
        }

        /// <summary>Records an item removed by the runtime: a carried one leaves its slot with its drop event inside the call, as UnitRemoveItem does, and none later (seen 11-06); its type id and every number of it read 0 in the same frame (seen 10-21).</summary>
        public void DeleteItem(item item)
        {
            RemovedItems.Add(item);
            TakeFromHolder(item);
            TakeFromGear(item);
            VanishItem(item);
        }

        /// <summary>Records a good put on sale.</summary>
        public void AddStock(unit shop, int itemId, int count, int max)
        {
            if (!Stock.TryGetValue(shop, out var goods))
            {
                goods = new Dictionary<int, int[]>();
                Stock[shop] = goods;
            }

            goods[itemId] = new int[] { count, max };
        }

        /// <summary>Forgets a good put on sale.</summary>
        public void RemoveStock(unit shop, int itemId)
        {
            if (Stock.TryGetValue(shop, out var goods))
            {
                goods.Remove(itemId);
            }
        }

        /// <summary>How far from a shop a unit must be for it to sell to its player: 300 was sold to and 350 refused (seen 11-30, a range of 350 in the data fits).</summary>
        private const float ShopReach = 300f;

        /// <summary>
        /// Buys a good of a shop for a player as the game's IssueNeutralImmediateOrderById does (seen 11-08, 11-30): refused, with
        /// nothing changed, when the shop is gone, the good is not sold or sold out, no unit of the player stands within 300 of the
        /// shop (for an item, one with an inventory), or the player lacks the gold or lumber. The buyer is the unit made first
        /// among them, near or far (shortcut: the game picks by where the units stand, by a rule not yet known, seen 12-05;
        /// revisit when a probe settles it), and an item's buyer with every slot full refuses the sale, though another beside the shop
        /// has room (seen 12-04). Taken, it takes the cost and one from the stock, makes the item or unit, tells the sale event
        /// inside the call when listened for, and gives an item to the buyer as a pick-up. A unit is made for the buyer's player
        /// at the shop's place.
        /// shortcut: the stock start delay and the first 2 s of a shop, a unit's food, and the passive shop's refusal of a second
        /// buy right after the first are not simulated; revisit when a map's sale depends on them.
        /// </summary>
        public bool BuyFrom(player buyer, unit shop, int typeId)
        {
            NoteGone(shop);
            Orders.Add("buy " + Names.IdText(typeId));
            OrderUnits.Add(shop);
            if (!OrderAnswer || vanishedUnits.Contains(shop))
            {
                return false;
            }

            var isItem = !soldUnitTypes.Contains(typeId);
            int[]? added = null;
            if (isItem && Stock.TryGetValue(shop, out var goods) && goods.TryGetValue(typeId, out var counts) && counts[0] > 0)
            {
                added = counts;
            }

            Dictionary<int, int>? own = null;
            if (added == null && Sold.TryGetValue(shop, out var owned) && owned.TryGetValue(typeId, out var left) && left > 0)
            {
                own = owned;
            }

            if (added == null && own == null)
            {
                return false;
            }

            unit? by = null;
            foreach (var candidate in madeUnits)
            {
                if (candidate == shop || unitSlots[candidate] != SlotOf(buyer) || !IsAlive(candidate))
                {
                    continue;
                }

                var dx = UnitX(candidate) - UnitX(shop);
                var dy = UnitY(candidate) - UnitY(shop);
                if (dx * dx + dy * dy > ShopReach * ShopReach || (isItem && InventorySizeOf(candidate) == 0))
                {
                    continue;
                }

                by = candidate;
                break;
            }

            // The first one made is the buyer even when it has no room: the game then refuses, not another unit (seen 12-04).
            if (by == null || (isItem && !HasFreeSlot(by)))
            {
                return false;
            }

            goodCosts.TryGetValue(typeId, out var cost);
            var gold = cost == null ? 0 : cost[0];
            var lumber = cost == null ? 0 : cost[1];
            var world = (IWorld)this;
            if (world.StateOf(buyer, PlayerState.Gold) < gold || world.StateOf(buyer, PlayerState.Lumber) < lumber)
            {
                return false;
            }

            if (added != null)
            {
                added[0]--;
            }
            else
            {
                own![typeId]--;
            }

            if (gold != 0)
            {
                world.SetState(buyer, PlayerState.Gold, world.StateOf(buyer, PlayerState.Gold) - gold);
            }

            if (lumber != 0)
            {
                world.SetState(buyer, PlayerState.Lumber, world.StateOf(buyer, PlayerState.Lumber) - lumber);
            }

            if (isItem)
            {
                var made = NewItem(typeId);
                if (Listening.Contains(GameEvent.Sale))
                {
                    Selling.FromGame(Selling.ItemSold, shop, by, made, null);
                }

                GiveItem(by, made);
            }
            else
            {
                var made = SpawnUnit(buyer, typeId, UnitX(shop), UnitY(shop), 270f);
                if (made != null && Listening.Contains(GameEvent.Sale))
                {
                    Selling.FromGame(Selling.UnitSold, shop, by, null, made);
                }
            }

            return true;
        }

        /// <summary>Whether a unit has a free inventory slot.</summary>
        private bool HasFreeSlot(unit unit)
        {
            foreach (var slot in SlotsOf(unit))
            {
                if (slot == null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Counts a call on an item the world has removed.</summary>
        private void NoteGoneItem(item item)
        {
            if (ItemTypeId(item) == 0)
            {
                GoneCalls++;
            }
        }

        /// <summary>The charges of an item; 1 until set.</summary>
        public int ChargesOf(item item)
        {
            NoteGoneItem(item);
            if (vanishedItems.Contains(item))
            {
                return 0;
            }

            return itemCharges.TryGetValue(item, out var charges) ? charges : 1;
        }

        /// <summary>Sets the charges of an item and records "charges".</summary>
        public void SetCharges(item item, int charges)
        {
            NoteGoneItem(item);
            itemCharges[item] = charges;
            ItemCalls.Add("charges " + charges);
        }

        /// <summary>The player that owns an item; neutral passive until set, as a new item's is (seen 10-21), null once LoseItemOwner has been called for it.</summary>
        public player ItemOwnerOf(item item)
        {
            NoteGoneItem(item);
            var slot = itemSlots.TryGetValue(item, out var kept) ? kept : NeutralPassive;
            if (slot < 0)
            {
                return null!;
            }

            return PlayerAt(slot);
        }

        /// <summary>Whether a unit has an item in a slot.</summary>
        public bool CarriesItem(unit unit, item item)
        {
            NoteGone(unit);
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether an item is in a unit's slots or bag; false once it is removed or vanished, as the game's IsItemOwned.</summary>
        public bool IsItemHeld(item item)
        {
            NoteGoneItem(item);
            if (ItemTypeId(item) == 0)
            {
                return false;
            }

            if (bagged.Contains(item) || dropping.Contains(item))
            {
                return true;
            }

            foreach (var slots in inventories.Values)
            {
                for (var i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == item)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Sets the player of an item and records "owner" with the slot and False, since the item's colour is left alone.</summary>
        public void SetItemOwner(item item, player player)
        {
            NoteGoneItem(item);
            itemSlots[item] = SlotOf(player);
            ItemCalls.Add("owner " + SlotOf(player) + " False");
        }

        /// <summary>The x of an item; 0 until placed.</summary>
        public float ItemX(item item)
        {
            NoteGoneItem(item);
            return !vanishedItems.Contains(item) && itemPlaces.TryGetValue(item, out var place) ? place[0] : 0.0f;
        }

        /// <summary>The y of an item; 0 until placed.</summary>
        public float ItemY(item item)
        {
            NoteGoneItem(item);
            return !vanishedItems.Contains(item) && itemPlaces.TryGetValue(item, out var place) ? place[1] : 0.0f;
        }

        /// <summary>Moves an item to the place given, or to <see cref="ItemLandsAt"/> when set, and records "move".</summary>
        public void MoveItem(item item, float x, float y)
        {
            NoteGoneItem(item);
            PutItemPlace(item, ItemLandsAt != null ? new float[] { ItemLandsAt[0], ItemLandsAt[1] } : new float[] { x, y });
            ItemCalls.Add("move");
        }

        /// <summary>Whether an item is a powerup: its type id is one of <see cref="PowerupTypes"/>.</summary>
        public bool IsPowerup(item item)
        {
            return itemTypes.TryGetValue(item, out var typeId) && PowerupTypes.Contains(typeId);
        }

        /// <summary>Whether an item is in a unit's 3.0 bag, not its equipment slots. Throws for a powerup (seen 12-03) and for an item a dying unit is dropping (seen 12-06), as the game crashes on them.</summary>
        public bool IsInBag(item item)
        {
            RefusePowerup(item, "IsItemInBag");
            RefuseDeathDrop(item, "IsItemInBag");

            return bagged.Contains(item) && !equipped.Contains(item);
        }

        /// <summary>Whether an item is in a unit's equipment slots. Throws for a powerup and for an item a dying unit is dropping, as <see cref="IsInBag"/> does.</summary>
        public bool IsEquipped(item item)
        {
            RefusePowerup(item, "IsItemEquipped");
            RefuseDeathDrop(item, "IsItemEquipped");
            return equipped.Contains(item);
        }

        /// <summary>UnitEquipItem as the game does it: an item held in the six slots or the bag is dropped first, then picked up into the equipment slots (seen 11-08); the equipment type is not looked at. A unit equips only with both the equipment slots (AEqu) and the bag (AIni), at its type or added in play; with one of them the call does nothing, the item stays where it was and no event fires (seen 12-14).</summary>
        public void EquipItem(unit unit, item item)
        {
            if (AbilityLevel(unit, EquipmentSlotsAbility) <= 0 || BagSizeOf(unit) <= 0)
            {
                return;
            }

            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    if (Listening.Contains(GameEvent.Drop))
                    {
                        Inbound.Dropped(unit, item);
                    }

                    slots[i] = null!;
                    ListOf(gear, unit).Add(item);
                    bagged.Add(item);
                    equipped.Add(item);
                    if (Listening.Contains(GameEvent.PickUp))
                    {
                        Inbound.PickedUp(unit, item);
                    }

                    FireEquip(unit, item);
                    return;
                }
            }

            if (bagged.Contains(item))
            {
                Equip(unit, item);
                FireEquip(unit, item);
                return;
            }

            ListOf(gear, unit).Add(item);
            bagged.Add(item);
            equipped.Add(item);
            if (Listening.Contains(GameEvent.PickUp))
            {
                Inbound.PickedUp(unit, item);
            }

            FireEquip(unit, item);
        }

        /// <summary>UnitUnequipItem as the game does it: a drop, then a pick-up into the bag (seen 11-08).</summary>
        public void UnequipItem(unit unit, item item)
        {
            if (!equipped.Contains(item))
            {
                return;
            }

            if (Listening.Contains(GameEvent.Drop))
            {
                Inbound.Dropped(unit, item);
            }

            equipped.Remove(item);
            ListOf(gear, unit).Remove(item);
            ListOf(bags, unit).Add(item);
            if (Listening.Contains(GameEvent.PickUp))
            {
                Inbound.PickedUp(unit, item);
            }

            if (Listening.Contains(GameEvent.Equip))
            {
                Inbound.UnequipEvent(unit);
            }
        }

        /// <summary>The item in an equipment slot, in the order the unit equipped them.</summary>
        public item? ItemInEquipmentSlot(unit unit, int slot)
        {
            var list = ListOf(gear, unit);
            return slot < list.Count ? list[slot] : null;
        }

        /// <summary>The item in a bag slot, in the order it went in.</summary>
        public item? ItemInBagSlot(unit unit, int slot)
        {
            var list = ListOf(bags, unit);
            return slot < list.Count ? list[slot] : null;
        }

        /// <summary>The ability that gives a unit the 3.0 equipment slots, Equipment Slots (Hero).</summary>
        private static readonly int EquipmentSlotsAbility = ObjectTypes.FourCC("AEqu");

        /// <summary>The ability that gives a unit the 3.0 bag, Expanded Inventory.</summary>
        private static readonly int ExpandedInventoryAbility = ObjectTypes.FourCC("AIni");

        /// <summary>A unit's bag size: BagSizes when one is set, else 30 for a unit with the bag ability (AIni, 30 seen 11-08, also when added in play, seen 12-14), else 0.</summary>
        public int BagSizeOf(unit unit)
        {
            if (BagSizes.TryGetValue(unit, out var size))
            {
                return size;
            }

            return AbilityLevel(unit, ExpandedInventoryAbility) > 0 ? 30 : 0;
        }

        /// <summary>The number of inventory slots of a unit; 6 until set.</summary>
        public int InventorySizeOf(unit unit)
        {
            NoteGone(unit);
            if (vanishedUnits.Contains(unit))
            {
                return 0;
            }

            return inventorySizes.TryGetValue(unit, out var size) ? size : 6;
        }

        /// <summary>The item in a slot; null when empty or out of range.</summary>
        public item ItemInSlot(unit unit, int slot)
        {
            NoteGone(unit);
            ItemSlotReads++;
            var slots = SlotsOf(unit);
            return slot >= 0 && slot < slots.Length ? slots[slot] : null!;
        }

        /// <summary>Puts an item in the first free slot, and as the game does, delivers the pick-up when it is listened for; false, with no event, when no slot is free. An item the unit already holds keeps its slot and fires a drop and then a pick-up (seen 10-21). An item another unit holds leaves that unit's slots first, with a drop while it still has the item, and reads that unit's place from then on (seen 10-31).</summary>
        public bool GiveItem(unit unit, item item)
        {
            NoteGone(unit);
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    InventoryCalls.Add("give");
                    if (Listening.Contains(GameEvent.Drop))
                    {
                        Inbound.Dropped(unit, item);
                    }

                    if (Listening.Contains(GameEvent.PickUp))
                    {
                        Inbound.PickedUp(unit, item);
                    }

                    return true;
                }
            }

            if (IsPowerup(item))
            {
                // A powerup is used up: the pick-up fires and no slot holds it; its type id still reads after the call (seen 12-03).
                InventoryCalls.Add("give");
                TakeFromHolder(item);
                if (Listening.Contains(GameEvent.PickUp))
                {
                    Inbound.PickedUp(unit, item);
                }

                return true;
            }

            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    InventoryCalls.Add("give");
                    TakeFromHolder(item);
                    // A drop reaction may have given the item elsewhere or filled the slot: an item stays in one slot.
                    if (InSlots(item) || slots[i] != null)
                    {
                        return false;
                    }

                    slots[i] = item;
                    StampHeld(item);
                    if (Listening.Contains(GameEvent.PickUp))
                    {
                        Inbound.PickedUp(unit, item);
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>Stands in for the game's crash when a native is asked about a powerup (ACCESS_VIOLATION, seen 12-03).</summary>
        private void RefusePowerup(item item, string native)
        {
            if (IsPowerup(item))
            {
                throw new InvalidOperationException(native + " on a powerup: the game crashes (reads address 0)");
            }
        }

        /// <summary>Stands in for the game's crash when a native is asked about an item a dying unit is dropping (ACCESS_VIOLATION, seen 12-06).</summary>
        private void RefuseDeathDrop(item item, string native)
        {
            if (dropping.Contains(item) && !bagged.Contains(item) && !InSlots(item))
            {
                throw new InvalidOperationException(native + " on an item a dying unit is dropping: the game crashes (reads address 0)");
            }
        }

        /// <summary>Takes an item out of the slots of the unit that holds it, if one does, with the drop event first when it is listened for.</summary>
        private void TakeFromHolder(item item)
        {
            foreach (var holder in inventories)
            {
                var slots = holder.Value;
                for (var i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == item)
                    {
                        if (Listening.Contains(GameEvent.Drop))
                        {
                            Inbound.Dropped(holder.Key, item);
                        }

                        if (slots[i] == item)
                        {
                            slots[i] = null!;
                        }

                        LandAt(holder.Key, item);
                        return;
                    }
                }
            }
        }

        /// <summary>Moves an item the unit holds into a slot, swapping it with the item there, and records "slot" with the slot; as the game (seen 11-02), it fires no event, answers true onto the item's own slot, and false for an item the unit does not hold or a slot it does not have.</summary>
        public bool MoveItemToSlot(unit unit, item item, int slot)
        {
            NoteGone(unit);
            var slots = SlotsOf(unit);
            if (slot < 0 || slot >= slots.Length)
            {
                return false;
            }

            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    InventoryCalls.Add("slot " + slot);
                    slots[i] = slots[slot];
                    slots[slot] = item;

                    // The game fires 852005 on the item (seen 11-03), an instant order: the unit goes on with its own, in play too.
                    if (Listening.Contains(GameEvent.Order))
                    {
                        Inbound.Ordered(unit, 852005, OrderKind.Target, 0f, 0f, null, item, null, 1);
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>Takes an item out of its slot and puts it at the unit's place; the game's drop event, when it is listened for, comes while the unit still has the item in the slot (seen 10-21).</summary>
        public void DropItem(unit unit, item item)
        {
            NoteGone(unit);
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    InventoryCalls.Add("drop");
                    if (Listening.Contains(GameEvent.Drop))
                    {
                        Inbound.Dropped(unit, item);
                    }

                    if (slots[i] == item)
                    {
                        slots[i] = null!;
                    }

                    LandAt(unit, item);
                    return;
                }
            }

            // A bagged item drops too, with its event (seen 10-28).
            if (ListOf(bags, unit).Contains(item))
            {
                InventoryCalls.Add("drop");
                if (Listening.Contains(GameEvent.Drop))
                {
                    Inbound.Dropped(unit, item);
                }

                ListOf(bags, unit).Remove(item);
                bagged.Remove(item);
                LandAt(unit, item);
            }
        }
    }
}
