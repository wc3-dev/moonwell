using System.Reflection.Metadata;
using System.Text;

namespace Moonwell.Build
{
    /// <summary>
    /// What a map using player files gets (decision 179): Moonwell's store ability, whose tooltips hold a file's pieces when
    /// it is read back, and the folder of CustomMapData its files go in. A tooltip holds a piece only on a level that has
    /// one (game facts, 11-03), so the store has 100 levels with a tooltip and an extended tooltip on each: 200 pieces.
    /// </summary>
    public static class FileStore
    {
        /// <summary>The store ability's id, Moonwell's own (the runtime's FileText.StoreId): no class of the map and no object of the source map may have it.</summary>
        public const string Id = "AMWf";

        /// <summary>The key of the store among the object ids, as the dummy type's.</summary>
        public const string ClassName = "Moonwell#files";

        private const int Levels = 100;

        /// <summary>The store as an object to write: a copy of Storm Bolt (the probe's, 11-03) with 100 levels and a "-" in both tooltips of each.</summary>
        public static DeclaredObject Object { get; } = new DeclaredObject(
            ClassName,
            "ability",
            "AHtb",
            false,
            Id,
            null,
            Changes(),
            Array.Empty<string>());

        /// <summary>Whether a map's code uses player files, PlayerFile, a scope's ReadFile or saves, read from its built assemblies' metadata without loading them.</summary>
        public static bool UsedBy(string assemblyPath)
        {
            return Declarations.ReferencesType(assemblyPath, "Moonwell", "PlayerFile")
                || Declarations.ReferencesType(assemblyPath, "Moonwell", "SaveGame")
                || CompiledFiles.MapAssemblies(assemblyPath).Any(ReadsFiles)
                || UsesPackageThatReadsFiles(assemblyPath);
        }

        // A Moonwell package the map uses (Moonwell.Kit's SettingsWindow) may read or write a player file itself, with nothing of that in the map's code: the map uses the files when its code names a type of such a package that does.
        private static bool UsesPackageThatReadsFiles(string assemblyPath)
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(assemblyPath))!;
            foreach (var package in CompiledFiles.UsedPackages(assemblyPath))
            {
                var path = Path.Combine(folder, package + ".dll");
                if (package != "Moonwell" && File.Exists(path)
                    && TypesReadingFiles(path).Any(type => Declarations.ReferencesType(assemblyPath, type.Namespace, type.Name)))
                {
                    return true;
                }
            }

            return false;
        }

        // The outer types of an assembly with a method that calls PlayerFile, SaveGame or a scope's ReadFile.
        private static List<(string Namespace, string Name)> TypesReadingFiles(string assemblyPath)
        {
            var found = new List<(string, string)>();
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
            var metadata = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
            var calls = new HashSet<int>();
            foreach (var handle in metadata.MemberReferences)
            {
                var member = metadata.GetMemberReference(handle);
                if (member.Parent.Kind != System.Reflection.Metadata.HandleKind.TypeReference)
                {
                    continue;
                }

                var type = metadata.GetTypeReference((System.Reflection.Metadata.TypeReferenceHandle)member.Parent);
                if (metadata.GetString(type.Namespace) != "Moonwell")
                {
                    continue;
                }

                var owner = metadata.GetString(type.Name);
                if (owner is "PlayerFile" or "SaveGame" || (owner == "Scope" && metadata.GetString(member.Name) == "ReadFile"))
                {
                    calls.Add(System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(handle));
                }
            }

            if (calls.Count == 0)
            {
                return found;
            }

            foreach (var typeHandle in metadata.TypeDefinitions)
            {
                var type = metadata.GetTypeDefinition(typeHandle);
                foreach (var methodHandle in type.GetMethods())
                {
                    var method = metadata.GetMethodDefinition(methodHandle);
                    if (method.RelativeVirtualAddress == 0)
                    {
                        continue;
                    }

                    var il = pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!;
                    for (var position = 0; position < il.Length;)
                    {
                        var code = il[position++];
                        var opCode = SetterScan.OpCodesByValue[code == 0xFE ? unchecked((short)(0xFE00 | il[position++])) : code];
                        if ((opCode == System.Reflection.Emit.OpCodes.Call || opCode == System.Reflection.Emit.OpCodes.Callvirt)
                            && calls.Contains(BitConverter.ToInt32(il, position)))
                        {
                            var outer = type;
                            while (outer.IsNested)
                            {
                                outer = metadata.GetTypeDefinition(outer.GetDeclaringType());
                            }

                            found.Add((metadata.GetString(outer.Namespace), metadata.GetString(outer.Name)));
                            break;
                        }

                        position += SetterScan.OperandSize(opCode.OperandType, il, position);
                    }
                }
            }

            return found;
        }

        /// <summary>
        /// The first type of the map's code, its own libraries among it, that may pass <c>encrypted: true</c> to
        /// <c>PlayerFile.Write</c>, <c>PlayerFile.Read</c> or a scope's <c>ReadFile</c>; null when none does (J190). The flag is
        /// the call's last argument, so a call whose argument just before it is anything but a constant false counts.
        /// </summary>
        public static string? EncryptedBy(string assemblyPath)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Select(EncryptedIn).FirstOrDefault(found => found != null);
        }

        private static string? EncryptedIn(string assemblyPath)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
            var metadata = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
            var calls = new HashSet<int>();
            foreach (var handle in metadata.MemberReferences)
            {
                var member = metadata.GetMemberReference(handle);
                if (member.Parent.Kind != System.Reflection.Metadata.HandleKind.TypeReference)
                {
                    continue;
                }

                var type = metadata.GetTypeReference((System.Reflection.Metadata.TypeReferenceHandle)member.Parent);
                var owner = metadata.GetString(type.Namespace) == "Moonwell" ? metadata.GetString(type.Name) : null;
                var name = metadata.GetString(member.Name);
                if ((owner == "PlayerFile" && name is "Write" or "Read") || (owner == "Scope" && name == "ReadFile"))
                {
                    calls.Add(System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(handle));
                }
            }

            if (calls.Count == 0)
            {
                return null;
            }

            foreach (var typeHandle in metadata.TypeDefinitions)
            {
                var type = metadata.GetTypeDefinition(typeHandle);
                foreach (var methodHandle in type.GetMethods())
                {
                    var method = metadata.GetMethodDefinition(methodHandle);
                    if (method.RelativeVirtualAddress == 0)
                    {
                        continue;
                    }

                    var il = pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!;
                    var before = System.Reflection.Emit.OpCodes.Nop;
                    for (var position = 0; position < il.Length;)
                    {
                        var code = il[position++];
                        var opCode = SetterScan.OpCodesByValue[code == 0xFE ? unchecked((short)(0xFE00 | il[position++])) : code];
                        if ((opCode == System.Reflection.Emit.OpCodes.Call || opCode == System.Reflection.Emit.OpCodes.Callvirt)
                            && calls.Contains(BitConverter.ToInt32(il, position)) && before != System.Reflection.Emit.OpCodes.Ldc_I4_0)
                        {
                            return OuterName(metadata, type);
                        }

                        position += SetterScan.OperandSize(opCode.OperandType, il, position);
                        before = opCode;
                    }
                }
            }

            return null;
        }

        // The type's name, nested types after their outer type's; a type the compiler made (a lambda's) gives its outer type's.
        private static string OuterName(System.Reflection.Metadata.MetadataReader metadata, System.Reflection.Metadata.TypeDefinition type)
        {
            while (type.IsNested && metadata.GetString(type.Name).StartsWith('<'))
            {
                type = metadata.GetTypeDefinition(type.GetDeclaringType());
            }

            var name = metadata.GetString(type.Name);
            return type.IsNested ? OuterName(metadata, metadata.GetTypeDefinition(type.GetDeclaringType())) + "." + name : name;
        }

        // A call of ReadFile is a member reference whose parent is Moonwell's Scope, where it is declared.
        private static bool ReadsFiles(string assemblyPath)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
            var metadata = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
            foreach (var handle in metadata.MemberReferences)
            {
                var member = metadata.GetMemberReference(handle);
                if (member.Parent.Kind != System.Reflection.Metadata.HandleKind.TypeReference || metadata.GetString(member.Name) != "ReadFile")
                {
                    continue;
                }

                var type = metadata.GetTypeReference((System.Reflection.Metadata.TypeReferenceHandle)member.Parent);
                if (metadata.GetString(type.Name) == "Scope" && metadata.GetString(type.Namespace) == "Moonwell")
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The install line of the save folder for a map that uses files; none when it does not.</summary>
        public static IReadOnlyList<string> Installs(string assemblyPath, MapSettings settings, MapProject project)
        {
            return UsedBy(assemblyPath)
                ? new[] { $"global::Moonwell.Runtime.InstallSaveFolder(\"{FolderOf(settings, project)}\");" }
                : Array.Empty<string>();
        }

        /// <summary>The save folder: the map's SaveFolder, else its name, else the project's, in letters and digits only, and hyphens and underscores in a SaveFolder the map sets (a packed file named with Å was not found, 10-26; hyphen and underscore folders read back equal, 12-11; a folder from the name keeps its pre-0.34.0 spelling, so saves are not lost).</summary>
        public static string FolderOf(MapSettings settings, MapProject project)
        {
            var names = new[] { settings.SaveFolder, settings.Name, project.Name };
            for (var i = 0; i < names.Length; i++)
            {
                var name = names[i];
                var folder = new StringBuilder();
                foreach (var c in name)
                {
                    // Only a SaveFolder the map sets keeps hyphens and underscores: a folder taken from the name keeps the one it had before 0.34.0, and with it the players' saves.
                    if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || (i == 0 && (c == '-' || c == '_')))
                    {
                        folder.Append(c);
                    }
                }

                if (folder.Length > 0)
                {
                    return folder.ToString();
                }
            }

            return "Map";
        }

        /// <summary>Fails the build when a class of the map, or an object of the source map, has the store's id.</summary>
        /// <param name="ids">The object id of each declared class and carrier.</param>
        /// <param name="sourceMapIds">The ids the source map's object files define.</param>
        /// <exception cref="BuildException">One has the store's id.</exception>
        public static void Check(IReadOnlyDictionary<string, string> ids, IReadOnlySet<string> sourceMapIds)
        {
            foreach (var entry in ids.OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                if (entry.Value == Id)
                {
                    throw new BuildException($"{entry.Key} has the id {Id}, which Moonwell keeps for the ability that reads player files back; give it another id");
                }
            }

            if (sourceMapIds.Contains(Id))
            {
                throw new BuildException($"the map's object files define {Id}, which Moonwell keeps for the ability that reads player files back; give that object another id in World Editor");
            }
        }

        /// <summary>
        /// Whether a map that uses files or the bonus stats references Moonwell.Objects though its code uses none of it, so the compiler left the
        /// reference out of the assembly: the deps file each build writes anew still names the package.
        /// </summary>
        public static bool ReferencesObjects(string assemblyPath)
        {
            var deps = Path.ChangeExtension(assemblyPath, ".deps.json");
            if (!(UsedBy(assemblyPath) || BonusAbilities.UsedBy(assemblyPath)) || !File.Exists(deps))
            {
                return false;
            }

            using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(deps));
            return document.RootElement.TryGetProperty("libraries", out var libraries)
                && libraries.EnumerateObject().Any(library => library.Name.StartsWith(Declarations.ObjectsAssemblyName + "/", StringComparison.Ordinal));
        }

        /// <summary>Fails the build of a map that uses files without Moonwell.Objects, which writes the store into the object files.</summary>
        /// <exception cref="BuildException">The map uses files.</exception>
        public static void CheckWithoutObjects(string assemblyPath)
        {
            if (UsedBy(assemblyPath))
            {
                throw new BuildException("PlayerFile and saves read files back through an ability Moonwell declares, which needs the Moonwell.Objects package: add a reference to it");
            }
        }

        private static SortedDictionary<string, object?> Changes()
        {
            var changes = new SortedDictionary<string, object?>(StringComparer.Ordinal)
            {
                ["alev"] = Levels,
                ["anam"] = "Files (Moonwell)",
            };
            for (var level = 1; level <= Levels; level++)
            {
                changes["atp1:" + level] = "-";
                changes["aub1:" + level] = "-";
            }

            return changes;
        }
    }
}
