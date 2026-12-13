using System.Globalization;
using System.Text;

namespace Moonwell.MapFiles;

/// <summary>How a post processing value is written: <see cref="Real"/> with six decimals, <see cref="Whole"/> and <see cref="Flag"/> as integers.</summary>
public enum PostProcessingValueKind
{
    /// <summary>A real number, written as World Editor 3.0 writes one: six decimals (<c>0.800000</c>).</summary>
    Real,

    /// <summary>A whole number (a sample count, a pass count, a quality level).</summary>
    Whole,

    /// <summary>A switch: 1 for on and 0 for off.</summary>
    Flag,
}

/// <summary>One setting of <c>war3mapPostProcessing.txt</c>: its section and key as the game's <c>PostProcessingConfig.txt</c> names them, and the value that file has.</summary>
/// <param name="Section">The section, <c>Bloom</c> for example.</param>
/// <param name="Key">The key in the section, <c>BaseIntensity</c> for example.</param>
/// <param name="Kind">How the value is written.</param>
/// <param name="Default">The value the game's own <c>PostProcessingConfig.txt</c> has (a switch as 1 or 0), read from game 3.0.1.24371; see <see cref="PostProcessingFile.DefaultsGameVersion"/>.</param>
public sealed record PostProcessingSetting(string Section, string Key, PostProcessingValueKind Kind, double Default);

/// <summary>
/// The settings the Post Processing window of World Editor 3.0 has, by the section and key the game's
/// <c>PostProcessingConfig.txt</c> names them, with that file's value as <see cref="PostProcessingSetting.Default"/>. The
/// names and values are those of game 3.0.1.24371 (<see cref="PostProcessingFile.DefaultsGameVersion"/>); a later game may
/// change them. How the window's fields map to the keys is not known where the names differ.
/// </summary>
public static class PostProcessingSettings
{
    /// <summary>The <c>[Bloom]</c> section.</summary>
    public static class Bloom
    {
        /// <summary><c>BaseIntensity</c>, 1.</summary>
        public static readonly PostProcessingSetting BaseIntensity = Real("Bloom", "BaseIntensity", 1);

        /// <summary><c>BaseSaturation</c>, 1.</summary>
        public static readonly PostProcessingSetting BaseSaturation = Real("Bloom", "BaseSaturation", 1);

        /// <summary><c>BloomIntensity</c>, 0.9.</summary>
        public static readonly PostProcessingSetting BloomIntensity = Real("Bloom", "BloomIntensity", 0.9);

        /// <summary><c>BloomSaturation</c>, 1.</summary>
        public static readonly PostProcessingSetting BloomSaturation = Real("Bloom", "BloomSaturation", 1);

        /// <summary><c>BloomThreshold</c>, 0.72.</summary>
        public static readonly PostProcessingSetting BloomThreshold = Real("Bloom", "BloomThreshold", 0.72);

        /// <summary><c>BlurAmount</c>, 3.75.</summary>
        public static readonly PostProcessingSetting BlurAmount = Real("Bloom", "BlurAmount", 3.75);

        /// <summary><c>BlurSampleCount</c>, 12.</summary>
        public static readonly PostProcessingSetting BlurSampleCount = Whole("Bloom", "BlurSampleCount", 12);

        /// <summary><c>Enabled</c>, off.</summary>
        public static readonly PostProcessingSetting Enabled = Flag("Bloom", "Enabled", 0);
    }

    /// <summary>The <c>[PortraitBloom]</c> section.</summary>
    public static class PortraitBloom
    {
        /// <summary><c>BaseIntensity</c>, 1.</summary>
        public static readonly PostProcessingSetting BaseIntensity = Real("PortraitBloom", "BaseIntensity", 1);

        /// <summary><c>BaseSaturation</c>, 1.</summary>
        public static readonly PostProcessingSetting BaseSaturation = Real("PortraitBloom", "BaseSaturation", 1);

        /// <summary><c>BloomIntensity</c>, 1.18.</summary>
        public static readonly PostProcessingSetting BloomIntensity = Real("PortraitBloom", "BloomIntensity", 1.18);

        /// <summary><c>BloomSaturation</c>, 1.3.</summary>
        public static readonly PostProcessingSetting BloomSaturation = Real("PortraitBloom", "BloomSaturation", 1.3);

        /// <summary><c>BloomThreshold</c>, 0.71.</summary>
        public static readonly PostProcessingSetting BloomThreshold = Real("PortraitBloom", "BloomThreshold", 0.71);

        /// <summary><c>BlurAmount</c>, 1.5.</summary>
        public static readonly PostProcessingSetting BlurAmount = Real("PortraitBloom", "BlurAmount", 1.5);
    }

    /// <summary>The <c>[Tonemap]</c> section.</summary>
    public static class Tonemap
    {
        /// <summary><c>Enabled</c>, off.</summary>
        public static readonly PostProcessingSetting Enabled = Flag("Tonemap", "Enabled", 0);

        /// <summary><c>Exposure</c>, 1.</summary>
        public static readonly PostProcessingSetting Exposure = Real("Tonemap", "Exposure", 1);
    }

    /// <summary>The <c>[ASSAO]</c> section (ambient occlusion).</summary>
    public static class Assao
    {
        /// <summary><c>AdaptiveQualityLimit</c>, 0.45.</summary>
        public static readonly PostProcessingSetting AdaptiveQualityLimit = Real("ASSAO", "AdaptiveQualityLimit", 0.45);

        /// <summary><c>BlurPassCount</c>, 2.</summary>
        public static readonly PostProcessingSetting BlurPassCount = Whole("ASSAO", "BlurPassCount", 2);

        /// <summary><c>DetailShadowStrength</c>, 1.</summary>
        public static readonly PostProcessingSetting DetailShadowStrength = Real("ASSAO", "DetailShadowStrength", 1);

        /// <summary><c>Enabled</c>, on.</summary>
        public static readonly PostProcessingSetting Enabled = Flag("ASSAO", "Enabled", 1);

        /// <summary><c>FadeOutFrom</c>, 1300.</summary>
        public static readonly PostProcessingSetting FadeOutFrom = Real("ASSAO", "FadeOutFrom", 1300);

        /// <summary><c>FadeOutTo</c>, 0.</summary>
        public static readonly PostProcessingSetting FadeOutTo = Real("ASSAO", "FadeOutTo", 0);

        /// <summary><c>HorizonAngleThreshold</c>, 0.5.</summary>
        public static readonly PostProcessingSetting HorizonAngleThreshold = Real("ASSAO", "HorizonAngleThreshold", 0.5);

        /// <summary><c>PortraitDetailShadowStrength</c>, 5.</summary>
        public static readonly PostProcessingSetting PortraitDetailShadowStrength = Real("ASSAO", "PortraitDetailShadowStrength", 5);

        /// <summary><c>QualityLevel</c>, 3.</summary>
        public static readonly PostProcessingSetting QualityLevel = Whole("ASSAO", "QualityLevel", 3);

        /// <summary><c>Radius</c>, 40.</summary>
        public static readonly PostProcessingSetting Radius = Real("ASSAO", "Radius", 40);

        /// <summary><c>ShadowClamp</c>, 1.</summary>
        public static readonly PostProcessingSetting ShadowClamp = Real("ASSAO", "ShadowClamp", 1);

        /// <summary><c>ShadowMultiplier</c>, 1.2.</summary>
        public static readonly PostProcessingSetting ShadowMultiplier = Real("ASSAO", "ShadowMultiplier", 1.2);

        /// <summary><c>ShadowPower</c>, 5.</summary>
        public static readonly PostProcessingSetting ShadowPower = Real("ASSAO", "ShadowPower", 5);

        /// <summary><c>Sharpness</c>, 1.</summary>
        public static readonly PostProcessingSetting Sharpness = Real("ASSAO", "Sharpness", 1);

        /// <summary><c>TemporalSupersamplingAngleOffset</c>, 0.</summary>
        public static readonly PostProcessingSetting TemporalSupersamplingAngleOffset = Real("ASSAO", "TemporalSupersamplingAngleOffset", 0);

        /// <summary><c>TemporalSupersamplingRadiusOffset</c>, 0.5.</summary>
        public static readonly PostProcessingSetting TemporalSupersamplingRadiusOffset = Real("ASSAO", "TemporalSupersamplingRadiusOffset", 0.5);
    }

    /// <summary>The <c>[Texture]</c> section. Whether the editor ever writes it has not been seen.</summary>
    public static class Texture
    {
        /// <summary><c>NormalMapStrength</c>, 0.8.</summary>
        public static readonly PostProcessingSetting NormalMapStrength = Real("Texture", "NormalMapStrength", 0.8);
    }

    /// <summary>Every setting, section by section in the order of the game's <c>PostProcessingConfig.txt</c>, keys alphabetical.</summary>
    public static IReadOnlyList<PostProcessingSetting> All { get; } =
    [
        Assao.AdaptiveQualityLimit, Assao.BlurPassCount, Assao.DetailShadowStrength, Assao.Enabled, Assao.FadeOutFrom, Assao.FadeOutTo,
        Assao.HorizonAngleThreshold, Assao.PortraitDetailShadowStrength, Assao.QualityLevel, Assao.Radius, Assao.ShadowClamp,
        Assao.ShadowMultiplier, Assao.ShadowPower, Assao.Sharpness, Assao.TemporalSupersamplingAngleOffset, Assao.TemporalSupersamplingRadiusOffset,
        Bloom.BaseIntensity, Bloom.BaseSaturation, Bloom.BloomIntensity, Bloom.BloomSaturation, Bloom.BloomThreshold, Bloom.BlurAmount,
        Bloom.BlurSampleCount, Bloom.Enabled,
        PortraitBloom.BaseIntensity, PortraitBloom.BaseSaturation, PortraitBloom.BloomIntensity, PortraitBloom.BloomSaturation,
        PortraitBloom.BloomThreshold, PortraitBloom.BlurAmount,
        Tonemap.Enabled, Tonemap.Exposure,
        Texture.NormalMapStrength,
    ];

    /// <summary>The setting of a section and key, or null when the game's file has none of that name (names are matched exactly).</summary>
    public static PostProcessingSetting? Find(string section, string key) =>
        All.FirstOrDefault(setting => setting.Section == section && setting.Key == key);

    private static PostProcessingSetting Real(string section, string key, double value) => new(section, key, PostProcessingValueKind.Real, value);

    private static PostProcessingSetting Whole(string section, string key, double value) => new(section, key, PostProcessingValueKind.Whole, value);

    private static PostProcessingSetting Flag(string section, string key, double value) => new(section, key, PostProcessingValueKind.Flag, value);
}

/// <summary>
/// <c>war3mapPostProcessing.txt</c>, the file World Editor 3.0's Post Processing window saves in a map's root: an INI text
/// file of <c>[Section]</c> headers and <c>Key=Value</c> lines. As seen in one sample the editor writes LF line ends, no byte
/// order mark, the keys of a section in alphabetical order, reals with six decimals, a blank line after each section, and
/// only the values that differ from the game's <c>PostProcessingConfig.txt</c> (<see cref="PostProcessingSettings"/>).
/// The reader keeps every line it reads, in place (comments, blank lines, sections and keys it has no setting for, the line
/// ends and a byte order mark), so a file writes back to the bytes it was read from until a value is set or removed.
/// Names are matched exactly (no change of case). A key that appears twice is read and set at its first line and removed at
/// every line.
/// </summary>
public sealed class PostProcessingFile
{
    /// <summary>The file's name in a map.</summary>
    public const string FileName = "war3mapPostProcessing.txt";

    /// <summary>The game version whose <c>PostProcessingConfig.txt</c> the names and defaults of <see cref="PostProcessingSettings"/> were read from.</summary>
    public const string DefaultsGameVersion = "3.0.1.24371";

    private static readonly UTF8Encoding Strict = new(false, true);

    private readonly List<Line> lines = [];

    private bool byteOrderMark;

    private string lineEnd = "\n";

    private PostProcessingFile()
    {
    }

    /// <summary>The section names in the order they appear, a name once.</summary>
    public IReadOnlyList<string> Sections => lines.Where(line => line.Kind == LineKind.Section).Select(line => line.Section!).Distinct().ToList();

    /// <summary>A file with no value: the empty text World Editor 3.0 would not write (it writes no file when nothing differs from the game's).</summary>
    public static PostProcessingFile Empty() => new();

    /// <summary>
    /// Reads the file. Throws a <see cref="PostProcessingFileException"/> that names the line when a line is not a section
    /// header, a <c>Key=Value</c> line, a comment (<c>;</c> or <c>#</c>) or empty, or a value comes before any section, and when
    /// the bytes are not UTF-8 text. <paramref name="name"/> is the file's name in messages (by default <see cref="FileName"/>).
    /// </summary>
    public static PostProcessingFile Read(byte[] bytes, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        name ??= FileName;
        var file = new PostProcessingFile();
        var start = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
        file.byteOrderMark = start == 3;
        string text;
        try
        {
            text = Strict.GetString(bytes, start, bytes.Length - start);
        }
        catch (DecoderFallbackException)
        {
            throw new PostProcessingFileException($"{name} is not UTF-8 text");
        }

        var position = 0;
        var number = 0;
        string? section = null;
        var firstEnd = true;
        while (position < text.Length)
        {
            number++;
            var end = text.IndexOfAny(['\r', '\n'], position);
            var content = end < 0 ? text[position..] : text[position..end];
            var terminator = string.Empty;
            if (end >= 0)
            {
                terminator = text[end] == '\r' && end + 1 < text.Length && text[end + 1] == '\n' ? "\r\n" : text[end].ToString();
                if (firstEnd)
                {
                    file.lineEnd = terminator;
                    firstEnd = false;
                }
            }

            position = end < 0 ? text.Length : end + terminator.Length;
            var trimmed = content.Trim();
            if (trimmed.Length == 0)
            {
                file.lines.Add(new Line(LineKind.Blank, content, terminator));
            }
            else if (trimmed[0] is ';' or '#')
            {
                file.lines.Add(new Line(LineKind.Comment, content, terminator));
            }
            else if (trimmed[0] == '[')
            {
                if (trimmed[^1] != ']' || trimmed.Length < 3)
                {
                    throw new PostProcessingFileException($"{name} line {number} is not a section header: \"{Printable(trimmed)}\"");
                }

                section = trimmed[1..^1].Trim();
                file.lines.Add(new Line(LineKind.Section, content, terminator) { Section = section });
            }
            else
            {
                var equals = trimmed.IndexOf('=');
                if (equals <= 0)
                {
                    throw new PostProcessingFileException($"{name} line {number} is not a section, a Key=Value line or a comment: \"{Printable(trimmed)}\"");
                }

                if (section == null)
                {
                    throw new PostProcessingFileException($"{name} line {number} has a value before any section: \"{Printable(trimmed)}\"");
                }

                file.lines.Add(new Line(LineKind.Entry, content, terminator)
                {
                    Section = section,
                    Key = trimmed[..equals].Trim(),
                    Value = trimmed[(equals + 1)..].Trim(),
                });
            }
        }

        file.Name = name;
        return file;
    }

    /// <summary>Writes the file: the bytes it was read from when nothing was set or removed.</summary>
    public byte[] ToBytes()
    {
        var text = new StringBuilder();
        foreach (var line in lines)
        {
            text.Append(line.Text).Append(line.Terminator);
        }

        var body = Strict.GetBytes(text.ToString());
        return byteOrderMark ? [0xEF, 0xBB, 0xBF, .. body] : body;
    }

    /// <summary>The value's text as the file has it (an unknown section or key too), or null when the file has no such value.</summary>
    public string? GetText(string section, string key) => FindEntry(section, key)?.Value;

    /// <summary>The keys of a section in the order the file has them (none for a section the file lacks).</summary>
    public IReadOnlyList<string> Keys(string section) =>
        lines.Where(line => line.Kind == LineKind.Entry && line.Section == section).Select(line => line.Key!).ToList();

    /// <summary>
    /// The value as a number (a switch as 1 or 0), or null when the file does not hold it: the file holds only what differs
    /// from the game's file, so null means "not written", not the default (<see cref="PostProcessingSetting.Default"/>).
    /// Throws a <see cref="PostProcessingFileException"/> naming the line when the text is not a number.
    /// </summary>
    public double? Get(PostProcessingSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        var entry = FindEntry(setting.Section, setting.Key);
        if (entry == null)
        {
            return null;
        }

        return TryNumber(entry.Value!) ?? throw new PostProcessingFileException($"{Name} line {lines.IndexOf(entry) + 1} gives [{setting.Section}] {setting.Key} the text \"{Printable(entry.Value!)}\", which is not a number");
    }

    /// <summary>The value of a switch setting (1 is on, any other number than 0 is on too), or null when the file does not hold it.</summary>
    public bool? GetFlag(PostProcessingSetting setting) => Get(setting) is { } number ? number != 0 : null;

    /// <summary>Whether the file holds the setting (written, whatever its value).</summary>
    public bool Has(PostProcessingSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        return FindEntry(setting.Section, setting.Key) != null;
    }

    /// <summary>
    /// Sets the value in the editor's form: a real with six decimals, a whole number or a switch as an integer. A new key goes
    /// in alphabetical place in its section, and a new section among the others in alphabetical place, followed by a blank line.
    /// Throws an <see cref="ArgumentException"/> for a value that is not finite, or not whole for a whole-number setting.
    /// </summary>
    public void Set(PostProcessingSetting setting, double value)
    {
        ArgumentNullException.ThrowIfNull(setting);
        if (!double.IsFinite(value))
        {
            throw new ArgumentException($"[{setting.Section}] {setting.Key} cannot be {value}", nameof(value));
        }

        if (setting.Kind != PostProcessingValueKind.Real && value != Math.Floor(value))
        {
            throw new ArgumentException($"[{setting.Section}] {setting.Key} is a whole number, not {value.ToString(CultureInfo.InvariantCulture)}", nameof(value));
        }

        SetText(setting.Section, setting.Key, setting.Kind == PostProcessingValueKind.Real ? Format(value) : ((long)value).ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Sets a switch to 1 or 0.</summary>
    public void Set(PostProcessingSetting setting, bool on) => Set(setting, on ? 1 : 0);

    /// <summary>
    /// Sets a value by its text, for a section or key without a <see cref="PostProcessingSetting"/>, written as given. The
    /// section and key are matched exactly and cannot be empty or hold line ends, <c>=</c> or brackets; the text cannot hold line ends.
    /// </summary>
    public void SetText(string section, string key, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);
        if (section.AsSpan().IndexOfAny("[]\r\n") >= 0 || section != section.Trim() || key.AsSpan().IndexOfAny("=[;#\r\n") >= 0 || key != key.Trim())
        {
            throw new ArgumentException($"\"{section}\" and \"{key}\" cannot be a section and key of this file");
        }

        if (value.AsSpan().IndexOfAny("\r\n") >= 0)
        {
            throw new ArgumentException("A value cannot hold a line end", nameof(value));
        }

        value = value.Trim();
        var existing = FindEntry(section, key);
        if (existing != null)
        {
            existing.Text = $"{existing.Key}={value}";
            existing.Value = value;
            return;
        }

        var header = lines.FindIndex(line => line.Kind == LineKind.Section && line.Section == section);
        var added = new Line(LineKind.Entry, $"{key}={value}", lineEnd) { Section = section, Key = key, Value = value };
        if (header < 0)
        {
            AddSection(section, added);
            return;
        }

        var end = BlockEnd(header);
        var at = -1;
        var lastEntry = header;
        for (var i = header + 1; i < end; i++)
        {
            if (lines[i].Kind != LineKind.Entry)
            {
                continue;
            }

            lastEntry = i;
            if (at < 0 && string.CompareOrdinal(lines[i].Key, key) > 0)
            {
                at = i;
            }
        }

        Insert(at >= 0 ? at : lastEntry + 1, added);
    }

    /// <summary>
    /// Removes the setting's value (at every line that has it), and its section when that leaves it with no value, no comment and
    /// no other line than blank ones. True when a value was removed.
    /// </summary>
    public bool Remove(PostProcessingSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        return Remove(setting.Section, setting.Key);
    }

    /// <summary>Removes a value by section and key, as <see cref="Remove(PostProcessingSetting)"/>.</summary>
    public bool Remove(string section, string key)
    {
        var found = lines.Where(line => line.Kind == LineKind.Entry && line.Section == section && line.Key == key).ToList();
        foreach (var line in found)
        {
            RemoveLine(line);
        }

        if (found.Count > 0)
        {
            DropEmptySection(section);
        }

        return found.Count > 0;
    }

    /// <summary>
    /// Removes every value of a setting the game's file has that equals the game's value, as the editor was seen to leave
    /// them out (a value that is not a number stays). Nothing calls this on writing; call it to match the editor's file.
    /// </summary>
    /// <returns>The settings that were removed.</returns>
    public IReadOnlyList<PostProcessingSetting> RemoveDefaults()
    {
        var removed = new List<PostProcessingSetting>();
        foreach (var setting in PostProcessingSettings.All)
        {
            var entry = FindEntry(setting.Section, setting.Key);
            if (entry != null && TryNumber(entry.Value!) is { } value && Math.Abs(value - setting.Default) < 0.0000005)
            {
                Remove(setting);
                removed.Add(setting);
            }
        }

        return removed;
    }

    private string Name { get; set; } = FileName;

    private static string Format(double value) => value.ToString("F6", CultureInfo.InvariantCulture);

    private static double? TryNumber(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) ? value : null;

    private static string Printable(string text) => string.Concat(text.Select(c => c is >= ' ' and < '\u007f' ? c : '?'));

    private Line? FindEntry(string section, string key) =>
        lines.FirstOrDefault(line => line.Kind == LineKind.Entry && line.Section == section && line.Key == key);

    // The index after the section's last line: the next header, or the end.
    private int BlockEnd(int header)
    {
        var next = lines.FindIndex(header + 1, line => line.Kind == LineKind.Section);
        return next < 0 ? lines.Count : next;
    }

    private void Insert(int index, Line line)
    {
        // A last line that has no line end gets one before another line follows it.
        if (index > 0 && index == lines.Count && lines[index - 1].Terminator.Length == 0)
        {
            lines[index - 1].Terminator = lineEnd;
        }

        lines.Insert(index, line);
    }

    private void AddSection(string section, Line entry)
    {
        var next = lines.FindIndex(line => line.Kind == LineKind.Section && string.CompareOrdinal(line.Section, section) > 0);
        var at = next < 0 ? lines.Count : next;
        var header = new Line(LineKind.Section, $"[{section}]", lineEnd) { Section = section };
        Insert(at, header);
        lines.Insert(at + 1, entry);
        lines.Insert(at + 2, new Line(LineKind.Blank, string.Empty, lineEnd));
    }

    private void RemoveLine(Line line)
    {
        var index = lines.IndexOf(line);
        lines.RemoveAt(index);
    }

    private void DropEmptySection(string section)
    {
        var header = lines.FindIndex(line => line.Kind == LineKind.Section && line.Section == section);
        if (header < 0)
        {
            return;
        }

        var end = BlockEnd(header);
        for (var i = header + 1; i < end; i++)
        {
            if (lines[i].Kind != LineKind.Blank)
            {
                return;
            }
        }

        lines.RemoveRange(header, end - header);
    }

    private enum LineKind
    {
        Blank,
        Comment,
        Section,
        Entry,
    }

    private sealed class Line(LineKind kind, string text, string terminator)
    {
        public LineKind Kind { get; } = kind;

        public string Text { get; set; } = text;

        public string Terminator { get; set; } = terminator;

        public string? Section { get; init; }

        public string? Key { get; init; }

        public string? Value { get; set; }
    }
}

/// <summary>A <c>war3mapPostProcessing.txt</c> that <see cref="PostProcessingFile"/> cannot read, or a value in it that is not what its setting is.</summary>
public sealed class PostProcessingFileException : Exception
{
    /// <summary>A problem with a post processing file.</summary>
    public PostProcessingFileException(string message)
        : base(message)
    {
    }
}
