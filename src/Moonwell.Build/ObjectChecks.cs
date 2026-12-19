using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Moonwell.Build
{
    /// <summary>
    /// The checks on what a map declares (decision 260): a tooltip placeholder that names no object, or a level its ability
    /// doesn't have, fails the build, as the game shows 0 there, or another level's number for a level (Holy Light's, seen
    /// 11-29); two buttons in one place of a declared unit's command card or build menu (its abilities and what it trains,
    /// researches, upgrades to, sells and builds), with one hotkey or one order, more buttons than places, and a declared
    /// object nothing uses, are warnings. <c>[AllowClash]</c> on the unit and <c>[AllowUnused]</c> on the object keep them
    /// quiet.
    /// </summary>
    public static class ObjectChecks
    {
        private const string AllowUnusedName = "Moonwell.Objects.AllowUnusedAttribute";
        private const string AllowClashName = "Moonwell.Objects.AllowClashAttribute";

        // <id,Key> with anything after a second comma (",%", ",."), as the game reads it.
        private static readonly Regex Tag = new Regex(@"<([^<>,]*),([^<>,]*)(?:,[^<>]*)?>", RegexOptions.CultureInvariant);
        private static readonly Regex LevelOfKey = new Regex(@"(\d+)$", RegexOptions.CultureInvariant);

        /// <summary>What the map's code tells the checks.</summary>
        /// <param name="Named">The declared classes another class of the map names in its code (creates, adds, lists, reads), by full name.</param>
        /// <param name="AllowUnused">The classes with <c>[AllowUnused]</c>.</param>
        /// <param name="AllowClash">The classes with <c>[AllowClash]</c>.</param>
        public sealed record MapCode(IReadOnlySet<string> Named, IReadOnlySet<string> AllowUnused, IReadOnlySet<string> AllowClash);

        /// <summary>Reads what the map's code names and which classes carry the attributes that keep the warnings quiet.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        /// <returns>What the code tells the checks.</returns>
        public static MapCode Read(string assemblyPath)
        {
            var context = new MapLoadContext(Path.GetDirectoryName(Path.GetFullPath(assemblyPath))!);
            try
            {
                return ReadIn(context, assemblyPath);
            }
            finally
            {
                context.Unload();
            }
        }

        /// <summary>Fails for a bad placeholder and writes the warnings into the log.</summary>
        /// <param name="declarations">What the map declares.</param>
        /// <param name="ids">The object id of each declared class.</param>
        /// <param name="standard">The standard data.</param>
        /// <param name="set">The tables values are read from (<see cref="GameData.ValueSet"/>): null for the base tables.</param>
        /// <param name="sourceMapIds">The ids of the objects the source map defines itself.</param>
        /// <param name="placed">The ids of the units, items, destructables and doodads placed on the map.</param>
        /// <param name="code">What the map's code names.</param>
        /// <param name="log">Where the warnings go.</param>
        /// <param name="namedByKept">The ids the objects the files keep name in their texts; a class with one of them is used.</param>
        /// <param name="oldScriptHidden">True for an imported map whose old script could not be read: what it uses is unknown, so no class is called unused.</param>
        /// <exception cref="BuildException">A placeholder names no object, or a level its ability doesn't have.</exception>
        public static void Run(
            DeclarationSet declarations,
            IReadOnlyDictionary<string, string> ids,
            StandardData standard,
            string? set,
            IReadOnlySet<string> sourceMapIds,
            IReadOnlySet<string> placed,
            MapCode code,
            TextWriter log,
            IReadOnlySet<string>? namedByKept = null,
            bool oldScriptHidden = false)
        {
            var objects = new Objects(declarations, ids, standard, set);
            Placeholders(objects, sourceMapIds, log);
            foreach (var warning in CommandCards(objects, code.AllowClash).Concat(oldScriptHidden ? Enumerable.Empty<string>() : Unused(declarations, ids, placed, code, namedByKept)))
            {
                log.WriteLine("warning: " + warning);
            }
        }

        // The columns of the game's ability table (Units\AbilityData.slk, 3.0.1.24371) a placeholder reads, with the level after:
        // DataA1, Dur1, Cool1. A standard ability shows 0 for one in another case (<Aslo,dur1>, seen 11-28), a map's own ability
        // reads it in any case (seen 10-29).
        private static readonly string[] AbilityKeys =
        {
            "DataA", "DataB", "DataC", "DataD", "DataE", "DataF", "DataG", "DataH", "DataI", "DataJ", "DataK", "DataL", "DataM",
            "DataN", "DataO", "DataP", "DataQ", "DataR", "DataS", "DataT",
            "Dur", "HeroDur", "Cool", "Cost", "Rng", "Area", "Cast", "BuffID", "EfctID", "UnitID",
        };

        // Columns of the table that hold text or are no number, which a placeholder shows as 0 whatever the level: not named as mistakes.
        private static readonly string[] AbilityOtherKeys =
        {
            "Name", "Tip", "Ubertip", "Untip", "Unubertip", "Hotkey", "Unhotkey", "Art", "Researchtip", "Researchubertip", "Researchhotkey",
            "Targs", "Levels", "ReqLevel", "LevelSkip", "Priority", "Hero", "Item", "Requires", "Race", "Order", "Orderon", "Orderoff", "Animnames", "Missileart", "Targetart", "Casterart",
        };

        private static readonly Regex KeyParts = new Regex(@"^([A-Za-z]+)(\d*)$", RegexOptions.CultureInvariant);

        // A warning for an ability's key that is in another case than the game's, or that the ability's table has no column for; null for a key that is right or not known.
        private static string? KeyWarning(Objects objects, string id, string key)
        {
            var parts = KeyParts.Match(key);
            if (!parts.Success || !objects.IsAbility(id))
            {
                return null;
            }

            var name = parts.Groups[1].Value;
            if (AbilityKeys.Contains(name, StringComparer.Ordinal))
            {
                return null;
            }

            var right = AbilityKeys.FirstOrDefault(known => string.Equals(known, name, StringComparison.OrdinalIgnoreCase));
            if (right != null)
            {
                return objects.IsDeclared(id) ? null : $"the game shows 0 for a standard ability's key in that case: write {right}{parts.Groups[2].Value}";
            }

            return AbilityOtherKeys.Contains(name, StringComparer.OrdinalIgnoreCase) ? null : $"an ability has no {name} column, so the game shows 0 (the keys are DataA1 to DataT1, {string.Join(", ", AbilityKeys.Where(known => !known.StartsWith("Data", StringComparison.Ordinal)).Select(known => known + "1"))} and so on)";
        }

        private static void Placeholders(Objects objects, IReadOnlySet<string> sourceMapIds, TextWriter log)
        {
            foreach (var declared in objects.Declared)
            {
                foreach (var (key, value) in declared.Changed.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                {
                    if (value is not string text)
                    {
                        continue;
                    }

                    foreach (Match tag in Tag.Matches(text))
                    {
                        var id = tag.Groups[1].Value;
                        var where = $"{declared.ClassName}: {FieldOf(key)} has the placeholder {tag.Value}";
                        if (!objects.Exists(id) && !sourceMapIds.Contains(id))
                        {
                            throw new BuildException($"{where}, which names no object, and the game shows 0 there (ids are case-sensitive)");
                        }

                        var level = LevelOfKey.Match(tag.Groups[2].Value);
                        var levels = objects.LevelCount(id);
                        if (level.Success && levels > 0 && int.Parse(level.Value, CultureInfo.InvariantCulture) > levels)
                        {
                            throw new BuildException($"{where}, a level past the {Count(levels, "level")} of {id}, and the game shows 0 or another level's number there");
                        }

                        if (KeyWarning(objects, id, tag.Groups[2].Value) is { } warning)
                        {
                            log.WriteLine($"warning: {where}, and {warning}");
                        }
                    }
                }
            }
        }

        // The lists whose things share a unit's command card with its abilities, and the build menu's own list.
        private static readonly string[] CardLists = { "uabi", "uhab", "utra", "ures", "uupt", "useu", "usei", "umki" };
        private static readonly string[] BuildLists = { "ubui" };

        // Abilities that have an icon in the tables but draw no button on the command card, so they take no place. Each is listed on evidence:
        // Asid (Sell Items) was seen in the game on a Goblin Merchant given it, where Select Hero showed at (3, 2) and no Sell Items button appeared.
        // Asud (Sell Units) is listed by the same reasoning (the game's own Marketplace has both) and was not seen.
        private static readonly HashSet<string> NoButton = new(StringComparer.Ordinal) { "Asid", "Asud" };

        private static IEnumerable<string> CommandCards(Objects objects, IReadOnlySet<string> allowClash)
        {
            foreach (var unit in objects.Declared.Where(one => one.Kind is "unit" or "hero" && !allowClash.Contains(one.ClassName)))
            {
                // A queue's Cancel is not counted: it takes a place only while something is queued.
                foreach (var warning in Card(objects, unit, CardLists, "command card", 12).Concat(Card(objects, unit, BuildLists, "build menu", 11)))
                {
                    yield return warning;
                }
            }
        }

        // Select Hero (Aneu): a shop draws it at (3, 2) whatever its data says (seen 12-14).
        private const string SelectHero = "Aneu";

        private static IEnumerable<string> Card(Objects objects, DeclaredObject unit, string[] lists, string card, int places)
        {
            // A clash among the things the game itself gave the standard unit is the game's own (a Headhunter and its Berserker), so one of the map's must be in it.
            var games = lists.SelectMany(list => objects.StandardList(unit, list)).ToHashSet(StringComparer.Ordinal);
            var listed = lists.SelectMany(list => objects.Listed(unit, list).Select(id => (Id: id, Sold: list == "usei" ? "item" : list == "useu" ? "unit" : string.Empty)))
                .DistinctBy(one => one.Id)
                .Where(one => !NoButton.Contains(one.Id))
                .ToList();
            var selling = listed.Any(one => one.Sold.Length > 0);
            var hero = selling && listed.Any(one => one.Id == SelectHero);
            var buttons = listed
                .Where(one => !(hero && one.Id == SelectHero))
                .Select(one => (Button: objects.Button(one.Id)?.WithSold(one.Sold), Maps: !games.Contains(one.Id)))
                .Where(one => one.Button != null)
                .Select(one => (Button: one.Button!, Maps: one.Maps || one.Button!.Declared))
                .ToList();
            if (card == "command card")
            {
                buttons.InsertRange(0, objects.Commands(unit).Select(one => (one, false)));
            }

            // The game's own that share a place take turns in it, so they count once.
            var count = buttons.Count(one => one.Maps) + buttons.Where(one => !one.Maps).Select(one => (one.Button.X, one.Button.Y)).Distinct().Count();
            var shop = buttons.Any(one => one.Button.Sold.Length > 0);
            if (!shop && count > places && buttons.Any(one => one.Maps))
            {
                var beside = places < 12 ? " beside Cancel" : string.Empty;
                yield return $"{unit.ClassName}: its {card} holds {count} buttons, and has {places} places{beside} ([AllowClash] keeps it quiet)";
            }

            foreach (var place in buttons.Where(one => one.Button.Sold.Length == 0).GroupBy(one => (one.Button.X, one.Button.Y)).Where(Clashes))
            {
                yield return $"{unit.ClassName}: {Names(place.Select(one => one.Button))} at button ({place.Key.X}, {place.Key.Y}) of its {card}, so the game moves all but the first to other places ([AllowClash] keeps it quiet)";
            }

            if (shop && buttons.Any(one => one.Maps))
            {
                foreach (var warning in Shop(unit.ClassName, card, buttons, hero))
                {
                    yield return warning;
                }
            }

            foreach (var hotkey in buttons.Where(one => one.Button.Hotkey.Length > 0).GroupBy(one => one.Button.Hotkey.ToUpperInvariant()).Where(Clashes))
            {
                yield return $"{unit.ClassName}: {Names(hotkey.Select(one => one.Button), "have")} the hotkey {hotkey.Key} ([AllowClash] keeps it quiet)";
            }

            foreach (var order in buttons.Where(one => one.Button.Hotkey.Length > 0 && one.Button.Order.Length > 0).GroupBy(one => one.Button.Order).Where(Clashes))
            {
                yield return $"{unit.ClassName}: {Names(order.Select(one => one.Button), "take")} the order {order.Key}, so only one of them casts ([AllowClash] keeps it quiet)";
            }
        }

        private static bool Clashes<TKey>(IGrouping<TKey, (Button Button, bool Maps)> group)
        {
            return group.Count() > 1 && group.Any(one => one.Maps);
        }

        // "A and B are both", "A, B and C all have".
        private static string Names(IEnumerable<Button> buttons, string verb = "are")
        {
            var names = buttons.Select(one => one.Name).ToList();
            return string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1] + (names.Count == 2 ? (verb == "are" ? " are both" : " both " + verb) : (verb == "are" ? " are all" : " all " + verb));
        }

        // "A, B and C".
        private static string Join(IReadOnlyList<string> names)
        {
            return names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
        }

        // A shop's card as the game lays it out (seen 12-14, a Goblin Merchant's): what it sells in order (items, then units), each in its own place if it
        // has one and the place is free, else in the first free place from (0, 0) (a thing at (0, 0) has none); then the abilities, each in its own place
        // if free. What finds no place is not drawn. Select Hero holds (3, 2). Where a thing whose place is taken goes is not known (the first free place
        // from the start, or the next free one after its own), so the layout is run both ways and only what both say is told.
        private static IEnumerable<string> Shop(string unit, string card, IReadOnlyList<(Button Button, bool Maps)> buttons, bool hero)
        {
            var sold = buttons.Select(one => one.Button).Where(one => one.Sold.Length > 0).ToList();
            var others = buttons.Select(one => one.Button).Where(one => one.Sold.Length == 0).ToList();
            var maps = buttons.Where(one => one.Maps).Select(one => one.Button.Name).ToHashSet(StringComparer.Ordinal);
            var places = hero ? 11 : 12;
            var first = Lay(sold, others, hero, false);
            var second = Lay(sold, others, hero, true);

            var same = first.Dropped.ToHashSet(StringComparer.Ordinal).SetEquals(second.Dropped);
            var dropped = same ? first.Dropped : first.Dropped.Union(second.Dropped).ToList();
            if (dropped.Count > 0)
            {
                var held = hero ? " (Select Hero is drawn at (3, 2))" : string.Empty;
                var some = same ? string.Empty : $"{first.Dropped.Count} of ";
                yield return $"{unit}: it sells {Count(sold.Count, "thing")} and has {Count(others.Count, "other button")}, but its {card} has {Count(places, "place")} for them{held}, so the game draws nothing for {some}{Join(dropped)} and gives no message ([AllowClash] keeps it quiet)";
            }

            var kinds = sold.ToDictionary(one => one.Name, one => one.Sold, StringComparer.Ordinal);
            var moved = Agreed(first.OthersHeld, second.OthersHeld)
                .Where(one => !dropped.Contains(one.Name) && (maps.Contains(one.Name) || maps.Contains(one.Holder)))
                .ToList();
            if (moved.Count > 0)
            {
                var clauses = moved.Select(one => $"{one.Name} is at button ({one.X}, {one.Y}), where the {kinds[one.Holder]} {one.Holder} it sells is drawn");
                var names = moved.Select(one => one.Name).ToList();
                yield return $"{unit}: {Join(clauses.ToList())}, so the game draws {Join(names)} in {(names.Count == 1 ? "another free place" : "other free places")} of its {card} ([AllowClash] keeps it quiet)";
            }

            var displaced = Agreed(first.SoldHeld, second.SoldHeld)
                .Where(one => !dropped.Contains(one.Name) && (maps.Contains(one.Name) || maps.Contains(one.Holder)))
                .ToList();
            if (displaced.Count > 0)
            {
                var clauses = displaced.Select(one => $"{one.Name} is at button ({one.X}, {one.Y}), where the {kinds[one.Holder]} {one.Holder} it sells, ahead of it, is drawn");
                var names = displaced.Select(one => one.Name).ToList();
                yield return $"{unit}: {Join(clauses.ToList())}, so the game draws {Join(names)} in {(names.Count == 1 ? "another free place" : "other free places")} of its {card} ([AllowClash] keeps it quiet)";
            }
        }

        // What both layouts hold, in the order of the first.
        private static IEnumerable<Held> Agreed(IReadOnlyList<Held> first, IReadOnlyList<Held> second)
        {
            return first.Where(one => second.Any(other => other == one));
        }

        private static Layout Lay(IReadOnlyList<Button> sold, IReadOnlyList<Button> others, bool hero, bool nextFree)
        {
            var layout = new Layout();
            var taken = new Dictionary<int, (string Name, bool Sold)>();
            if (hero)
            {
                taken[11] = (string.Empty, false);
            }

            int Free(int from)
            {
                for (var step = 0; step < 12; step++)
                {
                    var cell = (from + step) % 12;
                    if (!taken.ContainsKey(cell))
                    {
                        return cell;
                    }
                }

                return -1;
            }

            foreach (var thing in sold)
            {
                var wanted = (thing.Y * 4) + thing.X;
                var placed = wanted != 0;
                if (placed && !taken.ContainsKey(wanted))
                {
                    taken[wanted] = (thing.Name, true);
                    continue;
                }

                if (placed && taken[wanted].Name.Length > 0)
                {
                    layout.SoldHeld.Add(new Held(thing.Name, thing.X, thing.Y, taken[wanted].Name));
                }

                var cell = Free(placed && nextFree ? wanted + 1 : 0);
                if (cell < 0)
                {
                    layout.Dropped.Add(thing.Name);
                }
                else
                {
                    taken[cell] = (thing.Name, true);
                }
            }

            foreach (var thing in others)
            {
                var wanted = (thing.Y * 4) + thing.X;
                if (!taken.ContainsKey(wanted))
                {
                    taken[wanted] = (thing.Name, false);
                    continue;
                }

                if (taken[wanted].Sold)
                {
                    layout.OthersHeld.Add(new Held(thing.Name, thing.X, thing.Y, taken[wanted].Name));
                }

                var cell = Free(nextFree ? wanted + 1 : 0);
                if (cell < 0)
                {
                    layout.Dropped.Add(thing.Name);
                }
                else
                {
                    taken[cell] = (thing.Name, false);
                }
            }

            return layout;
        }

        /// <summary>A thing at its own place, which a sold thing holds.</summary>
        private sealed record Held(string Name, int X, int Y, string Holder);

        /// <summary>What a shop's card leaves out, and what is displaced.</summary>
        private sealed class Layout
        {
            public List<string> Dropped { get; } = new List<string>();

            public List<Held> OthersHeld { get; } = new List<Held>();

            public List<Held> SoldHeld { get; } = new List<Held>();
        }

        private static IEnumerable<string> Unused(DeclarationSet declarations, IReadOnlyDictionary<string, string> ids, IReadOnlySet<string> placed, MapCode code, IReadOnlySet<string>? namedByKept)
        {
            var listed = new HashSet<string>(declarations.Objects.SelectMany(one => one.References), StringComparer.Ordinal);
            foreach (var declared in declarations.Objects)
            {
                if (declared.Replaces
                    || listed.Contains(declared.ClassName)
                    || code.Named.Contains(declared.ClassName)
                    || code.AllowUnused.Contains(declared.ClassName)
                    || declared.ClassName.StartsWith(DataClasses.Namespace + ".", StringComparison.Ordinal)
                    || (ids.TryGetValue(declared.ClassName, out var id) && (placed.Contains(id) || (namedByKept?.Contains(id) ?? false))))
                {
                    continue;
                }

                yield return $"{declared.ClassName} is declared but nothing uses it: no other object lists it, no code names it and the map places none ([AllowUnused] keeps it quiet)";
            }
        }

        // "aub1:2" as "aub1 (level 2)".
        private static string FieldOf(string key)
        {
            var colon = key.IndexOf(':');
            return colon < 0 ? key : key.Substring(0, colon) + " (level " + key.Substring(colon + 1) + ")";
        }

        private static string Count(int count, string noun)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " " + noun + (count == 1 ? string.Empty : "s");
        }

        // Kept apart from Read so that nothing of the loaded assembly is on its frame when the context unloads.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static MapCode ReadIn(MapLoadContext context, string assemblyPath)
        {
            var named = new HashSet<string>(StringComparer.Ordinal);
            var allowUnused = new HashSet<string>(StringComparer.Ordinal);
            var allowClash = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in context.Open(assemblyPath).GetTypes())
            {
                foreach (var attribute in type.GetCustomAttributesData())
                {
                    var name = attribute.AttributeType.FullName;
                    (name == AllowUnusedName ? allowUnused : name == AllowClashName ? allowClash : null)?.Add(MapClasses.Describe(type));
                }

                if (InheritsAllowUnused(type))
                {
                    allowUnused.Add(MapClasses.Describe(type));
                }

                Scan(type, named);
            }

            return new MapCode(named, allowUnused, allowClash);
        }

        // Whether a base class or an interface of the type has [AllowUnused], which counts for the classes that derive from it.
        private static bool InheritsAllowUnused(Type type)
        {
            for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
            {
                if (HasAllowUnused(parent))
                {
                    return true;
                }
            }

            return type.GetInterfaces().Any(HasAllowUnused);
        }

        private static bool HasAllowUnused(Type type)
        {
            return type.GetCustomAttributesData().Any(attribute => attribute.AttributeType.FullName == AllowUnusedName);
        }

        // The classes a type's code names, other than itself and the types inside it: what it creates, calls, reads or passes as a type argument.
        private static void Scan(Type type, HashSet<string> named)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var outer = Outermost(type);
            var typeArguments = type.IsGenericType ? type.GetGenericArguments() : null;
            foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
            {
                var il = method.GetMethodBody()?.GetILAsByteArray();
                if (il == null)
                {
                    continue;
                }

                var methodArguments = method is MethodInfo { IsGenericMethod: true } generic ? generic.GetGenericArguments() : null;
                var position = 0;
                while (position < il.Length)
                {
                    var code = il[position++];
                    var key = code == 0xFE ? unchecked((short)(0xFE00 | il[position++])) : code;
                    var opCode = SetterScan.OpCodesByValue[key];
                    if (opCode.OperandType is OperandType.InlineMethod or OperandType.InlineType or OperandType.InlineTok or OperandType.InlineField)
                    {
                        Add(Resolve(method.Module, BitConverter.ToInt32(il, position), typeArguments, methodArguments), outer, named);
                    }

                    position += SetterScan.OperandSize(opCode.OperandType, il, position);
                }
            }
        }

        private static MemberInfo? Resolve(Module module, int token, Type[]? typeArguments, Type[]? methodArguments)
        {
            try
            {
                return module.ResolveMember(token, typeArguments, methodArguments);
            }
            catch (Exception error) when (error is ArgumentException or TypeLoadException or FileNotFoundException or BadImageFormatException)
            {
                // A token that names a generic argument of an open type, or a type of an assembly not beside the map's, names no class of the map.
                return null;
            }
        }

        private static void Add(MemberInfo? member, Type outer, HashSet<string> named)
        {
            switch (member)
            {
                case Type type:
                    AddType(type, outer, named);
                    break;
                case MethodInfo { IsGenericMethod: true } generic:
                    AddType(generic.DeclaringType, outer, named);
                    foreach (var argument in generic.GetGenericArguments())
                    {
                        AddType(argument, outer, named);
                    }

                    break;
                case MemberInfo other:
                    AddType(other.DeclaringType, outer, named);
                    break;
            }
        }

        private static void AddType(Type? type, Type outer, HashSet<string> named)
        {
            if (type == null || type.IsGenericParameter)
            {
                return;
            }

            if (type.HasElementType)
            {
                AddType(type.GetElementType(), outer, named);
                return;
            }

            if (type.IsGenericType)
            {
                foreach (var argument in type.GetGenericArguments())
                {
                    AddType(argument, outer, named);
                }
            }

            if (Outermost(type) != outer && type.FullName != null)
            {
                named.Add(MapClasses.Describe(type.IsGenericType ? type.GetGenericTypeDefinition() : type));
            }
        }

        private static Type Outermost(Type type)
        {
            while (type.DeclaringType != null)
            {
                type = type.DeclaringType;
            }

            return type;
        }

        /// <summary>A button on a command card: where it is, its hotkey and the order it casts with.</summary>
        private sealed record Button(string Name, bool Declared, int X, int Y, string Hotkey, string Order)
        {
            /// <summary>"item" or "unit" for a thing the unit sells, else empty.</summary>
            public string Sold { get; init; } = string.Empty;

            public Button WithSold(string sold)
            {
                return this with { Sold = sold };
            }
        }

        /// <summary>The declared and standard objects, read by id.</summary>
        private sealed class Objects
        {
            private readonly DeclarationSet declarations;
            private readonly StandardData standard;
            private readonly string? set;
            private readonly Dictionary<string, DeclaredObject> byId = new Dictionary<string, DeclaredObject>(StringComparer.Ordinal);
            private readonly IReadOnlyDictionary<string, string> ids;
            private readonly IReadOnlySet<string> standardIds;
            private readonly IReadOnlySet<string> abilityIds;
            private static readonly string[] Kinds = { "ability", "item", "upgrade" };

            public Objects(DeclarationSet declarations, IReadOnlyDictionary<string, string> ids, StandardData standard, string? set)
            {
                this.declarations = declarations;
                this.ids = ids;
                this.standard = standard;
                this.set = set;
                standardIds = standard.AllIds();
                abilityIds = standard.Ids("ability");
                foreach (var declared in declarations.Objects)
                {
                    if (ids.TryGetValue(declared.ClassName, out var id))
                    {
                        byId[id] = declared;
                    }
                }
            }

            public IReadOnlyList<DeclaredObject> Declared => declarations.Objects;

            /// <summary>Whether an id is an ability of the map's or of the game's.</summary>
            public bool IsAbility(string id)
            {
                return byId.TryGetValue(id, out var declared) ? declared.Kind == "ability" : abilityIds.Contains(id);
            }

            /// <summary>Whether an id is an object the map declares.</summary>
            public bool IsDeclared(string id)
            {
                return byId.ContainsKey(id);
            }

            public bool Exists(string id)
            {
                return byId.ContainsKey(id) || standardIds.Contains(id);
            }

            /// <summary>An ability's number of levels; 0 for an object that is no ability, or not one of the map's or the game's.</summary>
            public int LevelCount(string id)
            {
                var declared = byId.GetValueOrDefault(id);
                var isAbility = declared != null ? declared.Kind == "ability" : abilityIds.Contains(id);
                return isAbility && int.TryParse(Value(declared, id, "alev", 0), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) ? count : 0;
            }

            /// <summary>The ids of the things in a unit's list, in order.</summary>
            public IEnumerable<string> Listed(DeclaredObject unit, string field)
            {
                if (unit.Changed.TryGetValue(field, out var changed) && changed is IReadOnlyList<string> names)
                {
                    return names.Select(name => ids.TryGetValue(name, out var id) ? id : declarations.StandardClassIds.TryGetValue(name, out var standardId) ? standardId : name);
                }

                return StandardList(unit, field);
            }

            /// <summary>The ids in the list of the standard unit a declared one is based on.</summary>
            public IEnumerable<string> StandardList(DeclaredObject unit, string field)
            {
                return (standard.Value(unit.StandardRoot, field, 0, set) ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }

            /// <summary>
            /// The game's own command buttons a declared unit has, at the places of the game's <c>Units\CommandFunc.txt</c> (3.0.1.24371):
            /// Move (0, 0), Stop (1, 0), Hold Position (2, 0) and Patrol (0, 1) for a unit that moves, Attack (3, 0) for one that moves and
            /// attacks, and Learn Skills (3, 1) for a hero that has a hero ability. A building's own (a tower's Attack, a queue's Cancel) are not counted.
            /// </summary>
            public IEnumerable<Button> Commands(DeclaredObject unit)
            {
                var moves = Number(Value(unit, unit.StandardRoot, "umvs", 0)) > 0;
                if (moves)
                {
                    yield return new Button("Move", false, 0, 0, string.Empty, string.Empty);
                    yield return new Button("Stop", false, 1, 0, string.Empty, string.Empty);
                    yield return new Button("Hold Position", false, 2, 0, string.Empty, string.Empty);
                    yield return new Button("Patrol", false, 0, 1, string.Empty, string.Empty);
                    if (Number(Value(unit, unit.StandardRoot, "uaen", 0)) > 0)
                    {
                        yield return new Button("Attack", false, 3, 0, string.Empty, string.Empty);
                    }
                }

                // A hero with no hero ability has nothing to learn, and the game draws no Learn Skills for it.
                if (unit.Kind == "hero" && Listed(unit, "uhab").Any(id => id.Length > 0 && id is not ("_" or "-")))
                {
                    yield return new Button("Learn Skills", false, 3, 1, string.Empty, string.Empty);
                }
            }

            /// <summary>A listed thing's button: null for one with no icon, an ability with Hide Button set, or one off the card's 4 by 3 places.</summary>
            public Button? Button(string id)
            {
                var declared = byId.GetValueOrDefault(id);
                var kind = declared?.Kind ?? Kinds.FirstOrDefault(one => standard.Ids(one).Contains(id));
                var (icon, placeX, placeY, hotkey, level) = kind switch
                {
                    "ability" => ("aart", "abpx", "abpy", "ahky", 0),
                    "item" => ("iico", "ubpx", "ubpy", "uhot", 0),
                    // An upgrade's button is its next level's: the first is the one a new game shows.
                    "upgrade" => ("gar1", "gbpx", "gbpy", "ghk1", 1),
                    _ => ("uico", "ubpx", "ubpy", "uhot", 0),
                };
                if (string.IsNullOrEmpty(Value(declared, id, icon, level)))
                {
                    return null;
                }

                // Hide Button (Ihid): the game draws no button for the ability, though it has an icon and a place. The game's reading by level is not seen: level 1's is taken.
                if (kind == "ability" && IsTrue(Value(declared, id, "Ihid", 1)))
                {
                    return null;
                }

                var x = Number(Value(declared, id, placeX, 0));
                var y = Number(Value(declared, id, placeY, 0));
                if (x is < 0 or > 3 || y is < 0 or > 2)
                {
                    return null;
                }

                // A Channel's order is its Base Order ID, so two Channels with their own differ.
                var root = declared?.StandardRoot ?? id;
                var order = kind != "ability" ? null : root == "ANcl" ? Value(declared, id, "Ncl6", 1) : Value(declared, id, "aord", 0);
                var name = declared?.ClassName ?? declarations.StandardClassIds.FirstOrDefault(pair => pair.Value == id).Key ?? id;
                return new Button(name, declared != null, x, y, Value(declared, id, hotkey, level) ?? string.Empty, order ?? string.Empty);
            }

            // What a declared object changed, else its standard root's value; for a standard object, its own.
            private string? Value(DeclaredObject? declared, string id, string field, int level)
            {
                var key = level > 0 ? field + ":" + level.ToString(CultureInfo.InvariantCulture) : field;
                if (declared != null && declared.Changed.TryGetValue(key, out var changed) && changed != null)
                {
                    return Convert.ToString(changed, CultureInfo.InvariantCulture);
                }

                return standard.Value(declared?.StandardRoot ?? id, field, level, set);
            }

            // The game's text of a flag ("1") or a declared one ("True").
            private static bool IsTrue(string? text)
            {
                return text == "1" || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
            }

            private static int Number(string? text)
            {
                return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : 0;
            }
        }
    }
}
