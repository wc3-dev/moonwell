using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's per-weapon numbers: base damage, dice, cooldown and range of a unit's first and second weapon. The first weapon's damage and range are the ones the stats and the play already keep; the second weapon is held here and is not played (it never swings).</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The numbers of a unit's second weapon.</summary>
        private sealed class SecondWeapon
        {
            internal int Damage;
            internal int Dice;
            internal int Sides;
            internal float Cooldown;
            internal float Range;
        }

        private readonly Dictionary<unit, SecondWeapon> secondWeapons = new Dictionary<unit, SecondWeapon>();

        /// <summary>How many dice, and how many sides on each, the first weapon rolls.</summary>
        private readonly Dictionary<unit, int> diceNumbers = new Dictionary<unit, int>();

        private readonly Dictionary<unit, int> diceSides = new Dictionary<unit, int>();

        /// <summary>Seeds a unit's dice and second weapon from its type's numbers.</summary>
        private void SeedWeapons(unit made, UnitNumbers numbers)
        {
            diceNumbers[made] = numbers.DamageDice;
            diceSides[made] = numbers.DamageSides;
            var second = new SecondWeapon();
            second.Damage = numbers.SecondDamage;
            second.Dice = numbers.SecondDamageDice;
            second.Sides = numbers.SecondDamageSides;
            second.Cooldown = numbers.SecondAttackCooldown;
            second.Range = numbers.SecondAttackRange;
            secondWeapons[made] = second;
        }

        /// <summary>The second weapon a unit has been given; null when it has none, or the unit is gone.</summary>
        private SecondWeapon? SecondOf(unit unit)
        {
            NoteGone(unit);
            return !vanishedUnits.Contains(unit) && secondWeapons.TryGetValue(unit, out var second) ? second : null;
        }

        /// <summary>The second weapon of a unit that is about to be set, made when it has none.</summary>
        private SecondWeapon MakeSecond(unit unit)
        {
            NoteGone(unit);
            if (!secondWeapons.TryGetValue(unit, out var second))
            {
                second = new SecondWeapon();
                secondWeapons[unit] = second;
            }

            return second;
        }

        private float MiddleOf(unit unit)
        {
            return (diceNumbers.TryGetValue(unit, out var dice) ? dice : 0) * ((diceSides.TryGetValue(unit, out var sides) ? sides : 0) + 1) / 2.0f;
        }

        /// <summary>The base damage of a unit's weapon: the first weapon's is the middle of its white damage less the middle of its dice; 0 for a unit that is gone.</summary>
        public int BaseDamageOf(unit unit, int weapon)
        {
            if (weapon != 0)
            {
                return SecondOf(unit)?.Damage ?? 0;
            }

            return (int)Math.Floor(AverageDamageOf(unit) - MiddleOf(unit) + 0.5f);
        }

        /// <summary>Sets the base damage of a unit's weapon, the dice kept; a played unit's swings follow.</summary>
        public void SetBaseDamage(unit unit, int damage, int weapon)
        {
            if (weapon != 0)
            {
                MakeSecond(unit).Damage = damage;
                return;
            }

            NoteGone(unit);
            averageDamages[unit] = damage + MiddleOf(unit);
            if (played.TryGetValue(unit, out var unitPlay))
            {
                unitPlay.Damage = damage;
            }
        }

        /// <summary>How many dice a unit's weapon rolls; 0 until set.</summary>
        public int DiceNumberOf(unit unit, int weapon)
        {
            if (weapon != 0)
            {
                return SecondOf(unit)?.Dice ?? 0;
            }

            NoteGone(unit);
            return !vanishedUnits.Contains(unit) && diceNumbers.TryGetValue(unit, out var dice) ? dice : 0;
        }

        /// <summary>Sets how many dice a unit's weapon rolls; the middle of the first weapon's white damage moves with the dice, its base damage stays.</summary>
        public void SetDiceNumber(unit unit, int dice, int weapon)
        {
            if (weapon != 0)
            {
                MakeSecond(unit).Dice = dice;
                return;
            }

            NoteGone(unit);
            var before = MiddleOf(unit);
            diceNumbers[unit] = dice;
            DiceMoved(unit, before);
        }

        /// <summary>The sides of each die a unit's weapon rolls; 0 until set.</summary>
        public int DiceSidesOf(unit unit, int weapon)
        {
            if (weapon != 0)
            {
                return SecondOf(unit)?.Sides ?? 0;
            }

            NoteGone(unit);
            return !vanishedUnits.Contains(unit) && diceSides.TryGetValue(unit, out var sides) ? sides : 0;
        }

        /// <summary>Sets the sides of each die a unit's weapon rolls; the middle of the first weapon's white damage moves with them, its base damage stays.</summary>
        public void SetDiceSides(unit unit, int sides, int weapon)
        {
            if (weapon != 0)
            {
                MakeSecond(unit).Sides = sides;
                return;
            }

            NoteGone(unit);
            var before = MiddleOf(unit);
            diceSides[unit] = sides;
            DiceMoved(unit, before);
        }

        private void DiceMoved(unit unit, float middleBefore)
        {
            averageDamages[unit] = (averageDamages.TryGetValue(unit, out var average) ? average : 0.0f) - middleBefore + MiddleOf(unit);
            if (played.TryGetValue(unit, out var unitPlay))
            {
                unitPlay.DamageDice = diceNumbers.TryGetValue(unit, out var dice) ? dice : 0;
                unitPlay.DamageSides = diceSides.TryGetValue(unit, out var sides) ? sides : 0;
            }
        }

        /// <summary>The seconds between a unit's attacks with one of its weapons; 0 until set.</summary>
        public float WeaponCooldownOf(unit unit, int weapon)
        {
            return weapon != 0 ? SecondOf(unit)?.Cooldown ?? 0.0f : AttackCooldownOf(unit);
        }

        /// <summary>Sets the seconds between a unit's attacks with one of its weapons; a played unit's swings follow.</summary>
        public void SetWeaponCooldown(unit unit, float seconds, int weapon)
        {
            if (weapon != 0)
            {
                MakeSecond(unit).Cooldown = seconds;
                return;
            }

            SetAttackCooldown(unit, seconds);
        }

        /// <summary>The attack range of one of a unit's weapons; 0 until set. As in the game, only the first weapon's can be added to.</summary>
        public float WeaponRangeOf(unit unit, int weapon)
        {
            return weapon != 0 ? SecondOf(unit)?.Range ?? 0.0f : AttackRangeOf(unit);
        }

        /// <summary>The missile speed a case set for the spell; 0 until set.</summary>
        public int ProjectileSpeedOf(unit unit, int abilityId)
        {
            return Dummies.SpeedOf(abilityId);
        }
    }
}
