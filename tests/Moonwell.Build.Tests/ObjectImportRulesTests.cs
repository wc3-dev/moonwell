using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Moonwell.MapFiles;
using Moonwell.Objects;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// <c>moonwell import</c> keeps an object in the object files when its class would not build, so what it refuses has to be
    /// what the build refuses (<c>RuleChecks</c> in Moonwell.Objects, which runs when a declared class puts a value). The two read
    /// the same attributes of the standard classes (<c>[Limits]</c>, <c>[NonNegative]</c>, <c>[Required]</c>, <c>[MaxLength]</c>,
    /// <c>[MaxEntries]</c>, <c>[ListedValues]</c>, <c>[NumberList]</c>, a flags enum, a <c>[SharedField]</c>'s own limits) with
    /// code of their own. Here each kind of field found in Moonwell.Objects by reflection is given values just inside and just
    /// outside what its rules allow, and the import's verdict is held to the build's for each, with and without
    /// <c>[BeyondLimits]</c> on the class.
    /// </summary>
    public sealed class ObjectImportRulesTests
    {
        private static readonly Assembly Objects = typeof(FieldAttribute).Assembly;

        private static readonly IReadOnlyDictionary<uint, string> NoTexts = new Dictionary<uint, string>();

        private static readonly ModuleBuilder LiftedModule = AssemblyBuilder
            .DefineDynamicAssembly(new AssemblyName("ObjectImportRulesTests.Lifted"), AssemblyBuilderAccess.Run)
            .DefineDynamicModule("ObjectImportRulesTests.Lifted");

        private static int liftedCount;

        /// <summary>
        /// A standard class with a field, one of each distinct kind of field: what it holds, and the rules its attributes give.
        /// <see cref="Lifted"/> is a class of it with [BeyondLimits] on the field's property.
        /// </summary>
        private sealed record Sample(string Name, Type Class, string Id, ObjectImport.Field Field, Type Element, Type Lifted)
        {
            public bool Levelled => Field.Held != Element;

            public string Kind => Field.Held.IsGenericType && Field.Held.GetGenericTypeDefinition().Name.StartsWith("ObjectList", StringComparison.Ordinal) ? "list"
                : Element == typeof(string) ? "text"
                : Element.IsEnum ? (Element.IsDefined(typeof(FlagsAttribute), false) ? "flags" : "choice")
                : Element == typeof(float) ? "float"
                : Element == typeof(int) ? "int"
                : "other";
        }

        /// <summary>A value to put: as the object file has it for the import, as the declared class puts it for the build.</summary>
        private sealed record Value(string Name, FieldValue Given, object? Put);

        [Fact]
        public void import_reads_the_rule_attributes_the_build_enforces()
        {
            var types = new List<Type>();
            var shared = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var method in RuleChecksMethods())
            {
                foreach (var member in Referenced(method))
                {
                    if (member is Type type)
                    {
                        types.Add(type);
                    }
                    else if (member is MethodInfo { IsGenericMethod: true } generic)
                    {
                        types.AddRange(generic.GetGenericArguments());
                    }
                    else if (member is MethodInfo { Name: var name } call && call.DeclaringType == typeof(SharedFieldAttribute) && name.StartsWith("get_", StringComparison.Ordinal))
                    {
                        shared.Add(name.Substring(4));
                    }
                }
            }

            // Which attributes of the field's property it reads, besides [Field] itself and the class's [SharedField] and [BeyondLimits].
            var enforced = types
                .Where(type => typeof(Attribute).IsAssignableFrom(type) && type != typeof(FieldAttribute) && type != typeof(SharedFieldAttribute) && type != typeof(BeyondLimitsAttribute))
                .Select(type => type.Name.Substring(0, type.Name.Length - "Attribute".Length))
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
            shared.ExceptWith(new[] { nameof(SharedFieldAttribute.Id), nameof(SharedFieldAttribute.Member), nameof(SharedFieldAttribute.Label), nameof(SharedFieldAttribute.Holds) });

            // A scan that finds nothing would hold anything to anything.
            Assert.True(enforced.Count >= 7 && shared.Count >= 4, "found only " + string.Join(", ", enforced) + " and " + string.Join(", ", shared));
            Assert.Equal(enforced, ObjectImport.RuleAttributes.OrderBy(name => name, StringComparer.Ordinal).ToList());
            Assert.Equal(shared.ToList(), ObjectImport.SharedRuleMembers.OrderBy(name => name, StringComparer.Ordinal).ToList());

            // A rule attribute for a field's property that the build does not read would be a rule nobody enforces yet.
            var onProperties = Objects.GetTypes()
                .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Where(property => property.IsDefined(typeof(FieldAttribute), false))
                .SelectMany(property => property.GetCustomAttributes(false).Select(attribute => attribute.GetType().Name))
                .Where(name => name != nameof(FieldAttribute))
                .Select(name => name.Substring(0, name.Length - "Attribute".Length))
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal);
            Assert.All(onProperties, name => Assert.Contains(name, enforced));
            var forProperties = Objects.GetTypes()
                .Where(type => typeof(Attribute).IsAssignableFrom(type) && type.IsPublic && type != typeof(FieldAttribute))
                .Where(type => type.GetCustomAttribute<AttributeUsageAttribute>() is { } usage && usage.ValidOn.HasFlag(AttributeTargets.Property))
                .Select(type => type.Name.Substring(0, type.Name.Length - "Attribute".Length))
                .OrderBy(name => name, StringComparer.Ordinal);
            Assert.All(forProperties, name => Assert.Contains(name, enforced));
        }

        [Fact]
        public void the_fields_found_cover_each_kind_of_rule()
        {
            var samples = Samples();

            // The test is only as good as what it finds: a rule no field carries any more is no test of it.
            Assert.Contains(samples, sample => sample.Kind == "int" && sample.Field.Rules.Min > double.NegativeInfinity && sample.Field.Rules.Max < double.PositiveInfinity);
            Assert.Contains(samples, sample => sample.Kind == "float" && sample.Field.Rules.Min > double.NegativeInfinity);
            Assert.Contains(samples, sample => sample.Field.Rules.NonNegative);
            Assert.Contains(samples, sample => sample.Field.Rules.Required);
            Assert.Contains(samples, sample => sample.Kind == "text" && sample.Field.Rules.MaxLength != null);
            Assert.Contains(samples, sample => sample.Kind == "text" && sample.Field.Rules.MaxEntries != null);
            Assert.Contains(samples, sample => sample.Kind == "list" && sample.Field.Rules.MaxEntries != null);
            Assert.Contains(samples, sample => sample.Field.Rules.Listed != null);
            Assert.Contains(samples, sample => sample.Field.Rules.NumberList);
            Assert.Contains(samples, sample => sample.Kind == "flags");
            Assert.Contains(samples, sample => sample.Kind == "choice");
            Assert.Contains(samples, sample => sample.Levelled);
        }

        [Fact]
        public void import_refuses_the_values_the_build_refuses()
        {
            var standards = new ObjectImport.Standards(Objects);
            var problems = new List<string>();
            var seen = new HashSet<string>();
            var checkedValues = 0;
            foreach (var sample in Samples())
            {
                foreach (var value in sample.Kind == "list" ? new Value[0] : ValuesOf(sample))
                {
                    checkedValues++;
                    seen.Add(Verdicts(sample, value, standards, problems));
                }

                if (sample.Kind == "list")
                {
                    foreach (var count in new[] { 1, sample.Field.Rules.MaxEntries!.Value, sample.Field.Rules.MaxEntries!.Value + 1 })
                    {
                        checkedValues++;
                        seen.Add(ListVerdicts(sample, count, standards, problems));
                    }
                }
            }

            Assert.True(problems.Count == 0, "import and the build disagree on " + problems.Count + " of " + checkedValues + " values:\n" + string.Join("\n", problems.Take(40)));

            // Both outcomes happened for each kind of rule, or a rule that never refused would pass as agreeing.
            foreach (var kind in new[] { "int", "float", "text", "list", "flags", "choice" })
            {
                Assert.Contains(kind + " taken", seen);
            }

            // A number is refused under [BeyondLimits] by nothing since a negative is lifted too, so only the others are.
            foreach (var kind in new[] { "text", "flags", "choice" })
            {
                Assert.Contains(kind + " refused", seen);
            }

            Assert.Contains("lifted by [BeyondLimits]", seen);
        }

        /// <summary>Puts a value in both ways and compares the verdicts; returns what happened, for the coverage check.</summary>
        private static string Verdicts(Sample sample, Value value, ObjectImport.Standards standards, List<string> problems)
        {
            var lifts = false;
            var literal = ObjectImport.Literal(sample.Element, value.Given, NoTexts, standards);
            var refused = ObjectImport.Refusal(sample.Field, sample.Element, value.Given, NoTexts, standards, ref lifts);

            // An object whose value no literal can say stays in the files, as one that is refused does.
            var keeps = literal == null || refused != null;
            var level = sample.Levelled ? 1 : (int?)null;
            var plain = Put(sample.Class, sample.Id, level, value.Put);
            var beyond = Put(sample.Lifted, sample.Id, level, value.Put);
            var what = sample.Name + " = " + value.Name;

            if ((beyond != null) != keeps)
            {
                problems.Add(what + ": with [BeyondLimits] the build " + (beyond == null ? "takes it" : "refuses it: " + beyond.Message) + ", but import " + (keeps ? "keeps the object: " + (refused ?? "no literal") : "writes it"));
            }
            else if (beyond != null && refused != null && beyond.Allowed != refused)
            {
                problems.Add(what + ": the build allows '" + beyond.Allowed + "', import says '" + refused + "'");
            }

            if ((plain != null) != (keeps || lifts))
            {
                problems.Add(what + ": without [BeyondLimits] the build " + (plain == null ? "takes it" : "refuses it: " + plain.Message) + ", but import " + (keeps || lifts ? "does not take it" : "takes it as it is"));
            }

            return !keeps && plain != null ? "lifted by [BeyondLimits]" : sample.Kind + (keeps ? " refused" : " taken");
        }

        /// <summary>An object list of this many entries, set the way import writes it and put the way the build counts it.</summary>
        private static string ListVerdicts(Sample sample, int count, ObjectImport.Standards standards, List<string> problems)
        {
            var ids = Enumerable.Range(0, count).Select(i => "n" + i.ToString("D3", CultureInfo.InvariantCulture)).ToList();
            var classes = ids.ToDictionary(id => id, id => "global::Map.Objects.C" + id, StringComparer.Ordinal);
            var lifts = false;
            var line = ObjectImport.References(sample.Field, new FieldValue.Text(string.Join(",", ids)), classes, standards, ref lifts);
            var plain = Entries(sample.Class, sample.Id, count);
            var beyond = Entries(sample.Lifted, sample.Id, count);
            var what = sample.Name + " = " + count + " entries";
            if (line == null)
            {
                problems.Add(what + ": import cannot say the list");
            }

            if (beyond != null)
            {
                problems.Add(what + ": with [BeyondLimits] the build refuses it: " + beyond.Message);
            }

            if ((plain != null) != lifts)
            {
                problems.Add(what + ": without [BeyondLimits] the build " + (plain == null ? "takes it" : "refuses it: " + plain.Message) + ", but import " + (lifts ? "asks for [BeyondLimits]" : "writes it as it is"));
            }

            return plain != null ? "lifted by [BeyondLimits]" : "list taken";
        }

        private static FieldRuleException? Put(Type type, string id, int? level, object? value)
        {
            try
            {
                RuleChecks.Put(RuntimeHelpers.GetUninitializedObject(type), id, level, value);
                return null;
            }
            catch (FieldRuleException refused)
            {
                return refused;
            }
        }

        private static FieldRuleException? Entries(Type type, string id, int count)
        {
            try
            {
                RuleChecks.Entries(RuntimeHelpers.GetUninitializedObject(type), id, count);
                return null;
            }
            catch (FieldRuleException refused)
            {
                return refused;
            }
        }

        /// <summary>The values to put on a field: at, just inside and just outside each limit, and what each other rule refuses.</summary>
        private static IEnumerable<Value> ValuesOf(Sample sample)
        {
            var rules = sample.Field.Rules;
            switch (sample.Kind)
            {
                case "int":
                case "float":
                    var single = sample.Kind == "float";
                    var numbers = new SortedSet<double> { 0, 1, -1 };
                    if (!double.IsInfinity(rules.Min))
                    {
                        numbers.Add(single ? (float)rules.Min : Math.Ceiling(rules.Min));
                        numbers.Add(single ? MathF.BitDecrement((float)rules.Min) : Math.Ceiling(rules.Min) - 1);
                        numbers.Add(single ? MathF.BitIncrement((float)rules.Min) : Math.Ceiling(rules.Min) + 1);
                    }

                    if (!double.IsInfinity(rules.Max))
                    {
                        numbers.Add(single ? (float)rules.Max : Math.Floor(rules.Max));
                        numbers.Add(single ? MathF.BitIncrement((float)rules.Max) : Math.Floor(rules.Max) + 1);
                        numbers.Add(single ? MathF.BitDecrement((float)rules.Max) : Math.Floor(rules.Max) - 1);
                    }

                    foreach (var number in numbers.Where(number => single || Math.Abs(number) < int.MaxValue))
                    {
                        yield return single
                            ? new Value(((float)number).ToString("R", CultureInfo.InvariantCulture), new FieldValue.Real((float)number), (float)number)
                            : new Value(((int)number).ToString(CultureInfo.InvariantCulture), new FieldValue.Int((int)number), (int)number);
                    }

                    break;
                case "text":
                    foreach (var text in Texts(rules))
                    {
                        yield return new Value("\"" + (text.Length > 40 ? text.Substring(0, 40) + "... (" + text.Length + " characters)" : text) + "\"", new FieldValue.Text(text), text);
                    }

                    break;
                case "choice":
                case "flags":
                    foreach (var number in Choices(sample.Element, rules))
                    {
                        yield return new Value(number.ToString(CultureInfo.InvariantCulture), new FieldValue.Int((int)number), Enum.ToObject(sample.Element, number));
                    }

                    break;
            }
        }

        private static IEnumerable<string> Texts(ObjectImport.Rules rules)
        {
            yield return string.Empty;
            yield return "a";
            if (rules.MaxLength is { } length)
            {
                yield return new string('a', length);
                yield return new string('a', length + 1);
            }

            string Entries(int count) => string.Join(",", Enumerable.Repeat("1", count));
            if (rules.MaxEntries is { } entries)
            {
                yield return Entries(entries);
                yield return Entries(entries + 1);
            }

            if (rules.NumberList)
            {
                yield return "1,2";
                yield return "1, 2";
                yield return "1,abc";
                yield return "1,,2";
                yield return "-1";
                yield return "0.5";
                if (!double.IsInfinity(rules.Min))
                {
                    yield return "1," + rules.Min.ToString("R", CultureInfo.InvariantCulture);
                    yield return (rules.Min - 1).ToString("R", CultureInfo.InvariantCulture) + ",1";
                }

                if (!double.IsInfinity(rules.Max))
                {
                    yield return "1," + rules.Max.ToString("R", CultureInfo.InvariantCulture);
                    yield return "1," + (rules.Max + 1).ToString("R", CultureInfo.InvariantCulture);
                }
            }
        }

        /// <summary>The numbers of an enum to put: each member (up to a limit), those World Editor lists, and one that is none.</summary>
        private static IEnumerable<long> Choices(Type type, ObjectImport.Rules rules)
        {
            var flags = type.IsDefined(typeof(FlagsAttribute), false);
            var members = Enum.GetValues(type).Cast<object>().Select(member => Convert.ToInt64(member, CultureInfo.InvariantCulture)).Distinct().Where(number => number >= int.MinValue && number <= int.MaxValue).ToList();
            var numbers = new SortedSet<long>(members.Take(40)) { 0 };
            if (rules.Listed != null)
            {
                numbers.UnionWith(rules.Listed.Select(number => (long)number));
                numbers.UnionWith(members.Where(member => Array.IndexOf(rules.Listed, (int)member) < 0).Take(3));
            }

            if (flags)
            {
                var all = members.Aggregate(0L, (bits, member) => bits | member);
                numbers.Add(all);
                for (var bit = 0; bit < 31; bit++)
                {
                    if ((all & (1L << bit)) == 0)
                    {
                        numbers.Add(1L << bit);
                        numbers.Add(all | (1L << bit));
                        break;
                    }
                }
            }
            else
            {
                numbers.Add(members.Count == 0 ? 1 : members.Max() + 1);
                numbers.Add(-1);
            }

            return numbers.Where(number => number >= int.MinValue && number <= int.MaxValue);
        }

        /// <summary>One standard class and field for each kind of field Moonwell.Objects has: found from the attributes, so that a new use of one is found too.</summary>
        private static List<Sample> Samples()
        {
            var standards = new ObjectImport.Standards(Objects);
            var concrete = Objects.GetTypes().Where(type => type.IsPublic || type.IsNestedPublic).Where(type => !type.IsAbstract && type.IsDefined(typeof(StandardAttribute), false)).ToList();
            var kinds = new Dictionary<Type, Type?>();
            Type? ClassOf(Type declaring) => kinds.TryGetValue(declaring, out var known) ? known : kinds[declaring] = !declaring.IsAbstract && concrete.Contains(declaring) ? declaring : concrete.FirstOrDefault(declaring.IsAssignableFrom);

            var found = new Dictionary<string, Sample>(StringComparer.Ordinal);
            foreach (var declaring in Objects.GetTypes())
            {
                var ids = declaring.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Select(property => (Id: property.GetCustomAttribute<FieldAttribute>(false)?.Id, Property: property.Name))
                    .Concat(declaring.GetCustomAttributes<SharedFieldAttribute>(false).Select(shared => (Id: (string?)shared.Id, Property: shared.Member)))
                    .Where(one => one.Id != null)
                    .ToList();
                if (ids.Count == 0 || ClassOf(declaring) is not { } held)
                {
                    continue;
                }

                var fields = standards.FieldsOf(held);
                foreach (var (id, property) in ids)
                {
                    // The field as the class has it: a more derived class may declare the same id again.
                    if (!fields.TryGetValue(id!, out var field) || field.Property != property)
                    {
                        continue;
                    }

                    var element = field.Held.IsGenericType && field.Held.GetGenericTypeDefinition().Name.StartsWith("Levels", StringComparison.Ordinal) ? field.Held.GetGenericArguments()[0] : field.Held;
                    var isList = field.Held.IsGenericType && field.Held.GetGenericTypeDefinition().Name.StartsWith("ObjectList", StringComparison.Ordinal);
                    if (!(isList ? field.Rules.MaxEntries != null : element == typeof(int) || element == typeof(float) || element == typeof(string) || element.IsEnum))
                    {
                        continue;
                    }

                    var rules = field.Rules;
                    var signature = string.Join("|", element.FullName, isList, rules.Min, rules.Max, rules.NonNegative, rules.Required, rules.MaxLength, rules.MaxEntries, rules.NumberList, rules.Listed == null ? "-" : string.Join(",", rules.Listed));
                    if (!found.ContainsKey(signature))
                    {
                        found[signature] = new Sample(held.Name + "." + property, held, id!, field, element, Lifting(held, property));
                    }
                }
            }

            // Enough of each: the kinds of rule are a few, and a kind with many fields gets a spread of them.
            return found.Values
                .GroupBy(sample => sample.Kind + (sample.Field.Rules.NumberList ? "+numbers" : string.Empty) + (sample.Field.Rules.Listed != null ? "+listed" : string.Empty))
                .SelectMany(group => group.OrderBy(sample => sample.Name, StringComparer.Ordinal).Where((sample, index) => index % Math.Max(1, group.Count() / 60) == 0))
                .ToList();
        }

        /// <summary>A class of a standard one with [BeyondLimits] on the property, as a declared class has it.</summary>
        private static Type Lifting(Type type, string property)
        {
            var lifted = LiftedModule.DefineType("Lifted" + Interlocked.Increment(ref liftedCount).ToString(CultureInfo.InvariantCulture), TypeAttributes.Public | TypeAttributes.Class, type);
            lifted.SetCustomAttribute(new CustomAttributeBuilder(typeof(BeyondLimitsAttribute).GetConstructor(new[] { typeof(string[]) })!, new object[] { new[] { property } }));
            return lifted.CreateType();
        }

        private static IEnumerable<MethodBase> RuleChecksMethods()
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (var type in new[] { typeof(RuleChecks) }.Concat(typeof(RuleChecks).GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public)))
            {
                foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
                {
                    yield return method;
                }
            }
        }

        private static readonly Dictionary<short, OpCode> Codes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(OpCode))
            .Select(field => (OpCode)field.GetValue(null)!)
            .ToDictionary(code => code.Value);

        /// <summary>The types, methods and fields a method's code names: what a reader of its attributes would show (<c>GetCustomAttribute&lt;LimitsAttribute&gt;</c>, <c>typeof(NonNegativeAttribute)</c>).</summary>
        private static List<MemberInfo> Referenced(MethodBase method)
        {
            var members = new List<MemberInfo>();
            var code = method.GetMethodBody()?.GetILAsByteArray();
            if (code == null)
            {
                return members;
            }

            for (var at = 0; at < code.Length;)
            {
                var value = code[at] == 0xFE ? unchecked((short)(0xFE00 | code[at + 1])) : code[at];
                var operation = Codes[value];
                at += code[at] == 0xFE ? 2 : 1;
                switch (operation.OperandType)
                {
                    case OperandType.InlineMethod:
                    case OperandType.InlineField:
                    case OperandType.InlineType:
                    case OperandType.InlineTok:
                        members.Add(method.Module.ResolveMember(BitConverter.ToInt32(code, at), null, null)!);
                        at += 4;
                        break;
                    case OperandType.InlineNone:
                        break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar:
                        at += 1;
                        break;
                    case OperandType.InlineVar:
                        at += 2;
                        break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR:
                        at += 8;
                        break;
                    case OperandType.InlineSwitch:
                        at += 4 + 4 * BitConverter.ToInt32(code, at);
                        break;
                    default:
                        at += 4;
                        break;
                }
            }

            return members;
        }
    }
}
