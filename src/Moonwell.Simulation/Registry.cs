#if !MOONWELL_LUA
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Moonwell
{
    /// <summary>
    /// A built map's register step, read from the map's assembly on .NET: the listens its code needs, then the object classes it
    /// uses with their ids and makers, as the build's ObjectRegistry gives them. A declared class has the id of its [ObjectId], or
    /// with [Replaces] its standard object's; a standard class its [Standard] id. Attributes are read by name and Moonwell.Objects
    /// is found by name, as this package references neither the build nor it. A class with no id is left out: the build refuses it.
    /// </summary>
    internal static class Registry
    {
        private const string ObjectsAssembly = "Moonwell.Objects";
        private const string StandardAttribute = "Moonwell.Objects.StandardAttribute";
        private const string ReplacesAttribute = "Moonwell.Objects.ReplacesAttribute";
        private const string ObjectIdAttribute = "Moonwell.Objects.ObjectIdAttribute";
        private const string PooledAttribute = "Moonwell.PooledAttribute";

        /// <summary>The kind bases of Moonwell.Objects by full name, and the kind of the classes under each.</summary>
        private static readonly Dictionary<string, string> KindOfBase = new Dictionary<string, string>(StringComparer.Ordinal)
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

        /// <summary>Runs the map's register step: the constants of the map's last build, the listens, then every used class's id, then the makers, the pooled types and the buffs' displays, and last the build's registrations of ids and strings.</summary>
        internal static void Register(Map map)
        {
            var assembly = map.GetType().Assembly;

            // What the map's last build worked out: its constants first, as the built map's start applies them before anything registers.
            var built = assembly.GetType(Moonwell.Build.SimulatedStartNames.Class);
            RunBuilt(built, Moonwell.Build.SimulatedStartNames.Constants);
            var objectTypes = new List<string>();
            var members = new HashSet<string>(StringComparer.Ordinal);
            ReadReferences(assembly, objectTypes, members);
            Listen(members);
            ShareDate(members);

            var used = Used(assembly, objectTypes);
            var replaced = new HashSet<Type>();
            foreach (var type in used)
            {
                if (IsDeclared(type) && Has(type, ReplacesAttribute) && type.BaseType != null)
                {
                    replaced.Add(type.BaseType);
                }
            }

            var registered = new List<Type>();
            var ids = new List<int>();
            foreach (var type in used)
            {
                var id = IdOf(type);
                if (id != null && id.Length == 4)
                {
                    registered.Add(type);
                    ids.Add(ObjectTypes.FourCC(id));
                }
            }

            // The ids come first, as in the build's registry: a constructor that a maker below runs may ask for any class's id.
            for (var i = 0; i < registered.Count; i++)
            {
                Call("Id", registered[i], ids[i]);
            }

            for (var i = 0; i < registered.Count; i++)
            {
                var type = registered[i];
                var kind = KindOf(type);
                var maker = MakerName(kind);
                if (maker != null && !type.IsAbstract && !replaced.Contains(type))
                {
                    Call(maker, type, ids[i], Maker(type));
                }

                if (kind == "unit" && IsDeclared(type) && Has(type, PooledAttribute))
                {
                    ObjectTypes.Pooled(ids[i]);
                }

                var carrier = kind == "buff" && IsDeclared(type) ? Named(type, ObjectIdAttribute, "Carrier") : null;
                if (carrier != null && carrier.Length == 4)
                {
                    Call("BuffDisplay", type, ids[i], ObjectTypes.FourCC(carrier));
                }
            }

            RegisterChannelOrders(registered, ids);

            // The built registrations that name only ids and strings, in the same register step, so that a maker's constructor, which runs after it, reads them; after the orders worked out above, which they replace where they differ.
            RunBuilt(built, Moonwell.Build.SimulatedStartNames.Register);
        }

        /// <summary>Runs a public static method with no parameters of the class the build wrote into the map's assembly (<see cref="Moonwell.Build.SimulatedStartNames"/>); nothing for a map not built since 0.49.0, which has no such class.</summary>
        /// <param name="built">The class; null for none.</param>
        /// <param name="method">The method's name.</param>
        internal static void RunBuilt(Type? built, string method)
        {
            built?.GetMethod(method, Type.EmptyTypes)?.Invoke(null, BindingFlags.DoNotWrapExceptions, null, null, null);
        }

        /// <summary>Calls a public static method with no parameters of the class the build wrote into the map's assembly and gives the string it returns; null for no class, no such method or no string.</summary>
        /// <param name="built">The class; null for none.</param>
        /// <param name="method">The method's name.</param>
        internal static string? ReadBuilt(Type? built, string method)
        {
            return built?.GetMethod(method, Type.EmptyTypes)?.Invoke(null, BindingFlags.DoNotWrapExceptions, null, null, null) as string;
        }

        /// <summary>
        /// The base order of each Channel class of the map, as the build gives it (<see cref="Moonwell.Build.ChannelOrders"/>): the one the class
        /// puts, else a string of its own, none that another class puts or a stock ability of the map's names carries. The fake casts the
        /// ability whose order a unit is given, and <c>unit.Order&lt;T&gt;()</c> reads the order registered for the class. A built map's
        /// own registrations then replace these (RunBuilt below), with the build's strings, which also leave out the orders of the
        /// abilities of the map's unit types (<see cref="Moonwell.Build.ChannelOrders"/>); a map not built is given the strings without that.
        /// </summary>
        private static void RegisterChannelOrders(List<Type> registered, List<int> ids)
        {
            var orders = new Dictionary<int, string>();
            var unset = new List<string>();
            var unsetIds = new Dictionary<string, int>(StringComparer.Ordinal);
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < registered.Count; i++)
            {
                var type = registered[i];
                if (KindOf(type) != "ability" || type.IsAbstract)
                {
                    continue;
                }

                var made = ObjectTypes.AbilityMaker(ids[i])?.Invoke();
                if (made == null)
                {
                    continue;
                }

                // A stock ability, and a declared class on another base than Channel, has its base's order: the game ignores the one a class sets.
                if (!IsDeclared(type) || !RootIsChannel(type))
                {
                    var stock = ObjectNumbers.OrderOf(IsDeclared(type) && StockBaseOf(type) is { } baseType ? Activator.CreateInstance(baseType, true)! : made);
                    if (stock.Length > 0)
                    {
                        taken.Add(stock);
                        ObjectTypes.AbilityOrder(ids[i], stock);
                    }

                    continue;
                }

                // As the build's lines do for a declared Channel class: its cast reads a follow through time.
                ObjectTypes.Channel(ids[i]);
                var put = (IReadOnlyDictionary<string, object?>)KindBaseOf(type)!.GetProperty("Declared", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(made)!;
                var sets = false;
                foreach (var key in put.Keys)
                {
                    sets |= key == "Ncl6" || key.StartsWith("Ncl6:", StringComparison.Ordinal);
                }

                if (sets)
                {
                    var own = ObjectNumbers.BaseOrderOf(made);
                    orders[ids[i]] = own;
                    taken.Add(own);
                }
                else
                {
                    var name = type.FullName!.Replace('+', '.');
                    unset.Add(name);
                    unsetIds[name] = ids[i];
                }
            }

            var given = Moonwell.Build.ChannelOrders.Assign(unset, taken, new List<string>());
            foreach (var entry in given)
            {
                orders[unsetIds[entry.Key]] = entry.Value;
            }

            ObjectNumbers.ChannelOrders = orders;
            foreach (var entry in orders)
            {
                ObjectTypes.AbilityOrder(entry.Key, entry.Value);
            }
        }

        /// <summary>The standard class a declared class is built on, the nearest base with a [Standard] id; null for none.</summary>
        private static Type? StockBaseOf(Type type)
        {
            for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
            {
                if (Argument(parent, StandardAttribute) != null)
                {
                    return parent;
                }
            }

            return null;
        }

        /// <summary>Whether a declared class's base chain reaches the standard Channel (ANcl).</summary>
        private static bool RootIsChannel(Type type)
        {
            for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
            {
                var id = Argument(parent, StandardAttribute);
                if (id != null)
                {
                    return id == "ANcl";
                }
            }

            return false;
        }

        /// <summary>Every standard class of Moonwell.Objects with its [Standard] id and maker, read once; empty without Moonwell.Objects.</summary>
        private static List<(Type Type, int Id, Func<object> Make)>? standards;

        /// <summary>Registers every standard class of Moonwell.Objects with its game id and maker, those the map's register step registered kept (decision 382).</summary>
        internal static void RegisterStandard()
        {
            if (standards == null)
            {
                standards = new List<(Type, int, Func<object>)>();
                var objects = Type.GetType("Moonwell.Objects.StandardUnit, " + ObjectsAssembly)?.Assembly;
                foreach (var type in objects == null ? Array.Empty<Type>() : TypesOf(objects))
                {
                    var id = Argument(type, StandardAttribute);
                    if (!type.IsAbstract && id != null && id.Length == 4 && KindBaseOf(type) != null)
                    {
                        var standard = type;
                        standards.Add((type, ObjectTypes.FourCC(id), () => Activator.CreateInstance(standard, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DoNotWrapExceptions, null, null, null)!));
                    }
                }
            }

            foreach (var (type, id, make) in standards)
            {
                ObjectTypes.Standard(type, id, make);
            }
        }

        /// <summary>
        /// The listens a built map's Main makes when its code reads what only they fill: one for each row of the build's table
        /// (<see cref="Moonwell.Build.ListenRules"/>) that the map reads a member of. A row whose method is not handled here
        /// throws, so a new row fails the simulation's tests until it is.
        /// </summary>
        private static void Listen(HashSet<string> members)
        {
            foreach (var rule in Moonwell.Build.ListenRules.Rows)
            {
                var read = false;
                foreach (var name in rule.Members)
                {
                    read |= members.Contains(rule.Type + "." + name);
                }

                if (!read)
                {
                    continue;
                }

                switch (rule.Method)
                {
                    case "ListenForOrders":
                        Runtime.ListenForOrders();
                        break;
                    case "ListenForSelection":
                        Runtime.ListenForSelection();
                        break;
                    case "ListenForTransports":
                        Runtime.ListenForTransports();
                        break;
                    case "ListenForConstruction":
                        Runtime.ListenForConstruction();
                        break;
                    case "ListenForSummons":
                        Runtime.ListenForSummons();
                        break;
                    default:
                        throw new InvalidOperationException("The listen rule for " + rule.Type + "." + string.Join("/", rule.Members) + " calls Runtime." + rule.Method + ", which the simulation's Registry.Listen does not know: add a case for it.");
                }
            }
        }

        /// <summary>
        /// The shared start date, when the map's code names RealTime, as the build's loading step has the map's Main share it
        /// (Runtime.ShareStartDate): the date arrives here, in the register step, before the game's start, which so does not wait.
        /// It is the fake's RealSeconds (the start's realSeconds), and a later change of RealSeconds moves it.
        /// </summary>
        private static void ShareDate(HashSet<string> members)
        {
            if (!members.Contains("RealTime") || FakeWorld.Latest == null)
            {
                return;
            }

            var world = FakeWorld.Latest;
            Runtime.ShareStartDate();
            world.SharesDate = true;
            RealClock.Arrived(world.ClockSeconds());
        }

        /// <summary>The map's declared classes and the classes of Moonwell.Objects it names, with their bases up to the kind base, in name order.</summary>
        private static List<Type> Used(Assembly assembly, List<string> objectTypes)
        {
            var starts = new List<Type>();
            foreach (var type in TypesOf(assembly))
            {
                if (IsDeclared(type))
                {
                    starts.Add(type);
                }
            }

            var objects = Type.GetType("Moonwell.Objects.StandardUnit, " + ObjectsAssembly)?.Assembly;
            if (objects != null)
            {
                foreach (var name in objectTypes)
                {
                    var type = objects.GetType(name);
                    if (type != null && KindBaseOf(type) != null)
                    {
                        starts.Add(type);
                    }
                }
            }

            var used = new List<Type>();
            foreach (var start in starts)
            {
                for (var type = start; type != null && !KindOfBase.ContainsKey(type.FullName ?? ""); type = type.BaseType)
                {
                    if (!used.Contains(type))
                    {
                        used.Add(type);
                    }
                }
            }

            used.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            return used;
        }

        /// <summary>The types of Moonwell.Objects the assembly references, by name (a nested one as Outer+Inner), and every member it references of a Moonwell type, as "Type.member".</summary>
        private static void ReadReferences(Assembly assembly, List<string> objectTypes, HashSet<string> members)
        {
            if (string.IsNullOrEmpty(assembly.Location))
            {
                return;
            }

            using var stream = File.OpenRead(assembly.Location);
            using var pe = new PEReader(stream);
            var reader = pe.GetMetadataReader();
            foreach (var handle in reader.TypeReferences)
            {
                // A type of Moonwell the code names, as the build's ReferencesType reads it: by its name alone, which no "Type.member" entry can equal.
                var reference = reader.GetTypeReference(handle);
                if (reader.GetString(reference.Namespace) == "Moonwell")
                {
                    members.Add(reader.GetString(reference.Name));
                }

                var name = NameIn(reader, handle);
                if (name != null)
                {
                    objectTypes.Add(name);
                }
            }

            foreach (var handle in reader.MemberReferences)
            {
                var member = reader.GetMemberReference(handle);
                if (member.Parent.Kind != HandleKind.TypeReference)
                {
                    continue;
                }

                var parent = reader.GetTypeReference((TypeReferenceHandle)member.Parent);
                if (reader.GetString(parent.Namespace) == "Moonwell")
                {
                    members.Add(reader.GetString(parent.Name) + "." + reader.GetString(member.Name));
                }
            }
        }

        /// <summary>The name of a referenced type of Moonwell.Objects, a nested one through the class it is nested in; null for another assembly's.</summary>
        private static string? NameIn(MetadataReader reader, TypeReferenceHandle handle)
        {
            var reference = reader.GetTypeReference(handle);
            if (reference.ResolutionScope.Kind == HandleKind.TypeReference)
            {
                var outer = NameIn(reader, (TypeReferenceHandle)reference.ResolutionScope);
                return outer == null ? null : outer + "+" + reader.GetString(reference.Name);
            }

            if (reference.ResolutionScope.Kind != HandleKind.AssemblyReference)
            {
                return null;
            }

            var scope = reader.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
            if (reader.GetString(scope.Name) != ObjectsAssembly)
            {
                return null;
            }

            var space = reader.GetString(reference.Namespace);
            var name = reader.GetString(reference.Name);
            return space.Length == 0 ? name : space + "." + name;
        }

        /// <summary>The types of an assembly, those that load.</summary>
        private static Type[] TypesOf(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException error)
            {
                var loaded = new List<Type>();
                foreach (var type in error.Types)
                {
                    if (type != null)
                    {
                        loaded.Add(type);
                    }
                }

                return loaded.ToArray();
            }
        }

        /// <summary>A class of the map's own that the build constructs: not abstract or open generic, not a standard class, under a kind base.</summary>
        private static bool IsDeclared(Type type)
        {
            return !type.IsAbstract && !type.IsGenericTypeDefinition && Argument(type, StandardAttribute) == null && KindBaseOf(type) != null;
        }

        /// <summary>The kind base a class inherits; null for none.</summary>
        private static Type? KindBaseOf(Type type)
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

        /// <summary>The kind of a class: unit, hero, item, destructable, doodad, ability, buff or upgrade.</summary>
        private static string KindOf(Type type)
        {
            return KindOfBase[KindBaseOf(type)!.FullName!];
        }

        /// <summary>A class's object id: a declared class's from [ObjectId], or its standard object's with [Replaces]; a standard class's [Standard] id; null for none.</summary>
        internal static string? IdOf(Type type)
        {
            if (!IsDeclared(type))
            {
                return Argument(type, StandardAttribute);
            }

            if (!Has(type, ReplacesAttribute))
            {
                return Argument(type, ObjectIdAttribute);
            }

            for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
            {
                var id = Argument(parent, StandardAttribute);
                if (id != null)
                {
                    return id;
                }
            }

            return null;
        }

        /// <summary>The ObjectTypes method that registers a kind's maker; null for a kind registered by its id alone.</summary>
        private static string? MakerName(string kind)
        {
            switch (kind)
            {
                case "unit":
                case "hero":
                    return "Unit";
                case "item":
                    return "Item";
                case "destructable":
                    return "Destructable";
                case "ability":
                    return "Ability";
                case "upgrade":
                    return "Upgrade";
                default:
                    return null;
            }
        }

        /// <summary>Calls a generic registration of ObjectTypes for a class; what it throws comes out as it is.</summary>
        private static void Call(string name, Type type, params object[] arguments)
        {
            typeof(ObjectTypes).GetMethod(name, BindingFlags.Public | BindingFlags.Static)!
                .MakeGenericMethod(type)
                .Invoke(null, BindingFlags.DoNotWrapExceptions, null, arguments, null);
        }

        /// <summary>A Func of the class that makes a new object of it, as the build's registry does with new.</summary>
        private static object Maker(Type type)
        {
            return typeof(Registry).GetMethod(nameof(MakerOf), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(type).Invoke(null, null)!;
        }

        private static Func<T> MakerOf<T>()
            where T : class
        {
            return () => (T)Activator.CreateInstance(typeof(T), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DoNotWrapExceptions, null, null, null)!;
        }

        private static bool Has(Type type, string attribute)
        {
            foreach (var data in type.GetCustomAttributesData())
            {
                if (data.AttributeType.FullName == attribute)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>An attribute's first constructor argument, as text; null without the attribute or the argument.</summary>
        private static string? Argument(Type type, string attribute)
        {
            foreach (var data in type.GetCustomAttributesData())
            {
                if (data.AttributeType.FullName == attribute)
                {
                    return data.ConstructorArguments.Count == 0 ? null : data.ConstructorArguments[0].Value as string;
                }
            }

            return null;
        }

        /// <summary>A named argument of an attribute, as text; null without it.</summary>
        private static string? Named(Type type, string attribute, string name)
        {
            foreach (var data in type.GetCustomAttributesData())
            {
                if (data.AttributeType.FullName != attribute)
                {
                    continue;
                }

                foreach (var named in data.NamedArguments)
                {
                    if (named.MemberName == name)
                    {
                        return named.TypedValue.Value as string;
                    }
                }
            }

            return null;
        }
    }
}
#endif
