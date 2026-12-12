using System.Collections.Generic;

namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>The items the last ItemsInWorld call has found.</summary>
        private List<item> foundItems = new List<item>();

        /// <summary>The destructables the last DestructablesInWorld call has found.</summary>
        private List<destructable> foundDestructables = new List<destructable>();

        /// <summary>The rect DestructablesInRect lists in, made on its first call and moved to each call's rect after.</summary>
        private rect? searchRect;

        /// <summary>Every unit a player owns: GroupEnumUnitsOfPlayer, which hidden units are in too.</summary>
        public List<unit> UnitsOf(player player)
        {
            var group = Natives.CreateGroup();
            Natives.GroupEnumUnitsOfPlayer(group, player, null);
            var count = Natives.BlzGroupGetSize(group);
            var units = new List<unit>(count);
            for (var i = 0; i < count; i++)
            {
                units.Add(Natives.BlzGroupUnitAt(group, i));
            }

            Natives.DestroyGroup(group);
            return units;
        }

        /// <summary>Every unit in the world, by player slot: the world's rect misses hidden and Locust units, a player's units do not.</summary>
        public List<unit> UnitsInWorld()
        {
            var group = Natives.CreateGroup();
            var units = new List<unit>();
            for (var slot = 0; slot < Natives.bj_MAX_PLAYER_SLOTS; slot++)
            {
                Natives.GroupEnumUnitsOfPlayer(group, Natives.Player(slot), null);
                var count = Natives.BlzGroupGetSize(group);
                for (var i = 0; i < count; i++)
                {
                    units.Add(Natives.BlzGroupUnitAt(group, i));
                }

                Natives.GroupClear(group);
            }

            Natives.DestroyGroup(group);
            return units;
        }

        /// <summary>Every item in the world.</summary>
        public List<item> ItemsInWorld()
        {
            foundItems = new List<item>();
            Natives.EnumItemsInRect(bounds, null, CollectItem);
            return foundItems;
        }

        /// <summary>The items the game lists in a rect, through the rect kept for these calls.</summary>
        public void ItemsInRect(float minX, float minY, float maxX, float maxY, List<item> found)
        {
            found.Clear();
            if (searchRect == null)
            {
                searchRect = Natives.Rect(minX, minY, maxX, maxY);
            }
            else
            {
                Natives.SetRect(searchRect, minX, minY, maxX, maxY);
            }

            var outer = foundItems;
            foundItems = found;
            Natives.EnumItemsInRect(searchRect, null, CollectItem);
            foundItems = outer;
        }

        /// <summary>Every destructable in the world.</summary>
        public List<destructable> DestructablesInWorld()
        {
            foundDestructables = new List<destructable>();
            Natives.EnumDestructablesInRect(bounds, null, CollectDestructable);
            return foundDestructables;
        }

        /// <summary>The destructables the game lists in a rect, through a rect kept for these calls and moved to each one.</summary>
        public void DestructablesInRect(float minX, float minY, float maxX, float maxY, List<destructable> found)
        {
            found.Clear();
            if (searchRect == null)
            {
                searchRect = Natives.Rect(minX, minY, maxX, maxY);
            }
            else
            {
                Natives.SetRect(searchRect, minX, minY, maxX, maxY);
            }

            var outer = foundDestructables;
            foundDestructables = found;
            Natives.EnumDestructablesInRect(searchRect, null, CollectDestructable);
            foundDestructables = outer;
        }

        /// <summary>Whether a destructable type is a tree, by the table the build wrote.</summary>
        public bool IsTreeType(int typeId) => TreeTypeOf(typeId);

        // MoonwellTrees = { [typeId] = true }, written by the build only for a map that calls IsTree or references the
        // interactions package; a read of a table makes nothing. False when there is no table or no entry (a template gives nil
        // for a missing table otherwise).
        /// @CSharpLua.Template = "(MoonwellTrees ~= nil and MoonwellTrees[{0}] == true)"
        private static bool TreeTypeOf(int typeId)
        {
            return false;
        }

        /// <summary>The food a unit uses: GetUnitFoodUsed.</summary>
        public int FoodUsedOf(unit unit)
        {
            return Natives.GetUnitFoodUsed(unit);
        }

        /// <summary>The gold a mine holds: GetResourceAmount.</summary>
        public int ResourcesOf(unit unit)
        {
            return Natives.GetResourceAmount(unit);
        }

        /// <summary>Sets the gold a mine holds: SetResourceAmount.</summary>
        public void SetResources(unit unit, int amount)
        {
            Natives.SetResourceAmount(unit, amount);
        }

        /// <summary>The group UnitsInRange enumerates into, made on first use and kept.</summary>
        private group? rangeGroup;

        /// <summary>The units within a radius of a place: GroupEnumUnitsInRange.</summary>
        public List<unit> UnitsInRange(float x, float y, float radius)
        {
            var units = new List<unit>();
            UnitsInRange(x, y, radius, units);
            return units;
        }

        /// <summary>The units within a radius of a place, into a list, cleared first: GroupEnumUnitsInRange.</summary>
        public void UnitsInRange(float x, float y, float radius, List<unit> into)
        {
            rangeGroup ??= Natives.CreateGroup();
            Natives.GroupEnumUnitsInRange(rangeGroup, x, y, radius, null);
            into.Clear();
            var count = Natives.BlzGroupGetSize(rangeGroup);
            for (var i = 0; i < count; i++)
            {
                into.Add(Natives.BlzGroupUnitAt(rangeGroup, i));
            }

            Natives.GroupClear(rangeGroup);
        }

        /// <summary>Adds the item the enumeration is at to the items ItemsInWorld returns.</summary>
        private void CollectItem()
        {
            foundItems.Add(Natives.GetEnumItem());
        }

        /// <summary>Adds the destructable the enumeration is at to the destructables DestructablesInWorld returns.</summary>
        private void CollectDestructable()
        {
            foundDestructables.Add(Natives.GetEnumDestructable());
        }
    }
}
