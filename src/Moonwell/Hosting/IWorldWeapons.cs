namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>The base damage of one of a unit's weapons, 0 for its first and 1 for its second, without its dice or bonuses (BlzGetUnitBaseDamage).</summary>
        int BaseDamageOf(unit unit, int weapon);

        /// <summary>Sets the base damage of a unit's weapon (BlzSetUnitBaseDamage), the dice kept.</summary>
        void SetBaseDamage(unit unit, int damage, int weapon);

        /// <summary>How many dice a unit's weapon rolls (BlzGetUnitDiceNumber).</summary>
        int DiceNumberOf(unit unit, int weapon);

        /// <summary>Sets how many dice a unit's weapon rolls (BlzSetUnitDiceNumber).</summary>
        void SetDiceNumber(unit unit, int dice, int weapon);

        /// <summary>The sides of each die a unit's weapon rolls (BlzGetUnitDiceSides).</summary>
        int DiceSidesOf(unit unit, int weapon);

        /// <summary>Sets the sides of each die a unit's weapon rolls (BlzSetUnitDiceSides).</summary>
        void SetDiceSides(unit unit, int sides, int weapon);

        /// <summary>The seconds between a unit's attacks with one of its weapons, without bonuses (BlzGetUnitAttackCooldown).</summary>
        float WeaponCooldownOf(unit unit, int weapon);

        /// <summary>Sets the seconds between a unit's attacks with one of its weapons (BlzSetUnitAttackCooldown).</summary>
        void SetWeaponCooldown(unit unit, float seconds, int weapon);

        /// <summary>The attack range of one of a unit's weapons, read with that weapon's index; 0 for a weapon the unit lacks.</summary>
        float WeaponRangeOf(unit unit, int weapon);

        /// <summary>The missile speed of a unit's copy of an ability; 0 for one with no missile.</summary>
        int ProjectileSpeedOf(unit unit, int abilityId);
    }
}
