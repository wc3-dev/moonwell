using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;

namespace Moonwell.Build
{
    /// <summary>
    /// The Lua of the classes of <c>Moonwell.Objects</c> the map uses. CSharp.lua leaves those classes out (each is marked
    /// <c>@CSharpLua.Ignore</c>), so the build writes them as a library, adds them to <c>System.init</c>, and appends the values
    /// their fields read in the game.
    /// </summary>
    public static class ObjectLua
    {
        private const string FieldAttributeName = "Moonwell.Objects.FieldAttribute";
        private const string RuntimeAssemblyName = "Moonwell";
        private const BindingFlags AllMembers = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        // The library's last line: a statement, not a comment, so that a release build keeps it. The compiled code is after it.
        private const string LibraryEnd = "local endOfMoonwellObjects = true";
        private const string ObjectsNamespace = "Moonwell.Objects";
        // A destructable type's "Targeted As" field.
        private const string TargetedAs = "btar";

        // The generic types whose names the ignored files' preambles evaluate when the script loads.
        private static readonly string[] Generics = { LevelsGeneric, "ObjectList_1", "ObjectRef_1" };

        private const string LevelsGeneric = "Levels_1";

        private static readonly Regex Getter = new Regex("\\bget[A-Za-z_][A-Za-z0-9_]*", RegexOptions.CultureInvariant);

        // The classes whose Default, TypeDefault or DefaultOf<T>() gives a type's default object, and the members that do.
        private static readonly HashSet<string> DefaultOwners = new HashSet<string>(StringComparer.Ordinal)
        {
            "Moonwell.Unit", "Moonwell.Hero", "Moonwell.Item", "Moonwell.Widget",
            "Moonwell.Objects.StandardUnit", "Moonwell.Objects.StandardHero", "Moonwell.Objects.StandardItem",
        };

        // The fields of a hero's attributes, which a unit's Default has no member for.
        private static readonly HashSet<string> HeroAttributes = new HashSet<string>(StringComparer.Ordinal) { "ustr", "uagi", "uint" };

        private static readonly HashSet<string> DefaultMembers = new HashSet<string>(StringComparer.Ordinal) { "get_Default", "get_TypeDefault", "DefaultOf" };

        // The kinds whose types have a default object, each with the kind base that carries its shared fields and the classes
        // whose members read them: the default objects, the live members of the core, and the Fields of the kind bases (a hero is a unit).
        private static readonly (string Kind, string KindBase, string[] Owners)[] TypeKinds =
        {
            ("unit", "Moonwell.Objects.StandardUnit", new[] { "Moonwell.UnitDefault", "Moonwell.Unit", "Moonwell.Objects.StandardUnit+Fields", "Moonwell.Objects.StandardHero+Fields" }),
            ("hero", "Moonwell.Objects.StandardHero", new[] { "Moonwell.UnitDefault", "Moonwell.HeroDefault", "Moonwell.Unit", "Moonwell.Hero", "Moonwell.Objects.StandardUnit+Fields", "Moonwell.Objects.StandardHero+Fields" }),
            ("item", "Moonwell.Objects.StandardItem", new[] { "Moonwell.ItemDefault", "Moonwell.Item", "Moonwell.Objects.StandardItem+Fields" }),
        };

        /// <summary>
        /// The declared classes of the map, every class of <c>Moonwell.Objects</c> that the type references of the map assembly or of a
        /// library of its own (<see cref="CompiledFiles.MapAssemblies"/>) name and that is a kind base or inherits one, and their bases
        /// up to the kind base; each base before the classes that inherit it. A class of <c>Moonwell.Objects</c> keeps the fields and
        /// methods their member references name.
        /// </summary>
        /// <param name="project">The map project, whose source names the enums that a constant, a <c>case</c> or <c>nameof</c> leaves no reference to.</param>
        /// <param name="map">The map assembly, loaded in the build's load context.</param>
        /// <param name="objects">The map's copy of <c>Moonwell.Objects</c>, in the same context.</param>
        /// <param name="assemblyPath">The map assembly's file; its libraries are beside it.</param>
        /// <param name="support">The stubs of the enums the map names, and of the rule attributes and <c>FieldRuleException</c> when it names them (<see cref="ObjectStubs.Support"/>).</param>
        /// <returns>The used classes.</returns>
        internal static IReadOnlyList<UsedClass> UsedClasses(MapProject project, Assembly map, Assembly objects, string assemblyPath, out string support)
        {
            var enums = new HashSet<Type>();
            var ignored = new HashSet<Type>();
            var starts = new List<Type>();
            foreach (var type in map.GetTypes())
            {
                if (Declarations.IsDeclaredClass(type))
                {
                    starts.Add(type);
                }
            }

            // A Moonwell package whose classes inherit one of Moonwell.Objects (the spell templates, on Channel) is compiled into the
            // script whatever the map uses of it, so each of those classes is used: its bases are stubbed, and AddToInit sets it up
            // after them, as CSharp.lua, which sees no stub's base, cannot.
            foreach (var package in ObjectPackages(map, assemblyPath))
            {
                foreach (var type in package.GetTypes())
                {
                    if (Declarations.KindBaseOf(type) != null)
                    {
                        starts.Add(type);
                    }
                }
            }

            // The names of the members each class of Moonwell.Objects is referenced for, a property by its own name. A library of the
            // map's own is compiled from source with the map, so what it names needs stubs too.
            var members = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var path in CompiledFiles.MapAssemblies(assemblyPath))
            {
                using var pe = new PEReader(new MemoryStream(File.ReadAllBytes(path)));
                var reader = pe.GetMetadataReader();
                foreach (var handle in reader.TypeReferences)
                {
                    var name = TypeNameIn(reader, handle, Declarations.ObjectsAssemblyName);
                    var type = name == null ? null : objects.GetType(name);
                    if (type != null)
                    {
                        Use(type, starts, enums, ignored);
                    }
                }

                foreach (var handle in reader.MemberReferences)
                {
                    var member = reader.GetMemberReference(handle);
                    var parent = member.Parent.Kind == HandleKind.TypeReference ? TypeNameIn(reader, (TypeReferenceHandle)member.Parent, Declarations.ObjectsAssemblyName) : null;
                    if (parent == null)
                    {
                        continue;
                    }

                    parent = parent.Replace('+', '.');

                    var name = reader.GetString(member.Name);
                    if (name.StartsWith("get_", StringComparison.Ordinal) || name.StartsWith("set_", StringComparison.Ordinal))
                    {
                        name = name.Substring(4);
                    }

                    if (!members.TryGetValue(parent, out var names))
                    {
                        members[parent] = names = new HashSet<string>(StringComparer.Ordinal);
                    }

                    names.Add(name);
                }
            }

            // What the source names that the assembly does not reference: an enum whose uses the compiler folded into numbers and
            // text, and the classes and members a nameof names.
            var all = objects.GetTypes();
            var choices = all.Where(ObjectStubs.IsChoice).ToDictionary(type => type.Name, StringComparer.Ordinal);
            var named = SourceNames.Read(project, assemblyPath, new HashSet<string>(choices.Keys, StringComparer.Ordinal));
            foreach (var name in named.Choices)
            {
                ObjectStubs.AddEnums(choices[name], enums);
            }

            var types = new Dictionary<string, Type>(StringComparer.Ordinal);
            foreach (var type in all)
            {
                types.TryAdd(MapClasses.Describe(type), type);
            }

            foreach (var name in named.Classes)
            {
                if (types.TryGetValue(name, out var type))
                {
                    Use(type, starts, enums, ignored);
                }
            }

            foreach (var (name, names) in named.Members)
            {
                if (!members.TryGetValue(name, out var referenced))
                {
                    members[name] = referenced = new HashSet<string>(StringComparer.Ordinal);
                }

                referenced.UnionWith(names);
            }

            var used = new List<UsedClass>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in starts.OrderBy(MapClasses.Describe, StringComparer.Ordinal))
            {
                Add(type, used, seen, members, enums);
            }

            support = ObjectStubs.Support(enums, ignored, members);
            return used;
        }

        // The Moonwell packages whose classes inherit Moonwell.Objects' that the map depends on (Declarations.ObjectPackagePaths), loaded beside it.
        private static IEnumerable<Assembly> ObjectPackages(Assembly map, string assemblyPath)
        {
            var context = System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(map)!;
            foreach (var path in Declarations.ObjectPackagePaths(assemblyPath))
            {
                yield return context.LoadFromAssemblyName(new AssemblyName(Path.GetFileNameWithoutExtension(path)));
            }
        }

        // A type of Moonwell.Objects the map uses: a class of a kind is stubbed, and the enums and ignored types it names come with it.
        private static void Use(Type type, List<Type> starts, HashSet<Type> enums, HashSet<Type> ignored)
        {
            // The Fields of a class, the type of its Default, is stubbed with the class.
            if (type.IsNested && type.Name == "Fields" && type.DeclaringType != null)
            {
                Use(type.DeclaringType, starts, enums, ignored);
            }

            if (IsKindBase(type) || Declarations.KindBaseOf(type) != null)
            {
                starts.Add(type);
            }

            ObjectStubs.AddEnums(type, enums);
            if (ObjectStubs.IsIgnoredType(type))
            {
                ignored.Add(type);
            }
        }

        /// <summary>
        /// The library of the used classes of <c>Moonwell.Objects</c>: the namespace tables and the generic types the compiled
        /// files evaluate when they load, then each class with its base, its methods the map calls (such as <c>Set</c>, which does
        /// nothing, and <c>Levels</c>, which gives nil) and, for each field of it the map names, a getter that reads the class's
        /// values (<c>MoonwellField</c> in <c>moonwell.lua</c>) and a setter that does nothing: the fields' values are written into
        /// the object files, so what a constructor puts has no effect in the game. A kind base gets the same for its shared fields
        /// through its hooks: <c>DeclaredValue</c>, which the core's live member calls for an object with no handle, reads the
        /// class's values, and <c>Declare</c> does nothing. The members are those of the class's stub (<see cref="ObjectStubs"/>),
        /// the only ones CSharp.lua can call.
        /// </summary>
        /// <param name="used">The used classes.</param>
        /// <param name="leftOut">The map's object classes CSharp.lua left out (<see cref="LeftOutClasses"/>), each with its base's full name: written after the used classes; none when null.</param>
        /// <returns>The library's Lua.</returns>
        public static string Definitions(IReadOnlyList<UsedClass> used, IReadOnlyDictionary<string, string>? leftOut = null)
        {
            var text = new StringBuilder();
            text.Append("-- The classes of Moonwell.Objects the map uses, written by the build: CSharp.lua leaves them out.\n");
            var spaces = new SortedSet<string>(StringComparer.Ordinal) { ObjectsNamespace };
            foreach (var one in used)
            {
                if (one.InObjects)
                {
                    for (var space = NamespaceOf(one.FullName); space.Length > ObjectsNamespace.Length; space = NamespaceOf(space))
                    {
                        spaces.Add(space);
                    }
                }
            }

            text.Append("Moonwell = Moonwell or {}\n");
            foreach (var space in spaces)
            {
                text.Append(space).Append(" = ").Append(space).Append(" or {}\n");
            }

            text.Append("local function nothing() end\n");
            text.Append("local function none() return nil end\n");

            // Levels has the implicit conversion of one value for every level (ManaCost = 60), which a constructor runs again in
            // the game: it gives nil, as the methods that make levels do, since the setters do nothing.
            text.Append("local function generic() return {} end\n");
            text.Append("local function levels() return { op_Implicit = none } end\n");
            foreach (var generic in Generics)
            {
                text.Append(ObjectsNamespace).Append('.').Append(generic).Append(generic == LevelsGeneric ? " = levels\n" : " = generic\n");
            }

            foreach (var group in used.Where(one => one.InObjects).GroupBy(one => NamespaceOf(one.FullName)).OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                text.Append("System.namespace(\"").Append(group.Key).Append("\", function (namespace)\n");
                foreach (var one in group)
                {
                    WriteClass(text, one);
                }

                text.Append("end)\n");
            }

            if (leftOut != null)
            {
                text.Append(LeftOutClasses.Lua(leftOut));
            }

            text.Append(LibraryEnd).Append('\n');
            return text.ToString();
        }

        /// <summary>
        /// Adds the used classes of <c>Moonwell.Objects</c> to the types of <c>System.init</c>: each right after the class of the runtime
        /// its kind base inherits, bases first. Then each of the map's object classes CSharp.lua left out, right after its base.
        /// </summary>
        /// <param name="script">The compiled script.</param>
        /// <param name="used">The used classes.</param>
        /// <param name="leftOut">The map's object classes CSharp.lua left out (<see cref="LeftOutClasses"/>), each with its base's full name; none when null.</param>
        /// <returns>The script with the classes in its types.</returns>
        /// <exception cref="BuildException">The script has no types list, or it lacks the class of the runtime a kind base inherits, or the base of a class left out.</exception>
        public static string AddToInit(string script, IReadOnlyList<UsedClass> used, IReadOnlyDictionary<string, string>? leftOut = null)
        {
            if (!used.Any(one => one.InObjects) && (leftOut == null || leftOut.Count == 0))
            {
                return script;
            }

            var init = script.IndexOf("System.init({", StringComparison.Ordinal);
            var open = init < 0 ? -1 : script.IndexOf("types = {", init, StringComparison.Ordinal);
            if (open < 0)
            {
                throw new BuildException("the compiled script has no System.init types list");
            }

            open += "types = {".Length;
            var close = script.IndexOf('}', open);
            var block = script.Substring(open, close - open);
            var names = Regex.Matches(block, "\"([^\"]+)\"").Select(match => match.Groups[1].Value).ToList();
            var first = Regex.Match(block, "(\\r?\\n)([ \\t]*)\"");
            var newline = first.Success ? first.Groups[1].Value : "\n";
            var indent = first.Success ? first.Groups[2].Value : "      ";
            var closing = Regex.Match(block, "\\r?\\n([ \\t]*)$");

            var byName = used.ToDictionary(one => one.FullName, StringComparer.Ordinal);
            var after = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var one in used)
            {
                if (!one.InObjects)
                {
                    continue;
                }

                var anchor = RuntimeBaseOf(one, byName);
                var at = after.TryGetValue(anchor, out var last) ? names.IndexOf(last) : names.IndexOf(anchor);
                if (at < 0)
                {
                    throw new BuildException($"the compiled script's System.init does not list {anchor}, which {one.FullName} inherits");
                }

                names.Insert(at + 1, one.FullName);
                after[anchor] = one.FullName;
            }

            // A class outside Moonwell.Objects that inherits one of its classes, a package's above all, may stand before them: CSharp.lua
            // sees no base for it. Each one before the last of them moves to just after it, keeping their order; one after it stays.
            var lastStub = names.FindLastIndex(name => byName.TryGetValue(name, out var one) && one.InObjects);
            var later = new HashSet<string>(used.Where(one => !one.InObjects).Select(one => LuaName(one.FullName)), StringComparer.Ordinal);
            var moving = names.Take(lastStub + 1).Where(later.Contains).ToList();
            if (moving.Count > 0)
            {
                names.RemoveAll(name => moving.Contains(name));
                names.InsertRange(names.FindLastIndex(name => byName.TryGetValue(name, out var one) && one.InObjects) + 1, moving);
            }

            // A class left out comes right after its base, which is a stub, a class of the runtime or one of the map's CSharp.lua
            // compiled; no class inherits it (LeftOutClasses.Find).
            if (leftOut != null && leftOut.Count > 0)
            {
                var children = leftOut.GroupBy(entry => entry.Value, StringComparer.Ordinal)
                    .ToDictionary(group => group.Key, group => group.Select(entry => entry.Key).OrderBy(name => name, StringComparer.Ordinal).ToList(), StringComparer.Ordinal);
                var listed = names.ToHashSet(StringComparer.Ordinal);
                var missing = children.Keys.Where(name => !listed.Contains(name)).OrderBy(name => name, StringComparer.Ordinal).FirstOrDefault();
                if (missing != null)
                {
                    throw new BuildException($"the compiled script's System.init does not list {missing}, which {children[missing][0]} inherits");
                }

                names = names.SelectMany(name => children.TryGetValue(name, out var those) ? those.Prepend(name) : new[] { name }).ToList();
            }

            var list = new StringBuilder();
            for (var i = 0; i < names.Count; i++)
            {
                list.Append(newline).Append(indent).Append('"').Append(names[i]).Append('"');
                if (i < names.Count - 1)
                {
                    list.Append(',');
                }
            }

            list.Append(newline).Append(closing.Success ? closing.Groups[1].Value : string.Empty);
            return script.Substring(0, open) + list + script.Substring(close);
        }

        // A class's name in System.init: a generic class's arity after an underscore (Summon_1), as CSharp.lua writes it.
        private static string LuaName(string fullName)
        {
            return fullName.Replace('`', '_');
        }

        /// <summary>
        /// Appends <c>MoonwellObjectValues</c> to the script: for each used class that has an object (a declared class or a standard
        /// class), the values of the fields its chain declares whose getter the compiled code calls, and every shared field of its
        /// kind (the core's members read them through the kind base's hooks, which the scan of getters cannot tell from the core's
        /// own live reads). A declared class has its changed values, else its standard root's; a standard class its type's as the
        /// map's World Editor changes it, unless a class of the map's replaces the type, else its standard values. A hero's
        /// most life, most mana and starting mana are its totals, as its MaxLife, MaxMana and Mana read them. Lists and references
        /// hold the objects' ids; a field with no value has its type's default, a string the empty text.
        /// When the map reads <c>Default</c> (<see cref="DeclarationSet.TypeFields"/>), appends <c>MoonwellTypeValues</c> too: by type
        /// id, the shared fields the map's code reads of every unit, hero and item type of the data set, of every type the map makes
        /// or changes in World Editor and of every class of the map, which a type's default object with no class of the map's reads.
        /// When the map calls <c>IsTree</c> or references the interactions package (<paramref name="trees"/>), appends
        /// <c>MoonwellTrees</c>: the ids of the destructable types whose "Targeted As" holds tree, which <c>IsTree</c> reads.
        /// </summary>
        /// <param name="script">The compiled script, with the library before its compiled code; the fields read are found after the library.</param>
        /// <param name="declarations">The used classes, the declared objects, the map's hero bonuses and the fields read of a type's default object.</param>
        /// <param name="ids">The object id of each declared class, and of each standard class the declarations name.</param>
        /// <param name="standard">The standard data.</param>
        /// <param name="set">The tables standard values are read from (<see cref="GameData.ValueSet"/>): null for the base tables.</param>
        /// <param name="mapTypes">The types the map makes or changes in World Editor (<see cref="MapTypes.Read"/>).</param>
        /// <param name="trees">Whether the map calls IsTree or references the interactions package, which reads the table of tree types.</param>
        /// <param name="stock">The map class's <c>StockAssets</c> setting; null for <c>None</c>: a unit's or item's look value (<see cref="Moonwell.GameData.ClassicLooks"/>) the class does not set is the Classic one where the build writes it beside the Classic model.</param>
        /// <returns>The script with the values table at its end.</returns>
        /// <exception cref="BuildException">A declared list or reference names a class that has no object id.</exception>
        public static string Values(
            string script,
            DeclarationSet declarations,
            IReadOnlyDictionary<string, string> ids,
            StandardData standard,
            string? set,
            IReadOnlyList<MapType> mapTypes,
            bool trees = false,
            StockAssets? stock = null)
        {
            var used = declarations.Used;
            var read = GettersCalled(script);
            var byName = used.ToDictionary(one => one.FullName, StringComparer.Ordinal);
            var objects = declarations.Objects.ToDictionary(one => one.ClassName, StringComparer.Ordinal);
            var none = new Dictionary<string, object?>(StringComparer.Ordinal);
            var edited = EditedStandardTypes(declarations, ids, mapTypes);
            var text = new StringBuilder(script);
            if (script.Length > 0 && script[script.Length - 1] != '\n')
            {
                text.Append('\n');
            }

            text.Append("MoonwellObjectValues = {\n");
            foreach (var one in used.OrderBy(one => one.FullName, StringComparer.Ordinal))
            {
                string root;
                IReadOnlyDictionary<string, object?> changed;
                if (objects.TryGetValue(one.FullName, out var declaredObject))
                {
                    root = declaredObject.StandardRoot;
                    changed = declaredObject.Changed;
                }
                else if (one.StandardId != null)
                {
                    root = one.StandardId;
                    changed = edited.GetValueOrDefault(one.StandardId) ?? none;
                }
                else
                {
                    continue;
                }

                var reader = new FieldValues(one.FullName, one.Kind, root, changed, ids, standard, set, stock);
                var entries = new SortedDictionary<string, string>(StringComparer.Ordinal);
                for (var chain = one; chain != null; chain = byName.GetValueOrDefault(chain.BaseFullName))
                {
                    foreach (var field in chain.Fields)
                    {
                        if (read.Contains("get" + field.Property) && !entries.ContainsKey(field.FieldId))
                        {
                            entries[field.FieldId] = reader.Literal(field);
                        }
                    }

                    foreach (var field in chain.Shared)
                    {
                        entries[field.FieldId] = SharedLiteral(reader, one.Kind, field.FieldId, declarations.Bonus);
                    }
                }

                text.Append("  [").Append(Quote(one.FullName)).Append("] = ");
                AppendEntries(text, entries);
                text.Append(",\n");
            }

            text.Append("}\n");
            if (declarations.TypeFields.Count > 0)
            {
                AppendTypeValues(text, declarations, ids, standard, set, mapTypes, stock);
            }

            if (trees)
            {
                AppendTrees(text, declarations, ids, standard, set, mapTypes);
            }

            return text.ToString();
        }

        /// <summary>
        /// The shared fields the map's code may read of a type's default object, by kind (<c>unit</c>, <c>hero</c>, <c>item</c>): the
        /// fields whose live members' getters the map's assembly, or a library of its own, names. Empty when they name no
        /// <c>Default</c> nor <c>Default&lt;T&gt;()</c>, so that a map that never reads one gets no table of the types' values.
        /// </summary>
        /// <param name="map">The map assembly, whose methods are read.</param>
        /// <param name="objects">The map's copy of <c>Moonwell.Objects</c>.</param>
        /// <param name="assemblyPath">The map assembly's file, whose metadata holds the member references.</param>
        /// <returns>The field ids of each kind that has any, in ordinal order.</returns>
        internal static IReadOnlyDictionary<string, IReadOnlyList<string>> TypeFields(Assembly map, Assembly objects, string assemblyPath)
        {
            var getters = new HashSet<string>(StringComparer.Ordinal);
            var readsDefault = false;

            // The map's own methods, but the constructors of its object classes: a class's constructor sets and reads its own Default,
            // which is the class's values, not a type's.
            foreach (var type in map.GetTypes())
            {
                foreach (var method in type.GetMethods(AllMembers).Concat<MethodBase>(type.GetConstructors(AllMembers)))
                {
                    var declares = SetterScan.Declares(method);
                    foreach (var (code, token) in SetterScan.Instructions(method))
                    {
                        if ((code != OpCodes.Call && code != OpCodes.Callvirt) || SetterScan.Resolve(method, token) is not { DeclaringType: { } owner } target)
                        {
                            continue;
                        }

                        var parent = (owner.IsGenericType ? owner.GetGenericTypeDefinition() : owner).FullName!;
                        Note(parent, target.Name, declares, getters, ref readsDefault);
                    }
                }
            }

            // A library of the map's own declares no object class.
            foreach (var path in CompiledFiles.MapAssemblies(assemblyPath).Skip(1))
            {
                using var pe = new PEReader(new MemoryStream(File.ReadAllBytes(path)));
                var reader = pe.GetMetadataReader();
                foreach (var handle in reader.MemberReferences)
                {
                    var member = reader.GetMemberReference(handle);
                    if (member.Parent.Kind != HandleKind.TypeReference)
                    {
                        continue;
                    }

                    var parentHandle = (TypeReferenceHandle)member.Parent;
                    var parent = TypeNameIn(reader, parentHandle, RuntimeAssemblyName) ?? TypeNameIn(reader, parentHandle, Declarations.ObjectsAssemblyName);
                    if (parent != null)
                    {
                        Note(parent, reader.GetString(member.Name), false, getters, ref readsDefault);
                    }
                }
            }

            var fields = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            if (!readsDefault)
            {
                return fields;
            }

            foreach (var (kind, kindBase, owners) in TypeKinds)
            {
                var read = SharedFieldsOf(kind)
                    .Where(field => owners.Any(owner => getters.Contains(owner + "." + field.Property)))
                    .Select(field => field.FieldId)
                    .ToList();
                if (read.Count > 0)
                {
                    fields[kind] = read;
                }
            }

            return fields;
        }

        // A call of a member of a type: a getter is a field read, and one of the members that give a default object is a read of one.
        private static void Note(string owner, string name, bool declares, HashSet<string> getters, ref bool readsDefault)
        {
            if (!declares)
            {
                readsDefault |= DefaultOwners.Contains(owner) && DefaultMembers.Contains(name);
            }

            // An unset Unit.Scale reads the type's default (usca) outside Local.For, so a map that reads it needs the table too.
            if (!declares && name == "get_Scale" && owner is "Moonwell.Unit" or "Moonwell.Hero")
            {
                readsDefault = true;
            }

            if (name.StartsWith("get_", StringComparison.Ordinal))
            {
                getters.Add(owner + "." + name.Substring(4));
            }
        }

        // The changes the map's World Editor makes to standard types, by id, but to those a class of the map's has the id of: the
        // object files keep the class's object there (ObjectFiles), so the class wins. A new type of World Editor's is not one, and
        // a declared class based on a standard type reads its standard values, as the game does.
        private static Dictionary<string, IReadOnlyDictionary<string, object?>> EditedStandardTypes(
            DeclarationSet declarations,
            IReadOnlyDictionary<string, string> ids,
            IReadOnlyList<MapType> mapTypes)
        {
            var declared = new HashSet<string>(StringComparer.Ordinal);
            foreach (var one in declarations.Objects)
            {
                if (ids.TryGetValue(one.ClassName, out var id))
                {
                    declared.Add(id);
                }
            }

            var edited = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal);
            foreach (var type in mapTypes)
            {
                if (type.Id == type.Root && !declared.Contains(type.Id))
                {
                    edited[type.Id] = type.Changed;
                }
            }

            return edited;
        }

        // A shared field's value: a hero's most life, most mana and starting mana as its totals.
        private static string SharedLiteral(FieldValues reader, string kind, string field, HeroBonus bonus)
        {
            return kind == "hero" && HeroBonus.AttributeOf(field) != null ? reader.Total(field, bonus) : reader.Literal(new UsedField(field, field, "value"));
        }

        // A table of entries: { ["uhpm"] = 420, ["unam"] = "Footman" }, or {} for none.
        private static void AppendEntries(StringBuilder text, IReadOnlyDictionary<string, string> entries)
        {
            text.Append('{');
            var separator = " ";
            foreach (var entry in entries)
            {
                text.Append(separator).Append('[').Append(Quote(entry.Key)).Append("] = ").Append(entry.Value);
                separator = ", ";
            }

            text.Append(entries.Count > 0 ? " }" : "}");
        }

        // MoonwellTypeValues: the standard types first, then the types the map makes or changes in World Editor, then the map's
        // classes, which win where they have the id of either. A World Editor type reads its root's standard values where it
        // changes none, as the game does: a new type based on hfoo has the standard footman's, not the map's change to hfoo.
        private static void AppendTypeValues(
            StringBuilder text,
            DeclarationSet declarations,
            IReadOnlyDictionary<string, string> ids,
            StandardData standard,
            string? set,
            IReadOnlyList<MapType> mapTypes,
            StockAssets? stock = null)
        {
            var none = new Dictionary<string, object?>(StringComparer.Ordinal);
            var types = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal);
            void Add(string id, string name, string kind, string root, IReadOnlyDictionary<string, object?> changed)
            {
                if (!declarations.TypeFields.TryGetValue(kind, out var fields))
                {
                    return;
                }

                var reader = new FieldValues(name, kind, root, changed, ids, standard, set, stock);
                var entries = new SortedDictionary<string, string>(StringComparer.Ordinal);
                foreach (var field in fields)
                {
                    entries[field] = SharedLiteral(reader, kind, field, declarations.Bonus);
                }

                types[id] = entries;
            }

            // The generator's rule: a unit whose id starts with a capital letter is a hero.
            foreach (var id in standard.Ids("unit"))
            {
                Add(id, id, char.IsUpper(id[0]) ? "hero" : "unit", id, none);
            }

            foreach (var id in standard.Ids("item"))
            {
                Add(id, id, "item", id, none);
            }

            foreach (var one in mapTypes)
            {
                Add(one.Id, one.Id, one.Kind, one.Root, one.Changed);
            }

            foreach (var one in declarations.Objects)
            {
                if (one.Kind is "unit" or "hero" or "item")
                {
                    Add(ids[one.ClassName], one.ClassName, one.Kind, one.StandardRoot, one.Changed);
                }
            }

            text.Append("MoonwellTypeValues = {\n");
            foreach (var type in types)
            {
                text.Append("  [").Append(FourCC(type.Key).ToString(CultureInfo.InvariantCulture)).Append("] = ");
                AppendEntries(text, type.Value);
                text.Append(",\n");
            }

            text.Append("}\n");
        }

        // MoonwellTrees = { [typeId] = true }: every destructable type whose "Targeted As" (btar) holds tree, from the same data
        // as the type values: the standard types, then the types the map makes or changes in World Editor, then the map's classes,
        // which win where they have the id of either. The tree bit is the one the field's choice gives the text "tree".
        private static void AppendTrees(
            StringBuilder text,
            DeclarationSet declarations,
            IReadOnlyDictionary<string, string> ids,
            StandardData standard,
            string? set,
            IReadOnlyList<MapType> mapTypes)
        {
            var targeted = new UsedField(TargetedAs, TargetedAs, "value");
            var tree = standard.Fields("destructable").FirstOrDefault(field => field.Id == TargetedAs)?.Choice?.Number("tree") ?? 0;
            var none = new Dictionary<string, object?>(StringComparer.Ordinal);
            var types = new SortedDictionary<string, bool>(StringComparer.Ordinal);
            void Add(string id, string name, string root, IReadOnlyDictionary<string, object?> changed)
            {
                var reader = new FieldValues(name, "destructable", root, changed, ids, standard, set);
                types[id] = (int.Parse(reader.Literal(targeted), CultureInfo.InvariantCulture) & tree) != 0;
            }

            if (tree != 0)
            {
                foreach (var id in standard.Ids("destructable"))
                {
                    Add(id, id, id, none);
                }

                foreach (var one in mapTypes)
                {
                    if (one.Kind == "destructable")
                    {
                        Add(one.Id, one.Id, one.Root, one.Changed);
                    }
                }

                foreach (var one in declarations.Objects)
                {
                    if (one.Kind == "destructable")
                    {
                        Add(ids[one.ClassName], one.ClassName, one.StandardRoot, one.Changed);
                    }
                }
            }

            text.Append("MoonwellTrees = {\n");
            foreach (var type in types)
            {
                if (type.Value)
                {
                    text.Append("  [").Append(FourCC(type.Key).ToString(CultureInfo.InvariantCulture)).Append("] = true,\n");
                }
            }

            text.Append("}\n");
        }

        /// <summary>A Lua string literal.</summary>
        internal static string Quote(string value)
        {
            var text = new StringBuilder("\"");
            foreach (var character in value)
            {
                switch (character)
                {
                    case '\\':
                        text.Append("\\\\");
                        break;
                    case '"':
                        text.Append("\\\"");
                        break;
                    case '\n':
                        text.Append("\\n");
                        break;
                    case '\r':
                        text.Append("\\r");
                        break;
                    default:
                        if (character < ' ' || character == '\x7f')
                        {
                            text.Append('\\').Append(((int)character).ToString("D3", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            text.Append(character);
                        }

                        break;
                }
            }

            return text.Append('"').ToString();
        }

        /// <summary>The object id as a number, the first character the highest byte, as <c>ObjectTypes.FourCC</c> makes it.</summary>
        internal static int FourCC(string id)
        {
            return ((id[0] * 256 + id[1]) * 256 + id[2]) * 256 + id[3];
        }

        private static void Add(Type type, List<UsedClass> used, HashSet<string> seen, IReadOnlyDictionary<string, HashSet<string>> members, ISet<Type> enums)
        {
            var name = MapClasses.Describe(type);
            if (seen.Contains(name))
            {
                return;
            }

            seen.Add(name);
            var kindBase = IsKindBase(type) ? type : Declarations.KindBaseOf(type)!;
            if (type != kindBase)
            {
                Add(type.BaseType!, used, seen, members, enums);
            }

            var inObjects = type.Assembly.GetName().Name == Declarations.ObjectsAssemblyName;
            IReadOnlySet<string> names = members.TryGetValue(name, out var referenced) ? referenced : new HashSet<string>();
            if (inObjects)
            {
                ObjectStubs.AddEnums(type, names, enums);
            }

            var kind = Declarations.KindOfBase[kindBase.FullName!];

            // The class's own Fields, the type of its Default, and the names the map's assembly gives of it.
            var fields = inObjects ? type.GetNestedType("Fields", BindingFlags.Public | BindingFlags.DeclaredOnly) : null;
            IReadOnlySet<string> fieldNames = members.TryGetValue(name + ".Fields", out var named) ? named : new HashSet<string>();
            if (fields != null)
            {
                ObjectStubs.AddEnums(fields, fieldNames, enums);
            }

            var shared = inObjects && type == kindBase ? SharedFieldsOf(kind) : Array.Empty<UsedField>();
            used.Add(new UsedClass(
                name,
                MapClasses.Describe(type.BaseType!),
                kind,
                Declarations.StandardIdOf(type),
                inObjects,
                fields != null ? FieldsOf(fields, fieldNames) : Array.Empty<UsedField>(),
                inObjects ? ObjectStubs.Methods(type, names) : Array.Empty<UsedMethod>(),
                inObjects ? ObjectStubs.Class(type, names, fieldNames) : string.Empty,
                shared,
                !inObjects && type.GetCustomAttributesData().Any(data => data.AttributeType.FullName == "Moonwell.PooledAttribute"),
                fields != null ? ObjectStubs.Methods(fields, fieldNames) : Array.Empty<UsedMethod>()));
        }

        // The shared fields of a kind (SharedFields), each by its live member's name, in id order. A hero has the unit's and its attributes.
        private static IReadOnlyList<UsedField> SharedFieldsOf(string kind)
        {
            var shared = kind switch
            {
                "unit" or "hero" => Moonwell.GameData.SharedFields.Of(Moonwell.GameData.Kind.Unit),
                "item" => Moonwell.GameData.SharedFields.Of(Moonwell.GameData.Kind.Item),
                "destructable" => Moonwell.GameData.SharedFields.Of(Moonwell.GameData.Kind.Destructable),
                _ => new Dictionary<string, string>(),
            };
            return shared.Where(entry => kind != "unit" || !HeroAttributes.Contains(entry.Key)).Select(entry => new UsedField(entry.Value, entry.Key, "value")).OrderBy(field => field.FieldId, StringComparer.Ordinal).ToList();
        }

        // The reflection name of a type a reference names in an assembly, such as Moonwell.Objects (a nested type after a +); null
        // for a type of another assembly.
        private static string? TypeNameIn(MetadataReader reader, TypeReferenceHandle handle, string assembly)
        {
            var reference = reader.GetTypeReference(handle);

            // A nested class (Moonwell.Objects.Human+Units+Paladin) is referenced through the class it is nested in.
            if (reference.ResolutionScope.Kind == HandleKind.TypeReference)
            {
                var outer = TypeNameIn(reader, (TypeReferenceHandle)reference.ResolutionScope, assembly);
                return outer == null ? null : outer + "+" + reader.GetString(reference.Name);
            }

            if (reference.ResolutionScope.Kind != HandleKind.AssemblyReference)
            {
                return null;
            }

            var scope = reader.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
            if (reader.GetString(scope.Name) != assembly)
            {
                return null;
            }

            var space = reader.GetString(reference.Namespace);
            var name = reader.GetString(reference.Name);
            return space.Length == 0 ? name : space + "." + name;
        }

        private static List<UsedField> FieldsOf(Type type, IReadOnlySet<string> names)
        {
            var fields = new List<UsedField>();
            var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(property => names.Contains(property.Name))
                .OrderBy(property => property.MetadataToken);
            foreach (var property in properties)
            {
                var attribute = property.GetCustomAttributesData().FirstOrDefault(data => data.AttributeType.FullName == FieldAttributeName);
                if (attribute == null)
                {
                    continue;
                }

                var generic = property.PropertyType.IsGenericType ? property.PropertyType.GetGenericTypeDefinition().FullName : null;
                var access = generic switch
                {
                    "Moonwell.Objects.Levels`1" when property.PropertyType.GetGenericArguments()[0] is { IsGenericType: true } element
                        && element.GetGenericTypeDefinition().FullName == "Moonwell.Objects.ObjectRef`1" => "reflevels",
                    "Moonwell.Objects.Levels`1" => "levels",
                    "Moonwell.Objects.ObjectList`1" => "list",
                    "Moonwell.Objects.ObjectRef`1" => "ref",
                    _ => "value",
                };
                fields.Add(new UsedField(property.Name, (string)attribute.ConstructorArguments[0].Value!, access));
            }

            return fields;
        }

        private static bool IsKindBase(Type type)
        {
            return type.FullName != null && Declarations.KindOfBase.ContainsKey(type.FullName);
        }

        private static void WriteClass(StringBuilder text, UsedClass one)
        {
            text.Append("  namespace.class(\"").Append(one.FullName.Substring(NamespaceOf(one.FullName).Length + 1)).Append("\", function (namespace)\n");
            text.Append("    return {\n");
            text.Append("      base = function (out)\n");
            text.Append("        return { out.").Append(one.BaseFullName).Append(" }\n");
            text.Append("      end");
            foreach (var method in one.Methods)
            {
                // DefaultOf<T>() takes the class as its first argument, as CSharp.lua passes a method's type arguments.
                text.Append(",\n      ").Append(method.LuaName).Append(method.Void ? " = nothing" : method.LuaName.StartsWith("DefaultOf", StringComparison.Ordinal) ? " = function (class) return MoonwellDefault(class) end" : " = none");
            }

            // The class's Default: its getters read the class's values (MoonwellField in moonwell.lua) and its setters and methods do nothing,
            // as the values are written into the object files. MoonwellDefault finds the table in the class or the first class under it.
            if (one.Fields.Count > 0 || (one.FieldMethods?.Count ?? 0) > 0)
            {
                text.Append(",\n      MoonwellFields = {");
                var separator = "\n";
                foreach (var method in one.FieldMethods ?? Array.Empty<UsedMethod>())
                {
                    text.Append(separator).Append("        ").Append(method.LuaName).Append(method.Void ? " = nothing" : " = none");
                    separator = ",\n";
                }

                foreach (var field in one.Fields)
                {
                    text.Append(separator).Append("        get").Append(field.Property).Append(" = function (this) return MoonwellField(this, ")
                        .Append(Quote(field.FieldId)).Append(", ").Append(Quote(field.Access)).Append(") end");
                    separator = ",\n";
                    if (field.Access is "value" or "levels")
                    {
                        text.Append(",\n        set").Append(field.Property).Append(" = nothing");
                    }
                }

                text.Append("\n      }");
            }

            // A unit's or an item's default object, which the core reads where the type has a class of the map's: the class's.
            if (one.Shared.Count > 0 && one.Kind is "unit" or "hero" or "item")
            {
                text.Append(",\n      MoonwellKind = \"").Append(one.Kind == "hero" ? "HeroDefault" : one.Kind == "item" ? "ItemDefault" : "UnitDefault").Append("\"");
                text.Append(",\n      DeclaredDefault = function (this) return MoonwellDefault(getmetatable(this)) end");
            }

            text.Append("\n    }\n");
            text.Append("  end)\n");
        }

        // The class of the runtime at the top of a used class's chain in Moonwell.Objects, such as Moonwell.Hero.
        private static string RuntimeBaseOf(UsedClass one, IReadOnlyDictionary<string, UsedClass> byName)
        {
            var chain = one;
            while (byName.TryGetValue(chain.BaseFullName, out var parent) && parent.InObjects)
            {
                chain = parent;
            }

            return chain.BaseFullName;
        }

        private static string NamespaceOf(string fullName)
        {
            var dot = fullName.LastIndexOf('.');
            return dot < 0 ? string.Empty : fullName.Substring(0, dot);
        }

        // The getter names the compiled code holds: the script after the objects' library, whose own getters are left out. A
        // release build writes no header before the compiled code, so the library's last line marks where it starts.
        private static HashSet<string> GettersCalled(string script)
        {
            var end = script.IndexOf(LibraryEnd, StringComparison.Ordinal);
            var code = end < 0 ? script : script.Substring(end + LibraryEnd.Length);
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match match in Getter.Matches(code))
            {
                names.Add(match.Value);
            }

            return names;
        }
    }
}
