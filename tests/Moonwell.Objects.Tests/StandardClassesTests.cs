using System.Reflection;
using System.Text.Json;

namespace Moonwell.Objects.Tests
{
    /// <summary>A Paladin of a map's own that sets nothing.</summary>
    public class Squire : Moonwell.Objects.Human.Units.Paladin
    {
    }

    /// <summary>A Footman of a map's own that sets its most life.</summary>
    public class Sentinel : Moonwell.Objects.Human.Units.Footman
    {
        public Sentinel()
        {
            Default.MaxLife = 900;
        }
    }

    /// <summary>A Footman of a map's own a tenth larger than the footman.</summary>
    public class Grown : Moonwell.Objects.Human.Units.Footman
    {
        public Grown()
        {
            Default.Scale = Default.Scale * 1.1f;
        }
    }

    /// <summary>A Paladin of a map's own that sets its life, then its strength.</summary>
    public class LifeThenStrength : Moonwell.Objects.Human.Units.Paladin
    {
        public LifeThenStrength()
        {
            Default.MaxLife = 800;
            Default.Strength = 30;
        }
    }

    /// <summary>A Paladin of a map's own that sets its strength, then its life.</summary>
    public class StrengthThenLife : Moonwell.Objects.Human.Units.Paladin
    {
        public StrengthThenLife()
        {
            Default.Strength = 30;
            Default.MaxLife = 800;
        }
    }

    /// <summary>A Paladin of a map's own that adds to the life it starts with.</summary>
    public class Stalwart : Moonwell.Objects.Human.Units.Paladin
    {
        public Stalwart()
        {
            Default.MaxLife += 200;
        }
    }

    /// <summary>A Paladin of a map's own that sets its strength and intelligence alone.</summary>
    public class Scholarly : Moonwell.Objects.Human.Units.Paladin
    {
        public Scholarly()
        {
            Default.Strength = 30;
            Default.Intelligence = 20;
        }
    }

    /// <summary>A Paladin of a map's own that lowers its most mana below what it starts with.</summary>
    public class Drained : Moonwell.Objects.Human.Units.Paladin
    {
        public Drained()
        {
            Default.MaxMana = 100;
        }
    }

    /// <summary>A Paladin of a map's own that starts with more mana than its most.</summary>
    public class Overfull : Moonwell.Objects.Human.Units.Paladin
    {
        public Overfull()
        {
            Default.Mana = 1000;
            Default.MaxMana = 300;
        }
    }

    /// <summary>A Paladin of a map's own that reads its own default in its constructor: what it declares so far.</summary>
    public class ReadsOwnDefault : Moonwell.Objects.Human.Units.Paladin
    {
        public ReadsOwnDefault()
        {
            Default.Tooltip = "Has " + Default.MaxLife;
        }
    }

    /// <summary>A Paladin of a map's own that reads its class's default object in its constructor, which MW0012 rejects.</summary>
    public class ReadsOwnClassDefault : Moonwell.Objects.Human.Units.Paladin
    {
        public ReadsOwnClassDefault()
        {
            Default.Tooltip = "Has " + Moonwell.Unit.DefaultOf<ReadsOwnClassDefault>().MaxLife;
        }
    }

    /// <summary>A Footman of a map's own whose default is first asked for from an object of it.</summary>
    public class Lookout : Moonwell.Objects.Human.Units.Footman
    {
        public Lookout()
        {
            Default.MaxLife = 300;
        }
    }

    /// <summary>A Footman of a map's own that sets the fields the live members share their names with.</summary>
    public class Commander : Moonwell.Objects.Human.Units.Footman
    {
        public Commander()
        {
            Default.Name = "Commander";
            Default.MaxMana = 300.9f;
            Default.Mana = 100;
            Default.Level = 4;
            Default.Scale = 1.25f;
            Default.FlyHeight = 50f;
            Default.Icon = @"ReplaceableTextures\CommandButtons\BTNCommander.blp";
            Default.Tooltip = Default.Name + " leads";
        }
    }

    /// <summary>A Potion of Healing of a map's own with more charges.</summary>
    public class BigPotion : Moonwell.Objects.Items.PotionOfHealing
    {
        public BigPotion()
        {
            Default.Charges = 3;
        }
    }

    /// <summary>A Demonic Gate of a map's own with more life.</summary>
    public class StrongGate : Moonwell.Objects.Destructables.DemonicGate
    {
        public StrongGate()
        {
            Default.MaxLife = 5000f;
        }
    }

    /// <summary>A Phoenix of a map's own: the Phoenix's standard regeneration, -25, is below World Editor's range of 0 to 99999 (a unit of the game holds 99999).</summary>
    public class Firebird : Moonwell.Objects.Human.Units.Phoenix
    {
        public Firebird()
        {
            Default.Name = "Firebird";
        }
    }

    /// <summary>A Phoenix of a map's own that puts the Phoenix's own regeneration itself.</summary>
    public class ColdFirebird : Moonwell.Objects.Human.Units.Phoenix
    {
        public ColdFirebird()
        {
            Default.HitPointRegen = -25f;
        }
    }

    /// <summary>A Phoenix of a map's own that puts the Phoenix's own regeneration past World Editor's range on purpose.</summary>
    [BeyondLimits(nameof(Fields.HitPointRegen))]
    public class WarmFirebird : Moonwell.Objects.Human.Units.Phoenix
    {
        public WarmFirebird()
        {
            Default.HitPointRegen = -25f;
        }
    }

    /// <summary>A standard class that cannot be made by itself: no class of Moonwell.Objects is one.</summary>
    [Standard("Hmkg")]
    public abstract class Unmade : TestUnitBase
    {
    }

    /// <summary>A class of a map's own on a standard class that cannot be made by itself.</summary>
    public class FromUnmade : Unmade
    {
    }

    /// <summary>A Druid of the Talon of a map's own that sets nothing.</summary>
    public class Talon : Moonwell.Objects.NightElf.Units.DruidOfTheTalon
    {
    }

    /// <summary>A Storm Bolt of a map's own that sets nothing.</summary>
    public class PlainBolt : Moonwell.Objects.Human.Abilities.StormBolt
    {
    }

    /// <summary>
    /// The values a generated standard class sets in its constructor: the base tables', read when no build gives the values
    /// (<see cref="StandardValues.Read"/> is null), never declared, never checked, and given way to a map's own values and to
    /// the data set's values the build reads. In one collection with <see cref="DeclaredTests"/>, which sets StandardValues.Read.
    /// </summary>
    [Collection(StandardValuesCollection.Name)]
    public class StandardClassesTests : IDisposable
    {
        private static readonly Assembly Objects = typeof(StandardAttribute).Assembly;

        private static readonly Lazy<Dictionary<string, JsonElement>> Values = new Lazy<Dictionary<string, JsonElement>>(ReadValues);

        public StandardClassesTests()
        {
            StandardValues.Read = null;
            StandardValues.HeroBonus = null;
        }

        public void Dispose()
        {
            StandardValues.Read = null;
            StandardValues.HeroBonus = null;
        }

        private static Dictionary<string, JsonElement> ReadValues()
        {
            var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var kind in new[] { "unit", "item", "destructable", "doodad", "ability", "buff", "upgrade" })
            {
                using var stream = Objects.GetManifestResourceStream($"Moonwell.Objects.Values.{kind}.json")!;
                using var document = JsonDocument.Parse(stream);
                foreach (var entry in document.RootElement.GetProperty("objects").EnumerateObject())
                {
                    values[entry.Name] = entry.Value.GetProperty("values").Clone();
                }
            }

            return values;
        }

        private static string Base(string id, string key)
        {
            return Values.Value[id].GetProperty(key).GetString()!;
        }

        private static IReadOnlyDictionary<string, object?> DeclaredOf(object made)
        {
            for (var type = made.GetType(); type != null; type = type.BaseType)
            {
                var property = type.GetProperty("Declared", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (property != null)
                {
                    return (IReadOnlyDictionary<string, object?>)property.GetValue(made)!;
                }
            }

            throw new InvalidOperationException(made.GetType() + " has no Declared");
        }

        [Fact]
        public void the_paladins_constructor_sets_the_base_tables_hit_points()
        {
            var paladin = new Moonwell.Objects.Human.Units.Paladin();

            // With no build, a hero's bonus of each attribute is 0: its life is its base.
            Assert.Equal(int.Parse(Base("Hpal", "uhpm")), paladin.Default.MaxLife);
            Assert.Equal(100, paladin.Default.MaxLife);
            Assert.Equal("Paladin", paladin.Default.Name);
            Assert.Equal(AttackType.Hero, paladin.Default.AttackType);
            Assert.Equal(
                new object[] { typeof(Moonwell.Objects.Human.Abilities.HolyLight), typeof(Moonwell.Objects.Human.Abilities.DivineShield), typeof(Moonwell.Objects.Human.Abilities.Resurrection), typeof(Moonwell.Objects.Human.Abilities.DevotionAura) },
                paladin.Default.HeroAbilities.Entries);
        }

        [Fact]
        public void a_standard_units_scale_is_the_games()
        {
            // The game scales them so in Definitive Edition graphics (game-facts, seen on 3.0.1); a scale of their own is read from it.
            Assert.Equal(0.8f, new Moonwell.Objects.Human.Units.Footman().Default.Scale);
            Assert.Equal(0.935f, new Moonwell.Objects.Human.Units.Paladin().Default.Scale);
            Assert.Equal(0.85f, new Moonwell.Objects.Human.Units.Peasant().Default.Scale);
            Assert.Equal(0.8f * 1.1f, new Grown().Default.Scale);
        }

        [Fact]
        public void a_standard_units_scale_with_no_definitive_edition_one_is_the_reforged_one()
        {
            // The game reads :hd when a unit has no :de value (game-facts, seen on 3.0.1): an Assassin's 1.2 (sd 1.3), a Guardian Golem's 1.0 (sd 1.5).
            Assert.Equal(1.2f, new Moonwell.Objects.Creeps.Units.Assassin().Default.Scale);
            Assert.Equal(1.0f, new Moonwell.Objects.Creeps.Units.GuardianGolem().Default.Scale);
        }

        [Fact]
        public void a_standard_class_and_a_class_that_sets_nothing_declare_nothing()
        {
            Assert.Empty(DeclaredOf(new Moonwell.Objects.Human.Units.Paladin()));
            Assert.Empty(DeclaredOf(new Squire()));
            Assert.Equal(300, new Squire().Default.Speed);
        }

        [Fact]
        public void a_map_classs_own_value_wins_and_is_the_only_one_declared()
        {
            var sentinel = new Sentinel();

            Assert.Equal(900, sentinel.Default.MaxLife);
            Assert.Equal(new[] { "uhpm" }, DeclaredOf(sentinel).Keys);
            Assert.Equal(900, DeclaredOf(sentinel)["uhpm"]);
        }

        [Fact]
        public void a_shared_field_set_by_its_live_name_is_declared_and_read_back_in_its_fields_type()
        {
            var commander = new Commander();

            Assert.Equal("Commander", commander.Default.Name);
            Assert.Equal(300f, commander.Default.MaxMana);
            Assert.Equal(100f, commander.Default.Mana);
            Assert.Equal(4, commander.Default.Level);
            Assert.Equal(1.25f, commander.Default.Scale);
            Assert.Equal(50f, commander.Default.FlyHeight);
            Assert.Equal(@"ReplaceableTextures\CommandButtons\BTNCommander.blp", commander.Default.Icon);
            Assert.Equal("Commander leads", commander.Default.Tooltip);
            Assert.Equal(new[] { "uico", "ulev", "umpi", "umpm", "umvh", "unam", "usca", "utip" }, DeclaredOf(commander).Keys.OrderBy(k => k, StringComparer.Ordinal));
            // A float put into an int field is truncated, as the live setter does.
            Assert.Equal(300, DeclaredOf(commander)["umpm"]);
            Assert.Equal(3, new BigPotion().Default.Charges);
            Assert.Equal(3, DeclaredOf(new BigPotion())["iuse"]);
            Assert.Equal(5000f, new StrongGate().Default.MaxLife);
            Assert.Equal(5000f, DeclaredOf(new StrongGate())["bhps"]);
            Assert.Equal(50f, new Moonwell.Objects.Destructables.SummerTreeWall().Default.MaxLife);
        }

        [Fact]
        public void a_heros_life_reads_the_total()
        {
            StandardValues.HeroBonus = () => (25f, 15f);

            Assert.Equal(100 + (22 * 25), new Moonwell.Objects.Human.Units.Paladin().Default.MaxLife);
            Assert.Equal(100 + (30 * 25), new Scholarly().Default.MaxLife);
            Assert.Equal(0 + (20 * 15), new Scholarly().Default.MaxMana);
            Assert.Empty(new Scholarly().Totals);
        }

        [Fact]
        public void a_heros_life_set_is_the_total_whatever_the_order()
        {
            StandardValues.HeroBonus = () => (25f, 15f);

            foreach (var hero in new Moonwell.Objects.StandardHero[] { new LifeThenStrength(), new StrengthThenLife() })
            {
                Assert.Equal(800, hero.Totals["uhpm"]);
                Assert.Equal(800, hero.Default.MaxLife);
                Assert.Equal(30, hero.Default.Strength);
                Assert.False(hero.Declared.ContainsKey("uhpm"));
            }
        }

        [Fact]
        public void life_plus_200_on_a_hero_adds_200_to_the_total()
        {
            StandardValues.HeroBonus = () => (25f, 15f);

            var stalwart = new Stalwart();

            Assert.Equal(100 + (22 * 25) + 200, stalwart.Totals["uhpm"]);
            Assert.Equal(850, stalwart.Default.MaxLife);
            Assert.Empty(stalwart.Declared);
        }

        [Fact]
        public void a_heros_mana_starts_with_its_intelligence_up_to_its_most()
        {
            StandardValues.HeroBonus = () => (25f, 15f);

            // The Paladin's base mana is 0 and its starting mana 100: 17 intelligence add 255 to each, and it starts full.
            var paladin = new Moonwell.Objects.Human.Units.Paladin();
            Assert.Equal(255, paladin.Default.MaxMana);
            Assert.Equal(255, paladin.Default.Mana);
            Assert.Equal(100, new Drained().Default.Mana);
            Assert.Equal(100, new Drained().Totals["umpm"]);
        }

        [Fact]
        public void a_heros_mana_put_above_its_most_reads_its_most()
        {
            StandardValues.HeroBonus = () => (25f, 15f);

            Assert.Equal(300, new Overfull().Default.Mana);
            Assert.Equal(300, new Overfull().Default.MaxMana);
        }

        [Fact]
        public void a_classs_own_default_read_in_its_constructor_reads_what_it_declares_so_far()
        {
            Assert.Equal("Has " + new Moonwell.Objects.Human.Units.Paladin().Default.MaxLife, new ReadsOwnDefault().Default.Tooltip);
        }

        [Fact]
        public void a_classs_default_by_type_read_in_its_constructor_throws_with_what_to_read()
        {
            var byClass = Assert.Throws<MoonwellException>(() => Moonwell.Unit.DefaultOf<ReadsOwnClassDefault>());

            Assert.Equal("ReadsOwnClassDefault's default object is read while its constructor runs; read the field itself", byClass.Message);
        }

        [Fact]
        public void a_classs_default_object_asked_first_from_an_object_is_the_classs()
        {
            var first = new Lookout().Default;

            Assert.Equal(300f, first.MaxLife);
            Assert.Equal(300f, Moonwell.Objects.StandardUnit.DefaultOf<Lookout>().MaxLife);
            Assert.Same(Moonwell.Objects.StandardUnit.DefaultOf<Lookout>(), Moonwell.Unit.DefaultOf<Lookout>());
        }

        [Fact]
        public void a_heros_default_reads_level_1_and_has_no_level_to_set()
        {
            // Its standard class sets its unit level by id, and the hero reads level 1.
            Assert.Equal(1, new Moonwell.Objects.Human.Units.Paladin().Default.Level);
            Assert.Equal(1, Moonwell.Objects.StandardHero.DefaultOf<Squire>().Level);
        }

        [Fact]
        public void a_declared_class_reaches_every_field_of_its_default_object()
        {
            var squire = Moonwell.Objects.StandardHero.DefaultOf<Squire>();

            Assert.Same(squire, Moonwell.Hero.DefaultOf<Squire>());
            Assert.Equal("Paladin", squire.Name);
            Assert.Equal(new Squire().Default.GoldCost, squire.GoldCost);
        }

        [Fact]
        public void a_map_classs_own_value_is_checked()
        {
            var error = Assert.Throws<FieldRuleException>(() => new Giant());

            Assert.Equal("Giant.MaxLife is 600000; Hit Points Maximum (Base) (uhpm) allows 1 to 500000; [BeyondLimits] goes past it", error.Message);
        }

        [Fact]
        public void a_standard_value_outside_world_editors_limits_is_not_checked()
        {
            Assert.Equal("-25", Base("hphx", "uhpr"));

            var firebird = new Firebird();

            Assert.Equal(-25f, firebird.Default.HitPointRegen);
            Assert.Equal(new[] { "unam" }, DeclaredOf(firebird).Keys);
        }

        [Fact]
        public void the_same_value_put_by_a_map_class_is_checked()
        {
            var error = Assert.Throws<FieldRuleException>(() => new ColdFirebird());

            Assert.Equal("ColdFirebird.HitPointRegen is -25; Hit Points Regeneration Rate (uhpr) allows 0 to 99999; [BeyondLimits] goes past it", error.Message);
        }

        [Fact]
        public void the_same_value_put_past_the_limits_on_purpose_builds()
        {
            // The game's own Phoenix holds -25, so a negative there is part of the range [BeyondLimits] lifts (ruling R14).
            Assert.Equal(-25f, new WarmFirebird().Default.HitPointRegen);
        }

        [Fact]
        public void a_standard_class_that_cannot_be_made_by_itself_is_an_error_that_names_it()
        {
            var error = Assert.Throws<InvalidOperationException>(() => new FromUnmade().Default.MaxLife);

            Assert.StartsWith("Moonwell.Objects.Tests.Unmade, a standard class, could not be made by itself to count the values its constructor sets: ", error.Message);
        }

        /// <summary>
        /// Guards every rule [BeyondLimits] never lifts (no negative, a name, a choice): the game's own data must fit them, or a
        /// map could not write a standard value even on purpose. Each value of each standard class, under the base tables and
        /// every balance set, is checked by the build's own checks as a map class on it that lifts the property would put it.
        /// </summary>
        [Fact]
        public void every_standard_value_put_by_a_map_class_that_lifts_every_limit_is_allowed()
        {
            var parse = typeof(StandardValues).GetMethod("Parse", BindingFlags.Static | BindingFlags.NonPublic)!;
            var rulesType = typeof(RuleChecks).GetNestedType("Rules", BindingFlags.NonPublic)!;
            var check = typeof(RuleChecks).GetMethod("Check", BindingFlags.Static | BindingFlags.NonPublic)!;
            var rulesOf = new Dictionary<object, object>();
            var broken = new List<string>();
            var checkedValues = 0;
            foreach (var type in Objects.GetTypes().Where(type => type.GetCustomAttribute<StandardAttribute>(false) != null))
            {
                var id = type.GetCustomAttribute<StandardAttribute>(false)!.Id;
                var properties = FieldProperties(type);
                foreach (var (key, text) in AllValues.Value[id])
                {
                    var colon = key.IndexOf(':');
                    var fieldId = colon < 0 ? key : key.Substring(0, colon);
                    int? level = colon < 0 ? null : int.Parse(key.Substring(colon + 1));
                    object? rules;
                    Type element;
                    if (!properties.ContainsKey(fieldId))
                    {
                        // A hero's level is no field of its Fields: a hero starts at level 1.
                        Assert.True(fieldId == "ulev", $"{id} {key} has no property");
                        continue;
                    }
                    else
                    {
                        var (property, field) = properties[fieldId];
                        var generic = property.PropertyType.IsGenericType ? property.PropertyType.GetGenericTypeDefinition() : null;
                        if (generic == typeof(ObjectList<>) || generic == typeof(ObjectRef<>)
                            || (generic == typeof(Levels<>) && property.PropertyType.GetGenericArguments()[0].IsGenericType))
                        {
                            // A list's only rule is its count, which [BeyondLimits] lifts.
                            continue;
                        }

                        if (!rulesOf.TryGetValue(property, out rules))
                        {
                            // The rules as a class that lifts the property has them (lifted: true).
                            rulesOf[property] = rules = Activator.CreateInstance(rulesType, "Lifted", property, field, true)!;
                        }

                        element = generic == typeof(Levels<>) ? property.PropertyType.GetGenericArguments()[0] : property.PropertyType;
                    }

                    var value = parse.MakeGenericMethod(element).Invoke(null, new object?[] { text });
                    try
                    {
                        check.Invoke(null, new[] { rules, level, value, null, false });
                    }
                    catch (TargetInvocationException error) when (error.InnerException is FieldRuleException rule)
                    {
                        broken.Add($"{id} {key} \"{text}\": {rule.Message}");
                    }

                    checkedValues++;
                }
            }

            Assert.True(broken.Count == 0, broken.Count + " standard values break a rule [BeyondLimits] does not lift:\n" + string.Join("\n", broken.Take(40)));
            Assert.True(checkedValues > 100000, checkedValues + " values");
        }

        // The declared values of an object of a generated class, its kind base's internal Store.
        private static Declared FieldsOf(object made)
        {
            for (var type = made.GetType(); type != null; type = type.BaseType)
            {
                var property = type.GetProperty("Store", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (property != null)
                {
                    return (Declared)property.GetValue(made)!;
                }
            }

            throw new InvalidOperationException(made.GetType() + " has no Store");
        }

        // The Default of an object of a generated class: the Fields its most derived kind base or standard class gives.
        private static object DefaultOf(object made)
        {
            for (var type = made.GetType(); type != null; type = type.BaseType)
            {
                var property = type.GetProperty("Default", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (property != null)
                {
                    return property.GetValue(made)!;
                }
            }

            throw new InvalidOperationException(made.GetType() + " has no Default");
        }

        // The properties of a standard class's fields by id: those of the Fields classes nested in it and its bases, the most derived first.
        private static Dictionary<string, (PropertyInfo Property, FieldAttribute Field)> FieldProperties(Type type)
        {
            var properties = new Dictionary<string, (PropertyInfo Property, FieldAttribute Field)>(StringComparer.Ordinal);
            for (var chain = type; chain != null; chain = chain.BaseType)
            {
                var fields = chain.GetNestedType("Fields", BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (fields == null)
                {
                    continue;
                }

                foreach (var property in fields.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                {
                    if (property.GetCustomAttribute<FieldAttribute>(false) is { } field)
                    {
                        properties.TryAdd(field.Id, (property, field));
                    }
                }
            }

            return properties;
        }

        // The types of the fields of a standard class's kind by id, as its kind base's table says.
        private static IReadOnlyDictionary<string, Type> HeldTypes(Type type)
        {
            for (var chain = type; chain != null; chain = chain.BaseType)
            {
                if (chain.GetField("fieldTypes", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)?.GetValue(null) is IReadOnlyDictionary<string, Type> held)
                {
                    return held;
                }
            }

            throw new InvalidOperationException(type + " has no table of field types");
        }

        // Every value of every standard object, under the base tables and each balance set (a set's empty text is no value), by id.
        private static readonly Lazy<Dictionary<string, List<(string Key, string Text)>>> AllValues = new Lazy<Dictionary<string, List<(string Key, string Text)>>>(ReadAllValues);

        private static Dictionary<string, List<(string Key, string Text)>> ReadAllValues()
        {
            var all = new Dictionary<string, List<(string Key, string Text)>>(StringComparer.Ordinal);
            foreach (var kind in new[] { "unit", "item", "destructable", "doodad", "ability", "buff", "upgrade" })
            {
                using var stream = Objects.GetManifestResourceStream($"Moonwell.Objects.Values.{kind}.json")!;
                using var document = JsonDocument.Parse(stream);
                foreach (var entry in document.RootElement.GetProperty("objects").EnumerateObject())
                {
                    var values = new List<(string Key, string Text)>();
                    var sets = entry.Value.TryGetProperty("sets", out var found) ? found.EnumerateObject().Select(set => set.Value) : Enumerable.Empty<JsonElement>();
                    foreach (var group in new[] { entry.Value.GetProperty("values") }.Concat(sets))
                    {
                        foreach (var value in group.EnumerateObject())
                        {
                            var text = value.Value.GetString()!;
                            if (text.Length > 0)
                            {
                                values.Add((value.Name, text));
                            }
                        }
                    }

                    all[entry.Name] = values;
                }
            }

            return all;
        }

        [Fact]
        public void with_values_from_a_build_an_unset_field_reads_the_data_sets_value()
        {
            // A map on melee_v0: the Paladin's speed there is 270, the base tables' (which its constructor sets) 300.
            StandardValues.Read = (id, field, level) => id == "Hpal" && field == "umvs" ? "270" : id == "hfoo" && field == "uabi" ? "Adef" : null;

            Assert.Equal(270, new Squire().Default.Speed);
            Assert.Equal(270, new Moonwell.Objects.Human.Units.Paladin().Default.Speed);
            // The set has no value for the Paladin's hit points: the base tables' value is not used either.
            Assert.Equal(0, new Squire().Default.MaxLife);
            Assert.Equal(new object[] { typeof(Moonwell.Objects.Human.Abilities.Defend) }, new Sentinel().Default.Abilities.Entries);
            Assert.Equal(new object[] { typeof(Moonwell.Objects.Human.Abilities.Defend) }, new Sentinel().Default.Abilities.Standard);
            Assert.Empty(DeclaredOf(new Squire()));
        }

        [Fact]
        public void a_list_starts_as_the_constructors_list_and_a_change_to_it_is_the_map_classs()
        {
            var abilities = new Sentinel().Default.Abilities;

            Assert.Equal("Adef,Aihn", Base("hfoo", "uabi"));
            Assert.Equal(new object[] { typeof(Moonwell.Objects.Human.Abilities.Defend), typeof(Moonwell.Objects.Other.Abilities.UnitInventoryAihn) }, abilities.Entries);
            Assert.Equal(abilities.Entries, abilities.Standard);
            abilities.Remove<Moonwell.Objects.Human.Abilities.Defend>();
            Assert.Equal(2, new Sentinel().Default.Abilities.Count);
        }

        [Fact]
        public void levels_and_references_start_as_the_constructors()
        {
            var bolt = new PlainBolt();
            Assert.Equal(float.Parse(Base("AHtb", "Htb1:2"), System.Globalization.CultureInfo.InvariantCulture), bolt.Default.Damage[2]);
            Assert.Equal(Base("AHtb", "atp1:3"), bolt.Default.Tooltip[3]);

            Assert.True(new Talon().Default.DefaultActiveAbility.Is<Moonwell.Objects.NightElf.Abilities.FaerieFire>());
            Assert.Empty(DeclaredOf(new Talon()));
        }

        [Fact]
        public void every_standard_class_reads_each_base_value_as_the_net_side_reads_its_text()
        {
            var parse = typeof(StandardValues).GetMethod("Parse", BindingFlags.Static | BindingFlags.NonPublic)!;
            var checkedValues = 0;
            foreach (var type in Objects.GetTypes().Where(type => type.GetCustomAttribute<StandardAttribute>(false) != null))
            {
                var id = type.GetCustomAttribute<StandardAttribute>(false)!.Id;
                var made = Activator.CreateInstance(type)!;
                Assert.Empty(DeclaredOf(made));
                var properties = FieldProperties(type).ToDictionary(entry => entry.Key, entry => entry.Value.Property, StringComparer.Ordinal);
                var held = HeldTypes(type);
                var defaults = DefaultOf(made);
                foreach (var value in Values.Value[id].EnumerateObject())
                {
                    var colon = value.Name.IndexOf(':');
                    var field = colon < 0 ? value.Name : value.Name.Substring(0, colon);
                    var level = colon < 0 ? 0 : int.Parse(value.Name.Substring(colon + 1));
                    var text = value.Value.GetString()!;
                    var where = $"{type.FullName} ({id}) {value.Name}";
                    if (!properties.ContainsKey(field) || (made.GetType().GetProperty("Totals", BindingFlags.Instance | BindingFlags.NonPublic) != null && HeroTotals.Holds(field)))
                    {
                        // A hero's level has no property, and its most life, most mana and mana read a total: the base value is in the declared values.
                        var stored = typeof(Declared).GetMethod("Get")!.MakeGenericMethod(held[field]).Invoke(FieldsOf(made), new[] { made, field });
                        var expectedBase = parse.MakeGenericMethod(held[field]).Invoke(null, new object?[] { text });
                        Assert.True(Equals(expectedBase, stored), $"{where}: {stored}, not {expectedBase}");
                        checkedValues++;
                        continue;
                    }

                    var property = properties[field];
                    var read = property.GetValue(defaults);
                    var generic = property.PropertyType.IsGenericType ? property.PropertyType.GetGenericTypeDefinition() : null;
                    if (generic == typeof(ObjectList<>))
                    {
                        // The property reads level 1's list of a field with levels, each entry trimmed ("Aspo, Aspt").
                        if (level <= 1)
                        {
                            var entries = (IReadOnlyList<object>)property.PropertyType.GetProperty("Entries", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(read)!;
                            var ids = text.Split(',').Select(id => id.Trim()).Where(id => id.Length > 0);
                            Assert.True(ids.SequenceEqual(entries.Select(Id)), where);
                        }
                    }
                    else if (generic == typeof(ObjectRef<>))
                    {
                        if (level <= 1)
                        {
                            var entry = property.PropertyType.GetProperty("Entry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(read)!;
                            Assert.True(text == Id(entry), where);
                        }
                    }
                    else if (generic == typeof(Levels<>) && property.PropertyType.GetGenericArguments()[0].IsGenericType)
                    {
                        // A reference of each level: the constructor sets each level up to the ability's count.
                        if (Values.Value[id].TryGetProperty("alev", out var count) && level > int.Parse(count.GetString()!))
                        {
                            continue;
                        }

                        var one = property.PropertyType.GetProperty("Item")!.GetValue(read, new object[] { Math.Max(level, 1) })!;
                        var entry = one.GetType().GetProperty("Entry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(one)!;
                        Assert.True(text.Split(',')[0].Trim() == Id(entry), where);
                    }
                    else if (generic == typeof(Levels<>))
                    {
                        // The constructor sets an ability's levels up to its count; the values past it are the build's to read.
                        if (Values.Value[id].TryGetProperty("alev", out var count) && level > int.Parse(count.GetString()!))
                        {
                            continue;
                        }

                        var element = property.PropertyType.GetGenericArguments()[0];
                        var expected = parse.MakeGenericMethod(element).Invoke(null, new object?[] { text });
                        var one = property.PropertyType.GetProperty("Item")!.GetValue(read, new object[] { level });
                        Assert.True(Equals(expected, one), $"{where}: {one}, not {expected}");
                    }
                    else
                    {
                        var expected = parse.MakeGenericMethod(property.PropertyType).Invoke(null, new object?[] { text });
                        Assert.True(Equals(expected, read), $"{where}: {read}, not {expected}");
                    }

                    checkedValues++;
                }
            }

            Assert.True(checkedValues > 100000, checkedValues + " values");
        }

        // The id an entry of a list or a reference stands for: a class's standard id, or the id text of one with no class.
        private static string Id(object entry)
        {
            return entry is Type type ? type.GetCustomAttribute<StandardAttribute>(false)!.Id : (string)entry;
        }
    }

    /// <summary>The tests that set <see cref="StandardValues.Read"/> or <see cref="StandardValues.HeroBonus"/>, statics, or read a hero's totals or the defaults of types (ObjectTypes keeps them in tables that two threads must not change at once), run one after another.</summary>
    [CollectionDefinition(Name)]
    public class StandardValuesCollection
    {
        public const string Name = "StandardValues";
    }
}
