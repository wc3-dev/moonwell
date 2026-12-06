using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// The ability stats' effect: cooldown reduction, mana cost reduction and cast range scale every ability of a unit through core's scales, and
    /// cast speed divides the unit's cast point and backswing. All take effect from the next cast; a cooldown already running is not touched.
    /// A carried item's ability is the item's own instance, which the game keeps on the item: it is scaled while the unit carries the item, with
    /// the item's own numbers kept here, and given back at the drop, so that the next carrier's stats work on the item's own numbers (seen 12-05).
    /// A carried item is one in the six slots, in the 3.0 equipment slots or in the bag.
    /// </summary>
    internal sealed class AbilityStats
    {
        /// <summary>One ability of a carried item: its id and the item instance's own cooldown, mana cost and cast range at each level index, as they were before any scale.</summary>
        private sealed class OwnNumbers
        {
            internal int Id;

            internal float[] Cooldowns = new float[0];

            internal int[] ManaCosts = new int[0];

            internal float[] Ranges = new float[0];
        }

        /// <summary>A carried item taken in: who carries it and the own numbers of each ability it gives.</summary>
        private sealed class CarriedItem
        {
            internal unit Carrier = null!;

            internal readonly List<OwnNumbers> Abilities = new List<OwnNumbers>();
        }

        /// <summary>The units whose abilities were scaled, so that they are put back to 1 when the stats return to no change; a unit that carries an item taken in stays here too, as its own instance of an ability the item gives is left alone while it is carried.</summary>
        private readonly HashSet<Unit> scaled = new HashSet<Unit>();

        /// <summary>The game's equipment slots (head, chest, gloves, boots, two rings, primary, offhand and trinket).</summary>
        private const int EquipmentSlots = 9;

        /// <summary>The items taken in, by the game's handle, each with the own numbers of its abilities: an item that gives no ability is never kept, and one is forgotten at the drop that gives its numbers back.</summary>
        private readonly Dictionary<item, CarriedItem> items = new Dictionary<item, CarriedItem>();

        /// <summary>The items found to give their carrier no ability, so that it is not asked again at each change; forgotten at the drop, as the next carrier, or another place on the same one, may get the ability, and swept as the items are.</summary>
        private readonly HashSet<item> plain = new HashSet<item>();

        /// <summary>A unit's own cast point and backswing, kept from before the first change of its cast speed.</summary>
        private readonly Dictionary<Unit, float[]> ownCasting = new Dictionary<Unit, float[]>();

        /// <summary>Whether the abilities are being walked, so that the notice an ability's object first made sends does not start another walk.</summary>
        private bool walking;

        /// <summary>
        /// Puts the scales of every ability of the unit from its three stats, those of the abilities of the items it carries too; a unit whose stats are at no change, and never had one set, is not walked.
        /// An item carried is taken in when it is not yet (it was carried before the stats changed). The unit's own object of an ability that a carried item gives is left alone, as the game's calls on the unit reach only the item's instance then.
        /// </summary>
        internal void PutScales(Unit unit)
        {
            if (walking)
            {
                return;
            }

            var cooldown = Reading.Of(unit, Stat.CooldownReduction);
            var mana = Reading.Of(unit, Stat.ManaCostReduction);
            var range = Reading.Of(unit, Stat.CastRange);
            var none = cooldown == 0.0f && mana == 0.0f && range == 0.0f;
            if (none && !scaled.Contains(unit))
            {
                return;
            }

            if (unit.IsGone)
            {
                scaled.Remove(unit);
                ForgetItemsOf(unit.Handle);
                return;
            }

            var cooldownScale = 1.0f - cooldown / 100.0f;
            var manaScale = 1.0f - mana / 100.0f;
            var rangeScale = 1.0f + range / 100.0f;
            walking = true;
            var covered = false;
            try
            {
                var given = PutCarried(unit, cooldownScale, manaScale, rangeScale);
                covered = given.Count > 0;
                var abilities = unit.LiveAbilities;
                for (var i = 0; i < abilities.Count; i++)
                {
                    if (covered && given.Contains(abilities[i].Id))
                    {
                        continue;
                    }

                    abilities[i].CooldownScale = cooldownScale;
                    abilities[i].ManaCostScale = manaScale;
                    abilities[i].RangeScale = rangeScale;
                }
            }
            finally
            {
                walking = false;
            }

            if (none && !covered)
            {
                scaled.Remove(unit);
            }
            else
            {
                scaled.Add(unit);
            }
        }

        /// <summary>
        /// Hears that a unit picked up an item or dropped one, before any reaction of Moonwell's. A pick-up by a unit whose three stats are at no change, and that was never scaled, does nothing; otherwise the item is taken in and its abilities scaled.
        /// A drop gives the item's own numbers back and forgets it; the unit's abilities are put again a moment later (0 seconds), once the item is out of its list.
        /// An item whose instance can't be reached at its drop (an equipment item that went into the bag by hand) keeps its own numbers here until a later pick-up reaches it.
        /// </summary>
        internal void ItemMoved(unit carrier, item item, bool pickedUp)
        {
            if (pickedUp)
            {
                PickedUp(carrier, item);
            }
            else
            {
                Dropped(carrier, item);
            }
        }

        /// <summary>A unit picked an item up: when it has stats to apply, or was scaled, the item is taken in and its abilities put at their own numbers times the unit's scales.</summary>
        private void PickedUp(unit carrier, item item)
        {
            var unit = Unit.Of(carrier);
            if (unit == null || unit.IsGone)
            {
                return;
            }

            var cooldown = Reading.Of(unit, Stat.CooldownReduction);
            var mana = Reading.Of(unit, Stat.ManaCostReduction);
            var range = Reading.Of(unit, Stat.CastRange);
            if (cooldown == 0.0f && mana == 0.0f && range == 0.0f && !scaled.Contains(unit) && !items.ContainsKey(item))
            {
                return;
            }

            if (Take(carrier, item) && items.TryGetValue(item, out var carried))
            {
                carried.Carrier = carrier;
                Put(item, carried, 1.0f - cooldown / 100.0f, 1.0f - mana / 100.0f, 1.0f + range / 100.0f);
                scaled.Add(unit);
            }
        }

        /// <summary>A unit dropped an item: the item's own numbers go back on its abilities and it is forgotten, then the unit's abilities are put again a moment later.</summary>
        private void Dropped(unit carrier, item item)
        {
            plain.Remove(item);
            if (!items.TryGetValue(item, out var carried))
            {
                return;
            }

            if (Put(item, carried, 1.0f, 1.0f, 1.0f))
            {
                items.Remove(item);
            }

            var unit = Unit.Of(carrier);
            if (unit != null && !unit.IsGone)
            {
                unit.OwnAfter(0.0f, () => PutScales(unit));
            }
        }

        /// <summary>
        /// Takes an item in when it is not: reads the own numbers of every ability the item has an instance of, at each level index, from the abilities the unit has now (a helper ability is skipped, and an id once).
        /// Answers whether the item is taken in: false for an item that gives no ability, which is remembered as plain. Items the game has removed are swept out first.
        /// </summary>
        private bool Take(unit carrier, item item)
        {
            if (items.ContainsKey(item))
            {
                return true;
            }

            if (plain.Contains(item))
            {
                return false;
            }

            Sweep();
            var world = Runtime.World;
            var ids = world.AbilityIdsOf(carrier);
            var carried = new CarriedItem { Carrier = carrier };
            var seen = new List<int>();
            for (var i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                if (seen.Contains(id) || ObjectTypes.IsHelperAbility(id))
                {
                    continue;
                }

                seen.Add(id);
                if (!world.ItemHasAbility(item, id))
                {
                    continue;
                }

                var levels = world.ItemAbilityLevels(item, id);
                var own = new OwnNumbers { Id = id, Cooldowns = new float[levels], ManaCosts = new int[levels], Ranges = new float[levels] };
                for (var level = 0; level < levels; level++)
                {
                    own.Cooldowns[level] = world.ItemAbilityCooldown(item, id, level);
                    own.ManaCosts[level] = world.ItemAbilityManaCost(item, id, level);
                    own.Ranges[level] = world.ItemAbilityRange(item, id, level);
                }

                carried.Abilities.Add(own);
            }

            if (carried.Abilities.Count == 0)
            {
                plain.Add(item);
                return false;
            }

            items[item] = carried;
            return true;
        }

        /// <summary>Puts an item's own numbers times the scales on every level of each ability it has an instance of; with the scales at 1 that gives the own numbers back. The mana cost is rounded half up, as an ability's is. Answers whether every ability was reached.</summary>
        private static bool Put(item item, CarriedItem carried, float cooldownScale, float manaScale, float rangeScale)
        {
            var world = Runtime.World;
            var all = true;
            for (var i = 0; i < carried.Abilities.Count; i++)
            {
                var own = carried.Abilities[i];
                if (!world.ItemHasAbility(item, own.Id))
                {
                    all = false;
                    continue;
                }

                for (var level = 0; level < own.Cooldowns.Length; level++)
                {
                    world.SetItemAbilityCooldown(item, own.Id, level, own.Cooldowns[level] * cooldownScale);
                    world.SetItemAbilityManaCost(item, own.Id, level, (int)Math.Floor(own.ManaCosts[level] * manaScale + 0.5f));
                    world.SetItemAbilityRange(item, own.Id, level, own.Ranges[level] * rangeScale);
                }
            }

            return all;
        }

        /// <summary>
        /// Takes in each item in the unit's slots, equipment slots and bag that is not taken in, and puts the scales on the abilities of every one taken in; answers the ids of those abilities the items give now, whose unit-level objects are left alone.
        /// An item known to give no ability costs nothing more than reading its slot.
        /// </summary>
        private List<int> PutCarried(Unit unit, float cooldownScale, float manaScale, float rangeScale)
        {
            var given = new List<int>();
            var world = Runtime.World;
            var size = world.InventorySizeOf(unit.Handle);
            for (var slot = 0; slot < size; slot++)
            {
                PutOne(unit.Handle, world.ItemInSlot(unit.Handle, slot), cooldownScale, manaScale, rangeScale, given);
            }

            // A unit with the 3.0 bag: what it wears and what the bag holds are not in the six slots.
            var bag = size > 0 ? world.BagSizeOf(unit.Handle) : 0;
            if (bag > 0)
            {
                for (var slot = 0; slot < EquipmentSlots; slot++)
                {
                    PutOne(unit.Handle, world.ItemInEquipmentSlot(unit.Handle, slot), cooldownScale, manaScale, rangeScale, given);
                }

                for (var slot = 0; slot < bag; slot++)
                {
                    PutOne(unit.Handle, world.ItemInBagSlot(unit.Handle, slot), cooldownScale, manaScale, rangeScale, given);
                }
            }

            return given;
        }

        /// <summary>Takes in one carried item and puts the scales on its abilities, adding to given the ids of those it gives now.</summary>
        private void PutOne(unit carrier, item? held, float cooldownScale, float manaScale, float rangeScale, List<int> given)
        {
            if (held == null || !Take(carrier, held) || !items.TryGetValue(held, out var carried))
            {
                return;
            }

            carried.Carrier = carrier;
            Put(held, carried, cooldownScale, manaScale, rangeScale);
            for (var i = 0; i < carried.Abilities.Count; i++)
            {
                if (Runtime.World.ItemHasAbility(held, carried.Abilities[i].Id))
                {
                    given.Add(carried.Abilities[i].Id);
                }
            }
        }

        /// <summary>Forgets the items a unit that is gone carried: the game fires their drops after the unit leaves, and the item's instance is not seen then.</summary>
        private void ForgetItemsOf(unit carrier)
        {
            var gone = new List<item>();
            foreach (var pair in items)
            {
                if (pair.Value.Carrier == carrier)
                {
                    gone.Add(pair.Key);
                }
            }

            for (var i = 0; i < gone.Count; i++)
            {
                items.Remove(gone[i]);
            }
        }

        /// <summary>Forgets each item whose handle the game has removed (its type id reads 0), taken in or found plain, without a drop being heard, so that what is kept cannot grow for ever.</summary>
        private void Sweep()
        {
            var gone = new List<item>();
            foreach (var pair in items)
            {
                if (Runtime.World.ItemTypeId(pair.Key) == 0)
                {
                    gone.Add(pair.Key);
                }
            }

            foreach (var other in plain)
            {
                if (Runtime.World.ItemTypeId(other) == 0)
                {
                    gone.Add(other);
                }
            }

            for (var i = 0; i < gone.Count; i++)
            {
                items.Remove(gone[i]);
                plain.Remove(gone[i]);
            }
        }

        /// <summary>Puts the unit's cast point and backswing at its own numbers divided by 1 + cast speed / 100; the own numbers are read from the game at the first change and given back exactly when the cast speed returns to 0.</summary>
        internal void PutCastSpeed(Unit unit)
        {
            if (unit.IsGone)
            {
                ownCasting.Remove(unit);
                return;
            }

            var speed = 1.0f + Reading.Of(unit, Stat.CastSpeed) / 100.0f;
            var world = Runtime.World;
            if (!ownCasting.TryGetValue(unit, out var own))
            {
                if (speed == 1.0f)
                {
                    return;
                }

                own = new float[] { world.CastPointOf(unit.Handle), world.CastBackswingOf(unit.Handle) };
                ownCasting[unit] = own;
            }

            world.SetCastPoint(unit.Handle, own[0] / speed);
            world.SetCastBackswing(unit.Handle, own[1] / speed);
            if (speed == 1.0f)
            {
                ownCasting.Remove(unit);
            }
        }
    }
}
