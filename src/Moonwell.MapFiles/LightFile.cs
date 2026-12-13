using System.Text;

namespace Moonwell.MapFiles;

/// <summary>
/// <c>war3map.w3l</c>, the file World Editor 3.0's Light Editor saves a custom day and night light in, version 3: the
/// signature <c>W3L!</c>, the version, two NUL-terminated paths and three 32-bit numbers: the unit light's model, the
/// terrain light's model, the unit light's switch, the terrain light's switch and the Light Editor's one-light setting.
/// Anything after the numbers is kept, so a file writes back to the bytes it was read from.
/// </summary>
public sealed class LightFile
{
    /// <summary>The file's name in a map.</summary>
    public const string FileName = "war3map.w3l";

    /// <summary>The one version this type reads and writes.</summary>
    public const int SupportedVersion = 3;

    private const string Signature = "W3L!";

    private static readonly UTF8Encoding Strict = new(false, true);

    private LightFile()
    {
    }

    /// <summary>
    /// The unit light's model, a path in the map (the files seen name an <c>.mdl</c> in the map's root). Empty when the map
    /// has no custom unit light. The game's script is given it by <c>SetDayNightModels</c>.
    /// </summary>
    public string UnitModelPath { get; set; } = string.Empty;

    /// <summary>
    /// The terrain light's model, a path in the map (the files seen name an <c>.mdl</c> in the map's root). Empty when
    /// the map has no custom terrain light. The game's script is given it by <c>SetDayNightModels</c>.
    /// </summary>
    public string TerrainModelPath { get; set; } = string.Empty;

    /// <summary>
    /// The first number: 1 when the unit's custom light is on and 0 when it is off, as read; a value other than 0 and 1 is
    /// kept, and <see cref="UnitCustomLightOn"/> takes any other than 0 as on.
    /// </summary>
    public int UnitCustomLightValue { get; set; }

    /// <summary>
    /// The number that is 1 when the terrain's custom light is on and 0 when it is off, as read: a value other than
    /// 0 and 1 is kept, and <see cref="TerrainCustomLightOn"/> takes any other than 0 as on.
    /// </summary>
    public int TerrainCustomLightValue { get; set; }

    /// <summary>
    /// The third number: 1 when the Light Editor's dropdown is on "Both" (the editor's string for it is "Use Single DNC
    /// Config", one light for terrain and units, and it wrote the same model bytes under both names), 0 when it is not, as
    /// read. Seen in two saves of one map only: it was the one number that changed after the dropdown was moved off "Both",
    /// so it is thinner evidence than the rest. The script's call is the same either way, so the build ignores it.
    /// </summary>
    public int SingleLightValue { get; set; }

    /// <summary>The bytes after the third number, as read. Empty in every file seen.</summary>
    public byte[] TrailingBytes { get; set; } = [];

    /// <summary>Whether the unit's custom light is on (<see cref="UnitCustomLightValue"/> is not 0).</summary>
    public bool UnitCustomLightOn => UnitCustomLightValue != 0;

    /// <summary>Whether the one-light setting is on (<see cref="SingleLightValue"/> is not 0).</summary>
    public bool SingleLightOn => SingleLightValue != 0;

    /// <summary>Whether the terrain's custom light is on (<see cref="TerrainCustomLightValue"/> is not 0).</summary>
    public bool TerrainCustomLightOn => TerrainCustomLightValue != 0;

    /// <summary>The file World Editor 3.0 saves with no custom light: both paths empty and the three numbers 0 (22 bytes).</summary>
    public static LightFile Empty() => new();

    /// <summary>
    /// Reads the file. Throws a <see cref="LightFileException"/> that names what it found when the signature is not
    /// <c>W3L!</c>, the version is not <see cref="SupportedVersion"/>, or the file ends early or holds a path that is not UTF-8.
    /// <paramref name="name"/> is the file's name in messages (by default <see cref="FileName"/>).
    /// </summary>
    public static LightFile Read(byte[] bytes, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        name ??= FileName;
        if (bytes.Length < 8)
        {
            throw new LightFileException($"{name} is {bytes.Length} bytes, too short to hold its signature and version");
        }

        var found = Encoding.Latin1.GetString(bytes, 0, 4);
        if (found != Signature)
        {
            throw new LightFileException($"{name} starts with \"{Printable(found)}\", not the signature \"{Signature}\"");
        }

        var version = BitConverter.ToInt32(bytes, 4);
        if (version != SupportedVersion)
        {
            throw new LightFileException($"{name} is version {version}; this version of Moonwell reads version {SupportedVersion}");
        }

        var position = 8;
        var file = new LightFile
        {
            UnitModelPath = ReadString(bytes, ref position, name),
            TerrainModelPath = ReadString(bytes, ref position, name),
            UnitCustomLightValue = ReadInt(bytes, ref position, name),
            TerrainCustomLightValue = ReadInt(bytes, ref position, name),
            SingleLightValue = ReadInt(bytes, ref position, name),
        };
        file.TrailingBytes = bytes[position..];
        return file;
    }

    /// <summary>Writes the file: the bytes it was read from, when nothing was changed.</summary>
    public byte[] ToBytes()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Encoding.ASCII.GetBytes(Signature));
        writer.Write(SupportedVersion);
        WriteString(writer, UnitModelPath);
        WriteString(writer, TerrainModelPath);
        writer.Write(UnitCustomLightValue);
        writer.Write(TerrainCustomLightValue);
        writer.Write(SingleLightValue);
        writer.Write(TrailingBytes);
        writer.Flush();
        return stream.ToArray();
    }

    private static void WriteString(BinaryWriter writer, string text)
    {
        writer.Write(Strict.GetBytes(text));
        writer.Write((byte)0);
    }

    private static int ReadInt(byte[] bytes, ref int position, string name)
    {
        if (position + 4 > bytes.Length)
        {
            throw new LightFileException($"{name} ends at byte {bytes.Length}, before a number that starts at byte {position}");
        }

        var value = BitConverter.ToInt32(bytes, position);
        position += 4;
        return value;
    }

    private static string ReadString(byte[] bytes, ref int position, string name)
    {
        var end = Array.IndexOf(bytes, (byte)0, position);
        if (end < 0)
        {
            throw new LightFileException($"{name} ends at byte {bytes.Length}, inside a path that starts at byte {position} and has no end");
        }

        try
        {
            var text = Strict.GetString(bytes, position, end - position);
            position = end + 1;
            return text;
        }
        catch (DecoderFallbackException)
        {
            throw new LightFileException($"{name} has a path at byte {position} that is not UTF-8 text");
        }
    }

    private static string Printable(string text) => string.Concat(text.Select(c => c is >= ' ' and < '\u007f' ? c : '?'));
}

/// <summary>A <c>war3map.w3l</c> that <see cref="LightFile"/> cannot read.</summary>
public sealed class LightFileException : Exception
{
    /// <summary>A problem with a light file.</summary>
    public LightFileException(string message)
        : base(message)
    {
    }
}
