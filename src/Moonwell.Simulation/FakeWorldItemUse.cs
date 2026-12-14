using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's play of an item used on a target or at a place: the unit walks into the item ability's range, then the cast comes.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>
        /// A played unit is ordered to use an item on a target or at a place. The order is its slot's (852008 plus the slot, no order
        /// event, seen 11-03), answered true at once as the game answers it (seen 12-14, bar the place use's false, already recorded).
        /// The unit has no hold: it walks into the range of the item's ability if it is not in it, and casts no sooner than
        /// <see cref="ItemCastSteps"/> after the order (see UseItemStep). A target that is not a unit is aimed at by its place.
        /// </summary>
        private void BeginItemUse(unit unit, PlayedUnit unitPlay, item used, int slot, float x, float y, widget? target)
        {
            unit? aimed = target as unit;
            var targetItem = target as item;
            var targetDestructable = target as destructable;
            if (targetItem != null)
            {
                var place = itemPlaces.TryGetValue(targetItem, out var found) ? found : new float[] { 0.0f, 0.0f };
                x = place[0];
                y = place[1];
            }
            else if (targetDestructable != null)
            {
                var place = destructablePlaces.TryGetValue(targetDestructable, out var found) ? found : new float[] { 100.0f, -50.0f };
                x = place[0];
                y = place[1];
            }

            PlayOrdered(unit, 852008 + slot, aimed != null ? OrderKind.Target : OrderKind.Place, x, y, aimed);
            unitPlay.UseItem = used;
            unitPlay.UseSlot = slot;
            unitPlay.UseAbility = ItemUseAbility(used, out var range);
            unitPlay.UseRange = range;
            // The step an order given now is stamped with is the one the game's 0.12 s counts from: an order given between steps is at the end of the last.
            unitPlay.UseStep = nextPlay - 1 + ItemCastSteps;
            unitPlay.ReadyStep = nextPlay;
        }

        /// <summary>
        /// The ability a use of an item casts, and its cast range at level 1: the item's own instance of its first ability that has an order
        /// (else the first), as <see cref="SetItemAbilityData"/> gave it, else on .NET the item type's object data's, the ability's range from
        /// its object data. shortcut: with no ability known (a type with neither) it is 0 and the range 0: no spell event comes and the unit
        /// walks up to the target; an item of several abilities casts the first with an order, as the game's choice is not seen. An item
        /// ability's levels beyond the first are not used.
        /// </summary>
        private int ItemUseAbility(item item, out float range)
        {
            range = 0.0f;
            List<ItemAbilityNumbers>? own = null;
            if (itemAbilities.TryGetValue(item, out var made))
            {
                own = made;
            }
            else if (itemTypes.TryGetValue(item, out var typeId) && itemTypeAbilities.TryGetValue(typeId, out var given))
            {
                own = given;
            }

            if (own != null && own.Count > 0)
            {
                var chosen = own[0];
                for (var i = 0; i < own.Count; i++)
                {
                    if (AbilityOrderOf(own[i].Id).Length > 0)
                    {
                        chosen = own[i];
                        break;
                    }
                }

                range = chosen.Ranges.Count > 0 ? chosen.Ranges[0] : 0.0f;
                return chosen.Id;
            }

#if !MOONWELL_LUA
            if (itemTypes.TryGetValue(item, out var declaredType))
            {
                var ids = ObjectNumbers.AbilitiesOfItem(declaredType);
                var first = 0;
                var found = 0;
                for (var i = 0; i < ids.Length && found == 0; i++)
                {
                    if (SpellOf(ids[i]) != null)
                    {
                        first = first == 0 ? ids[i] : first;
                        found = AbilityOrderOf(ids[i]).Length > 0 ? ids[i] : 0;
                    }
                }

                found = found == 0 ? first : found;
                if (found != 0)
                {
                    range = DeclaredRange(found, 0);
                }

                return found;
            }
#endif
            return 0;
        }

        /// <summary>
        /// A played unit's step on an item use: it ends, with no cast and no charge, when the item has left its slot or the target is gone; out
        /// of range of the aim it walks on (a chase of speed / 50 stopping at the range, as an attack's); in range it casts at the first step
        /// the 0.12 s are over (seen 12-14: 0.12 s after the order when in range, 0.96 s after a walk of 900), so a use from out of range
        /// casts the step after the unit stands in range. The cast: the item ability's channel, effect and finish events, at that instant, then the
        /// use event with the charge taken (seen 12-14: the first three read the charge the item had, the use event one less), and the unit idle.
        /// The ability's cooldown and mana cost are not taken, and its end-cast event is not seen and not fired. shortcut: the 0.12 s are not
        /// split into a turn and a cast point; a unit stunned or paused waits on its order as an attack does.
        /// </summary>
        private void UseItemStep(unit made, PlayedUnit unitPlay, int k)
        {
            var item = unitPlay.UseItem!;
            var slot = unitPlay.UseSlot;
            var target = unitPlay.Target;
            if (SlotsOf(made)[slot] != item || vanishedItems.Contains(item) || (target != null && Gone(target)))
            {
                unitPlay.UseItem = null;
                currentOrders[made] = 0;
                return;
            }

            var x = target != null ? XOf(target) : unitPlay.PointX;
            var y = target != null ? YOf(target) : unitPlay.PointY;
            var dx = x - XOf(made);
            var dy = y - YOf(made);
            var range = unitPlay.UseRange;
            if (dx * dx + dy * dy > range * range + 1.0f)
            {
                Approach(made, unitPlay, x, y, range);
                return;
            }

            if (k < unitPlay.UseStep)
            {
                return;
            }

            var ability = unitPlay.UseAbility;
            unitPlay.UseItem = null;
            if (ability != 0 && Listening.Contains(GameEvent.Spell))
            {
                Inbound.SpellChannel(made, ability, target, x, y);
                // A refusal in the channel event stops the unit: the use is not made.
                if (CurrentOrderOf(made) != 852008 + slot || Gone(made) || SlotsOf(made)[slot] != item)
                {
                    return;
                }

                Inbound.SpellEffect(made, ability, target, x, y);
                Inbound.SpellFinished(made, ability);
            }

            if (SlotsOf(made)[slot] == item && CurrentOrderOf(made) == 852008 + slot)
            {
                FinishItemUse(made, item, slot, true);
            }
        }
    }
}
