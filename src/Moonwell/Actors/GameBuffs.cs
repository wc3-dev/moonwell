using System;

namespace Moonwell
{
    /// <summary>
    /// Which of the game's own buffs <c>Unit.RemoveGameBuffs</c>, <c>CountGameBuffs</c> and <c>HasGameBuffs</c> take, as the filters of
    /// the game's <c>UnitRemoveBuffsEx</c> and <c>UnitCountBuffsEx</c> (since 0.67.0; seven bools before). A buff is taken when it
    /// fits every group that has a member named: naming neither <see cref="Positive"/> nor <see cref="Negative"/> takes both
    /// polarities, naming neither <see cref="Magic"/> nor <see cref="Physical"/> takes buffs of any kind (a stun and Frost Armor's
    /// slow are neither), and naming both of a pair takes either. <see cref="TimedLife"/>, <see cref="Aura"/> and
    /// <see cref="AutoDispel"/> are the other way round: <c>TimedLife</c> and <c>Aura</c> add the buffs of a summon's timed life and
    /// of auras, which are left alone otherwise, and <c>AutoDispel</c> narrows to the buffs the game can dispel by itself.
    /// </summary>
    [Flags]
    public enum GameBuffs
    {
        /// <summary>Buffs that help the unit.</summary>
        Positive = 1 << 0,

        /// <summary>Buffs that harm the unit.</summary>
        Negative = 1 << 1,

        /// <summary>Magic buffs (Slow, Inner Fire, Entangling Roots are; a stun and Frost Armor's slow are not).</summary>
        Magic = 1 << 2,

        /// <summary>Physical buffs. No buff the game has been seen to give is both magic and physical.</summary>
        Physical = 1 << 3,

        /// <summary>Adds the buff of a summon's timed life, which is left alone otherwise; taking a Water Elemental's kills it.</summary>
        TimedLife = 1 << 4,

        /// <summary>Adds the buffs of auras, which are left alone otherwise.</summary>
        Aura = 1 << 5,

        /// <summary>Narrows to the buffs the game can dispel by itself.</summary>
        AutoDispel = 1 << 6,
    }
}
