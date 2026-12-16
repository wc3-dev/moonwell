using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A number a unit or a player has, made of a base and the modifiers on it (decisions 221 and 385): (base + flat) × (1 + the
    /// percents added up / 100) × each multiplier + late flat, then held to the stat's least and most, and rounded when whole.
    /// The game's stats are built in, units' only, and change the unit in the game: damage, armor and attack speed show as the
    /// card's green bonus; the others change the unit's own number, which shows white. A map's own stat is made once, as a static
    /// readonly field, and is a number only the map reads, on units and players. The ready-made stats (Stat.CritChance and the
    /// others) are bare numbers of the same kind, with names, bases and limits, that the map's code and Moonwell's packages read.
    /// </summary>
    public sealed class Stat
    {
        // Made at their first use: a public type has no static initializer (StaticSetupTests).
        private static Stat? damage, armor, attackSpeed, moveSpeed, maxLife, maxMana, lifeRegen, manaRegen, strength, agility, intelligence, attackRange;

        private static Stat? critChance, critDamage, hitChance, evasion, parry, blockChance, blockAmount, attackPower, spellPower, armorPenetration, spellPenetration;

        private static Stat? areaDamageReduction, barrier, stagger, staggerTime, lifeSteal, manaLeech, healingBonus, cooldownReduction, manaCostReduction, castRange;

        private static Stat? castSpeed, crowdControlReduction, experienceGain, goldBonus, lootBonus, dropRate, itemLevel;

        private static Dictionary<int, Stat>? resistances;

        /// <summary>Every stat made, by name; the first made with a name is the one kept.</summary>
        [InStep("Named finds a ready-made or game stat by its name before it looks here, made or not, and a map's own stat cannot be made inside Local.For, so a ready-made stat kept here first on one machine changes nothing Named gives")]
        private static Dictionary<string, Stat>? made;

        /// <summary>The stat whose total on the same holder is this one's most.</summary>
        private Stat? cappedBy;

        /// <summary>The hold of the cap, when it was made with a scope; null when it was made with none.</summary>
        private StatLink? cappedHold;

        /// <summary>The base for the units of a class, by class.</summary>
        private Dictionary<Type, float>? classBases;

        /// <summary>The base for the units of a type id, by id.</summary>
        private Dictionary<int, float>? typeBases;

        /// <summary>The formulas (From and Formula) whose results join this stat's base.</summary>
        private List<StatFormula>? formulas;

        /// <summary>The stats that read this one, through From, Formula or CappedBy: each is worked out again when this one changes.</summary>
        private List<Stat>? readers;

        /// <summary>The game stats a base was set for, for a type or a class, which the units taken in after it must be given in the game; null until one is.</summary>
        private static List<Stat>? gameWithBases;

        /// <summary>The stats, of any kind, a base was set for a type id, which a unit's morph may change; null until one is.</summary>
        private static List<Stat>? withTypeIdBases;

        /// <summary>Makes a stat of the map's own, best kept in a static readonly field: public static readonly Stat Rage = new Stat("Rage", 0, least: 0, most: 100, whole: true). Every unit and player starts at the base; the total is held to the least and the most when given, and rounded half up when whole. A second stat with a name in use is reported in a development build, and Stat.Named finds the first.</summary>
        // [ChangesState]: a stat is kept by name (Stat.Named) and read on every unit and player, so one made inside Local.For
        // would be one machine's only. The ready-made stats made with it at their first use are found by name either way.
        [ChangesState]
        [BuildSafe]
        public Stat(string name, float baseValue = 0.0f, float? least = null, float? most = null, bool whole = false)
        {
            Name = name;
            Base = baseValue;
            Least = least;
            Most = most;
            Whole = whole;
            Register(this);
        }

        private Stat(string name, StatKind kind)
        {
            Name = name;
            Kind = kind;
            // Never below 0, and a unit's most life never below 1.
            Least = kind == StatKind.MaxLife ? 1.0f : 0.0f;

            // The game keeps these whole: a hero's attributes, the most life and the most mana, so Get gives what the game has.
            Whole = kind == StatKind.MaxLife || kind == StatKind.MaxMana || kind == StatKind.Strength || kind == StatKind.Agility || kind == StatKind.Intelligence;
            Register(this);
        }

        /// <summary>The name, for a tooltip or a board.</summary>
        [LocalSafe]
        public string Name { get; }

        /// <summary>A map's own stat's base, which every unit and player starts from unless it has a base of its own or its type has one (SetBase); 0 for the game's stats, whose base is the unit's.</summary>
        [LocalSafe]
        public float Base { get; }

        /// <summary>The least the total can be; null for no least. A game stat's is 0, and 1 for the most life. Setting it after units have the stat announces nothing and works nobody out again: a unit takes it at the stat's next change on it.</summary>
        [LocalSafe]
        public float? Least { get; set; }

        /// <summary>The most the total can be; null for no most. Held after the least, and together with a CappedBy stat's total, the smaller. Setting it after units have the stat announces nothing and works nobody out again: a unit takes it at the stat's next change on it.</summary>
        [LocalSafe]
        public float? Most { get; set; }

        /// <summary>Whether the total is rounded half up to a whole number.</summary>
        [LocalSafe]
        public bool Whole { get; set; }

        internal StatKind Kind { get; }

        /// <summary>The stat whose total on the same holder is this one's most; null when none.</summary>
        internal Stat? Cap => cappedBy;

        /// <summary>Makes another stat's total on the same holder this stat's most, as energy out of most energy, and gives this stat back. This stat is worked out again when the other changes. A second call replaces the cap: the stat is no longer worked out again when the old cap changes, unless a From or Formula of it still reads that one. A cap that would loop back to this stat, through any mix of CappedBy, From and Formula, is refused and reported. With a scope (since 0.60.0) the cap lasts until the scope ends, and the stat has none then, unless a second call replaced it; a holder's total is worked out again at its next change, as for Least and Most. Without one it lasts all game.</summary>
        public Stat CappedBy(Stat other, Scope? scope = null)
        {
            if (other == this || other.ReadsFrom(this))
            {
                Errors.Refuse("Stat.CappedBy", Name + " cannot be capped by " + other.Name + ": that stat reads " + Name + " in the end");
                return this;
            }

            if (cappedBy != null && cappedBy != other)
            {
                cappedBy.DropReader(this);
            }

            cappedBy = other;
            cappedHold = null;
            other.AddReader(this);
            if (scope != null)
            {
                cappedHold = new StatLink(this, null);
                scope.Adopt(cappedHold);
            }

            return this;
        }

        /// <summary>Makes this stat's base also hold another stat's total times a number, on every unit and player: Stat.MaxLife.From(Stamina, 10) gives 10 most life for each point of stamina. Percents work on it as on the rest of the base. Several From and Formula add up. It is kept current: when the other stat changes on a holder, this one is worked out again there, put in the game if it is one, and its change reaction runs. A game stat may read a map's stat and a map's stat a game stat. A loop (A from B from A, through any mix of From, Formula and CappedBy) is refused and reported, and that call ignored. Gives this stat back. With a scope (since 0.60.0) the link lasts until the scope ends, and a holder's total is worked out again at its next change, as for Least and Most; without one it lasts all game.</summary>
        public Stat From(Stat other, float perPoint, Scope? scope = null)
        {
            return Link("Stat.From", new Stat[] { other }, read => read(other) * perPoint, scope);
        }

        /// <summary>The general form of From: what read gives joins this stat's base, on every unit and player. Read is given a function that reads a stat's total on the same holder, and from lists every stat read, so that this stat is worked out again when one changes: Stat.AttackPower.Formula(read => read(Stat.Strength) * 2 + read(Level), Stat.Strength, Level). Several From and Formula add up. A loop is refused and reported, as for From, and that call ignored. Gives this stat back.</summary>
        public Stat Formula(Func<Func<Stat, float>, float> read, params Stat[] from)
        {
            return Link("Stat.Formula", from, read, null);
        }

        /// <summary>Formula that lasts until a scope ends (since 0.60.0), as From with a scope does: <c>Stat.AttackPower.Formula(this, read => read(Stat.Strength) * 2, Stat.Strength)</c>.</summary>
        public Stat Formula(Scope scope, Func<Func<Stat, float>, float> read, params Stat[] from)
        {
            return Link("Stat.Formula", from, read, scope);
        }

        private Stat Link(string label, Stat[] from, Func<Func<Stat, float>, float> read, Scope? scope)
        {
            for (var i = 0; i < from.Length; i++)
            {
                if (from[i] == this || from[i].ReadsFrom(this))
                {
                    Errors.Refuse(label, Name + " cannot read " + from[i].Name + ": that stat reads " + Name + " in the end, so the two would never settle; the call was ignored");
                    return this;
                }
            }

            formulas ??= new List<StatFormula>();
            var formula = new StatFormula(read, from);
            formulas.Add(formula);
            for (var i = 0; i < from.Length; i++)
            {
                from[i].AddReader(this);
            }

            if (scope != null)
            {
                scope.Adopt(new StatLink(this, formula));
            }

            return this;
        }

        /// <summary>A link made with a scope ended with it: a formula goes out of the list, a cap goes unless another call replaced it, and what the stat no longer reads stops working it out again.</summary>
        internal void Unlink(StatLink link)
        {
            if (link.Formula == null)
            {
                if (cappedHold == link && cappedBy != null)
                {
                    var old = cappedBy;
                    cappedBy = null;
                    cappedHold = null;
                    old.DropReader(this);
                }

                return;
            }

            if (formulas == null || !formulas.Remove(link.Formula))
            {
                return;
            }

            if (formulas.Count == 0)
            {
                formulas = null;
            }

            var from = link.Formula.From;
            for (var i = 0; i < from.Length; i++)
            {
                if (cappedBy != from[i])
                {
                    from[i].DropReader(this);
                }
            }
        }

        /// <summary>Whether this stat reads the other, directly or through the stats it reads.</summary>
        private bool ReadsFrom(Stat other)
        {
            if (cappedBy != null && (cappedBy == other || cappedBy.ReadsFrom(other)))
            {
                return true;
            }

            if (formulas != null)
            {
                for (var i = 0; i < formulas.Count; i++)
                {
                    var from = formulas[i].From;
                    for (var j = 0; j < from.Length; j++)
                    {
                        if (from[j] == other || from[j].ReadsFrom(other))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private void AddReader(Stat reader)
        {
            readers ??= new List<Stat>();
            if (!readers.Contains(reader))
            {
                readers.Add(reader);
            }
        }

        /// <summary>Takes a stat off this one's readers once nothing links it any more: its cap is another stat now, and none of its formulas reads this one.</summary>
        private void DropReader(Stat reader)
        {
            if (readers == null)
            {
                return;
            }

            if (reader.formulas != null)
            {
                for (var i = 0; i < reader.formulas.Count; i++)
                {
                    var from = reader.formulas[i].From;
                    for (var j = 0; j < from.Length; j++)
                    {
                        if (from[j] == this)
                        {
                            return;
                        }
                    }
                }
            }

            readers.Remove(reader);
        }

        /// <summary>The stats that read this one; null when none.</summary>
        internal List<Stat>? Readers => readers;

        /// <summary>Whether it has formulas: something of another stat joins its base.</summary>
        internal bool HasFormulas => formulas != null;

        /// <summary>What its formulas give on a holder, added up; read reads a stat's total on that holder.</summary>
        internal float Given(Func<Stat, float> read)
        {
            var sum = 0.0f;
            if (formulas != null)
            {
                for (var i = 0; i < formulas.Count; i++)
                {
                    sum += formulas[i].Read(read);
                }
            }

            return sum;
        }

        /// <summary>The stat made with the name, or null when none was. A ready-made or game stat is found by its display name ("Life", "Crit chance", "Fire resistance") first, even when nothing has used it yet: it is made then, so a map's own stat of such a name is not found. Of a map's own stats, the first made with a name is the one found.</summary>
        [LocalSafe]
        public static Stat? Named(string name)
        {
            // The ready-made stats first, whether made yet or not: one may be made first inside Local.For on one machine, and
            // what Named gives must not depend on which machine made it first.
            var ready = ReadyMade(name);
            if (ready != null)
            {
                return ready;
            }

            return made != null && made.TryGetValue(name, out var found) ? found : null;
        }

        private static Stat? ReadyMade(string name)
        {
            switch (name)
            {
                case "Damage": return Damage;
                case "Armor": return Armor;
                case "Attack speed": return AttackSpeed;
                case "Move speed": return MoveSpeed;
                case "Life": return MaxLife;
                case "Mana": return MaxMana;
                case "Life regeneration": return LifeRegen;
                case "Mana regeneration": return ManaRegen;
                case "Strength": return Strength;
                case "Agility": return Agility;
                case "Intelligence": return Intelligence;
                case "Attack range": return AttackRange;
                case "Crit chance": return CritChance;
                case "Crit damage": return CritDamage;
                case "Hit chance": return HitChance;
                case "Evasion": return Evasion;
                case "Parry": return Parry;
                case "Block chance": return BlockChance;
                case "Block amount": return BlockAmount;
                case "Attack power": return AttackPower;
                case "Spell power": return SpellPower;
                case "Armor penetration": return ArmorPenetration;
                case "Spell penetration": return SpellPenetration;
                case "Area damage reduction": return AreaDamageReduction;
                case "Barrier": return Barrier;
                case "Stagger": return Stagger;
                case "Stagger time": return StaggerTime;
                case "Life steal": return LifeSteal;
                case "Mana leech": return ManaLeech;
                case "Healing bonus": return HealingBonus;
                case "Cooldown reduction": return CooldownReduction;
                case "Mana cost reduction": return ManaCostReduction;
                case "Cast range": return CastRange;
                case "Cast speed": return CastSpeed;
                case "Crowd control reduction": return CrowdControlReduction;
                case "Experience gain": return ExperienceGain;
                case "Gold bonus": return GoldBonus;
                case "Loot bonus": return LootBonus;
                case "Drop rate": return DropRate;
                case "Item level": return ItemLevel;
            }

            // A damage kind's resistance: the kinds are the game's numbers, so each is tried by name.
            for (var i = 0; i < 32; i++)
            {
                if (((DamageKind)i).ToString() + " resistance" == name)
                {
                    return Resistance((DamageKind)i);
                }
            }

            return null;
        }

        /// <summary>Sets the base of a stat for the units of a class, and of the classes that inherit it unless they have one of their own; a unit's own base (SetBase on the unit) comes first. The class is the one the unit came in as. For a game stat, Moonwell owns that stat on those units from then on: this is the number it works from, and the game gets the total (a unit takes it in the game when it comes in, or at its next change of the stat). Set it before the units exist: units already there announce nothing and are not worked out again until the stat next changes on them.</summary>
        public void SetBase<T>(float value)
            where T : Unit
        {
            SetBaseOfClass(typeof(T), value);
        }

        private void SetBaseOfClass(Type kind, float value)
        {
            NoteGameBase();
            classBases ??= new Dictionary<Type, float>();
            classBases[kind] = value;
        }

        /// <summary>Sets a base by text, for rows read from the data folder: a unit type's four-letter id ("hfoo"), or the name of a declared unit class in any case ("Paladin"), which is SetBase&lt;Paladin&gt; and so reaches the classes that inherit it. A class's name is tried first. Text that is neither is reported in a development build and sets nothing; a four-letter id nothing has is not told from a typo.</summary>
        public void SetBase(string unitType, float value)
        {
            var kind = ObjectTypes.UnitClassOfName(unitType);
            if (kind != null)
            {
                SetBaseOfClass(kind, value);
            }
            else if (unitType.Length == 4)
            {
                SetBase(ObjectTypes.FourCC(unitType), value);
            }
            else
            {
                Dev.Report("Stat.SetBase", "'" + unitType + "' is neither a unit type's four-letter id nor the name of a unit class the map declares, so the base of " + Name + " was not set");
            }
        }

        /// <summary>Sets the base of a stat for the units of a type id (hfoo, or a declared class's id), after a unit's own base and a class's. For a game stat, Moonwell owns that stat on those units from then on, as for the class form; units already there announce nothing and are not worked out again until the stat next changes on them.</summary>
        public void SetBase(int typeId, float value)
        {
            NoteGameBase();
            NoteTypeIdBase();
            typeBases ??= new Dictionary<int, float>();
            typeBases[typeId] = value;
        }

        /// <summary>Sets the base of a stat for many unit types at once, from a table built at run time (a generated or loaded table of type ids and numbers, with no class declared for any of them): each row is <c>SetBase(typeId, value)</c>, so each unit of a type in it comes in with Moonwell owning the stat at that base, and a type given twice takes its last. Set it before the units exist, as <c>SetBase</c>.</summary>
        public void SetBases(IEnumerable<KeyValuePair<int, float>> table)
        {
            NoteGameBase();
            NoteTypeIdBase();
            typeBases ??= new Dictionary<int, float>();
            foreach (var row in table)
            {
                typeBases[row.Key] = row.Value;
            }
        }

        /// <summary>Sets the base of a stat for many unit types at once from two lists of the same length, as <c>SetBases</c> of a table: <c>typeIds[i]</c> gets <c>values[i]</c>.</summary>
        /// <exception cref="ArgumentException">The lists are not the same length.</exception>
        public void SetBases(int[] typeIds, float[] values)
        {
            if (typeIds.Length != values.Length)
            {
                throw new ArgumentException("SetBases takes as many values as type ids: " + typeIds.Length + " type ids and " + values.Length + " values");
            }

            NoteGameBase();
            NoteTypeIdBase();
            typeBases ??= new Dictionary<int, float>();
            for (var i = 0; i < typeIds.Length; i++)
            {
                typeBases[typeIds[i]] = values[i];
            }
        }

        /// <summary>Whether a base was set for any class or type id: a stat with none is not looked up for a unit coming in.</summary>
        internal bool HasTypeBase => classBases != null || typeBases != null;

        /// <summary>The base a unit's class or type gives this stat: the most derived class set that the unit's class is, then the type id the unit came in as.</summary>
        internal bool TypeBaseOf(Unit unit, out float value)
        {
            if (classBases != null)
            {
                var kind = Names.TypeOf(unit);
                Type? best = null;
                foreach (var entry in classBases)
                {
                    if (entry.Key.IsAssignableFrom(kind) && (best == null || best.IsAssignableFrom(entry.Key)))
                    {
                        best = entry.Key;
                    }
                }

                if (best != null)
                {
                    value = classBases[best];
                    return true;
                }
            }

            if (typeBases != null && typeBases.TryGetValue(unit.typedFor != 0 ? unit.typedFor : unit.DeclaredTypeId, out value))
            {
                return true;
            }

            value = 0.0f;
            return false;
        }

        private void NoteTypeIdBase()
        {
            withTypeIdBases ??= new List<Stat>();
            if (!withTypeIdBases.Contains(this))
            {
                withTypeIdBases.Add(this);
            }
        }

        /// <summary>The stats whose base differs between the type a unit's bases were last worked out for and its type now, found as a morph is noticed.</summary>
        internal static List<Stat> TypeBaseChanges(Unit unit, int newTypeId)
        {
            var found = new List<Stat>();
            if (withTypeIdBases != null)
            {
                for (var i = 0; i < withTypeIdBases.Count; i++)
                {
                    var stat = withTypeIdBases[i];
                    if (stat.typeBases == null)
                    {
                        continue;
                    }

                    var had = stat.typeBases.TryGetValue(unit.typedFor, out var before);
                    var has = stat.typeBases.TryGetValue(newTypeId, out var after);
                    if (had != has || (had && before != after))
                    {
                        found.Add(stat);
                    }
                }
            }

            return found;
        }

        private void NoteGameBase()
        {
            if (Kind != StatKind.Own)
            {
                gameWithBases ??= new List<Stat>();
                if (!gameWithBases.Contains(this))
                {
                    gameWithBases.Add(this);
                }
            }
        }

        /// <summary>The game stats that have a base for a unit's class or type, which the unit must be given in the game as it comes in; empty when none does.</summary>
        internal static List<Stat> WithTypeBase(Unit unit)
        {
            var found = new List<Stat>();
            if (gameWithBases != null)
            {
                for (var i = 0; i < gameWithBases.Count; i++)
                {
                    if (gameWithBases[i].TypeBaseOf(unit, out var ignored))
                    {
                        found.Add(gameWithBases[i]);
                    }
                }
            }

            return found;
        }

        private static void Register(Stat stat)
        {
            made ??= new Dictionary<string, Stat>();
#if !MOONWELL_LUA
            // A stat made before the last reset gives its name up to one made since, as a start made it anew.
            if (made.TryGetValue(stat.Name, out var kept) && kept.madeBefore)
            {
                made.Remove(stat.Name);
            }
#endif
            if (made.ContainsKey(stat.Name))
            {
                Dev.Report("Stat", "a stat named " + stat.Name + " was made already: Stat.Named finds the first, so give the stats different names");
                return;
            }

            made[stat.Name] = stat;
        }

        /// <summary>Attack damage: the middle of the white damage, with modifiers shown as the green bonus. Whole numbers.</summary>
        [LocalSafe]
        public static Stat Damage => damage ??= new Stat("Damage", StatKind.Damage);

        /// <summary>Armor, with modifiers shown as the green bonus. Whole numbers.</summary>
        [LocalSafe]
        public static Stat Armor => armor ??= new Stat("Armor", StatKind.Armor);

        /// <summary>Attack speed in percent points, as the game's "+15% attack speed": no base, so Modify(Stat.AttackSpeed, 15, ...) attacks 15% faster.</summary>
        [LocalSafe]
        public static Stat AttackSpeed => attackSpeed ??= new Stat("Attack speed", StatKind.AttackSpeed);

        /// <summary>Move speed, which the game holds to the map's least and most speed (150 to 400 unless the map's gameplay constants say otherwise; configurable in tests via <c>FakeWorld.MinMoveSpeed</c> and <c>FakeWorld.MaxMoveSpeed</c>).</summary>
        [LocalSafe]
        public static Stat MoveSpeed => moveSpeed ??= new Stat("Move speed", StatKind.MoveSpeed);

        /// <summary>The most life; a modifier never takes it below 1. Whole numbers.</summary>
        [LocalSafe]
        public static Stat MaxLife => maxLife ??= new Stat("Life", StatKind.MaxLife);

        /// <summary>The most mana. Whole numbers.</summary>
        [LocalSafe]
        public static Stat MaxMana => maxMana ??= new Stat("Mana", StatKind.MaxMana);

        /// <summary>Life regeneration a second, the unit's own, to which a hero's strength adds.</summary>
        [LocalSafe]
        public static Stat LifeRegen => lifeRegen ??= new Stat("Life regeneration", StatKind.LifeRegen);

        /// <summary>Mana regeneration a second, the unit's own, to which a hero's intelligence adds.</summary>
        [LocalSafe]
        public static Stat ManaRegen => manaRegen ??= new Stat("Mana regeneration", StatKind.ManaRegen);

        /// <summary>A hero's strength. Whole numbers.</summary>
        [LocalSafe]
        public static Stat Strength => strength ??= new Stat("Strength", StatKind.Strength);

        /// <summary>A hero's agility. Whole numbers.</summary>
        [LocalSafe]
        public static Stat Agility => agility ??= new Stat("Agility", StatKind.Agility);

        /// <summary>A hero's intelligence. Whole numbers.</summary>
        [LocalSafe]
        public static Stat Intelligence => intelligence ??= new Stat("Intelligence", StatKind.Intelligence);

        /// <summary>How far the unit's first weapon reaches, in game units, centre to centre. The game takes a change only as an add, so Moonwell puts the difference between the range wanted and the range read; when the range goes above the unit's acquisition range, the acquisition range is raised to it, and put back when the range falls under it again. Never below 0.</summary>
        [LocalSafe]
        public static Stat AttackRange => attackRange ??= new Stat("Attack range", StatKind.AttackRange);

        /// <summary>The chance, in percent points, that a hit the unit gives is a crit: 0 to 100. A bare number for now: the stats package gives it its effect.</summary>
        [LocalSafe]
        public static Stat CritChance => critChance ??= new Stat("Crit chance", 0.0f, 0.0f, 100.0f);

        /// <summary>What a crit does, in percent of the hit: base 200, which doubles it; never below 0. A bare number for now.</summary>
        [LocalSafe]
        public static Stat CritDamage => critDamage ??= new Stat("Crit damage", 200.0f, 0.0f);

        /// <summary>The chance, in percent points, that an attack the unit makes hits: base 100; never below 0. A bare number for now.</summary>
        [LocalSafe]
        public static Stat HitChance => hitChance ??= new Stat("Hit chance", 100.0f, 0.0f);

        /// <summary>The chance, in percent points, that an attack on the unit misses: 0 to 100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat Evasion => evasion ??= new Stat("Evasion", 0.0f, 0.0f, 100.0f);

        /// <summary>The chance, in percent points, that a melee attack on the unit is parried: 0 to 100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat Parry => parry ??= new Stat("Parry", 0.0f, 0.0f, 100.0f);

        /// <summary>The chance, in percent points, that an attack on the unit is blocked: 0 to 100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat BlockChance => blockChance ??= new Stat("Block chance", 0.0f, 0.0f, 100.0f);

        /// <summary>What a block takes off the attack; never below 0. A bare number for now.</summary>
        [LocalSafe]
        public static Stat BlockAmount => blockAmount ??= new Stat("Block amount", 0.0f, 0.0f);

        /// <summary>What is added to each attack the unit makes. A bare number for now.</summary>
        [LocalSafe]
        public static Stat AttackPower => attackPower ??= new Stat("Attack power");

        /// <summary>What is added to each spell hit the unit makes. A bare number for now.</summary>
        [LocalSafe]
        public static Stat SpellPower => spellPower ??= new Stat("Spell power");

        /// <summary>The armor points a hit the unit gives ignores; never below 0. A bare number for now.</summary>
        [LocalSafe]
        public static Stat ArmorPenetration => armorPenetration ??= new Stat("Armor penetration", 0.0f, 0.0f);

        /// <summary>The resistance points a hit the unit gives ignores; never below 0. A bare number for now.</summary>
        [LocalSafe]
        public static Stat SpellPenetration => spellPenetration ??= new Stat("Spell penetration", 0.0f, 0.0f);

        /// <summary>The percent off hits that come from an area: 0 to 100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat AreaDamageReduction => areaDamageReduction ??= new Stat("Area damage reduction", 0.0f, 0.0f, 100.0f);

        /// <summary>What the unit's barriers have left to absorb; never below 0. A bare number for now.</summary>
        [LocalSafe]
        public static Stat Barrier => barrier ??= new Stat("Barrier", 0.0f, 0.0f);

        /// <summary>The percent of each hit taken that is dealt over time instead: 0 to 100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat Stagger => stagger ??= new Stat("Stagger", 0.0f, 0.0f, 100.0f);

        /// <summary>The seconds a staggered hit is dealt over: base 4; never below 0. A bare number for now.</summary>
        [LocalSafe]
        public static Stat StaggerTime => staggerTime ??= new Stat("Stagger time", 4.0f, 0.0f);

        /// <summary>The percent of an attack's landed amount that comes back to the attacker as life; never below 0. A bare number for now.</summary>
        [LocalSafe]
        public static Stat LifeSteal => lifeSteal ??= new Stat("Life steal", 0.0f, 0.0f);

        /// <summary>The percent of an attack's landed amount that comes back to the attacker as mana; never below 0. A bare number for now.</summary>
        [LocalSafe]
        public static Stat ManaLeech => manaLeech ??= new Stat("Mana leech", 0.0f, 0.0f);

        /// <summary>The percent more on the heals the unit gives; never below -100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat HealingBonus => healingBonus ??= new Stat("Healing bonus", 0.0f, -100.0f);

        /// <summary>The percent off the cooldown of the unit's abilities: 0 to 100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat CooldownReduction => cooldownReduction ??= new Stat("Cooldown reduction", 0.0f, 0.0f, 100.0f);

        /// <summary>The percent off the mana cost of the unit's abilities: 0 to 100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat ManaCostReduction => manaCostReduction ??= new Stat("Mana cost reduction", 0.0f, 0.0f, 100.0f);

        /// <summary>The percent more cast range on the unit's abilities; never below -100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat CastRange => castRange ??= new Stat("Cast range", 0.0f, -100.0f);

        /// <summary>The percent more cast speed; never below -90. A bare number for now.</summary>
        [LocalSafe]
        public static Stat CastSpeed => castSpeed ??= new Stat("Cast speed", 0.0f, -90.0f);

        /// <summary>The percent off how long a crowd control buff on the unit lasts: 0 to 100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat CrowdControlReduction => crowdControlReduction ??= new Stat("Crowd control reduction", 0.0f, 0.0f, 100.0f);

        /// <summary>The percent more experience the unit gets; never below -100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat ExperienceGain => experienceGain ??= new Stat("Experience gain", 0.0f, -100.0f);

        /// <summary>The percent more gold the unit gets; never below -100. A bare number for now.</summary>
        [LocalSafe]
        public static Stat GoldBonus => goldBonus ??= new Stat("Gold bonus", 0.0f, -100.0f);

        /// <summary>A number for the map's loot: nothing reads it but the map.</summary>
        [LocalSafe]
        public static Stat LootBonus => lootBonus ??= new Stat("Loot bonus");

        /// <summary>A number for the map's drops: nothing reads it but the map.</summary>
        [LocalSafe]
        public static Stat DropRate => dropRate ??= new Stat("Drop rate");

        /// <summary>A whole number for the map's items: nothing reads it but the map.</summary>
        [LocalSafe]
        public static Stat ItemLevel => itemLevel ??= new Stat("Item level", 0.0f, null, null, true);

        /// <summary>The unit's resistance to a kind of damage, in percent points and never above 100: one stat for each kind, made at the first ask and the same one every time. A bare number for now.</summary>
        [LocalSafe]
        public static Stat Resistance(DamageKind kind)
        {
            resistances ??= new Dictionary<int, Stat>();
            if (!resistances.TryGetValue((int)kind, out var found))
            {
                found = new Stat(kind.ToString() + " resistance", 0.0f, null, 100.0f);
                resistances[(int)kind] = found;
            }

            return found;
        }

#if !MOONWELL_LUA
        /// <summary>Whether the stat was made before the last reset; a stat made since with its name takes its place in Named. .NET only.</summary>
        private bool madeBefore;

        /// <summary>
        /// Puts every stat made so far back as made, the same object, on .NET only: FakeWorld.Install calls it, so what one case
        /// or simulation set on them does not reach the next, and a link a map's start makes is made once a start. Every stat
        /// loses its links (From, Formula, CappedBy, and the stats that read it) and its bases for a class or type; a ready-made
        /// or game stat takes its first use's Least, Most and Whole again too, and which game stats have a base for a type is
        /// forgotten. A map's own stat keeps its limits, which a start sets rather than adds to, and its place in Named until a
        /// stat of its name is made again: a map's static fields are made once in a process, a stat its start makes at each
        /// start. The game never resets, so a map has none of this.
        /// </summary>
        // shortcut: a stat made with a name already taken in the same game is reported and not kept by name, so it is not put
        // back here; revisit if a map is found to hold such a stat across starts.
        internal static void PutBackAsMade()
        {
            gameWithBases = null;
            withTypeIdBases = null;
            if (made != null)
            {
                foreach (var stat in made.Values)
                {
                    stat.DropLinks();
                    stat.madeBefore = true;
                }
            }

            foreach (var field in typeof(Stat).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic))
            {
                if (field.FieldType == typeof(Stat) && field.GetValue(null) is Stat old)
                {
                    // Made again by its own property, as at its first use, and copied into the object everything else holds.
                    field.SetValue(null, null);
                    made!.Remove(old.Name);
                    old.PutBack(ReadyMade(old.Name)!);
                    field.SetValue(null, old);
                    made[old.Name] = old;
                }
            }

            if (resistances != null)
            {
                foreach (var kind in new List<int>(resistances.Keys))
                {
                    var old = resistances[kind];
                    resistances.Remove(kind);
                    made!.Remove(old.Name);
                    old.PutBack(Resistance((DamageKind)kind));
                    resistances[kind] = old;
                    made[old.Name] = old;
                }
            }
        }

        /// <summary>Takes a freshly made stat's settings and drops every link and base.</summary>
        private void PutBack(Stat fresh)
        {
            Least = fresh.Least;
            Most = fresh.Most;
            Whole = fresh.Whole;
            madeBefore = fresh.madeBefore;
            DropLinks();
        }

        /// <summary>Drops every link and base.</summary>
        private void DropLinks()
        {
            cappedBy = null;
            cappedHold = null;
            classBases = null;
            typeBases = null;
            formulas = null;
            readers = null;
        }
#endif
    }

    /// <summary>One From or Formula of a stat: what it reads, and the stats it lists as read.</summary>
    internal sealed class StatFormula
    {
        [InStep("the map's formula, given through Stat.Formula, which the map's analyzer checks as code of one machine as a stat's read runs it there too, or From's, which only reads")]
        internal readonly Func<Func<Stat, float>, float> Read;

        internal readonly Stat[] From;

        internal StatFormula(Func<Func<Stat, float>, float> read, Stat[] from)
        {
            Read = read;
            From = from;
        }
    }

    /// <summary>A link of a stat made with a scope, which takes the link away when the scope ends.</summary>
    internal sealed class StatLink : Scoped
    {
        private readonly Stat stat;

        /// <summary>The formula it holds; null for the stat's cap.</summary>
        internal readonly StatFormula? Formula;

        internal StatLink(Stat stat, StatFormula? formula)
        {
            this.stat = stat;
            Formula = formula;
        }

        internal override void Finish()
        {
            stat.Unlink(this);
        }
    }

    /// <summary>Which of the game's stats a Stat is; Own for a map's own.</summary>
    internal enum StatKind
    {
        Own,
        Damage,
        Armor,
        AttackSpeed,
        MoveSpeed,
        MaxLife,
        MaxMana,
        LifeRegen,
        ManaRegen,
        Strength,
        Agility,
        Intelligence,
        AttackRange,
    }
}
