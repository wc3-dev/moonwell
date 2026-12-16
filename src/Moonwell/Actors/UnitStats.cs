using System.Collections.Generic;

namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The unit's defense (armor) type, read from the game now (UNIT_IF_DEFENSE_TYPE); Normal once the unit is gone. Setting it changes this unit's own type for good (BlzSetUnitIntegerField), not for one hit, and does nothing once the unit is gone. The damage package's Hit.DefenseType reads the same field while a hit is dealt, and a change to it there lasts that hit only; a standard class's DefenseType is its type's, as its AttackCooldown stands beside LiveAttackCooldown.</summary>
        [LocalSafe]
        public DefenseType LiveDefenseType
        {
            get => IsGone ? DefenseType.Normal : TypeCodes.DefenseOf(Runtime.World.DefenseTypeOf(Handle));
            set
            {
                if (InGame())
                {
                    UnitPool.Refuse(this, "LiveDefenseType");
                    Runtime.World.SetDefenseTypeOf(Handle, TypeCodes.DefenseCode(value));
                }
            }
        }

        /// <summary>The unit's armor as the game reads it now (BlzGetUnitArmor), with what items, auras and Moonwell's Stats put on it; 0 once the unit is gone. Setting it (BlzSetUnitArmor) sets the unit's own base armor. With no stat of Moonwell's on it that is the number read back; with a modifier on Stat.Armor, the value is the new base and the modifiers stay on top, as MoveSpeed works. When Moonwell owns the stat (SetBase was called for it, or the unit's class or type gives a base), setting this sets that base, as SetBase would, and Stats stays in charge. Does nothing once the unit is gone. A standard class's declared Armor is its type's, as its AttackCooldown stands beside LiveAttackCooldown.</summary>
        [LocalSafe]
        public float LiveArmor
        {
            get => IsGone ? 0.0f : Runtime.World.ArmorOf(Handle);
            set
            {
                if (!InGame())
                {
                    return;
                }

                if (stats != null)
                {
                    stats.GameBaseSet(Stat.Armor, value);
                }
                else
                {
                    UnitPool.Refuse(this, "LiveArmor");
                    Runtime.World.SetBaseArmor(Handle, value);
                }
            }
        }

        /// <summary>Adds a flat amount to a stat while a scope holds it (decision 221), and returns the modifier, whose End takes it off sooner: Modify(Stat.Armor, 5, heldBy: Item.Carry). A holder that has ended adds nothing, reported in development builds. A group names what it stacks with: modifiers of one group on one stat of this unit stack by the stacking rule (with a group and no rule, Strongest: only the one farthest from no change counts, and when it ends the next does; Refresh: a new one ends the older ones; PerSource: as Refresh among those with the same source; Separate: all add up), and with no group all add up. A rule with no group is reported in development builds and ignored.</summary>
        public Modifier Modify(Stat stat, float amount, Scope heldBy, object? group = null, Stacking? stacking = null, Unit? source = null) => Stats.Add(stat, amount, 0.0f, 1.0f, 0.0f, heldBy, group, stacking, source, "Unit.Modify");

        /// <summary>Adds percents, multipliers and a late flat amount to a stat while a scope holds it (decision 385), and returns the modifier: Modify(Stat.Damage, percent: 20, heldBy: this). The stages are (base + flat) * (1 + the percents added up / 100) * each multiplier + the late flats added up, held to the stat's least and most. Group, stacking and source are as for the flat Modify.</summary>
        public Modifier Modify(Stat stat, Scope heldBy, float percent = 0.0f, float times = 1.0f, float late = 0.0f, object? group = null, Stacking? stacking = null, Unit? source = null) => Stats.Add(stat, 0.0f, percent, times, late, heldBy, group, stacking, source, "Unit.Modify");

        /// <summary>A stat's value now, by the four stages and held to the stat's limits. A game stat Moonwell owns (a base was set for the unit or its type) is Moonwell's total. Another game stat reads what the game shows, less what its items and the game's own bonuses add to damage and attack speed: its percents cover the base as it was at the stat's last change, so what the game added since (strength's life) adds unscaled until the stat next changes; a hero's level-up works it out again; 0 once the unit is gone. Reading makes nothing: a unit that never had a stat set keeps no sheet of them and nothing is made for the read, so it may be done inside Local.For.</summary>
        [LocalSafe]
        public float Get(Stat stat) => stats != null ? stats.Get(stat) : StatSheet.BareGet(this, stat);

        /// <summary>A stat's base, with what its From and Formula give: the unit's own (SetBase), else its type's (Stat.SetBase) by the class it came in as, else the stat's own base. For a game stat nobody set a base for, the game's number less Moonwell's part, read live; once a base is set, Moonwell owns the stat and the base is that number.</summary>
        [LocalSafe]
        public float GetBase(Stat stat) => stats != null ? stats.GetBase(stat) : StatSheet.BareGetBase(this, stat);

        /// <summary>The total less the base: what the modifiers add, as a card's "bonus armor". A game stat's is Moonwell's part.</summary>
        [LocalSafe]
        public float GetBonus(Stat stat) => stats != null ? stats.Get(stat) - stats.GetBase(stat) : StatSheet.BareGet(this, stat) - StatSheet.BareGetBase(this, stat);

        /// <summary>Sets the base of a stat on this unit, which the modifiers then work on. For a game stat, Moonwell owns that stat on this unit from then on: the base is Moonwell's number, the total by the four stages goes to the game (most life and mana, move speed, regeneration and attributes as the unit's own number; armor as its own base armor and damage as its own base damage, the dice kept, with the green bonus for the rest; attack speed as the green bonus), and Get is Moonwell's total. What a game item's own ability adds still shows in the game on top and is not in Get. A hero's level-up puts it again, so what the level added is overwritten.</summary>
        public void SetBase(Stat stat, float value) => Stats.SetBase(stat, value, "Unit.SetBase");

        /// <summary>Adds an amount to the base: a set of the base plus the amount, for a tome or a level. For a game stat nobody set a base for, it starts from the game's present base (less Moonwell's part), and Moonwell owns the stat from then on (see SetBase).</summary>
        public void AddBase(Stat stat, float amount) => Stats.AddBase(stat, amount, "Unit.AddBase");

        /// <summary>
        /// One step on the stat's base, rounded at once: (base + amount) x (1 + percent / 100) x times, a whole number for the most life and mana, the attributes and the damage (the game keeps them whole), and never below 1 for the most life. Two steps of times 0.8 and then 1.12 on 101 give 81 and then 91, where two modifiers
        /// round once at the end and give 90. The step is made once, on the number the unit has now: it is not held and has no scope, and the stat's modifiers stay and work on the new base, so a later upgrade sits on it. What From and Formula add is not stepped.
        /// For a game stat Moonwell owns, the step is its new base; for another, the game's own number moves by the step, and what a level or an item added stays. A game stat that is not a whole number in the game (armor, speeds, regeneration, range) is refused: use SetBase or AddBase.
        /// Keeping says what the unit's life (for the most life) or mana (for the most mana) does, by default staying at the same percent; it does nothing for another stat. A map's own stat is stepped on its base and rounded when it is whole.
        /// </summary>
        public void Step(Stat stat, float amount = 0.0f, float percent = 0.0f, float times = 1.0f, Keeping keeping = Keeping.Percent) => Stats.Step(stat, amount, percent, times, keeping, "Unit.Step");

        /// <summary>Sets the least a stat's total can be on this unit, in place of the stat's own (0 for the game's stats): null for no least, so the total may go below 0, as a building's mana regeneration or an armor. Other stats and other units keep the stat's own. It is not saved (a StatSet keeps bases). ResetLeast takes it off.</summary>
        public void SetLeast(Stat stat, float? least) => Stats.SetLeast(stat, least);

        /// <summary>Takes off the least set for this unit with SetLeast, so the stat's own holds again.</summary>
        public void ResetLeast(Stat stat) => Stats.ResetLeast(stat);

        /// <summary>The modifiers on a stat, a copy in the order they were made, so a loop may end them. Those a stacking rule leaves out are in it; Counts says which.</summary>
        [LocalSafe]
        public IReadOnlyList<Modifier> Modifiers(Stat stat) => stats != null ? stats.Modifiers(stat) : StatSheet.NoModifiers;

        internal StatSheet? stats;

        internal StatSheet Stats => stats ??= new StatSheet(this);
    }
}
