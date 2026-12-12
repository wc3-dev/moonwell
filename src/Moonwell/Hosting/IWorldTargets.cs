namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Whether a unit is invulnerable now (BlzIsUnitInvulnerable).</summary>
        bool IsInvulnerable(unit unit);

        /// <summary>Makes a unit invulnerable or not: SetUnitInvulnerable.</summary>
        void SetInvulnerable(unit unit, bool invulnerable);

        /// <summary>Whether a unit is a ground unit now (UNIT_TYPE_GROUND).</summary>
        bool IsGround(unit unit);

        /// <summary>Lets a unit walk through others and through the map's obstacles, or stops it: SetUnitPathing.</summary>
        void SetPathing(unit unit, bool on);

        /// <summary>Whether a unit is immune to spells now (UNIT_TYPE_MAGIC_IMMUNE).</summary>
        bool IsMagicImmune(unit unit);

        /// <summary>Whether a unit is ethereal now, as Banish makes one (UNIT_TYPE_ETHEREAL).</summary>
        bool IsEthereal(unit unit);

        /// <summary>The kinds a unit is targeted as (its Targeted As), in the game's target flags.</summary>
        int TargetedAsOf(unit unit);

        /// <summary>Whether a unit's weapon, 0 for its first and 1 for its second, is enabled.</summary>
        bool AttackEnabledOf(unit unit, int weapon);

        /// <summary>What a unit's weapon may attack (its Targets Allowed), in the game's target flags.</summary>
        int AttackTargetsOf(unit unit, int weapon);

        /// <summary>The attack type of a unit's weapon, as JASS's ATTACK_TYPE_* number it (magic is 4).</summary>
        int AttackTypeOf(unit unit, int weapon);

        /// <summary>Turns a unit's weapon, 0 for its first and 1 for its second, on or off (UNIT_WEAPON_BF_ATTACKS_ENABLED).</summary>
        void SetAttackEnabled(unit unit, int weapon, bool enabled);

        /// <summary>The size of a unit's collision circle as the game reads it now (BlzGetUnitCollisionSize).</summary>
        float CollisionSizeOf(unit unit);

        /// <summary>The unit a building's rally point is set on (GetUnitRallyUnit); null when it is set on none.</summary>
        unit? RallyUnitOf(unit unit);

        /// <summary>Whether a player can select a unit (BlzIsUnitSelectable).</summary>
        bool IsSelectable(unit unit);

        /// <summary>Sets who controls a player, as Controller counts it (SetPlayerController).</summary>
        void SetControllerOf(player player, int controller);

        /// <summary>Moves an ability's button on the command card, for every unit that has the ability (BlzSetAbilityPosX and BlzSetAbilityPosY): column from the left and row from the top.</summary>
        void SetButtonPosition(int abilityId, int column, int row);

        /// <summary>An ability's button column, or its row (BlzGetAbilityPosX, BlzGetAbilityPosY).</summary>
        int ButtonPositionOf(int abilityId, bool row);

        /// <summary>Whether the map carries an ability's Targets Allowed, which AbilityTargetsOf reads.</summary>
        bool CarriesAbilityTargets(int abilityId);

        /// <summary>What an ability may target at a level index (its Targets Allowed), in the game's target flags, the last level's past its levels; 0 when the map does not carry the list.</summary>
        int AbilityTargetsOf(int abilityId, int levelIndex);

        /// <summary>Whether the unit's type flies.</summary>
        bool CanFly(unit unit);
    }
}
