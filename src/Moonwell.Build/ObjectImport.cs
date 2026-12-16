using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Moonwell.GameData;
using Moonwell.MapFiles;

namespace Moonwell.Build
{
    /// <summary>
    /// The second half of <c>moonwell import</c> (decision 257): the map's object data as C# classes. Each object of the map's
    /// object files becomes a declared class in <c>Objects/</c>, a new one with its <c>[ObjectId]</c> and a changed standard one
    /// <c>[Replaces]</c>, each field set as the standard classes have it (a property, <c>Set(field, level, value)</c> for one
    /// value per level, a list or reference by its classes), and leaves the files. An object with a field the classes cannot
    /// say (no such field, an id no object has, a choice no value of its enum) stays whole in the files, which the build keeps
    /// beside the declared ones, and the log names it with why. An object a class names but cannot say itself is named by its id
    /// (<c>Requires.Add("tec1")</c>), a list that repeats an entry is built by <c>Append</c>, a list of one level by <c>At(level)</c>,
    /// and an empty choice or reference is <c>None</c> or <c>Clear()</c> (J253 to J255).
    /// </summary>
    public static class ObjectImport
    {
        private const string Folder = "Objects";

        // The field holding each kind's name, which names the class.
        private static readonly Dictionary<Kind, string> NameFields = new Dictionary<Kind, string>
        {
            [Kind.Unit] = "unam",
            [Kind.Item] = "unam",
            [Kind.Destructable] = "bnam",
            [Kind.Doodad] = "dnam",
            [Kind.Ability] = "anam",
            [Kind.Buff] = "fnam",
            [Kind.Upgrade] = "gnam",
        };

        /// <summary>Converts the project's object files; the project must build, as the standard classes are read from its copy of Moonwell.Objects.</summary>
        /// <param name="projectFolder">The project <c>moonwell import</c> made.</param>
        /// <param name="log">Where what was converted and what stayed is told.</param>
        public static void Run(string projectFolder, TextWriter log)
        {
            var project = MapProject.Find(projectFolder);
            var placed = PlacedWriter.Read(project);
            PlacedWriter.Write(project, placed, false);
            LuaLibraries.WriteBindings(project);
            DataWriter.Write(project);
            // The build's output is kept from the import's log, but a failure names its error lines: a version whose packages are
            // not on nuget.org yet fails with NU1102, which "dotnet build failed" alone did not say (I63).
            var output = new StringWriter();
            string targetPath;
            try
            {
                targetPath = DotnetBuild.Run(project, false, output);
            }
            catch (BuildException failure)
            {
                var errors = DotnetBuild.ErrorLines(output.ToString().Split('\n'));
                throw errors.Count == 0 ? failure : new BuildException(failure.Message + ":" + Environment.NewLine + string.Join(Environment.NewLine, errors));
            }

            var objectsDll = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(targetPath))!, Declarations.ObjectsAssemblyName + ".dll");

            // The values the build compares with: the standard objects' own, under the tables the map's data option reads, and the
            // map's hero bonuses.
            var settings = MapSettingsReader.Read(targetPath, project);
            var set = GameData.Of(settings.DataSet, settings.DataVersion, settings.Melee).ValueSet;
            var data = StandardData.Read(objectsDll);
            var bonus = ReferenceEquals(data, StandardData.Empty) ? new HeroBonus(0f, 0f) : MapMisc.Read(MapMisc.FolderOf(project), data.Misc(set));
            var context = new MapLoadContext(Path.GetDirectoryName(objectsDll)!);
            try
            {
                Convert(project, new Standards(context.Open(objectsDll)) { Data = data, Set = set, Bonus = bonus }, log);
            }
            finally
            {
                context.Unload();
            }
        }

        /// <summary>Converts the project's object files with the standard classes given.</summary>
        internal static void Convert(MapProject project, Standards standards, TextWriter log)
        {
            var texts = MapTypes.TextsOf(War3Net.Build.Map.Open(project.MapFolder, War3Net.Build.MapFiles.TriggerStrings).TriggerStrings);
            var files = new List<(Kind Kind, string Path, ObjectFile File)>();
            foreach (var kind in Enum.GetValues<Kind>())
            {
                foreach (var name in new[] { Kinds.MainName(kind), Kinds.SkinName(kind) })
                {
                    var path = Path.Combine(project.MapFolder, name);
                    if (File.Exists(path))
                    {
                        files.Add((kind, path, ObjectFile.ReadLenient(kind, File.ReadAllBytes(path), name)));
                    }
                }
            }

            // Every object of the files, the main and the skin file's halves together, named before any is written, as one may
            // name another in a list.
            var objects = new List<MapObject>();
            foreach (var (kind, _, file) in files)
            {
                foreach (var (entry, isNew) in file.Original.Select(one => (one, false)).Concat(file.Custom.Select(one => (one, true))))
                {
                    var id = SourceObjectFile.IdOf(entry);
                    var found = objects.Find(one => one.Kind == kind && one.Id == id);
                    if (found == null)
                    {
                        found = new MapObject(kind, id, entry.BaseId.Length > 0 ? entry.BaseId : id, isNew);
                        objects.Add(found);
                    }

                    found.Entries.Add((file, entry));
                }
            }

            // The objects a Moonwell build adds to a map (the pathing helpers, the store of player files, the stat bonuses, the caster dummy) are
            // the build's, not the author's: a map Moonwell built holds them, and the import leaves them out, as the next build adds them again
            // (and refuses a source map that defines their ids).
            var added = objects.Where(one => IsAddedByBuild(one.Kind, one.Id)).ToList();
            foreach (var one in added)
            {
                foreach (var (file, entry) in one.Entries)
                {
                    file.Remove(entry);
                }

                objects.Remove(one);
            }

            // A buff's carrier (Carriers.cs) has an id its class's [ObjectId(Carrier = ...)] gave it, so no fixed id marks it: it is
            // known by its shape, the four values the build writes on an Aasl and nothing else, and by naming a buff of the map. It
            // is left out, and its id stays as the Carrier of that buff's class, so the next build writes it again under that id.
            var carried = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var one in objects.Where(one => CarriedBuff(one, objects) is not null).ToList())
            {
                if (carried.TryAdd(CarriedBuff(one, objects)!, one.Id))
                {
                    foreach (var (file, entry) in one.Entries)
                    {
                        file.Remove(entry);
                    }

                    objects.Remove(one);
                }
            }

            var namespaceName = project.Name + ".Objects";
            var taken = new HashSet<string>(StringComparer.Ordinal);
            var classes = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var one in objects)
            {
                if (standards.Find(one.BaseId) is { } baseType)
                {
                    one.Base = baseType;
                    var name = one.Entries.SelectMany(part => part.Entry.Mods).FirstOrDefault(mod => mod.Field == NameFields[one.Kind])?.Value is FieldValue.Text text
                        ? MapTypes.TextOf(text.Value, texts)
                        : baseType.Name;
                    one.ClassName = Unique(taken, ClassNameOf(name, baseType.Name), one.Id);
                    if (one.IsNew)
                    {
                        classes[one.Id] = "global::" + namespaceName + "." + one.ClassName;
                    }
                }
            }

            // Each buff's carrier takes an ability id nothing else has: AZ00, AZ01 and on.
            var used = new HashSet<string>(objects.Select(one => one.Id).Concat(carried.Values), StringComparer.Ordinal);
            const string Digits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var next = 0;
            foreach (var buff in objects.Where(one => one.Kind == Kind.Buff))
            {
                if (carried.TryGetValue(buff.Id, out var carrierId))
                {
                    buff.Carrier = carrierId;
                    continue;
                }

                string id;
                do
                {
                    id = "AZ" + Digits[next / Digits.Length % Digits.Length] + Digits[next % Digits.Length];
                    next++;
                }
                while (used.Contains(id) || standards.Find(id) != null);
                used.Add(id);
                buff.Carrier = id;
            }

            // An object that names one kept in the files has no class to name it by, so it stays too, until none more does.
            var bodies = new Dictionary<MapObject, string>();
            var kept = new Dictionary<MapObject, string>();
            var fileIds = new HashSet<string>(objects.Select(one => one.Id), StringComparer.Ordinal);
            var warnings = new Dictionary<MapObject, List<string>>();
            for (var changed = true; changed;)
            {
                changed = false;
                bodies.Clear();
                foreach (var one in objects.Where(one => !kept.ContainsKey(one)))
                {
                    var why = one.Base == null ? $"its base {one.BaseId} has no standard class" : null;
                    var found = new List<string>();
                    var body = why == null ? Body(one, standards, classes, fileIds, texts, found, out why) : null;
                    warnings[one] = found;
                    if (body == null)
                    {
                        kept[one] = why!;
                        classes.Remove(one.Id);
                        changed = true;
                    }
                    else
                    {
                        bodies[one] = body;
                    }
                }
            }

            // A map whose own tables replace the game's (an SLK-optimised one) keeps its custom objects in them and only what the tables
            // leave out in the object files: an object of such a map has a base that is none of the game's, one note for all (J250).
            var tables = ReplacedTables(project.MapFolder);
            var noBase = tables.Count == 0 ? 0 : kept.Count(one => one.Key.Base == null);
            if (noBase > 0)
            {
                log.WriteLine($"moonwell: the map is SLK-optimised: it replaces {string.Join(", ", tables)}, where its custom objects are, and its object files hold only what those leave out. Import does not read the tables, so {noBase} objects whose base is none of the game's stay in the object files, which need the tables (they stay in the map folder), and the others are read as changes to the game's objects, which the tables may redefine");
            }

            foreach (var (one, why) in kept)
            {
                if (tables.Count > 0 && one.Base == null)
                {
                    continue;
                }

                log.WriteLine($"moonwell: kept {one.Id} in the object files: {why}");
                foreach (var warning in warnings.GetValueOrDefault(one) ?? new List<string>())
                {
                    log.WriteLine($"moonwell: warning: {warning}");
                }
            }

            var written = new Dictionary<Kind, StringBuilder>();
            var converted = 0;
            foreach (var (one, body) in bodies)
            {
                if (!written.TryGetValue(one.Kind, out var text))
                {
                    written[one.Kind] = text = new StringBuilder();
                }

                text.Append(body);
                foreach (var (file, entry) in one.Entries)
                {
                    file.Remove(entry);
                }

                converted++;
            }

            foreach (var (kind, path, file) in files)
            {
                if (file.Original.Count == 0 && file.Custom.Count == 0)
                {
                    File.Delete(path);
                }
                else
                {
                    File.WriteAllBytes(path, file.ToBytes());
                }
            }

            Directory.CreateDirectory(Path.Combine(project.Folder, Folder));
            foreach (var (kind, text) in written)
            {
                File.WriteAllText(
                    Path.Combine(project.Folder, Folder, (kind == Kind.Ability ? "Abilities" : kind + "s") + ".cs"),
                    $"using Moonwell.Objects;\n\nnamespace {namespaceName}\n{{\n{text.ToString().TrimEnd('\n')}\n}}\n");
            }

            log.WriteLine($"moonwell: {converted} of {objects.Count} objects are C# classes in {Folder}");
            if (added.Count > 0)
            {
                log.WriteLine($"moonwell: skipped {added.Count} objects Moonwell's build adds to a map ({string.Join(", ", added.Select(one => one.Id).Order(StringComparer.Ordinal))}), which the next build adds again");
            }

            if (carried.Count > 0)
            {
                log.WriteLine($"moonwell: skipped {carried.Count} buff carrier abilities ({string.Join(", ", carried.Values.Order(StringComparer.Ordinal))}), which the next build writes again from the Carrier of their buffs");
            }
        }

        // The id of the buff a buff carrier applies, or null for an object that is not one: a new ability on Aasl whose only values are
        // the four Carriers.Of writes (the buff, a self target, an area of 1, a speed change of 0), the buff being an object of the map.
        private static string? CarriedBuff(MapObject one, IReadOnlyList<MapObject> objects)
        {
            if (one.Kind != Kind.Ability || !one.IsNew || one.BaseId != "Aasl")
            {
                return null;
            }

            var mods = one.Entries.SelectMany(part => part.Entry.Mods).ToList();
            FieldMod? Of(string field) => mods.FirstOrDefault(mod => mod.Field == field && mod.Level == 1 && mod.Pointer == 0);
            static float? Number(FieldMod? mod) => mod?.Value switch
            {
                FieldValue.Real real => real.Value,
                FieldValue.Unreal unreal => unreal.Value,
                _ => null,
            };

            var buff = Of("abuf")?.Value as FieldValue.Text;
            return mods.Count == 4
                && buff is { Value.Length: 4 }
                && Of("atar")?.Value is FieldValue.Text { Value: "self" }
                && Number(Of("aare")) == 1f
                && Number(Of("Slo1")) == 0f
                && objects.Any(other => other.Kind == Kind.Buff && other.Id == buff.Value)
                ? buff.Value
                : null;
        }

        // Whether an object is one Moonwell's build adds to every map that needs it, by its kind and id.
        private static bool IsAddedByBuild(Kind kind, string id)
        {
            return kind switch
            {
                Kind.Unit => id == DummyType.Id || PathingTypes.Ids.Contains(id),
                Kind.Ability => id == FileStore.Id || BonusAbilities.Objects.Any(bonus => bonus.PinnedId == id),
                _ => false,
            };
        }

        // The game's tables the map folder replaces with its own (Units\UnitData.slk and the others under Units and Doodads), by the paths it has them.
        private static List<string> ReplacedTables(string mapFolder)
        {
            var tables = new List<string>();
            foreach (var folder in new[] { "Units", "Doodads" })
            {
                var path = Path.Combine(mapFolder, folder);
                if (Directory.Exists(path))
                {
                    tables.AddRange(Directory.GetFiles(path, "*.slk").Select(file => folder + "\\" + Path.GetFileName(file)).Order(StringComparer.OrdinalIgnoreCase));
                }
            }

            return tables;
        }

        // A field id as the standard fields and a class's Set("Crs", ...) have it: an object file holds a three-character id with a
        // NUL byte after it. Trimmed here only, because FieldMod.Field stays four characters for its setter and the other readers.
        private static string FieldId(string stored) => stored.TrimEnd('\0');

        // One class, or null with why when a field cannot be said.
        private static string? Body(MapObject one, Standards standards, IReadOnlyDictionary<string, string> classes, ISet<string> fileIds, IReadOnlyDictionary<uint, string> texts, List<string> warnings, out string? why)
        {
            var fields = standards.FieldsOf(one.Base!);
            var plain = new List<string>();
            var levelled = new List<string>();
            var beyond = new SortedSet<string>(StringComparer.Ordinal);
            var hero = one.Kind == Kind.Unit && IsHero(one.Base!);
            var ownTooltip = false;
            foreach (var mod in one.Entries.SelectMany(part => part.Entry.Mods))
            {
                var given = mod.Value;
                var fieldId = FieldId(mod.Field);
                if (!fields.TryGetValue(fieldId, out var field))
                {
                    // A unit file holds the hero's fields too: a unit with no member for one sets it by its id.
                    field = one.Kind == Kind.Unit ? standards.HeroOnlyField(one.Base!, fieldId) : null;
                    if (field == null)
                    {
                        why = $"{one.Base!.Name} has no field {fieldId}";
                        return null;
                    }
                }

                // The game shows a buff's extended tooltip only up to its first comma, and the build refuses a text with one: a
                // map's own buff gets the text the game showed, and a changed standard buff, which the game may show whole, stays.
                if (one.Kind == Kind.Buff && fieldId == ExtendedTooltip && given is FieldValue.Text tip)
                {
                    ownTooltip = true;
                    var shown = MapTypes.TextOf(tip.Value, texts);
                    if (shown.Contains(','))
                    {
                        if (!one.IsNew)
                        {
                            why = $"its field {fieldId} holds {Show(new FieldValue.Text(shown))}, and the game shows a buff's extended tooltip only up to its first comma, which the build refuses";
                            return null;
                        }

                        given = new FieldValue.Text(CutAtComma(shown));
                    }
                }

                string? line;
                var lifts = false;
                if (field.Held.IsGenericType && field.Held.GetGenericTypeDefinition().Name.StartsWith("Levels", StringComparison.Ordinal)
                    && field.Held.GetGenericArguments()[0] is { IsGenericType: true } reference && reference.GetGenericTypeDefinition().Name.StartsWith("ObjectRef", StringComparison.Ordinal))
                {
                    // A reference of each level: the level's own Name[level].Set.
                    line = field.Property == null ? null : LevelReference(field, Math.Max(1, mod.Level), given, classes, fileIds, standards);
                    if (line == null && Missing(given, classes, fileIds, standards) is { } absent)
                    {
                        warnings.Add($"{one.Id} ({one.ClassName}) has {fieldId} naming {absent}, which no object of the map or of the game has; a class cannot name it, so the object stays in the object files");
                        why = $"its field {fieldId} names {absent}, which no object has";
                        return null;
                    }

                    if (line != null)
                    {
                        plain.Add(line);
                    }
                }
                else if (field.Held.IsGenericType && field.Held.GetGenericTypeDefinition().Name.StartsWith("Levels", StringComparison.Ordinal))
                {
                    var element = field.Held.GetGenericArguments()[0];
                    line = Literal(element, given, texts, standards) is { } value ? $"Set(\"{fieldId}\", {Math.Max(1, mod.Level)}, {value});" : null;
                    if (line != null && Refusal(field, element, given, texts, standards, ref lifts) is { } refused)
                    {
                        why = $"its field {fieldId} holds {Show(given)}, and the build allows {refused}";
                        return null;
                    }

                    if (line != null)
                    {
                        levelled.Add(line);
                    }
                }
                else if (field.Held.IsGenericType && field.Held.GetGenericTypeDefinition().Name.StartsWith("Object", StringComparison.Ordinal))
                {
                    line = field.Property == null
                        ? ReferencesById(fieldId, mod.Level, given, classes, fileIds, standards, one.Base!.Name)
                        : References(field, given, classes, standards, ref lifts, fileIds, mod.Level > 0 && field.Held.Name.StartsWith("ObjectList", StringComparison.Ordinal) ? mod.Level : 0);
                    if (line == null && Missing(given, classes, fileIds, standards) is { } absent)
                    {
                        warnings.Add($"{one.Id} ({one.ClassName}) has {fieldId} naming {absent}, which no object of the map or of the game has; a class cannot name it, so the object stays in the object files");
                        why = $"its field {fieldId} names {absent}, which no object has";
                        return null;
                    }

                    if (line != null)
                    {
                        plain.Add(line);
                    }
                }
                else
                {
                    var written = given;
                    if (hero && HeroBonus.AttributeOf(fieldId) is { } attribute && field.Property != null && standards.Data != null && ToInt(given) is { } baseValue)
                    {
                        // A hero's MaxLife, MaxMana and Mana in a class are the totals it starts with, which the build brings back to the
                        // base field: the file's base plus what the hero's attribute adds.
                        var points = HeroInt(one, attribute, standards);
                        var total = HeroBonus.Total(baseValue, points, standards.Bonus.PerPoint(fieldId));
                        if (fieldId == "umpi")
                        {
                            // The game starts a hero with no more mana than its most, as the build does.
                            total = Math.Min(total, HeroBonus.Total(HeroInt(one, "umpm", standards), points, standards.Bonus.PerPoint("umpm")));
                        }

                        written = new FieldValue.Int(total);

                        // The build also holds the base to the field's limits.
                        Refusal(field, typeof(int), given, texts, standards, ref lifts);
                    }

                    line = Literal(field.Held, written, texts, standards) is { } value
                        ? field.Property != null ? $"{field.Property} = {value};" : $"Set(\"{fieldId}\", {value}); // no member on {one.Base!.Name}"
                        : null;

                    // An empty text the member cannot say: a choice no member of the enum is empty for, or the name a member refuses to
                    // be empty. The raw Set puts it as the file has it.
                    var empty = written is FieldValue.Text emptied && MapTypes.TextOf(emptied.Value, texts).Length == 0;
                    var isRaw = false;
                    if (empty && line == null && field.Held.IsEnum)
                    {
                        line = $"Set(\"{fieldId}\", \"\"); // empty, the type cannot say it";
                        isRaw = true;
                    }
                    else if (empty && line != null && field.Property != null && field.Held == typeof(string) && field.Rules.Required)
                    {
                        line = $"Set(\"{fieldId}\", \"\"); // empty, the member refuses it";
                        isRaw = true;
                    }

                    if (!isRaw && line != null && Refusal(field, field.Held, written, texts, standards, ref lifts) is { } refused)
                    {
                        why = $"its field {fieldId} holds {Show(given)}, and the build allows {refused}";
                        return null;
                    }

                    if (line != null)
                    {
                        plain.Add(line);
                    }
                }

                if (lifts && field.Property != null)
                {
                    beyond.Add(field.Property);
                }

                if (line == null)
                {
                    why = $"its field {fieldId} holds {Show(given)}, which {field.Held.Name} cannot say";
                    return null;
                }
            }

            // A map's own buff that takes its extended tooltip from its base shows it up to the first comma too.
            if (one.Kind == Kind.Buff && one.IsNew && !ownTooltip && standards.Data != null && fields.TryGetValue(ExtendedTooltip, out var tooltip) && tooltip.Property != null
                && standards.Data.Value(one.BaseId, ExtendedTooltip, 0, standards.Set) is { } inherited && inherited.Contains(','))
            {
                plain.Add($"{tooltip.Property} = {Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(CutAtComma(inherited), true)};");
            }

            why = null;
            var text = new StringBuilder();
            text.Append($"    /// <summary>{Escape(one.ClassName!)} ({one.Id}), from the old map's object data.</summary>\n");
            // A declared buff needs the id of its carrier, the hidden ability that shows its icon; the old map had none.
            var carrier = one.Kind == Kind.Buff ? $"Carrier = \"{one.Carrier}\"" : null;
            text.Append(one.IsNew
                ? $"    [ObjectId(\"{one.Id}\"{(carrier == null ? string.Empty : ", " + carrier)})]\n"
                : "    [Replaces]\n" + (carrier == null ? string.Empty : $"    [ObjectId({carrier})]\n"));
            if (beyond.Count > 0)
            {
                text.Append($"    [BeyondLimits({string.Join(", ", beyond.Select(name => "\"" + name + "\""))})]\n");
            }

            text.Append($"    public sealed class {one.ClassName} : {GlobalName(one.Base!)}\n    {{\n");
            text.Append($"        public {one.ClassName}()\n        {{\n");
            foreach (var line in plain.Concat(levelled))
            {
                text.Append("            Default.").Append(line).Append('\n');
            }

            text.Append("        }\n    }\n\n");
            return text.ToString();
        }

        // A list or reference of a field with no property, which a class can set only by its id: Set("icid", "A000"); null for an id no
        // object has.
        private static string? ReferencesById(string fieldId, int level, FieldValue value, IReadOnlyDictionary<string, string> classes, ISet<string> fileIds, Standards standards, string baseName)
        {
            if (value is not FieldValue.Text text || Missing(value, classes, fileIds, standards) != null)
            {
                return null;
            }

            var literal = Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(text.Value, true);
            return (level > 0 ? $"Set(\"{fieldId}\", {level.ToString(CultureInfo.InvariantCulture)}, {literal});" : $"Set(\"{fieldId}\", {literal});") + $" // no member on {baseName}";
        }

        // A reference of one level: Name[level].Set<Class>(), Set("id") for an object no class names (kept in the files, or a standard
        // one Moonwell has no class of) or Clear() for none; null for an id no object has.
        private static string? LevelReference(Field field, int level, FieldValue value, IReadOnlyDictionary<string, string> classes, ISet<string> fileIds, Standards standards)
        {
            if (value is not FieldValue.Text text)
            {
                return null;
            }

            var at = $"{field.Property}[{level.ToString(CultureInfo.InvariantCulture)}]";
            if (text.Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() is not { } id)
            {
                return $"{at}.Clear();";
            }

            var name = classes.TryGetValue(id, out var own) ? own : standards.Find(id) is { } standard ? GlobalName(standard) : null;
            if (name != null)
            {
                return $"{at}.Set<{name}>();";
            }

            return fileIds.Contains(id) || (standards.Data != null && standards.Data.AllIds().Contains(id)) ? $"{at}.Set(\"{id}\");" : null;
        }

        // The first id of a list or reference that no object has: not a class of the import, not an object of the map's files, not
        // a standard object; null when every id is one, or the standard data is not at hand to tell.
        private static string? Missing(FieldValue value, IReadOnlyDictionary<string, string> classes, ISet<string> fileIds, Standards standards)
        {
            if (value is not FieldValue.Text text || standards.Data == null)
            {
                return null;
            }

            var game = standards.Data.AllIds();
            return text.Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(id => !classes.ContainsKey(id) && standards.Find(id) == null && !fileIds.Contains(id) && !game.Contains(id));
        }

        // A list or reference set by its classes: the map's own new objects by theirs, the rest by their standard class, and an
        // object no class names (one kept in the object files, or a standard one Moonwell has no class of) by its id. "lifts" is set
        // when the list is longer than its field's MaxEntries, which only [BeyondLimits] allows, as for a text's entries. A list the
        // game's data repeats an entry in is built by Append, which keeps the repeat; a list of one level of a field with a list for
        // each (a spell book's) by At(level); an emptied list or reference is Clear() (J253 to J255).
        internal static string? References(Field field, FieldValue value, IReadOnlyDictionary<string, string> classes, Standards standards, ref bool lifts, ISet<string>? fileIds = null, int level = 0)
        {
            var held = field.Held;
            var property = level > 0 ? $"{field.Property!}.At({level.ToString(CultureInfo.InvariantCulture)})" : field.Property!;
            if (value is not FieldValue.Text text)
            {
                return null;
            }

            // Each entry as C# names it: a class, or the id of an object with no class.
            var entries = new List<(string Name, bool IsId)>();
            var game = fileIds == null || standards.Data == null ? null : standards.Data.AllIds();
            foreach (var id in text.Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (classes.TryGetValue(id, out var own))
                {
                    entries.Add((own, false));
                }
                else if (standards.Find(id) is { } standard)
                {
                    entries.Add((GlobalName(standard), false));
                }
                else if (fileIds != null && (fileIds.Contains(id) || (game != null && game.Contains(id))))
                {
                    entries.Add((id, true));
                }
                else
                {
                    return null;
                }
            }

            var isList = held.Name.StartsWith("ObjectList", StringComparison.Ordinal);
            if (entries.Count == 0)
            {
                return $"{property}.Clear();";
            }

            if (!isList)
            {
                var (name, isId) = entries[0];
                return isId ? $"{property}.Set(\"{name}\");" : $"{property}.Set<{name}>();";
            }

            lifts |= field.Rules.MaxEntries is { } most && entries.Count > most;
            var lines = new List<string>();
            string One(string verb, (string Name, bool IsId) entry) => entry.IsId ? $"{property}.{verb}(\"{entry.Name}\");" : $"{property}.{verb}<{entry.Name}>();";
            if (entries.Select(entry => entry.Name).Distinct(StringComparer.Ordinal).Count() != entries.Count)
            {
                lines.Add($"{property}.Clear();");
                lines.AddRange(entries.Select(entry => One("Append", entry)));
                return string.Join("\n            Default.", lines);
            }

            var first = entries.TakeWhile(entry => !entry.IsId).Take(8).ToList();
            if (first.Count > 0)
            {
                lines.Add($"{property}.Set<{string.Join(", ", first.Select(entry => entry.Name))}>();");
            }
            else
            {
                lines.Add($"{property}.Clear();");
            }

            lines.AddRange(entries.Skip(first.Count).Select(entry => One("Add", entry)));
            return string.Join("\n            Default.", lines);
        }

        // A value as a C# literal of the type the field holds; null when the type cannot hold it.
        internal static string? Literal(Type held, FieldValue value, IReadOnlyDictionary<uint, string> texts, Standards standards)
        {
            var raw = value switch
            {
                FieldValue.Int one => one.Value.ToString(CultureInfo.InvariantCulture),
                FieldValue.Real one => one.Value.ToString("R", CultureInfo.InvariantCulture),
                FieldValue.Unreal one => one.Value.ToString("R", CultureInfo.InvariantCulture),
                FieldValue.Text one => MapTypes.TextOf(one.Value, texts),
                FieldValue.Bool one => one.Value ? "1" : "0",
                FieldValue.Char one => one.Value.ToString(),
                _ => null,
            };
            if (raw == null)
            {
                return null;
            }

            if (held == typeof(string))
            {
                return Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(raw, true);
            }

            if (held == typeof(int))
            {
                return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var whole) ? whole.ToString(CultureInfo.InvariantCulture)
                    : float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var part) ? ((int)part).ToString(CultureInfo.InvariantCulture) : null;
            }

            if (held == typeof(float))
            {
                return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number.ToString("R", CultureInfo.InvariantCulture) + "f" : null;
            }

            if (held == typeof(bool))
            {
                return raw is "1" or "true" ? "true" : raw is "0" or "false" ? "false" : null;
            }

            if (held.IsEnum)
            {
                return EnumLiteral(held, raw, standards);
            }

            return null;
        }

        // A choice by its game value (Metal), or flags joined from their game values (ground,structure), as the enum's members say.
        // An enum of core Moonwell (DefenseType) has no game values; Moonwell.Objects' own enum of its name has them, member for
        // member by number.
        private static string? EnumLiteral(Type held, string raw, Standards standards)
        {
            var members = MembersOf(held);
            if (members.All(one => one.Texts.Count == 0) && standards.MirrorOf(held) is { } mirror)
            {
                var byNumber = members.GroupBy(one => NumberOf(one.Member)).ToDictionary(group => group.Key, group => group.First().Member);
                members = MembersOf(mirror).Where(one => byNumber.ContainsKey(NumberOf(one.Member))).Select(one => (byNumber[NumberOf(one.Member)], one.Texts)).ToList();
            }

            string? Find(string token) => members.FirstOrDefault(one => one.Texts.Any(text => string.Equals(text, token, StringComparison.OrdinalIgnoreCase))).Member?.Name
                ?? (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? members.FirstOrDefault(one => NumberOf(one.Member) == number).Member?.Name : null);

            var type = GlobalName(held);
            if (IsFlags(held))
            {
                var tokens = raw.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Where(token => token != "_").ToList();
                if (tokens.Count == 0)
                {
                    return $"({type})0";
                }

                // Flags the file holds as their number.
                if (tokens.Count == 1 && int.TryParse(tokens[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var bits))
                {
                    return $"({type}){bits.ToString(CultureInfo.InvariantCulture)}";
                }

                var names = tokens.Select(Find).ToList();
                return names.Any(name => name == null) ? null : string.Join(" | ", names.Select(name => type + "." + name));
            }

            return Find(raw.Trim()) is { } found ? type + "." + found : null;
        }

        private static bool IsFlags(Type type) => type.GetCustomAttributesData().Any(attribute => attribute.AttributeType.Name == FlagsRule + "Attribute");

        private static List<(FieldInfo Member, List<string> Texts)> MembersOf(Type type)
        {
            return type.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(member => (member, member.GetCustomAttributesData()
                    .Where(attribute => attribute.AttributeType.Name == "GameValueAttribute")
                    .SelectMany(attribute => attribute.ConstructorArguments.SelectMany(argument => argument.Value is IReadOnlyCollection<CustomAttributeTypedArgument> alternates
                        ? alternates.Select(item => item.Value as string)
                        : new[] { argument.Value as string }))
                    .Where(text => text != null).Select(text => text!).ToList()))
                .ToList();
        }

        private static long NumberOf(FieldInfo member) => System.Convert.ToInt64(member.GetRawConstantValue(), CultureInfo.InvariantCulture);

        private const string ExtendedTooltip = "fube";

        // A hero unit's class, whose life and mana are totals.
        private static bool IsHero(Type type)
        {
            for (var parent = type; parent != null; parent = parent.BaseType)
            {
                if (parent.Name == "StandardHero")
                {
                    return true;
                }
            }

            return false;
        }

        // A whole-number field of a hero: its own mod's value, else the standard's value for its base id, else 0.
        private static int HeroInt(MapObject one, string fieldId, Standards standards)
        {
            var own = one.Entries.SelectMany(part => part.Entry.Mods).FirstOrDefault(other => FieldId(other.Field) == fieldId);
            return (own != null ? ToInt(own.Value) : ToInt(new FieldValue.Text(standards.Data!.Value(one.BaseId, fieldId, 0, standards.Set) ?? "0"))) ?? 0;
        }

        private static string CutAtComma(string text) => text.Substring(0, text.IndexOf(','));

        private static int? ToInt(FieldValue value) => value switch
        {
            FieldValue.Int one => one.Value,
            FieldValue.Real one => (int)one.Value,
            FieldValue.Unreal one => (int)one.Value,
            FieldValue.Text one when int.TryParse(one.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var whole) => whole,
            FieldValue.Text one when float.TryParse(one.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var part) => (int)part,
            _ => null,
        };

        // What the build allows of a field, read from the same attributes it checks with (RuleChecks in Moonwell.Objects): null when it
        // takes the value; "lifts" is set when it takes it only under [BeyondLimits] (a range, a length, a number of entries); else
        // what it allows instead, however the class is marked.
        internal static string? Refusal(Field field, Type held, FieldValue value, IReadOnlyDictionary<uint, string> texts, Standards standards, ref bool lifts)
        {
            if (field.Property == null)
            {
                return null;
            }

            var rules = field.Rules;
            if (held == typeof(string))
            {
                var text = MapTypes.TextOf(value is FieldValue.Text one ? one.Value : Show(value), texts);
                if (rules.Required && text.Length == 0)
                {
                    return "any text that is not empty";
                }

                var entries = text.Length == 0 ? new string[0] : text.Split(',');
                lifts |= (rules.MaxLength is { } length && text.Length > length) || (rules.MaxEntries is { } count && entries.Length > count);
                if (rules.NumberList)
                {
                    foreach (var entry in entries)
                    {
                        if (!double.TryParse(entry.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                        {
                            return "only numbers separated by commas";
                        }

                        if (NumberRefusal(rules, number, false, ref lifts) is { } refused)
                        {
                            return refused;
                        }
                    }
                }

                return null;
            }

            if (held == typeof(int) || held == typeof(float))
            {
                double? number = held == typeof(int)
                    ? ToInt(value)
                    : value switch
                    {
                        FieldValue.Int whole => whole.Value,
                        FieldValue.Real real => real.Value,
                        FieldValue.Unreal real => real.Value,
                        FieldValue.Text text when float.TryParse(MapTypes.TextOf(text.Value, texts), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
                        _ => null,
                    };
                return number is { } known ? NumberRefusal(rules, known, held == typeof(float), ref lifts) : null;
            }

            if (held.IsEnum && Literal(held, value, texts, standards) is { } literal && EnumNumber(held, literal) is { } bits)
            {
                var flags = IsFlags(held);
                if (flags && (bits & ~AllBits(held)) != 0)
                {
                    return Moonwell.Objects.ChoiceText.Allowed(held.Name, true, false, new List<string>(Enum.GetNames(held)));
                }

                if (rules.Listed != null && Array.IndexOf(rules.Listed, (int)bits) < 0)
                {
                    var listed = new List<string>();
                    foreach (var one in rules.Listed)
                    {
                        listed.Add(Enum.GetName(held, Enum.ToObject(held, one)) ?? one.ToString(CultureInfo.InvariantCulture));
                    }

                    return Moonwell.Objects.ChoiceText.Allowed(held.Name, flags, true, listed);
                }
            }

            return null;
        }

        // A number against a field's range and NonNegative, as RuleChecks does; a float is compared with the limits narrowed to float.
        private static string? NumberRefusal(Rules rules, double number, bool single, ref bool lifts)
        {
            if (rules.NonNegative && number < 0)
            {
                lifts = true;
                return null;
            }

            var min = single ? (float)rules.Min : rules.Min;
            var max = single ? (float)rules.Max : rules.Max;
            lifts |= !(number >= min && number <= max);
            return null;
        }

        private static long AllBits(Type type) => type.GetFields(BindingFlags.Public | BindingFlags.Static).Aggregate(0L, (all, member) => all | NumberOf(member));

        // The number of an enum literal as Literal wrote it: ((Type)12), Type.Member, or members joined by |.
        private static long? EnumNumber(Type held, string literal)
        {
            var cast = Regex.Match(literal, @"^\(.*\)(-?\d+)$");
            if (cast.Success)
            {
                return long.Parse(cast.Groups[1].Value, CultureInfo.InvariantCulture);
            }

            long bits = 0;
            foreach (var part in literal.Split(" | "))
            {
                var member = held.GetField(part.Substring(part.LastIndexOf('.') + 1), BindingFlags.Public | BindingFlags.Static);
                if (member == null)
                {
                    return null;
                }

                bits |= NumberOf(member);
            }

            return bits;
        }

        // A class name from an object's name: its words in PascalCase, colour codes and anything not a letter or digit dropped.
        private static string ClassNameOf(string name, string fallback)
        {
            var plain = Regex.Replace(name, @"\|c[0-9A-Fa-f]{8}|\|r|\|n", " ");
            var words = Regex.Split(plain, "[^A-Za-z0-9]+").Where(word => word.Length > 0);
            var joined = string.Concat(words.Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)));
            if (joined.Length == 0)
            {
                return fallback;
            }

            return char.IsDigit(joined[0]) ? "_" + joined : joined;
        }

        private static string Unique(HashSet<string> taken, string name, string id)
        {
            // The id is part of a C# name, so a character of it that is no letter or digit becomes "_", as ClassNameOf does for a name's.
            var part = Regex.Replace(id, "[^A-Za-z0-9_]", "_");
            var unique = taken.Contains(name) ? name + part : name;
            for (var n = 2; !taken.Add(unique); n++)
            {
                unique = name + part + n.ToString(CultureInfo.InvariantCulture);
            }

            return unique;
        }

        private static string GlobalName(Type type) => "global::" + type.FullName!.Replace('+', '.');

        private static string Show(FieldValue value) => value switch
        {
            FieldValue.Text text => "\"" + text.Value + "\"",
            FieldValue.Int one => one.Value.ToString(CultureInfo.InvariantCulture),
            FieldValue.Real one => one.Value.ToString("R", CultureInfo.InvariantCulture),
            FieldValue.Unreal one => one.Value.ToString("R", CultureInfo.InvariantCulture),
            FieldValue.Bool one => one.Value ? "true" : "false",
            FieldValue.Char one => "'" + one.Value + "'",
            _ => value.ToString() ?? string.Empty,
        };

        private static string Escape(string text) => text.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);

        /// <summary>One object of the map's files: its halves in the main and the skin file, and the class it becomes.</summary>
        private sealed class MapObject
        {
            public MapObject(Kind kind, string id, string baseId, bool isNew)
            {
                Kind = kind;
                Id = id;
                BaseId = baseId;
                IsNew = isNew;
            }

            public Kind Kind { get; }

            public string Id { get; }

            public string BaseId { get; }

            public bool IsNew { get; }

            public List<(ObjectFile File, ObjectEntry Entry)> Entries { get; } = new List<(ObjectFile, ObjectEntry)>();

            public Type? Base { get; set; }

            public string? ClassName { get; set; }

            // A buff's carrier ability id, free in the map and among the standard objects.
            public string? Carrier { get; set; }
        }

        private const string FlagsRule = "Flags";

        /// <summary>
        /// The attributes whose rules import reads (<c>[Limits]</c> as "Limits"), the ones RuleChecks in Moonwell.Objects enforces;
        /// ObjectImportRulesTests holds the two lists to each other, so that a rule the build gains is one import reads too.
        /// </summary>
        internal static IReadOnlyList<string> RuleAttributes { get; } = new[] { "Limits", "NonNegative", "Required", "MaxLength", "MaxEntries", "ListedValues", "NumberList", FlagsRule };

        /// <summary>A field of a standard class: the type it holds, its property (null for one the class sets by id only) and limits.</summary>
        internal sealed record Field(Type Held, string? Property, Rules Rules);

        /// <summary>What the build holds a field's value to, read from the attributes of the standard classes it checks with.</summary>
        internal sealed record Rules(double Min, double Max, bool NonNegative, bool Required, int? MaxLength, int? MaxEntries, int[]? Listed, bool NumberList)
        {
            /// <summary>No rule.</summary>
            internal static Rules None { get; } = new Rules(double.NegativeInfinity, double.PositiveInfinity, false, false, null, null, null, false);
        }

        /// <summary>The standard classes of a copy of Moonwell.Objects, read by reflection: each by its id, and each one's fields.</summary>
        internal sealed class Standards
        {
            private readonly Dictionary<string, Type> byId = new Dictionary<string, Type>(StringComparer.Ordinal);

            private readonly Assembly objects;

            private readonly Dictionary<Type, Dictionary<string, Field>> fields = new Dictionary<Type, Dictionary<string, Field>>();

            /// <summary>The standard objects' own values, which a buff's inherited text and a hero's attributes are read from; null for none.</summary>
            public StandardData? Data { get; init; }

            /// <summary>The tables <see cref="Data"/> is read under (<see cref="GameData.ValueSet"/>).</summary>
            public string? Set { get; init; }

            /// <summary>What a point of a hero's strength and intelligence adds, by the map's gameplay constants.</summary>
            public HeroBonus Bonus { get; init; } = new HeroBonus(0f, 0f);

            public Standards(Assembly objects)
            {
                this.objects = objects;
                foreach (var type in objects.GetTypes())
                {
                    var id = type.GetCustomAttributesData().FirstOrDefault(attribute => attribute.AttributeType.Name == "StandardAttribute")?.ConstructorArguments[0].Value as string;
                    if (id != null && !type.IsAbstract)
                    {
                        byId.TryAdd(id, type);
                    }
                }
            }

            /// <summary>Moonwell.Objects' own enum of an enum's name, whose members carry the game's texts; null when it has none.</summary>
            public Type? MirrorOf(Type type) => objects.GetTypes().FirstOrDefault(one => one.IsEnum && one != type && one.Name == type.Name);

            /// <summary>
            /// The field of a unit file that a unit class has no member for because the class is no hero's: the type a hero's class holds
            /// for it, with no property. Null for another id, and for a list or a reference, which a raw Set cannot put as text.
            /// </summary>
            public Field? HeroOnlyField(Type type, string id)
            {
                if (objects.GetType("Moonwell.Objects.StandardHero") is not { } hero || IsHero(type) || !FieldsOf(hero).TryGetValue(id, out var field))
                {
                    return null;
                }

                var held = field.Held;
                return held == typeof(string) || held == typeof(int) || held == typeof(float) || held == typeof(bool) || held.IsEnum ? new Field(held, null, Rules.None) : null;
            }

            /// <summary>The standard class of an id; null for one Moonwell has none of.</summary>
            public Type? Find(string id) => byId.TryGetValue(id, out var type) ? type : null;

            /// <summary>
            /// A standard class's fields by id: the types from its kind's table (a private static <c>fieldTypes</c> on the kind's
            /// class), the properties and limits from the <c>[Field]</c> and <c>[Limits]</c> of the properties of the <c>Fields</c> of it and its bases.
            /// </summary>
            public Dictionary<string, Field> FieldsOf(Type type)
            {
                if (fields.TryGetValue(type, out var known))
                {
                    return known;
                }

                var held = new Dictionary<string, Type>(StringComparer.Ordinal);
                var names = new Dictionary<string, (string Name, Rules Rules)>(StringComparer.Ordinal);
                for (var current = type; current != null; current = current.BaseType)
                {
                    if (current.GetField("fieldTypes", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) is System.Collections.IDictionary table)
                    {
                        foreach (System.Collections.DictionaryEntry entry in table)
                        {
                            held.TryAdd((string)entry.Key, (Type)entry.Value!);
                        }
                    }

                    // The properties are those of the class's Fields, the type of its Default.
                    var properties = current.GetNestedType("Fields", BindingFlags.Public | BindingFlags.DeclaredOnly)?.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                        ?? Array.Empty<PropertyInfo>();
                    foreach (var property in properties)
                    {
                        var attributes = property.GetCustomAttributesData();
                        if (attributes.FirstOrDefault(attribute => attribute.AttributeType.Name == "FieldAttribute")?.ConstructorArguments[0].Value is string id)
                        {
                            CustomAttributeData? Find(string name) => RuleAttributes.Contains(name) ? attributes.FirstOrDefault(attribute => attribute.AttributeType.Name == name + "Attribute") : throw new InvalidOperationException(name + " is no attribute of RuleAttributes");
                            int? Count(string name) => Find(name) is { } data ? System.Convert.ToInt32(data.ConstructorArguments[0].Value, CultureInfo.InvariantCulture) : null;
                            var limits = Find("Limits");
                            names.TryAdd(id, (property.Name, new Rules(
                                limits == null ? double.NegativeInfinity : System.Convert.ToDouble(limits.ConstructorArguments[0].Value, CultureInfo.InvariantCulture),
                                limits == null ? double.PositiveInfinity : System.Convert.ToDouble(limits.ConstructorArguments[1].Value, CultureInfo.InvariantCulture),
                                Find("NonNegative") != null,
                                Find("Required") != null,
                                Count("MaxLength"),
                                Count("MaxEntries"),
                                Find("ListedValues") is { } listed && listed.ConstructorArguments[0].Value is IReadOnlyCollection<CustomAttributeTypedArgument> numbers
                                    ? numbers.Select(number => System.Convert.ToInt32(number.Value, CultureInfo.InvariantCulture)).ToArray()
                                    : null,
                                Find("NumberList") != null)));
                        }
                    }
                }

                var result = new Dictionary<string, Field>(StringComparer.Ordinal);
                foreach (var (id, holds) in held)
                {
                    result[id] = names.TryGetValue(id, out var name) ? new Field(holds, name.Name, name.Rules) : new Field(holds, null, Rules.None);
                }

                fields[type] = result;
                return result;
            }
        }
    }
}
