namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Creates an item of a type at a place.</summary>
        item SpawnItem(int typeId, float x, float y);

        /// <summary>The type id of an item; 0 once the game has removed it.</summary>
        int ItemTypeId(item item);

        /// <summary>The name of an item in the reading player's language (GetItemName); empty once the game has removed it.</summary>
        string ItemNameOf(item item);

        /// <summary>Sets the name of one item (BlzSetItemName).</summary>
        void RenameItem(item item, string name);

        /// <summary>The tooltip of an item in the reading player's language (BlzGetItemTooltip); empty once the game has removed it.</summary>
        string ItemTooltipOf(item item);

        /// <summary>Sets the tooltip of one item (BlzSetItemTooltip).</summary>
        void SetItemTooltip(item item, string text);

        /// <summary>The extended tooltip of an item in the reading player's language (BlzGetItemExtendedTooltip); empty once the game has removed it.</summary>
        string ItemExtendedTooltipOf(item item);

        /// <summary>Sets the extended tooltip of one item (BlzSetItemExtendedTooltip).</summary>
        void SetItemExtendedTooltip(item item, string text);

        /// <summary>Removes an item from the world.</summary>
        void DeleteItem(item item);

        /// <summary>Puts an item type on sale in a shop with a stock count and a most (AddItemToStock).</summary>
        void AddStock(unit shop, int itemId, int count, int max);

        /// <summary>Takes an item type off sale in a shop (RemoveItemFromStock).</summary>
        void RemoveStock(unit shop, int itemId);

        /// <summary>Buys a good of a shop for a player, as a click on the shop's button does (IssueNeutralImmediateOrderById); the game's answer.</summary>
        bool BuyFrom(player buyer, unit shop, int typeId);

        /// <summary>The number of inventory slots of a unit.</summary>
        int InventorySizeOf(unit unit);

        /// <summary>The item in a slot of a unit's inventory (0-based); null when the slot is empty.</summary>
        item ItemInSlot(unit unit, int slot);

        /// <summary>Gives a unit an item to pick up into its inventory, which the game counts as a pick-up; the game's answer.</summary>
        bool GiveItem(unit unit, item item);

        /// <summary>Makes a unit drop an item from its inventory, which the game counts as a drop.</summary>
        void DropItem(unit unit, item item);

        /// <summary>Whether a unit has an item in its inventory.</summary>
        bool CarriesItem(unit unit, item item);

        /// <summary>Whether an item is in a unit's inventory, its 3.0 bag or its equipment slots.</summary>
        bool IsItemHeld(item item);

        /// <summary>Whether an item is a powerup, one the game uses up as a unit picks it up (a tome, a rune): IsItemIdPowerup on its type id. Asking IsInBag or IsEquipped about one in its pick-up crashes the game (seen 12-03).</summary>
        bool IsPowerup(item item);

        /// <summary>Whether an item is in a unit's 3.0 bag, not its inventory or equipment slots.</summary>
        bool IsInBag(item item);

        /// <summary>Whether an item is in a unit's 3.0 equipment slots (IsItemEquipped).</summary>
        bool IsEquipped(item item);

        /// <summary>Puts an item into a unit's equipment slots (UnitEquipItem).</summary>
        void EquipItem(unit unit, item item);

        /// <summary>Takes an item out of a unit's equipment slots into its bag (UnitUnequipItem).</summary>
        void UnequipItem(unit unit, item item);

        /// <summary>The item in an equipment slot of a unit, from 0; null when it is empty.</summary>
        item? ItemInEquipmentSlot(unit unit, int slot);

        /// <summary>The item in a slot of a unit's 3.0 bag, from 0; null when it is empty.</summary>
        item? ItemInBagSlot(unit unit, int slot);

        /// <summary>The size of a unit's 3.0 bag (UnitExtendedInventorySize); 0 without one.</summary>
        int BagSizeOf(unit unit);

        /// <summary>Moves an item a unit holds into a slot of its inventory, swapping it with the item there, with no event; the game's answer.</summary>
        bool MoveItemToSlot(unit unit, item item, int slot);

        /// <summary>The number of charges of an item.</summary>
        int ChargesOf(item item);

        /// <summary>Sets the number of charges of an item.</summary>
        void SetCharges(item item, int charges);

        /// <summary>The player that owns an item.</summary>
        player ItemOwnerOf(item item);

        /// <summary>Sets the player that owns an item, leaving the item's colour as it is.</summary>
        void SetItemOwner(item item, player player);

        /// <summary>The x of an item.</summary>
        float ItemX(item item);

        /// <summary>The y of an item.</summary>
        float ItemY(item item);

        /// <summary>Moves an item to a place.</summary>
        void MoveItem(item item, float x, float y);
    }
}
