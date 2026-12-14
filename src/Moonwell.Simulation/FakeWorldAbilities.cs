using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's abilities, as IWorldAbilities declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The units that have been given the Amrf ability.</summary>
        private readonly HashSet<unit> crowFormed = new HashSet<unit>();

        /// <summary>The area of an ability at a unit's level of it, as set in <see cref="AbilityAreas"/>.</summary>
        public float AbilityArea(unit u, int abilityId)
        {
            return AbilityAreas.TryGetValue(abilityId, out var area) ? area : 0.0f;
        }

        /// <summary>Records the free cast in <see cref="FakeDummies.Fields"/>.</summary>
        public void FreeCasting(unit unit, int abilityId, int level)
        {
            Dummies.Freed(unit, abilityId, level);
        }

        /// <summary>The longer of the durations a case set for the spell; 0 until set.</summary>
        public float SpellLasts(unit unit, int abilityId, int level)
        {
            return Dummies.Lasts(abilityId);
        }

        /// <summary>The duration a case set for the spell, for a hero target or another; 0 until set.</summary>
        public float SpellLastsOn(unit unit, int abilityId, int level, bool hero)
        {
            return Dummies.LastsOn(abilityId, hero);
        }

        /// <summary>The level set on a unit for an ability; 0 when none was set.</summary>
        public int AbilityLevel(unit unit, int abilityId)
        {
            var own = OwnAbilityLevel(unit, abilityId);
            if (own > 0)
            {
                return own;
            }

            // An item's ability is the unit's too while the unit holds the item, at level 1 (seen 12-05).
            return NewestItemInstance(unit, abilityId) != null ? 1 : 0;
        }

        /// <summary>Records an add-ability call; a unit that lacks the ability gets it at level 1, kept among those code gave it, and the answer is true, as UnitAddAbility does (seen 11-02); one that a carried item gives is the unit's already, so the call fails with false and keeps no copy, and the unit loses the ability with the item (seen in the game, 0.45.0).</summary>
        public bool AddAbility(unit unit, int abilityId)
        {
            AbilityCalls.Add("add " + abilityId);
            if (OwnAbilityLevel(unit, abilityId) > 0 || NewestItemInstance(unit, abilityId) != null)
            {
                return false;
            }

            SetAbilityLevel(unit, abilityId, 1);
            AddedTo(unit).Add(abilityId);
            if (abilityId == CrowForm)
            {
                crowFormed.Add(unit);
            }

            return true;
        }

        /// <summary>Sets the level of an ability the unit has, kept from 1 to its level count, and answers the level set; 0, and nothing changes, for one it lacks, as SetUnitAbilityLevel does (seen 11-02).</summary>
        public int ChangeAbilityLevel(unit unit, int abilityId, int level)
        {
            if (OwnAbilityLevel(unit, abilityId) <= 0)
            {
                return 0;
            }

            var given = level < 1 ? 1 : level;
            if (levelCounts.TryGetValue(abilityId, out var count) && given > count)
            {
                given = count;
            }

            SetAbilityLevel(unit, abilityId, given);
            return given;
        }

        /// <summary>The full cooldown set for a unit's ability at a level; when none was set, its object data's while a Simulation plays on .NET, else 0.</summary>
        public float AbilityCooldown(unit unit, int abilityId, int levelIndex)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                return levelIndex >= 0 && levelIndex < instance.Cooldowns.Count ? instance.Cooldowns[levelIndex] : 0.0f;
            }

            return cooldowns.TryGetValue(unit, out var set) && set.TryGetValue(LevelKey(abilityId, levelIndex), out var seconds) ? seconds : DeclaredCooldown(abilityId, levelIndex);
        }

        /// <summary>Sets the full cooldown of a unit's ability at a level.</summary>
        public void SetAbilityCooldown(unit unit, int abilityId, int levelIndex, float seconds)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                PutNumber(instance.Cooldowns, levelIndex, seconds);
                return;
            }

            if (!cooldowns.TryGetValue(unit, out var set))
            {
                set = new Dictionary<long, float>();
                cooldowns[unit] = set;
            }

            set[LevelKey(abilityId, levelIndex)] = seconds;
        }

        /// <summary>The seconds left of a unit's ability's cooldown, from the fake's time.</summary>
        public float AbilityCooldownLeft(unit unit, int abilityId)
        {
            if (!cooldownEnds.TryGetValue(unit, out var ends) || !ends.TryGetValue(abilityId, out var end))
            {
                return 0.0f;
            }

            return end > Time ? end - Time : 0.0f;
        }

        /// <summary>Starts a unit's ability's cooldown in place of what is left; 0 does nothing, as in the game (seen 11-08).</summary>
        public void StartAbilityCooldown(unit unit, int abilityId, float seconds)
        {
            if (seconds <= 0.0f)
            {
                return;
            }

            if (!cooldownEnds.TryGetValue(unit, out var ends))
            {
                ends = new Dictionary<int, float>();
                cooldownEnds[unit] = ends;
            }

            ends[abilityId] = Time + seconds;
        }

        /// <summary>Ends a unit's ability's cooldown.</summary>
        public void EndAbilityCooldown(unit unit, int abilityId)
        {
            if (cooldownEnds.TryGetValue(unit, out var ends))
            {
                ends.Remove(abilityId);
            }
        }

        /// <summary>The mana cost set for a unit's ability at a level; when none was set, its object data's while a Simulation plays on .NET, else 0.</summary>
        public int AbilityManaCost(unit unit, int abilityId, int levelIndex)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                return levelIndex >= 0 && levelIndex < instance.ManaCosts.Count ? instance.ManaCosts[levelIndex] : 0;
            }

            return manaCosts.TryGetValue(unit, out var set) && set.TryGetValue(LevelKey(abilityId, levelIndex), out var mana) ? mana : DeclaredManaCost(abilityId, levelIndex);
        }

        /// <summary>Sets the mana cost of a unit's ability at a level.</summary>
        public void SetAbilityManaCost(unit unit, int abilityId, int levelIndex, int mana)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                PutNumber(instance.ManaCosts, levelIndex, mana);
                return;
            }

            if (!manaCosts.TryGetValue(unit, out var set))
            {
                set = new Dictionary<long, int>();
                manaCosts[unit] = set;
            }

            set[LevelKey(abilityId, levelIndex)] = mana;
        }

        /// <summary>Whether an ability the unit has was marked a hero skill.</summary>
        public bool IsHeroAbility(unit unit, int abilityId)
        {
            return AbilityLevel(unit, abilityId) > 0 && heroAbilities.Contains(abilityId);
        }

        /// <summary>Records a hide-ability call.</summary>
        public void HideAbility(unit unit, int abilityId)
        {
            AbilityCalls.Add("hide " + abilityId);
        }

        /// <summary>Records a make-permanent call, and keeps (or stops keeping) the ability through a morph.</summary>
        public void MakeAbilityPermanent(unit unit, int abilityId, bool permanent = true)
        {
            AbilityCalls.Add((permanent ? "permanent " : "unpermanent ") + abilityId);
            if (!permanentAbilities.TryGetValue(unit, out var set))
            {
                if (!permanent)
                {
                    return;
                }

                set = new HashSet<int>();
                permanentAbilities[unit] = set;
            }

            if (permanent)
            {
                set.Add(abilityId);
            }
            else
            {
                set.Remove(abilityId);
            }
        }

        /// <summary>Records a remove-ability call, takes the ability from those code gave the unit, and answers whether it had it. The game fires the end-cast of a spell being cast inside the call (seen 11-02); this world fires it for every ability the unit had, which Moonwell passes over unless a cast of that ability is running.</summary>
        public bool RemoveAbility(unit unit, int abilityId)
        {
            AbilityCalls.Add("remove " + abilityId);
            var had = OwnAbilityLevel(unit, abilityId) > 0;
            SetAbilityLevel(unit, abilityId, 0);
            if (had)
            {
                ForgetUnitNumbers(unit, abilityId);
            }

            AddedTo(unit).Remove(abilityId);
            if (abilityId == CrowForm && crowFormed.Remove(unit))
            {
                floaters.Add(unit);
            }

            Dummies.AbilityRemoved(unit, abilityId);
            if (had && Listening.Contains(GameEvent.Spell))
            {
                Inbound.SpellEnded(unit, abilityId);
            }

            return had;
        }
    }
}
