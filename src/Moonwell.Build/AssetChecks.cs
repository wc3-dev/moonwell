using System.Globalization;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;
using Moonwell.GameData;
using Moonwell.MapFiles;

namespace Moonwell.Build
{
    /// <summary>
    /// Warns of the file paths the map's object data, code and models name that neither the game nor the map has (decision 251), and
    /// of the textures, models and sounds in the assets that nothing in the built map names (decision 252).
    /// </summary>
    public static class AssetChecks
    {
        // The extensions the game swaps for one another when it reads a file (game facts: .mdl reads .mdx, .blp reads .dds,
        // a sound path works with .wav, .flac or .ogg).
        private static readonly string[][] Kinds =
        {
            new[] { ".blp", ".dds", ".tga" },
            new[] { ".mdx", ".mdl" },
            new[] { ".wav", ".flac", ".ogg" },
            new[] { ".mp3" },
        };

        private static readonly Regex PathText = new Regex(@"[\w\-. ()\\/]+\.(?:blp|dds|tga|png|mdx|mdl|wav|flac|ogg|mp3)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>The line for a game whose files cannot be read: the paths are not checked. It is a warning when MOONWELL_WAR3 names a folder that holds no install, as that is a mistake and the scripts the build compiled with came from the cache; with simply no game, as on a build server, it is a note.</summary>
        /// <param name="reason">Why the files cannot be read.</param>
        /// <param name="wrongFolder">Whether MOONWELL_WAR3 names a folder with no install.</param>
        /// <param name="cacheRoot">The folder the build keeps the game's scripts in.</param>
        internal static string CannotRead(string reason, bool wrongFolder, string cacheRoot) =>
            wrongFolder
                ? $"warning: the game's files cannot be read ({reason}), so the paths the map names are not checked; the build compiled with the common.j and Blizzard.j kept in {cacheRoot}, not read from the game"
                : $"note: the game's files cannot be read ({reason}), so the paths the map names are not checked";

        /// <summary>Whether MOONWELL_WAR3 is set to a folder that holds no install.</summary>
        /// <param name="variable">The value of MOONWELL_WAR3; null or blank when it is not set.</param>
        internal static bool NamesNoInstall(string? variable) =>
            !string.IsNullOrWhiteSpace(variable) && !GameInstall.IsInstall(variable);

        /// <summary>Runs both checks on the staged map.</summary>
        /// <param name="project">The map project, staged.</param>
        /// <param name="targetPath">The map's built assembly.</param>
        /// <param name="objects">The declared objects; none for a map without Moonwell.Objects.</param>
        /// <param name="log">Where the warnings go.</param>
        /// <param name="standard">The standard data, for the variation count of an object that does not set its own; empty when not known.</param>
        /// <param name="set">The data set the standard values are read in.</param>
        public static void Run(MapProject project, string targetPath, IReadOnlyList<DeclaredObject> objects, TextWriter log, StandardData? standard = null, string? set = null)
        {
            standard ??= StandardData.Empty;
            GameFiles game;
            try
            {
                game = GameFiles.Open(GameInstall.Require(null));
            }
            catch (Exception failure) when (failure is IOException or InvalidDataException)
            {
                log.WriteLine(CannotRead(failure.Message, NamesNoInstall(Environment.GetEnvironmentVariable(GameInstall.Variable)), GameScripts.CacheRoot));
                return;
            }

            using (game)
            {
                var staged = Directory.GetFiles(project.StagedFolder, "*", SearchOption.AllDirectories)
                    .Select(file => Path.GetRelativePath(project.StagedFolder, file).Replace('/', '\\'))
                    .ToList();
                var inMap = new HashSet<string>(staged.Select(Key), StringComparer.OrdinalIgnoreCase);
                var declaredPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var references = DeclaredReferences(objects, declaredPaths, standard, set)
                    .Concat(CodeReferences(targetPath, declaredPaths))
                    .Concat(KeptReferences(project.StagedFolder, declaredPaths, standard, set))
                    .Concat(AssetDataReferences(project.AssetsFolder, game, standard, set));
                foreach (var reference in references)
                {
                    Check(reference, inMap, game, log);
                }

                foreach (var model in staged.Where(file => file.EndsWith(".mdx", StringComparison.OrdinalIgnoreCase)))
                {
                    foreach (var texture in Textures(File.ReadAllBytes(Path.Combine(project.StagedFolder, model))))
                    {
                        if (!inMap.Contains(Key(texture)) && !InGame(game, texture))
                        {
                            log.WriteLine($"warning: the model {model} names the texture {texture}, which neither the game nor the map has");
                        }
                    }
                }

                var unused = Unused(project, staged, game);
                if (unused.Count > 0)
                {
                    log.WriteLine("warning: nothing in the map names these assets, so they may be unused (a path the code puts together while the game runs is not seen):");
                    foreach (var file in unused)
                    {
                        log.WriteLine($@"  assets\{file}");
                    }
                }
            }
        }

        /// <summary>
        /// A path something names: who names it, the path, and the number of variations of a destructable's or doodad's model
        /// (at least 1), -1 for a path that is no such model.
        /// </summary>
        internal readonly record struct Reference(string User, string Path, int Variations = -1);

        // The paths a text holds: it may list several, split by commas (a buff's Target lists two models).
        internal static IEnumerable<string> PathsIn(string text)
        {
            return text.Split(',').Select(piece => WithoutStorage(piece.Trim().Trim('"').Trim())).Where(IsPath);
        }

        // A path the game reads from one of its storages (war3.w3mod:, war3.w3mod:_de.w3mod:, as StockAssets writes it)
        // is checked as the path inside the storage.
        private static string WithoutStorage(string path)
        {
            while (true)
            {
                var colon = path.IndexOf(':');
                if (colon <= 0 || !path[..colon].EndsWith(".w3mod", StringComparison.OrdinalIgnoreCase) || path[..colon].IndexOfAny(new[] { '\\', '/' }) >= 0)
                {
                    return path;
                }

                path = path[(colon + 1)..];
            }
        }

        // Each path the declared objects' values name, once for each class and field; the paths go into data too.
        private static IEnumerable<Reference> DeclaredReferences(IReadOnlyList<DeclaredObject> objects, HashSet<string> data, StandardData standard, string? set)
        {
            var seen = new HashSet<(string, string)>();
            foreach (var declared in objects)
            {
                var variations = VariationCount(declared.Kind, declared.Changed.Select(one => (one.Key.Split(':')[0], one.Value)), standard, set, declared.StandardRoot);
                foreach (var (field, value) in declared.Changed)
                {
                    if (value is not string text)
                    {
                        continue;
                    }

                    foreach (var path in PathsIn(text))
                    {
                        data.Add(path);
                        if (seen.Add(($"{declared.ClassName}: {field}", path)))
                        {
                            yield return new Reference($"{declared.ClassName}: {field}", path, IsModelField(declared.Kind, field.Split(':')[0]) ? variations : -1);
                        }
                    }
                }
            }
        }

        // Each path the map's own code names, once for each type. A path object data names is not named again for code, as a
        // constructor that sets it has it.
        private static IEnumerable<Reference> CodeReferences(string targetPath, HashSet<string> data)
        {
            var seen = new HashSet<(string, string)>();
            foreach (var assembly in CompiledFiles.MapAssemblies(targetPath))
            {
                foreach (var (type, text) in CodeStrings(assembly))
                {
                    foreach (var path in PathsIn(text))
                    {
                        if (!data.Contains(path) && seen.Add((type, path)))
                        {
                            yield return new Reference($"{type}'s code", path);
                        }
                    }
                }
            }
        }

        // The paths the staged object files name that no declared object does: the source map's objects no class declares.
        private static IEnumerable<Reference> KeptReferences(string stagedFolder, HashSet<string> data, StandardData standard, string? set)
        {
            var seen = new HashSet<(string, string)>();
            foreach (var fileKind in Moonwell.MapFiles.Kinds.All)
            {
                var kind = Moonwell.MapFiles.Kinds.Key(fileKind);
                foreach (var name in new[] { Moonwell.MapFiles.Kinds.MainName(fileKind), Moonwell.MapFiles.Kinds.SkinName(fileKind) })
                {
                    var file = System.IO.Path.Combine(stagedFolder, name);
                    if (!File.Exists(file))
                    {
                        continue;
                    }

                    ObjectFile objectFile;
                    try
                    {
                        objectFile = ObjectFile.ReadLenient(fileKind, File.ReadAllBytes(file), name);
                    }
                    catch (ObjectFileException)
                    {
                        continue;
                    }

                    foreach (var entry in objectFile.Original.Concat(objectFile.Custom))
                    {
                        var id = SourceObjectFile.IdOf(entry);
                        var variations = VariationCount(kind, entry.Mods.Select(mod => (mod.Field, (object?)SourceObjectFile.ValueOf(mod))), standard, set, entry.BaseId.Length > 0 ? entry.BaseId : entry.Id);
                        foreach (var mod in entry.Mods)
                        {
                            if (SourceObjectFile.ValueOf(mod) is not string text)
                            {
                                continue;
                            }

                            foreach (var path in PathsIn(text))
                            {
                                if (!data.Contains(path) && seen.Add(($"{name} {id}: {mod.Field}", path)))
                                {
                                    yield return new Reference($"{name} {id}: {mod.Field}", path, IsModelField(kind, mod.Field) ? variations : -1);
                                }
                            }
                        }
                    }
                }
            }
        }

        // The paths the object data in the assets' own SLK and text files name: those at the game's paths, which replace the game's.
        private static IEnumerable<Reference> AssetDataReferences(string assetsFolder, GameFiles game, StandardData standard, string? set)
        {
            var files = AssetFiles.Find(assetsFolder)
                .Where(file => file.EndsWith(".slk", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".txt", StringComparison.OrdinalIgnoreCase));
            foreach (var file in files)
            {
                if (game.Find(file, "hd") == null)
                {
                    continue;
                }

                var lines = File.ReadAllLines(System.IO.Path.Combine(assetsFolder, file), Encoding.Latin1);
                var cells = file.EndsWith(".slk", StringComparison.OrdinalIgnoreCase) ? SlkCells(lines, file, standard, set) : TextCells(lines);
                var seen = new HashSet<(string, string)>();
                foreach (var (row, field, text, variations) in cells)
                {
                    foreach (var path in PathsIn(text))
                    {
                        if (seen.Add(($"{row} {field}", path)))
                        {
                            yield return new Reference($@"assets\{file}: {row} {field}", path, variations);
                        }
                    }
                }
            }
        }

        // A text file of sections: [id] and then key=value lines; a line that starts with // is a comment.
        private static IEnumerable<(string Row, string Field, string Text, int Variations)> TextCells(string[] lines)
        {
            var section = string.Empty;
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    section = line[1..^1];
                    continue;
                }

                var equals = line.IndexOf('=');
                if (equals > 0)
                {
                    yield return (section, line[..equals].Trim(), line[(equals + 1)..], -1);
                }
            }
        }

        // A table in SLK form: C records with an X column and a Y row (each stays as it was when a record leaves it out) and a K
        // value, a number or a quoted text. The first row names the columns, the first column the rows. A destructable's or
        // doodad's table has the number of variations in numVar.
        private static IEnumerable<(string Row, string Field, string Text, int Variations)> SlkCells(string[] lines, string file, StandardData standard, string? set)
        {
            var values = new Dictionary<(int Column, int Row), string>();
            int column = 1, row = 1;
            foreach (var line in lines)
            {
                if (!line.StartsWith("C;", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (var part in line.Split(';').Skip(1).Where(part => part.Length > 0))
                {
                    var rest = part[1..];
                    if (part[0] == 'X' && int.TryParse(rest, out var x))
                    {
                        column = x;
                    }
                    else if (part[0] == 'Y' && int.TryParse(rest, out var y))
                    {
                        row = y;
                    }
                    else if (part[0] == 'K')
                    {
                        values[(column, row)] = rest.Trim('"');
                    }
                }
            }

            var headers = values.Where(one => one.Key.Row == 1).ToDictionary(one => one.Key.Column, one => one.Value);
            var withVariations = System.IO.Path.GetFileName(file).ToLowerInvariant() is "destructabledata.slk" or "doodads.slk";
            var numbers = withVariations
                ? headers.Where(one => string.Equals(one.Value, "numVar", StringComparison.OrdinalIgnoreCase)).Select(one => one.Key).FirstOrDefault()
                : 0;
            foreach (var one in values.Where(one => one.Key.Row > 1).OrderBy(one => one.Key.Row).ThenBy(one => one.Key.Column))
            {
                var name = headers.GetValueOrDefault(one.Key.Column, one.Key.Column.ToString(CultureInfo.InvariantCulture));
                var count = -1;
                if (withVariations && string.Equals(name, "file", StringComparison.OrdinalIgnoreCase))
                {
                    if (numbers > 0 && values.TryGetValue((numbers, one.Key.Row), out var number) && int.TryParse(number, out var parsed))
                    {
                        count = Math.Max(parsed, 1);
                    }
                    else
                    {
                        // A row that leaves numVar out is the standard object of its id, or a custom one with no base known here.
                        var rowId = values.GetValueOrDefault((1, one.Key.Row), string.Empty);
                        count = StandardCount(file.EndsWith("doodads.slk", StringComparison.OrdinalIgnoreCase) ? "dvar" : "bvar", rowId, standard, set);
                    }
                }

                yield return (values.GetValueOrDefault((1, one.Key.Row), one.Key.Row.ToString(CultureInfo.InvariantCulture)), name, one.Value, count);
            }
        }

        // The model file field of a destructable (bfil) and of a doodad (dfil): the game reads a variation's file for those.
        private static bool IsModelField(string kind, string field)
        {
            return (kind == "destructable" && field == "bfil") || (kind == "doodad" && field == "dfil");
        }

        // The number of variations an object sets (bvar, dvar), at least 1; else its base object's standard count; 1 when neither is known.
        private static int VariationCount(string kind, IEnumerable<(string Field, object? Value)> values, StandardData standard, string? set, string baseId)
        {
            var field = kind == "destructable" ? "bvar" : kind == "doodad" ? "dvar" : string.Empty;
            foreach (var (name, value) in values)
            {
                if (name == field && value is int or float)
                {
                    return Math.Max(1, Convert.ToInt32(value, CultureInfo.InvariantCulture));
                }
            }

            return field.Length == 0 ? 1 : StandardCount(field, baseId, standard, set);
        }

        // The variation count the standard data gives an object, at least 1; 1 when it has none.
        private static int StandardCount(string field, string standardId, StandardData standard, string? set)
        {
            var text = standardId.Length == 0 ? null : standard.Value(standardId, field, 0, set);
            return text != null && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) ? Math.Max(1, count) : 1;
        }

        private static void Check(Reference reference, HashSet<string> inMap, GameFiles game, TextWriter log)
        {
            bool Has(string path) => inMap.Contains(Key(path)) || InGame(game, path);
            if (Has(reference.Path))
            {
                return;
            }

            // The game loads a destructable's or doodad's model with the variation's number before the extension (RuinsArchway0_.mdl
            // gives RuinsArchway0_0.mdx up to _2.mdx: from a map's observation, not recorded in the game facts), so those files count.
            var extension = System.IO.Path.GetExtension(reference.Path);
            if (reference.Variations > 0 && extension.ToUpperInvariant() is ".MDL" or ".MDX")
            {
                var missing = Enumerable.Range(0, reference.Variations)
                    .Select(number => reference.Path[..^extension.Length] + number.ToString(CultureInfo.InvariantCulture) + extension)
                    .FirstOrDefault(path => !Has(path));
                if (missing == null)
                {
                    return;
                }

                log.WriteLine($"warning: {reference.User} names {reference.Path}, whose variation {missing} neither the game nor the map has");
                return;
            }

            log.WriteLine($"warning: {reference.User} names {reference.Path}, which neither the game nor the map has");
        }

        /// <summary>
        /// The texture paths a model (.mdx) names, once each: its TEXS chunk, 268 bytes a texture, the path the 260 after the
        /// first 4. A texture with no path (team colour and the other replaceable ones) is left out, and a file that is no
        /// model gives none.
        /// </summary>
        public static IReadOnlyList<string> Textures(byte[] model)
        {
            var found = new List<string>();
            if (model.Length < 4 || Encoding.ASCII.GetString(model, 0, 4) != "MDLX")
            {
                return found;
            }

            for (var at = 4; at + 8 <= model.Length;)
            {
                var size = BitConverter.ToInt32(model, at + 4);
                if (size < 0 || at + 8 + (long)size > model.Length)
                {
                    break;
                }

                if (Encoding.ASCII.GetString(model, at, 4) == "TEXS")
                {
                    for (var texture = at + 8; texture + 268 <= at + 8 + size; texture += 268)
                    {
                        var path = Encoding.Latin1.GetString(model, texture + 4, 260);
                        var end = path.IndexOf('\0');
                        path = (end < 0 ? path : path[..end]).Trim();
                        if (path.Length > 0 && !found.Contains(path, StringComparer.OrdinalIgnoreCase))
                        {
                            found.Add(path);
                        }
                    }
                }

                at += 8 + size;
            }

            return found;
        }

        // A path ends in one of the extensions the game swaps (.png is not one, as the map holds an asset's PNG as a BLP) and
        // has no character a path cannot ("{0}.blp" is a format).
        private static bool IsPath(string text)
        {
            var extension = Path.GetExtension(text);
            return text.Length > extension.Length
                && text.IndexOfAny(new[] { '{', '}', '<', '>', '|', '"', '*', '?', '\n', '\r', '\t' }) < 0
                && Kinds.Any(kind => kind.Contains(extension, StringComparer.OrdinalIgnoreCase));
        }

        // The path without its extension and the kind of file, as the game finds one of a kind under another of its extensions.
        internal static string Key(string path)
        {
            var normalized = path.Trim().Replace('/', '\\').TrimStart('\\');
            var extension = Path.GetExtension(normalized);
            var kind = Array.FindIndex(Kinds, members => members.Contains(extension, StringComparer.OrdinalIgnoreCase));
            return kind < 0 ? normalized : normalized[..^extension.Length] + "|" + kind;
        }

        private static bool InGame(GameFiles game, string path) => FindInGame(game, path, "hd") != null;

        /// <summary>Where the game's storage has a path, under its own extension or one the game swaps for it; null when it has none.</summary>
        internal static string? FindInGame(GameFiles game, string path, string mode)
        {
            return Swapped(path).Select(other => game.Find(other, mode)).FirstOrDefault(found => found != null);
        }

        /// <summary>A path under each extension the game swaps for its own, its own among them; alone when the game swaps none.</summary>
        internal static IEnumerable<string> Swapped(string path)
        {
            var extension = Path.GetExtension(path);
            var kind = Kinds.FirstOrDefault(members => members.Contains(extension, StringComparer.OrdinalIgnoreCase)) ?? new[] { extension };
            var stem = path[..^extension.Length];
            return kind.Select(other => stem + other);
        }

        // The textures, models and sounds of the assets whose path no other file of the built map has, that replace no file of
        // the game and that the game does not read by a name made from another's (a grey copy, a portrait).
        private static List<string> Unused(MapProject project, IReadOnlyList<string> staged, GameFiles game)
        {
            if (!Directory.Exists(project.AssetsFolder))
            {
                return new List<string>();
            }

            // The import list names every asset, so it says nothing of which are used.
            var mentions = staged.Where(file => !string.Equals(file, ImportList.FileName, StringComparison.OrdinalIgnoreCase)).ToDictionary(file => file, file => Mentions(Path.Combine(project.StagedFolder, file)), StringComparer.OrdinalIgnoreCase);
            var unused = new List<string>();
            foreach (var file in AssetFiles.Find(project.AssetsFolder))
            {
                var packed = Images.PackedName(file);
                var basePath = StripTierPrefix(packed);
                var isTierOverride = !string.Equals(basePath, packed, StringComparison.OrdinalIgnoreCase);
                // A texture with a looks table beside it is the source of its copies (decision 321).
                if (!IsPath(packed)
                    || InGame(game, packed)
                    || IsGreyCopy(packed)
                    || (isTierOverride && (InGame(game, basePath) || IsGreyCopy(basePath)))
                    || File.Exists(Path.Combine(project.AssetsFolder, Path.ChangeExtension(file, null) + LookFiles.Extension)))
                {
                    continue;
                }

                var stems = new List<string> { Stem(packed) };
                if (stems[0].EndsWith("_portrait", StringComparison.Ordinal))
                {
                    stems.Add(stems[0][..^"_portrait".Length]);
                }

                if (isTierOverride)
                {
                    var baseStem = Stem(basePath);
                    stems.Add(baseStem);
                    if (baseStem.EndsWith("_portrait", StringComparison.Ordinal))
                    {
                        stems.Add(baseStem[..^"_portrait".Length]);
                    }
                }

                var named = mentions.Any(entry => !string.Equals(entry.Key, packed, StringComparison.OrdinalIgnoreCase)
                    && entry.Value.Any(text => stems.Any(stem => text.EndsWith(stem, StringComparison.Ordinal))));
                if (!named)
                {
                    unused.Add(file);
                }
            }

            return unused;
        }

        // A file under a <name>.w3mod folder (_DE.w3mod, _HD.w3mod, war3.w3mod) replaces the file of the same path outside it.
        private static string StripTierPrefix(string packed)
        {
            var slash = packed.IndexOf('\\');
            if (slash > 0 && packed[..slash].EndsWith(".w3mod", StringComparison.OrdinalIgnoreCase))
            {
                return packed[(slash + 1)..];
            }

            return packed;
        }

        private static bool IsGreyCopy(string packed)
        {
            return packed.StartsWith(@"ReplaceableTextures\CommandButtonsDisabled\DIS", StringComparison.OrdinalIgnoreCase);
        }

        // Lower case, with \ between folders and no extension: how a mention and an asset are compared.
        private static string Stem(string path)
        {
            var normalized = path.Replace(@"\\", @"\").Replace('/', '\\').ToLowerInvariant();
            return normalized[..^Path.GetExtension(normalized).Length];
        }

        // The paths a file of the map has in it, read as bytes, as a script, an object file, a TOC or a model holds them.
        private static HashSet<string> Mentions(string file)
        {
            var text = Encoding.Latin1.GetString(File.ReadAllBytes(file));
            return PathText.Matches(text).Select(match => Stem(match.Value)).ToHashSet(StringComparer.Ordinal);
        }

        // Each string literal of an assembly's code with the type whose method loads it, the outer type for a lambda's.
        private static IEnumerable<(string Type, string Text)> CodeStrings(string assemblyPath)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new PEReader(stream);
            var metadata = pe.GetMetadataReader();
            var strings = new HashSet<int>();
            for (var handle = MetadataTokens.UserStringHandle(1); !handle.IsNil; handle = metadata.GetNextHandle(handle))
            {
                strings.Add(MetadataTokens.GetHeapOffset(handle));
            }

            var found = new List<(string, string)>();
            foreach (var typeHandle in metadata.TypeDefinitions)
            {
                var type = metadata.GetTypeDefinition(typeHandle);
                var owner = OuterName(metadata, type);
                foreach (var methodHandle in type.GetMethods())
                {
                    var method = metadata.GetMethodDefinition(methodHandle);
                    if (method.RelativeVirtualAddress == 0)
                    {
                        continue;
                    }

                    var il = pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!;
                    for (var i = 0; i + 4 < il.Length; i++)
                    {
                        // ldstr and a user string's token; a byte of another operand that looks like one is taken only if the token is a string's.
                        if (il[i] != 0x72 || il[i + 4] != 0x70)
                        {
                            continue;
                        }

                        var offset = il[i + 1] | (il[i + 2] << 8) | (il[i + 3] << 16);
                        if (strings.Contains(offset))
                        {
                            found.Add((owner, metadata.GetUserString(MetadataTokens.UserStringHandle(offset))));
                            i += 4;
                        }
                    }
                }
            }

            return found;
        }

        // The type's full name, nested types after their outer type's; a type the compiler made (a lambda's) gives its outer type's.
        private static string OuterName(MetadataReader metadata, TypeDefinition type)
        {
            while (type.IsNested && metadata.GetString(type.Name).StartsWith('<'))
            {
                type = metadata.GetTypeDefinition(type.GetDeclaringType());
            }

            var name = metadata.GetString(type.Name);
            if (type.IsNested)
            {
                return OuterName(metadata, metadata.GetTypeDefinition(type.GetDeclaringType())) + "." + name;
            }

            var space = metadata.GetString(type.Namespace);
            return space.Length == 0 ? name : space + "." + name;
        }
    }
}
