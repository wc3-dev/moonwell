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

        /// <summary>A unit starts an attack: one bit for the attacker's and the attacked unit's own reactions and their components', and the map components' OnUnitAttacked.</summary>
        internal const int OnAttack = 1024;

        /// <summary>A unit uses an item (the game's use-item event): one bit for the unit's and its components' OnItemUsed and the map components' OnItemUsed.</summary>
        internal const int OnItemUse = 2048;

        /// <summary>A unit starts to cast a spell (the game's channel event): one bit for the unit's and its components' OnCasting and the map components' OnUnitCasting.</summary>
        internal const int OnCastStart = 4096;

        /// <summary>A unit changes hands: one bit for the unit's and its components' OnOwnerChanged and the map components' OnUnitOwnerChanged.</summary>
        internal const int OnOwnerChange = 8192;

        /// <summary>A building starts or cancels training a unit type, or finishes training a unit: the map components' OnTrainStarted, OnTrainCancelled and OnTrained. The building's own OnTrained keeps OnTrained.</summary>
        internal const int OnMapTrain = 16384;

        /// <summary>A hero is revived (the game's hero revive finish event): one bit for the hero's and its components' OnRevived and the map components' OnHeroRevived.</summary>
        internal const int OnRevive = 32768;

        /// <summary>A unit's cast ends (the game's end-of-cast event): one bit for the unit's and its components' OnCastEnded and the map components' OnUnitCastEnded.</summary>
        internal const int OnCastEnd = 65536;

        /// <summary>A unit's type changes (a morph, a building's upgrade): one bit for the unit's and its components' OnTypeChanged and the map components' OnUnitTypeChanged.</summary>
        internal const int OnTypeChange = 131072;
    }
}
