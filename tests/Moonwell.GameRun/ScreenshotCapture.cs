using System.Globalization;
using System.Security.Cryptography;

namespace Moonwell.GameRun;

/// <summary>How a run takes its pictures at the capture stages.</summary>
public enum CaptureMethod
{
    /// <summary>The game's own screenshot key on a hidden desktop (the window's picture is black inside there), the window's picture otherwise.</summary>
    Auto,

    /// <summary>A picture of the game's window (<c>PrintWindow</c>), whatever the desktop: black inside its frame on a hidden one.</summary>
    Window,

    /// <summary>The game's own screenshot key, posted to its window; the file the game writes is taken into the run's folder.</summary>
    Key,
}

/// <summary>A picture file's format and size in pixels, read from its header.</summary>
/// <param name="Format">png, jpg, tga or bmp.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
public sealed record ImageHeader(string Format, int Width, int Height)
{
    /// <summary>Reads the header of a PNG, JPEG, BMP or TGA (the last only when the extension is <c>.tga</c>, as it has no signature); null for anything else or a cut-off file.</summary>
    public static ImageHeader? Read(byte[] bytes, string extension)
    {
        if (bytes.Length >= 24 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
        {
            return new ImageHeader("png", Big(bytes, 16), Big(bytes, 20));
        }

        if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xD8)
        {
            return Jpeg(bytes);
        }

        if (bytes.Length >= 26 && bytes[0] == (byte)'B' && bytes[1] == (byte)'M')
        {
            return new ImageHeader("bmp", Little32(bytes, 18), Math.Abs(Little32(bytes, 22)));
        }

        if (bytes.Length >= 18 && string.Equals(extension, ".tga", StringComparison.OrdinalIgnoreCase) && bytes[2] is 1 or 2 or 3 or 9 or 10 or 11)
        {
            var width = bytes[12] | (bytes[13] << 8);
            var height = bytes[14] | (bytes[15] << 8);
            return width > 0 && height > 0 ? new ImageHeader("tga", width, height) : null;
        }

        return null;
    }

    private static ImageHeader? Jpeg(byte[] bytes)
    {
        var at = 2;
        while (at + 9 < bytes.Length)
        {
            if (bytes[at] != 0xFF)
            {
                return null;
            }

            var marker = bytes[at + 1];
            if (marker == 0xFF)
            {
                at++;
                continue;
            }

            if (marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
            {
                return new ImageHeader("jpg", (bytes[at + 7] << 8) | bytes[at + 8], (bytes[at + 5] << 8) | bytes[at + 6]);
            }

            at += 2 + ((bytes[at + 2] << 8) | bytes[at + 3]);
        }

        return null;
    }

    private static int Big(byte[] bytes, int at) => (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];

    private static int Little32(byte[] bytes, int at) => bytes[at] | (bytes[at + 1] << 8) | (bytes[at + 2] << 16) | (bytes[at + 3] << 24);
}

/// <summary>
/// Takes a run's pictures as the game's own screenshots: posts the game's screenshot key, waits for the new file in the game's
/// screenshot folder, and moves it beside the run's file under the stage's name. Only a file that came after the key and was not
/// in the folder before it is touched; what was in the folder stays as it was, and a folder the game made for it is removed once it is
/// empty again.
/// </summary>
public sealed class ScreenshotCapture
{
    /// <summary>The folder the game writes its screenshots to, in its documents folder.</summary>
    public const string FolderName = "ScreenShots";

    private readonly string folder;
    private readonly Func<bool> postKey;
    private readonly TimeSpan wait;
    private readonly Func<bool> gameEnded;
    private readonly TimeSpan poll;
    private readonly bool folderExistedAtStart;
    private readonly Action<TimeSpan> sleep;
    private readonly Func<TimeSpan> clock;

    /// <summary>How long a file that cannot be opened (a scanner or the game still holds it) may stay as it is before it is taken all the same.</summary>
    public static readonly TimeSpan HeldStill = TimeSpan.FromSeconds(1);

    /// <summary>Makes the taker of the pictures of one run.</summary>
    /// <param name="documents">The game's documents folder, <c>Documents\Warcraft III</c> (what <c>--docs</c> says).</param>
    /// <param name="postKey">Posts the key to the game's window; false when the game has no window to post it to.</param>
    /// <param name="wait">How long to wait for each file to come.</param>
    /// <param name="gameEnded">Whether the game has ended, so that no file will come.</param>
    /// <param name="poll">How often to look at the folder (100 ms by default).</param>
    /// <param name="sleep">Waits one poll; a test gives one that moves the folder's state on and the clock with it, so no real time decides (the thread's sleep by default).</param>
    /// <param name="clock">Reads a clock that only goes forward (a stopwatch by default).</param>
    public ScreenshotCapture(string documents, Func<bool> postKey, TimeSpan wait, Func<bool>? gameEnded = null, TimeSpan? poll = null, Action<TimeSpan>? sleep = null, Func<TimeSpan>? clock = null)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        this.sleep = sleep ?? Thread.Sleep;
        this.clock = clock ?? (() => watch.Elapsed);
        folder = Path.Combine(documents, FolderName);
        this.postKey = postKey;
        this.wait = wait;
        this.gameEnded = gameEnded ?? (() => false);
        this.poll = poll ?? TimeSpan.FromMilliseconds(100);
        folderExistedAtStart = Directory.Exists(folder);
    }

    /// <summary>The game's screenshot folder.</summary>
    public string Folder => folder;

    /// <summary>Takes the picture of the stage: the key, the new file and its move beside the run's file.</summary>
    public CaptureResult Take(CaptureStage stage, string runFile)
    {
        var before = Look();
        if (!postKey())
        {
            return new CaptureResult(stage, null, $"capture \"{stage.Start}\": no picture, the game has no window to post its screenshot key to");
        }

        var came = WaitForNew(before);
        if (came == null)
        {
            return new CaptureResult(stage, null, string.Create(CultureInfo.InvariantCulture, $"capture \"{stage.Start}\": no picture, no new file came in {folder} within {wait.TotalSeconds:0.#} s of the game's screenshot key{(gameEnded() ? " (the game ended)" : " (does this graphics mode write its screenshots there, or does the key not reach it?)")}"));
        }

        try
        {
            var extension = Path.GetExtension(came);
            var to = stage.PathFor(runFile, extension);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            var left = Place(came, to);
            var bytes = File.ReadAllBytes(to);
            var header = ImageHeader.Read(bytes, extension);
            var size = header == null ? "pixel size not read" : $"{header.Width}x{header.Height} {header.Format}";
            var note = $"capture \"{stage.Start}\": saved {to} ({size}, {bytes.Length} bytes), the game's screenshot {Path.GetFileName(came)}{left}";
            return new CaptureResult(stage, to, note)
            {
                Bytes = bytes.Length,
                Width = header?.Width ?? 0,
                Height = header?.Height ?? 0,
                Fingerprint = Convert.ToHexString(SHA256.HashData(bytes)),
            };
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return new CaptureResult(stage, null, $"capture \"{stage.Start}\": the game's screenshot {Path.GetFileName(came)} came but was not taken from {folder}: {problem.Message}");
        }
    }

    /// <summary>Removes the folder when the game made it for this run and it is empty again; a folder that was there before, or holds anything, is left.</summary>
    public void CleanUp()
    {
        try
        {
            if (!folderExistedAtStart && Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
            }
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            // Left as it is: the folder is the game's.
        }
    }

    // Moves the file; when it cannot be moved it is copied, and the note says if the game's own could not be removed. Returns the note's tail.
    private static string Place(string from, string to)
    {
        try
        {
            File.Move(from, to, overwrite: true);
            return "";
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            File.Copy(from, to, overwrite: true);
            try
            {
                File.Delete(from);
                return "";
            }
            catch (Exception) when (!File.Exists(from))
            {
                return "";
            }
            catch (Exception left) when (left is IOException or UnauthorizedAccessException)
            {
                return $"; copied, not moved: {from} is still there ({left.Message})";
            }
        }
    }

    // The folder's files as name, size and write time: a file of the same name written again is new too.
    private HashSet<string> Look()
    {
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(folder))
        {
            return files;
        }

        foreach (var path in Directory.EnumerateFiles(folder))
        {
            files.Add(Key(path));
        }

        return files;
    }

    private static string Key(string path)
    {
        var info = new FileInfo(path);
        return $"{info.Name}|{info.Length}|{info.LastWriteTimeUtc.Ticks}";
    }

    // The first file that is not in the list and has stopped growing; null when none came in time or the game ended first. A file that
    // can be opened and has kept its size for one poll is taken; one that cannot be opened (held by the game, a scanner) is taken
    // once it has kept its size for HeldStill, and the move or copy then says if it still cannot be had.
    private string? WaitForNew(HashSet<string> before)
    {
        var start = clock();
        string? candidate = null;
        long seenSize = -1;
        var since = start;
        while (true)
        {
            if (Directory.Exists(folder))
            {
                foreach (var path in Directory.EnumerateFiles(folder).OrderBy(File.GetLastWriteTimeUtc))
                {
                    if (before.Contains(Key(path)))
                    {
                        continue;
                    }

                    var size = SizeOf(path);
                    var now = clock();
                    if (path != candidate || size != seenSize)
                    {
                        candidate = path;
                        seenSize = size;
                        since = now;
                    }
                    else if (size > 0 && now - since >= (CanOpen(path) ? poll : HeldStill))
                    {
                        return path;
                    }

                    break;
                }
            }

            if (clock() - start >= wait || gameEnded())
            {
                return null;
            }

            sleep(poll);
        }
    }

    private static long SizeOf(string path)
    {
        try
        {
            return new FileInfo(path).Length;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return -1;
        }
    }

    // Whether the file can be opened for reading without sharing writes: the game has finished it.
    private static bool CanOpen(string path)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return true;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
