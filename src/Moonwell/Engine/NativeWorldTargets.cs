namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>BlzIsUnitInvulnerable.</summary>
        public bool IsInvulnerable(unit unit)
        {
            return Natives.BlzIsUnitInvulnerable(unit);
        }

        /// <summary>SetUnitInvulnerable.</summary>
        public void SetInvulnerable(unit unit, bool invulnerable)
        {
            Natives.SetUnitInvulnerable(unit, invulnerable);
        }

        /// <summary>IsUnitType with UNIT_TYPE_GROUND.</summary>
        public bool IsGround(unit unit)
        {
            return Natives.IsUnitType(unit, Natives.UNIT_TYPE_GROUND);
        }

        /// <summary>SetUnitPathing.</summary>
        public void SetPathing(unit unit, bool on)
        {
            Natives.SetUnitPathing(unit, on);
        }

        /// <summary>IsUnitType with UNIT_TYPE_MAGIC_IMMUNE.</summary>
        public bool IsMagicImmune(unit unit)
        {
            return Natives.IsUnitType(unit, Natives.UNIT_TYPE_MAGIC_IMMUNE);
        }

        /// <summary>IsUnitType with UNIT_TYPE_ETHEREAL.</summary>
        public bool IsEthereal(unit unit)
        {
            return Natives.IsUnitType(unit, Natives.UNIT_TYPE_ETHEREAL);
        }

        /// <summary>BlzGetUnitIntegerField with UNIT_IF_TARGETED_AS.</summary>
        public int TargetedAsOf(unit unit)
        {
            return Natives.BlzGetUnitIntegerField(unit, Natives.UNIT_IF_TARGETED_AS);
        }

        /// <summary>BlzGetUnitWeaponBooleanField with UNIT_WEAPON_BF_ATTACKS_ENABLED.</summary>
        public bool AttackEnabledOf(unit unit, int weapon)
        {
            return Natives.BlzGetUnitWeaponBooleanField(unit, Natives.UNIT_WEAPON_BF_ATTACKS_ENABLED, weapon);
        }

        /// <summary>BlzGetUnitWeaponIntegerField with UNIT_WEAPON_IF_ATTACK_TARGETS_ALLOWED.</summary>
        public int AttackTargetsOf(unit unit, int weapon)
        {
            return Natives.BlzGetUnitWeaponIntegerField(unit, Natives.UNIT_WEAPON_IF_ATTACK_TARGETS_ALLOWED, weapon);
        }

        /// <summary>BlzGetUnitWeaponIntegerField with UNIT_WEAPON_IF_ATTACK_ATTACK_TYPE.</summary>
        public int AttackTypeOf(unit unit, int weapon)
        {
            return Natives.BlzGetUnitWeaponIntegerField(unit, Natives.UNIT_WEAPON_IF_ATTACK_ATTACK_TYPE, weapon);
        }

        /// <summary>BlzSetUnitWeaponBooleanField with UNIT_WEAPON_BF_ATTACKS_ENABLED.</summary>
        public void SetAttackEnabled(unit unit, int weapon, bool enabled)
        {
            Natives.BlzSetUnitWeaponBooleanField(unit, Natives.UNIT_WEAPON_BF_ATTACKS_ENABLED, weapon, enabled);
        }

        /// <summary>BlzGetUnitCollisionSize.</summary>
        public float CollisionSizeOf(unit unit)
        {
            return Natives.BlzGetUnitCollisionSize(unit);
        }

        /// <summary>GetUnitRallyUnit.</summary>
        public unit? RallyUnitOf(unit unit)
        {
            return Natives.GetUnitRallyUnit(unit);
        }

        /// <summary>BlzIsUnitSelectable.</summary>
        public bool IsSelectable(unit unit)
        {
            return Natives.BlzIsUnitSelectable(unit);
        }

        /// <summary>SetPlayerController.</summary>
        public void SetControllerOf(player player, int controller)
        {
            var control = controller == 0 ? Natives.MAP_CONTROL_USER
                : controller == 1 ? Natives.MAP_CONTROL_COMPUTER
                : controller == 2 ? Natives.MAP_CONTROL_RESCUABLE
                : controller == 3 ? Natives.MAP_CONTROL_NEUTRAL
                : controller == 4 ? Natives.MAP_CONTROL_CREEP
                : Natives.MAP_CONTROL_NONE;
            Natives.SetPlayerController(player, control);
        }

        /// <summary>BlzSetAbilityPosX and BlzSetAbilityPosY.</summary>
        public void SetButtonPosition(int abilityId, int column, int row)
        {
            Natives.BlzSetAbilityPosX(abilityId, column);
            Natives.BlzSetAbilityPosY(abilityId, row);
        }

        /// <summary>BlzGetAbilityPosX or BlzGetAbilityPosY.</summary>
        public int ButtonPositionOf(int abilityId, bool row)
        {
            return row ? Natives.BlzGetAbilityPosY(abilityId) : Natives.BlzGetAbilityPosX(abilityId);
        }

        /// <summary>Whether the build registered the ability's lists: the natives read no ability's targets (seen 10-20).</summary>
        public bool CarriesAbilityTargets(int abilityId)
        {
            return ObjectTypes.CarriesTargets(abilityId);
        }

        /// <summary>The list the build registered for the ability.</summary>
        public int AbilityTargetsOf(int abilityId, int levelIndex)
        {
            return ObjectTypes.TargetsOf(abilityId, levelIndex);
        }

        /// <summary>Whether the unit's type flies: IsUnitType with UNIT_TYPE_FLYING.</summary>
        public bool CanFly(unit unit)
        {
            return Natives.IsUnitType(unit, Natives.UNIT_TYPE_FLYING);
        }
    }
}
