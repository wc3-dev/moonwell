using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Moonwell.GameRun;

/// <summary>What became of the settings file a run kept.</summary>
public enum PreferencesOutcome
{
    /// <summary>Nothing was kept, or there was nothing to put back.</summary>
    NotKept,

    /// <summary>The game left the file as it was: it is byte for byte the copy.</summary>
    Unchanged,

    /// <summary>The game changed the file and it was put back: it is byte for byte the copy.</summary>
    PutBack,

    /// <summary>There was no file before the run and the game made one; it is left in place.</summary>
    GameMadeFile,

    /// <summary>The file was not put back: a game or its crash dialog stayed open, or the file could not be written. The copy is kept.</summary>
    NotPutBack,
}

/// <summary>How the settings file stands after a run, and what the game changed in it.</summary>
/// <param name="Outcome">What became of it.</param>
/// <param name="Changes">What the game changed, one line each: <c>hd=0 -> hd=2</c>, <c>removed: ...</c> or <c>added: ...</c>; empty when it changed nothing.</param>
/// <param name="Message">One line that says it, and when the file was not put back, where the copy is and the command to put it back.</param>
public sealed record PreferencesReport(PreferencesOutcome Outcome, IReadOnlyList<string> Changes, string Message)
{
    /// <summary>Whether the file stands as it should: everything but a file that was not put back.</summary>
    public bool Ok => Outcome != PreferencesOutcome.NotPutBack;

    /// <summary>The report as lines to print: the message, then what changed.</summary>
    public IReadOnlyList<string> Lines => new[] { Message }.Concat(Changes.Select(change => "  " + change)).ToList();
}

/// <summary>
/// The game saves what it is started with (<c>-hd</c>, and <c>--hidden</c>'s <c>windowmode=0</c>) to
/// <c>Documents\Warcraft III\War3Preferences.txt</c>, which is the person's own setting. A run that changes it keeps an exact byte
/// copy first, beside the runner's own files and not in Documents, and puts the file back once the game has closed, by every way
/// the run can end (<see cref="Around"/>) and, for a runner that was killed, at the next run's start
/// (<see cref="RecoverLeftover"/>). It never writes the file while a Warcraft III or its crash dialog is open: it waits for them to
/// be gone for a limit, and then leaves the copy in place and says where it is and how to put it back.
/// </summary>
public sealed class Preferences
{
    /// <summary>The name of the settings file, in the game's documents folder.</summary>
    public const string FileName = "War3Preferences.txt";

    private const string KeptName = "War3Preferences.kept";
    private const string InfoName = "War3Preferences.kept.info";

    private readonly string path;
    private readonly string keptPath;
    private readonly string infoPath;
    private readonly Func<IReadOnlyList<string>> openNow;
    private readonly Action<string> say;
    private readonly TimeSpan limit;
    private readonly TimeSpan poll;
    private readonly object gate = new();
    private State state;
    private byte[]? before;
    private PreferencesReport? report;
    private int interrupted;

    private enum State
    {
        Idle,
        Kept,
        Done,
    }

    /// <summary>Makes the keeper of one folder's settings file.</summary>
    /// <param name="documents">The game's documents folder, <c>Documents\Warcraft III</c>.</param>
    /// <param name="keepIn">Where the copy is kept: a folder of the runner's own.</param>
    /// <param name="openNow">What of the game is open now: its process and its crash dialog, each as a line; empty when none is. Faked in tests.</param>
    /// <param name="say">Where it says what it does; null for nowhere.</param>
    /// <param name="limit">How long to wait for them to be gone before the file is written (default 60 s).</param>
    /// <param name="poll">How often to look while waiting (default 0.5 s).</param>
    public Preferences(string documents, string keepIn, Func<IReadOnlyList<string>> openNow, Action<string>? say = null, TimeSpan? limit = null, TimeSpan? poll = null)
    {
        path = Path.Combine(documents, FileName);
        keptPath = Path.Combine(keepIn, KeptName);
        infoPath = Path.Combine(keepIn, InfoName);
        this.openNow = openNow;
        this.say = say ?? (_ => { });
        this.limit = limit ?? TimeSpan.FromSeconds(60);
        this.poll = poll ?? TimeSpan.FromMilliseconds(500);
    }

    /// <summary>The settings file.</summary>
    public string SettingsPath => path;

    /// <summary>The kept copy, while there is one.</summary>
    public string KeptPath => keptPath;

    /// <summary>The note beside the copy that says which file it is of; its presence is what a later run finds a copy by.</summary>
    public string InfoPath => infoPath;

    /// <summary>Ends the game and what it started; set by the run once the game is started. Called when the process is going down.</summary>
    public Action? EndGame { get; set; }

    /// <summary>Whether the run was cut off by Ctrl+C (<see cref="Interrupt"/>): the watch ends, and the file is put back on the way out.</summary>
    public bool Interrupted => Volatile.Read(ref interrupted) != 0;

    /// <summary>What of the game is open now: its process and its crash dialog, each as a line; empty when none is.</summary>
    public static IReadOnlyList<string> OpenNow()
    {
        var open = new List<string>();
        foreach (var name in new[] { GameRunner.ProcessName, GameJob.CrashDialog })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            open.Add($"{name} (process {process.Id})");
                        }
                    }
                    catch (Win32Exception)
                    {
                        // Windows does not say whether it has ended: it counts as open.
                        open.Add($"{name} (process {process.Id})");
                    }
                }
            }
        }

        return open;
    }

    /// <summary>
    /// Puts back the copy an earlier run left, when its runner was killed before it could: no game or crash dialog may be open,
    /// for as long as the limit allows.
    /// </summary>
    /// <returns>What it did, or null when there was no copy.</returns>
    /// <exception cref="InvalidOperationException">The copy could not be put back; it is kept, and the message says where and how to put it back.</exception>
    public PreferencesReport? RecoverLeftover()
    {
        lock (gate)
        {
            if (!File.Exists(infoPath))
            {
                return null;
            }

            string target;
            bool present;
            try
            {
                var info = File.ReadAllLines(infoPath);
                target = info.Length > 0 && info[0].Length > 0 ? info[0] : path;
                present = info.Length > 1 && info[1] == "present";
            }
            catch (IOException problem)
            {
                throw new InvalidOperationException($"an earlier run left a note at {infoPath} that cannot be read ({problem.Message}); the run was not started", problem);
            }

            var intro = $"an earlier run of this runner did not put {target} back (it was cut off, or the runner was ended)";
            say(intro + ": putting it back first");
            if (present && !File.Exists(keptPath))
            {
                File.Delete(infoPath);
                var gone = new PreferencesReport(PreferencesOutcome.NotKept, Array.Empty<string>(), $"{intro}, but its copy {keptPath} is gone: nothing to put back");
                say(gone.Message);
                return gone;
            }

            var bytes = present ? File.ReadAllBytes(keptPath) : null;
            var settled = Settle(target, bytes);
            if (!settled.Ok)
            {
                throw new InvalidOperationException($"{intro}, and it still cannot be put back; the run was not started. {settled.Message}");
            }

            var told = settled with { Message = $"{intro}: {settled.Message}" };
            say(told.Message);
            return told;
        }
    }

    /// <summary>Keeps an exact byte copy of the settings file, or notes that there is none.</summary>
    /// <exception cref="InvalidOperationException">A copy is kept already, or the file cannot be read or the copy cannot be written.</exception>
    public void Keep()
    {
        lock (gate)
        {
            if (state != State.Idle)
            {
                throw new InvalidOperationException("the settings file is kept already");
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(keptPath)!);
                var bytes = File.Exists(path) ? File.ReadAllBytes(path) : null;
                if (bytes != null)
                {
                    File.WriteAllBytes(keptPath, bytes);
                    if (!File.ReadAllBytes(keptPath).AsSpan().SequenceEqual(bytes))
                    {
                        File.Delete(keptPath);
                        throw new InvalidOperationException($"the copy of {path} at {keptPath} is not the same as the file");
                    }
                }
                else if (File.Exists(keptPath))
                {
                    File.Delete(keptPath);
                }

                File.WriteAllText(
                    infoPath,
                    path + "\n" + (bytes != null ? "present" : "absent") + "\n" + DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture) + "\n",
                    new UTF8Encoding(false));
                before = bytes;
                state = State.Kept;
                say(bytes != null ? $"kept a copy of {path} ({bytes.Length} bytes) at {keptPath}" : $"{path} does not exist: nothing to keep");
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException($"cannot keep a copy of {path}: {problem.Message}", problem);
            }
        }
    }

    /// <summary>
    /// Puts the file back once nothing of the game is open, whatever the run did, and says what the game changed. It does so once:
    /// later calls give the same report. It never throws; a file that could not be put back is in the report, with the copy kept.
    /// </summary>
    public PreferencesReport Restore()
    {
        lock (gate)
        {
            if (state == State.Idle)
            {
                return new PreferencesReport(PreferencesOutcome.NotKept, Array.Empty<string>(), "nothing was kept");
            }

            if (state == State.Done)
            {
                return report!;
            }

            report = Settle(path, before);
            state = State.Done;
            say(report.Message);
            return report;
        }
    }

    /// <summary>
    /// Keeps the file, plays, and puts the file back whichever way the play ends: it returns, throws, or is cut off by Ctrl+C or
    /// the console's closing (<paramref name="hook"/>: those are caught for the length of the play). Ctrl+C asks the play to
    /// end itself (<see cref="Interrupted"/>); a second one, or the console closing, ends the game (<see cref="EndGame"/>) and puts
    /// the file back from the exit handler.
    /// </summary>
    /// <returns>What became of the file.</returns>
    /// <exception cref="InvalidOperationException">The file could not be kept, or the play threw and the file could not be put back; then the message holds both.</exception>
    public PreferencesReport Around(Action play, bool hook = true)
    {
        Keep();
        ConsoleCancelEventHandler cancel = (_, e) =>
        {
            if (Interrupt())
            {
                e.Cancel = true;
            }
        };
        EventHandler exit = (_, _) => Exiting();
        if (hook)
        {
            Console.CancelKeyPress += cancel;
            AppDomain.CurrentDomain.ProcessExit += exit;
        }

        PreferencesReport settled;
        try
        {
            play();
        }
        catch (Exception problem)
        {
            settled = Finish();
            if (settled.Ok)
            {
                throw;
            }

            throw new InvalidOperationException($"{problem.Message}; {settled.Message}", problem);
        }

        settled = Finish();
        return settled;

        PreferencesReport Finish()
        {
            if (hook)
            {
                Console.CancelKeyPress -= cancel;
                AppDomain.CurrentDomain.ProcessExit -= exit;
            }

            return Restore();
        }
    }

    /// <summary>Notes a Ctrl+C. The first asks the run to end itself and be put back in order; it is told to swallow the key.</summary>
    /// <returns>True for the first, false for a later one, which lets the process end.</returns>
    public bool Interrupt()
    {
        // Not under the gate: a restore that waits for the game holds it, and a second Ctrl+C must not wait for that.
        return Interlocked.Exchange(ref interrupted, 1) == 0;
    }

    /// <summary>The process is going down (a second Ctrl+C, the console closing): ends the game, then puts the file back, if the run has not.</summary>
    public void Exiting()
    {
        try
        {
            EndGame?.Invoke();
        }
        catch (Exception problem) when (problem is InvalidOperationException or ObjectDisposedException or Win32Exception)
        {
            // The game is ended with the process in any case; the file is put back when nothing of it is open.
        }

        var settled = Restore();
        if (!settled.Ok)
        {
            Console.Error.WriteLine("gamerun: " + settled.Message);
        }
    }

    /// <summary>What the game changed between the two states of the file, one line each; empty when they are the same byte for byte.</summary>
    /// <param name="before">The file's bytes before, or null when there was no file.</param>
    /// <param name="after">The file's bytes after, or null when there is none.</param>
    public static IReadOnlyList<string> Differences(byte[]? before, byte[]? after)
    {
        if (before != null && after != null && before.AsSpan().SequenceEqual(after))
        {
            return Array.Empty<string>();
        }

        if (before == null && after == null)
        {
            return Array.Empty<string>();
        }

        var added = LinesOf(after);
        var removed = new List<string>();
        foreach (var line in LinesOf(before))
        {
            if (!added.Remove(line))
            {
                removed.Add(line);
            }
        }

        var result = new List<string>();
        foreach (var line in removed)
        {
            var key = KeyOf(line);
            var at = key == null ? -1 : added.FindIndex(other => KeyOf(other) == key);
            if (at >= 0)
            {
                result.Add($"{line} -> {added[at]}");
                added.RemoveAt(at);
            }
            else
            {
                result.Add("removed: " + line);
            }
        }

        result.AddRange(added.Select(line => "added: " + line));
        if (result.Count == 0)
        {
            result.Add(after == null ? "the file is gone" : "the lines read the same; only their order, line endings or bytes differ");
        }

        return result;
    }

    // The lines of a file, without their line endings and without the empty one a closing line ending makes.
    private static List<string> LinesOf(byte[]? bytes)
    {
        if (bytes == null)
        {
            return new List<string>();
        }

        var lines = Encoding.UTF8.GetString(bytes).Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        if (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return lines;
    }

    // The name before the first = of a setting line; null for a line that is none.
    private static string? KeyOf(string line)
    {
        var at = line.IndexOf('=', StringComparison.Ordinal);
        return at > 0 ? line[..at] : null;
    }

    // Waits until nothing of the game is open, up to the limit; what is open then, empty when nothing.
    private IReadOnlyList<string> WaitUntilClosed()
    {
        var waited = Stopwatch.StartNew();
        var said = false;
        while (true)
        {
            var open = openNow();
            if (open.Count == 0 || waited.Elapsed >= limit)
            {
                return open;
            }

            if (!said)
            {
                say($"{string.Join(", ", open)} is open: waiting for it to close before the settings file is touched");
                said = true;
            }

            Thread.Sleep(poll);
        }
    }

    // Brings the file to the bytes it had (null: it had none), once nothing of the game is open, and reports it.
    private PreferencesReport Settle(string target, byte[]? bytes)
    {
        var kept = bytes != null ? keptPath : null;
        var open = WaitUntilClosed();
        if (open.Count > 0)
        {
            var how = kept != null
                ? $" Its copy from before the run is {kept}. Once nothing of Warcraft III is open, put it back with: {Command(kept, target)}"
                : " It did not exist before the run; what the game made is left as it is.";
            return new PreferencesReport(
                PreferencesOutcome.NotPutBack,
                Array.Empty<string>(),
                string.Create(CultureInfo.InvariantCulture, $"SETTINGS NOT PUT BACK: {string.Join(", ", open)} was still open after {limit.TotalSeconds:0.#} s, so {target} was not written.") + how);
        }

        try
        {
            var now = File.Exists(target) ? File.ReadAllBytes(target) : null;
            var changes = Differences(bytes, now);
            if (bytes == null)
            {
                Forget();
                return now == null
                    ? new PreferencesReport(PreferencesOutcome.Unchanged, changes, $"{target} did not exist before the run and does not now")
                    : new PreferencesReport(PreferencesOutcome.GameMadeFile, changes, $"{target} did not exist before the run; the game made it, and it is left in place");
            }

            if (changes.Count == 0)
            {
                Forget();
                return new PreferencesReport(PreferencesOutcome.Unchanged, changes, $"{target} is byte for byte as before the run: the game changed nothing");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, bytes);
            if (!File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes))
            {
                return new PreferencesReport(
                    PreferencesOutcome.NotPutBack,
                    changes,
                    $"SETTINGS NOT PUT BACK: {target} is not the same as the copy after it was written. The copy is {kept}. Put it back with: {Command(kept!, target)}");
            }

            Forget();
            return new PreferencesReport(PreferencesOutcome.PutBack, changes, $"{target} was changed while the game ran and is put back, byte for byte as before the run");
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return new PreferencesReport(
                PreferencesOutcome.NotPutBack,
                Array.Empty<string>(),
                kept != null
                    ? $"SETTINGS NOT PUT BACK: {problem.Message} The copy is {kept}. Put it back with: {Command(kept, target)}"
                    : $"SETTINGS NOT CHECKED: {problem.Message}");
        }
    }

    // The kept files go once the file is as it was.
    private void Forget()
    {
        File.Delete(keptPath);
        File.Delete(infoPath);
    }

    // A PowerShell command that puts a copy back and removes the runner's note of it, so a later run does not put it back again.
    private string Command(string kept, string target)
    {
        return $"Copy-Item -LiteralPath '{kept}' -Destination '{target}' -Force; Remove-Item -LiteralPath '{kept}', '{infoPath}'";
    }
}
