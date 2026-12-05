using System.Globalization;
using Moonwell.GameData;
using War3Net.IO.Mpq;

namespace Moonwell.MapFiles;

/// <summary>A modification in a map's object file that <see cref="Fields"/> has no field for: see <see cref="MapTables.Unknown"/>.</summary>
/// <param name="Kind">The kind of the object file.</param>
/// <param name="ObjectId">The id of the object the modification belongs to: the custom object's, else the standard object's.</param>
/// <param name="Field">The field id the file names (<c>uhpm</c>); a three-character id without its NUL byte.</param>
/// <param name="Level">The level (the variation for a doodad); 0 for a kind without levels.</param>
/// <param name="Pointer">The data pointer; 0 for a kind without levels.</param>
/// <param name="Value">The value, written as <see cref="MapTables.Objects"/> writes it.</param>
public sealed record UnknownMod(Kind Kind, string ObjectId, string Field, int Level, int Pointer, string Value);

/// <summary>
/// The game's tables with a map's own files over them and the map's object files applied: what the game reads for the
/// map's objects, as <see cref="ObjectRows"/> the way <see cref="GameTables.Objects"/> gives the game's.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Tables"/> is <see cref="GameTables"/> over the game and the map's <c>Units\</c>, <c>Doodads\</c> and
/// <c>UI\</c> files (see <see cref="GameTables.OpenInstall(string, IReadOnlyDictionary{string, byte[]})"/>); a map that
/// imports <c>Units\UnitData.slk</c> or a strings file is read with it. A folder map's files are read from the folder,
/// an archive's by the names its list file gives.
/// </para>
/// <para>
/// <see cref="Objects"/> applies the map's object files (<c>war3map.w3u</c> and the other kinds', then
/// <c>war3mapSkin.w3u</c> and the like) to the tables' rows. An entry for a standard object changes that object's row;
/// an entry with an id is a new row, a copy of its base object's row with its modifications. Each modification is written
/// to the key <see cref="Field.Column"/> names (see <see cref="Fields"/>): <c>{level}</c> is the level, a per-level text
/// is the level's entry of a comma list, and <c>[n]</c> is the nth entry of one. Values are written as the tables spell
/// them: a whole number as digits, a real with the invariant culture, a yes/no as 0 or 1, a text as it is (a
/// <c>TRIGSTR_n</c> stays, the map's strings file is not read). A modification of a field <see cref="Fields"/> does not
/// know is kept in the row under its field id (<c>id:level</c> for a level above 0) and listed by <see cref="Unknown"/>.
/// </para>
/// </remarks>
public sealed class MapTables : IDisposable
{
    private static readonly string[] TableFolders = ["units/", "doodads/", "ui/"];

    private readonly Dictionary<string, byte[]> _objectFiles;
    private readonly Dictionary<(Kind, string?), IReadOnlyList<ObjectRows>> _objects = new();
    private readonly Dictionary<Kind, ObjectFile[]> _files = new();
    private readonly Dictionary<Kind, Dictionary<string, Plan>> _plans = new();

    private MapTables(string map, GameTables tables, Dictionary<string, byte[]> objectFiles)
    {
        Map = map;
        Tables = tables;
        _objectFiles = objectFiles;
    }

    /// <summary>The map's folder or archive, as given.</summary>
    public string Map { get; }

    /// <summary>The game's tables with the map's own files over them.</summary>
    public GameTables Tables { get; }

    /// <summary>
    /// Opens a map with the install's tables. <paramref name="map"/> is a map folder or a <c>.w3x</c> or <c>.w3m</c>
    /// archive; <paramref name="gameFolder"/> is the install's folder, else <see cref="GameInstall.Variable"/>'s, else the
    /// usual one (see <see cref="GameInstall"/>).
    /// </summary>
    /// <exception cref="FileNotFoundException">The map is not there, or the installed locale's files are not stored.</exception>
    /// <exception cref="InvalidDataException">The map cannot be read.</exception>
    /// <exception cref="DirectoryNotFoundException">There is no install.</exception>
    public static MapTables Open(string map, string? gameFolder = null)
    {
        var (tableFiles, objectFiles) = Read(map);
        var tables = GameTables.OpenInstall(GameInstall.Require(gameFolder), tableFiles);
        return new MapTables(map, tables, objectFiles);
    }

    /// <summary>
    /// Opens a map with the tables of an export, the <c>war3.w3mod</c> folder, as <see cref="GameTables.OpenExport(string)"/> does.
    /// </summary>
    /// <exception cref="FileNotFoundException">The map is not there, or the export lacks a file.</exception>
    /// <exception cref="InvalidDataException">The map cannot be read.</exception>
    public static MapTables OpenExport(string map, string exportFolder)
    {
        var (tableFiles, objectFiles) = Read(map);
        return new MapTables(map, GameTables.OpenExport(exportFolder, tableFiles), objectFiles);
    }

    /// <summary>Closes the install's storage.</summary>
    public void Dispose()
    {
        Tables.Dispose();
    }

    /// <summary>
    /// The kind's objects as <see cref="GameTables.Objects"/> gives them, the map's object files applied: the standard
    /// objects in the tables' order, with the changes the map makes, then the map's custom objects in the files' order.
    /// A custom object is a copy of its base object's row in the tables (not with the map's changes to that object) with
    /// its own modifications; one whose base the tables have no row for has its modifications only. A change to a
    /// standard object the tables lack under <paramref name="set"/> is left out. The skin file adds to the main file's
    /// row of the same id.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="set">Null for the base tables, else <c>melee_v0</c>, <c>custom_v0</c> or <c>custom_v1</c>.</param>
    /// <exception cref="ObjectFileException">War3Net cannot read an object file.</exception>
    public IReadOnlyList<ObjectRows> Objects(Kind kind, string? set)
    {
        var standard = Tables.Objects(kind, set);
        if (_objects.TryGetValue((kind, set), out var objects))
        {
            return objects;
        }

        var rows = new List<ObjectRows>(standard);
        var at = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < rows.Count; i++)
        {
            at[rows[i].Id] = i;
        }

        var made = new HashSet<string>(StringComparer.Ordinal);
        var plans = PlansOf(kind);
        foreach (var file in FilesOf(kind))
        {
            foreach (var entry in file.Original)
            {
                var id = entry.BaseId.TrimEnd('\0');
                if (at.TryGetValue(id, out var index))
                {
                    rows[index] = Applied(rows[index], entry, plans);
                }
            }

            foreach (var entry in file.Custom)
            {
                var id = entry.Id.TrimEnd('\0');
                if (!made.Contains(id))
                {
                    var baseId = entry.BaseId.TrimEnd('\0');
                    var start = standard.FirstOrDefault(row => row.Id == baseId);
                    var copy = new ObjectRows(
                        id,
                        new Dictionary<string, string>(start?.Values ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase),
                        start?.Wrapped);
                    if (at.TryGetValue(id, out var existing))
                    {
                        rows[existing] = copy;
                    }
                    else
                    {
                        at[id] = rows.Count;
                        rows.Add(copy);
                    }

                    made.Add(id);
                }

                rows[at[id]] = Applied(rows[at[id]], entry, plans);
            }
        }

        _objects[(kind, set)] = rows;
        return rows;
    }

    /// <summary>
    /// The modifications of the kind's object files that <see cref="Fields"/> has no field for, in the files' order. Each
    /// is in the rows <see cref="Objects"/> gives, under its field id.
    /// </summary>
    /// <exception cref="ObjectFileException">War3Net cannot read an object file.</exception>
    public IReadOnlyList<UnknownMod> Unknown(Kind kind)
    {
        var plans = PlansOf(kind);
        var unknown = new List<UnknownMod>();
        foreach (var file in FilesOf(kind))
        {
            foreach (var entry in file.Original.Concat(file.Custom))
            {
                foreach (var mod in entry.Mods)
                {
                    var field = mod.Field.TrimEnd('\0');
                    if (!plans.ContainsKey(field))
                    {
                        unknown.Add(new UnknownMod(kind, entry.Id.Length > 0 ? entry.Id : entry.BaseId, field, mod.Level, mod.Pointer, Written(mod.Value)));
                    }
                }
            }
        }

        return unknown;
    }

    private ObjectFile[] FilesOf(Kind kind)
    {
        if (!_files.TryGetValue(kind, out var files))
        {
            var list = new List<ObjectFile>();
            foreach (var name in new[] { Kinds.MainName(kind), Kinds.SkinName(kind) })
            {
                if (_objectFiles.TryGetValue(name, out var bytes))
                {
                    list.Add(ObjectFile.ReadLenient(kind, bytes, name));
                }
            }

            _files[kind] = files = list.ToArray();
        }

        return files;
    }

    private Dictionary<string, Plan> PlansOf(Kind kind)
    {
        if (!_plans.TryGetValue(kind, out var plans))
        {
            var meta = Tables.Meta(kind).ToDictionary(row => row.Id, StringComparer.Ordinal);
            plans = new Dictionary<string, Plan>(StringComparer.Ordinal);
            foreach (var field in Fields.Of(Tables, kind))
            {
                var appended = meta.TryGetValue(field.Id, out var row)
                    && row.Columns.TryGetValue("appendIndex", out var cell) && cell.Trim() == "1";
                plans[field.Id] = new Plan(field, appended);
            }

            _plans[kind] = plans;
        }

        return plans;
    }

    private static ObjectRows Applied(ObjectRows row, ObjectEntry entry, Dictionary<string, Plan> plans)
    {
        if (entry.Mods.Count == 0)
        {
            return row;
        }

        var values = new Dictionary<string, string>(row.Values, StringComparer.OrdinalIgnoreCase);
        var wrapped = new HashSet<string>(row.Wrapped ?? Array.Empty<string>().AsEnumerable(), StringComparer.OrdinalIgnoreCase);
        foreach (var mod in entry.Mods)
        {
            var id = mod.Field.TrimEnd('\0');
            var text = Written(mod.Value);
            if (plans.TryGetValue(id, out var plan))
            {
                plan.Write(values, wrapped, mod.Level, text);
            }
            else
            {
                var key = mod.Level > 0 ? id + ":" + mod.Level.ToString(CultureInfo.InvariantCulture) : id;
                values[key] = text;
                wrapped.Remove(key);
            }
        }

        return new ObjectRows(row.Id, values, wrapped.Count > 0 ? wrapped : null);
    }

    /// <summary>A value as the tables spell it.</summary>
    private static string Written(FieldValue value)
    {
        return value switch
        {
            FieldValue.Int number => number.Value.ToString(CultureInfo.InvariantCulture),
            FieldValue.Real real => real.Value.ToString(CultureInfo.InvariantCulture),
            FieldValue.Unreal unreal => unreal.Value.ToString(CultureInfo.InvariantCulture),
            FieldValue.Text text => text.Value,
            FieldValue.Bool flag => flag.Value ? "1" : "0",
            FieldValue.Char letter => letter.Value.ToString(),
            _ => throw new ArgumentOutOfRangeException(nameof(value)),
        };
    }

    /// <summary>Where a field's value goes in a row: see <see cref="Fields"/> for the columns.</summary>
    private sealed class Plan
    {
        private readonly string _column;
        private readonly int _element;
        private readonly bool _perLevelColumn;
        private readonly bool _list;
        private readonly bool _appended;

        public Plan(Field field, bool appended)
        {
            _column = field.Column;
            _element = -1;
            if (_column.EndsWith(']'))
            {
                var open = _column.LastIndexOf('[');
                _element = int.Parse(_column.AsSpan(open + 1, _column.Length - open - 2), NumberStyles.None, CultureInfo.InvariantCulture);
                _column = _column.Substring(0, open);
            }

            _perLevelColumn = _column.Contains("{level}", StringComparison.Ordinal);
            _list = field.PerLevel && !_perLevelColumn && _element < 0;
            _appended = appended;
        }

        /// <summary>Writes the value of the field at a level (a level the field does not have is ignored).</summary>
        public void Write(Dictionary<string, string> values, HashSet<string> wrapped, int level, string text)
        {
            level = Math.Max(level, 1);
            string key;
            if (_perLevelColumn)
            {
                key = _column.Replace("{level}", level.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            }
            else if (_list && _appended)
            {
                key = level == 1 ? _column : _column + (level - 1).ToString(CultureInfo.InvariantCulture);
            }
            else if (_list)
            {
                SetEntry(values, wrapped, _column, level - 1, text);
                return;
            }
            else if (_element >= 0)
            {
                SetEntry(values, wrapped, _column, _element, text);
                return;
            }
            else
            {
                key = _column;
            }

            values[key] = text;
            wrapped.Remove(key);
        }

        /// <summary>
        /// Sets an entry of a comma list, padding the list with empty entries up to it. A value wrapped in quotes is one
        /// entry; a list left with one entry that holds a comma, or that was wrapped, stays wrapped.
        /// </summary>
        /// <remarks>
        /// shortcut: a value with a comma that is set into a list of more than one entry is written as it is, so it reads
        /// as two entries. The rows have no spelling for one entry with a comma among several. Revisit if a map's text
        /// needs one.
        /// </remarks>
        private static void SetEntry(Dictionary<string, string> values, HashSet<string> wrapped, string key, int index, string text)
        {
            values.TryGetValue(key, out var current);
            var wasWrapped = wrapped.Contains(key);
            var entries = new List<string>();
            if (wasWrapped)
            {
                entries.Add(current ?? "");
            }
            else if (!string.IsNullOrEmpty(current))
            {
                entries.AddRange(current.Split(','));
            }

            while (entries.Count <= index)
            {
                entries.Add("");
            }

            entries[index] = text;
            values[key] = string.Join(",", entries);
            if (entries.Count == 1 && (wasWrapped || text.Contains(',')))
            {
                wrapped.Add(key);
            }
            else
            {
                wrapped.Remove(key);
            }
        }
    }

    /// <summary>
    /// The files of a map the tables read (by their path in the map) and its object files (by lower-case name), from a folder
    /// or an archive.
    /// </summary>
    private static (Dictionary<string, byte[]> Tables, Dictionary<string, byte[]> Objects) Read(string map)
    {
        var tables = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var objects = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var names = Kinds.All.SelectMany(kind => new[] { Kinds.MainName(kind), Kinds.SkinName(kind) }).ToList();
        if (Directory.Exists(map))
        {
            foreach (var path in Directory.GetFiles(map, "*", SearchOption.AllDirectories))
            {
                var name = Path.GetRelativePath(map, path).Replace('\\', '/');
                if (IsTable(name))
                {
                    tables[name] = File.ReadAllBytes(path);
                }
                else if (names.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    objects[name] = File.ReadAllBytes(path);
                }
            }

            return (tables, objects);
        }

        if (!File.Exists(map))
        {
            throw new FileNotFoundException($"there is no map at {map}", map);
        }

        try
        {
            using var archive = MpqArchive.Open(map, loadListFile: true);
            archive.AddFileNames(names);
            var listed = Enumerable.Range(0, archive.Count).Select(i => archive[i].FileName).OfType<string>().Concat(names);
            foreach (var name in listed.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var isTable = IsTable(name.Replace('\\', '/'));
                if ((isTable || names.Contains(name, StringComparer.OrdinalIgnoreCase)) && archive.TryOpenFile(name, out var stream))
                {
                    using (stream)
                    using (var bytes = new MemoryStream())
                    {
                        stream.CopyTo(bytes);
                        (isTable ? tables : objects)[name] = bytes.ToArray();
                    }
                }
            }
        }
        catch (Exception failure)
        {
            throw new InvalidDataException($"cannot read {map}: {failure.Message}", failure);
        }

        return (tables, objects);
    }

    private static bool IsTable(string name)
    {
        return TableFolders.Any(folder => name.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
    }
}
