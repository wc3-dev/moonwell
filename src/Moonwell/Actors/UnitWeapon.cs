namespace Moonwell
{
    /// <summary>
    /// One of a unit's two weapons, from <c>unit.Weapon(0)</c> for the first and <c>unit.Weapon(1)</c> for the second: its base
    /// damage, dice, cooldown and attack range, read from the game now and set. A view, not a copy: it holds the unit and the
    /// index, and reads and writes the game each time. Once the game has removed the unit a read gives 0 and a set does nothing.
    /// The numbers are the weapon's own, without the bonuses that sit on top of them: <c>Stat.Damage</c>'s green bonus, an
    /// attack speed bonus, an item's. A unit with one weapon has a second whose numbers read 0 and whose attack is off.
    /// </summary>
    public readonly struct UnitWeapon
    {
        private readonly Unit unit;

        private readonly int index;

        internal UnitWeapon(Unit unit, int index)
        {
            this.unit = unit;
            this.index = index;
        }

        /// <summary>The weapon's number: 0 for the first, 1 for the second.</summary>
        [LocalSafe]
        public int Index => index;

        /// <summary>
        /// The weapon's base damage, before its dice and its bonuses (BlzGetUnitBaseDamage, BlzSetUnitBaseDamage), as the game
        /// reads it: a hero's includes its primary attribute, and a set number takes the place of all of it. The first weapon's
        /// is the base <c>Stat.Damage</c> works on: a bonus or percent of the stat stays on the new base, and a base set with
        /// <c>SetBase(Stat.Damage, ...)</c> moves by the amount this changes.
        /// </summary>
        [LocalSafe]
        public int BaseDamage
        {
            get => unit.IsGone ? 0 : Runtime.World.BaseDamageOf(unit.Handle, index);
            set
            {
                if (unit.IsGone)
                {
                    return;
                }

                var handle = unit.Handle;
                var world = Runtime.World;
                var stats = unit.stats;
                if (stats == null || index != 0)
                {
                    world.SetBaseDamage(handle, value, index);
                    return;
                }

                var before = stats.Before(Stat.Damage);
                var was = world.AverageDamageOf(handle);
                world.SetBaseDamage(handle, value, index);
                stats.GameMoved(Stat.Damage, world.AverageDamageOf(handle) - was, before);
            }
        }

        /// <summary>How many dice the weapon rolls (BlzGetUnitDiceNumber, BlzSetUnitDiceNumber): its damage is the base plus that many dice of <c>DiceSides</c> sides. Changing them moves the middle of the damage and not the base.</summary>
        [LocalSafe]
        public int DiceCount
        {
            get => unit.IsGone ? 0 : Runtime.World.DiceNumberOf(unit.Handle, index);
            set => Dice(value, true);
        }

        /// <summary>The sides of each die the weapon rolls (BlzGetUnitDiceSides, BlzSetUnitDiceSides).</summary>
        [LocalSafe]
        public int DiceSides
        {
            get => unit.IsGone ? 0 : Runtime.World.DiceSidesOf(unit.Handle, index);
            set => Dice(value, false);
        }

        /// <summary>
        /// The seconds between the weapon's attacks, without attack speed (BlzGetUnitAttackCooldown, BlzSetUnitAttackCooldown).
        /// An attack speed bonus (<c>Stat.AttackSpeed</c>, an item, agility) divides it and is not in the number read: the
        /// time between hits is this over 1 plus the bonus. The two do not touch each other.
        /// </summary>
        [LocalSafe]
        public float Cooldown
        {
            get => unit.IsGone ? 0.0f : Runtime.World.WeaponCooldownOf(unit.Handle, index);
            set
            {
                if (!unit.IsGone)
                {
                    Runtime.World.SetWeaponCooldown(unit.Handle, value, index);
                }
            }
        }

        /// <summary>
        /// How far the weapon reaches, in game units, centre to centre (the weapon's attack range field). Only the first weapon's
        /// can be set: the game takes a set only as an add to the first weapon's range, so Moonwell adds the difference, and a set
        /// on the second weapon is refused with an error. A set is the base <c>Stat.AttackRange</c> works on: its bonus stays on
        /// top, so what is read is the number set plus the stat's part, and a base set with <c>SetBase(Stat.AttackRange, ...)</c>
        /// is replaced by it. A negative number is 0. The unit's acquisition range is not moved by a set: see <c>Unit.AcquireRange</c>.
        /// </summary>
        [LocalSafe]
        public float Range
        {
            get => unit.IsGone ? 0.0f : Runtime.World.WeaponRangeOf(unit.Handle, index);
            set
            {
                if (unit.IsGone)
                {
                    return;
                }

                if (index != 0)
                {
                    Errors.Refuse("UnitWeapon.Range", "the game sets a weapon's range only through the first weapon, so the second weapon's range is not set");
                    return;
                }

                var range = value < 0.0f ? 0.0f : value;
                if (unit.stats != null)
                {
                    unit.stats.SetRange(unit.Handle, range);
                }
                else
                {
                    Runtime.World.AddAttackRange(unit.Handle, range - Runtime.World.AttackRangeOf(unit.Handle));
                }
            }
        }

        // A dice number or a die's sides is written, and the middle of the first weapon's damage it moves is passed to the stat.
        private void Dice(int value, bool count)
        {
            if (unit.IsGone)
            {
                return;
            }

            var handle = unit.Handle;
            var world = Runtime.World;
            var stats = unit.stats;
            var before = stats != null && index == 0 ? stats.Before(Stat.Damage) : 0.0f;
            var was = world.AverageDamageOf(handle);
            if (count)
            {
                world.SetDiceNumber(handle, value, index);
            }
            else
            {
                world.SetDiceSides(handle, value, index);
            }

            if (stats != null && index == 0)
            {
                stats.GameMoved(Stat.Damage, world.AverageDamageOf(handle) - was, before);
            }
        }
    }
}
