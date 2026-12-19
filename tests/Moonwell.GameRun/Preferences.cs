using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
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

    /// <summary>
    /// A copy an earlier, killed run left was not put back, as the file differs from it in more than the lines a run's game changes:
    /// the person edited it since. The file is left as it is and the copy is moved aside, not deleted; the run may start.
    /// </summary>
    LeftAsEdited,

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

    /// <summary>
    /// The settings a run's game is known to change in the file: the names of the lines <c>hd=</c> (it saves <c>-hd</c>) and
    /// <c>windowmode=</c> (a hidden game writes <c>windowmode=0</c>), and the window's geometry lines <c>windowwidth=</c>,
    /// <c>windowheight=</c>, <c>windowx=</c> and <c>windowy=</c>, and <c>gamespeed=</c> (seen 12-19: a hidden run changed <c>gamespeed=1</c> to <c>2</c> though the map set no speed) (the names are in the file, in its Video section, beside windowmode; whether a run
    /// with a sized window changes them was not seen when they were added, and the run says what it changed in "preferences:" lines). A leftover copy
    /// is put back over a file that differs from it in these lines alone; add a name here if a run is seen to change another.
    /// </summary>
    public static readonly IReadOnlyList<string> GameChangedSettings = new[] { "hd", "windowmode", "windowwidth", "windowheight", "windowx", "windowy", "gamespeed" };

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
    /// <param name="game">The name of the game's process; the game's own by default.</param>
    public static IReadOnlyList<string> OpenNow(string game = GameRunner.ProcessName)
    {
        var open = new List<string>();
        foreach (var name in new[] { game, GameJob.CrashDialog })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            open.Add($"{name} ({OtherGameCheck.Describe(process)})");
                        }
                    }
                    catch (Win32Exception)
                    {
                        // Windows does not say whether it has ended: it counts as open.
                        open.Add($"{name} ({OtherGameCheck.Describe(process)}; Windows does not say whether it has ended)");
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
        var told = PutBackKept();
        if (told is { Ok: false })
        {
            throw new InvalidOperationException($"the run was not started. {told.Message}");
        }

        return told;
    }

    /// <summary>
    /// Puts back the copy a run left, once nothing of the game is open (for as long as the limit allows), whether the run is over or
    /// was killed: the file is written only when it still differs from the copy in the lines a run's game changes alone, so what a
    /// person edited since is never written over. It does not throw for a file that stays held back; the report says so.
    /// </summary>
    /// <returns>What it did (<see cref="PreferencesReport.Ok"/> is false when the file was not put back), or null when there was no copy.</returns>
    public PreferencesReport? PutBackKept()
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
            say(intro + ": looking at whether it can be put back first");
            if (present && !File.Exists(keptPath))
            {
                File.Delete(infoPath);
                var gone = new PreferencesReport(PreferencesOutcome.NotKept, Array.Empty<string>(), $"{intro}, but its copy {keptPath} is gone: nothing to put back");
                say(gone.Message);
                return gone;
            }

            var bytes = present ? File.ReadAllBytes(keptPath) : null;
            var settled = Settle(target, bytes, guardEdits: true);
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
        var closing = new List<PosixSignalRegistration>();
        if (hook)
        {
            Console.CancelKeyPress += cancel;
            AppDomain.CurrentDomain.ProcessExit += exit;

            // The console's closing (its window, or its tab) is no Ctrl+C: CancelKeyPress does not see it, and Windows ends the process
            // within about 5 s of it without the exit handler running. .NET gives it as SIGHUP, and a logoff or shutdown as SIGTERM.
            foreach (var signal in new[] { PosixSignal.SIGHUP, PosixSignal.SIGTERM })
            {
                closing.Add(PosixSignalRegistration.Create(signal, _ => Exiting()));
            }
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
                closing.ForEach(registration => registration.Dispose());
                closing.Clear();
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

    // Brings the file to the bytes it had (null: it had none), once nothing of the game is open, and reports it. With guardEdits (a copy
    // an earlier run left) a file that differs in more than the lines the game changes is the person's edit: it stays, and the copy goes aside.
    private PreferencesReport Settle(string target, byte[]? bytes, bool guardEdits = false)
    {
        var kept = bytes != null ? keptPath : null;
        var onEntry = ReadOrNull(target);
        var open = WaitUntilClosed();
        if (open.Count > 0)
        {
            var how = kept != null
                ? $" Its copy from before the run is {kept}. Once nothing of Warcraft III is open, put it back without starting a game by running: {PutBackCommand} (it waits as long as --put-back-wait says, 60 s by default). Or by hand with: {Command(kept, target)}"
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

            var names = string.Join(", ", GameChangedSettings.Select(name => name + "="));
            if (guardEdits && now != null && OtherDifferences(bytes, now) is { Count: > 0 } edited)
            {
                var aside = MoveAside();
                return new PreferencesReport(
                    PreferencesOutcome.LeftAsEdited,
                    edited,
                    $"{target} differs from the copy in more than the lines a run's game changes ({names}), so it was edited since: it is left as it is, and nothing was put back. "
                    + $"The old copy is at {aside}; to go back to it: Copy-Item -LiteralPath '{aside}' -Destination '{target}' -Force");
            }

            // The file the run's own game left is written over; a file that changed in more than the game's lines while the wait went on is a
            // person's edit (or a program's), and is never written over.
            if (!guardEdits && onEntry != null && now != null && OtherDifferences(onEntry, now) is { Count: > 0 } changedMeanwhile)
            {
                var aside = MoveAside();
                return new PreferencesReport(
                    PreferencesOutcome.LeftAsEdited,
                    changedMeanwhile,
                    $"{target} was changed in more than the lines a run's game changes ({names}) after the run's game had ended, while the runner waited for the games to close, so it was edited since: it is left as it is, and nothing was put back. "
                    + $"The copy from before the run is at {aside}; to go back to it: Copy-Item -LiteralPath '{aside}' -Destination '{target}' -Force");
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

    private static byte[]? ReadOrNull(string file)
    {
        try
        {
            return File.Exists(file) ? File.ReadAllBytes(file) : null;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // The lines that differ between the copy and the file, other than the lines the game is known to change; empty when there are none.
    private static IReadOnlyList<string> OtherDifferences(byte[] kept, byte[] now)
    {
        var then = LinesOf(kept).Where(line => !IsGameLine(line)).ToList();
        var after = LinesOf(now).Where(line => !IsGameLine(line)).ToList();
        if (then.OrderBy(line => line, StringComparer.Ordinal).SequenceEqual(after.OrderBy(line => line, StringComparer.Ordinal)))
        {
            return Array.Empty<string>();
        }

        return Differences(Encoding.UTF8.GetBytes(string.Join("\n", then)), Encoding.UTF8.GetBytes(string.Join("\n", after)));
    }

    private static bool IsGameLine(string line)
    {
        return KeyOf(line) is { } key && GameChangedSettings.Contains(key.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    // Moves the copy to a dated name beside it and drops the note, so a later run finds nothing to put back; the copy is kept.
    private string MoveAside()
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var aside = keptPath + "." + stamp;
        for (var n = 2; File.Exists(aside); n++)
        {
            aside = keptPath + "." + stamp + "-" + n.ToString(CultureInfo.InvariantCulture);
        }

        File.Move(keptPath, aside);
        File.Delete(infoPath);
        return aside;
    }

    // The kept files go once the file is as it was.
    private void Forget()
    {
        File.Delete(keptPath);
        File.Delete(infoPath);
    }

    // The command that puts the kept copy back with the runner's own code, without starting a game.
    private string PutBackCommand => $"Moonwell.GameRun --put-back --kept-in '{Path.GetDirectoryName(keptPath)}'";

    // A PowerShell command that puts a copy back and removes the runner's note of it, so a later run does not put it back again.
    private string Command(string kept, string target)
    {
        return $"Copy-Item -LiteralPath '{kept}' -Destination '{target}' -Force; Remove-Item -LiteralPath '{kept}', '{infoPath}'";
    }
}
