namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>Creates an item of a type at a place.</summary>
        public item SpawnItem(int typeId, float x, float y)
        {
            return Natives.CreateItem(typeId, x, y);
        }

        /// <summary>The type id of an item; 0 once the game has removed it.</summary>
        public int ItemTypeId(item item)
        {
            return Natives.GetItemTypeId(item);
        }

        /// <summary>The name of an item, from the game: GetItemName.</summary>
        public string ItemNameOf(item item)
        {
            return Natives.GetItemName(item);
        }

        /// <summary>Sets the name of one item: BlzSetItemName.</summary>
        public void RenameItem(item item, string name)
        {
            Natives.BlzSetItemName(item, name);
        }

        /// <summary>The tooltip of an item, from the game: BlzGetItemTooltip.</summary>
        public string ItemTooltipOf(item item)
        {
            return Natives.BlzGetItemTooltip(item);
        }

        /// <summary>Sets the tooltip of one item: BlzSetItemTooltip.</summary>
        public void SetItemTooltip(item item, string text)
        {
            Natives.BlzSetItemTooltip(item, text);
        }

        /// <summary>The extended tooltip of an item, from the game: BlzGetItemExtendedTooltip.</summary>
        public string ItemExtendedTooltipOf(item item)
        {
            return Natives.BlzGetItemExtendedTooltip(item);
        }

        /// <summary>Sets the extended tooltip of one item: BlzSetItemExtendedTooltip.</summary>
        public void SetItemExtendedTooltip(item item, string text)
        {
            Natives.BlzSetItemExtendedTooltip(item, text);
        }

        /// <summary>Removes an item from the world.</summary>
        public void DeleteItem(item item)
        {
            Natives.RemoveItem(item);
        }

        /// <summary>The number of inventory slots of a unit, from the game.</summary>
        public int InventorySizeOf(unit unit)
        {
            return Natives.UnitInventorySize(unit);
        }

        /// <summary>The item in a slot of a unit's inventory, from the game.</summary>
        public item ItemInSlot(unit unit, int slot)
        {
            return Natives.UnitItemInSlot(unit, slot);
        }

        /// <summary>Gives a unit an item: UnitAddItem.</summary>
        public bool GiveItem(unit unit, item item)
        {
            return Natives.UnitAddItem(unit, item);
        }

        /// <summary>Takes an item out of a unit's inventory and drops it where the unit stands: UnitRemoveItem.</summary>
        public void DropItem(unit unit, item item)
        {
            Natives.UnitRemoveItem(unit, item);
        }

        /// <summary>Whether a unit has an item in its inventory: UnitHasItem.</summary>
        [InStep("UnitHasItem only reads whether the unit holds the item, though the native layer marks it [ChangesState]")]
        public bool CarriesItem(unit unit, item item)
        {
            return Natives.UnitHasItem(unit, item);
        }

        /// <summary>Whether an item is in a unit's inventory, bag or equipment slots: IsItemOwned.</summary>
        public bool IsItemHeld(item item)
        {
            return Natives.IsItemOwned(item);
        }

        /// <summary>Whether an item is a powerup: IsItemIdPowerup on its type id, which is safe inside its pick-up, where IsItemInBag and IsItemEquipped crash the game (seen 12-03).</summary>
        public bool IsPowerup(item item)
        {
            return Natives.IsItemIdPowerup(Natives.GetItemTypeId(item));
        }

        /// <summary>Whether an item is in a unit's 3.0 bag: IsItemInBag.</summary>
        public bool IsInBag(item item)
        {
            return Natives.IsItemInBag(item);
        }

        /// <summary>Moves an item a unit holds into a slot, swapping it with the item there: UnitDropItemSlot.</summary>
        public bool MoveItemToSlot(unit unit, item item, int slot)
        {
            return Natives.UnitDropItemSlot(unit, item, slot);
        }

        /// <summary>The charges of an item, from the game.</summary>
        public int ChargesOf(item item)
        {
            return Natives.GetItemCharges(item);
        }

        /// <summary>Sets the charges of an item: SetItemCharges.</summary>
        public void SetCharges(item item, int charges)
        {
            Natives.SetItemCharges(item, charges);
        }

        /// <summary>The player that owns an item, from the game.</summary>
        public player ItemOwnerOf(item item)
        {
            return Natives.GetItemPlayer(item);
        }

        /// <summary>Sets the owner of an item without changing its colour: SetItemPlayer.</summary>
        public void SetItemOwner(item item, player player)
        {
            Natives.SetItemPlayer(item, player, false);
        }

        /// <summary>The x of an item, from the game.</summary>
        public float ItemX(item item)
        {
            return Natives.GetItemX(item);
        }

        /// <summary>The y of an item, from the game.</summary>
        public float ItemY(item item)
        {
            return Natives.GetItemY(item);
        }

        /// <summary>Moves an item to a place: SetItemPosition.</summary>
        public void MoveItem(item item, float x, float y)
        {
            Natives.SetItemPosition(item, x, y);
        }

        /// <summary>Whether an item is in a unit's 3.0 equipment slots: IsItemEquipped.</summary>
        public bool IsEquipped(item item)
        {
            return Natives.IsItemEquipped(item);
        }

        /// <summary>Puts an item into a unit's equipment slots.</summary>
        public void EquipItem(unit unit, item item)
        {
            Natives.UnitEquipItem(unit, item);
        }

        /// <summary>Takes an item out of a unit's equipment slots into its bag.</summary>
        public void UnequipItem(unit unit, item item)
        {
            Natives.UnitUnequipItem(unit, item);
        }

        /// <summary>The item in an equipment slot of a unit: UnitItemInEquipmentSlot.</summary>
        public item? ItemInEquipmentSlot(unit unit, int slot)
        {
            return Natives.UnitItemInEquipmentSlot(unit, Natives.ConvertLoadoutSlot(slot));
        }

        /// <summary>The item in a slot of a unit's bag: UnitItemInBagSlot.</summary>
        public item? ItemInBagSlot(unit unit, int slot)
        {
            return Natives.UnitItemInBagSlot(unit, slot);
        }

        /// <summary>The size of a unit's 3.0 bag: UnitExtendedInventorySize.</summary>
        public int BagSizeOf(unit unit)
        {
            return Natives.UnitExtendedInventorySize(unit);
        }

        /// <summary>Puts an item type on sale in a shop with a stock count and a most.</summary>
        public void AddStock(unit shop, int itemId, int count, int max)
        {
            Natives.AddItemToStock(shop, itemId, count, max);
        }

        /// <summary>Takes an item type off sale in a shop.</summary>
        public void RemoveStock(unit shop, int itemId)
        {
            Natives.RemoveItemFromStock(shop, itemId);
        }

        /// <summary>Buys a good of a shop for a player: IssueNeutralImmediateOrderById.</summary>
        public bool BuyFrom(player buyer, unit shop, int typeId)
        {
            return Natives.IssueNeutralImmediateOrderById(buyer, shop, typeId);
        }
    }
}
