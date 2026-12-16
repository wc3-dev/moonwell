#if !MOONWELL_LUA
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace Moonwell
{
    /// <summary>
    /// A unit type's numbers, and an ability type's, read from its object data, on .NET only: the default object of the map's
    /// class registered for the type (for an ability, a new one), else a new object of the Moonwell.Objects standard class of its
    /// id. Moonwell.Objects is found by name, as this package does not reference it; without it, or for a type with neither,
    /// there are no numbers.
    /// </summary>
    internal static class ObjectNumbers
    {
        /// <summary>The standard unit and hero classes of Moonwell.Objects by id, read once.</summary>
        private static Dictionary<int, Type>? standards;

        /// <summary>The order string of each Channel class of the map that the build would give: the Base Order ID it puts, else one of its own from the pool (<see cref="Moonwell.Build.ChannelOrders"/>), by ability id. Set at the map's register step.</summary>
        internal static Dictionary<int, string> ChannelOrders = new Dictionary<int, string>();

        /// <summary>The standard ability classes of Moonwell.Objects by id, read once.</summary>
        private static Dictionary<int, Type>? abilityStandards;

        /// <summary>The standard upgrade classes of Moonwell.Objects by id, read once.</summary>
        private static Dictionary<int, Type>? upgradeStandards;

        /// <summary>The standard item classes of Moonwell.Objects by id, read once.</summary>
        private static Dictionary<int, Type>? itemStandards;

        /// <summary>
        /// Gives Moonwell.Objects the hero bonus the map's build wrote into its assembly (HeroBonus.g.cs), so a hero's MaxLife,
        /// MaxMana and Mana read their totals as in the build; with no map, or a map built before the file, it has none and they
        /// read their base fields.
        /// </summary>
        internal static void UseHeroBonus(Map? map)
        {
            var property = Type.GetType("Moonwell.Objects.StandardValues, Moonwell.Objects")?.GetProperty("HeroBonus", BindingFlags.Public | BindingFlags.Static);
            if (property == null)
            {
                return;
            }

            var life = map == null ? null : Metadata(map, "Moonwell.LifePerStrength");
            var mana = map == null ? null : Metadata(map, "Moonwell.ManaPerIntelligence");
            if (life == null || mana == null)
            {
                property.SetValue(null, null);
                return;
            }

            var bonus = (life.Value, mana.Value);
            property.SetValue(null, (Func<(float LifePerStrength, float ManaPerIntelligence)>)(() => bonus));
        }

        /// <summary>A number the map's assembly carries as metadata; null without it.</summary>
        private static float? Metadata(Map map, string key)
        {
            foreach (var data in map.GetType().Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
            {
                if (data.Key == key && float.TryParse(data.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                {
                    return number;
                }
            }

            return null;
        }

        /// <summary>The numbers of a unit type; null when its object data gives none.</summary>
        internal static UnitNumbers? Of(int typeId)
        {
            var declared = DeclaredUnit(typeId);
            if (declared == null)
            {
                return null;
            }

            var abilities = IdsOf(Value(declared, "Abilities"));
            var numbers = new UnitNumbers
            {
                Life = Convert.ToSingle(Value(declared, "MaxLife")),
                MoveSpeed = Convert.ToSingle(Value(declared, "Speed")),
                Armor = Convert.ToSingle(Value(declared, "Armor")),
                Level = Convert.ToInt32(Value(declared, "Level") ?? 1),
                DefenseType = Value(declared, "DefenseType") is DefenseType defense ? defense : DefenseType.Normal,
                AttackRange = Convert.ToSingle(Value(declared, "AttackRange")),
                AttackCooldown = Convert.ToSingle(Value(declared, "AttackCooldown")),
                AcquisitionRange = Convert.ToSingle(Value(declared, "AcquisitionRange")),
                CollisionSize = Convert.ToSingle(Value(declared, "CollisionSize") ?? 0.0f),
                Damage = Convert.ToInt32(Value(declared, "Damage")),
                DamageDice = Convert.ToInt32(Value(declared, "DamageDice")),
                DamageSides = Convert.ToInt32(Value(declared, "DamageSides")),
                SecondDamage = Convert.ToInt32(Value(declared, "Attack2Damage")),
                SecondDamageDice = Convert.ToInt32(Value(declared, "Attack2DamageDice")),
                SecondDamageSides = Convert.ToInt32(Value(declared, "Attack2DamageSides")),
                SecondAttackCooldown = Convert.ToSingle(Value(declared, "Attack2Cooldown")),
                SecondAttackRange = Convert.ToSingle(Value(declared, "Attack2Range")),
                CastPoint = Convert.ToSingle(Value(declared, "AnimationCastPoint")),
                CastBackswing = Convert.ToSingle(Value(declared, "AnimationCastBackswing")),
                Mana = Convert.ToSingle(Value(declared, "Mana")),
                MaxMana = Convert.ToSingle(Value(declared, "MaxMana")),
                Food = Convert.ToInt32(Value(declared, "Food")),
                Abilities = abilities,
                Kinds = KindsOf(declared),
                Gold = GoldOf(abilities),
                Bounty = new[]
                {
                    Convert.ToInt32(Value(declared, "GoldBountyAwardedBase") ?? 0), Convert.ToInt32(Value(declared, "GoldBountyAwardedNumberOfDice") ?? 0), Convert.ToInt32(Value(declared, "GoldBountyAwardedSidesPerDie") ?? 0),
                    Convert.ToInt32(Value(declared, "LumberBountyAwardedBase") ?? 0), Convert.ToInt32(Value(declared, "LumberBountyAwardedNumberOfDice") ?? 0), Convert.ToInt32(Value(declared, "LumberBountyAwardedSidesPerDie") ?? 0),
                },
                TargetedAs = TargetsOf(Value(declared, "TargetedAs")),
                Flies = Value(declared, "Type") is { } move && move.GetType().IsEnum && move.ToString() == "Fly",
                HeroSpells = HeroSpellsOf(declared),
                Amphibious = Value(declared, "Type") is { } amphibian && amphibian.GetType().IsEnum && amphibian.ToString() == "Amphibious",
                FlyHeight = Convert.ToSingle(Value(declared, "FlyHeight") ?? 0.0f),
                AttacksEnabled = Convert.ToInt32(Value(declared, "AttacksEnabled") ?? 0),
                AttackTargets = new[] { TargetsOf(Value(declared, "Attack1TargetsAllowed")), TargetsOf(Value(declared, "Attack2TargetsAllowed")) },
                MagicAttacks = new[] { IsMagic(Value(declared, "AttackType")), IsMagic(Value(declared, "Attack2Type")) },
            };
            ReadAttackTiming(declared, numbers);
            return numbers;
        }

        /// <summary>A unit type's declared object: the default object of the map's class registered for the type, else a new object of the Moonwell.Objects standard class of its id; null with neither.</summary>
        private static object? DeclaredUnit(int typeId)
        {
            var standardUnit = Type.GetType("Moonwell.Objects.StandardUnit, Moonwell.Objects");
            var standardHero = standardUnit?.Assembly.GetType("Moonwell.Objects.StandardHero");
            if (standardUnit == null || standardHero == null)
            {
                return null;
            }

            object? declared = null;
            if (ObjectTypes.UnitMaker(typeId) != null)
            {
                declared = ObjectTypes.DefaultOf((Unit)null!, typeId);
            }

            if (declared == null || !(IsFieldsOf(declared, standardUnit) || IsFieldsOf(declared, standardHero)))
            {
                standards ??= StandardsOf(standardUnit, standardHero);
                if (!standards.TryGetValue(typeId, out var standard))
                {
                    return null;
                }

                declared = Activator.CreateInstance(standard, true)!;
            }

            return declared;
        }

        /// <summary>What a unit type costs, how long it takes and what it trains, researches, requires and upgrades to, from its object data; null when it has none.</summary>
        internal static ProductionNumbers? ProductionOf(int typeId)
        {
            var declared = DeclaredUnit(typeId);
            if (declared == null)
            {
                return null;
            }

            return new ProductionNumbers
            {
                GoldCost = Convert.ToInt32(Value(declared, "GoldCost") ?? 0),
                LumberCost = Convert.ToInt32(Value(declared, "LumberCost") ?? 0),
                BuildTime = Convert.ToSingle(Value(declared, "BuildTime") ?? 0),
                Food = Convert.ToInt32(Value(declared, "Food") ?? 0),
                FoodMade = Convert.ToInt32(Value(declared, "FoodProduced") ?? 0),
                Trains = IdsOf(Value(declared, "Trains")),
                Researches = IdsOf(Value(declared, "ResearchesAvailable")),
                Requires = IdsOf(Value(declared, "Requires")),
                Equivalents = IdsOf(Value(declared, "DependencyEquivalents")),
                UpgradesTo = IdsOf(Value(declared, "UpgradesTo")),
                Builds = IdsOf(Value(declared, "Builds")),
                Race = RaceOf(Value(declared, "Race")),
            };
        }

        /// <summary>The race of a worker as the simulation tells them apart; Unknown for any other.</summary>
        private static BuilderRace RaceOf(object? race)
        {
            switch (race?.ToString())
            {
                case "Human":
                    return BuilderRace.Human;
                case "Orc":
                    return BuilderRace.Orc;
                case "Undead":
                    return BuilderRace.Undead;
                case "NightElf":
                    return BuilderRace.NightElf;
                default:
                    return BuilderRace.Unknown;
            }
        }

        /// <summary>An upgrade type's levels with their cost, time and requirements, from its object data: the map's class registered for the id, else a new object of the Moonwell.Objects standard class; null with neither.</summary>
        internal static UpgradeNumbers? UpgradeOf(int upgradeId)
        {
            var standardUpgrade = Type.GetType("Moonwell.Objects.StandardUpgrade, Moonwell.Objects");
            if (standardUpgrade == null)
            {
                return null;
            }

            object? declared = ObjectTypes.UpgradeMaker(upgradeId)?.Invoke();
            if (declared == null || !standardUpgrade.IsInstanceOfType(declared))
            {
                upgradeStandards ??= StandardsOf(standardUpgrade, standardUpgrade);
                if (!upgradeStandards.TryGetValue(upgradeId, out var standard))
                {
                    return null;
                }

                declared = Activator.CreateInstance(standard, true)!;
            }

            var count = Math.Max(1, Convert.ToInt32(Value(declared, "LevelCount") ?? 1));
            var numbers = new UpgradeNumbers
            {
                Levels = count,
                Gold = new int[count],
                Lumber = new int[count],
                Time = new float[count],
                Requires = new int[count][],
            };
            var requires = Value(declared, "Requires");
            for (var i = 0; i < count; i++)
            {
                numbers.Gold[i] = Convert.ToInt32(Value(declared, "GoldBase") ?? 0) + i * Convert.ToInt32(Value(declared, "GoldIncrement") ?? 0);
                numbers.Lumber[i] = Convert.ToInt32(Value(declared, "LumberBase") ?? 0) + i * Convert.ToInt32(Value(declared, "LumberIncrement") ?? 0);
                numbers.Time[i] = Convert.ToSingle(Value(declared, "TimeBase") ?? 0) + i * Convert.ToSingle(Value(declared, "TimeIncrement") ?? 0);
                var atLevel = requires?.GetType().GetMethod("At")?.Invoke(requires, new object[] { i + 1 });
                numbers.Requires[i] = IdsOf(atLevel);
            }

            return numbers;
        }

        /// <summary>A hero type's hero spells, each as { ability id, levels, required hero level, level skip } read from the spell's object data; null for a type with no hero abilities list (no hero) and when a spell's data is not found.</summary>
        private static int[][]? HeroSpellsOf(object declared)
        {
            var list = Value(declared, "HeroAbilities");
            if (list == null)
            {
                return null;
            }

            var ids = IdsOf(list);
            var spells = new int[ids.Length][];
            for (var i = 0; i < ids.Length; i++)
            {
                var spell = AbilityObject(ids[i]);
                if (spell == null)
                {
                    return null;
                }

                spells[i] = new[]
                {
                    ids[i], Math.Max(1, Convert.ToInt32(Value(spell, "LevelCount"))), Convert.ToInt32(Value(spell, "RequiredLevel")), Convert.ToInt32(Value(spell, "LevelSkipRequirement")),
                };
            }

            return spells;
        }

        /// <summary>The first attack's damage point, missile and range buffer, read in this one place. A normal weapon (a melee hit) and an instant one have no flight, whatever speed the data reads for them (the footman's missile speed reads 1500 in the game, the rifleman's hit came at its damage point, seen 12-13).</summary>
        private static void ReadAttackTiming(object declared, UnitNumbers numbers)
        {
            numbers.AttackDamagePoint = Convert.ToSingle(Value(declared, "Attack1AnimationDamagePoint") ?? 0.0f);
            var weapon = Value(declared, "Attack1WeaponType");
            var kind = weapon == null ? 0 : Convert.ToInt32(weapon);
            numbers.AttackMissileSpeed = kind == 0 || kind == 1 ? 0.0f : Convert.ToSingle(Value(declared, "Attack1ProjectileSpeed") ?? 0.0f);
            numbers.AttackLaunchY = Convert.ToSingle(Value(declared, "ProjectileLaunchY") ?? 0.0f);
            numbers.AttackRangeBuffer = Convert.ToSingle(Value(declared, "Attack1RangeMotionBuffer") ?? 250.0f);
        }

        /// <summary>Whether an attack type read from object data is magic.</summary>
        private static bool IsMagic(object? attackType)
        {
            return attackType is AttackType type && type == AttackType.Magic;
        }

        /// <summary>
        /// A Moonwell.Objects Targets value in the game's target flags: each member it holds by the game's word on its GameValue,
        /// as the object data writes the list; 0 for none.
        /// </summary>
        internal static int TargetsOf(object? targets)
        {
            if (targets == null || !targets.GetType().IsEnum)
            {
                return 0;
            }

            var value = Convert.ToInt64(targets, CultureInfo.InvariantCulture);
            var words = new List<string>();
            foreach (var field in targets.GetType().GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var bit = Convert.ToInt64(field.GetValue(null), CultureInfo.InvariantCulture);
                if (bit == 0 || (value & bit) != bit)
                {
                    continue;
                }

                foreach (var data in field.GetCustomAttributesData())
                {
                    if (data.AttributeType.FullName == "Moonwell.Objects.GameValueAttribute" && data.ConstructorArguments.Count > 0 && data.ConstructorArguments[0].Value is string word)
                    {
                        words.Add(word);
                    }
                }
            }

            return TargetLists.Parse(string.Join(",", words));
        }

        /// <summary>The gold a unit type's abilities give a mine: the level 1 Max Gold of the first of them that has the field (the Gold Mine ability's), else 0.</summary>
        private static int GoldOf(int[] abilities)
        {
            foreach (var abilityId in abilities)
            {
                var ability = AbilityObject(abilityId);
                var gold = ability == null ? null : At(Value(ability, "MaxGold"), 1);
                if (gold != null)
                {
                    return Convert.ToInt32(gold);
                }
            }

            return 0;
        }

        /// <summary>The classification bits of Moonwell.Objects' UnitClass, beside the kind each gives; Tree, Ward, Walkable and Neutral have no UNIT_TYPE and give none.</summary>
        private static readonly (int Bit, UnitKind Kind)[] ClassKinds =
        {
            (1, UnitKind.Giant), (2, UnitKind.Undead), (4, UnitKind.Summoned), (8, UnitKind.Mechanical), (16, UnitKind.Worker),
            (32, UnitKind.Suicidal), (64, UnitKind.TownHall), (512, UnitKind.Ancient), (4096, UnitKind.Tauren),
        };

        /// <summary>The kinds a unit type's object data gives: a structure for IsABuilding, one for each classification the game reads as a UNIT_TYPE, a ranged or melee attacker by its first enabled attack's weapon type, and the air or ground attacker kinds by the targets of its enabled attacks.</summary>
        private static UnitKind[] KindsOf(object declared)
        {
            var found = new List<UnitKind>();
            if (Value(declared, "IsABuilding") is bool building && building)
            {
                found.Add(UnitKind.Structure);
            }

            var classification = Value(declared, "UnitClassification");
            var bits = classification == null ? 0 : Convert.ToInt32(classification);
            foreach (var (bit, kind) in ClassKinds)
            {
                if ((bits & bit) != 0)
                {
                    found.Add(kind);
                }
            }

            var attacks = Value(declared, "AttacksEnabled");
            var enabled = attacks == null ? 0 : Convert.ToInt32(attacks);
            // The game reads the union of the enabled attacks: a Gargoyle is melee and ranged (seen 12-05).
            var weapons = new List<object?>();
            if ((enabled & 1) != 0)
            {
                weapons.Add(Value(declared, "Attack1WeaponType"));
            }

            if ((enabled & 2) != 0)
            {
                weapons.Add(Value(declared, "Attack2WeaponType"));
            }

            if (weapons.Exists(weapon => weapon != null && Convert.ToInt32(weapon) != 0))
            {
                found.Add(UnitKind.Ranged);
            }

            if (weapons.Exists(weapon => weapon != null && Convert.ToInt32(weapon) == 0))
            {
                found.Add(UnitKind.Melee);
            }

            var reaches = new List<object?>();
            if ((enabled & 1) != 0)
            {
                reaches.Add(Value(declared, "Attack1TargetsAllowed"));
            }

            if ((enabled & 2) != 0)
            {
                reaches.Add(Value(declared, "Attack2TargetsAllowed"));
            }

            var attacksAir = reaches.Exists(reach => ReachesTarget(reach, "Air"));
            // The Ground flag alone, as the game: a Siege Engine, whose attack takes structures, attacks no ground (seen 12-05).
            var attacksGround = reaches.Exists(reach => ReachesTarget(reach, "Ground"));

            if (attacksAir)
            {
                found.Add(UnitKind.AttacksAir);
            }

            if (attacksGround)
            {
                found.Add(UnitKind.AttacksGround);
            }

            return found.ToArray();
        }

        /// <summary>Whether an attack's targets allow a member of Moonwell.Objects' Targets by its name, read from the flags the object data holds; false for none.</summary>
        private static bool ReachesTarget(object? targets, string member)
        {
            if (targets == null || !targets.GetType().IsEnum)
            {
                return false;
            }

            var value = Convert.ToInt64(targets, CultureInfo.InvariantCulture);
            var bit = Convert.ToInt64(Enum.Parse(targets.GetType(), member), CultureInfo.InvariantCulture);
            return bit != 0 && (value & bit) == bit;
        }

        /// <summary>The ids of an object list's entries, a class's by its attributes and a standard object's with no class by its id text; an entry with no id is left out.</summary>
        private static int[] IdsOf(object? list)
        {
            var ids = new List<int>();
            var entries = list?.GetType().GetProperty("Entries", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(list) as System.Collections.IEnumerable;
            foreach (var entry in entries ?? Array.Empty<object>())
            {
                var id = entry is Type type ? Registry.IdOf(type) : entry as string;
                if (id != null && id.Length == 4)
                {
                    ids.Add(ObjectTypes.FourCC(id));
                }
            }

            return ids.ToArray();
        }

        /// <summary>The charges an item of the type starts with, read from its object data as a unit type's numbers are (the default object of the map's class registered for the type, else a new object of the Moonwell.Objects standard class of its id); null when it has none.</summary>
        internal static int? ChargesOf(int typeId)
        {
            var declared = DeclaredItem(typeId);
            var charges = declared == null ? null : Value(declared, "Charges");
            return charges == null ? null : Convert.ToInt32(charges);
        }

        /// <summary>The ids of the abilities an item type gives, in the order its object data lists them, read as ChargesOf reads; none for a type with no object data.</summary>
        internal static int[] AbilitiesOfItem(int typeId)
        {
            var declared = DeclaredItem(typeId);
            return declared == null ? Array.Empty<int>() : IdsOf(Value(declared, "Abilities"));
        }

        /// <summary>What an item type restores when used, from the standard classes its abilities derive from, as bits: 1 for life (the Item Healing family), 2 for mana (the Item Mana Regain family), 3 for both (Item Heal/Mana Regain, or one of each in the list). 0 for any other item, one with no ability known or one with an ability beside them that restores neither.</summary>
        internal static int HealingOfItem(int typeId)
        {
            var ids = AbilitiesOfItem(typeId);
            var kind = 0;
            for (var i = 0; i < ids.Length; i++)
            {
                var found = 0;
                for (var type = AbilityObject(ids[i])?.GetType(); type != null && found == 0; type = type.BaseType)
                {
                    found = type.Name == "ItemHealManaRegain" ? 3 : type.Name.StartsWith("ItemHealing", StringComparison.Ordinal) ? 1 : type.Name.StartsWith("ItemManaRegain", StringComparison.Ordinal) ? 2 : 0;
                }

                if (found == 0)
                {
                    return 0;
                }

                kind |= found;
            }

            return kind;
        }

        /// <summary>Whether an ability derives from a standard harvest ability (the Harvest classes of Creeps, Other and Undead, and Night Elf's Gather), by the classes in its chain; false for one the simulation has no object for.</summary>
        internal static bool IsHarvest(int abilityId)
        {
            for (var type = AbilityObject(abilityId)?.GetType(); type != null; type = type.BaseType)
            {
                if (type.Name == "Harvest" || type.Name == "Gather" || type.Name.StartsWith("HarvestAh", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether an item of the type is perishable (a use that takes its last charge removes it), read as ChargesOf reads; null when the type has no object data.</summary>
        internal static bool? PerishableOf(int typeId)
        {
            var declared = DeclaredItem(typeId);
            var perishable = declared == null ? null : Value(declared, "Perishable");
            return perishable == null ? null : Convert.ToBoolean(perishable);
        }

        /// <summary>An item type's declared object: the default object of the map's class registered for the type, else a new object of the Moonwell.Objects standard class of its id; null with neither.</summary>
        private static object? DeclaredItem(int typeId)
        {
            var standardItem = Type.GetType("Moonwell.Objects.StandardItem, Moonwell.Objects");
            if (standardItem == null)
            {
                return null;
            }

            object? declared = null;
            if (ObjectTypes.ItemMaker(typeId) != null)
            {
                declared = ObjectTypes.DefaultOf((Item)null!, typeId);
            }

            if (declared == null || !IsFieldsOf(declared, standardItem))
            {
                itemStandards ??= StandardsOf(standardItem, standardItem);
                if (!itemStandards.TryGetValue(typeId, out var standard))
                {
                    return null;
                }

                declared = Activator.CreateInstance(standard, true)!;
            }

            return declared;
        }

        /// <summary>An ability type's order string, and its cooldown, mana cost and cast range at each level, read from its object data as a unit type's numbers are; null when it has none.</summary>
        internal static SpellNumbers? SpellOf(int abilityId)
        {
            var declared = AbilityObject(abilityId);
            if (declared == null)
            {
                return null;
            }

            var levels = Math.Max(1, Convert.ToInt32(Value(declared, "LevelCount")));
            var cooldown = Value(declared, "Cooldown");
            var manaCost = Value(declared, "ManaCost");
            var range = Value(declared, "Range");
            var targets = Value(declared, "TargetsAllowed");
            var followThrough = Value(declared, "FollowThroughTime");
            var locks = Value(declared, "DisableOtherAbilities");
            var shapes = Value(declared, "TargetType");
            var numbers = new SpellNumbers { Order = ChannelOrders.TryGetValue(abilityId, out var channel) ? channel : Value(declared, "Order") as string ?? "", Cooldowns = new float[levels], ManaCosts = new int[levels], Ranges = new float[levels], HeroAbility = Value(declared, "HeroAbility") is true, Targets = new int[targets == null ? 0 : levels], FollowThroughs = new float[followThrough == null ? 0 : levels], Locks = new bool[locks == null ? 0 : levels], Shapes = new int[shapes == null ? 0 : levels] };
            for (var level = 1; level <= levels; level++)
            {
                numbers.Cooldowns[level - 1] = Convert.ToSingle(At(cooldown, level));
                numbers.ManaCosts[level - 1] = Convert.ToInt32(At(manaCost, level));
                numbers.Ranges[level - 1] = Convert.ToSingle(At(range, level));
                if (targets != null)
                {
                    numbers.Targets[level - 1] = TargetsOf(At(targets, level));
                }

                if (followThrough != null)
                {
                    numbers.FollowThroughs[level - 1] = Convert.ToSingle(At(followThrough, level));
                }

                if (locks != null)
                {
                    numbers.Locks[level - 1] = At(locks, level) is true;
                }

                if (shapes != null)
                {
                    numbers.Shapes[level - 1] = Convert.ToInt32(At(shapes, level));
                }
            }

            return numbers;
        }

        /// <summary>The Base Order ID an ability object puts or starts with, at level 1; "" for an object with none.</summary>
        internal static string BaseOrderOf(object ability)
        {
            return At(Value(ability, "BaseOrderID"), 1) as string ?? "";
        }

        /// <summary>The order string an ability object, a standard one or a declared class on a standard base, is used with: the one it puts or starts with, else a toggle's Activate string (Mana Shield); "" for none.</summary>
        internal static string OrderOf(object ability)
        {
            return Value(ability, "Order") as string is { Length: > 0 } order ? order : Value(ability, "OrderStringActivate") as string ?? "";
        }

        /// <summary>An ability type's object: the map's class registered for the id when it is a standard ability, else a new object of the Moonwell.Objects standard class of the id; null with neither.</summary>
        private static object? AbilityObject(int abilityId)
        {
            var standardAbility = Type.GetType("Moonwell.Objects.StandardAbility, Moonwell.Objects");
            if (standardAbility == null)
            {
                return null;
            }

            object? declared = ObjectTypes.AbilityMaker(abilityId)?.Invoke();
            if (declared == null || !standardAbility.IsInstanceOfType(declared))
            {
                abilityStandards ??= StandardsOf(standardAbility, standardAbility);
                if (!abilityStandards.TryGetValue(abilityId, out var standard))
                {
                    return null;
                }

                declared = Activator.CreateInstance(standard, true)!;
            }

            return declared;
        }

        /// <summary>A Levels value at a level counted from 1, a counted one's last level past its count; null for none.</summary>
        private static object? At(object? levels, int level)
        {
            if (levels == null)
            {
                return null;
            }

            var type = levels.GetType();
            var count = (int)type.GetProperty("Count")!.GetValue(levels)!;
            return type.GetProperty("Item")!.GetValue(levels, new object[] { count > 0 && level > count ? count : level });
        }

        /// <summary>The classes of Moonwell.Objects under either base marked [Standard], by the id; the attribute is read by name.</summary>
        private static Dictionary<int, Type> StandardsOf(Type first, Type second)
        {
            var found = new Dictionary<int, Type>();
            foreach (var type in first.Assembly.GetTypes())
            {
                if (type.IsAbstract || !(first.IsAssignableFrom(type) || second.IsAssignableFrom(type)))
                {
                    continue;
                }

                foreach (var data in type.GetCustomAttributesData())
                {
                    if (data.AttributeType.FullName == "Moonwell.Objects.StandardAttribute" && data.ConstructorArguments.Count == 1 && data.ConstructorArguments[0].Value is string id && id.Length == 4)
                    {
                        found.TryAdd(ObjectTypes.FourCC(id), type);
                    }
                }
            }

            return found;
        }

        /// <summary>Whether an object is a Fields class nested in a kind base, or one derived from it.</summary>
        private static bool IsFieldsOf(object fields, Type kindBase)
        {
            for (var type = fields.GetType(); type != null; type = type.BaseType)
            {
                if (type.DeclaringType == kindBase && type.Name == "Fields")
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A declared value by property name, from the most derived class that declares it, of the Fields it is or of the Default of the object it is; null when none does.</summary>
        private static object? Value(object declared, string name)
        {
            if (!(declared.GetType().DeclaringType != null && declared.GetType().Name == "Fields"))
            {
                for (var type = declared.GetType(); type != null; type = type.BaseType)
                {
                    var own = type.GetProperty("Default", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                    if (own != null)
                    {
                        declared = own.GetValue(declared)!;
                        break;
                    }
                }
            }

            for (var type = declared.GetType(); type != null; type = type.BaseType)
            {
                var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (property != null)
                {
                    return property.GetValue(declared);
                }
            }

            return null;
        }
    }

    /// <summary>An ability type's numbers from its object data, on .NET only: its order string, and its cooldown, mana cost and cast range at each level.</summary>
    internal sealed class SpellNumbers
    {
        /// <summary>The order string it is cast with.</summary>
        internal string Order = "";

        /// <summary>Whether its object data makes it a hero ability (Hero Ability), which a hero learns level by level.</summary>
        internal bool HeroAbility;

        /// <summary>The full cooldown at each level, from level 1.</summary>
        internal float[] Cooldowns = Array.Empty<float>();

        /// <summary>The mana cost at each level, from level 1.</summary>
        internal int[] ManaCosts = Array.Empty<int>();

        /// <summary>The cast range at each level, from level 1.</summary>
        internal float[] Ranges = Array.Empty<float>();

        /// <summary>What it may target at each level, from level 1, in the game's target flags; none when its object data has no Targets Allowed.</summary>
        internal int[] Targets = Array.Empty<int>();

        /// <summary>The follow through time at each level, from level 1; none for an ability with no such field (only a Channel has one).</summary>
        internal float[] FollowThroughs = Array.Empty<float>();

        /// <summary>Whether Disable Other Abilities is on at each level, from level 1; none for an ability with no such field.</summary>
        internal bool[] Locks = Array.Empty<bool>();

        /// <summary>What a Channel ability takes as its target at each level, from level 1 (Target Type: 0 none, 1 a unit, 2 a point, 3 a unit or a point); none for an ability with no such field.</summary>
        internal int[] Shapes = Array.Empty<int>();

        /// <summary>The index a level index reads, kept within the levels: the last past them.</summary>
        internal static int Index(int count, int levelIndex)
        {
            return levelIndex < 0 ? 0 : levelIndex >= count ? count - 1 : levelIndex;
        }
    }
}
#endif
