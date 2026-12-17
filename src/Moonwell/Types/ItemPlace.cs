namespace Moonwell
{
    /// <summary>Where an item is (decision 215): on the ground, in a unit's six inventory slots, in its 3.0 bag, or in its equipment slots.</summary>
    public enum ItemPlace
    {
        /// <summary>On the ground, or gone.</summary>
        Ground = 0,

        /// <summary>In a unit's inventory, its six slots.</summary>
        Inventory = 1,

        /// <summary>In a unit's 3.0 bag, where its abilities do nothing (seen 11-03).</summary>
        Bag = 2,

        /// <summary>In a unit's 3.0 equipment slots.</summary>
        Equipped = 3,
    }
}
