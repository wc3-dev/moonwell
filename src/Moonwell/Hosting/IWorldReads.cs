using System.Collections.Generic;

namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Every unit in the world.</summary>
        List<unit> UnitsInWorld();

        /// <summary>Every unit a player owns, as GroupEnumUnitsOfPlayer gives them: hidden ones and dead ones not yet gone too.</summary>
        List<unit> UnitsOf(player player);

        /// <summary>Every item in the world.</summary>
        List<item> ItemsInWorld();

        /// <summary>Clears the list and fills it with the items the game lists in a rect (EnumItemsInRect), in its order; a caller pads the rect by a cell and keeps the items whose place is inside.</summary>
        void ItemsInRect(float minX, float minY, float maxX, float maxY, List<item> found);

        /// <summary>Every destructable in the world.</summary>
        List<destructable> DestructablesInWorld();

        /// <summary>Clears the list and fills it with the destructables the game lists in a rect (EnumDestructablesInRect), in its order: one is listed by the 32 cell that holds its place, so a caller pads the rect by a cell.</summary>
        void DestructablesInRect(float minX, float minY, float maxX, float maxY, List<destructable> found);

        /// <summary>Whether a destructable type is a tree, by the table of tree types the build writes into the map's object Lua; false for a map built without it.</summary>
        bool IsTreeType(int typeId);

        /// <summary>The food a unit uses: GetUnitFoodUsed.</summary>
        int FoodUsedOf(unit unit);

        /// <summary>The gold a mine holds: GetResourceAmount.</summary>
        int ResourcesOf(unit unit);

        /// <summary>Sets the gold a mine holds: SetResourceAmount.</summary>
        void SetResources(unit unit, int amount);

        /// <summary>The units within a radius of a place, as the game finds them, in a new list.</summary>
        List<unit> UnitsInRange(float x, float y, float radius);

        /// <summary>The units within a radius of a place, as the game finds them, into a list the caller keeps, cleared first.</summary>
        void UnitsInRange(float x, float y, float radius, List<unit> into);
    }
}
