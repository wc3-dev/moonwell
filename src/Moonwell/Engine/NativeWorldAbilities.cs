using System.Collections.Generic;

namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>A dummy's reach: farther than any map.</summary>
        private const float DummyRange = 99999.0f;

        /// <summary>The level of an ability on a unit; 0 when the unit has none.</summary>
        public int AbilityLevel(unit unit, int abilityId)
        {
            return Natives.GetUnitAbilityLevel(unit, abilityId);
        }

        /// <summary>Gives a unit an ability: UnitAddAbility, which answers false for an ability the unit has (seen 11-02).</summary>
        public bool AddAbility(unit unit, int abilityId)
        {
            return Natives.UnitAddAbility(unit, abilityId);
        }

        /// <summary>Sets the level of an ability on a unit: SetUnitAbilityLevel, which keeps it within the ability's levels and answers 0 for an ability the unit lacks (seen 11-02).</summary>
        public int ChangeAbilityLevel(unit unit, int abilityId, int level)
        {
            return Natives.SetUnitAbilityLevel(unit, abilityId, level);
        }

        /// <summary>The full cooldown of a unit's ability at a level.</summary>
        public float AbilityCooldown(unit unit, int abilityId, int levelIndex)
        {
            return Natives.BlzGetUnitAbilityCooldown(unit, abilityId, levelIndex);
        }

        /// <summary>Sets the full cooldown of a unit's ability at a level.</summary>
        public void SetAbilityCooldown(unit unit, int abilityId, int levelIndex, float seconds)
        {
            Natives.BlzSetUnitAbilityCooldown(unit, abilityId, levelIndex, seconds);
        }

        /// <summary>The seconds left of a unit's ability's cooldown.</summary>
        public float AbilityCooldownLeft(unit unit, int abilityId)
        {
            return Natives.BlzGetUnitAbilityCooldownRemaining(unit, abilityId);
        }

        /// <summary>Starts a unit's ability's cooldown, shown on its button (seen 11-08).</summary>
        public void StartAbilityCooldown(unit unit, int abilityId, float seconds)
        {
            Natives.BlzStartUnitAbilityCooldown(unit, abilityId, seconds);
        }

        /// <summary>Ends a unit's ability's cooldown.</summary>
        public void EndAbilityCooldown(unit unit, int abilityId)
        {
            Natives.BlzEndUnitAbilityCooldown(unit, abilityId);
        }

        /// <summary>UnitResetCooldown.</summary>
        public void ResetCooldowns(unit unit)
        {
            Natives.UnitResetCooldown(unit);
        }

        /// <summary>The number of levels of an ability the unit has, from its ABILITY_IF_LEVELS field; 0 when it lacks it.</summary>
        public int AbilityLevelCount(unit unit, int abilityId)
        {
            var ability = Natives.BlzGetUnitAbility(unit, abilityId);
            return ability == null ? 0 : Natives.BlzGetAbilityIntegerField(ability, Natives.ABILITY_IF_LEVELS);
        }

        /// <summary>BlzUnitDisableAbility.</summary>
        public void DisableAbility(unit unit, int abilityId, bool disable, bool hideButton)
        {
            Natives.BlzUnitDisableAbility(unit, abilityId, disable, hideButton);
        }

        /// <summary>The mana cost of a unit's ability at a level.</summary>
        public int AbilityManaCost(unit unit, int abilityId, int levelIndex)
        {
            return Natives.BlzGetUnitAbilityManaCost(unit, abilityId, levelIndex);
        }

        /// <summary>Sets the mana cost of a unit's ability at a level.</summary>
        public void SetAbilityManaCost(unit unit, int abilityId, int levelIndex, int mana)
        {
            Natives.BlzSetUnitAbilityManaCost(unit, abilityId, levelIndex, mana);
        }

        /// <summary>The cast range of a unit's ability at a level: BlzGetAbilityRealLevelField of ABILITY_RLF_CAST_RANGE.</summary>
        public float AbilityRange(unit unit, int abilityId, int levelIndex)
        {
            return Natives.BlzGetAbilityRealLevelField(Natives.BlzGetUnitAbility(unit, abilityId), Natives.ABILITY_RLF_CAST_RANGE, levelIndex);
        }

        /// <summary>The casting time of a unit's ability at a level: BlzGetAbilityRealLevelField of ABILITY_RLF_CASTING_TIME.</summary>
        public float AbilityCastTime(unit unit, int abilityId, int levelIndex)
        {
            return Natives.BlzGetAbilityRealLevelField(Natives.BlzGetUnitAbility(unit, abilityId), Natives.ABILITY_RLF_CASTING_TIME, levelIndex);
        }

        /// <summary>The follow through time of a unit's ability at a level: BlzGetAbilityRealLevelField of ABILITY_RLF_FOLLOW_THROUGH_TIME.</summary>
        public float AbilityFollowThrough(unit unit, int abilityId, int levelIndex)
        {
            return Natives.BlzGetAbilityRealLevelField(Natives.BlzGetUnitAbility(unit, abilityId), Natives.ABILITY_RLF_FOLLOW_THROUGH_TIME, levelIndex);
        }

        /// <summary>Sets the cast range of a unit's own copy of an ability at a level: BlzSetAbilityRealLevelField of ABILITY_RLF_CAST_RANGE.</summary>
        public void SetAbilityRange(unit unit, int abilityId, int levelIndex, float range)
        {
            Natives.BlzSetAbilityRealLevelField(Natives.BlzGetUnitAbility(unit, abilityId), Natives.ABILITY_RLF_CAST_RANGE, levelIndex, range);
        }

        /// <summary>The most abilities a walk over a unit's ability list goes through, far above what a unit has: a world that never answers nothing (a stub) cannot hang the map.</summary>
        private const int MostAbilities = 256;

        /// <summary>The ids of the abilities a unit has: BlzGetUnitAbilityByIndex from 0 until it answers nothing, each by BlzGetAbilityId, at most MostAbilities. A development build reports a walk that reaches the most.</summary>
        public List<int> AbilityIdsOf(unit unit)
        {
            var ids = new List<int>();
            var ability = Natives.BlzGetUnitAbilityByIndex(unit, 0);
            while (ability != null && ids.Count < MostAbilities)
            {
                ids.Add(Natives.BlzGetAbilityId(ability));
                ability = Natives.BlzGetUnitAbilityByIndex(unit, ids.Count);
            }

            if (ability != null)
            {
                Dev.Report("Moonwell.AbilityIdsOf", "stopped at " + MostAbilities + " abilities: the game never said a unit's ability list ended");
            }

            return ids;
        }

        /// <summary>Whether an ability the unit has is a hero skill, by its hero ability field.</summary>
        public bool IsHeroAbility(unit unit, int abilityId)
        {
            var ability = Natives.BlzGetUnitAbility(unit, abilityId);
            return ability != null && Natives.BlzGetAbilityBooleanField(ability, Natives.ABILITY_BF_HERO_ABILITY);
        }

        /// <summary>Hides an ability on a unit.</summary>
        public void HideAbility(unit unit, int abilityId)
        {
            Natives.BlzUnitHideAbility(unit, abilityId, true);
        }

        /// <summary>Makes an ability stay through a morph (or not): UnitMakeAbilityPermanent.</summary>
        public void MakeAbilityPermanent(unit unit, int abilityId, bool permanent = true)
        {
            Natives.UnitMakeAbilityPermanent(unit, permanent, abilityId);
        }

        /// <summary>Takes an ability from a unit: UnitRemoveAbility.</summary>
        public bool RemoveAbility(unit unit, int abilityId)
        {
            return Natives.UnitRemoveAbility(unit, abilityId);
        }

        /// <summary>The area of an ability a unit has, at its level: BlzGetAbilityRealLevelField of ABILITY_RLF_AREA_OF_EFFECT; 0 when it has none.</summary>
        public float AbilityArea(unit unit, int abilityId)
        {
            var level = Natives.GetUnitAbilityLevel(unit, abilityId);
            if (level <= 0)
            {
                return 0.0f;
            }

            return Natives.BlzGetAbilityRealLevelField(Natives.BlzGetUnitAbility(unit, abilityId), Natives.ABILITY_RLF_AREA_OF_EFFECT, level - 1);
        }

        /// <summary>Range 99999, mana 0 and cooldown 0 on a unit's copy of an ability at a level: BlzSetAbilityRealLevelField, BlzSetUnitAbilityManaCost, BlzSetUnitAbilityCooldown.</summary>
        public void FreeCasting(unit unit, int abilityId, int level)
        {
            Natives.BlzSetAbilityRealLevelField(Natives.BlzGetUnitAbility(unit, abilityId), Natives.ABILITY_RLF_CAST_RANGE, level - 1, DummyRange);
            Natives.BlzSetUnitAbilityManaCost(unit, abilityId, level - 1, 0);
            Natives.BlzSetUnitAbilityCooldown(unit, abilityId, level - 1, 0.0f);
        }

        /// <summary>The longer of ABILITY_RLF_DURATION_NORMAL and _HERO at a level.</summary>
        public float SpellLasts(unit unit, int abilityId, int level)
        {
            var ability = Natives.BlzGetUnitAbility(unit, abilityId);
            var normal = Natives.BlzGetAbilityRealLevelField(ability, Natives.ABILITY_RLF_DURATION_NORMAL, level - 1);
            var hero = Natives.BlzGetAbilityRealLevelField(ability, Natives.ABILITY_RLF_DURATION_HERO, level - 1);
            return normal > hero ? normal : hero;
        }

        /// <summary>ABILITY_RLF_DURATION_HERO at a level for a target that is a hero, else ABILITY_RLF_DURATION_NORMAL.</summary>
        public float SpellLastsOn(unit unit, int abilityId, int level, bool hero)
        {
            return Natives.BlzGetAbilityRealLevelField(Natives.BlzGetUnitAbility(unit, abilityId), hero ? Natives.ABILITY_RLF_DURATION_HERO : Natives.ABILITY_RLF_DURATION_NORMAL, level - 1);
        }
    }
}
