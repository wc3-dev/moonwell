namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Whether a unit is a hero.</summary>
        bool IsHero(unit unit);

        /// <summary>Whether a unit is an illusion, as Mirror Image and a Wand of Illusion make.</summary>
        bool IsIllusion(unit unit);

        /// <summary>Whether a unit is a structure.</summary>
        bool IsStructure(unit unit);

        /// <summary>Whether a unit is of a kind, as IsUnitType reads it now.</summary>
        bool IsKind(unit unit, UnitKind kind);

        /// <summary>Adds a unit classification to a unit: UnitAddType.</summary>
        void AddKind(unit unit, UnitKind kind);

        /// <summary>Takes a classification off a unit (UnitRemoveType with the kind's UNIT_TYPE).</summary>
        void RemoveKind(unit unit, UnitKind kind);

        /// <summary>The life of a unit.</summary>
        float LifeOf(unit unit);

        /// <summary>Sets the life of a unit; a unit left at 0.405 life or less dies.</summary>
        void SetLife(unit unit, float life);

        /// <summary>The most life a unit can have.</summary>
        float MaxLifeOf(unit unit);

        /// <summary>Sets the most life a unit can have, as a whole number; a life above it falls to it.</summary>
        void SetMaxLife(unit unit, float life);

        /// <summary>The mana of a unit.</summary>
        float ManaOf(unit unit);

        /// <summary>Sets the mana of a unit.</summary>
        void SetMana(unit unit, float mana);

        /// <summary>The most mana a unit can have.</summary>
        float MaxManaOf(unit unit);

        /// <summary>Sets the most mana a unit can have, as a whole number; a mana above it falls to it.</summary>
        void SetMaxMana(unit unit, float mana);

        /// <summary>The armor of a unit, with every bonus.</summary>
        float ArmorOf(unit unit);

        /// <summary>The middle of a unit's white damage: its base damage and the middle of its dice, without bonuses.</summary>
        float AverageDamageOf(unit unit);

        /// <summary>Sets a unit's own base armor (BlzSetUnitArmor), the number its armor is made from.</summary>
        void SetBaseArmor(unit unit, float armor);

        /// <summary>Sets the middle of a unit's white damage to a number, keeping its dice, by setting its base damage (BlzSetUnitBaseDamage) to that number less the middle of the dice, to a whole number.</summary>
        void SetAverageDamage(unit unit, float damage);

        /// <summary>The seconds between a unit's attacks with its first weapon, without bonuses.</summary>
        float AttackCooldownOf(unit unit);

        /// <summary>How far a unit looks for an enemy to attack when idle, its acquisition range now.</summary>
        float AcquireRangeOf(unit unit);

        /// <summary>Sets how far a unit looks for an enemy to attack when idle.</summary>
        void SetAcquireRange(unit unit, float range);

        /// <summary>The attack range of a unit's first weapon, read with weapon index 0.</summary>
        float AttackRangeOf(unit unit);

        /// <summary>Adds an amount, negative to take away, to the attack range of a unit's first weapon: the game takes a change only as an add, through weapon index 1 (probe-stats-1).</summary>
        void AddAttackRange(unit unit, float delta);

        /// <summary>A unit's cast point, the seconds from the order's start of a cast to the spell's effect, as it has it now.</summary>
        float CastPointOf(unit unit);

        /// <summary>Sets a unit's cast point; the unit's alone, from its next cast (seen 11-19).</summary>
        void SetCastPoint(unit unit, float seconds);

        /// <summary>A unit's cast backswing, the seconds from the spell's effect to its finish, as it has it now.</summary>
        float CastBackswingOf(unit unit);

        /// <summary>Sets a unit's cast backswing; the unit's alone, from its next cast (seen 11-19).</summary>
        void SetCastBackswing(unit unit, float seconds);

        /// <summary>The move speed of a unit.</summary>
        float MoveSpeedOf(unit unit);

        /// <summary>Sets the move speed of a unit, which the game holds to the map's least and most speed.</summary>
        void SetMoveSpeed(unit unit, float speed);

        /// <summary>A unit's own life or mana regeneration a second, without what a hero's attributes add.</summary>
        float RegenOf(unit unit, bool mana);

        /// <summary>Sets a unit's own life or mana regeneration a second.</summary>
        void SetRegen(unit unit, bool mana, float perSecond);

        /// <summary>Sets the level-1 field of an ability a unit has, a whole number unless real; the game takes it at once for the stats' bonus abilities (seen 11-08).</summary>
        void PutBonus(unit unit, int abilityId, int fieldId, bool real, float value);
    }
}
