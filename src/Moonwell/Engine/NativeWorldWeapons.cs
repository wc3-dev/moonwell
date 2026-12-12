namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>The base damage of a unit's weapon: BlzGetUnitBaseDamage.</summary>
        public int BaseDamageOf(unit unit, int weapon)
        {
            return Natives.BlzGetUnitBaseDamage(unit, weapon);
        }

        /// <summary>Sets the base damage of a unit's weapon: BlzSetUnitBaseDamage.</summary>
        public void SetBaseDamage(unit unit, int damage, int weapon)
        {
            Natives.BlzSetUnitBaseDamage(unit, damage, weapon);
        }

        /// <summary>How many dice a unit's weapon rolls: BlzGetUnitDiceNumber.</summary>
        public int DiceNumberOf(unit unit, int weapon)
        {
            return Natives.BlzGetUnitDiceNumber(unit, weapon);
        }

        /// <summary>Sets how many dice a unit's weapon rolls: BlzSetUnitDiceNumber.</summary>
        public void SetDiceNumber(unit unit, int dice, int weapon)
        {
            Natives.BlzSetUnitDiceNumber(unit, dice, weapon);
        }

        /// <summary>The sides of each die a unit's weapon rolls: BlzGetUnitDiceSides.</summary>
        public int DiceSidesOf(unit unit, int weapon)
        {
            return Natives.BlzGetUnitDiceSides(unit, weapon);
        }

        /// <summary>Sets the sides of each die a unit's weapon rolls: BlzSetUnitDiceSides.</summary>
        public void SetDiceSides(unit unit, int sides, int weapon)
        {
            Natives.BlzSetUnitDiceSides(unit, sides, weapon);
        }

        /// <summary>The cooldown of one of a unit's weapons: BlzGetUnitAttackCooldown.</summary>
        public float WeaponCooldownOf(unit unit, int weapon)
        {
            return Natives.BlzGetUnitAttackCooldown(unit, weapon);
        }

        /// <summary>Sets the cooldown of one of a unit's weapons: BlzSetUnitAttackCooldown.</summary>
        public void SetWeaponCooldown(unit unit, float seconds, int weapon)
        {
            Natives.BlzSetUnitAttackCooldown(unit, seconds, weapon);
        }

        /// <summary>The attack range of one of a unit's weapons: BlzGetUnitWeaponRealField of UNIT_WEAPON_RF_ATTACK_RANGE at that weapon's index.</summary>
        public float WeaponRangeOf(unit unit, int weapon)
        {
            return Natives.BlzGetUnitWeaponRealField(unit, Natives.UNIT_WEAPON_RF_ATTACK_RANGE, weapon);
        }

        /// <summary>ABILITY_IF_MISSILE_SPEED of a unit's copy of an ability.</summary>
        public int ProjectileSpeedOf(unit unit, int abilityId)
        {
            return Natives.BlzGetAbilityIntegerField(Natives.BlzGetUnitAbility(unit, abilityId), Natives.ABILITY_IF_MISSILE_SPEED);
        }
    }
}
