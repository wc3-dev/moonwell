namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Whether an item has its own instance of an ability now: BlzGetItemAbility answers one, while a unit holds the item and inside its pick-up and drop events; never for an item on the ground (seen 12-05).</summary>
        bool ItemHasAbility(item item, int abilityId);

        /// <summary>The number of levels of an item's instance of an ability (ABILITY_IF_LEVELS); 0 when the item has none now.</summary>
        int ItemAbilityLevels(item item, int abilityId);

        /// <summary>The full cooldown of an item's instance of an ability at a level counted from 0; the instance keeps what is set, with the item, to its next carrier (seen 12-05).</summary>
        float ItemAbilityCooldown(item item, int abilityId, int levelIndex);

        /// <summary>Sets the full cooldown of an item's instance of an ability at a level counted from 0.</summary>
        void SetItemAbilityCooldown(item item, int abilityId, int levelIndex, float seconds);

        /// <summary>The mana cost of an item's instance of an ability at a level counted from 0.</summary>
        int ItemAbilityManaCost(item item, int abilityId, int levelIndex);

        /// <summary>Sets the mana cost of an item's instance of an ability at a level counted from 0.</summary>
        void SetItemAbilityManaCost(item item, int abilityId, int levelIndex, int mana);

        /// <summary>The cast range of an item's instance of an ability at a level counted from 0.</summary>
        float ItemAbilityRange(item item, int abilityId, int levelIndex);

        /// <summary>Sets the cast range of an item's instance of an ability at a level counted from 0.</summary>
        void SetItemAbilityRange(item item, int abilityId, int levelIndex, float range);
    }
}
