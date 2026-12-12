namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>A unit's defense type as the game numbers it (UNIT_IF_DEFENSE_TYPE).</summary>
        int DefenseTypeOf(unit unit);

        /// <summary>Sets a unit's defense type by the game's number (UNIT_IF_DEFENSE_TYPE).</summary>
        void SetDefenseTypeOf(unit unit, int code);

        /// <summary>One number of a unit's bounty: part 0 is the base, 1 the dice and 2 the sides of each die, of its gold, or of its lumber when asked (UNIT_IF_GOLD_BOUNTY_AWARDED_*, UNIT_IF_LUMBER_BOUNTY_AWARDED_*).</summary>
        int BountyOf(unit unit, bool lumber, int part);

        /// <summary>Deals damage from a unit to another, with the game's attack, damage and weapon numbers; the damage event runs inside the call. Whether the game dealt it.</summary>
        bool DealDamage(unit source, unit target, float amount, bool attack, bool ranged, int attackType, int damageType, int weaponType);

        /// <summary>Deals damage from a unit to a destructable, with the game's attack, damage and weapon numbers (UnitDamageTarget).</summary>
        void DealDamageTo(unit source, destructable target, float amount, bool attack, bool ranged, int attackType, int damageType, int weaponType);
    }
}
