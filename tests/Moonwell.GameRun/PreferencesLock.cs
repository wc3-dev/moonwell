using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Moonwell.GameRun;

/// <summary>
/// The one lock around the game's settings file (<c>War3Preferences.txt</c>) for every project's runs on this machine: a file at
/// <see cref="DefaultPath"/> held open with no sharing for the length of a run's keeping and putting back of the settings, so two
/// runners never change the file at once. Any program can take part by opening that file the same way; the lock is the open handle, so a
/// holder that was killed lets go of it, and the file itself stays and is never deleted. Its text says who holds it, for the one
/// that has to wait.
/// </summary>
public sealed class PreferencesLock : IDisposable
{
    /// <summary>The name of the lock file, in the runner's own folder (<c>%LOCALAPPDATA%\Moonwell</c>), the same for every project.</summary>
    public const string FileName = "War3Preferences.lock";

    private const int SharingViolation = 32;
    private const int LockViolation = 33;

    private readonly FileStream held;

    private PreferencesLock(FileStream held)
    {
        this.held = held;
    }

    /// <summary>Where the lock file is: <c>%LOCALAPPDATA%\Moonwell\War3Preferences.lock</c>.</summary>
    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Moonwell", FileName);

    /// <summary>Takes the lock, waiting up to the limit for its holder to let go (one try when it is zero).</summary>
    /// <param name="path">The lock file.</param>
    /// <param name="wait">How long to wait for another holder.</param>
    /// <param name="who">Who takes it, for the text of the file: the program and what it does.</param>
    /// <param name="say">Where it says that it waits; null for nowhere.</param>
    /// <param name="poll">How often to try again (default 0.5 s).</param>
    /// <exception cref="InvalidOperationException">Another holder kept it for the whole wait, or the file cannot be made; the message says who holds it.</exception>
    public static PreferencesLock Acquire(string path, TimeSpan wait, string who, Action<string>? say = null, TimeSpan? poll = null)
    {
        var waited = Stopwatch.StartNew();
        var said = false;
        while (true)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
                var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
                var text = string.Create(CultureInfo.InvariantCulture, $"{who}\nprocess {Environment.ProcessId}\nsince {DateTime.UtcNow:O}\n");
                stream.SetLength(0);
                var bytes = new UTF8Encoding(false).GetBytes(text);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush();
                return new PreferencesLock(stream);
            }
            catch (IOException problem) when ((problem.HResult & 0xFFFF) is SharingViolation or LockViolation)
            {
                if (waited.Elapsed >= wait)
                {
                    var after = wait > TimeSpan.Zero ? string.Create(CultureInfo.InvariantCulture, $" after {wait.TotalSeconds:0.#} s of waiting") : "";
                    throw new InvalidOperationException($"another run holds the lock around the game's settings file ({path}; {Holder(path)}){after}; it was not ended. Run again when it has ended.", problem);
                }

                if (!said)
                {
                    say?.Invoke($"another run holds the lock around the game's settings file ({Holder(path)}): waiting for it");
                    said = true;
                }

                Thread.Sleep(poll ?? TimeSpan.FromMilliseconds(500));
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException($"cannot take the lock around the game's settings file at {path}: {problem.Message}", problem);
            }
        }
    }

    /// <summary>What the lock file says of its holder, on one line; says so when it cannot be read.</summary>
    public static string Holder(string path)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(file, Encoding.UTF8);
            var text = reader.ReadToEnd().ReplaceLineEndings("\n").Trim().Replace("\n", ", ", StringComparison.Ordinal);
            return text.Length > 0 ? "held by " + text : "its holder is not named";
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return "its holder is not named";
        }
    }

    /// <summary>Lets go of the lock. The file stays.</summary>
    public void Dispose()
    {
        held.Dispose();
    }
}
