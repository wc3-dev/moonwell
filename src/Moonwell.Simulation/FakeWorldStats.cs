using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's stats: armor, damage, move speed, regeneration and the bonus abilities' fields, as the probe of 11-08 saw them.</summary>
    public sealed partial class FakeWorld
    {
        private readonly Dictionary<unit, float> armors = new Dictionary<unit, float>();

        private readonly Dictionary<unit, float> averageDamages = new Dictionary<unit, float>();

        private readonly Dictionary<unit, float> moveSpeeds = new Dictionary<unit, float>();

        private readonly Dictionary<unit, float> lifeRegens = new Dictionary<unit, float>();

        private readonly Dictionary<unit, float> manaRegens = new Dictionary<unit, float>();

        private readonly Dictionary<unit, float> attackCooldowns = new Dictionary<unit, float>();

        private readonly Dictionary<unit, float> acquireRanges = new Dictionary<unit, float>();

        /// <summary>Each unit's first weapon's attack range, which SetAttackRange and AddAttackRange keep with the play's own.</summary>
        private readonly Dictionary<unit, float> attackRanges = new Dictionary<unit, float>();

        /// <summary>The ids of the abilities each unit was ever given a level of, in the order they were first given: the order AbilityIdsOf answers in, which a dictionary does not keep in Lua.</summary>
        private readonly Dictionary<unit, List<int>> givenOrders = new Dictionary<unit, List<int>>();

        /// <summary>The cast ranges set, by unit, ability and level index; 0 when none was set.</summary>
        private readonly Dictionary<unit, Dictionary<long, float>> abilityRanges = new Dictionary<unit, Dictionary<long, float>>();

        /// <summary>The casting times set, by unit, ability and level index; 0 when none was set.</summary>
        private readonly Dictionary<unit, Dictionary<long, float>> castTimes = new Dictionary<unit, Dictionary<long, float>>();

        /// <summary>The follow through times set, by unit, ability and level index; 0 when none was set.</summary>
        private readonly Dictionary<unit, Dictionary<long, float>> followThroughs = new Dictionary<unit, Dictionary<long, float>>();

        /// <summary>The units made structures.</summary>
        private readonly HashSet<unit> structures = new HashSet<unit>();

        /// <summary>The kinds given each unit with MakeKind but a structure, which has its own set.</summary>
        private readonly Dictionary<unit, List<UnitKind>> kinds = new Dictionary<unit, List<UnitKind>>();

        /// <summary>The bonus field set on each unit's abilities, by ability id.</summary>
        private readonly Dictionary<unit, Dictionary<int, float>> bonuses = new Dictionary<unit, Dictionary<int, float>>();

        /// <summary>The abilities whose bonus field is armor's, Idef.</summary>
        private readonly HashSet<int> armorBonuses = new HashSet<int>();

        /// <summary>The armor a unit has without the bonus abilities' fields.</summary>
        public void SetArmor(unit unit, float armor)
        {
            armors[unit] = armor;
        }

        /// <summary>The armor a unit has without the bonus abilities' fields: what BlzSetUnitArmor sets.</summary>
        public void SetBaseArmor(unit unit, float armor)
        {
            NoteGone(unit);
            StatCalls.Add("armor");
            armors[unit] = armor;
        }

        /// <summary>The middle of a unit's white damage, as the number it was set to (the real world keeps it to a whole number less its dice).</summary>
        public void SetAverageDamage(unit unit, float damage)
        {
            averageDamages[unit] = damage;
        }

        /// <summary>The seconds between a unit's attacks.</summary>
        public void SetAttackCooldown(unit unit, float seconds)
        {
            attackCooldowns[unit] = seconds;
            if (played.TryGetValue(unit, out var unitPlay))
            {
                unitPlay.AttackCooldown = seconds;
            }
        }

        /// <summary>A unit's acquisition range.</summary>
        public void SetAcquireRange(unit unit, float range)
        {
            acquireRanges[unit] = range;
            if (played.TryGetValue(unit, out var unitPlay))
            {
                unitPlay.AcquisitionRange = range;
            }
        }

        /// <summary>A unit's first weapon's attack range; 0 until set.</summary>
        public float AttackRangeOf(unit unit)
        {
            return Kept(attackRanges, unit);
        }

        /// <summary>Adds to a unit's first weapon's attack range, as the game's set through weapon index 1 does, and a played unit's attack follows.</summary>
        public void AddAttackRange(unit unit, float delta)
        {
            SetAttackRange(unit, AttackRangeOf(unit) + delta);
        }

        /// <summary>Each unit's cast point and cast backswing, set by SetCastPoint and SetCastBackswing.</summary>
        private readonly Dictionary<unit, float> castPoints = new Dictionary<unit, float>();

        private readonly Dictionary<unit, float> castBackswings = new Dictionary<unit, float>();

        /// <summary>A unit's cast point; 0 until set.</summary>
        public float CastPointOf(unit unit)
        {
            return Kept(castPoints, unit);
        }

        /// <summary>Sets a unit's cast point.</summary>
        public void SetCastPoint(unit unit, float seconds)
        {
            castPoints[unit] = seconds;
        }

        /// <summary>A unit's cast backswing; 0 until set.</summary>
        public float CastBackswingOf(unit unit)
        {
            return Kept(castBackswings, unit);
        }

        /// <summary>Sets a unit's cast backswing.</summary>
        public void SetCastBackswing(unit unit, float seconds)
        {
            castBackswings[unit] = seconds;
        }

        /// <summary>The casting time set for a unit's ability at a level; 0 until set.</summary>
        public float AbilityCastTime(unit unit, int abilityId, int levelIndex)
        {
            return LevelValue(castTimes, unit, abilityId, levelIndex);
        }

        /// <summary>Sets the casting time of a unit's ability at a level, as the object data would give it.</summary>
        public void SetAbilityCastTime(unit unit, int abilityId, int levelIndex, float seconds)
        {
            SetLevelValue(castTimes, unit, abilityId, levelIndex, seconds);
        }

        /// <summary>The follow through time set for a unit's ability at a level; 0 until set.</summary>
        public float AbilityFollowThrough(unit unit, int abilityId, int levelIndex)
        {
            return LevelValue(followThroughs, unit, abilityId, levelIndex);
        }

        /// <summary>Sets the follow through time of a unit's ability at a level, as the object data would give it.</summary>
        public void SetAbilityFollowThrough(unit unit, int abilityId, int levelIndex, float seconds)
        {
            SetLevelValue(followThroughs, unit, abilityId, levelIndex, seconds);
        }

        private static float LevelValue(Dictionary<unit, Dictionary<long, float>> values, unit unit, int abilityId, int levelIndex)
        {
            return values.TryGetValue(unit, out var set) && set.TryGetValue(LevelKey(abilityId, levelIndex), out var value) ? value : 0.0f;
        }

        private static void SetLevelValue(Dictionary<unit, Dictionary<long, float>> values, unit unit, int abilityId, int levelIndex, float value)
        {
            if (!values.TryGetValue(unit, out var set))
            {
                set = new Dictionary<long, float>();
                values[unit] = set;
            }

            set[LevelKey(abilityId, levelIndex)] = value;
        }

        /// <summary>The cast range set for a unit's ability at a level; until set, its object data's: the one SetAbilityData gave, else while a Simulation plays on .NET the declared one (a class's <c>Default.Range</c>, a stock ability's), else 0.</summary>
        public float AbilityRange(unit unit, int abilityId, int levelIndex)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                return levelIndex >= 0 && levelIndex < instance.Ranges.Count ? instance.Ranges[levelIndex] : 0.0f;
            }

            return abilityRanges.TryGetValue(unit, out var set) && set.TryGetValue(LevelKey(abilityId, levelIndex), out var range) ? range : DeclaredRange(abilityId, levelIndex);
        }

        /// <summary>Sets the cast range of a unit's ability at a level.</summary>
        public void SetAbilityRange(unit unit, int abilityId, int levelIndex, float range)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                PutNumber(instance.Ranges, levelIndex, range);
                return;
            }

            if (!abilityRanges.TryGetValue(unit, out var set))
            {
                set = new Dictionary<long, float>();
                abilityRanges[unit] = set;
            }

            set[LevelKey(abilityId, levelIndex)] = range;
        }

        /// <summary>The ids of the abilities a unit has now, buffs, carriers and bonus abilities with them, in the order they were first given.</summary>
        public List<int> AbilityIdsOf(unit unit)
        {
            var ids = new List<int>();

            // A carried item's abilities come first, the item held last first, an id twice for two of one item (seen 12-05).
            var held = HeldItemsNewestFirst(unit);
            for (var i = 0; i < held.Count; i++)
            {
                var instances = InstancesOf(held[i]);
                for (var j = 0; j < instances.Count; j++)
                {
                    ids.Add(instances[j].Id);
                }
            }

            if (givenOrders.TryGetValue(unit, out var order))
            {
                for (var i = 0; i < order.Count; i++)
                {
                    if (OwnAbilityLevel(unit, order[i]) > 0)
                    {
                        ids.Add(order[i]);
                    }
                }
            }

            return ids;
        }

        /// <summary>Makes a unit a structure.</summary>
        public void MakeStructure(unit unit)
        {
            structures.Add(unit);
        }

        /// <summary>Whether a unit was made a structure.</summary>
        public bool IsStructure(unit unit)
        {
#if !MOONWELL_LUA
            if (!structures.Contains(unit) && dataless.Contains(unit))
            {
                throw new InvalidOperationException("The simulation does not know whether unit type " + Names.IdText(UnitTypeId(unit)) + " is a structure: no class declares it and Moonwell.Objects has no standard object of that id (an object kept only in the map's object files is not read). Say what the unit is right after it is made: sim.World.MakeKind(unit.Handle, UnitKind.Structure) (or another kind for a unit that is none), or give numbers for the type with sim.SetNumbers, or declare a class for it.");
            }
#endif
            return structures.Contains(unit);
        }

        /// <summary>Gives a unit a kind, as its type's object data gives it in the game: a unit made while a Simulation plays has its type's on .NET. A structure is made as MakeStructure makes one; Summoned, which MakeSummoned records, holds only the type added in play.</summary>
        public void MakeKind(unit unit, UnitKind kind)
        {
#if !MOONWELL_LUA
            // A test that says what a unit is has answered for it.
            dataless.Remove(unit);
#endif
            if (kind == UnitKind.Structure)
            {
                structures.Add(unit);
            }
            else
            {
                if (!kinds.TryGetValue(unit, out var held))
                {
                    held = new List<UnitKind>();
                    kinds[unit] = held;
                }

                if (!held.Contains(kind))
                {
                    held.Add(kind);
                }
            }
        }

        /// <summary>Takes a classification off a unit: one given with MakeKind or AddKind, and the summoned one MakeSummoned gave; a timed life still makes the unit read summoned, which the game's answer for it is not checked.</summary>
        public void RemoveKind(unit unit, UnitKind kind)
        {
            if (kind == UnitKind.Structure)
            {
                structures.Remove(unit);
                return;
            }

            if (kind == UnitKind.Summoned)
            {
                Summoned.Remove(unit);
            }

            if (kinds.TryGetValue(unit, out var held))
            {
                held.Remove(kind);
            }
        }

        /// <summary>Adds a unit classification to a unit.</summary>
        public void AddKind(unit unit, UnitKind kind)
        {
            if (kind == UnitKind.Structure)
            {
                structures.Add(unit);
                return;
            }

            MakeKind(unit, kind);
        }

        /// <summary>Whether a unit is of a kind given with MakeKind or MakeStructure; a summon also when given the summoned type or a timed life, as in the game (seen 11-08).</summary>
        public bool IsKind(unit unit, UnitKind kind)
        {
            Refuse();
            if (kind == UnitKind.Structure)
            {
                return structures.Contains(unit);
            }

            if (kind == UnitKind.Summoned)
            {
                if (Summoned.Contains(unit) || TimedLives.ContainsKey(unit))
                {
                    return true;
                }
            }

            return kinds.TryGetValue(unit, out var held) && held.Contains(kind);
        }

        /// <summary>The bonus field a unit's ability holds; 0 until set.</summary>
        public float BonusOf(unit unit, int abilityId)
        {
            return bonuses.TryGetValue(unit, out var held) && held.TryGetValue(abilityId, out var value) ? value : 0.0f;
        }

        /// <summary>The armor of a unit: what the world gave it and every Idef bonus field of an ability it still has.</summary>
        public float ArmorOf(unit unit)
        {
            var armor = Kept(armors, unit);
            foreach (var id in armorBonuses)
            {
                if (AbilityLevel(unit, id) > 0)
                {
                    armor += BonusOf(unit, id);
                }
            }

            return armor;
        }

        /// <summary>The middle of a unit's white damage; 0 until set.</summary>
        public float AverageDamageOf(unit unit)
        {
            return Kept(averageDamages, unit);
        }

        /// <summary>The seconds between a unit's attacks; 0 until set.</summary>
        public float AttackCooldownOf(unit unit)
        {
            return Kept(attackCooldowns, unit);
        }

        /// <summary>A unit's acquisition range; 0 until set.</summary>
        public float AcquireRangeOf(unit unit)
        {
            return Kept(acquireRanges, unit);
        }

        /// <summary>The move speed of a unit; 0 until set.</summary>
        public float MoveSpeedOf(unit unit)
        {
            return Kept(moveSpeeds, unit);
        }

        /// <summary>The lower move speed bound clamped to by SetMoveSpeed (150 by default, matching standard gameplay constants).</summary>
        public float MinMoveSpeed = 150.0f;

        /// <summary>The upper move speed bound clamped to by SetMoveSpeed (400 by default, matching standard gameplay constants).</summary>
        public float MaxMoveSpeed = 400.0f;

        /// <summary>Sets the move speed of a unit, held to MinMoveSpeed to MaxMoveSpeed (150 to 400 by default as the standard gameplay constants hold it, seen 10-21).</summary>
        public void SetMoveSpeed(unit unit, float speed)
        {
            NoteGone(unit);
            StatCalls.Add("speed");
            moveSpeeds[unit] = Math.Max(MinMoveSpeed, Math.Min(MaxMoveSpeed, speed));
        }

        /// <summary>A unit's own regeneration a second; 0 until set.</summary>
        public float RegenOf(unit unit, bool mana)
        {
            return Kept(mana ? manaRegens : lifeRegens, unit);
        }

        /// <summary>Sets a unit's own regeneration a second.</summary>
        public void SetRegen(unit unit, bool mana, float perSecond)
        {
            NoteGone(unit);
            (mana ? manaRegens : lifeRegens)[unit] = perSecond;
        }

        /// <summary>Keeps a bonus field of an ability the unit has, a whole number unless real.</summary>
        public void PutBonus(unit unit, int abilityId, int fieldId, bool real, float value)
        {
            NoteGone(unit);
            if (AbilityLevel(unit, abilityId) == 0)
            {
                return;
            }

            if (!bonuses.TryGetValue(unit, out var held))
            {
                held = new Dictionary<int, float>();
                bonuses[unit] = held;
            }

            held[abilityId] = real ? value : (int)value;
            if (fieldId == ObjectTypes.FourCC("Idef"))
            {
                armorBonuses.Add(abilityId);
            }
        }

        /// <summary>Whether a unit was made as a hero.</summary>
        public bool IsHero(unit unit)
        {
            Refuse();
            return heroes.TryGetValue(unit, out var hero) && hero;
        }

        /// <summary>Whether a unit was made an illusion with MakeIllusion.</summary>
        public bool IsIllusion(unit unit)
        {
            Refuse();
            return illusions.Contains(unit);
        }

        /// <summary>The life of a unit; 0 until set.</summary>
        public float LifeOf(unit unit)
        {
            return Kept(lives, unit);
        }

        /// <summary>Sets the life of a unit; above the most life, once one is set, it is clamped to it (seen 10-21); 0.405 or less kills it as KillUnit does (seen 10-20).</summary>
        public void SetLife(unit unit, float life)
        {
            NoteGone(unit);
            if (life <= 0.405f)
            {
                Die(unit, null);
                return;
            }

            lives[unit] = maxLives.TryGetValue(unit, out var most) && life > most ? most : life;
        }

        /// <summary>The most life of a unit; 0 until set.</summary>
        public float MaxLifeOf(unit unit)
        {
            return Kept(maxLives, unit);
        }

        /// <summary>Sets the most life of a unit, as given.</summary>
        public void SetMaxLife(unit unit, float life)
        {
            NoteGone(unit);
            StatCalls.Add("life");
            maxLives[unit] = (int)life;
            if (lives.TryGetValue(unit, out var kept) && kept > (int)life)
            {
                lives[unit] = (int)life;
            }
        }

        /// <summary>The mana of a unit; 0 until set.</summary>
        public float ManaOf(unit unit)
        {
            return Kept(manas, unit);
        }

        /// <summary>Sets the mana of a unit; above the most mana, once one is set, it is clamped to it (seen 10-21).</summary>
        public void SetMana(unit unit, float mana)
        {
            NoteGone(unit);
            manas[unit] = maxManas.TryGetValue(unit, out var most) && mana > most ? most : mana;
        }

        /// <summary>The most mana of a unit; 0 until set.</summary>
        public float MaxManaOf(unit unit)
        {
            return Kept(maxManas, unit);
        }

        /// <summary>Sets the most mana of a unit, as given.</summary>
        public void SetMaxMana(unit unit, float mana)
        {
            NoteGone(unit);
            StatCalls.Add("mana");
            maxManas[unit] = (int)mana;
            if (manas.TryGetValue(unit, out var kept) && kept > (int)mana)
            {
                manas[unit] = (int)mana;
            }
        }
    }
}
