using System.Globalization;
using System.Text.RegularExpressions;
using Moonwell.GameData;
using Moonwell.MapFiles;
using War3Net.Build.Extensions;
using War3Net.Build.Widget;

namespace Moonwell.Build
{
    /// <summary>
    /// Names what the ground and the doodads of another map use that <see cref="TerrainImport"/> does not take and the project
    /// does not have: its changed and new objects, and its imported files.
    /// </summary>
    internal static class TerrainNeeds
    {
        // The kinds of object a placed doodad or destructable is of, or drops, and the field holding each kind's name.
        private static readonly (Kind Kind, string Name)[] PlacedKinds = { (Kind.Doodad, "dnam"), (Kind.Destructable, "bnam"), (Kind.Item, "unam") };

        // Where a map puts its own tiles, cliffs and water, and its own doodads and tree textures, over the game's.
        private static readonly Regex GroundArt = new Regex(@"^(TerrainArt|ReplaceableTextures\\(Cliff|Water)|Doodads\\Terrain\\(City)?Cliff\w*)\\", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex DoodadArt = new Regex(@"^(Doodads|ReplaceableTextures\\\w*(Tree|Mushroom)\w*)\\", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex DeclaredId = new Regex(@"\bObjectId\(\s*""([^""]{4})""", RegexOptions.CultureInvariant);

        /// <summary>Warns of what the project lacks.</summary>
        /// <param name="from">The other map.</param>
        /// <param name="project">The project that takes its ground.</param>
        /// <param name="taken">The doodads it takes; null when it takes the ground alone.</param>
        /// <param name="stock">Whether the custom doodads, destructables and items were given their stock bases.</param>
        /// <param name="log">Where the warnings go.</param>
        public static void Log(OtherMap from, MapProject project, MapDoodads? taken, bool stock, TextWriter log)
        {
            var mine = ProjectFiles(project);
            Files("the ground", from.Names.Where(file => GroundArt.IsMatch(file)));
            if (taken == null)
            {
                return;
            }

            var ids = taken.Doodads.SelectMany(doodad => new[] { doodad.TypeId, doodad.SkinId })
                .Concat(taken.SpecialDoodads.Select(doodad => doodad.TypeId))
                .Concat(taken.Doodads.SelectMany(doodad => doodad.ItemTableSets).SelectMany(set => set.Items).Select(item => item.ItemId))
                .Select(Rawcodes.TextOf)
                .ToHashSet(StringComparer.Ordinal);
            var theirs = Objects(from.Read, from.Name, log).Where(one => ids.Contains(one.Key.Id)).OrderBy(one => one.Key.Id, StringComparer.Ordinal).ToList();
            var own = Objects(file => ReadFile(Path.Combine(project.MapFolder, file)), project.MapName, log);

            // shortcut: an id declared in code is found by its text, so one held in a constant, or a class that replaces a
            // standard object, is not seen; build the project and read its declarations if that is ever wanted.
            var declared = CompiledFiles.Sources(project, project.BuildFolder)
                .SelectMany(file => DeclaredId.Matches(CompiledFiles.ReadSource(file)).Select(found => found.Groups[1].Value))
                .Concat(own.Keys.Select(key => key.Id))
                .ToHashSet(StringComparer.Ordinal);
            var texts = MapTypes.TextsOf(ReadTexts(from, log));
            var lacking = theirs.Where(one => !own.TryGetValue(one.Key, out var same) || !same.IsSame(one.Value)).ToList();
            Say("objects of {0} that are not taken; declare them with the same ids, or make them in World Editor", lacking.Where(one => !declared.Contains(one.Key.Id)).Select(Described));
            Say("objects of {0} whose ids the project has too, and the project's are used; check that they are the same", lacking.Where(one => declared.Contains(one.Key.Id)).Select(Described));
            if (!stock && lacking.Any(one => one.Value.IsNew))
            {
                log.WriteLine("note: --stock places the stock base of each custom doodad, destructable and dropped item in place of the object, which the project then needs no declaration of");
            }

            var imported = from.Names.Where(file => DoodadArt.IsMatch(file) && !GroundArt.IsMatch(file))
                .Concat(theirs.SelectMany(one => one.Value.Values.Values).OfType<FieldValue.Text>().SelectMany(path => Imported(from, path.Value)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var textures = imported.Where(file => file.EndsWith(".mdx", StringComparison.OrdinalIgnoreCase))
                .SelectMany(model => AssetChecks.Textures(from.Read(model) ?? Array.Empty<byte>()))
                .SelectMany(texture => Imported(from, texture));
            Files("the doodads", imported.Concat(textures));

            void Say(string what, IEnumerable<string> names)
            {
                var all = string.Join(", ", names);
                if (all.Length > 0)
                {
                    log.WriteLine($"warning: the doodads use {string.Format(CultureInfo.InvariantCulture, what, from.Name)}: {all}");
                }
            }

            void Files(string user, IEnumerable<string> files)
            {
                var all = string.Join(", ", files.Distinct(StringComparer.OrdinalIgnoreCase).Where(file => !mine.Contains(AssetChecks.Key(file))));
                if (all.Length > 0)
                {
                    log.WriteLine($@"warning: {user} may use files of {from.Name} that are not taken; put them in assets\ at the same paths: {all}");
                }
            }

            string Described(KeyValuePair<(Kind Kind, string Id), MapObject> one)
            {
                var field = PlacedKinds.First(kind => kind.Kind == one.Key.Kind).Name;
                var name = one.Value.Values.TryGetValue((field, 0, 0), out var value) && value is FieldValue.Text text ? $" \"{MapTypes.TextOf(text.Value, texts)}\"" : string.Empty;
                return $"{Kinds.Key(one.Key.Kind)} {one.Key.Id}{name} ({(one.Value.IsNew ? $"new, from {one.Value.Base}" : "changed")})";
            }
        }

        // The other map's files that a text of its data names: under its extension or one the game swaps for it, with a number
        // before that for each variation of a model, and for a path with no extension (a tree's texture) under any of them.
        private static IEnumerable<string> Imported(OtherMap from, string text)
        {
            var path = text.Trim();
            var extension = Path.GetExtension(path);
            var paths = extension.Length > 0 ? new[] { path }
                : path.Contains('\\', StringComparison.Ordinal) ? new[] { path + ".blp", path + ".mdx" }
                : Array.Empty<string>();
            foreach (var found in paths.SelectMany(AssetChecks.Swapped).Where(from.Has))
            {
                yield return found;
            }

            if (extension.ToUpperInvariant() is not (".MDL" or ".MDX"))
            {
                yield break;
            }

            for (var variation = 0; ; variation++)
            {
                var found = AssetChecks.Swapped(path[..^extension.Length] + variation.ToString(CultureInfo.InvariantCulture) + extension).Where(from.Has).ToList();
                if (found.Count == 0)
                {
                    yield break;
                }

                foreach (var model in found)
                {
                    yield return model;
                }
            }
        }

        // The objects of a map's doodad, destructable and item files, the main and the skin file's halves together. A file that
        // cannot be read is warned of and left out, as only the warnings need it.
        private static Dictionary<(Kind Kind, string Id), MapObject> Objects(Func<string, byte[]?> read, string mapName, TextWriter log)
        {
            var objects = new Dictionary<(Kind Kind, string Id), MapObject>();
            foreach (var (kind, _) in PlacedKinds)
            {
                foreach (var name in new[] { Kinds.MainName(kind), Kinds.SkinName(kind) })
                {
                    ObjectFile file;
                    try
                    {
                        if (read(name) is not { } bytes)
                        {
                            continue;
                        }

                        file = ObjectFile.ReadLenient(kind, bytes, name);
                    }
                    catch (Exception failure) when (failure is ObjectFileException or BuildException or IOException)
                    {
                        log.WriteLine($"warning: {mapName}'s {name} cannot be read, so its objects are not checked: {failure.Message}");
                        continue;
                    }

                    foreach (var (entry, isNew) in file.Original.Select(one => (one, false)).Concat(file.Custom.Select(one => (one, true))))
                    {
                        var key = (kind, SourceObjectFile.IdOf(entry));
                        if (!objects.TryGetValue(key, out var one))
                        {
                            objects[key] = one = new MapObject(entry.BaseId, isNew, new Dictionary<(string, int, int), FieldValue>());
                        }

                        foreach (var mod in entry.Mods)
                        {
                            one.Values[Kinds.HasLevels(kind) ? (mod.Field, mod.Level, mod.Pointer) : (mod.Field, 0, 0)] = mod.Value;
                        }
                    }
                }
            }

            return objects;
        }

        // The other map's strings, which only name its objects here.
        private static War3Net.Build.Script.TriggerStrings? ReadTexts(OtherMap from, TextWriter log)
        {
            try
            {
                if (from.Read("war3map.wts") is not { } bytes)
                {
                    return null;
                }

                using var reader = new StreamReader(new MemoryStream(bytes));
                return reader.ReadTriggerStrings();
            }
            catch (Exception failure)
            {
                log.WriteLine($"warning: {from.Name}'s war3map.wts cannot be read, so its objects' names may be missing: {failure.Message}");
                return null;
            }
        }

        // The files the project's built map will have, by the key that takes the extensions the game swaps as one.
        private static HashSet<string> ProjectFiles(MapProject project)
        {
            return new[] { project.MapFolder, project.AssetsFolder }
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(folder, file)))
                .Select(file => AssetChecks.Key(Images.PackedName(file)))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        private static byte[]? ReadFile(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

        // An object of a map's files, with the values they change, by field, level and data pointer.
        private sealed record MapObject(string Base, bool IsNew, Dictionary<(string Field, int Level, int Pointer), FieldValue> Values)
        {
            public bool IsSame(MapObject other) =>
                Base == other.Base && IsNew == other.IsNew && Values.Count == other.Values.Count
                && Values.All(value => other.Values.TryGetValue(value.Key, out var its) && its.Equals(value.Value));
        }
    }
}
