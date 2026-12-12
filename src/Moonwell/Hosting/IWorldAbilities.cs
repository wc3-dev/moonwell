using System.Collections.Generic;

namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>The level of an ability on a unit; 0 when the unit has none.</summary>
        int AbilityLevel(unit unit, int abilityId);

        /// <summary>Gives a unit an ability at level 1; false, and nothing changes, when the unit has it already or there is no such ability.</summary>
        bool AddAbility(unit unit, int abilityId);

        /// <summary>Sets the level of an ability on a unit, kept within the ability's levels, and answers the level it set; 0, and nothing changes, when the unit lacks the ability.</summary>
        int ChangeAbilityLevel(unit unit, int abilityId, int level);

        /// <summary>The full cooldown of a unit's ability at a level counted from 0, in seconds.</summary>
        float AbilityCooldown(unit unit, int abilityId, int levelIndex);

        /// <summary>Sets the full cooldown of a unit's ability at a level counted from 0, for its next casts.</summary>
        void SetAbilityCooldown(unit unit, int abilityId, int levelIndex, float seconds);

        /// <summary>The seconds left of a unit's ability's cooldown; 0 when it is ready.</summary>
        float AbilityCooldownLeft(unit unit, int abilityId);

        /// <summary>Starts a unit's ability's cooldown for so many seconds, more than 0, in place of what is left.</summary>
        void StartAbilityCooldown(unit unit, int abilityId, float seconds);

        /// <summary>Ends a unit's ability's cooldown, making it ready.</summary>
        void EndAbilityCooldown(unit unit, int abilityId);

        /// <summary>Ends the cooldown of every ability of a unit, and of its items' (UnitResetCooldown).</summary>
        void ResetCooldowns(unit unit);

        /// <summary>The number of levels an ability the unit has; 0 when it lacks it (ABILITY_IF_LEVELS).</summary>
        int AbilityLevelCount(unit unit, int abilityId);

        /// <summary>Disables an ability of a unit, or enables it again (BlzUnitDisableAbility); the button is hidden too when asked.</summary>
        void DisableAbility(unit unit, int abilityId, bool disable, bool hideButton);

        /// <summary>The mana cost of a unit's ability at a level counted from 0.</summary>
        int AbilityManaCost(unit unit, int abilityId, int levelIndex);

        /// <summary>Sets the mana cost of a unit's ability at a level counted from 0, for its next casts.</summary>
        void SetAbilityManaCost(unit unit, int abilityId, int levelIndex, int mana);

        /// <summary>The cast range of a unit's ability at a level counted from 0.</summary>
        float AbilityRange(unit unit, int abilityId, int levelIndex);

        /// <summary>Sets the cast range of a unit's own copy of an ability at a level counted from 0, for its next casts.</summary>
        void SetAbilityRange(unit unit, int abilityId, int levelIndex, float range);

        /// <summary>The casting time of a unit's ability at a level counted from 0: the seconds the caster goes on casting after the effect, before the spell finishes.</summary>
        float AbilityCastTime(unit unit, int abilityId, int levelIndex);

        /// <summary>The follow through time of a unit's ability at a level counted from 0: how long a Channel-based spell channels; 0 for a spell without the field.</summary>
        float AbilityFollowThrough(unit unit, int abilityId, int levelIndex);

        /// <summary>The ids of the abilities a unit has now, in the game's order, the helper abilities Moonwell gave it included; empty for a unit with none.</summary>
        List<int> AbilityIdsOf(unit unit);

        /// <summary>Whether an ability the unit has is a hero skill; false when the unit lacks it.</summary>
        bool IsHeroAbility(unit unit, int abilityId);

        /// <summary>Hides an ability on a unit.</summary>
        void HideAbility(unit unit, int abilityId);

        /// <summary>Makes an ability code gave a unit stay through a morph (or not), which otherwise takes it away.</summary>
        void MakeAbilityPermanent(unit unit, int abilityId, bool permanent = true);

        /// <summary>Takes an ability from a unit; false when the unit lacks it.</summary>
        bool RemoveAbility(unit unit, int abilityId);

        /// <summary>The area of an ability a unit has, at its level; 0 when it has none.</summary>
        float AbilityArea(unit unit, int abilityId);

        /// <summary>Takes the range, mana and cooldown off a unit's own copy of an ability at a level, so a dummy casts it anywhere at once (seen 11-03): range 99999, mana 0, cooldown 0.</summary>
        void FreeCasting(unit unit, int abilityId, int level);

        /// <summary>The longer of an ability's normal and hero duration at a level, on a unit's copy.</summary>
        float SpellLasts(unit unit, int abilityId, int level);

        /// <summary>An ability's duration at a level, on a unit's copy, for a target that is a hero (the hero duration) or not (the normal one).</summary>
        float SpellLastsOn(unit unit, int abilityId, int level, bool hero);
    }
}
