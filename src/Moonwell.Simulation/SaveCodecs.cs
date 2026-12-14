#if !MOONWELL_LUA
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Moonwell.Build;

namespace Moonwell
{
    /// <summary>
    /// The code that writes and reads each of a map's save classes, made by reflection on .NET, as the build's generated
    /// <c>SaveData.g.cs</c> makes it for the game (that file is compiled only by CSharp.lua, as it names the map's classes). The
    /// classes and their members are chosen by the rules of the build's <c>SaveShape</c>, which this project links; each kind of
    /// member is written and read with the same SaveWriter and SaveReader call the generated code makes, so a save has the same
    /// bytes and the same code in a simulation as in the game.
    /// </summary>
    internal static class SaveCodecs
    {
        private static readonly object Gate = new object();

        private static readonly Dictionary<Assembly, Plan> Plans = new Dictionary<Assembly, Plan>();

        private static readonly MethodInfo AddMethod = typeof(SaveCodecs).GetMethod(nameof(Add), BindingFlags.NonPublic | BindingFlags.Static)!;

        /// <summary>
        /// Registers every save class of the map's assembly and of the libraries of its own, as the build's code does in the
        /// register step. A registration the map's test made by hand before this runs is gone, as every start resets the
        /// classes; one made after it replaces the one made here.
        /// </summary>
        /// <exception cref="InvalidOperationException">A saved member's type cannot be saved: the message the build stops with.</exception>
        internal static void Register(Map map)
        {
            Register(map.GetType().Assembly);
        }

        /// <summary>Registers the save classes of an assembly and of the libraries of its own.</summary>
        /// <param name="main">The map's assembly.</param>
        /// <exception cref="InvalidOperationException">A saved member's type cannot be saved: the message the build stops with.</exception>
        internal static void Register(Assembly main)
        {
            Plan? plan;
            lock (Gate)
            {
                if (!Plans.TryGetValue(main, out plan))
                {
                    plan = Read(main);
                    Plans[main] = plan;
                }
            }

            if (plan.Error != null)
            {
                throw new InvalidOperationException(plan.Error);
            }

            foreach (var shape in plan.Saves)
            {
                AddMethod.MakeGenericMethod(shape.Type).Invoke(null, new object[] { plan, shape });
            }
        }

        private static void Add<T>(Plan plan, Shape shape)
            where T : SaveGame
        {
            SaveGame.Register<T>(shape.Id, () => (T)Activator.CreateInstance(typeof(T))!, (save, writer) => plan.Write(shape, save, writer), (save, reader) => plan.Read(shape, save, reader));
        }

        // The classes are found as SaveClasses.Read finds them: the map's assembly and the libraries of its own, every class that is not abstract
        // and derives from SaveGame, by name; then the part classes they reach, by name.
        private static Plan Read(Assembly main)
        {
            var plan = new Plan();
            var assemblies = Assemblies(main);
            var saves = assemblies.SelectMany(TypesOf).Where(type => !type.IsAbstract && SaveShape.IsSave(type)).OrderBy(type => type.FullName, StringComparer.Ordinal).ToList();
            var parts = new SortedDictionary<string, Type>(StringComparer.Ordinal);
            try
            {
                foreach (var type in saves)
                {
                    plan.Saves.Add(plan.Build(type, SaveShape.IdOf(type), parts, assemblies));
                }

                var done = new HashSet<string>(StringComparer.Ordinal);
                while (parts.Keys.FirstOrDefault(name => !done.Contains(name)) is { } next)
                {
                    done.Add(next);
                    plan.Build(parts[next], string.Empty, parts, assemblies);
                }
            }
            catch (SaveShapeException error)
            {
                plan.Error = error.Message;
            }

            return plan;
        }

        // CompiledFiles.MapAssemblies: the map's assembly, then each assembly it references that is not Moonwell's and has a file of
        // its name beside the map's, and those in turn.
        private static List<Assembly> Assemblies(Assembly main)
        {
            var found = new List<Assembly> { main };
            if (main.IsDynamic || main.Location.Length == 0)
            {
                return found;
            }

            var folder = Path.GetDirectoryName(main.Location)!;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { main.GetName().Name ?? string.Empty };
            var waiting = new Queue<Assembly>();
            waiting.Enqueue(main);
            while (waiting.Count > 0)
            {
                foreach (var name in waiting.Dequeue().GetReferencedAssemblies())
                {
                    var text = name.Name;
                    if (text == null || text == "Moonwell" || text.StartsWith("Moonwell.", StringComparison.Ordinal)
                        || !File.Exists(Path.Combine(folder, text + ".dll")) || !seen.Add(text))
                    {
                        continue;
                    }

                    try
                    {
                        var library = Assembly.Load(name);
                        found.Add(library);
                        waiting.Enqueue(library);
                    }
                    catch (IOException)
                    {
                        // A file beside the map's that cannot be loaded is no library of its own.
                    }
                    catch (BadImageFormatException)
                    {
                        // Nor is one that is no assembly.
                    }
                }
            }

            return found;
        }

        private static IEnumerable<Type> TypesOf(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException error)
            {
                return error.Types.Where(type => type != null).Select(type => type!).ToList();
            }
        }

        private sealed class Shape
        {
            internal Shape(Type type, string id, List<Member> members)
            {
                Type = type;
                Id = id;
                Members = members;
                ByNumber = new Dictionary<int, Member>();
                foreach (var member in members)
                {
                    ByNumber[member.Number] = member;
                }
            }

            internal Type Type { get; }

            internal string Id { get; }

            internal List<Member> Members { get; }

            internal Dictionary<int, Member> ByNumber { get; }
        }

        private sealed class Member
        {
            internal Member(ShapeMember shaped)
            {
                Shaped = shaped;
                var value = shaped.Info is FieldInfo field ? field.FieldType : ((PropertyInfo)shaped.Info).PropertyType;
                Element = value.IsArray ? value.GetElementType()! : (shaped.Type.List ? value.GetGenericArguments()[0] : value);
            }

            internal ShapeMember Shaped { get; }

            /// <summary>The type of the member's value, or of the items of its list or array: the enum, the part class or the plain type.</summary>
            internal Type Element { get; }

            internal int Number => Shaped.Number;

            internal ShapeType Kind => Shaped.Type;

            internal object? Get(object owner)
            {
                return Shaped.Info is FieldInfo field ? field.GetValue(owner) : ((PropertyInfo)Shaped.Info).GetValue(owner);
            }

            internal void Set(object owner, object? value)
            {
                if (Shaped.Info is FieldInfo field)
                {
                    field.SetValue(owner, value);
                }
                else
                {
                    ((PropertyInfo)Shaped.Info).SetValue(owner, value);
                }
            }
        }

        private sealed class Plan
        {
            private readonly Dictionary<Type, Shape> all = new Dictionary<Type, Shape>();

            internal List<Shape> Saves { get; } = new List<Shape>();

            /// <summary>The build's message for a member that cannot be saved; null when none.</summary>
            internal string? Error { get; set; }

            internal Shape Build(Type type, string id, SortedDictionary<string, Type> parts, IReadOnlyList<Assembly> map)
            {
                var shape = new Shape(type, id, SaveShape.MembersOf(type, parts, map).Select(one => new Member(one)).ToList());
                all[type] = shape;
                return shape;
            }

            // What the generated Write method of the class does: each member in the order of its number.
            internal void Write(Shape shape, object save, SaveWriter writer)
            {
                foreach (var member in shape.Members)
                {
                    WriteMember(member, member.Get(save), writer);
                }
            }

            // What the generated Read method does: each number in the bytes to its member, and a number it lacks skipped.
            internal void Read(Shape shape, object save, SaveReader reader)
            {
                while (reader.Next())
                {
                    if (shape.ByNumber.TryGetValue(reader.Number, out var member))
                    {
                        ReadMember(member, save, reader);
                    }
                    else
                    {
                        reader.Skip();
                    }
                }
            }

            private void WriteMember(Member member, object? value, SaveWriter writer)
            {
                var type = member.Kind;
                var number = member.Number;
                if (type.Stored == "part")
                {
                    var part = all[member.Element];
                    Action<object, SaveWriter> write = (one, inner) => Write(part, one, inner);
                    if (type.List)
                    {
                        writer.PartList<object>(number, value == null ? null : ((IEnumerable)value).Cast<object?>(), write);
                    }
                    else
                    {
                        writer.Part<object>(number, value, write);
                    }

                    return;
                }

                if (type.IsEnum)
                {
                    if (!type.List)
                    {
                        writer.Int(number, Convert.ToInt32(value, CultureInfo.InvariantCulture));
                    }
                    else if (value != null)
                    {
                        var ints = new List<int>();
                        foreach (var one in (IEnumerable)value)
                        {
                            ints.Add(Convert.ToInt32(one, CultureInfo.InvariantCulture));
                        }

                        writer.IntList(number, ints);
                    }

                    return;
                }

                switch (type.Stored)
                {
                    case "int":
                        if (type.List) { writer.IntList(number, (IEnumerable<int>?)value); } else { writer.Int(number, (int)value!); }
                        break;
                    case "float":
                        if (type.List) { writer.FloatList(number, (IEnumerable<float>?)value); } else { writer.Float(number, (float)value!); }
                        break;
                    case "bool":
                        if (type.List) { writer.BoolList(number, (IEnumerable<bool>?)value); } else { writer.Bool(number, (bool)value!); }
                        break;
                    case "string":
                        if (type.List) { writer.StringList(number, (IEnumerable<string?>?)value); } else { writer.String(number, (string?)value); }
                        break;
                    case "time":
                        if (type.List) { writer.TimeList(number, (IEnumerable<RealTime>?)value); } else { writer.Time(number, (RealTime)value!); }
                        break;
                }
            }

            private void ReadMember(Member member, object save, SaveReader reader)
            {
                var type = member.Kind;
                if (type.Stored == "part")
                {
                    var part = all[member.Element];
                    Func<object> make = () => Activator.CreateInstance(member.Element)!;
                    Action<object, SaveReader> read = (one, inner) => Read(part, one, inner);
                    if (!type.List)
                    {
                        member.Set(save, reader.Part<object>(member.Get(save), make, read));
                        return;
                    }

                    var parts = reader.PartList<object>(make, read);
                    if (parts != null)
                    {
                        member.Set(save, Collected(member, parts));
                    }

                    return;
                }

                if (type.IsEnum && !type.List)
                {
                    member.Set(save, Enum.ToObject(member.Element, reader.Int(Convert.ToInt32(member.Get(save), CultureInfo.InvariantCulture))));
                    return;
                }

                if (!type.List)
                {
                    switch (type.Stored)
                    {
                        case "int":
                            member.Set(save, reader.Int((int)member.Get(save)!));
                            break;
                        case "float":
                            member.Set(save, reader.Float((float)member.Get(save)!));
                            break;
                        case "bool":
                            member.Set(save, reader.Bool((bool)member.Get(save)!));
                            break;
                        case "string":
                            member.Set(save, reader.String((string?)member.Get(save)));
                            break;
                        case "time":
                            member.Set(save, reader.Time((RealTime)member.Get(save)!));
                            break;
                    }

                    return;
                }

                IEnumerable<object>? items = null;
                if (type.IsEnum)
                {
                    items = reader.IntList()?.Select(one => Enum.ToObject(member.Element, one));
                }
                else
                {
                    switch (type.Stored)
                    {
                        case "int":
                            items = reader.IntList()?.Cast<object>();
                            break;
                        case "float":
                            items = reader.FloatList()?.Cast<object>();
                            break;
                        case "bool":
                            items = reader.BoolList()?.Cast<object>();
                            break;
                        case "string":
                            items = reader.StringList()?.Cast<object>();
                            break;
                        case "time":
                            items = reader.TimeList()?.Cast<object>();
                            break;
                    }
                }

                if (items != null)
                {
                    member.Set(save, Collected(member, items));
                }
            }

            // The list the reader gave, as the member's own type: a List of its items, or an array of them.
            private static object Collected(Member member, IEnumerable<object> items)
            {
                var list = items.ToList();
                if (member.Kind.Array)
                {
                    var array = Array.CreateInstance(member.Element, list.Count);
                    for (var i = 0; i < list.Count; i++)
                    {
                        array.SetValue(list[i], i);
                    }

                    return array;
                }

                var made = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(member.Element))!;
                foreach (var one in list)
                {
                    made.Add(one);
                }

                return made;
            }
        }
    }
}
#endif
