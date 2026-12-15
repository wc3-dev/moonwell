using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's unit and player reads a map asks of the game: a unit's food and a mine's gold, and a player's units.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The food each unit uses, from its type's object data when it was made while a Simulation plays, else as SetFoodUsed set it.</summary>
        private readonly Dictionary<unit, int> foods = new Dictionary<unit, int>();

        /// <summary>The gold each mine holds, from its Gold Mine ability's Max Gold when it was made while a Simulation plays, else as SetResources set it.</summary>
        private readonly Dictionary<unit, int> resources = new Dictionary<unit, int>();

        /// <summary>The food a unit uses; 0 until set, or its type's food cost for a unit made while a Simulation plays.</summary>
        public int FoodUsedOf(unit unit)
        {
            return KeptWhole(foods, unit);
        }

        /// <summary>Sets the food a unit uses, as its type's food cost gives it in the game.</summary>
        public void SetFoodUsed(unit unit, int food)
        {
            foods[unit] = food;
        }

        /// <summary>The gold a mine holds; 0 until set, or its Gold Mine ability's Max Gold for a mine made while a Simulation plays.</summary>
        public int ResourcesOf(unit unit)
        {
            return KeptWhole(resources, unit);
        }

        /// <summary>Sets the gold a mine holds.</summary>
        public void SetResources(unit unit, int amount)
        {
            NoteGone(unit);
            resources[unit] = amount;
        }

        /// <summary>The units the world made that a player owns and the game has not removed, dead ones too, in the order made.</summary>
        public List<unit> UnitsOf(player player)
        {
            var slot = SlotOf(player);
            var found = new List<unit>();
            for (var i = 0; i < madeUnits.Count; i++)
            {
                var made = madeUnits[i];
                if (UnitSlot(made) == slot && !vanishedUnits.Contains(made) && !RemovedUnits.Contains(made) && !ownerless.Contains(made))
                {
                    found.Add(made);
                }
            }

            return found;
        }

        /// <summary>A whole number kept for a unit; 0 when none was set, and once the game has removed it.</summary>
        private int KeptWhole(Dictionary<unit, int> values, unit unit)
        {
            NoteGone(unit);
            if (vanishedUnits.Contains(unit))
            {
                return 0;
            }

            return values.TryGetValue(unit, out var value) ? value : 0;
        }

        /// <summary>The units in the world within a radius of a place, centre to centre, alive or dead, in the order made; a hidden or loaded unit and one with Locust is not found, as the game's (seen 11-03 for Locust, 11-08 for a loaded unit); a removed unit is not seen, in the instant of its removal too (seen 10-02), and its place is not read.</summary>
        public List<unit> UnitsInRange(float x, float y, float radius)
        {
            var found = new List<unit>();
            UnitsInRange(x, y, radius, found);
            return found;
        }

        /// <summary>The units UnitsInRange gives, into a list, cleared first.</summary>
        public void UnitsInRange(float x, float y, float radius, List<unit> into)
        {
            into.Clear();
            foreach (var made in madeUnits)
            {
                if (unitTypes[made] == 0 || RemovedUnits.Contains(made) || HiddenUnits.Contains(made) || LoadedIn.ContainsKey(made) || AbilityLevel(made, LocustAbility) > 0)
                {
                    continue;
                }

                var dx = UnitX(made) - x;
                var dy = UnitY(made) - y;
                if (dx * dx + dy * dy <= radius * radius)
                {
                    into.Add(made);
                }
            }
        }

        /// <summary>A copy of every unit in the world now: those in PlacedUnits, then those SpawnUnit made (the runtime's Unit.Create too) in the order made; dead, hidden, Locust and loaded ones too, as the game's enumeration over every player slot finds them (seen 10-17 for hidden and Locust units and corpses; a loaded unit is not checked), and none the game has removed.</summary>
        public List<unit> UnitsInWorld()
        {
            var found = new List<unit>();
            foreach (var placed in PlacedUnits)
            {
                if (InWorldNow(placed))
                {
                    found.Add(placed);
                }
            }

            var listed = new HashSet<unit>();
            foreach (var placed in PlacedUnits)
            {
                listed.Add(placed);
            }

            for (var i = 0; i < madeUnits.Count; i++)
            {
                var made = madeUnits[i];
                if (spawnedUnits.Contains(made) && !listed.Contains(made) && InWorldNow(made))
                {
                    found.Add(made);
                }
            }

            return found;
        }

        /// <summary>Whether the game has not removed a unit: it is not one the runtime removed, and its type id still reads.</summary>
        private bool InWorldNow(unit unit)
        {
            return !RemovedUnits.Contains(unit) && !vanishedUnits.Contains(unit) && !(unitTypes.TryGetValue(unit, out var typeId) && typeId == 0);
        }

        /// <summary>A copy of the items on the ground now: those in PlacedItems as a test lists them, then those the world made or moved (Item.Create, a drop, a move), in the order they first got a place; none that is removed, each once, and of the made ones none a unit carries (in its slots or bag), as the game's EnumItemsInRect does not list one (seen 11-02).</summary>
        public List<item> ItemsInWorld()
        {
            var found = new List<item>();
            var listed = new HashSet<item>();
            foreach (var placed in PlacedItems)
            {
                if (listed.Add(placed) && !IsVanished(placed))
                {
                    found.Add(placed);
                }
            }

            foreach (var laid in itemsLaid)
            {
                if (listed.Add(laid) && !IsVanished(laid) && !IsCarried(laid))
                {
                    found.Add(laid);
                }
            }

            return found;
        }

        /// <summary>Whether an item is removed or vanished. Makes no call the fake counts.</summary>
        private bool IsVanished(item item)
        {
            return vanishedItems.Contains(item) || (itemTypes.TryGetValue(item, out var typeId) && typeId == 0);
        }

        /// <summary>Whether a unit carries an item, in its slots, bag or equipment. Makes no call the fake counts.</summary>
        private bool IsCarried(item item)
        {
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

        /// <summary>Gives an item a place on the ground, and notes the order in which items first get one (ItemsInWorld).</summary>
        private void PutItemPlace(item item, float[] place)
        {
            if (!itemPlaces.ContainsKey(item))
            {
                itemsLaid.Add(item);
            }

            itemPlaces[item] = place;
        }

        /// <summary>Clears the list and fills it with the items the fake made or moved, in the order made, that have not vanished and whose place lies in the rect, its edges in.</summary>
        public void ItemsInRect(float minX, float minY, float maxX, float maxY, List<item> found)
        {
            found.Clear();
            foreach (var entry in itemPlaces)
            {
                if (vanishedItems.Contains(entry.Key))
                {
                    continue;
                }

                var place = entry.Value;
                if (place[0] >= minX && place[0] <= maxX && place[1] >= minY && place[1] <= maxY)
                {
                    found.Add(entry.Key);
                }
            }
        }

        /// <summary>A copy of the destructables in the world now: those in PlacedDestructables, then those SpawnDestructable made (Destructable.Create) in the order made; dead ones too, as the game's EnumDestructablesInRect over the world finds a dead tree (seen 10-26), and none that is removed; each once.</summary>
        public List<destructable> DestructablesInWorld()
        {
            var found = new List<destructable>();
            var listed = new HashSet<destructable>();
            foreach (var placed in PlacedDestructables)
            {
                if (listed.Add(placed) && !(destructableTypes.TryGetValue(placed, out var typeId) && typeId == 0))
                {
                    found.Add(placed);
                }
            }

            foreach (var spawned in spawnedDestructables)
            {
                if (listed.Add(spawned) && destructableTypes[spawned] != 0)
                {
                    found.Add(spawned);
                }
            }

            return found;
        }

        /// <summary>Clears the list and fills it with the destructables the fake made, in the order made, that the game has not removed and whose place (100, -50 unless placed) lies in the rect, its edges in; counts the call in RectSearches.</summary>
        public void DestructablesInRect(float minX, float minY, float maxX, float maxY, List<destructable> found)
        {
            RectSearches++;
            found.Clear();
            for (var i = 0; i < madeDestructables.Count; i++)
            {
                var each = madeDestructables[i];
                if (destructableTypes[each] == 0)
                {
                    continue;
                }

                var x = 100f;
                var y = -50f;
                if (destructablePlaces.TryGetValue(each, out var place))
                {
                    x = place[0];
                    y = place[1];
                }

                if (x >= minX && x <= maxX && y >= minY && y <= maxY)
                {
                    found.Add(each);
                }
            }
        }

        /// <summary>Whether a destructable type is in TreeTypes: no type is a tree unless a test says so, as in a map built without the build's table of them.</summary>
        public bool IsTreeType(int typeId)
        {
            return TreeTypes.Contains(typeId);
        }
    }
}
