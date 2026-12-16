using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Moonwell.MapFiles;

namespace Moonwell.Build
{
    /// <summary>The game's standard objects: their fields and their values in the base tables and in each set of tables.</summary>
    public sealed class StandardData
    {
        // The name a missingFrom list gives the base tables.
        private const string BaseSet = "base";

        private static readonly string[] KindFiles = Kinds.All.Select(Kinds.Key).ToArray();

        private readonly Dictionary<string, IReadOnlyList<ObjectField>> fields;
        private readonly Dictionary<string, IReadOnlySet<string>> ids;
        private readonly Dictionary<string, StandardObject> objects;
        private readonly Dictionary<string, HeroBonus> misc;
        private readonly Dictionary<string, HeroExperience> experience;
        private readonly Dictionary<string, KillExperience> kills;
        private readonly Dictionary<string, IReadOnlyList<string>> namedBy;
        private readonly Dictionary<string, IReadOnlyList<string>> slotFields;

        private StandardData(
            Dictionary<string, IReadOnlyList<ObjectField>> fields,
            Dictionary<string, IReadOnlySet<string>> ids,
            Dictionary<string, StandardObject> objects,
            Dictionary<string, HeroBonus> misc,
            Dictionary<string, HeroExperience> experience,
            Dictionary<string, KillExperience> kills,
            Dictionary<string, IReadOnlyList<string>>? namedBy = null,
            Dictionary<string, IReadOnlyList<string>>? slotFields = null)
        {
            this.fields = fields;
            this.ids = ids;
            this.objects = objects;
            this.misc = misc;
            this.experience = experience;
            this.kills = kills;
            this.namedBy = namedBy ?? new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            this.slotFields = slotFields ?? new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        }

        /// <summary>No standard objects, no fields and no gameplay constants: for the build of a map that declares no objects.</summary>
        public static StandardData Empty { get; } = new StandardData(
            KindFiles.ToDictionary(kind => kind, kind => (IReadOnlyList<ObjectField>)new List<ObjectField>(), StringComparer.Ordinal),
            KindFiles.ToDictionary(kind => kind, kind => (IReadOnlySet<string>)new HashSet<string>(), StringComparer.Ordinal),
            new Dictionary<string, StandardObject>(StringComparer.Ordinal),
            new Dictionary<string, HeroBonus>(StringComparer.Ordinal),
            new Dictionary<string, HeroExperience>(StringComparer.Ordinal),
            new Dictionary<string, KillExperience>(StringComparer.Ordinal));

        /// <summary>Standard data with only the objects of a Values JSON's <c>objects</c> property (as <c>unit.json</c> writes them), for a test of what the data says of an object.</summary>
        /// <param name="json">A JSON object with an <c>objects</c> property.</param>
        /// <returns>The standard data, with no fields, no gameplay constants and the objects under the kind <c>unit</c>.</returns>
        internal static StandardData FromObjectsJson(string json)
        {
            using var document = JsonDocument.Parse(json);
            var objects = new Dictionary<string, StandardObject>(StringComparer.Ordinal);
            foreach (var entry in document.RootElement.GetProperty("objects").EnumerateObject())
            {
                objects[entry.Name] = ReadObject(entry.Value);
            }

            return new StandardData(
                KindFiles.ToDictionary(kind => kind, kind => (IReadOnlyList<ObjectField>)new List<ObjectField>(), StringComparer.Ordinal),
                KindFiles.ToDictionary(kind => kind, kind => (IReadOnlySet<string>)new HashSet<string>(objects.Keys), StringComparer.Ordinal),
                objects,
                new Dictionary<string, HeroBonus>(StringComparer.Ordinal),
                new Dictionary<string, HeroExperience>(StringComparer.Ordinal),
            new Dictionary<string, KillExperience>(StringComparer.Ordinal));
        }

        /// <summary>A field of an object kind, as the metadata describes it.</summary>
        /// <param name="Id">The field's four-character id.</param>
        /// <param name="Type">The field's type: <c>int</c>, <c>float</c>, <c>bool</c>, <c>string</c>, <c>objectList</c>, <c>objectRef</c> or <c>choice</c>.</param>
        /// <param name="PerLevel">Whether the field has one value for each level.</param>
        /// <param name="Pointer">The data pointer of an ability field; 0 for the others.</param>
        /// <param name="Skin">Whether the field goes in the skin file.</param>
        /// <param name="Store">How the object file stores the value: <c>int</c>, <c>real</c>, <c>unreal</c> or <c>string</c>.</param>
        /// <param name="Choice">For a field of type <c>choice</c>, the enum of <c>Moonwell.Objects</c> it holds; null for the others.</param>
        /// <param name="Asset">Whether the value is a model path, a list of them, or an icon's path (the metadata's <c>model</c>, <c>modelList</c> or <c>icon</c>).</param>
        public sealed record ObjectField(string Id, string Type, bool PerLevel, int Pointer, bool Skin, string Store, Choice? Choice = null, bool Asset = false);

        /// <summary>A data slot of a custom ability that the game reads by other fields than its base's.</summary>
        /// <param name="Slot">The data slot's number (<c>DataA</c> is 1).</param>
        /// <param name="ReadBy">The data field that names the ability's id, and that the game reads the slot by.</param>
        /// <param name="BaseField">The base ability's data field of the same slot.</param>
        public sealed record SlotClash(int Slot, string ReadBy, string BaseField);

        /// <summary>Reads the standard values embedded in the map's copy of <c>Moonwell.Objects.dll</c>.</summary>
        /// <param name="objectsDll">The path of <c>Moonwell.Objects.dll</c>, beside the map's assembly.</param>
        /// <returns>The standard data.</returns>
        /// <exception cref="BuildException">The file does not exist or holds no standard values.</exception>
        public static StandardData Read(string objectsDll)
        {
            if (!File.Exists(objectsDll))
            {
                throw new BuildException($"the standard objects do not exist: {objectsDll}");
            }

            var context = new MapLoadContext(Path.GetDirectoryName(Path.GetFullPath(objectsDll))!);
            try
            {
                return ReadIn(context, objectsDll);
            }
            finally
            {
                context.Unload();
            }
        }

        /// <summary>The fields of an object kind; the kind <c>hero</c> has the unit fields.</summary>
        /// <param name="kind">The kind: <c>unit</c>, <c>hero</c>, <c>item</c>, <c>destructable</c>, <c>doodad</c>, <c>ability</c>, <c>buff</c> or <c>upgrade</c>.</param>
        /// <returns>The fields, in the order of the metadata.</returns>
        public IReadOnlyList<ObjectField> Fields(string kind)
        {
            return fields[FileOf(kind)];
        }

        /// <summary>The ids of the standard objects of a kind; the kind <c>hero</c> has the unit ids.</summary>
        /// <param name="kind">The kind, as for <see cref="Fields"/>.</param>
        /// <returns>The ids.</returns>
        public IReadOnlySet<string> Ids(string kind)
        {
            return ids[FileOf(kind)];
        }

        /// <summary>The ids of the standard objects of every kind.</summary>
        /// <returns>The ids.</returns>
        public IReadOnlySet<string> AllIds()
        {
            var all = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kind in KindFiles)
            {
                all.UnionWith(ids[kind]);
            }

            return all;
        }

        /// <summary>The value of a field of a standard object, as the game's text.</summary>
        /// <param name="standardId">The id of the standard object; ids are unique across the kinds.</param>
        /// <param name="field">The field's id.</param>
        /// <param name="level">The level of a per-level field, counted from 1; 0 for the others.</param>
        /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <returns>The value in the set, else the base's; null when the object has none, or does not exist.</returns>
        public string? Value(string standardId, string field, int level, string? set)
        {
            if (!objects.TryGetValue(standardId, out var standard))
            {
                return null;
            }

            IReadOnlyDictionary<string, string>? changed = null;
            if (set != null)
            {
                standard.Sets.TryGetValue(set, out changed);
            }

            // A level past the last one the tables hold reads as the last level's value (Moonwell.GameData.StandardObjects.ValueAt).
            return Moonwell.GameData.StandardObjects.ValueAt(
                key =>
                {
                    if (changed != null && changed.TryGetValue(key, out var inSet))
                    {
                        // A set that has no value for a key says so with the empty text; it does not fall back to the base.
                        return inSet.Length == 0 ? null : inSet;
                    }

                    return standard.Values.TryGetValue(key, out var value) ? value : null;
                },
                field,
                level);
        }

        /// <summary>The Classic graphics' reading of a model or icon field of a standard object: the path the game's tables hold for Classic, else <see cref="Value"/>.</summary>
        /// <remarks>A path differs by mode for 337 standard units (Cenarius's model in the Definitive Edition is another file than in Classic); a set that sets the field itself keeps its value.</remarks>
        /// <param name="standardId">The id of the standard object.</param>
        /// <param name="field">The id of a field whose <see cref="ObjectField.Asset"/> is true.</param>
        /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <param name="level">The level of a per-level field (an upgrade's icon), counted from 1; 0 for the others.</param>
        /// <returns>The path, or the list of paths as the game's text; null when the object has none, or does not exist.</returns>
        public string? ClassicValue(string standardId, string field, string? set, int level = 0)
        {
            if (!objects.TryGetValue(standardId, out var standard))
            {
                return null;
            }

            var key = level > 0 ? field + ":" + level.ToString(CultureInfo.InvariantCulture) : field;
            var own = set != null && standard.Sets.TryGetValue(set, out var changed) && changed.TryGetValue(key, out var inSet) && inSet.Length > 0;
            return !own && standard.Classic.TryGetValue(key, out var classic) ? classic : Value(standardId, field, level, set);
        }

        /// <summary>The Classic graphics' reading of a look field (<see cref="Moonwell.GameData.ClassicLooks"/>: a unit's scale, a doodad's scale) that differs from the values' own, which are the Definitive Edition's and Reforged's.</summary>
        /// <param name="standardId">The id of the standard object.</param>
        /// <param name="field">The field's id.</param>
        /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>; a set that sets the field itself keeps its value.</param>
        /// <returns>The Classic value as the game's text; null when Classic reads the same as the values, and for an object that does not exist.</returns>
        public string? ClassicLook(string standardId, string field, string? set)
        {
            if (!objects.TryGetValue(standardId, out var standard) || !standard.Classic.TryGetValue(field, out var classic))
            {
                return null;
            }

            var own = set != null && standard.Sets.TryGetValue(set, out var changed) && changed.TryGetValue(field, out var inSet) && inSet.Length > 0;
            return own ? null : classic;
        }

        /// <summary>Whether a field's value in the base tables or in a set's differs between the graphics modes (an icon that is another file in Classic).</summary>
        /// <remarks>
        /// A set's tables replace whole files of the base's, and the data lists the keys by mode of each set that does not read
        /// the base's: that list is the set's, and the base's holds for the rest. So the game reads it: under the sets the Ice
        /// Troll's missile art is the plain axe in Reforged too, where the base tables give it a file of its own (seen 12-05).
        /// </remarks>
        /// <param name="standardId">The id of the standard object.</param>
        /// <param name="field">The field's id.</param>
        /// <param name="level">The level of a per-level field, counted from 1; 0 for the others.</param>
        /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <returns>True when the field's value, at the level (as <see cref="Value"/> reads a level past the last), is not the same in every mode of the set; false for none, and for an object that does not exist.</returns>
        public bool DiffersByMode(string standardId, string field, int level, string? set)
        {
            if (!objects.TryGetValue(standardId, out var standard))
            {
                return false;
            }

            var keys = set != null && standard.SetModes.TryGetValue(set, out var own) ? own : standard.Modes;
            return Moonwell.GameData.StandardObjects.ValueAt(
                key => keys.Contains(key) ? key : null,
                field,
                level) != null;
        }

        /// <summary>The hero bonuses of the gameplay constants (<c>units/miscgame.txt</c>) of a set of tables.</summary>
        /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <returns>The life each point of strength and the mana each point of intelligence adds.</returns>
        /// <exception cref="BuildException">The data holds no gameplay constants for the set.</exception>
        public HeroBonus Misc(string? set)
        {
            return misc.TryGetValue(set ?? BaseSet, out var bonus)
                ? bonus
                : throw new BuildException($"the standard data holds no gameplay constants for {set ?? BaseSet}");
        }

        /// <summary>The experience constants of the gameplay constants (<c>units/miscgame.txt</c>) of a set of tables.</summary>
        /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <returns>The top level, the listed totals and the formula of the levels after them.</returns>
        /// <exception cref="BuildException">The data holds no gameplay constants for the set.</exception>
        public HeroExperience Experience(string? set)
        {
            return experience.TryGetValue(set ?? BaseSet, out var constants)
                ? constants
                : throw new BuildException($"the standard data holds no gameplay constants for {set ?? BaseSet}");
        }

        /// <summary>The constants of a kill's experience of the gameplay constants (<c>units/miscgame.txt</c>) of a set of tables.</summary>
        /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <returns>The lists, formulas, factors and range of a kill's experience; the standard ones for a data file written before they were kept.</returns>
        /// <exception cref="BuildException">The data holds no gameplay constants for the set.</exception>
        public KillExperience Kills(string? set)
        {
            return kills.TryGetValue(set ?? BaseSet, out var constants)
                ? constants
                : throw new BuildException($"the standard data holds no gameplay constants for {set ?? BaseSet}");
        }

        /// <summary>Whether a standard object does not exist in the game under a set of tables (<see cref="GameData.ExistenceSet"/>).</summary>
        /// <param name="standardId">The id of the standard object.</param>
        /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <returns>True when the set's tables leave the object out; false when it exists there, and for an id that is no standard object.</returns>
        public bool IsMissing(string standardId, string? set)
        {
            return objects.TryGetValue(standardId, out var standard) && standard.MissingFrom.Contains(set ?? BaseSet);
        }

        /// <summary>Whether a standard id of an object kind is one the set of tables leaves out.</summary>
        /// <param name="kind">The kind, as for <see cref="Fields"/>.</param>
        /// <param name="standardId">The id.</param>
        /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
        /// <returns>True when the kind has a standard object with the id and the set's tables leave it out.</returns>
        public bool IsMissingOfKind(string kind, string standardId, string? set)
        {
            return Ids(kind).Contains(standardId) && IsMissing(standardId, set);
        }

        /// <summary>
        /// Whether the game would read a data slot of a custom ability by other fields than its base's. It reads a custom ability's data
        /// slots by the fields whose <c>useSpecific</c> names its own id, where any does, not by the base's (seen 12-05): a custom
        /// ability under the id <c>Aap5</c>, whose slot A is <c>Apl1</c>, reads <c>Aslo</c>'s <c>Slo1</c> as <c>Apl1</c>'s default.
        /// </summary>
        /// <param name="abilityId">The custom ability's id, a standard ability's id.</param>
        /// <param name="baseId">The standard ability at the root of its base chain.</param>
        /// <returns>The first slot (by number) both name, or null when the id is named by no data field or no slot is shared.</returns>
        public SlotClash? SlotClashOf(string abilityId, string baseId)
        {
            if (!namedBy.TryGetValue(abilityId, out var reading) || !slotFields.TryGetValue(baseId, out var baseFields))
            {
                return null;
            }

            var pointers = fields["ability"].ToDictionary(field => field.Id, field => field.Pointer, StringComparer.Ordinal);
            SlotClash? found = null;
            foreach (var read in reading)
            {
                var slot = pointers.GetValueOrDefault(read);
                var own = baseFields.FirstOrDefault(field => pointers.GetValueOrDefault(field) == slot);
                if (own != null && (found == null || slot < found.Slot))
                {
                    found = new SlotClash(slot, read, own);
                }
            }

            return found;
        }

        // Kept apart from Read so that nothing of the loaded assembly is on Read's frame when the context unloads.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static StandardData ReadIn(MapLoadContext context, string objectsDll)
        {
            var assembly = context.Open(objectsDll);
            var fields = new Dictionary<string, IReadOnlyList<ObjectField>>(StringComparer.Ordinal);
            var ids = new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal);
            var objects = new Dictionary<string, StandardObject>(StringComparer.Ordinal);
            var choices = new Dictionary<string, Choice>(StringComparer.Ordinal);
            Dictionary<string, IReadOnlyList<string>>? namedBy = null;
            Dictionary<string, IReadOnlyList<string>>? slotFields = null;
            Choice ChoiceOf(string name)
            {
                if (!choices.TryGetValue(name, out var choice))
                {
                    // A core enum's texts (Moonwell.AttackType's) are on the internal enum of its name in CoreChoices.
                    var type = assembly.GetType("Moonwell.Objects." + name) ?? assembly.GetType("Moonwell.Objects.CoreChoices+" + name)
                        ?? throw new BuildException($"{Path.GetFileName(objectsDll)} has no enum Moonwell.Objects.{name}, which its values name");
                    choices[name] = choice = Choice.Read(type);
                }

                return choice;
            }

            foreach (var kind in KindFiles)
            {
                var resource = $"Moonwell.Objects.Values.{kind}.json";
                using var stream = assembly.GetManifestResourceStream(resource)
                    ?? throw new BuildException($"{Path.GetFileName(objectsDll)} holds no {resource}");
                using var document = JsonDocument.Parse(stream);
                fields[kind] = ReadFields(document.RootElement.GetProperty("fields"), ChoiceOf);
                if (document.RootElement.TryGetProperty("named", out var named))
                {
                    namedBy = ReadLists(named);
                }

                if (document.RootElement.TryGetProperty("slots", out var slots))
                {
                    slotFields = ReadLists(slots);
                }

                var kindIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in document.RootElement.GetProperty("objects").EnumerateObject())
                {
                    // Value is keyed by the id alone, which holds while no id is in two kinds (true of the game's data).
                    if (!objects.TryAdd(entry.Name, ReadObject(entry.Value)))
                    {
                        throw new BuildException($"the standard id {entry.Name} is in two object kinds; Value cannot tell them apart");
                    }

                    kindIds.Add(entry.Name);
                }

                ids[kind] = kindIds;
            }

            var (misc, experience, kills) = ReadMisc(assembly, objectsDll);
            return new StandardData(fields, ids, objects, misc, experience, kills, namedBy, slotFields);
        }

        private static (Dictionary<string, HeroBonus> Misc, Dictionary<string, HeroExperience> Experience, Dictionary<string, KillExperience> Kills) ReadMisc(Assembly assembly, string objectsDll)
        {
            const string resource = "Moonwell.Objects.Values.misc.json";
            using var stream = assembly.GetManifestResourceStream(resource)
                ?? throw new BuildException($"{Path.GetFileName(objectsDll)} holds no {resource}");
            using var document = JsonDocument.Parse(stream);
            var misc = new Dictionary<string, HeroBonus>(StringComparer.Ordinal);
            var experience = new Dictionary<string, HeroExperience>(StringComparer.Ordinal);
            var kills = new Dictionary<string, KillExperience>(StringComparer.Ordinal);
            foreach (var set in document.RootElement.EnumerateObject())
            {
                float Number(string key) => float.Parse(set.Value.GetProperty(key).GetString()!, CultureInfo.InvariantCulture);
                float Kept(string key, float standard) => set.Value.TryGetProperty(key, out var held) ? float.Parse(held.GetString()!, CultureInfo.InvariantCulture) : standard;
                IReadOnlyList<float> Listed(string key, IReadOnlyList<float> standard) => set.Value.TryGetProperty(key, out var held)
                    ? held.GetString()!.Split(',').Select(part => float.Parse(part.Trim(), CultureInfo.InvariantCulture)).ToList()
                    : standard;
                var standardKills = KillExperience.Standard;
                misc[set.Name] = new HeroBonus(Number("StrHitPointBonus"), Number("IntManaBonus"));
                experience[set.Name] = new HeroExperience(
                    int.Parse(set.Value.GetProperty("MaxHeroLevel").GetString()!, CultureInfo.InvariantCulture),
                    set.Value.GetProperty("NeedHeroXP").GetString()!.Split(',').Select(part => float.Parse(part.Trim(), CultureInfo.InvariantCulture)).ToList(),
                    Number("NeedHeroXPFormulaA"),
                    Number("NeedHeroXPFormulaB"),
                    Number("NeedHeroXPFormulaC"));
                kills[set.Name] = new KillExperience(
                    (int)Kept("MaxUnitLevel", standardKills.MaxUnitLevel),
                    Listed("GrantNormalXP", standardKills.Normal),
                    Kept("GrantNormalXPFormulaA", standardKills.NormalFactor),
                    Kept("GrantNormalXPFormulaB", standardKills.NormalLevelFactor),
                    Kept("GrantNormalXPFormulaC", standardKills.NormalConstant),
                    Listed("GrantHeroXP", standardKills.Hero),
                    Kept("GrantHeroXPFormulaA", standardKills.HeroFactor),
                    Kept("GrantHeroXPFormulaB", standardKills.HeroLevelFactor),
                    Kept("GrantHeroXPFormulaC", standardKills.HeroConstant),
                    Listed("HeroFactorXP", standardKills.Factors),
                    Kept("HeroExpRange", standardKills.Range),
                    Kept("BuildingKillsGiveExp", standardKills.BuildingsGive ? 1f : 0f) != 0f,
                    Kept("SummonedKillFactor", standardKills.SummonedFactor));
            }

            return (misc, experience, kills);
        }

        private static Dictionary<string, IReadOnlyList<string>> ReadLists(JsonElement element)
        {
            var lists = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            foreach (var entry in element.EnumerateObject())
            {
                lists[entry.Name] = entry.Value.EnumerateArray().Select(field => field.GetString()!).ToList();
            }

            return lists;
        }

        private static IReadOnlyList<ObjectField> ReadFields(JsonElement array, Func<string, Choice> choiceOf)
        {
            var list = new List<ObjectField>();
            foreach (var field in array.EnumerateArray())
            {
                var choice = field.TryGetProperty("choice", out var name) ? choiceOf(name.GetString()!) : null;
                list.Add(new ObjectField(
                    field.GetProperty("id").GetString()!,
                    field.GetProperty("type").GetString()!,
                    field.GetProperty("perLevel").GetBoolean(),
                    field.GetProperty("pointer").GetInt32(),
                    field.GetProperty("skin").GetBoolean(),
                    field.GetProperty("store").GetString()!,
                    choice,
                    field.TryGetProperty("asset", out var asset) && asset.GetBoolean()));
            }

            return list;
        }

        private static StandardObject ReadObject(JsonElement element)
        {
            var sets = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
            foreach (var set in element.GetProperty("sets").EnumerateObject())
            {
                sets[set.Name] = ReadMap(set.Value);
            }

            var missing = new HashSet<string>(StringComparer.Ordinal);
            if (element.TryGetProperty("missingFrom", out var missingFrom))
            {
                foreach (var set in missingFrom.EnumerateArray())
                {
                    missing.Add(set.GetString()!);
                }
            }

            var modes = new HashSet<string>(StringComparer.Ordinal);
            if (element.TryGetProperty("modes", out var differing))
            {
                foreach (var key in differing.EnumerateArray())
                {
                    modes.Add(key.GetString()!);
                }
            }

            var setModes = new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal);
            if (element.TryGetProperty("setModes", out var perSet))
            {
                foreach (var set in perSet.EnumerateObject())
                {
                    setModes[set.Name] = new HashSet<string>(set.Value.EnumerateArray().Select(key => key.GetString()!), StringComparer.Ordinal);
                }
            }

            var classic = element.TryGetProperty("classic", out var read) ? ReadMap(read) : new Dictionary<string, string>(StringComparer.Ordinal);
            return new StandardObject(ReadMap(element.GetProperty("values")), sets, missing, modes, setModes, classic);
        }

        private static Dictionary<string, string> ReadMap(JsonElement element)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in element.EnumerateObject())
            {
                map[entry.Name] = entry.Value.GetString()!;
            }

            return map;
        }

        private static string FileOf(string kind)
        {
            return kind == "hero" ? "unit" : kind;
        }

        private sealed record StandardObject(
            IReadOnlyDictionary<string, string> Values,
            IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Sets,
            IReadOnlySet<string> MissingFrom,
            IReadOnlySet<string> Modes,
            IReadOnlyDictionary<string, IReadOnlySet<string>> SetModes,
            IReadOnlyDictionary<string, string> Classic);
    }
}
