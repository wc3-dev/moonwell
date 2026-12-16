using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;

namespace Moonwell.Build
{
    /// <summary>Reads the objects a map declares by constructing their classes on .NET.</summary>
    public static class Declarations
    {
        internal const string ObjectsAssemblyName = "Moonwell.Objects";
        private const string StandardAttributeName = "Moonwell.Objects.StandardAttribute";
        private const string ReplacesAttributeName = "Moonwell.Objects.ReplacesAttribute";
        private const string ObjectIdAttributeName = "Moonwell.Objects.ObjectIdAttribute";

        internal static readonly Dictionary<string, string> KindOfBase = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Moonwell.Objects.StandardUnit"] = "unit",
            ["Moonwell.Objects.StandardHero"] = "hero",
            ["Moonwell.Objects.StandardItem"] = "item",
            ["Moonwell.Objects.StandardDestructable"] = "destructable",
            ["Moonwell.Objects.StandardDoodad"] = "doodad",
            ["Moonwell.Objects.StandardAbility"] = "ability",
            ["Moonwell.Objects.StandardBuff"] = "buff",
            ["Moonwell.Objects.StandardUpgrade"] = "upgrade",
        };

        /// <summary>Tells whether the built assembly, or a library of its own (<see cref="CompiledFiles.MapAssemblies"/>), references <c>Moonwell.Objects</c>, read from their metadata without loading them, or the map depends on a Moonwell package whose classes inherit its (<see cref="ObjectPackagePaths"/>).</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        /// <returns>True when one of them references the library.</returns>
        public static bool UsesObjects(string assemblyPath)
        {
            return References(assemblyPath, ObjectsAssemblyName) || ObjectPackagePaths(assemblyPath).Count > 0;
        }

        /// <summary>
        /// The Moonwell packages beside the map's assembly, other than <c>Moonwell.Objects</c>, that reference it (the spell templates,
        /// on Channel) and that the map depends on, by its <c>deps.json</c>, which <c>dotnet build</c> writes from the project's
        /// references whatever the code uses of them: CSharp.lua compiles such a package's classes either way.
        /// </summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        /// <returns>The packages' paths, in name order.</returns>
        public static List<string> ObjectPackagePaths(string assemblyPath)
        {
            var assembly = Path.GetFullPath(assemblyPath);
            var deps = Path.ChangeExtension(assembly, ".deps.json");
            var found = new List<string>();
            if (!File.Exists(deps))
            {
                return found;
            }

            var listed = File.ReadAllText(deps);
            foreach (var path in Directory.GetFiles(Path.GetDirectoryName(assembly)!, "Moonwell.*.dll").OrderBy(path => path, StringComparer.Ordinal))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                // A library is listed in deps.json as "Name/Version".
                if (name != ObjectsAssemblyName && listed.Contains("\"" + name + "/", StringComparison.Ordinal) && CompiledFiles.ReferencedAssemblies(path).Contains(ObjectsAssemblyName))
                {
                    found.Add(path);
                }
            }

            return found;
        }

        /// <summary>Whether a map's built assembly, or a library of its own (<see cref="CompiledFiles.MapAssemblies"/>), references an assembly by name; the compiler keeps only the references the code uses.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        /// <param name="assemblyName">The name of the referenced assembly, such as <c>Moonwell.Damage</c>.</param>
        public static bool References(string assemblyPath, string assemblyName)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(path => CompiledFiles.ReferencedAssemblies(path).Contains(assemblyName));
        }

        /// <summary>Whether a map depends on a package: its code or a library of its own, or a package it uses, references it (<see cref="Needs"/>), or its project or package references list it in the map's <c>deps.json</c>, whatever the code names of it. For a package whose use the code cannot show, as the stats package's, which acts on core's stats.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        /// <param name="assemblyName">The package's assembly name, such as <c>Moonwell.Stats</c>.</param>
        public static bool Depends(string assemblyPath, string assemblyName)
        {
            if (Needs(assemblyPath, assemblyName))
            {
                return true;
            }

            var deps = Path.ChangeExtension(Path.GetFullPath(assemblyPath), ".deps.json");
            return File.Exists(deps) && File.ReadAllText(deps).Contains("\"" + assemblyName + "/", StringComparison.Ordinal);
        }

        /// <summary>Whether a package must be installed for a map: its code or a library of its own references it, or another package it uses does (the terrain under the spell templates), which the map's assembly does not show.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        /// <param name="assemblyName">The package's assembly name, such as <c>Moonwell.Terrain</c>.</param>
        public static bool Needs(string assemblyPath, string assemblyName)
        {
            return CompiledFiles.UsedPackages(assemblyPath).Contains(assemblyName);
        }

        /// <summary>
        /// Whether a map's built assembly, or a library of its own (<see cref="CompiledFiles.MapAssemblies"/>), has a type reference
        /// to a type, read from its metadata without loading it. The compiler keeps a reference for each type the code names, calls a
        /// member of, implements or has in a signature it calls.
        /// </summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        /// <param name="ns">The namespace of the type, such as <c>Moonwell</c>.</param>
        /// <param name="name">The name of the type, such as <c>Mouse</c>.</param>
        public static bool ReferencesType(string assemblyPath, string ns, string name)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(path => HasTypeReference(path, ns, name));
        }

        /// <summary>Whether a map's code, or a library of the map's own, references a member of a type by name: a call of a method, a property or a field.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        /// <param name="ns">The namespace of the type, such as <c>Moonwell</c>.</param>
        /// <param name="type">The name of the type that declares the member, such as <c>Ability</c>.</param>
        /// <param name="member">The member's name, such as <c>CanTarget</c>.</param>
        public static bool ReferencesMember(string assemblyPath, string ns, string type, string member)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(path => HasMemberReference(path, ns, type, member));
        }

        private static bool HasMemberReference(string assemblyPath, string ns, string type, string member)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new PEReader(stream);
            var metadata = pe.GetMetadataReader();
            foreach (var handle in metadata.MemberReferences)
            {
                var reference = metadata.GetMemberReference(handle);
                if (reference.Parent.Kind != HandleKind.TypeReference || metadata.GetString(reference.Name) != member)
                {
                    continue;
                }

                var parent = metadata.GetTypeReference((TypeReferenceHandle)reference.Parent);
                if (metadata.GetString(parent.Name) == type && metadata.GetString(parent.Namespace) == ns)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasTypeReference(string assemblyPath, string ns, string name)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new PEReader(stream);
            var metadata = pe.GetMetadataReader();
            foreach (var handle in metadata.TypeReferences)
            {
                var reference = metadata.GetTypeReference(handle);
                if (metadata.GetString(reference.Name) == name && metadata.GetString(reference.Namespace) == ns)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Loads the built assembly, constructs every declared object class and collects what each changed from its standard object.</summary>
        /// <param name="assemblyPath">The map's built assembly; <c>Moonwell.Objects.dll</c> is beside it.</param>
        /// <param name="project">The map project; lines in messages are relative to its folder.</param>
        /// <param name="standard">The standard values.</param>
        /// <param name="set">The tables that fields a class leaves unset read (<see cref="GameData.ValueSet"/>): null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <returns>The declared objects, ordered by class name, the ids of the standard classes their lists and references name, the classes the map's Lua uses, the hero bonuses and the fields read of a type's default object; all empty when the map does not use <c>Moonwell.Objects</c>.</returns>
        /// <exception cref="BuildException">A constructor calls the game or throws, a declared field is set outside a constructor, a hero's total or level is not one it can start with, or <c>[Replaces]</c> is misused.</exception>
        public static DeclarationSet Read(string assemblyPath, MapProject project, StandardData standard, string? set)
        {
            if (!File.Exists(assemblyPath))
            {
                throw new BuildException($"the built assembly does not exist: {assemblyPath}");
            }

            var context = new MapLoadContext(Path.GetDirectoryName(Path.GetFullPath(assemblyPath))!);
            try
            {
                return ReadIn(context, assemblyPath, project, standard, set);
            }
            finally
            {
                context.Unload();
            }
        }

        // Object classes are read from the map's assembly only, so one a library of its own declares would be left out of the map.
        private static void CheckLibraries(MapLoadContext context, string assemblyPath)
        {
            foreach (var path in CompiledFiles.MapAssemblies(assemblyPath).Skip(1))
            {
                var library = context.LoadFromAssemblyName(new AssemblyName(Path.GetFileNameWithoutExtension(path)));
                var declared = library.GetTypes().Where(IsDeclaredClass).OrderBy(MapClasses.Describe, StringComparer.Ordinal).FirstOrDefault();
                if (declared != null)
                {
                    throw new BuildException($"{MapClasses.Describe(declared)} in the library {library.GetName().Name} is an object class: the build reads object classes from the map's own project only, so declare it in the map's own project");
                }
            }
        }

        // Kept apart from Read so that nothing of the loaded assembly is on Read's frame when the context unloads.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static DeclarationSet ReadIn(MapLoadContext context, string assemblyPath, MapProject project, StandardData standard, string? set)
        {
            var map = context.Open(assemblyPath);
            SetterScan.Check(map);
            if (!UsesObjects(assemblyPath))
            {
                return new DeclarationSet(Array.Empty<DeclaredObject>(), new Dictionary<string, string>(), Array.Empty<UsedClass>(), string.Empty, new HeroBonus(0f, 0f), new Dictionary<string, IReadOnlyList<string>>());
            }

            CheckLibraries(context, assemblyPath);
            var objects = context.LoadFromAssemblyName(new AssemblyName(ObjectsAssemblyName));
            var used = ObjectLua.UsedClasses(project, map, objects, assemblyPath, out var support);

            var classNames = new Dictionary<string, string>(StringComparer.Ordinal);
            var standardClasses = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var type in objects.GetTypes().OrderBy(type => type.FullName, StringComparer.Ordinal))
            {
                var id = StandardIdOf(type);
                if (id != null)
                {
                    classNames.TryAdd(id, MapClasses.Describe(type));
                    standardClasses[MapClasses.Describe(type)] = id;
                }
            }

            var candidates = map.GetTypes()
                .Where(IsDeclaredClass)
                .OrderBy(type => MapClasses.Describe(type), StringComparer.Ordinal)
                .ToList();
            CheckReplaces(candidates);

            // A hero's MaxLife, MaxMana and Mana read in a constructor are its totals, by the map's gameplay constants (from the file the
            // built map holds). The data of a map with no objects has none, and reads them as its base fields.
            var bonus = ReferenceEquals(standard, StandardData.Empty) ? new HeroBonus(0f, 0f) : MapMisc.Read(MapMisc.FolderOf(project), standard.Misc(set));
            var standardValues = objects.GetType("Moonwell.Objects.StandardValues", true)!;
            var values = standardValues.GetProperty("Read", BindingFlags.Public | BindingFlags.Static)!;
            var heroBonus = standardValues.GetProperty("HeroBonus", BindingFlags.Public | BindingFlags.Static)!;
            values.SetValue(null, (Func<string, string, int, string?>)((id, field, level) => standard.Value(id, field, level, set)));
            heroBonus.SetValue(null, (Func<(float LifePerStrength, float ManaPerIntelligence)>)(() => (bonus.LifePerStrength, bonus.ManaPerIntelligence)));
            try
            {
                var comparer = new ChangedFields(standard, set, project, classNames, bonus);
                var declared = new List<DeclaredObject>();
                foreach (var type in candidates)
                {
                    declared.Add(Construct(type, comparer, project));
                }

                ObjectFiles.CheckInheritedBuffTooltips(declared, standard, set);
                var warnings = new List<string>();
                declared = GiveChannelOrders(declared, used, standard, set, project, comparer, warnings, standardClasses);

                var named = new SortedDictionary<string, string>(StringComparer.Ordinal);
                foreach (var one in declared)
                {
                    foreach (var reference in one.References)
                    {
                        if (standardClasses.TryGetValue(reference, out var standardId))
                        {
                            named[reference] = standardId;
                        }
                    }
                }

                return new DeclarationSet(declared, named, used, support, bonus, ObjectLua.TypeFields(map, objects, assemblyPath), warnings);
            }
            finally
            {
                values.SetValue(null, null);
                heroBonus.SetValue(null, null);
            }
        }

        /// <summary>
        /// Gives each declared class based on Channel that put no Base Order ID a base order of its own (<see cref="ChannelOrders"/>),
        /// as a Channel ability's order from code reaches only one of the Channel abilities of a unit that share it (seen 12-13). Orders
        /// the map sets, those of the stock abilities its code names and those of the source map's own Channel abilities are left out of
        /// what is given, and so, while the pool has others, those of the abilities of the unit types the map uses
        /// (<see cref="UnitAbilityOrders"/>). A class past the pool's end shares one, and a warning says which.
        /// </summary>
        private static List<DeclaredObject> GiveChannelOrders(List<DeclaredObject> declared, IReadOnlyList<UsedClass> used, StandardData standard, string? set, MapProject project, ChangedFields comparer, List<string> warnings, IReadOnlyDictionary<string, string> standardClasses)
        {
            var unset = declared.Where(one => one.Kind == "ability" && one.StandardRoot == "ANcl" && !one.OrderPut).Select(one => one.ClassName).ToList();
            if (unset.Count == 0)
            {
                return declared;
            }

            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var one in declared.Where(one => one.Kind == "ability" && one.StandardRoot == "ANcl" && one.OrderPut))
            {
                foreach (var entry in one.Changed.Where(entry => entry.Key == "Ncl6" || entry.Key.StartsWith("Ncl6:", StringComparison.Ordinal)))
                {
                    taken.Add(Convert.ToString(entry.Value, CultureInfo.InvariantCulture) ?? string.Empty);
                }
            }

            foreach (var one in used.Where(one => one.Kind == "ability" && one.StandardId != null))
            {
                var order = standard.Value(one.StandardId!, "aord", 0, set);
                if (!string.IsNullOrEmpty(order))
                {
                    taken.Add(order);
                }
            }

            foreach (var one in DummyType.MapAbilities(project.MapFolder).Where(one => one.StandardRoot == "ANcl"))
            {
                foreach (var entry in one.Changed.Where(entry => entry.Key == "Ncl6" || entry.Key.StartsWith("Ncl6:", StringComparison.Ordinal)))
                {
                    taken.Add(Convert.ToString(entry.Value, CultureInfo.InvariantCulture) ?? string.Empty);
                }
            }

            var shared = new List<string>();
            var given = ChannelOrders.Assign(unset, taken, shared, UnitAbilityOrders.Of(declared, used, standard, set, project, standardClasses));
            if (shared.Count > 0)
            {
                warnings.Add($"warning: the game's order strings that a Channel class can have as its Base Order ID ran out: {string.Join(", ", shared)} share one with another class, so two of them on one unit cannot both be ordered from code; set a BaseOrderID of its own on some of them");
            }

            var result = new List<DeclaredObject>();
            foreach (var one in declared)
            {
                if (!given.TryGetValue(one.ClassName, out var order))
                {
                    result.Add(one);
                    continue;
                }

                var changed = new SortedDictionary<string, object?>(one.Changed.ToDictionary(entry => entry.Key, entry => entry.Value), StringComparer.Ordinal);
                var levels = comparer.LevelsOf(one.Kind, one.StandardRoot, one.Changed);
                for (var level = 1; level <= Math.Max(levels, 1); level++)
                {
                    changed["Ncl6:" + level.ToString(CultureInfo.InvariantCulture)] = order;
                }

                result.Add(one with { Changed = changed });
            }

            return result;
        }

        private static DeclaredObject Construct(Type type, ChangedFields comparer, MapProject project)
        {
            var name = MapClasses.Describe(type);
            var kindBase = KindBaseOf(type)!;
            var kind = KindOfBase[kindBase.FullName!];
            var root = RootOf(type);
            if (root == null)
            {
                throw new BuildException($"{name} inherits {MapClasses.Describe(kindBase)} without a standard object; inherit one of the standard classes");
            }

            var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (constructor == null)
            {
                throw new BuildException($"{name} needs a constructor without parameters");
            }

            object instance;
            try
            {
                instance = constructor.Invoke(null);
            }
            catch (TargetInvocationException wrapped) when (wrapped.InnerException != null)
            {
                throw MapClasses.ConstructionError(wrapped.InnerException, name, project, kind);
            }

            var put = (IReadOnlyDictionary<string, object?>)kindBase.GetProperty("Declared", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance)!;
            if (kind == "hero")
            {
                put = comparer.WithBases(type, root, put, Internal<IReadOnlyDictionary<string, object?>>(kindBase, instance, "Totals"), TotalsPutAt(kindBase, instance));
            }

            var references = new SortedSet<string>(StringComparer.Ordinal);
            var changed = comparer.Compute(name, kind, root, put, references);
            comparer.CheckStored(type, name, kind, changed);

            return new DeclaredObject(
                name,
                kind,
                root,
                HasAttribute(type, ReplacesAttributeName),
                PinnedIdOf(type),
                CarrierIdOf(type),
                changed,
                references.ToList(),
                put.Keys.Any(key => key == "Ncl6" || key.StartsWith("Ncl6:", StringComparison.Ordinal)));
        }

        // An internal property of a kind base, read as the build reads Declared.
        private static T Internal<T>(Type kindBase, object instance, string property)
        {
            return (T)kindBase.GetProperty(property, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance)!;
        }

        // Where each of a hero's totals was put: Declared's TotalsPutAt, reached through the kind base's Store.
        private static IReadOnlyDictionary<string, object?> TotalsPutAt(Type kindBase, object instance)
        {
            var store = Internal<object>(kindBase, instance, "Store");
            return (IReadOnlyDictionary<string, object?>)store.GetType().GetProperty("TotalsPutAt", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(store)!;
        }

        // A class that is constructed: not abstract or open generic, not a standard class, and its base chain reaches a kind base.
        internal static bool IsDeclaredClass(Type type)
        {
            return !type.IsAbstract && !type.IsGenericTypeDefinition && StandardIdOf(type) == null && KindBaseOf(type) != null;
        }

        internal static Type? KindBaseOf(Type type)
        {
            for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
            {
                if (parent.FullName != null && KindOfBase.ContainsKey(parent.FullName))
                {
                    return parent;
                }
            }

            return null;
        }

        private static void CheckReplaces(List<Type> candidates)
        {
            var replaced = new Dictionary<Type, Type>();
            foreach (var type in candidates)
            {
                if (!HasAttribute(type, ReplacesAttributeName))
                {
                    continue;
                }

                var parent = type.BaseType!;
                if (StandardIdOf(parent) == null)
                {
                    throw new BuildException($"{MapClasses.Describe(type)} replaces {MapClasses.Describe(parent)}, which is not a standard object");
                }

                if (replaced.TryGetValue(parent, out var first))
                {
                    throw new BuildException($"{MapClasses.Describe(first)} and {MapClasses.Describe(type)} both replace {MapClasses.Describe(parent)}");
                }

                replaced[parent] = type;
            }
        }

        // The standard id of the nearest class in the base chain that is a standard object.
        private static string? RootOf(Type type)
        {
            for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
            {
                var id = StandardIdOf(parent);
                if (id != null)
                {
                    return id;
                }
            }

            return null;
        }

        internal static string? StandardIdOf(Type type)
        {
            return FirstArgument(type, StandardAttributeName);
        }

        private static string? PinnedIdOf(Type type)
        {
            return FirstArgument(type, ObjectIdAttributeName);
        }

        private static string? CarrierIdOf(Type type)
        {
            foreach (var data in type.GetCustomAttributesData())
            {
                if (data.AttributeType.FullName == ObjectIdAttributeName)
                {
                    foreach (var named in data.NamedArguments)
                    {
                        if (named.MemberName == "Carrier")
                        {
                            return (string?)named.TypedValue.Value;
                        }
                    }
                }
            }

            return null;
        }

        // Attributes are read by name, since the map's copy of Moonwell.Objects is not the build's own.
        private static string? FirstArgument(Type type, string attribute)
        {
            foreach (var data in type.GetCustomAttributesData())
            {
                if (data.AttributeType.FullName == attribute)
                {
                    return data.ConstructorArguments.Count == 0 ? null : (string?)data.ConstructorArguments[0].Value;
                }
            }

            return null;
        }

        private static bool HasAttribute(Type type, string attribute)
        {
            return type.GetCustomAttributesData().Any(data => data.AttributeType.FullName == attribute);
        }
    }
}
