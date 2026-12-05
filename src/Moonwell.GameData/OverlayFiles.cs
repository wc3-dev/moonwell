namespace Moonwell.GameData;

/// <summary>
/// A map's own files over the game's: a file is found first among the map's, then in the game's. A map's file at
/// <c>Units\UnitData.slk</c> (any case, <c>\</c> or <c>/</c>) stands for the game's <c>units/unitdata.slk</c> wherever the
/// tables look for it: the base path, a balance set's copy (<c>_balance/custom_v1.w3mod/units/unitdata.slk</c>) and the
/// locale's copy (<c>_locales/enus.w3mod/units/unitstrings.txt</c>).
/// </summary>
/// <remarks>
/// The game does the same for a balance set's copy (<c>UnitBalance.slk</c> and <c>HumanUnitFunc.txt</c> under
/// <c>custom_v1</c>) and for a locale's strings file (seen 12-05). A map's own <c>_locales</c> file, which the game reads
/// over its root one, is not told apart here. A file the map has under a name the game has no file of is found by its path
/// but not listed for a <c>*</c> pattern (<c>units/*unitfunc.txt</c>), as the game reads only the files it names.
/// </remarks>
internal sealed class OverlayFiles : ITableFiles
{
    private const string MapKey = "\u0001map:";

    private readonly ITableFiles _game;
    private readonly Dictionary<string, byte[]> _map = new(StringComparer.Ordinal);

    public OverlayFiles(ITableFiles game, IReadOnlyDictionary<string, byte[]> mapFiles)
    {
        _game = game;
        foreach (var (path, bytes) in mapFiles)
        {
            _map[Normal(path)] = bytes;
        }
    }

    public string Where => _game.Where + " with " + _map.Count + " file" + (_map.Count == 1 ? "" : "s") + " of the map";

    public string? Find(string relative)
    {
        var path = Stripped(relative);
        return _map.ContainsKey(path) ? MapKey + path : _game.Find(relative);
    }

    public bool HasFolder(string relative)
    {
        return _game.HasFolder(relative);
    }

    public IEnumerable<(string Name, string Key)> List(string folder)
    {
        var path = Stripped(folder);
        foreach (var (name, key) in _game.List(folder))
        {
            var replaced = path + "/" + name.ToLowerInvariant();
            yield return _map.ContainsKey(replaced) ? (name, MapKey + replaced) : (name, key);
        }
    }

    public byte[] Read(string key)
    {
        return key.StartsWith(MapKey, StringComparison.Ordinal) ? _map[key.Substring(MapKey.Length)] : _game.Read(key);
    }

    /// <summary>A map path as a game path: lower case, with <c>/</c>.</summary>
    private static string Normal(string path)
    {
        return path.Replace('\\', '/').Trim('/').ToLowerInvariant();
    }

    /// <summary>The path a map's file would have for an export path: without the balance set's or the locale's module folder.</summary>
    private static string Stripped(string relative)
    {
        var segments = relative.Split('/');
        if (segments.Length > 2
            && (string.Equals(segments[0], "_balance", StringComparison.OrdinalIgnoreCase) || string.Equals(segments[0], "_locales", StringComparison.OrdinalIgnoreCase))
            && segments[1].EndsWith(".w3mod", StringComparison.OrdinalIgnoreCase))
        {
            return string.Join('/', segments.Skip(2)).ToLowerInvariant();
        }

        return relative.ToLowerInvariant();
    }
}
