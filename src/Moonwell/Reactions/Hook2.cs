namespace Moonwell
{
    /// <summary>The second word of reaction bits, for those added once Hook was full; a class's Mask2 holds them. A game integer is 32 bits, so a long would not hold more.</summary>
    internal static class Hook2
    {
        /// <summary>A research starts, is cancelled or finishes, or a shop sells: one bit for the upgrade classes', the units' and their components' reactions (decisions 213 and 214).</summary>
        internal const int OnResearchOrSale = 1;

        /// <summary>A stat's total changes on a unit or a player: one bit for the unit's and its components' OnStatChanged and the game and player components' OnUnitStatChanged and OnPlayerStatChanged.</summary>
        internal const int OnStatChanged = 2;

        /// <summary>A building's construction starts, is cancelled or finishes: one bit for the building's, its components' and the map components' three reactions (J55).</summary>
        internal const int OnConstruction = 4;

        /// <summary>A building finishes training a unit: the building's and its components' OnTrained (J55).</summary>
        internal const int OnTrained = 8;

        /// <summary>A worker brings in gold or lumber: the building's, its components' and the map components' OnDelivered (J109).</summary>
        internal const int OnDelivered = 16;

        /// <summary>A unit's pet changes: one bit for the unit's and its components' OnPetChanged and the map components' OnUnitPetChanged (J71).</summary>
        internal const int OnPetChanged = 32;

        /// <summary>A unit picks up or drops an item, as the map components' OnItemPickedUp and OnItemDropped hear it for any unit and item, with or without a class (J299). The unit's and the item's own reactions have their own bits in Hook.</summary>
        internal const int OnMapItem = 64;

        /// <summary>A shop sells an item, as the map components' OnItemSold hears it for any shop and item (J299). The shop's own reaction has OnResearchOrSale.</summary>
        internal const int OnMapSale = 128;

        /// <summary>A building's own upgrade (a Town Hall's tier) starts, is cancelled or finishes: one bit for the building's, its components' and the map components' three reactions.</summary>
        internal const int OnUpgrade = 256;

        /// <summary>A unit leaves the game: the map components' OnUnitRemoved.</summary>
        internal const int OnUnitRemoved = 512;
    }
}
