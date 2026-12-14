using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// The units of [Pooled] classes that have ended, kept hidden to be made again: making a unit costs the game about ten
    /// times what hiding, moving and showing one does (measured 11-08). Unit.Create takes a kept one of its type; the end of
    /// a living unit of a pooled type, not a hero, an illusion or a summoned unit, keeps it (decision 220), unless it is in a transport or carries units (decision 219). What a pool resets: owner, place, facing, life, mana, maximum life, maximum mana, shown and pathing, and the scale when code set <c>Unit.Scale</c> in the life that ended (back to what an unset <c>Scale</c> reads). What it does not: abilities added to the unit, its weapons' numbers (<c>Weapon(i).BaseDamage</c> and the rest), its stats, a scale changed by a native and anything else code changed on it; the pool records only the type's life, mana, maximum life and maximum mana.
    /// </summary>
    internal static class UnitPool
    {
        /// <summary>The pooled types: their life, mana, maximum life and maximum mana as the game makes them, read when the first is made.</summary>
        private static Dictionary<int, float[]>? types;

        /// <summary>The kept units of each pooled type, the last kept first out.</summary>
        private static Dictionary<int, List<unit>>? kept;

        /// <summary>Every kept unit, which nothing takes in while it is kept.</summary>
        private static HashSet<unit>? held;

        /// <summary>The kept units whose last life had <c>Unit.Scale</c> set, with the scale an unset one reads, which Take gives them. A unit whose scale was only read, or changed by a native, is not here.</summary>
        private static Dictionary<unit, float>? rescale;

        /// <summary>Marks a unit type pooled; the map's registry calls it for each [Pooled] class.</summary>
        internal static void Mark(int typeId)
        {
            if (types == null)
            {
                types = new Dictionary<int, float[]>();
                kept = new Dictionary<int, List<unit>>();
                held = new HashSet<unit>();
                rescale = new Dictionary<unit, float>();
            }

            types[typeId] = new float[0];
        }

        /// <summary>A kept unit of the type, made ready as a new one: its owner, place and facing given, its maximum life and maximum mana, then its life and mana, as the game makes them, its scale as an unset one reads when code set it in the life that ended, shown, with pathing on. Null when the type is not pooled or none is kept.</summary>
        internal static unit? Take(int typeId, Player owner, float x, float y, float facing)
        {
            if (kept == null || !kept.TryGetValue(typeId, out var units) || units.Count == 0)
            {
                return null;
            }

            var handle = units[units.Count - 1];
            units.RemoveAt(units.Count - 1);
            held!.Remove(handle);
            var world = Runtime.World;
            var made = types![typeId];
            world.SetOwner(handle, owner.Handle);
            world.MoveUnit(handle, x, y);
            world.FaceUnitNow(handle, facing);
            if (world.MaxLifeOf(handle) != made[2])
            {
                world.SetMaxLife(handle, made[2]);
            }

            if (world.MaxManaOf(handle) != made[3])
            {
                world.SetMaxMana(handle, made[3]);
            }

            if (rescale!.TryGetValue(handle, out var scale))
            {
                // Only a unit whose Scale code set: the game's own scale read does not follow SetUnitScale, and differs by graphics mode.
                rescale.Remove(handle);
                world.ScaleUnit(handle, scale);
            }

            world.SetLife(handle, made[0]);
            world.SetMana(handle, made[1]);
            world.SetUnitShown(handle, true);
            world.SetPathing(handle, true);
            return handle;
        }

        /// <summary>Notes the life, mana, maximum life and maximum mana a pooled type is made with, from the first one the game makes.</summary>
        internal static void Made(int typeId, unit handle)
        {
            if (types != null && types.TryGetValue(typeId, out var made) && made.Length == 0)
            {
                types[typeId] = new[] { Runtime.World.LifeOf(handle), Runtime.World.ManaOf(handle), Runtime.World.MaxLifeOf(handle), Runtime.World.MaxManaOf(handle) };
            }
        }

        /// <summary>Keeps an ending unit instead of removing it, when its type is pooled and it is alive, not a hero, not an illusion and not a summoned unit (the game takes neither off a unit): its items (the six slots, and the 3.0 equipment slots and bag) are removed, its buffs taken off, and it is hidden and given to Neutral Passive, so it costs no food. False when it is not kept.</summary>
        internal static bool Keep(Unit unit)
        {
            if (kept == null || !types!.TryGetValue(unit.TypeId, out var made) || made.Length == 0 || unit is Hero || unit.IsIllusion || unit.IsSummoned)
            {
                return false;
            }

            var world = Runtime.World;
            var handle = unit.Handle;
            if (!world.IsAlive(handle) || world.IsLoaded(handle) || (unit.cargo != null && unit.cargo.Count > 0) || unit.droppedCargo)
            {
                return false;
            }

            for (var slot = world.InventorySizeOf(handle) - 1; slot >= 0; slot--)
            {
                var carried = world.ItemInSlot(handle, slot);
                if (carried == null)
                {
                    continue;
                }

                var known = Item.Of(carried);
                if (known != null)
                {
                    known.Remove();
                }
                else
                {
                    world.DeleteItem(carried);
                }
            }

            unit.RemoveGearItems();
            world.PutAway(handle, Player.NeutralPassive.Handle);
            if (!kept!.TryGetValue(unit.TypeId, out var units))
            {
                units = new List<unit>();
                kept[unit.TypeId] = units;
            }

            if (unit.scaleSet)
            {
                var declared = unit.TypeDefault.Scale;
                rescale![handle] = declared > 0.0f ? declared : 1.0f;
            }

            units.Add(handle);
            held!.Add(handle);
            return true;
        }

        /// <summary>Whether the pool keeps the unit now, so that it is not taken in as a unit of the map.</summary>
        internal static bool Holds(unit handle)
        {
            return held != null && held.Contains(handle);
        }

        /// <summary>Forgets the pooled types and the kept units; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            types = null;
            kept = null;
            held = null;
            rescale = null;
        }
    }
}
