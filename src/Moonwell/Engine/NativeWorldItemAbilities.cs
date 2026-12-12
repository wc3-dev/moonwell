namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>Whether an item has its own instance of an ability now: BlzGetItemAbility answers one (seen 12-05: while a unit holds the item and inside its pick-up and drop events, never on the ground).</summary>
        public bool ItemHasAbility(item item, int abilityId)
        {
            return Natives.BlzGetItemAbility(item, abilityId) != null;
        }

        /// <summary>The number of levels of an item's instance of an ability: BlzGetAbilityIntegerField of ABILITY_IF_LEVELS; 0 when the item has none now.</summary>
        public int ItemAbilityLevels(item item, int abilityId)
        {
            var ability = Natives.BlzGetItemAbility(item, abilityId);
            return ability == null ? 0 : Natives.BlzGetAbilityIntegerField(ability, Natives.ABILITY_IF_LEVELS);
        }

        /// <summary>The full cooldown of an item's instance of an ability at a level: BlzGetAbilityRealLevelField of ABILITY_RLF_COOLDOWN.</summary>
        public float ItemAbilityCooldown(item item, int abilityId, int levelIndex)
        {
            return Natives.BlzGetAbilityRealLevelField(Natives.BlzGetItemAbility(item, abilityId), Natives.ABILITY_RLF_COOLDOWN, levelIndex);
        }

        /// <summary>Sets the full cooldown of an item's instance of an ability at a level: BlzSetAbilityRealLevelField of ABILITY_RLF_COOLDOWN.</summary>
        public void SetItemAbilityCooldown(item item, int abilityId, int levelIndex, float seconds)
        {
            Natives.BlzSetAbilityRealLevelField(Natives.BlzGetItemAbility(item, abilityId), Natives.ABILITY_RLF_COOLDOWN, levelIndex, seconds);
        }

        /// <summary>The mana cost of an item's instance of an ability at a level: BlzGetAbilityIntegerLevelField of ABILITY_ILF_MANA_COST.</summary>
        public int ItemAbilityManaCost(item item, int abilityId, int levelIndex)
        {
            return Natives.BlzGetAbilityIntegerLevelField(Natives.BlzGetItemAbility(item, abilityId), Natives.ABILITY_ILF_MANA_COST, levelIndex);
        }

        /// <summary>Sets the mana cost of an item's instance of an ability at a level: BlzSetAbilityIntegerLevelField of ABILITY_ILF_MANA_COST.</summary>
        public void SetItemAbilityManaCost(item item, int abilityId, int levelIndex, int mana)
        {
            Natives.BlzSetAbilityIntegerLevelField(Natives.BlzGetItemAbility(item, abilityId), Natives.ABILITY_ILF_MANA_COST, levelIndex, mana);
        }

        /// <summary>The cast range of an item's instance of an ability at a level: BlzGetAbilityRealLevelField of ABILITY_RLF_CAST_RANGE.</summary>
        public float ItemAbilityRange(item item, int abilityId, int levelIndex)
        {
            return Natives.BlzGetAbilityRealLevelField(Natives.BlzGetItemAbility(item, abilityId), Natives.ABILITY_RLF_CAST_RANGE, levelIndex);
        }

        /// <summary>Sets the cast range of an item's instance of an ability at a level: BlzSetAbilityRealLevelField of ABILITY_RLF_CAST_RANGE.</summary>
        public void SetItemAbilityRange(item item, int abilityId, int levelIndex, float range)
        {
            Natives.BlzSetAbilityRealLevelField(Natives.BlzGetItemAbility(item, abilityId), Natives.ABILITY_RLF_CAST_RANGE, levelIndex, range);
        }
    }
}
