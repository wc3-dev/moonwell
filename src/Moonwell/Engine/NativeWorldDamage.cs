namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>BlzGetUnitIntegerField of UNIT_IF_DEFENSE_TYPE.</summary>
        public int DefenseTypeOf(unit unit)
        {
            return Natives.BlzGetUnitIntegerField(unit, Natives.UNIT_IF_DEFENSE_TYPE);
        }

        /// <summary>BlzSetUnitIntegerField of UNIT_IF_DEFENSE_TYPE.</summary>
        public void SetDefenseTypeOf(unit unit, int code)
        {
            Natives.BlzSetUnitIntegerField(unit, Natives.UNIT_IF_DEFENSE_TYPE, code);
        }

        /// <summary>BlzGetUnitIntegerField of the unit's bounty fields.</summary>
        public int BountyOf(unit unit, bool lumber, int part)
        {
            if (lumber)
            {
                return Natives.BlzGetUnitIntegerField(unit, part == 0 ? Natives.UNIT_IF_LUMBER_BOUNTY_AWARDED_BASE : part == 1 ? Natives.UNIT_IF_LUMBER_BOUNTY_AWARDED_NUMBER_OF_DICE : Natives.UNIT_IF_LUMBER_BOUNTY_AWARDED_SIDES_PER_DIE);
            }

            return Natives.BlzGetUnitIntegerField(unit, part == 0 ? Natives.UNIT_IF_GOLD_BOUNTY_AWARDED_BASE : part == 1 ? Natives.UNIT_IF_GOLD_BOUNTY_AWARDED_NUMBER_OF_DICE : Natives.UNIT_IF_GOLD_BOUNTY_AWARDED_SIDES_PER_DIE);
        }

        /// <summary>Deals damage from a unit to another, with the game's attack, damage and weapon numbers; the damage event runs inside the call. Whether the game dealt it.</summary>
        public bool DealDamage(unit source, unit target, float amount, bool attack, bool ranged, int attackType, int damageType, int weaponType)
        {
            return Natives.UnitDamageTarget(source, target, amount, attack, ranged, Natives.ConvertAttackType(attackType), Natives.ConvertDamageType(damageType), Natives.ConvertWeaponType(weaponType));
        }

        /// <summary>Deals damage from a unit to a destructable, with the game's attack, damage and weapon numbers.</summary>
        public void DealDamageTo(unit source, destructable target, float amount, bool attack, bool ranged, int attackType, int damageType, int weaponType)
        {
            Natives.UnitDamageTarget(source, target, amount, attack, ranged, Natives.ConvertAttackType(attackType), Natives.ConvertDamageType(damageType), Natives.ConvertWeaponType(weaponType));
        }
    }
}
