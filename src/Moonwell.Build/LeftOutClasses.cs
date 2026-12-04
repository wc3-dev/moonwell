using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Moonwell.Build
{
    /// <summary>
    /// The map's object classes that only declare (J271): CSharp.lua leaves them out, and the build writes each as a class on its
    /// base in the objects' library. Such a class's constructor does nothing in the game, where the values are the build's and
    /// every set it makes is a set that does nothing; a map imported from an old one has thousands of them, which cost CSharp.lua
    /// most of a build (2,566 classes took 600 of 670 seconds). CSharp.lua still compiles the code that names them, against a
    /// stub of each that it is told to ignore, as it does the classes of <c>Moonwell.Objects</c> (<see cref="ObjectStubs"/>).
    /// </summary>
    public static class LeftOutClasses
    {
        private const string Ignore = "/// @CSharpLua.Ignore";

        // The classes of the runtime whose members a kind base's shared fields are (MaxLife, Name): with no handle, as while a
        // class is declared, their setters declare, which does nothing in the game, and their getters read the class's values.
        private static readonly HashSet<string> SharedOwners = new HashSet<string>(StringComparer.Ordinal)
        {
            "Moonwell.Unit", "Moonwell.Hero", "Moonwell.Item", "Moonwell.Destructable",
        };

        // The library's types whose calls a constructor may make and do nothing else: text and numbers, and the copy of an array's
        // values into it (RuntimeHelpers.InitializeArray, which Levels(1f, 2f, 3f) compiles to).
        private static readonly HashSet<string> PureLibraryTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "System.String", "System.Math", "System.MathF", "System.Runtime.CompilerServices.RuntimeHelpers",
        };

        private static readonly HashSet<string> LuaKeywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "and", "break", "do", "else", "elseif", "end", "false", "for", "function", "goto", "if", "in", "local", "nil", "not", "or",
            "repeat", "return", "then", "true", "until", "while",
        };

        /// <summary>
        /// The declared classes of the map's assembly that CSharp.lua may leave out, each with the full name of the class it inherits:
        /// a class at the top of a namespace, not generic, that no class of the map inherits, whose only member is one constructor
        /// with no parameters, and whose constructor calls only <c>Moonwell.Objects</c>, the shared fields' live members of the
        /// runtime (<see cref="SharedOwners"/>) and its base's constructor. A constructor that does anything else, such as adding a
        /// component, calling the map's own code or a lambda, or setting a static field, runs in the game, so its class is compiled.
        /// </summary>
        /// <param name="assemblyPath">The map's assembly.</param>
        /// <param name="declared">The declared objects (their <see cref="DeclaredObject.ClassName"/> is the class's full name).</param>
        /// <param name="used">The used classes, whose kind bases carry the shared fields.</param>
        /// <returns>The full name of each class that may be left out, and of its base.</returns>
        public static IReadOnlyDictionary<string, string> Find(string assemblyPath, IReadOnlyList<DeclaredObject> declared, IReadOnlyList<UsedClass> used)
        {
            var found = new Dictionary<string, string>(StringComparer.Ordinal);
            if (declared.Count == 0)
            {
                return found;
            }

            var names = declared.Select(one => one.ClassName).ToHashSet(StringComparer.Ordinal);
            var shared = used.SelectMany(one => one.Shared).Select(field => field.Property).ToHashSet(StringComparer.Ordinal);
            using var pe = new PEReader(new MemoryStream(File.ReadAllBytes(assemblyPath)));
            var reader = pe.GetMetadataReader();

            // A class another class of the map inherits stays: the one that inherits it must come after it, where CSharp.lua puts it.
            var inherited = new HashSet<TypeDefinitionHandle>();
            foreach (var handle in reader.TypeDefinitions)
            {
                var baseType = reader.GetTypeDefinition(handle).BaseType;
                if (baseType.Kind == HandleKind.TypeDefinition)
                {
                    inherited.Add((TypeDefinitionHandle)baseType);
                }
            }

            foreach (var handle in reader.TypeDefinitions)
            {
                var type = reader.GetTypeDefinition(handle);
                if (type.IsNested || inherited.Contains(handle) || type.GetGenericParameters().Count > 0)
                {
                    continue;
                }

                var space = reader.GetString(type.Namespace);
                var name = reader.GetString(type.Name);
                var fullName = space.Length == 0 ? name : space + "." + name;
                if (space.Length == 0 || !names.Contains(fullName) || !IsLuaName(fullName))
                {
                    continue;
                }

                var baseName = BaseName(reader, type.BaseType);
                if (baseName == null || !IsLuaName(baseName) || !OnlyConstructs(reader, pe, type, shared))
                {
                    continue;
                }

                found[fullName] = baseName;
            }

            return found;
        }

        /// <summary>
        /// A source file with each class it declares that <paramref name="leftOut"/> names written as a stub CSharp.lua ignores: the
        /// class's name and base, no members, attributes or summary, marked <c>@CSharpLua.Ignore</c>, on as many lines as the class had, so
        /// no line after it moves. A class in a part of the file a directive holds out, partial, nested or holding a directive itself
        /// is left as it is.
        /// </summary>
        /// <param name="source">The file's text.</param>
        /// <param name="symbols">The preprocessor symbols CSharp.lua compiles with.</param>
        /// <param name="leftOut">The classes that may be left out (<see cref="Find"/>).</param>
        /// <param name="written">Gets the full name of each class written as a stub.</param>
        /// <returns>The text with the stubs.</returns>
        public static string Stub(string source, IEnumerable<string> symbols, IReadOnlyDictionary<string, string> leftOut, ICollection<string> written)
        {
            if (leftOut.Count == 0)
            {
                return source;
            }

            var options = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest).WithPreprocessorSymbols(symbols);
            var root = CSharpSyntaxTree.ParseText(source, options).GetRoot();
            var stubs = new List<(TextSpan Span, string Text)>();
            foreach (var node in root.DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax).OfType<ClassDeclarationSyntax>())
            {
                if (node.Parent is not BaseNamespaceDeclarationSyntax || node.Modifiers.Any(SyntaxKind.PartialKeyword) || node.ContainsDirectives
                    || node.BaseList == null || node.TypeParameterList != null)
                {
                    continue;
                }

                var fullName = string.Join(".", node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(space => space.Name.ToString())) + "." + node.Identifier.ValueText;
                if (!leftOut.ContainsKey(fullName))
                {
                    continue;
                }

                // The class with its summary and attributes, which hold no directive: the mark must be the first documentation it has.
                var span = TextSpan.FromBounds(node.FullSpan.Start, node.Span.End);
                var lines = source.Substring(span.Start, span.Length).Count(c => c == '\n');
                if (lines == 0)
                {
                    continue;
                }

                var modifiers = string.Join(" ", node.Modifiers.Select(modifier => modifier.Text));
                var text = new StringBuilder(Ignore).Append('\n');
                text.Append(modifiers).Append(modifiers.Length > 0 ? " " : string.Empty).Append("class ").Append(node.Identifier.ValueText)
                    .Append(' ').Append(node.BaseList.ToString().Trim()).Append(" { }");
                text.Append('\n', lines - 1);
                stubs.Add((span, text.ToString()));
                written.Add(fullName);
            }

            var result = new StringBuilder(source);
            foreach (var (span, text) in stubs.OrderByDescending(stub => stub.Span.Start))
            {
                result.Remove(span.Start, span.Length).Insert(span.Start, text);
            }

            return result.ToString();
        }

        /// <summary>
        /// The Lua of the classes left out, each on its base, by namespace: what CSharp.lua would write of them, but their constructors.
        /// Each namespace's table is made first, as for the stubs: a file that names an ignored class reads its namespace from the
        /// globals as the script loads (<c>local Objects = Objects</c>), before <c>System.init</c> defines any class.
        /// </summary>
        /// <param name="leftOut">The full name of each class left out, and of its base.</param>
        /// <returns>The Lua; empty when there are none.</returns>
        public static string Lua(IReadOnlyDictionary<string, string> leftOut)
        {
            var text = new StringBuilder();
            var spaces = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var fullName in leftOut.Keys)
            {
                for (var space = NamespaceOf(fullName); space.Length > 0; space = space.Contains('.', StringComparison.Ordinal) ? NamespaceOf(space) : string.Empty)
                {
                    spaces.Add(space);
                }
            }

            // A namespace's first part is a global the script may not have yet, read with rawget as the game's strict tools would
            // stop on a missing global.
            foreach (var space in spaces)
            {
                var read = space.Contains('.', StringComparison.Ordinal) ? space : $"rawget(_G, \"{space}\")";
                text.Append(space).Append(" = ").Append(read).Append(" or {}\n");
            }

            foreach (var space in leftOut.GroupBy(entry => NamespaceOf(entry.Key)).OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                text.Append("System.namespace(\"").Append(space.Key).Append("\", function (namespace)\n");
                foreach (var (fullName, baseName) in space.OrderBy(entry => entry.Key, StringComparer.Ordinal))
                {
                    text.Append("  namespace.class(\"").Append(fullName.Substring(space.Key.Length + 1))
                        .Append("\", function () return { base = function (out) return { out.").Append(baseName).Append(" } end } end)\n");
                }

                text.Append("end)\n");
            }

            return text.ToString();
        }

        private static string NamespaceOf(string fullName)
        {
            return fullName.Substring(0, fullName.LastIndexOf('.'));
        }

        // Whether each part of a full name is a name Lua takes as it is: CSharp.lua renames a type or namespace named like a keyword.
        private static bool IsLuaName(string fullName)
        {
            return fullName.Split('.').All(part => part.Length > 0 && !LuaKeywords.Contains(part)
                && (char.IsAsciiLetter(part[0]) || part[0] == '_') && part.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'));
        }

        // The full name of a base that is not generic: a class of another assembly, nested ones joined by dots as the stubs are, or
        // a class of the map's at the top of its namespace.
        private static string? BaseName(MetadataReader reader, EntityHandle handle)
        {
            if (handle.Kind == HandleKind.TypeDefinition)
            {
                var type = reader.GetTypeDefinition((TypeDefinitionHandle)handle);
                var space = reader.GetString(type.Namespace);
                return type.IsNested || type.GetGenericParameters().Count > 0 || space.Length == 0 ? null : space + "." + reader.GetString(type.Name);
            }

            if (handle.Kind != HandleKind.TypeReference)
            {
                return null;
            }

            var reference = reader.GetTypeReference((TypeReferenceHandle)handle);
            var name = reader.GetString(reference.Name);
            if (name.Contains('`', StringComparison.Ordinal))
            {
                return null;
            }

            if (reference.ResolutionScope.Kind == HandleKind.TypeReference)
            {
                var outer = BaseName(reader, reference.ResolutionScope);
                return outer == null ? null : outer + "." + name;
            }

            var space2 = reader.GetString(reference.Namespace);
            return space2.Length == 0 ? null : space2 + "." + name;
        }

        // Whether a type's only member is a constructor with no parameters whose calls are all ones that do nothing in the game.
        private static bool OnlyConstructs(MetadataReader reader, PEReader pe, TypeDefinition type, IReadOnlySet<string> shared)
        {
            if (type.GetFields().Count > 0 || type.GetProperties().Count > 0 || type.GetEvents().Count > 0 || type.GetNestedTypes().Length > 0
                || type.GetInterfaceImplementations().Count > 0 || type.GetMethods().Count != 1)
            {
                return false;
            }

            var method = reader.GetMethodDefinition(type.GetMethods().First());
            if (reader.GetString(method.Name) != ".ctor" || (method.Attributes & System.Reflection.MethodAttributes.Static) != 0 || ParameterCount(reader, method) != 0
                || method.RelativeVirtualAddress == 0)
            {
                return false;
            }

            var il = pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes() ?? Array.Empty<byte>();
            for (var position = 0; position < il.Length;)
            {
                var code = il[position++];
                var opCode = SetterScan.OpCodesByValue[code == 0xFE ? unchecked((short)(0xFE00 | il[position++])) : code];
                // A token (typeof, an array's data for InitializeArray) is no code that runs; a call or a field may be.
                if (opCode.OperandType is OperandType.InlineMethod or OperandType.InlineField
                    && !Allowed(reader, MetadataTokens.EntityHandle(BitConverter.ToInt32(il, position)), type, shared))
                {
                    return false;
                }

                if (opCode.OperandType == OperandType.InlineSig)
                {
                    return false;
                }

                position += SetterScan.OperandSize(opCode.OperandType, il, position);
            }

            return true;
        }

        // Whether a constructor may call, read or take this method, field or type and still do nothing in the game.
        private static bool Allowed(MetadataReader reader, EntityHandle handle, TypeDefinition type, IReadOnlySet<string> shared)
        {
            switch (handle.Kind)
            {
                case HandleKind.MethodSpecification:
                    return Allowed(reader, reader.GetMethodSpecification((MethodSpecificationHandle)handle).Method, type, shared);
                case HandleKind.MethodDefinition:
                {
                    // The map's own code runs in the game, but for the constructor of its base when that is a class of the map's.
                    var method = reader.GetMethodDefinition((MethodDefinitionHandle)handle);
                    return reader.GetString(method.Name) == ".ctor" && ParameterCount(reader, method) == 0 && type.BaseType == method.GetDeclaringType();
                }

                case HandleKind.MemberReference:
                {
                    var member = reader.GetMemberReference((MemberReferenceHandle)handle);
                    var owner = OwnerOf(reader, member.Parent);
                    if (owner.Assembly == Declarations.ObjectsAssemblyName)
                    {
                        return true;
                    }

                    var name = reader.GetString(member.Name);
                    if (owner.Type != null && PureLibraryTypes.Contains(owner.Type) && owner.Assembly is "System.Runtime" or "System.Private.CoreLib" or "netstandard" or "mscorlib")
                    {
                        return owner.Type != "System.Runtime.CompilerServices.RuntimeHelpers" || name == "InitializeArray";
                    }

                    return owner.Assembly == "Moonwell" && owner.Type != null && SharedOwners.Contains(owner.Type) && member.GetKind() == MemberReferenceKind.Method
                        && (name.StartsWith("get_", StringComparison.Ordinal) || name.StartsWith("set_", StringComparison.Ordinal)) && shared.Contains(name.Substring(4));
                }

                default:
                    return false;
            }
        }

        // The assembly and the full name of the type a member reference's parent names; for a generic type, its definition's.
        private static (string? Assembly, string? Type) OwnerOf(MetadataReader reader, EntityHandle parent)
        {
            if (parent.Kind == HandleKind.TypeSpecification)
            {
                var blob = reader.GetBlobReader(reader.GetTypeSpecification((TypeSpecificationHandle)parent).Signature);
                if (blob.ReadSignatureTypeCode() != SignatureTypeCode.GenericTypeInstance)
                {
                    return (null, null);
                }

                blob.ReadSignatureTypeCode();
                return OwnerOf(reader, blob.ReadTypeHandle());
            }

            if (parent.Kind != HandleKind.TypeReference)
            {
                return (null, null);
            }

            var reference = reader.GetTypeReference((TypeReferenceHandle)parent);
            var outer = reference;
            while (outer.ResolutionScope.Kind == HandleKind.TypeReference)
            {
                outer = reader.GetTypeReference((TypeReferenceHandle)outer.ResolutionScope);
            }

            if (outer.ResolutionScope.Kind != HandleKind.AssemblyReference)
            {
                return (null, null);
            }

            var assembly = reader.GetString(reader.GetAssemblyReference((AssemblyReferenceHandle)outer.ResolutionScope).Name);
            var space = reader.GetString(reference.Namespace);
            return (assembly, reference.ResolutionScope.Kind == HandleKind.TypeReference ? null : space + "." + reader.GetString(reference.Name));
        }

        private static int ParameterCount(MetadataReader reader, MethodDefinition method)
        {
            var blob = reader.GetBlobReader(method.Signature);
            var header = blob.ReadSignatureHeader();
            if (header.IsGeneric)
            {
                blob.ReadCompressedInteger();
            }

            return blob.ReadCompressedInteger();
        }
    }
}
