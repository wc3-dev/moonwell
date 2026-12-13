using System.IO.Compression;
using System.Text;

namespace Moonwell.GameRun;

/// <summary>
/// A stage of a run to take a picture at: the start of a line the map writes to its run file. The picture is taken on the
/// turn the line is first seen, so it shows the game a moment after the line was written, not at it, and one picture is
/// taken for each stage however many lines start with it.
/// </summary>
/// <param name="Start">The start of the line, as given to <c>--capture</c>.</param>
/// <param name="Name">The start as it appears in the picture's file name: letters, digits, <c>-</c> and <c>_</c>.</param>
public sealed record CaptureStage(string Start, string Name)
{
    /// <summary>The most characters of a stage's name in a file name.</summary>
    public const int LongestName = 60;

    /// <summary>Makes the stage of a line's start.</summary>
    /// <exception cref="ArgumentException">The start is empty, or has no letter or digit for a file name.</exception>
    public static CaptureStage Parse(string start)
    {
        if (string.IsNullOrWhiteSpace(start))
        {
            throw new ArgumentException("--capture needs the start of a line the map writes");
        }

        var name = new StringBuilder();
        foreach (var letter in start.Trim())
        {
            var keep = char.IsAsciiLetterOrDigit(letter) || letter is '-' or '_';
            if (keep)
            {
                name.Append(letter);
            }
            else if (name.Length > 0 && name[^1] != '_')
            {
                name.Append('_');
            }
        }

        var text = name.ToString().Trim('_', '-');
        if (text.Length > LongestName)
        {
            text = text[..LongestName].TrimEnd('_', '-');
        }

        return text.Any(char.IsAsciiLetterOrDigit)
            ? new CaptureStage(start, text)
            : throw new ArgumentException($"--capture \"{start}\" has no letter or digit to name its picture by");
    }

    /// <summary>Makes the stages of the starts, in the order given; two that would name the same file are refused.</summary>
    /// <exception cref="ArgumentException">A start is not a stage, or two stages name one file.</exception>
    public static IReadOnlyList<CaptureStage> ParseAll(IEnumerable<string> starts)
    {
        var stages = new List<CaptureStage>();
        foreach (var start in starts)
        {
            var stage = Parse(start);
            if (stages.Find(other => string.Equals(other.Name, stage.Name, StringComparison.OrdinalIgnoreCase)) is { } same)
            {
                throw new ArgumentException($"--capture \"{stage.Start}\" and \"{same.Start}\" would both be saved as {stage.Name}.png: give them names that differ in a letter or digit");
            }

            stages.Add(stage);
        }

        return stages;
    }

    /// <summary>The picture's file: beside the run's file, named by it and the stage, <c>run.stage.png</c> for <c>run.txt</c>.</summary>
    /// <param name="runFile">The full path of the run's file.</param>
    /// <param name="extension">The picture's extension with its dot (a screenshot of the game's own keeps the file's), <c>.png</c> by default.</param>
    public string PathFor(string runFile, string extension = ".png")
    {
        var folder = Path.GetDirectoryName(runFile) ?? "";
        return Path.Combine(folder, Path.GetFileNameWithoutExtension(runFile) + "." + Name + extension);
    }
}

/// <summary>What became of one stage's picture.</summary>
/// <param name="Stage">The stage.</param>
/// <param name="Path">The saved file, or null when no picture was saved.</param>
/// <param name="Note">One line that says it: where it was saved and its size, or why none was.</param>
public sealed record CaptureResult(CaptureStage Stage, string? Path, string Note)
{
    /// <summary>The saved file's size in bytes; 0 when none was saved.</summary>
    public long Bytes { get; init; }

    /// <summary>The saved picture's width in pixels; 0 when none was saved or its format is not read.</summary>
    public int Width { get; init; }

    /// <summary>The saved picture's height in pixels; 0 when none was saved or its format is not read.</summary>
    public int Height { get; init; }

    /// <summary>Whether the picture is black inside the window's client area: the game drew nothing there (a window capture only; a screenshot file's pixels are not read).</summary>
    public bool Blank { get; init; }

    /// <summary>What two pictures are the same by: a hash of the client area's pixels for a window capture, of the file's bytes for the game's screenshot; null when none was saved.</summary>
    public string? Fingerprint { get; init; }

    /// <summary>The start of the earlier stage whose picture this one equals; null when it equals none.</summary>
    public string? IdenticalTo { get; init; }

    /// <summary>Whether a picture was saved that is not blank and equals no earlier one.</summary>
    public bool Shows => Path != null && !Blank && IdenticalTo == null;
}

/// <summary>Judges the pictures of a run: which are blank, which equal an earlier one, and whether any of them shows anything.</summary>
public static class CaptureReport
{
    /// <summary>Marks the picture identical to the first earlier saved one that has its fingerprint, and says so in its note.</summary>
    public static CaptureResult Judge(CaptureResult picture, IReadOnlyList<CaptureResult> earlier)
    {
        var same = picture.Path == null || picture.Fingerprint == null
            ? null
            : earlier.FirstOrDefault(other => other.Path != null && other.Fingerprint == picture.Fingerprint);
        var note = picture.Note;
        if (picture.Blank)
        {
            note += "; BLANK: black inside the window's client area, it shows nothing";
        }

        if (same != null)
        {
            note += picture.Blank
                ? $"; and the same as the one of \"{same.Stage.Start}\""
                : $"; IDENTICAL to the picture of \"{same.Stage.Start}\" (byte for byte the same pixels or bytes): the scenes did not differ in it, or the picture is not of the scene";
        }

        return picture with { Note = note, IdenticalTo = same?.Stage.Start };
    }

    /// <summary>
    /// Why none of the pictures is worth looking at, or null when one is or none was asked for: none was saved, every one saved is
    /// blank, or those that are not blank are all one picture (two or more that equal each other).
    /// </summary>
    public static string? Nothing(IReadOnlyList<CaptureResult> pictures)
    {
        if (pictures.Count == 0)
        {
            return null;
        }

        var saved = pictures.Where(picture => picture.Path != null).ToList();
        if (saved.Count == 0)
        {
            return $"none of the {pictures.Count} picture(s) asked for was saved";
        }

        var seen = saved.Where(picture => !picture.Blank).ToList();
        if (seen.Count == 0)
        {
            return $"all {saved.Count} saved picture(s) are black inside the window's client area";
        }

        if (seen.Count >= 2 && seen.Select(picture => picture.Fingerprint).Distinct().Count() == 1)
        {
            return $"all {seen.Count} pictures are the same one" + (saved.Count > seen.Count ? $" (and {saved.Count - seen.Count} more are black)" : "");
        }

        return null;
    }
}

/// <summary>A picture of a window: its width and height, and its pixels as 32-bit blue, green, red and a byte that is not read, row by row from the top.</summary>
/// <param name="Width">The picture's width, the window's with its frame.</param>
/// <param name="Height">The picture's height.</param>
/// <param name="Pixels">The pixels.</param>
public sealed record WindowPicture(int Width, int Height, byte[] Pixels)
{
    /// <summary>Where the window's client area is in the picture (the frame is around it); null when not known, then the whole picture is taken as it.</summary>
    public PictureRect? Client { get; init; }

    /// <summary>Whether no pixel of the whole picture, frame included, has any colour.</summary>
    public bool IsBlack => AllBlack(new PictureRect(0, 0, Width, Height));

    /// <summary>
    /// Whether no pixel inside the window's client area has any colour (a window the game did not draw into: game facts say a hidden
    /// desktop's gives the frame and a black inside). The frame is never judged: it draws on its own.
    /// </summary>
    public bool IsClientBlack => AllBlack(ClientArea);

    /// <summary>A hash of the client area's pixels: equal for two pictures whose client areas are the same.</summary>
    public string ClientHash
    {
        get
        {
            var area = ClientArea;
            using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
            for (var y = area.Y; y < area.Y + area.Height; y++)
            {
                hash.AppendData(Pixels, (y * Width + area.X) * 4, area.Width * 4);
            }

            return Convert.ToHexString(hash.GetHashAndReset());
        }
    }

    private PictureRect ClientArea
    {
        get
        {
            var whole = new PictureRect(0, 0, Width, Height);
            return Client is { } client && client.X >= 0 && client.Y >= 0 && client.Width > 0 && client.Height > 0
                && client.X + client.Width <= Width && client.Y + client.Height <= Height ? client : whole;
        }
    }

    private bool AllBlack(PictureRect area)
    {
        for (var y = area.Y; y < area.Y + area.Height; y++)
        {
            var at = (y * Width + area.X) * 4;
            for (var x = 0; x < area.Width; x++, at += 4)
            {
                if (at + 2 < Pixels.Length && (Pixels[at] != 0 || Pixels[at + 1] != 0 || Pixels[at + 2] != 0))
                {
                    return false;
                }
            }
        }

        return true;
    }
}

/// <summary>A rectangle of a picture, in its pixels from the top left.</summary>
public readonly record struct PictureRect(int X, int Y, int Width, int Height);

/// <summary>Writes a <see cref="WindowPicture"/> as a PNG of 8-bit red, green and blue.</summary>
public static class PngWriter
{
    private static readonly byte[] Signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly uint[] Table = MakeTable();

    /// <summary>The PNG's bytes.</summary>
    /// <exception cref="ArgumentException">The frame is empty, or holds fewer pixels than its width and height say.</exception>
    public static byte[] Encode(WindowPicture frame)
    {
        if (frame.Width <= 0 || frame.Height <= 0 || frame.Pixels.Length < frame.Width * frame.Height * 4)
        {
            throw new ArgumentException("the frame has no pixels, or fewer than its size says");
        }

        var raw = new byte[frame.Height * (1 + frame.Width * 3)];
        var to = 0;
        for (var y = 0; y < frame.Height; y++)
        {
            raw[to++] = 0;
            var from = y * frame.Width * 4;
            for (var x = 0; x < frame.Width; x++)
            {
                raw[to++] = frame.Pixels[from + 2];
                raw[to++] = frame.Pixels[from + 1];
                raw[to++] = frame.Pixels[from];
                from += 4;
            }
        }

        using var packed = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionLevel.Fastest, leaveOpen: true))
        {
            zlib.Write(raw);
        }

        using var png = new MemoryStream();
        png.Write(Signature);
        var header = new byte[13];
        Big(header, 0, (uint)frame.Width);
        Big(header, 4, (uint)frame.Height);
        header[8] = 8;
        header[9] = 2;
        Chunk(png, "IHDR", header);
        Chunk(png, "IDAT", packed.ToArray());
        Chunk(png, "IEND", Array.Empty<byte>());
        return png.ToArray();
    }

    /// <summary>The CRC-32 a PNG chunk ends with, of the bytes given.</summary>
    public static uint Crc(ReadOnlySpan<byte> bytes)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var value in bytes)
        {
            crc = Table[(crc ^ value) & 0xFF] ^ (crc >> 8);
        }

        return crc ^ 0xFFFFFFFFu;
    }

    private static void Chunk(Stream to, string kind, byte[] data)
    {
        var length = new byte[4];
        Big(length, 0, (uint)data.Length);
        to.Write(length);
        var body = new byte[4 + data.Length];
        Encoding.ASCII.GetBytes(kind).CopyTo(body, 0);
        data.CopyTo(body, 4);
        to.Write(body);
        var crc = new byte[4];
        Big(crc, 0, Crc(body));
        to.Write(crc);
    }

    private static void Big(byte[] to, int at, uint value)
    {
        to[at] = (byte)(value >> 24);
        to[at + 1] = (byte)(value >> 16);
        to[at + 2] = (byte)(value >> 8);
        to[at + 3] = (byte)value;
    }

    private static uint[] MakeTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var bit = 0; bit < 8; bit++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}
