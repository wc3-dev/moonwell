#if !MOONWELL_LUA
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Moonwell.Build
{
    /// <summary>A saved member's type: what it is stored as, and how the code reaches it.</summary>
    /// <param name="Stored">What the save stores: int, float, bool, string, time or part.</param>
    /// <param name="List">Whether it is a list of those; <paramref name="Array"/> when an array.</param>
    /// <param name="Array">Whether the list is an array.</param>
    /// <param name="Name">The C# name of the enum or the part class; null for the others.</param>
    internal sealed record ShapeType(string Stored, bool List, bool Array, string? Name)
    {
        /// <summary>Whether the value is an enum, stored as an int.</summary>
        public bool IsEnum => Stored == "int" && Name != null;
    }

    /// <summary>A saved field or property of a save class or a part class, with its number and its type.</summary>
    internal sealed record ShapeMember(MemberInfo Info, int Number, ShapeType Type);

    /// <summary>A saved member's type cannot be saved; the build's message and the simulation's are this one.</summary>
    internal sealed class SaveShapeException : Exception
    {
        public SaveShapeException(string message)
            : base(message)
        {
        }
    }

    /// <summary>
    /// The rules for which classes and which members of a map's code are saved, in which order and as what (decision 180), over
    /// .NET's reflection. The build reads them from the map's built assembly (<c>SaveClasses</c>) and the simulation from the
    /// map's loaded one (<c>SaveCodecs</c>); the build links this file into Moonwell.Simulation, so the two cannot differ.
    /// </summary>
    internal static class SaveShape
    {
        private const string SaveGameName = "Moonwell.SaveGame";

        private const string SavedName = "Moonwell.SavedAttribute";

        /// <summary>The C# name of a class, with a nested class's dots: what the build writes after <c>global::</c>.</summary>
        internal static string Describe(Type type)
        {
            return type.FullName!.Replace('+', '.');
        }

        /// <summary>Whether a class derives from <c>Moonwell.SaveGame</c>.</summary>
        internal static bool IsSave(Type type)
        {
            for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
            {
                if (parent.FullName == SaveGameName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A save class's <c>[SaveId]</c>, or empty.</summary>
        internal static string IdOf(Type type)
        {
            var id = type.GetCustomAttributesData().FirstOrDefault(data => data.AttributeType.FullName == "Moonwell.SaveIdAttribute");
            return id == null ? string.Empty : (string)id.ConstructorArguments[0].Value!;
        }

        /// <summary>
        /// The saved members of a save class or a part class, by number: each public field and property with a <c>[Saved]</c>.
        /// A part class a member reaches is added to <paramref name="parts"/> by name.
        /// </summary>
        /// <param name="type">The class.</param>
        /// <param name="parts">The part classes found so far, by name.</param>
        /// <param name="map">The assemblies of the map and its own libraries, where a part class must be.</param>
        /// <exception cref="SaveShapeException">A member's type cannot be saved.</exception>
        internal static List<ShapeMember> MembersOf(Type type, SortedDictionary<string, Type> parts, IReadOnlyList<Assembly> map)
        {
            var members = new List<ShapeMember>();
            const BindingFlags Public = BindingFlags.Public | BindingFlags.Instance;
            foreach (var member in type.GetFields(Public).Cast<MemberInfo>().Concat(type.GetProperties(Public)))
            {
                var saved = SavedOf(member);
                if (saved == null)
                {
                    continue;
                }

                var valueType = member is FieldInfo field ? field.FieldType : ((PropertyInfo)member).PropertyType;
                members.Add(new ShapeMember(member, (int)saved.ConstructorArguments[0].Value!, TypeOf(valueType, Describe(type) + "." + member.Name, parts, map)));
            }

            return members.OrderBy(one => one.Number).ToList();
        }

        // An override keeps the [Saved] of the property it overrides, as an attribute is inherited; its own one comes first.
        private static CustomAttributeData? SavedOf(MemberInfo member)
        {
            while (true)
            {
                var saved = member.GetCustomAttributesData().FirstOrDefault(data => data.AttributeType.FullName == SavedName);
                if (saved != null || member is not PropertyInfo property || (property.GetMethod ?? property.SetMethod) is not { } accessor
                    || accessor.GetBaseDefinition().DeclaringType == accessor.DeclaringType)
                {
                    return saved;
                }

                const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
                MemberInfo? overridden = null;
                for (var parent = property.DeclaringType!.BaseType; parent != null && overridden == null; parent = parent.BaseType)
                {
                    overridden = parent.GetProperties(Declared).FirstOrDefault(one => one.Name == property.Name);
                }

                if (overridden == null)
                {
                    return null;
                }

                member = overridden;
            }
        }

        private static ShapeType TypeOf(Type type, string where, SortedDictionary<string, Type> parts, IReadOnlyList<Assembly> map)
        {
            if (type.IsArray && type.GetArrayRank() == 1)
            {
                return ElementOf(type.GetElementType()!, where, parts, map) with { List = true, Array = true };
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition().FullName == "System.Collections.Generic.List`1")
            {
                return ElementOf(type.GetGenericArguments()[0], where, parts, map) with { List = true };
            }

            return ElementOf(type, where, parts, map);
        }

        private static ShapeType ElementOf(Type type, string where, SortedDictionary<string, Type> parts, IReadOnlyList<Assembly> map)
        {
            switch (type.FullName)
            {
                case "System.Int32":
                    return new ShapeType("int", false, false, null);
                case "System.Single":
                    return new ShapeType("float", false, false, null);
                case "System.Boolean":
                    return new ShapeType("bool", false, false, null);
                case "System.String":
                    return new ShapeType("string", false, false, null);
                case "Moonwell.RealTime":
                    return new ShapeType("time", false, false, null);
            }

            if (type.IsEnum)
            {
                return new ShapeType("int", false, false, Describe(type));
            }

            if (type.IsClass && !type.IsAbstract && !IsSave(type) && map.Contains(type.Assembly))
            {
                parts[Describe(type)] = type;
                return new ShapeType("part", false, false, Describe(type));
            }

            throw new SaveShapeException($"{where}: a {type.Name} cannot be saved; a saved field is an int, float, bool, string, enum, RealTime, a list or array of those, or a part class of the map's own");
        }
    }
}
#endif
