using System.Diagnostics;
using System.Globalization;
using System.Reflection;

namespace Moonwell.Build
{
    // Compares the values a declared class put on its fields with the standard object at the root of its base chain,
    // and keeps the ones that differ.
    internal sealed class ChangedFields
    {
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string FieldAttributeName = "Moonwell.Objects.FieldAttribute";
        private const string LimitsAttributeName = "Moonwell.Objects.LimitsAttribute";
        private const string BeyondLimitsAttributeName = "Moonwell.Objects.BeyondLimitsAttribute";

        private readonly StandardData standard;
        private readonly string? set;
        private readonly MapProject project;
        private readonly IReadOnlyDictionary<string, string> classNames;
        private readonly HeroBonus bonus;

        /// <param name="standard">The standard values.</param>
        /// <param name="set">The tables the unset fields read (<see cref="GameData.ValueSet"/>); null for the base tables.</param>
        /// <param name="project">The map project; lines in messages are relative to its folder.</param>
        /// <param name="classNames">The full class name of each standard id that has a standard class.</param>
        /// <param name="bonus">What a point of a hero's strength and intelligence adds, by the map's gameplay constants.</param>
        public ChangedFields(StandardData standard, string? set, MapProject project, IReadOnlyDictionary<string, string> classNames, HeroBonus bonus)
        {
            this.standard = standard;
            this.set = set;
            this.project = project;
            this.classNames = classNames;
            this.bonus = bonus;
        }

        /// <summary>
        /// A hero's puts with the totals its class put by their live names (<c>MaxLife = 800</c>) made base fields: the total less
        /// what the hero's attribute adds to it (strength to most life, intelligence to most and starting mana), the attribute the
        /// class leaves the hero with, so that the hero starts with the total. A field with no total put keeps its base, and follows
        /// the attribute.
        /// </summary>
        /// <param name="type">The declared class, whose chain carries the fields' rules.</param>
        /// <param name="root">The id of the standard object at the root of the class's base chain.</param>
        /// <param name="declared">The values the class put, by field id.</param>
        /// <param name="totals">The totals the class put, by field id.</param>
        /// <param name="putAt">Where each total was put, a <see cref="StackTrace"/>.</param>
        /// <exception cref="BuildException">A base is outside its field's limits; the message has the line the total was put on.</exception>
        public IReadOnlyDictionary<string, object?> WithBases(Type type, string root, IReadOnlyDictionary<string, object?> declared, IReadOnlyDictionary<string, object?> totals, IReadOnlyDictionary<string, object?> putAt)
        {
            if (totals.Count == 0)
            {
                return declared;
            }

            var merged = new Dictionary<string, object?>(declared, StringComparer.Ordinal);
            foreach (var entry in totals.OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                var field = entry.Key;
                var total = (int)entry.Value!;
                var attribute = HeroBonus.AttributeOf(field)!;
                var points = declared.TryGetValue(attribute, out var put) && put is int number ? number : StandardWhole(root, attribute);
                var given = points * bonus.PerPoint(field);

                // The smallest base that the game's whole-number total (HeroBonus.Total) brings to the total put.
                var value = (int)Math.Ceiling(total - (double)given);
                CheckBase(type, field, total, value, points, given, putAt.GetValueOrDefault(field) as StackTrace);
                merged[field] = value;
            }

            return merged;
        }

        /// <summary>Gives the values that differ from the standard object, and adds the classes its lists and references hold to <paramref name="references"/>.</summary>
        /// <param name="className">The declared class, for messages.</param>
        /// <param name="kind">The object's kind.</param>
        /// <param name="root">The id of the standard object at the root of the class's base chain.</param>
        /// <param name="declared">The values the class put, by field id.</param>
        /// <param name="references">Where the classes of changed lists and references are added.</param>
        public SortedDictionary<string, object?> Compute(string className, string kind, string root, IReadOnlyDictionary<string, object?> declared, ISet<string> references)
        {
            var fields = new Dictionary<string, StandardData.ObjectField>(StringComparer.Ordinal);
            foreach (var field in standard.Fields(kind))
            {
                fields[field.Id] = field;
            }

            var levels = LevelCount(kind, root, declared);
            var standardLevels = StandardLevelCount(kind, root);
            var changed = new SortedDictionary<string, object?>(StringComparer.Ordinal);

            // A whole field first; a level put by itself afterwards, so that it wins over the whole field's.
            foreach (var entry in declared)
            {
                if (!entry.Key.Contains(':') && entry.Value != null)
                {
                    Whole(className, Known(className, kind, fields, entry.Key), entry.Value, root, levels, standardLevels, changed, references);
                }
            }

            // A level past the standard object's level count is written whatever its value: the game's own value there is
            // not what the standard data says for every ability (it keeps level 4's past the 4th, game-facts 10-19).
            foreach (var entry in declared)
            {
                var colon = entry.Key.LastIndexOf(':');
                if (colon >= 0)
                {
                    var field = Known(className, kind, fields, entry.Key.Substring(0, colon));
                    var level = int.Parse(entry.Key.Substring(colon + 1), CultureInfo.InvariantCulture);
                    if (level <= standardLevels && Same(field, entry.Value, root, level))
                    {
                        changed.Remove(entry.Key);
                    }
                    else
                    {
                        changed[entry.Key] = Plain(entry.Value);
                    }
                }
            }

            CheckReadByGame(className, kind, root, changed);
            return changed;
        }

        /// <summary>
        /// Checks each value the class changed as the packing of the object files would write it, so that a value the files cannot hold
        /// fails here, in the first step, naming the class and the property: a number that is none, a choice that is none of its values,
        /// a text with a NUL or half of a surrogate pair, and a comma in a buff's extended tooltip (<c>fube</c>), which the game
        /// shows only up to. A class and its property are named as <c>Arthas.TooltipExtended</c>; a field no property of the class's
        /// kind has (a raw put by id) is named by its id.
        /// </summary>
        /// <param name="type">The declared class, whose kind base's fields name the properties.</param>
        /// <param name="className">The declared class, for messages.</param>
        /// <param name="kind">The object's kind.</param>
        /// <param name="changed">The values that differ from the standard object, as <see cref="Compute"/> gives them.</param>
        /// <exception cref="BuildException">A value cannot be written to the object file, or is one the game would show wrongly.</exception>
        public void CheckStored(Type type, string className, string kind, IReadOnlyDictionary<string, object?> changed)
        {
            var fields = new Dictionary<string, StandardData.ObjectField>(StringComparer.Ordinal);
            foreach (var field in standard.Fields(kind))
            {
                fields[field.Id] = field;
            }

            var properties = Declarations.KindBaseOf(type)?.GetNestedType("Fields", BindingFlags.Public)?.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            foreach (var key in changed.Keys)
            {
                var value = changed[key];
                var colon = key.IndexOf(':');
                var id = colon < 0 ? key : key.Substring(0, colon);
                if (value == null || !fields.TryGetValue(id, out var field))
                {
                    continue;
                }

                var property = properties?.FirstOrDefault(one => one.GetCustomAttributesData().Any(data => data.AttributeType.FullName == FieldAttributeName && (string?)data.ConstructorArguments[0].Value == id))?.Name;
                var owner = property == null ? className : className + "." + property;

                // The ids of lists and references are given by the build later; here a name stands for its own id.
                var (_, stored) = StoredValues.Of(owner, field, value, name => name);
                if (stored is not string text)
                {
                    continue;
                }

                if (kind == "buff" && id == "fube" && text.Contains(','))
                {
                    throw new BuildException($"{owner}: fube (the extended tooltip) holds a comma, and the game shows a buff's extended tooltip only up to its first comma; a placeholder such as <A000,Dur1> holds one too; write \u201A (U+201A) for a comma, which the game shows as one");
                }

                // An object file stores a text NUL-terminated as UTF-8: no NUL, no half of a surrogate pair.
                if (text.Contains('\0'))
                {
                    throw new BuildException($"{owner}: {id} holds a NUL character, which an object file cannot store");
                }

                for (var i = 0; i < text.Length; i++)
                {
                    if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        i++;
                    }
                    else if (char.IsSurrogate(text[i]))
                    {
                        throw new BuildException($"{owner}: {id} holds text that is not valid Unicode (half of a surrogate pair)");
                    }
                }
            }
        }

        // A field the class put must be one of its kind's: a raw put of an id the metadata does not have is an error naming it.
        private static StandardData.ObjectField Known(string className, string kind, IReadOnlyDictionary<string, StandardData.ObjectField> fields, string id)
        {
            return fields.TryGetValue(id, out var field)
                ? field
                : throw new BuildException($"{className}: {id} is not a field of any {kind} (the game's metadata has no such field); check the field's id");
        }

        // shortcut: only Cac1 on ADCa is seen (3.0.1.24371, 12-04): the game takes a field from the map's ability data only on an
        // ability whose base id the metadata lists, and Cac1 lists ACac (and AIcd), not ADCa, which has the code of ACac. The other
        // fields listed by the id of another ability of the base's code (Ear2 to Ear4 on ADCa, 374 in all) are unseen, so they stay
        // writable; revisit when the game shows one of them ignored too, or taken.
        private static readonly IReadOnlyDictionary<(string Base, string Field), string> IgnoredByGame = new Dictionary<(string, string), string>
        {
            [("ADCa", "Cac1")] = "ACac",
        };

        // A value put on a field the game ignores on this base is an error: the build would write it and the game would not read it.
        private static void CheckReadByGame(string className, string kind, string root, SortedDictionary<string, object?> changed)
        {
            if (kind != "ability")
            {
                return;
            }

            foreach (var key in changed.Keys)
            {
                var colon = key.IndexOf(':');
                var id = colon < 0 ? key : key.Substring(0, colon);
                if (IgnoredByGame.TryGetValue((root, id), out var listed))
                {
                    throw new BuildException($"{className}: {id} is read only on {listed}; an ability based on {root} ignores it (seen in the game, 3.0.1.24371): base the ability on {listed} to set it");
                }
            }
        }

        // The field that holds the number of levels of an object of a kind; empty for a kind without levels.
        internal static string FieldOfLevelCount(string kind)
        {
            switch (kind)
            {
                case "ability":
                    return "alev";
                case "upgrade":
                    return "glvl";
                case "doodad":
                    return "dvar";
                default:
                    return string.Empty;
            }
        }

        // A base outside its field's limits ([Limits] on the property of the kind base's Fields, lifted by [BeyondLimits] of its name):
        // the total and what the attribute gives are named, with the totals the limits allow.
        private void CheckBase(Type type, string field, int total, int value, int points, float given, StackTrace? putAt)
        {
            var property = Declarations.KindBaseOf(type)?.GetNestedType("Fields", BindingFlags.Public)?.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .FirstOrDefault(one => one.GetCustomAttributesData().Any(data => data.AttributeType.FullName == FieldAttributeName && (string?)data.ConstructorArguments[0].Value == field));
            var rule = property?.GetCustomAttributesData().FirstOrDefault(data => data.AttributeType.FullName == LimitsAttributeName);
            if (property == null || rule == null)
            {
                return;
            }

            var member = property.Name;
            if (Lifted(type, member))
            {
                return;
            }

            var min = (double)rule.ConstructorArguments[0].Value!;
            var max = (double)rule.ConstructorArguments[1].Value!;
            var attribute = HeroBonus.AttributeOf(field) == "ustr" ? "strength" : "intelligence";
            var shown = given.ToString("R", CultureInfo.InvariantCulture);
            string? problem = null;
            if (value < min)
            {
                var least = (int)Math.Floor(min - 1 + given) + 1;
                problem = $"its {points} {attribute} already give {shown} ({least} at least)";
            }
            else if (value > max)
            {
                var most = (int)Math.Floor(max + given);
                problem = $"its {points} {attribute} give {shown} ({most} at most)";
            }

            if (problem != null)
            {
                var place = putAt == null ? null : MapClasses.FirstLineInProject(putAt, project);
                throw new BuildException($"{(place == null ? string.Empty : place + ": ")}{RuleName(type)}.{member} is {total}; {problem}");
            }
        }

        // Whether [BeyondLimits] on the class or a base names the member.
        private static bool Lifted(Type type, string member)
        {
            for (var parent = type; parent != null; parent = parent.BaseType)
            {
                foreach (var data in parent.GetCustomAttributesData())
                {
                    if (data.AttributeType.FullName == BeyondLimitsAttributeName
                        && data.ConstructorArguments.Count == 1
                        && data.ConstructorArguments[0].Value is IReadOnlyCollection<CustomAttributeTypedArgument> names
                        && names.Any(name => (string?)name.Value == member))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The class's name as its rules' errors name it, without its namespace (RuleChecks in Moonwell.Objects): Champion, Heroes.Champion for a nested class.
        private static string RuleName(Type type)
        {
            var name = type.Name;
            for (var outer = type.DeclaringType; outer != null; outer = outer.DeclaringType)
            {
                name = outer.Name + "." + name;
            }

            return name;
        }

        // A whole-number field of the standard object, as the build reads it; 0 when it has none.
        private int StandardWhole(string root, string field)
        {
            return int.TryParse(standard.Value(root, field, 0, set), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : 0;
        }

        // The number of levels the object has: what the class put, else the standard object's. Doodads count their variations.
        private int LevelCount(string kind, string root, IReadOnlyDictionary<string, object?> declared)
        {
            var field = FieldOfLevelCount(kind);
            if (field.Length > 0 && declared.TryGetValue(field, out var put) && put is int count)
            {
                return count;
            }

            return StandardLevelCount(kind, root);
        }

        /// <summary>The number of levels an object has: the count a class put, else the standard object's.</summary>
        internal int LevelsOf(string kind, string root, IReadOnlyDictionary<string, object?> declared)
        {
            return LevelCount(kind, root, declared);
        }

        // The number of levels the standard object has; 0 for a kind without levels, or none given.
        private int StandardLevelCount(string kind, string root)
        {
            var field = FieldOfLevelCount(kind);
            return field.Length > 0 && int.TryParse(standard.Value(root, field, 0, set), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) ? count : 0;
        }

        private void Whole(string className, StandardData.ObjectField field, object value, string root, int levels, int standardLevels, SortedDictionary<string, object?> changed, ISet<string> references)
        {
            var type = value.GetType();
            var generic = type.IsGenericType ? type.GetGenericTypeDefinition().FullName : null;
            switch (generic)
            {
                case "Moonwell.Objects.Levels`1" when type.GetGenericArguments()[0].IsGenericType
                    && type.GetGenericArguments()[0].GetGenericTypeDefinition().FullName == "Moonwell.Objects.ObjectRef`1":
                    WholeReferenceLevels(className, field, value, type, root, levels, changed, references);
                    break;
                case "Moonwell.Objects.Levels`1":
                    WholeLevels(className, field, value, type, root, levels, standardLevels, changed);
                    break;
                case "Moonwell.Objects.ObjectList`1":
                    WholeList(
                        className,
                        field,
                        (IReadOnlyList<object>)type.GetProperty("Entries", Internal)!.GetValue(value)!,
                        (IReadOnlyList<object>)type.GetProperty("Standard", Internal)!.GetValue(value)!,
                        (IReadOnlyList<object[]>)type.GetProperty("Changes", Internal)!.GetValue(value)!,
                        (IReadOnlyDictionary<int, IReadOnlyList<object[]>>)type.GetProperty("LevelChanges", Internal)!.GetValue(value)!,
                        root,
                        levels,
                        changed,
                        references);
                    break;
                case "Moonwell.Objects.ObjectRef`1":
                    WholeReference(field, type.GetProperty("Entry", Internal)!.GetValue(value), root, levels, changed, references);
                    break;
                default:
                    var typed = InFieldsType(field, value);
                    if (!Same(field, typed, root, 0))
                    {
                        changed[field.Id] = Plain(typed);
                    }

                    break;
            }
        }

        // A field with a value for each level is written with every level when any one differs, or when it has a level past
        // the standard object's level count (see Compute).
        private void WholeLevels(string className, StandardData.ObjectField field, object value, Type type, string root, int levels, int standardLevels, SortedDictionary<string, object?> changed)
        {
            try
            {
                type.GetMethod("Resolve", Internal)!.Invoke(value, new object[] { levels });
            }
            catch (TargetInvocationException wrapped) when (wrapped.InnerException != null)
            {
                // A formula that throws or calls the game fails the way a constructor does.
                throw MapClasses.ConstructionError(wrapped.InnerException, className, project);
            }

            var values = (Array)type.GetProperty("Values", Internal)!.GetValue(value)!;
            if (levels > 0 && values.Length != levels)
            {
                // Levels(5f) on an object of 3 levels would change level 1 only; Cooldown = 5f is one value for every level.
                throw new BuildException(
                    $"{className}: {field.Id} is given {Count(values.Length, "level value")}, and the object has {Count(levels, "level")}: "
                    + "give one value for each level, or a single value (not in Levels) for every level");
            }

            var differs = false;
            for (var i = 0; i < values.Length; i++)
            {
                differs |= i + 1 > standardLevels || !Same(field, values.GetValue(i), root, i + 1);
            }

            if (differs)
            {
                for (var i = 0; i < values.Length; i++)
                {
                    changed[Key(field.Id, i + 1)] = Plain(values.GetValue(i));
                }
            }
        }

        // The list as the constructor left it. A list the constructor did not change is not written. A field with levels has
        // a list for each level: what the constructor did to its list (added, removed, replaced, set) is done again to each
        // level's own standard list (decision 72), and every level is written when any one differs from its standard list.
        private void WholeList(string className, StandardData.ObjectField field, IReadOnlyList<object> entries, IReadOnlyList<object> started, IReadOnlyList<object[]> changes, IReadOnlyDictionary<int, IReadOnlyList<object[]>> levelChanges, string root, int levels, SortedDictionary<string, object?> changed, ISet<string> references)
        {
            var classes = new HashSet<string>(classNames.Values, StringComparer.Ordinal);
            foreach (var entry in entries.Concat(changes.Concat(levelChanges.Values.SelectMany(one => one)).SelectMany(change => change.Skip(1))))
            {
                if (entry is Type type)
                {
                    classes.Add(MapClasses.Describe(type));
                }
            }

            if (!field.PerLevel && levelChanges.Count > 0)
            {
                throw new BuildException($"{className}: {field.Id} has no list for each level, so At({levelChanges.Keys.First()}) has no level to change; change the list itself");
            }

            if (!field.PerLevel)
            {
                var final = entries.Select(NameOf).ToArray();
                if (final.SequenceEqual(started.Select(NameOf)) || final.SequenceEqual(NamesOf(standard.Value(root, field.Id, 0, set))))
                {
                    return;
                }

                changed[field.Id] = final;
                AddReferences(final, classes, references);
                return;
            }

            var lists = new List<string[]>();
            var differs = false;
            for (var level = 1; level <= levels; level++)
            {
                var standardList = NamesOf(standard.Value(root, field.Id, level, set));
                var list = Replayed(standardList, levelChanges.TryGetValue(level, out var own) ? changes.Concat(own).ToList() : changes);
                differs |= !list.SequenceEqual(standardList);
                lists.Add(list.ToArray());
            }

            if (!differs)
            {
                return;
            }

            for (var level = 1; level <= levels; level++)
            {
                changed[Key(field.Id, level)] = lists[level - 1];
                AddReferences(lists[level - 1], classes, references);
            }
        }

        // A list's changes done again on another list, as ObjectList does them: add at the end unless there (append: always), remove the first,
        // set the whole list, replace in the old one's place (or only take the old one out when the new one is there).
        private static List<string> Replayed(IReadOnlyList<string> start, IReadOnlyList<object[]> changes)
        {
            var list = new List<string>(start);
            foreach (var change in changes)
            {
                var names = change.Skip(1).Select(NameOf).ToList();
                switch ((string)change[0])
                {
                    case "add":
                        if (!list.Contains(names[0]))
                        {
                            list.Add(names[0]);
                        }

                        break;
                    case "append":
                        list.Add(names[0]);
                        break;
                    case "remove":
                        list.Remove(names[0]);
                        break;
                    case "set":
                        list.Clear();
                        foreach (var name in names)
                        {
                            if (!list.Contains(name))
                            {
                                list.Add(name);
                            }
                        }

                        break;
                    case "replace":
                        var at = list.IndexOf(names[0]);
                        if (at >= 0 && list.Contains(names[1]))
                        {
                            list.RemoveAt(at);
                        }
                        else if (at >= 0)
                        {
                            list[at] = names[1];
                        }

                        break;
                    default:
                        throw new InvalidOperationException($"an object list holds a change the build does not know: {change[0]}");
                }
            }

            return list;
        }

        // The class names of a written list are the classes it references; an id with no class is not one.
        private static void AddReferences(IEnumerable<string> names, HashSet<string> classes, ISet<string> references)
        {
            foreach (var name in names)
            {
                if (classes.Contains(name))
                {
                    references.Add(name);
                }
            }
        }

        // A reference of each level (SummonedUnitType[2].Set<Boss>()): a level whose class differs from the standard object's at
        // that level is written by itself, and the others keep the standard object's.
        private void WholeReferenceLevels(string className, StandardData.ObjectField field, object value, Type type, string root, int levels, SortedDictionary<string, object?> changed, ISet<string> references)
        {
            try
            {
                type.GetMethod("Resolve", Internal)!.Invoke(value, new object[] { levels });
            }
            catch (TargetInvocationException wrapped) when (wrapped.InnerException != null)
            {
                throw MapClasses.ConstructionError(wrapped.InnerException, className, project);
            }

            var refs = (Array)type.GetProperty("Values", Internal)!.GetValue(value)!;
            for (var i = 0; i < refs.Length; i++)
            {
                var reference = refs.GetValue(i)!;
                var target = reference.GetType().GetProperty("Entry", Internal)!.GetValue(reference);
                if (target == null)
                {
                    continue;
                }

                var name = NameOf(target);
                var names = NamesOf(standard.Value(root, field.Id, i + 1, set));
                if (SameReference(names, name))
                {
                    continue;
                }

                changed[Key(field.Id, i + 1)] = name;
                if (target is Type)
                {
                    references.Add(name);
                }
            }
        }

        // The reference's entry: a class, the id of an object with no class, or "" for a reference cleared to none.
        private void WholeReference(StandardData.ObjectField field, object? target, string root, int levels, SortedDictionary<string, object?> changed, ISet<string> references)
        {
            if (target == null)
            {
                return;
            }

            var name = NameOf(target);
            var levelKeys = field.PerLevel ? levels : 0;
            var differs = false;
            for (var level = field.PerLevel ? 1 : 0; level <= levelKeys; level++)
            {
                var names = NamesOf(standard.Value(root, field.Id, level, set));
                differs |= !SameReference(names, name);
            }

            if (!differs)
            {
                return;
            }

            for (var level = field.PerLevel ? 1 : 0; level <= levelKeys; level++)
            {
                changed[field.PerLevel ? Key(field.Id, level) : field.Id] = name;
            }

            if (target is Type)
            {
                references.Add(name);
            }
        }

        // Whether the standard object's names are what a reference of this name holds: one name, or none for a cleared reference.
        private static bool SameReference(IReadOnlyList<string> names, string name)
        {
            return name.Length == 0 ? names.Count == 0 : names.Count == 1 && names[0] == name;
        }

        // The class names of a standard list's ids, each trimmed and an empty one left out (the Hydra's abilities are
        // "Aspo, Aspt"); an id with no standard class stays as it is.
        private List<string> NamesOf(string? text)
        {
            var names = new List<string>();
            if (!string.IsNullOrEmpty(text))
            {
                foreach (var part in text.Split(','))
                {
                    var id = part.Trim();
                    if (id.Length > 0)
                    {
                        names.Add(classNames.TryGetValue(id, out var name) ? name : id);
                    }
                }
            }

            return names;
        }

        // A class's full name, or the id of a standard object that has no class.
        private static string NameOf(object entry)
        {
            return entry is Type type ? MapClasses.Describe(type) : (string)entry;
        }

        private static string Key(string field, int level)
        {
            return field + ":" + level.ToString(CultureInfo.InvariantCulture);
        }

        // "1 level", "3 levels".
        private static string Count(int count, string noun)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " " + noun + (count == 1 ? string.Empty : "s");
        }

        // A declared value as the build keeps it: a choice's enum value as its number, the enum's type being the map's.
        private static object? Plain(object? value)
        {
            return value is Enum choice ? Convert.ToInt32(choice, CultureInfo.InvariantCulture) : value;
        }

        // A value in the type its field holds: a float put into a whole-number field truncated, as the live setters do (the
        // kind base's Declare does it already), and a whole number put into a float field widened.
        private static object InFieldsType(StandardData.ObjectField field, object value)
        {
            if (field.Choice != null)
            {
                return value;
            }

            switch (field.Type)
            {
                case "int" when value is float real:
                    return (int)real;
                case "float" when value is int number:
                    return (float)number;
                default:
                    return value;
            }
        }

        // Whether a value is what the game reads for the standard object, so that writing it changes nothing: the standard
        // text's value, with these exceptions. A standard value that is empty (the data leaves it out, or the map's set has no
        // column for it) reads as the type's empty: 0, false, no text, no list. A choice is none of those, so it is never the
        // same as an empty value: the game reads an empty weapon type as none, not as the first one (Normal). A value the
        // standard object reads differently in another graphics mode (an icon that is another file in Classic) is not the
        // same either, in the set's tables: the text here is the Definitive Edition's.
        private bool Same(StandardData.ObjectField field, object? value, string root, int level)
        {
            var text = standard.Value(root, field.Id, level, set);
            if (standard.DiffersByMode(root, field.Id, level, set))
            {
                return false;
            }

            if (field.Choice != null)
            {
                // A text put by a raw Set: the empty one is its own value, which no member says and the standard's empty is not known to be
                // the same as, so it is always written.
                if (value is string given && given.Length == 0 && !field.Choice.Flags && field.Choice.ExactNumber(given) is null)
                {
                    return false;
                }

                if (string.IsNullOrEmpty(text) && !field.Choice.Flags)
                {
                    // An empty value is the choice's None where it has one, and no member's otherwise.
                    var none = field.Choice.Members.FirstOrDefault(member => member.Text.Length == 0);
                    return none != null && Convert.ToInt32(value, CultureInfo.InvariantCulture) == none.Number;
                }

                return Convert.ToInt32(value, CultureInfo.InvariantCulture) == field.Choice.Number(text);
            }

            if (text != null && text.Length == 0)
            {
                text = null;
            }

            switch (field.Type)
            {
                case "int":
                    var number = (int)value!;
                    return text == null ? number == 0 : int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var standardNumber) && standardNumber == number;
                case "float":
                    var real = (float)value!;
                    return text == null ? real == 0f : float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var standardReal) && standardReal == real;
                case "bool":
                    return (bool)value! == (text == "1");
                default:
                    return ((string?)value ?? string.Empty) == (text ?? string.Empty);
            }
        }
    }
}
