using System.Collections.Generic;

namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The inventory size last read.</summary>
        internal int lastInventorySize;

        /// <summary>The number of inventory slots of the unit. Once the game has removed the unit, the last size read.</summary>
        [LocalSafe]
        public int InventorySize
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.InventorySize, nameof(InventorySize));
                    return lastInventorySize;
                }

                var now = Runtime.World.InventorySizeOf(Handle);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.InventorySize, nameof(InventorySize));
                    return lastInventorySize;
                }

                if (Local.Depth == 0)
                {
                    lastInventorySize = now;
                    Keep(Kept.InventorySize);
                }

                return now;
            }
        }

        /// <summary>The item in a slot of the unit's inventory, counting from 0; null when the slot is empty, when there is no such slot, and once the unit is gone. Not for Local.For code: an item Moonwell has not seen is taken in (its components and OnCreated run), which must happen on every machine.</summary>
        public Item? ItemIn(int slot)
        {
            if (IsGone || slot < 0 || slot >= InventorySize)
            {
                return null;
            }

            return Item.Of(Runtime.World.ItemInSlot(Handle, slot));
        }

        /// <summary>Gives the unit an item to pick up into its first free slot (a slot a drop freed is filled first), and returns the game's answer. The game counts it as a pick-up, so OnPickedUp and OnItemPickedUp run, inside this call. The answer is false, with no event and the item left where it is, when the inventory is full or the unit has none. Giving an item the unit already holds keeps its slot and runs the drop reactions and then the pick-up reactions (seen; the answer it gives was not recorded). False, and no call to the game, once the unit or the item is gone.</summary>
        public bool Give(Item item)
        {
            return !IsGone && !item.IsGone && Runtime.World.GiveItem(Handle, item.Handle);
        }

        /// <summary>Gives the unit an item into a slot of its inventory, counting from 0, and answers whether it is there. An item the unit does not hold is picked up first, as Give does, so OnPickedUp and OnItemPickedUp run inside this call; then it moves into the slot, which the game does with no event. Onto a taken slot the two items swap, as the game's slot move does. False, and no call to the game, for a slot the inventory does not have, for a full inventory that does not hold the item, and once the unit or the item is gone.</summary>
        public bool Give(Item item, int slot)
        {
            if (IsGone || item.IsGone || slot < 0 || slot >= InventorySize)
            {
                return false;
            }

            if (!Runtime.World.CarriesItem(Handle, item.Handle))
            {
                var free = false;
                for (var i = 0; i < InventorySize && !free; i++)
                {
                    free = Runtime.World.ItemInSlot(Handle, i) == null;
                }

                if (!free || !Runtime.World.GiveItem(Handle, item.Handle) || IsGone || item.IsGone)
                {
                    return false;
                }
            }

            // The slot move fires an order event (852005, game facts 11-03).
            Inbound.CodeOrders++;
            var moved = Runtime.World.MoveItemToSlot(Handle, item.Handle, slot);
            Inbound.CodeOrders--;
            return moved;
        }

        /// <summary>Makes the unit drop an item from its inventory where it stands (UnitRemoveItem). The game counts it as a drop, so OnDropped and OnItemDropped run, inside this call and while the unit still has the item: the item's Carrier is the unit there, and null after the call. Does nothing for an item that lies on the ground, and once the unit or the item is gone. A unit whose inventory drops its items at death (a footman's; a hero's keeps them) drops them as it dies, and the drop reactions run before its OnDeath, with Carrier already null. The items of a unit removed with RemoveUnit leave it inside that call, but the game fires their drop events after the call, while the unit's type id still reads. For a unit Moonwell removed (Remove(), or its scope ending) no drop reaction runs, neither the item's nor the unit's, and its handle makes no second object; for one a native removed, which Moonwell has not noticed yet, the drop reactions run for an object that is about to be swept, with Carrier already null. Seen for a hero, whose items are then removed with it; other units are assumed to do the same.</summary>
        public void Drop(Item item)
        {
            if (!IsGone && !item.IsGone)
            {
                var carry = Runtime.World.CarriesItem(Handle, item.Handle) ? item.carry : null;
                Runtime.World.DropItem(Handle, item.Handle);
                if (carry != null && !carry.HasEnded && !Runtime.World.CarriesItem(Handle, item.Handle))
                {
                    // The drop event came while the unit still had the item, so its carry ends here, inside the call.
                    item.EndCarry(carry);
                }
            }
        }

        /// <summary>Puts an item into the unit's 3.0 equipment slots (UnitEquipItem), from the ground, its six slots or its bag, and answers whether it is equipped. The game fires a pick-up, after a drop when the item was held, so OnPickedUp and then OnEquipped run inside this call (seen 11-08). An item whose slots are full (a third ring) goes to the bag: false. False, and no call, for a unit without both the equipment slots (AEqu) and the bag (AIni), as the game answers false for one with only one of them (seen 12-14), and once the unit or the item is gone.</summary>
        public bool Equip(Item item)
        {
            if (IsGone || item.IsGone || !CanEquip())
            {
                return false;
            }

            Runtime.World.EquipItem(Handle, item.Handle);
            return !item.IsGone && item.InEquipmentSlots();
        }

        /// <summary>Takes an item out of the unit's equipment slots into its bag (UnitUnequipItem): a drop, then a pick-up into the bag, so OnDropped, OnUnequipped and OnPickedUp run inside this call (seen 11-08). Does nothing for an item not equipped, and once the unit or the item is gone.</summary>
        public void Unequip(Item item)
        {
            if (!IsGone && !item.IsGone && item.InEquipmentSlots())
            {
                Runtime.World.UnequipItem(Handle, item.Handle);
            }
        }

        /// <summary>The items in the unit's 3.0 equipment slots, in slot order (head, chest, gloves, boots, two rings, primary, offhand, trinket; seen 11-08): a new list each read, empty for a unit without them and once the unit is gone. Not for Local.For code: an item Moonwell has not seen is taken in, which must happen on every machine.</summary>
        public List<Item> Equipped
        {
            get
            {
                var list = new List<Item>();
                for (var slot = 0; slot < EquipmentSlots && !IsGone; slot++)
                {
                    var item = Item.Of(Runtime.World.ItemInEquipmentSlot(Handle, slot));
                    if (item != null)
                    {
                        list.Add(item);
                    }
                }

                return list;
            }
        }

        /// <summary>The items in the unit's 3.0 bag, in slot order: a new list each read, empty for a unit without one and once the unit is gone. An item's abilities do nothing from the bag (seen 11-03). Not for Local.For code, as Equipped.</summary>
        public List<Item> Bag
        {
            get
            {
                var list = new List<Item>();
                var size = BagSizeOrZero();
                for (var slot = 0; slot < size; slot++)
                {
                    var item = Item.Of(Runtime.World.ItemInBagSlot(Handle, slot));
                    if (item != null)
                    {
                        list.Add(item);
                    }
                }

                return list;
            }
        }

        /// <summary>The 3.0 equipment slots a unit with them has (seen 11-08).</summary>
        private const int EquipmentSlots = 9;

        /// <summary>Whether an item is in one of the unit's 3.0 equipment slots, where its bonuses add to the unit's numbers; a unit without the slots costs one check.</summary>
        internal bool WearsItem()
        {
            if (!HasEquipmentSlots())
            {
                return false;
            }

            for (var slot = 0; slot < EquipmentSlots; slot++)
            {
                if (Runtime.World.ItemInEquipmentSlot(Handle, slot) != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether the unit has the 3.0 equipment slots, by the ability that gives them (AEqu); false once the unit is gone.</summary>
        internal bool HasEquipmentSlots()
        {
            return !IsGone && Runtime.World.AbilityLevel(Handle, ObjectTypes.FourCC("AEqu")) > 0;
        }

        /// <summary>Whether the unit can wear items: it has both the equipment slots (AEqu) and the bag (AIni), at its type or added in play; the game's UnitEquipItem answers false with one of them (seen 12-14).</summary>
        internal bool CanEquip()
        {
            return HasEquipmentSlots() && BagSizeOrZero() > 0;
        }

        /// <summary>Removes every item in the unit's 3.0 equipment slots and bag from the game, as the unit's pool keeps it.</summary>
        internal void RemoveGearItems()
        {
            if (HasEquipmentSlots())
            {
                foreach (var worn in Equipped)
                {
                    worn.Remove();
                }
            }

            if (BagSizeOrZero() > 0)
            {
                foreach (var bagged in Bag)
                {
                    bagged.Remove();
                }
            }
        }

        /// <summary>The size of the unit's 3.0 bag: 30 with AIni (seen 11-08), 0 without one or once the unit is gone.</summary>
        private int BagSizeOrZero()
        {
            return IsGone ? 0 : Runtime.World.BagSizeOf(Handle);
        }

        /// <summary>
        /// Puts an item class on sale in this shop, with a stock count and a most (AddItemToStock), or changes the count of one put
        /// on sale so. The game sells it only from a shop with Sell Items (Asid, as the Marketplace has; a development build reports
        /// one without), and never changes a good of the shop's own data (seen 11-08). A neutral passive shop takes a good sold
        /// out of its stock (Blizzard.j's RemovePurchasedItem, which every map runs), so it does not restock. Does nothing once
        /// the shop is gone.
        /// </summary>
        public void AddStock<T>(int count, int max) where T : Item
        {
            if (IsGone)
            {
                return;
            }

            if (Runtime.World.AbilityLevel(Handle, ObjectTypes.FourCC("Asid")) == 0)
            {
                Dev.Report(Names.NameOf(this) + ".AddStock", "the shop has no Sell Items (Asid), so the game sells nothing added to it");
            }

            UnitPool.Refuse(this, "AddStock");
            Runtime.World.AddStock(Handle, ObjectTypes.IdOf<T>(), count, max);
        }

        /// <summary>Takes an item class put on sale with AddStock off sale in this shop (RemoveItemFromStock); a good of the shop's own data stays. Does nothing once the shop is gone.</summary>
        public void RemoveStock<T>() where T : Item
        {
            if (!IsGone)
            {
                UnitPool.Refuse(this, "RemoveStock");
                Runtime.World.RemoveStock(Handle, ObjectTypes.IdOf<T>());
            }
        }

        /// <summary>
        /// Has this shop sell an item class to a player, as a click on the shop's button does (IssueNeutralImmediateOrderById), and
        /// returns the game's answer: true when the game took the order, false when it did not (nothing is paid then, and no sale
        /// event runs). The game needs a unit of the player's, with room for the item, beside the shop (taken at 300, refused at 350;
        /// with several near, where they stand decides which one, not their distance or the order they were made, seen 12-05; none other when its slots are full: the sale is refused, seen 12-04), the gold and lumber it costs, the good on sale (one of the shop's data or put on sale by AddStock) with some in
        /// stock, past its stock start delay (counted from the start of the game), and the shop not in its first 2 s. The sale
        /// runs inside the call: the gold and lumber are taken, <see cref="OnItemSold"/> runs, then the buyer picks the item up (seen
        /// 11-08, 11-30). False once the shop is gone.
        /// </summary>
        /// <param name="buyer">The player who buys and pays.</param>
        public bool Sell<T>(Player buyer) where T : Item
        {
            return Sell(ObjectTypes.IdOf<T>(), buyer);
        }

        /// <summary>Has this shop sell a unit class, a mercenary, to a player, as <c>Sell&lt;T&gt;</c> does for an item; the shop must list the unit in its Units Sold (a unit put on sale by code is sold by nobody, seen 11-08). It costs what the unit does (seen 11-08 for a hired mercenary: the cost, then the sale event); it takes its food at once, a hire past the food cap is refused with nothing paid, and it stands beside the shop (seen 12-04). OnUnitSold runs, with the unit made. False once the shop is gone.</summary>
        /// <param name="buyer">The player who buys and pays.</param>
        public bool SellUnit<T>(Player buyer) where T : Unit
        {
            return Sell(ObjectTypes.IdOf<T>(), buyer);
        }

        /// <summary>Has this shop sell the good of a type to a player, by its id, for an object known only from data, an item or a unit; as <c>Sell&lt;T&gt;</c>.</summary>
        /// <param name="typeId">The type id of the item or unit.</param>
        /// <param name="buyer">The player who buys and pays.</param>
        public bool Sell(int typeId, Player buyer)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.BuyFrom(buyer.Handle, Handle, typeId);
            Inbound.CodeOrders--;
            return taken;
        }
    }
}
