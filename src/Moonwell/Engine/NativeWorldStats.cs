using System;

namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>Whether a unit is a hero.</summary>
        public bool IsHero(unit unit)
        {
            return Natives.IsUnitType(unit, Natives.UNIT_TYPE_HERO);
        }

        /// <summary>Whether a unit is an illusion: IsUnitIllusion.</summary>
        public bool IsIllusion(unit unit)
        {
            return Natives.IsUnitIllusion(unit);
        }

        /// <summary>Whether a unit is a structure: IsUnitType with UNIT_TYPE_STRUCTURE.</summary>
        public bool IsStructure(unit unit)
        {
            return Natives.IsUnitType(unit, Natives.UNIT_TYPE_STRUCTURE);
        }

        /// <summary>Whether a unit is of a kind: IsUnitType with the kind's UNIT_TYPE.</summary>
        public bool IsKind(unit unit, UnitKind kind)
        {
            var type = UnitTypeOf(kind);
            return type != null && Natives.IsUnitType(unit, type);
        }

        /// <summary>Adds a unit classification: UnitAddType with the kind's UNIT_TYPE.</summary>
        public void AddKind(unit unit, UnitKind kind)
        {
            var type = UnitTypeOf(kind);
            if (type != null)
            {
                Natives.UnitAddType(unit, type);
            }
        }

        private static unittype? UnitTypeOf(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Structure:
                    return Natives.UNIT_TYPE_STRUCTURE;
                case UnitKind.Worker:
                    return Natives.UNIT_TYPE_PEON;
                case UnitKind.TownHall:
                    return Natives.UNIT_TYPE_TOWNHALL;
                case UnitKind.Summoned:
                    return Natives.UNIT_TYPE_SUMMONED;
                case UnitKind.Mechanical:
                    return Natives.UNIT_TYPE_MECHANICAL;
                case UnitKind.Undead:
                    return Natives.UNIT_TYPE_UNDEAD;
                case UnitKind.Ancient:
                    return Natives.UNIT_TYPE_ANCIENT;
                case UnitKind.Giant:
                    return Natives.UNIT_TYPE_GIANT;
                case UnitKind.Tauren:
                    return Natives.UNIT_TYPE_TAUREN;
                case UnitKind.Suicidal:
                    return Natives.UNIT_TYPE_SAPPER;
                case UnitKind.Ranged:
                    return Natives.UNIT_TYPE_RANGED_ATTACKER;
                case UnitKind.Melee:
                    return Natives.UNIT_TYPE_MELEE_ATTACKER;
                case UnitKind.AttacksGround:
                    return Natives.UNIT_TYPE_ATTACKS_GROUND;
                case UnitKind.AttacksAir:
                    return Natives.UNIT_TYPE_ATTACKS_FLYING;
                default:
                    return null;
            }
        }

        /// <summary>UnitRemoveType with the kind's UNIT_TYPE.</summary>
        public void RemoveKind(unit unit, UnitKind kind)
        {
            var type = UnitTypeOf(kind);
            if (type != null)
            {
                Natives.UnitRemoveType(unit, type);
            }
        }

        /// <summary>The life of a unit, from the game.</summary>
        public float LifeOf(unit unit)
        {
            return Natives.GetWidgetLife(unit);
        }

        /// <summary>Sets the life of a unit in the game.</summary>
        public void SetLife(unit unit, float life)
        {
            Natives.SetWidgetLife(unit, life);
        }

        /// <summary>The most life a unit can have, from the game: BlzGetUnitMaxHP (SetUnitState does not change the most, seen 10-21).</summary>
        public float MaxLifeOf(unit unit)
        {
            return Natives.BlzGetUnitMaxHP(unit);
        }

        /// <summary>Sets the most life a unit can have in the game: BlzSetUnitMaxHP, which takes a whole number.</summary>
        public void SetMaxLife(unit unit, float life)
        {
            Natives.BlzSetUnitMaxHP(unit, (int)life);
        }

        /// <summary>The mana of a unit, from the game.</summary>
        public float ManaOf(unit unit)
        {
            return Natives.GetUnitState(unit, Natives.UNIT_STATE_MANA);
        }

        /// <summary>Sets the mana of a unit in the game.</summary>
        public void SetMana(unit unit, float mana)
        {
            Natives.SetUnitState(unit, Natives.UNIT_STATE_MANA, mana);
        }

        /// <summary>The most mana a unit can have, from the game: BlzGetUnitMaxMana (SetUnitState does not change the most, seen 10-21).</summary>
        public float MaxManaOf(unit unit)
        {
            return Natives.BlzGetUnitMaxMana(unit);
        }

        /// <summary>Sets the most mana a unit can have in the game: BlzSetUnitMaxMana, which takes a whole number.</summary>
        public void SetMaxMana(unit unit, float mana)
        {
            Natives.BlzSetUnitMaxMana(unit, (int)mana);
        }

        /// <summary>The armor of a unit, with every bonus: BlzGetUnitArmor.</summary>
        public float ArmorOf(unit unit)
        {
            return Natives.BlzGetUnitArmor(unit);
        }

        /// <summary>The middle of a unit's white damage: BlzGetUnitBaseDamage and the middle of its dice, of the first weapon.</summary>
        public float AverageDamageOf(unit unit)
        {
            return Natives.BlzGetUnitBaseDamage(unit, 0) + Natives.BlzGetUnitDiceNumber(unit, 0) * (Natives.BlzGetUnitDiceSides(unit, 0) + 1) / 2.0f;
        }

        /// <summary>Sets a unit's own base armor: BlzSetUnitArmor.</summary>
        public void SetBaseArmor(unit unit, float armor)
        {
            Natives.BlzSetUnitArmor(unit, armor);
        }

        /// <summary>Sets the middle of a unit's white damage, keeping its dice: BlzSetUnitBaseDamage of the first weapon to the number less the middle of the dice (BlzGetUnitDiceNumber and BlzGetUnitDiceSides), rounded to a whole number.</summary>
        public void SetAverageDamage(unit unit, float damage)
        {
            var middle = Natives.BlzGetUnitDiceNumber(unit, 0) * (Natives.BlzGetUnitDiceSides(unit, 0) + 1) / 2.0f;
            Natives.BlzSetUnitBaseDamage(unit, (int)Math.Floor(damage - middle + 0.5f), 0);
        }

        /// <summary>The cooldown of a unit's first weapon: BlzGetUnitAttackCooldown.</summary>
        public float AttackCooldownOf(unit unit)
        {
            return Natives.BlzGetUnitAttackCooldown(unit, 0);
        }

        /// <summary>A unit's acquisition range: GetUnitAcquireRange.</summary>
        public float AcquireRangeOf(unit unit)
        {
            return Natives.GetUnitAcquireRange(unit);
        }

        /// <summary>Sets a unit's acquisition range: SetUnitAcquireRange.</summary>
        public void SetAcquireRange(unit unit, float range)
        {
            Natives.SetUnitAcquireRange(unit, range);
        }

        /// <summary>The attack range of a unit's first weapon: BlzGetUnitWeaponRealField of UNIT_WEAPON_RF_ATTACK_RANGE at index 0.</summary>
        public float AttackRangeOf(unit unit)
        {
            return Natives.BlzGetUnitWeaponRealField(unit, Natives.UNIT_WEAPON_RF_ATTACK_RANGE, 0);
        }

        /// <summary>Adds to the attack range of a unit's first weapon: BlzSetUnitWeaponRealField at index 1, which adds its value to the range (a set at index 0 does nothing; seen 11-20).</summary>
        public void AddAttackRange(unit unit, float delta)
        {
            Natives.BlzSetUnitWeaponRealField(unit, Natives.UNIT_WEAPON_RF_ATTACK_RANGE, 1, delta);
        }

        /// <summary>A unit's cast point: BlzGetUnitRealField of UNIT_RF_CAST_POINT.</summary>
        public float CastPointOf(unit unit)
        {
            return Natives.BlzGetUnitRealField(unit, Natives.UNIT_RF_CAST_POINT);
        }

        /// <summary>Sets a unit's cast point: BlzSetUnitRealField of UNIT_RF_CAST_POINT, live on that unit alone (seen 11-19).</summary>
        public void SetCastPoint(unit unit, float seconds)
        {
            Natives.BlzSetUnitRealField(unit, Natives.UNIT_RF_CAST_POINT, seconds);
        }

        /// <summary>A unit's cast backswing: BlzGetUnitRealField of UNIT_RF_CAST_BACK_SWING.</summary>
        public float CastBackswingOf(unit unit)
        {
            return Natives.BlzGetUnitRealField(unit, Natives.UNIT_RF_CAST_BACK_SWING);
        }

        /// <summary>Sets a unit's cast backswing: BlzSetUnitRealField of UNIT_RF_CAST_BACK_SWING, live on that unit alone (seen 11-19).</summary>
        public void SetCastBackswing(unit unit, float seconds)
        {
            Natives.BlzSetUnitRealField(unit, Natives.UNIT_RF_CAST_BACK_SWING, seconds);
        }

        /// <summary>The move speed of a unit: GetUnitMoveSpeed.</summary>
        public float MoveSpeedOf(unit unit)
        {
            return Natives.GetUnitMoveSpeed(unit);
        }

        /// <summary>Sets the move speed of a unit: SetUnitMoveSpeed, held to the map's least and most speed (seen 10-21).</summary>
        public void SetMoveSpeed(unit unit, float speed)
        {
            Natives.SetUnitMoveSpeed(unit, speed);
        }

        /// <summary>A unit's own regeneration a second: its UNIT_RF_HIT_POINTS_REGENERATION_RATE or UNIT_RF_MANA_REGENERATION, to which a hero's attributes add (seen 11-08).</summary>
        public float RegenOf(unit unit, bool mana)
        {
            return mana ? Natives.BlzGetUnitRealField(unit, Natives.UNIT_RF_MANA_REGENERATION) : Natives.BlzGetUnitRealField(unit, Natives.UNIT_RF_HIT_POINTS_REGENERATION_RATE);
        }

        /// <summary>Sets a unit's own regeneration a second, which the game takes at once (seen 11-08).</summary>
        public void SetRegen(unit unit, bool mana, float perSecond)
        {
            Natives.BlzSetUnitRealField(unit, mana ? Natives.UNIT_RF_MANA_REGENERATION : Natives.UNIT_RF_HIT_POINTS_REGENERATION_RATE, perSecond);
        }

        /// <summary>Sets the level-1 field of an ability on a unit: BlzSetAbilityIntegerLevelField or BlzSetAbilityRealLevelField of the unit's copy.</summary>
        public void PutBonus(unit unit, int abilityId, int fieldId, bool real, float value)
        {
            var ability = Natives.BlzGetUnitAbility(unit, abilityId);
            if (real)
            {
                Natives.BlzSetAbilityRealLevelField(ability, Natives.ConvertAbilityRealLevelField(fieldId), 0, value);
            }
            else
            {
                Natives.BlzSetAbilityIntegerLevelField(ability, Natives.ConvertAbilityIntegerLevelField(fieldId), 0, (int)value);
            }
        }
    }
}
