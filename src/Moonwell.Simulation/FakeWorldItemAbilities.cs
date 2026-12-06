using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's item abilities: an item type gives abilities with their numbers, each item has its own instance of them while a unit holds it, and the instance's numbers stay with the item (seen 12-05).</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>One ability of an item: its id and its cooldown, mana cost and cast range at each level index.</summary>
        private sealed class ItemAbilityNumbers
        {
            public int Id;

            public readonly List<float> Cooldowns = new List<float>();

            public readonly List<int> ManaCosts = new List<int>();

            public readonly List<float> Ranges = new List<float>();
        }

        /// <summary>The abilities an item type gives, with the numbers its object data has, by item type id.</summary>
        private readonly Dictionary<int, List<ItemAbilityNumbers>> itemTypeAbilities = new Dictionary<int, List<ItemAbilityNumbers>>();

        /// <summary>The abilities of each item, made from its type's on first use: what a number set on an item stays on, whoever carries it.</summary>
        private readonly Dictionary<item, List<ItemAbilityNumbers>> itemAbilities = new Dictionary<item, List<ItemAbilityNumbers>>();

        /// <summary>When each item last went into a unit's slots, counted up: the item held last has the highest.</summary>
        private readonly Dictionary<item, int> heldStamps = new Dictionary<item, int>();

        private int heldCount;

        /// <summary>The item type ids that are consumables: one in a unit's 3.0 bag keeps its abilities' instances, and the unit has them (a wand, seen 12-05). An item of any other type has none there, as seen for an equipment item.</summary>
        public HashSet<int> ConsumableTypes { get; } = new HashSet<int>();

        /// <summary>Whether an item is of a consumable type and in a unit's bag.</summary>
        private bool BaggedConsumable(item item)
        {
            return bagged.Contains(item) && !equipped.Contains(item) && itemTypes.TryGetValue(item, out var typeId) && ConsumableTypes.Contains(typeId);
        }

        /// <summary>Gives an item type an ability, with its object data's cooldown, mana cost and cast range at a level index; the ability has as many levels as the highest index given plus one. Items of the type made afterwards, or not yet held, have an instance of it while a unit holds them; an item already held keeps the numbers it has.</summary>
        public void SetItemAbilityData(int itemTypeId, int abilityId, int levelIndex, float cooldown, int manaCost, float range)
        {
            if (!itemTypeAbilities.TryGetValue(itemTypeId, out var list))
            {
                list = new List<ItemAbilityNumbers>();
                itemTypeAbilities[itemTypeId] = list;
            }

            ItemAbilityNumbers? found = null;
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i].Id == abilityId)
                {
                    found = list[i];
                }
            }

            if (found == null)
            {
                found = new ItemAbilityNumbers { Id = abilityId };
                list.Add(found);
            }

            PutNumber(found.Cooldowns, levelIndex, cooldown);
            PutNumber(found.ManaCosts, levelIndex, manaCost);
            PutNumber(found.Ranges, levelIndex, range);
        }

        /// <summary>Sets a level index of a list of numbers, growing the list with 0 up to it.</summary>
        private static void PutNumber(List<float> numbers, int levelIndex, float value)
        {
            if (levelIndex < 0)
            {
                return;
            }

            while (numbers.Count <= levelIndex)
            {
                numbers.Add(0.0f);
            }

            numbers[levelIndex] = value;
        }

        /// <summary>Sets a level index of a list of numbers, growing the list with 0 up to it.</summary>
        private static void PutNumber(List<int> numbers, int levelIndex, int value)
        {
            if (levelIndex < 0)
            {
                return;
            }

            while (numbers.Count <= levelIndex)
            {
                numbers.Add(0);
            }

            numbers[levelIndex] = value;
        }

        /// <summary>The abilities of an item, copied from its type's the first time they are asked for; none for an item whose type gives none.</summary>
        private List<ItemAbilityNumbers> InstancesOf(item item)
        {
            if (itemAbilities.TryGetValue(item, out var own))
            {
                return own;
            }

            own = new List<ItemAbilityNumbers>();
            if (itemTypes.TryGetValue(item, out var typeId) && itemTypeAbilities.TryGetValue(typeId, out var given))
            {
                for (var i = 0; i < given.Count; i++)
                {
                    var copy = new ItemAbilityNumbers { Id = given[i].Id };
                    copy.Cooldowns.AddRange(given[i].Cooldowns);
                    copy.ManaCosts.AddRange(given[i].ManaCosts);
                    copy.Ranges.AddRange(given[i].Ranges);
                    own.Add(copy);
                }
            }

            itemAbilities[item] = own;
            return own;
        }

        /// <summary>Notes that an item went into a unit's slots now.</summary>
        private void StampHeld(item item)
        {
            heldCount++;
            heldStamps[item] = heldCount;
        }

        /// <summary>The items in a unit's slots and equipment slots, and the consumables in its bag, the one that went in last first.</summary>
        private List<item> HeldItemsNewestFirst(unit unit)
        {
            var held = new List<item>();
            var all = new List<item>();
            if (inventories.TryGetValue(unit, out var slots))
            {
                all.AddRange(slots);
            }

            all.AddRange(ListOf(gear, unit));
            all.AddRange(ListOf(bags, unit).FindAll(BaggedConsumable));
            for (var i = 0; i < all.Count; i++)
            {
                var carried = all[i];
                if (carried == null)
                {
                    continue;
                }

                var stamp = StampOf(carried);
                var at = 0;
                while (at < held.Count && StampOf(held[at]) >= stamp)
                {
                    at++;
                }

                held.Insert(at, carried);
            }

            return held;
        }

        /// <summary>When an item last went into a unit's slots, counted up; 0 for one nobody knows put there.</summary>
        private int StampOf(item item)
        {
            return heldStamps.TryGetValue(item, out var stamp) ? stamp : 0;
        }

        /// <summary>The instance of an ability that the unit's own ability calls reach: the one of the item held last that gives it, as in the game, where it covers an ability the unit had before (seen 12-05); null when no carried item gives it.</summary>
        private ItemAbilityNumbers? NewestItemInstance(unit unit, int abilityId)
        {
            if (itemTypeAbilities.Count == 0)
            {
                return null;
            }

            var held = HeldItemsNewestFirst(unit);
            for (var i = 0; i < held.Count; i++)
            {
                var instance = HeldInstance(held[i], abilityId);
                if (instance != null)
                {
                    return instance;
                }
            }

            return null;
        }

        /// <summary>An item's instance of an ability, whether or not the item is held; null when its type does not give it.</summary>
        private ItemAbilityNumbers? HeldInstance(item item, int abilityId)
        {
            var instances = InstancesOf(item);
            for (var i = 0; i < instances.Count; i++)
            {
                if (instances[i].Id == abilityId)
                {
                    return instances[i];
                }
            }

            return null;
        }

        /// <summary>An item's instance of an ability while a unit holds the item in its slots, wears it or has it in its bag as a consumable (<see cref="ConsumableTypes"/>); null on the ground, as the game answers nothing there (seen 12-05), and for any other item in the bag.</summary>
        private ItemAbilityNumbers? ItemInstance(item item, int abilityId)
        {
            return InSlots(item) || equipped.Contains(item) || BaggedConsumable(item) ? HeldInstance(item, abilityId) : null;
        }

        /// <summary>Whether an item has an instance of an ability: a unit holds it and its type gives the ability.</summary>
        public bool ItemHasAbility(item item, int abilityId)
        {
            return ItemInstance(item, abilityId) != null;
        }

        /// <summary>The number of levels of an item's instance of an ability; 0 when it has none.</summary>
        public int ItemAbilityLevels(item item, int abilityId)
        {
            var instance = ItemInstance(item, abilityId);
            return instance == null ? 0 : instance.Cooldowns.Count;
        }

        /// <summary>The full cooldown of an item's instance of an ability at a level index; 0 when it has none.</summary>
        public float ItemAbilityCooldown(item item, int abilityId, int levelIndex)
        {
            var instance = ItemInstance(item, abilityId);
            return instance != null && levelIndex >= 0 && levelIndex < instance.Cooldowns.Count ? instance.Cooldowns[levelIndex] : 0.0f;
        }

        /// <summary>Sets the full cooldown of an item's instance of an ability at a level index; nothing when it has none.</summary>
        public void SetItemAbilityCooldown(item item, int abilityId, int levelIndex, float seconds)
        {
            var instance = ItemInstance(item, abilityId);
            if (instance != null)
            {
                PutNumber(instance.Cooldowns, levelIndex, seconds);
            }
        }

        /// <summary>The mana cost of an item's instance of an ability at a level index; 0 when it has none.</summary>
        public int ItemAbilityManaCost(item item, int abilityId, int levelIndex)
        {
            var instance = ItemInstance(item, abilityId);
            return instance != null && levelIndex >= 0 && levelIndex < instance.ManaCosts.Count ? instance.ManaCosts[levelIndex] : 0;
        }

        /// <summary>Sets the mana cost of an item's instance of an ability at a level index; nothing when it has none.</summary>
        public void SetItemAbilityManaCost(item item, int abilityId, int levelIndex, int mana)
        {
            var instance = ItemInstance(item, abilityId);
            if (instance != null)
            {
                PutNumber(instance.ManaCosts, levelIndex, mana);
            }
        }

        /// <summary>The cast range of an item's instance of an ability at a level index; 0 when it has none.</summary>
        public float ItemAbilityRange(item item, int abilityId, int levelIndex)
        {
            var instance = ItemInstance(item, abilityId);
            return instance != null && levelIndex >= 0 && levelIndex < instance.Ranges.Count ? instance.Ranges[levelIndex] : 0.0f;
        }

        /// <summary>Sets the cast range of an item's instance of an ability at a level index; nothing when it has none.</summary>
        public void SetItemAbilityRange(item item, int abilityId, int levelIndex, float range)
        {
            var instance = ItemInstance(item, abilityId);
            if (instance != null)
            {
                PutNumber(instance.Ranges, levelIndex, range);
            }
        }
    }
}
