using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// The units of [Pooled] classes that have ended, kept hidden to be made again: making a unit costs the game about ten
    /// times what hiding, moving and showing one does (measured 11-08). Unit.Create takes a kept one of its type; the end of
    /// a living unit of a pooled type, not a hero, an illusion or a summoned unit, keeps it (decision 220), unless it is in a transport or carries units (decision 219).
    /// The rule: a unit given out is as a new one for what a map changes through Moonwell. Each member that changes the game's unit does one of two things.
    /// It is put back by the pool, only when it was changed (a first value noted at the change, as <c>scaleSet</c> notes a scale), or it marks the unit
    /// (<see cref="Refuse"/>), and a marked unit is removed when it ends, not kept. What a pool puts back: owner (and with it the team colour), place, facing,
    /// life, mana, their maximums, shown and pathing; scale, base damage, move speed, acquire range, attack range, fly height and pause when code changed them;
    /// abilities code added are taken off, an ability level is set back, started cooldowns ended; items and buffs are removed.
    /// What marks the unit: the rest (see <c>PoolListTests</c> for the reviewed list of every world member). A unit whose stats were used is not kept either.
    /// What a native call outside Moonwell changes stays out of reach.
    /// </summary>
    internal static class UnitPool
    {
        /// <summary>The pooled types: their life, mana, maximum life and maximum mana as the game makes them, read when the first is made.</summary>
        private static Dictionary<int, float[]>? types;

        /// <summary>The kept units of each pooled type, the last kept first out.</summary>
        private static Dictionary<int, List<unit>>? kept;

        /// <summary>Every kept unit, and the one Take is making ready, which nothing takes in meanwhile.</summary>
        private static HashSet<unit>? held;

        /// <summary>The kept units whose last life had <c>Unit.Scale</c> set, which Take gives the scale the game reads for the type on this machine (World.ResetScale: the number differs by graphics mode, so none is held). A unit whose scale was only read, or changed by a native, is not here.</summary>
        private static HashSet<unit>? rescale;

        /// <summary>The unit Unit.Create is taking in as one the pool gave out, while it does; null otherwise. A package reads it to enter such a unit where it already stands, as the game tells no enter event of a unit that did not change region.</summary>
        internal static unit? GivingOut;

        /// <summary>The key of the first base damage in a unit's <c>poolWas</c>; the second weapon's is the next.</summary>
        internal const int BaseDamageKey = 1;

        /// <summary>The key of the pause.</summary>
        internal const int PausedKey = 3;

        /// <summary>The key of the fly height.</summary>
        internal const int FlyHeightKey = 4;

        /// <summary>The key of the move speed.</summary>
        internal const int MoveSpeedKey = 5;

        /// <summary>The key of the acquisition range.</summary>
        internal const int AcquireKey = 6;

        /// <summary>The key of the first weapon's attack range.</summary>
        internal const int AttackRangeKey = 7;

        /// <summary>The key of the invulnerable flag.</summary>
        internal const int InvulnerableKey = 8;

        /// <summary>Whether a move speed can be set back: the game holds a set to the gameplay constants' 150 to 400 (seen, game-facts line 1835), so a type's own speed outside them could not be written.</summary>
        internal static bool SpeedPuttable(float speed)
        {
            return speed >= 150.0f && speed <= 400.0f;
        }

        /// <summary>Whether the unit is of a pooled type: no pool, no note and no cost.</summary>
        internal static bool Pools(Unit unit)
        {
            return types != null && types.ContainsKey(unit.TypeId);
        }

        /// <summary>Marks the unit as one the pool cannot put back: it is removed when it ends, not kept. A flag write; a development build also keeps the first member's name (a constant at the call) for its note.</summary>
        internal static void Refuse(Unit unit, string member)
        {
            unit.poolRefuses = true;
#if DEBUG
            if (unit.poolWhy == null)
            {
                unit.poolWhy = member;
            }
#endif
        }

        /// <summary>Whether a member about to change something should note the value it has now: the unit is of a pooled type and no value is noted for the key yet.</summary>
        internal static bool Needs(Unit unit, int key)
        {
            return Pools(unit) && (unit.poolWas == null || !unit.poolWas.ContainsKey(key));
        }

        /// <summary>Notes the value a member had before the first change in this life, which the pool puts back.</summary>
        internal static void Was(Unit unit, int key, float was)
        {
            if (unit.poolWas == null)
            {
                unit.poolWas = new Dictionary<int, float>();
            }

            if (!unit.poolWas.ContainsKey(key))
            {
                unit.poolWas[key] = was;
            }
        }

        /// <summary>Whether a game read now is the unit's own number: no game buff or aura on it (counted with magic, physical and auto-dispel off, which narrow the count, and aura on; all on count nothing, seen 10-31) and no item in its slots or equipment slots, which would add to what a read gives. A unit that is not clean is marked, as its number could not be put back.</summary>
        internal static bool Clean(Unit unit)
        {
            var world = Runtime.World;
            var handle = unit.Handle;
            if (world.CountGameBuffs(handle, true, true, false, false, false, true, false) > 0)
            {
                return false;
            }

            for (var slot = world.InventorySizeOf(handle) - 1; slot >= 0; slot--)
            {
                if (world.ItemInSlot(handle, slot) != null)
                {
                    return false;
                }
            }

            return !unit.WearsItem();
        }

        /// <summary>Notes that code gave the unit an ability, which the pool takes off again.</summary>
        internal static void Added(Unit unit, int abilityId)
        {
            if (Pools(unit))
            {
                if (unit.poolAdded == null)
                {
                    unit.poolAdded = new List<int>();
                }

                if (!unit.poolAdded.Contains(abilityId))
                {
                    unit.poolAdded.Add(abilityId);
                }
            }
        }

        /// <summary>Notes that code took an ability from the unit: one code gave goes off the list, and one of the unit's type marks the unit (giving it back is not known to restore its level, permanence or numbers).</summary>
        internal static void Removed(Unit unit, int abilityId)
        {
            if (unit.poolAdded != null && unit.poolAdded.Remove(abilityId))
            {
                return;
            }

            Refuse(unit, "RemoveAbility of an ability of the unit's type");
        }

        /// <summary>Notes that code changed an ability's cooldown, mana cost, range or permanence: an ability code added goes with the unit's list, one of the unit's type marks the unit.</summary>
        internal static void Changed(Unit unit, int abilityId, string member)
        {
            if (unit.poolAdded == null || !unit.poolAdded.Contains(abilityId))
            {
                Refuse(unit, member + " of an ability of the unit's type");
            }
        }

        /// <summary>Notes that code started an ability's cooldown, which the pool ends again.</summary>
        internal static void Cooled(Unit unit, int abilityId)
        {
            if (!Pools(unit))
            {
                return;
            }

            if (unit.poolCooled == null)
            {
                unit.poolCooled = new List<int>();
            }

            if (!unit.poolCooled.Contains(abilityId))
            {
                unit.poolCooled.Add(abilityId);
            }
        }

        /// <summary>Notes the level an ability had before the first level change by code.</summary>
        internal static void LevelWas(Unit unit, int abilityId)
        {
            if (!Pools(unit) || (unit.poolLevels != null && unit.poolLevels.ContainsKey(abilityId)))
            {
                return;
            }

            if (unit.poolLevels == null)
            {
                unit.poolLevels = new OrderedMap<int, int>();
            }

            unit.poolLevels[abilityId] = Runtime.World.AbilityLevel(unit.Handle, abilityId);
        }

        /// <summary>Marks a unit type pooled; the map's registry calls it for each [Pooled] class.</summary>
        internal static void Mark(int typeId)
        {
            if (types == null)
            {
                types = new Dictionary<int, float[]>();
                kept = new Dictionary<int, List<unit>>();
                held = new HashSet<unit>();
                rescale = new HashSet<unit>();
            }

            types[typeId] = new float[0];
        }

        /// <summary>A kept unit of the type, made ready as a new one: its owner, place and facing given, its maximum life and maximum mana, then its life and mana, as the game makes them, its scale as the game gives its type on this machine when code set it in the life that ended, shown, with pathing on. The unit stays held (<see cref="Holds"/>) until it is ready, so no event the game fires in these calls (the stop and the change of owner, the stop of a move) takes it in: Unit.Create takes it in alone, once it is ready, as it does a unit the game has only just made. A kept unit the game has lost (raw map code removed it, or changed its type) is passed over and leaves the pool. An exception part way leaves the unit kept, once. Null when the type is not pooled or none is kept.</summary>
        internal static unit? Take(int typeId, Player owner, float x, float y, float facing)
        {
            if (kept == null || !kept.TryGetValue(typeId, out var units))
            {
                return null;
            }

            var world = Runtime.World;
            unit? handle = null;
            while (units.Count > 0)
            {
                var last = units[units.Count - 1];
                units.RemoveAt(units.Count - 1);
                if (world.UnitTypeId(last) == typeId)
                {
                    handle = last;
                    break;
                }

                // Raw map code removed it or morphed it: it is not the pool's any more.
                held!.Remove(last);
                rescale!.Remove(last);
            }

            if (handle == null)
            {
                return null;
            }

            try
            {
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

                if (rescale!.Contains(handle))
                {
                    // Only a unit whose Scale code set. The game's scale of the type differs by graphics mode (1.0 in Classic, 0.8 for a Footman in Reforged), so the world reads and sets it in one call and no number is kept here.
                    world.ResetScale(handle);
                    rescale.Remove(handle);
                }

                world.SetLife(handle, made[0]);
                world.SetMana(handle, made[1]);
                world.SetUnitShown(handle, true);
                world.SetPathing(handle, true);
            }
            catch
            {
                // Still in held, and kept once: the next Take starts it over.
                units.Add(handle);
                throw;
            }

            held!.Remove(handle);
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

        /// <summary>Keeps an ending unit instead of removing it, when its type is pooled and it is alive, not a hero, not an illusion, not a summoned unit (the game takes neither off a unit), not marked by a member the pool cannot put back (<see cref="Refuse"/>) and with no stats used: what code changed is put back (<c>PutBack</c>), its items (the six slots, and the 3.0 equipment slots and bag) are removed, its buffs taken off, and it is hidden and given to Neutral Passive, so it costs no food. False when it is not kept.</summary>
        internal static bool Keep(Unit unit)
        {
            if (kept == null || !types!.TryGetValue(unit.TypeId, out var made) || made.Length == 0 || unit is Hero || unit.IsIllusion || unit.IsSummoned)
            {
                return false;
            }

            if (unit.poolRefuses)
            {
#if DEBUG
                Dev.Note(Names.NameOf(unit) + " is [Pooled], but a unit that used " + unit.poolWhy + " is removed, not kept, as the pool cannot put that back. Leave it off a pooled unit to have the unit kept.");
#endif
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

            // Game buffs first: what the game reads on the unit with a slow or an aura on it is not its own number.
            world.RemoveBuffs(handle, true, true);
            if (unit.stats != null)
            {
                unit.stats.ReleaseForPool();
            }

            PutBack(unit, handle);
            world.PutAway(handle, Player.NeutralPassive.Handle);
            if (!kept!.TryGetValue(unit.TypeId, out var units))
            {
                units = new List<unit>();
                kept[unit.TypeId] = units;
            }

            if (unit.scaleSet)
            {
                rescale!.Add(handle);
            }

            units.Add(handle);
            held!.Add(handle);
            return true;
        }

        /// <summary>Puts back what code changed on a unit being kept, from what was noted at the change: ability levels first, then started cooldowns ended, then the abilities code added are taken off, then the numbers of the unit.</summary>
        private static void PutBack(Unit unit, unit handle)
        {
            var world = Runtime.World;
            if (unit.poolLevels != null)
            {
                foreach (var pair in unit.poolLevels)
                {
                    if (pair.Value > 0 && world.AbilityLevel(handle, pair.Key) != pair.Value)
                    {
                        world.ChangeAbilityLevel(handle, pair.Key, pair.Value);
                    }
                }
            }

            if (unit.poolAdded != null)
            {
                for (var i = 0; i < unit.poolAdded.Count; i++)
                {
                    world.RemoveAbility(handle, unit.poolAdded[i]);
                }
            }

            if (unit.poolCooled != null)
            {
                for (var i = 0; i < unit.poolCooled.Count; i++)
                {
                    if (world.AbilityLevel(handle, unit.poolCooled[i]) > 0)
                    {
                        world.EndAbilityCooldown(handle, unit.poolCooled[i]);
                    }
                }
            }

            var was = unit.poolWas;
            if (was == null)
            {
                return;
            }

            float value;
            if (was.TryGetValue(PausedKey, out value))
            {
                world.SetPaused(handle, false);
            }

            if (was.TryGetValue(BaseDamageKey, out value))
            {
                world.SetBaseDamage(handle, (int)value, 0);
            }

            if (was.TryGetValue(BaseDamageKey + 1, out value))
            {
                world.SetBaseDamage(handle, (int)value, 1);
            }

            if (was.TryGetValue(MoveSpeedKey, out value))
            {
                world.SetMoveSpeed(handle, value);
            }

            if (was.TryGetValue(AttackRangeKey, out value))
            {
                world.AddAttackRange(handle, value - world.AttackRangeOf(handle));
            }

            if (was.TryGetValue(AcquireKey, out value))
            {
                world.SetAcquireRange(handle, value);
            }

            if (was.TryGetValue(InvulnerableKey, out value))
            {
                world.SetInvulnerable(handle, value != 0.0f);
            }

            if (was.TryGetValue(FlyHeightKey, out value))
            {
                world.SetFlyHeight(handle, world.DefaultFlyHeightOf(handle), 0.0f);
            }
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
            GivingOut = null;
            kept = null;
            held = null;
            rescale = null;
        }
    }
}
