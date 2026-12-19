using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Moonwell.GameData;

namespace Moonwell.GameRun;

/// <summary>What to play and how: the map, its run's file, the game, and the rules of the watch.</summary>
public sealed record GameRunOptions
{
    /// <summary>The built map, a packed <c>.w3x</c>.</summary>
    public required string Map { get; init; }

    /// <summary>The run's file, relative to <c>CustomMapData</c>: the name the map gives <c>PreloadGenEnd</c>.</summary>
    public required string File { get; init; }

    /// <summary>The game's program file.</summary>
    public string Program { get; init; } = DefaultProgram;

    /// <summary>The game's documents folder, <c>Documents\Warcraft III</c>.</summary>
    public string Documents { get; init; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Warcraft III");

    /// <summary>The lines and times the run is watched by.</summary>
    public RunRules Rules { get; init; } = new RunRules();

    /// <summary>The starts of a line that makes the run fail: the step runner's errors and the cases' failures by default.</summary>
    public IReadOnlyList<string> FailWhen { get; init; } = new[] { "ERROR", "FAIL" };

    /// <summary>
    /// The starts of lines the run must write: it passes only if, for each, some line starts with it. None by default. A
    /// scenario fails itself by writing a line that starts with one of <see cref="FailWhen"/>; this fails a run whose lines
    /// show a failure only in numbers, or that never wrote the line it should.
    /// </summary>
    public IReadOnlyList<string> Expect { get; init; } = Array.Empty<string>();

    /// <summary>
    /// How long to wait for a game this runner did not start to end before giving up; nothing is ended. None by default: a
    /// run that waits starts its own game the moment a person quits theirs, and takes over their screen.
    /// </summary>
    public TimeSpan WaitForFree { get; init; } = TimeSpan.Zero;

    /// <summary>
    /// How long to wait for another run of this runner to end before giving up; none by default. Once it has, an open
    /// game is still waited for only as long as <see cref="WaitForFree"/> says.
    /// </summary>
    public TimeSpan WaitForTurn { get; init; } = TimeSpan.Zero;

    /// <summary>Where the runner says what it does, as it does it; null for nowhere.</summary>
    public Action<string>? Progress { get; init; }

    /// <summary>
    /// Whether the game plays on a hidden desktop of the runner's own (<see cref="HiddenDesktop"/>), off by default: it then
    /// neither shows on the screen nor takes or loses the focus to the windows there. Its picture cannot be taken there
    /// (game facts), and a crash dialog there cannot be seen or answered: the run fails with the crash.
    /// </summary>
    public bool Hidden { get; init; }

    /// <summary>
    /// The graphics mode to start the game in (<c>-hd</c>): 0 for classic or 2 for Reforged; null leaves it to the game's own
    /// setting. The game saves it to <c>War3Preferences.txt</c>, which is the person's own: a run with this, or with
    /// <see cref="Hidden"/>, keeps that file and puts it back (<see cref="Preferences"/>).
    /// </summary>
    public int? Hd { get; init; }

    /// <summary>
    /// The client size to give the game's window (<see cref="WindowSizing"/>), the size <c>BlzGetLocalClientWidth</c> and
    /// <c>BlzGetLocalClientHeight</c> report; null leaves the window as the game makes it. Set once the window exists and held, set again
    /// if the game changes it. The game saves its window's size to <c>War3Preferences.txt</c>, which a run with this keeps and puts back.
    /// </summary>
    public WindowSize? Window { get; init; }

    /// <summary>Whether the run keeps <c>War3Preferences.txt</c> and puts it back: when it changes it, with <see cref="Hd"/>, <see cref="Hidden"/> or <see cref="Window"/>.</summary>
    public bool KeepsPreferences => Hd != null || Hidden || Window != null;

    /// <summary>How long to wait for the game and its crash dialog to be gone before <c>War3Preferences.txt</c> is put back (60 s by default).</summary>
    public TimeSpan PutBackWithin { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>The folder the copy of <c>War3Preferences.txt</c> is kept in: the runner's own, beside its short copies of maps, not Documents.</summary>
    public string PreferencesKeptIn { get; init; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Moonwell", "runs");

    /// <summary>
    /// The lock file held around the keeping and putting back of <c>War3Preferences.txt</c>, the same for every project's runs
    /// (<see cref="PreferencesLock.DefaultPath"/>), so two runners never change it at once. A run waits for it as long as
    /// <see cref="WaitForTurn"/> says.
    /// </summary>
    public string PreferencesLockFile { get; init; } = PreferencesLock.DefaultPath;

    /// <summary>
    /// The stages to take a picture of the game's window at: when the run's file gets a line that starts with a stage's start, one
    /// picture is saved beside the run's file (<see cref="CaptureStage.PathFor"/>). None by default. Taken of the game's own window
    /// only; on a hidden desktop the game's picture is black inside its frame (game facts), which the run says; see <see cref="CaptureBy"/>.
    /// </summary>
    public IReadOnlyList<CaptureStage> Capture { get; init; } = Array.Empty<CaptureStage>();

    /// <summary>
    /// How the pictures of <see cref="Capture"/> are taken. <see cref="CaptureMethod.Auto"/> by default: on a hidden desktop the game's own
    /// screenshot key, as a picture of the window is black inside its frame there (game facts), otherwise a picture of the window.
    /// </summary>
    public CaptureMethod CaptureBy { get; init; } = CaptureMethod.Auto;

    /// <summary>Whether the pictures are taken by the game's own screenshot key: asked for, or automatic on a hidden desktop.</summary>
    public bool CapturesByKey => CaptureBy == CaptureMethod.Key || (CaptureBy == CaptureMethod.Auto && Hidden);

    /// <summary>How long to wait for the game's screenshot file after its key, for each picture (10 s by default).</summary>
    public TimeSpan CaptureWait { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Whether a run whose pictures show nothing (none saved, all black inside the window, or all one picture) still passes. Off by default:
    /// a run that asked for pictures and got none worth looking at fails.
    /// </summary>
    public bool AllowBlankCaptures { get; init; }

    /// <summary>Whether the launch tests play on a hidden desktop: only with MOONWELL_LAUNCH_HIDDEN=1.</summary>
    public static bool LaunchHidden => HiddenFrom(Environment.GetEnvironmentVariable("MOONWELL_LAUNCH_HIDDEN"));

    /// <summary>The game's program in the install Moonwell finds (MOONWELL_WAR3, else the usual folder).</summary>
    public static string DefaultProgram => Path.Combine(GameInstall.Places()[0], "_retail_", "x86_64", "Warcraft III.exe");

    /// <summary>Whether a value of MOONWELL_LAUNCH_HIDDEN asks for hidden runs: only "1" does.</summary>
    public static bool HiddenFrom(string? value)
    {
        return value == "1";
    }

    /// <summary>Why a launch test cannot play here, or null when it can: it plays only with MOONWELL_LAUNCH=1, on Windows, with the game installed.</summary>
    public static string? WhyNoLaunch()
    {
        if (Environment.GetEnvironmentVariable("MOONWELL_LAUNCH") != "1")
        {
            return "Starts the game: set MOONWELL_LAUNCH=1 to run it.";
        }

        if (!OperatingSystem.IsWindows())
        {
            return "The game runs on Windows only.";
        }

        return System.IO.File.Exists(DefaultProgram) ? null : $"No game at {DefaultProgram}; set {GameInstall.Variable} to the install's folder.";
    }

    /// <summary>
    /// Whether <see cref="Program"/> is a stand-in for the game in a test: the runner then refuses to start beside, and takes its turn by,
    /// a process of the stand-in's name and not of the game's, so it is not held up by a real game or run. Off by default; the program sets it
    /// only when MOONWELL_GAMERUN_STAND_IN=1.
    /// </summary>
    public bool StandInGame { get; init; }

    /// <summary>
    /// The name of the game's process: <see cref="GameRunner.ProcessName"/> whatever <see cref="Program"/> is, unless it is a stand-in
    /// (<see cref="StandInGame"/>), then its file's name. The runner refuses to start beside another process of that name.
    /// </summary>
    public string GameProcessName => StandInGame ? Path.GetFileNameWithoutExtension(Program) : GameRunner.ProcessName;

    /// <summary>The full path of the run's file.</summary>
    public string FilePath => Path.Combine(Documents, "CustomMapData", File);
}

/// <summary>How a run ended, what its file held, and what the runner saw on the way.</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="Lines">The run's lines, from a file written after the game's start; empty when none came.</param>
/// <param name="Failing">The lines that start with one of <see cref="GameRunOptions.FailWhen"/>.</param>
/// <param name="Detail">What the runner saw: when the file came, when the game started, how many keys were posted, how long it took.</param>
/// <param name="GameVersion">The game program's file version.</param>
/// <param name="MapOpened">Whether the game opened the map (it logged in and loaded it).</param>
/// <param name="ResumedAt">When the game was resumed (F10, then Escape), from its start; null when it was not.</param>
/// <param name="LinesAtResume">How many lines the file held when the game was resumed.</param>
/// <param name="ResumedEarly">Whether it was resumed after <see cref="RunRules.FocusStall"/>, as it had lost the focus before its start.</param>
/// <param name="FocusLostAt">When the game was seen to lose the focus before its start was seen (<see cref="RunWatch.FocusLostAt"/>).</param>
/// <param name="FocusBackAt">When it was seen with the focus again before that (<see cref="RunWatch.FocusBackAt"/>).</param>
/// <param name="Hidden">Whether the game played on a hidden desktop.</param>
/// <param name="Missing">The starts in <see cref="GameRunOptions.Expect"/> that no line starts with; empty by default.</param>
public sealed record GameRunResult(
    RunOutcome Outcome,
    IReadOnlyList<string> Lines,
    IReadOnlyList<string> Failing,
    string Detail,
    string? GameVersion,
    bool MapOpened = true,
    TimeSpan? ResumedAt = null,
    int LinesAtResume = 0,
    bool ResumedEarly = false,
    TimeSpan? FocusLostAt = null,
    TimeSpan? FocusBackAt = null,
    bool Hidden = false,
    IReadOnlyList<string>? Missing = null)
{
    /// <summary>The starts in <see cref="GameRunOptions.Expect"/> that no line starts with.</summary>
    public IReadOnlyList<string> Missing { get; init; } = Missing ?? Array.Empty<string>();

    /// <summary>The errors the map's own log (<c>CustomMapData\Moonwell\log.txt</c>) holds from this run, as it wrote them: the lines that start "Moonwell: " and say "failed". An error in the map class's constructor or start is in it though no run file came.</summary>
    public IReadOnlyList<string> LogErrors { get; init; } = Array.Empty<string>();

    /// <summary>The last line the game's own log (<c>Logs\War3Log.txt</c>) holds from this run that is a step of its start-up (<see cref="GameRunner.LastPhase"/>); null when the log holds none from this run (the game holds its log back while it runs, and a game that is ended may never have written it).</summary>
    public string? StartPhase { get; init; }

    /// <summary>What became of <c>War3Preferences.txt</c> when the run kept it; null when it did not.</summary>
    public PreferencesReport? Preferences { get; init; }

    /// <summary>What was asked of the game's window, what was set and what was read back at the end (<see cref="GameRunOptions.Window"/>); null when no size was asked for.</summary>
    public string? WindowNote { get; init; }

    /// <summary>The window's client size asked for and not held at the end (<see cref="GameRunOptions.Window"/>); null when none was asked for or it was held. The run fails: its numbers are for another size.</summary>
    public string? WindowMissed { get; init; }

    /// <summary>What became of each stage asked to be captured (<see cref="GameRunOptions.Capture"/>), in the order given; empty when none was asked.</summary>
    public IReadOnlyList<CaptureResult> Captures { get; init; } = Array.Empty<CaptureResult>();

    /// <summary>Whether a run whose pictures show nothing passes all the same (<see cref="GameRunOptions.AllowBlankCaptures"/>).</summary>
    public bool AllowBlankCaptures { get; init; }

    /// <summary>Why none of the pictures asked for is worth looking at (<see cref="CaptureReport.Nothing"/>); null when one is or none was asked for.</summary>
    public string? CapturesShowNothing => CaptureReport.Nothing(Captures);

    /// <summary>The lines to print for the pictures: one for each, and one that says plainly when they show nothing; empty when none was asked for.</summary>
    public IReadOnlyList<string> CaptureLines
    {
        get
        {
            var lines = Captures.Select(picture => picture.Note).ToList();
            if (CapturesShowNothing is { } nothing)
            {
                lines.Add($"THE PICTURES SHOW NOTHING: {nothing}");
            }

            return lines;
        }
    }

    /// <summary>What the run did to the settings file, as lines to print: a copy of an earlier run put back, and what the game changed in it; empty when nothing.</summary>
    public IReadOnlyList<string> PreferencesNotes { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Whether the run passed: it is over, no line fails, every expected start has a line, the game was not resumed, and the settings file
    /// the run kept is put back, and the pictures asked for show something (unless <see cref="AllowBlankCaptures"/>). What a map measures after a resume may be off, and the runner cannot tell whether it is, so such a run
    /// never passes.
    /// </summary>
    public bool Passed => Outcome == RunOutcome.Over && Failing.Count == 0 && Missing.Count == 0 && ResumedAt == null && WindowMissed == null && (CapturesShowNothing == null || AllowBlankCaptures) && Preferences is not { Ok: false };

    /// <summary>The one line a person reads: PASS or FAIL, why, and the game's version.</summary>
    public string Verdict
    {
        get
        {
            var why = Outcome switch
            {
                RunOutcome.Over when Failing.Count == 0 && Missing.Count == 0 => $"the run is over; {Lines.Count} line(s), none failing",
                RunOutcome.Over when Failing.Count == 0 => $"the run is over; {Lines.Count} line(s), none failing, but no line starts with: {string.Join("; ", Missing)}",
                RunOutcome.Over when Missing.Count == 0 => $"the run is over; {Failing.Count} of {Lines.Count} line(s) failing",
                RunOutcome.Over => $"the run is over; {Failing.Count} of {Lines.Count} line(s) failing, and no line starts with: {string.Join("; ", Missing)}",
                RunOutcome.NoFile when MapOpened && LogErrors.Count > 0 => $"the game loaded the map, but no run file came: the map's log names an error: {LogErrors[0]}{(LogErrors.Count > 1 ? $" (and {LogErrors.Count - 1} more in Documents\\Warcraft III\\CustomMapData\\Moonwell\\log.txt)" : "")}",
                RunOutcome.NoFile when MapOpened => "the game loaded the map, but no run file came, and the map's log names no error: the map wrote none before an error the log could not hold (a Lua error in the script's top level or before the runtime started), or the game never got past its loading screen",
                RunOutcome.NoFile => NeverOpened(),
                RunOutcome.StuckLoading => "the run's file kept its loading line, also after the game was resumed: the game did not get past its loading screen, or the map wrote nothing after it",
                RunOutcome.Stalled => "the run's file stopped changing, also after the game was resumed: no game time passes, or the map waits for something (a step waits for Esc?)",
                RunOutcome.TimedOut => "the time limit was over before the run was",
                RunOutcome.GameEnded => "the game ended before the run was over (a crash? see Documents\\Warcraft III\\Errors)",
                RunOutcome.AnotherGame => "another Warcraft III ran during this run, so this run tells nothing; it was not ended: run again when no other program starts the game",
                RunOutcome.Crashed when Hidden => $"the game crashed: its crash dialog ({GameJob.CrashDialog}) opened on the hidden desktop, where nobody can see or answer it, and was closed with the game; its report is in Documents\\Warcraft III\\Errors",
                RunOutcome.Crashed => $"the game crashed: its crash dialog ({GameJob.CrashDialog}) opened and was closed with the game; its report is in Documents\\Warcraft III\\Errors",
                _ => "not run",
            };
            var quiet = ResumedEarly ? "--focus-stall, or 0 to turn it off," : "--stall";
            var resumed = ResumedAt is { } at
                ? string.Create(CultureInfo.InvariantCulture, $"; RESUMED: the file had stopped changing, so F10 and Escape were pressed {at.TotalSeconds:0.0} s in, after line {LinesAtResume}, and readings after that may be off: run it again (with a longer {quiet} if the map is quiet that long){LostFocus}")
                : "";
            var settings = Preferences is { Ok: false } kept ? "; " + kept.Message : "";
            var size = WindowMissed != null ? "; WINDOW SIZE NOT REACHED: " + WindowMissed : "";
            var pictures = CapturesShowNothing is { } nothing ? $"; PICTURES SHOW NOTHING{(AllowBlankCaptures ? " (allowed)" : "")}: {nothing}" : "";
            return $"{(Passed ? "PASS" : "FAIL")}: {why}{resumed}{size}{pictures}{settings}; game {GameVersion ?? "?"}";
        }
    }

    // The verdict of a run whose map never opened: what the game's log shows of its start-up, and a login only when the log does not show one.
    private string NeverOpened()
    {
        var step = StartPhase == null
            ? "the game's log holds no line from this run, so the start-up step it got to is not known"
            : $"the last start-up step in the game's log is \"{StartPhase}\", the last line it wrote that names a step, not proof of where it stopped";
        return "the game never opened the map: is the Battle.net app running and logged in? (started from a sandboxed shell the game may never log in: start the run from PowerShell or a normal terminal); " + step + " (the log may name no login error either way)";
    }

    // What the verdict of a resumed run says of the focus: what was seen and what it can do, never that it did.
    private string LostFocus
    {
        get
        {
            if (FocusLostAt is not { } lost)
            {
                return "";
            }

            var seen = string.Create(CultureInfo.InvariantCulture, $". Before its start was seen, the game lost the focus ({lost.TotalSeconds:0.0} s in)");
            return FocusBackAt is { } back
                ? seen + string.Create(CultureInfo.InvariantCulture, $" and had it again ({back.TotalSeconds:0.0} s in). Losing it before the start can start the game paused; what happens when it comes back is not known")
                : seen + ". Losing it before the start can start the game paused";
        }
    }
}

/// <summary>
/// Plays a built map in the game with nobody at the keyboard. It takes the machine's turn and starts nothing while another
/// Warcraft III runs (two games at once do not both report), unless it is asked to wait for it to end. It starts the game
/// on the map in a job of its own, posts space from the moment the game opens the map until the run's file shows the game
/// started (no file yet, or only the loading line), resumes a game whose file stops changing once (such a run never
/// passes), and ends the game and what it started as soon as the file holds the over line, the game ends, its crash dialog
/// opens, another game starts, or a limit is over. Asked to, it plays the game on a hidden desktop of its own.
/// </summary>
public static class GameRunner
{
    /// <summary>The longest full path of a map the game loads with <c>-loadfile</c> (game facts, 3.0.1.24371, 11-08; the CLI's own LongestMapPath).</summary>
    public const int LongestMapPath = 173;

    /// <summary>The name of the game's process.</summary>
    public const string ProcessName = "Warcraft III";

    // Runs of this runner on one machine take turns.
    private const string Turn = "Local\\Moonwell.GameRun";

    /// <summary>Plays the map and gives how the run ended.</summary>
    /// <exception cref="InvalidOperationException">The game or the map is not there, another game did not end in time, or Windows refused to start the game.</exception>
    public static GameRunResult Run(GameRunOptions options)
    {
        if (options.Hd is { } hd && hd is not (0 or 2))
        {
            throw new InvalidOperationException($"-hd {hd} is not a graphics mode: 0 is classic and 2 is Reforged, which reads the Definitive Edition art");
        }

        if (!System.IO.File.Exists(options.Program))
        {
            throw new InvalidOperationException($"the game is not at {options.Program}");
        }

        var map = Path.GetFullPath(options.Map);
        if (!System.IO.File.Exists(map))
        {
            throw new InvalidOperationException($"the map is not built: {map}");
        }

        var say = options.Progress ?? (_ => { });
        var game = options.GameProcessName;
        using var turn = new Mutex(false, string.Equals(game, ProcessName, StringComparison.OrdinalIgnoreCase) ? Turn : Turn + "." + game);
        try
        {
            if (!turn.WaitOne(options.WaitForTurn))
            {
                throw new InvalidOperationException($"another run of this runner plays{AfterWaiting(options.WaitForTurn)}; it was not ended. Run again when it has ended.");
            }
        }
        catch (AbandonedMutexException)
        {
            // A run that ended without letting go: the turn is this one's now.
        }

        try
        {
            WaitUntilFree(game, options.WaitForFree, say);
            using var settingsLock = PreferencesLock.Acquire(options.PreferencesLockFile, options.WaitForTurn, "Moonwell.GameRun " + Path.GetFileName(map), say);
            var preferences = new Preferences(options.Documents, options.PreferencesKeptIn, () => Preferences.OpenNow(game), say, options.PutBackWithin);
            var notes = new List<string>();
            if (preferences.RecoverLeftover() is { } recovered)
            {
                notes.AddRange(recovered.Lines);
            }

            GameRunResult? played = null;
            void PlayIt()
            {
                var copy = map.Length > LongestMapPath ? ShortCopy(map) : null;
                try
                {
                    played = Play(options, copy ?? map, say, options.KeepsPreferences ? preferences : null);
                }
                finally
                {
                    if (copy != null)
                    {
                        System.IO.File.Delete(copy);
                    }
                }
            }

            PreferencesReport? report = null;
            if (options.KeepsPreferences)
            {
                report = preferences.Around(PlayIt);
                notes.AddRange(report.Lines);
            }
            else
            {
                PlayIt();
            }

            return played! with { Preferences = report, PreferencesNotes = notes };
        }
        finally
        {
            turn.ReleaseMutex();
        }
    }

    /// <summary>
    /// Puts back the settings file's copy a run left (a run that ran out of its wait, or was killed) without starting a game: it takes the
    /// settings lock, waits as long as <see cref="GameRunOptions.PutBackWithin"/> says for the game and its crash dialog to close, and writes
    /// the file only if it differs from the copy in the lines a game changes alone, as the next run's start does.
    /// </summary>
    /// <param name="options">Where the file and its copy are (<see cref="GameRunOptions.Documents"/>, <see cref="GameRunOptions.PreferencesKeptIn"/>, <see cref="GameRunOptions.PreferencesLockFile"/>) and the wait; the map and run file are not read.</param>
    /// <param name="openNow">What of the game is open now; the real processes by default. Faked in tests.</param>
    /// <returns>What it did, or null when no copy is kept.</returns>
    /// <exception cref="InvalidOperationException">The settings lock is held by another run for the whole wait, or a note of the copy cannot be read.</exception>
    public static PreferencesReport? PutBack(GameRunOptions options, Func<IReadOnlyList<string>>? openNow = null)
    {
        var say = options.Progress ?? (_ => { });
        using var settingsLock = PreferencesLock.Acquire(options.PreferencesLockFile, options.PutBackWithin, "Moonwell.GameRun --put-back", say);
        var game = options.GameProcessName;
        var preferences = new Preferences(options.Documents, options.PreferencesKeptIn, openNow ?? (() => Preferences.OpenNow(game)), say, options.PutBackWithin);
        return preferences.PutBackKept();
    }

    /// <summary>The errors among the lines of the map's own log: those that start "Moonwell: " and say " failed", as <c>Errors</c> writes them.</summary>
    public static IReadOnlyList<string> LogErrorLines(IReadOnlyList<string> logLines)
    {
        return logLines.Where(line => line.StartsWith("Moonwell: ", StringComparison.Ordinal) && line.Contains(" failed", StringComparison.Ordinal)).ToList();
    }

    /// <summary>The lines that start with one of the starts.</summary>
    public static IReadOnlyList<string> FailingLines(IReadOnlyList<string> lines, IReadOnlyList<string> starts)
    {
        return lines.Where(line => starts.Any(start => line.StartsWith(start, StringComparison.Ordinal))).ToList();
    }

    /// <summary>
    /// The last line of the game's log that names a step of its start-up: a line of the graphics card's report (<c>prism:</c>) and an
    /// <c>Opening map</c> or <c>Opening mod</c> of a map other than the run's own (the game lists every map in its folders as it starts)
    /// say nothing of how far the start got and are left out.
    /// </summary>
    /// <param name="log">The lines of the game's log from this run; null when it holds none.</param>
    /// <param name="map">The map the game was started on, whose own <c>Opening map</c> line is a step; null for none.</param>
    /// <returns>The line without its blanks, cut at 160 characters; null when no line is a step.</returns>
    public static string? LastPhase(IReadOnlyList<string>? log, string? map = null)
    {
        var mine = map?.Replace('\\', '/');
        var last = log?.Select(line => line.Trim()).LastOrDefault(line => line.Length > 0 && !line.Contains(" prism: ", StringComparison.Ordinal) && !IsOtherMap(line, mine));
        return last == null ? null : last.Length > 160 ? last[..160] + "..." : last;
    }

    private static bool IsOtherMap(string line, string? map)
    {
        foreach (var marker in new[] { "Opening map - ", "Opening mod - " })
        {
            var at = line.IndexOf(marker, StringComparison.Ordinal);
            if (at >= 0)
            {
                return !string.Equals(line[(at + marker.Length)..].Trim().Replace('\\', '/'), map, StringComparison.OrdinalIgnoreCase);
            }
        }

        return false;
    }

    /// <summary>The starts that no line starts with, in the order given.</summary>
    public static IReadOnlyList<string> MissingStarts(IReadOnlyList<string> lines, IReadOnlyList<string> expected)
    {
        return expected.Where(start => !lines.Any(line => line.StartsWith(start, StringComparison.Ordinal))).ToList();
    }

    /// <summary>
    /// The focus before the start was seen, for the detail line: the first 8 readings that differ from the one before, then
    /// how many more. On a hidden desktop the game cannot have the focus of the screen's desktop, where it is read, so
    /// only whether it was ever seen there is said, with the readings if it was.
    /// </summary>
    public static string FocusText(IReadOnlyList<FocusChange> changes, bool hidden = false)
    {
        const int Shown = 8;
        if (changes.Count == 0)
        {
            return "focus before the start not read";
        }

        var text = string.Join(", ", changes.Take(Shown).Select(change => string.Create(
            CultureInfo.InvariantCulture,
            $"{(change.Focus switch { GameFocus.Game => "the game", GameFocus.Another => "another window", _ => "not known" })} at {change.At.TotalSeconds:0.0} s")));
        var more = changes.Count > Shown ? $", and {changes.Count - Shown} more change(s)" : "";
        if (hidden)
        {
            return changes.Any(change => change.Focus == GameFocus.Game)
                ? "played on a hidden desktop, yet the game was seen with the focus on the screen's desktop before its start: " + text + more
                : "played on a hidden desktop: the game never had the focus on the screen's desktop before its start, so it could not lose it to a window there";
        }

        return "focus before the start was seen: " + text + more;
    }

    /// <summary>What the game is started with: the map to load, no pause, a window, and <c>-hd</c> when a graphics mode is asked for.</summary>
    public static string LaunchArguments(string map, int? hd)
    {
        return $"-launch -nowfpause -windowmode windowedfullscreen{(hd is { } mode ? $" -hd {mode.ToString(CultureInfo.InvariantCulture)}" : "")} -loadfile \"{map}\"";
    }

    private static GameRunResult Play(GameRunOptions options, string map, Action<string> say, Preferences? preferences)
    {

        var watch = new RunWatch(options.Rules);
        var path = options.FilePath;
        var version = FileVersionInfo.GetVersionInfo(options.Program).FileVersion;
        var started = DateTime.UtcNow;
        var clock = Stopwatch.StartNew();
        var desktop = options.Hidden ? HiddenDesktop.Create() : null;
        var captures = new List<CaptureResult>();
        WindowSizing? sizing = null;
        say($"starting the game on {map}{(options.Hd is { } mode ? $", with -hd {mode}" : "")}{(desktop != null ? ", on a hidden desktop" : "")}{(options.Capture.Count > 0 ? (options.CapturesByKey ? ", pictures by the game's own screenshot key" : ", pictures of the window") : "")}{(options.Window is { } size ? $", the window's client set to {size}" : "")}; the run's file is {path}");
        try
        {
            sizing = Watch(options, map, say, watch, path, started, clock, desktop, preferences, captures);
        }
        finally
        {
            desktop?.Dispose();
        }

        // The game and all in its job have ended: nothing should hold the desktop any more.
        var desktopLeft = desktop != null && !desktop.WaitGone(TimeSpan.FromSeconds(5));
        var lines = watch.Lines;
        var warLog = RunFile.ReadIfWrittenSince(Path.Combine(options.Documents, "Logs", "War3Log.txt"), started);
        var detail = string.Join(
            "; ",
            new[]
            {
                $"map opened {Seconds(watch.MapOpenedAt)}",
                $"file {Seconds(watch.FileAt)}",
                $"game started {Seconds(watch.StartedAt)}",
                $"{watch.Spaces} space(s) posted",
                watch.ResumedAt.HasValue ? $"resumed once, {Seconds(watch.ResumedAt)}" : "not resumed",
                FocusText(watch.FocusBeforeStart, desktop != null),
                desktop == null ? null : desktopLeft ? "the hidden desktop was still there 5 s after the run's job had ended (a program outside it may use it)" : "the hidden desktop is gone",
                $"run took {clock.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s",
            }.OfType<string>());
        return new GameRunResult(watch.Outcome, lines, FailingLines(lines, options.FailWhen), detail, version, watch.MapOpenedAt.HasValue, watch.ResumedAt, watch.LinesAtResume, watch.ResumedEarly, watch.FocusLostAt, watch.FocusBackAt, desktop != null, MissingStarts(lines, options.Expect)) { StartPhase = LastPhase(warLog, map), LogErrors = LogErrorLines(RunFile.ReadIfWrittenSince(Path.Combine(options.Documents, "CustomMapData", "Moonwell", "log.txt"), started) ?? Array.Empty<string>()), Captures = FinishCaptures(options, captures), WindowNote = sizing?.Note, WindowMissed = sizing is { Held: false } ? sizing.Note : null, AllowBlankCaptures = options.AllowBlankCaptures };
    }

    // The turns of one run, from the game's start until it is to be ended; the job ends it and all it started on the way out.
    private static WindowSizing? Watch(GameRunOptions options, string map, Action<string> say, RunWatch watch, string path, DateTime started, Stopwatch clock, HiddenDesktop? desktop, Preferences? preferences, List<CaptureResult> captures)
    {
        using (var game = GameJob.Start(options.Program, LaunchArguments(map, options.Hd), desktop))
        {
            if (preferences != null)
            {
                preferences.EndGame = game.Stop;
            }

            var lastOtherLook = TimeSpan.Zero;
            var others = new OtherGameCheck(game.ProcessId, started);
            var screenshots = options.Capture.Count > 0 && options.CapturesByKey
                ? new ScreenshotCapture(options.Documents, () => game.PostKey(GameKey.Snapshot), options.CaptureWait, () => game.HasExited)
                : null;
            var sizing = options.Window is { } wanted ? new WindowSizing(wanted, game.ReadWindow, game.SetWindowOuter, line => say("window: " + line)) : null;
            while (true)
            {
                if (preferences?.Interrupted == true)
                {
                    say("cut off by Ctrl+C: ending the game and putting the settings file back");
                    throw new OperationCanceledException("the run was cut off by Ctrl+C");
                }

                var elapsed = clock.Elapsed;
                sizing?.Look(elapsed);

                // Read before the file: a focus read after it may be from after the start the file does not show yet.
                var focus = game.Focus;
                var action = watch.Look(elapsed, RunFile.ReadIfWrittenSince(path, started), !game.HasExited, watch.MapOpenedAt.HasValue || HeldOpen(map), focus);
                if (watch.Changed)
                {
                    say($"{elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s: the file holds {watch.Lines.Count} line(s), the last \"{watch.Lines.LastOrDefault()}\"");
                }

                TakePictures(options, game, screenshots, watch.Lines, captures, say);
                if (action == RunAction.Stop)
                {
                    // A crashed game ends by itself and leaves its crash dialog open, in the job; it is given 2 s to show.
                    if (watch.Outcome == RunOutcome.GameEnded && CrashDialogWithin(game, TimeSpan.FromSeconds(2)))
                    {
                        say("the game ended, and its crash dialog is open: it crashed");
                        watch.SeeCrash();
                    }

                    break;
                }

                if (action == RunAction.PostSpace)
                {
                    game.PostKey(GameKey.Space);
                }
                else if (action == RunAction.Resume)
                {
                    var limit = watch.ResumedEarly ? options.Rules.FocusStall : options.Rules.Stall;
                    say(string.Create(CultureInfo.InvariantCulture, $"the run's file has not changed for {limit.TotalSeconds:0.#} s{(watch.ResumedEarly ? " (--focus-stall: the game was seen to lose the focus before its start)" : "")}: resuming the game (F10, then Escape)"));
                    game.PostKey(GameKey.F10);
                    Thread.Sleep(1000);
                    game.PostKey(GameKey.Escape);
                }

                if (elapsed - lastOtherLook >= TimeSpan.FromSeconds(2))
                {
                    lastOtherLook = elapsed;
                    if (game.CrashDialogOpen)
                    {
                        say("the game's crash dialog is open: it crashed");
                        watch.SeeCrash();
                        break;
                    }

                    var other = LookForOtherGame(game, others, options.GameProcessName);
                    foreach (var note in other.Notes)
                    {
                        say(note);
                    }

                    if (other.Another)
                    {
                        say("another Warcraft III runs: this run tells nothing, and the other game is left running");
                        watch.End(RunOutcome.AnotherGame);
                        break;
                    }
                }

                Thread.Sleep(250);
            }

            screenshots?.CleanUp();
            sizing?.Finish(clock.Elapsed);
            return sizing;
        }
    }

    // Takes the picture of each stage whose line has come and has none yet.
    private static void TakePictures(GameRunOptions options, GameJob game, ScreenshotCapture? screenshots, IReadOnlyList<string> lines, List<CaptureResult> captures, Action<string> say)
    {
        foreach (var stage in options.Capture)
        {
            if (captures.Exists(done => done.Stage == stage) || !lines.Any(line => line.StartsWith(stage.Start, StringComparison.Ordinal)))
            {
                continue;
            }

            var result = CaptureReport.Judge(screenshots != null ? screenshots.Take(stage, options.FilePath) : Picture(options, game, stage), captures);
            say(result.Note);
            captures.Add(result);
        }
    }

    // The picture of one stage, saved beside the run's file; why none was saved, when none was.
    private static CaptureResult Picture(GameRunOptions options, GameJob game, CaptureStage stage)
    {
        var frame = game.Snapshot();
        if (frame == null)
        {
            return new CaptureResult(stage, null, $"capture \"{stage.Start}\": no picture, the game has no window to draw (or Windows would not draw it)");
        }

        try
        {
            var path = stage.PathFor(options.FilePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var png = PngWriter.Encode(frame);
            System.IO.File.WriteAllBytes(path, png);
            var client = frame.Client is { } area ? $", its client area {area.Width}x{area.Height}" : "";
            return new CaptureResult(stage, path, $"capture \"{stage.Start}\": saved {path} ({frame.Width}x{frame.Height} png{client}, {png.Length} bytes) of the window")
            {
                Bytes = png.Length,
                Width = frame.Width,
                Height = frame.Height,
                Blank = frame.IsClientBlack,
                Fingerprint = frame.ClientHash,
            };
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return new CaptureResult(stage, null, $"capture \"{stage.Start}\": the picture was not saved: {problem.Message}");
        }
    }

    // The result of every stage asked for, in the order given; a stage whose line never came says so.
    private static IReadOnlyList<CaptureResult> FinishCaptures(GameRunOptions options, List<CaptureResult> taken)
    {
        return options.Capture
            .Select(stage => taken.Find(done => done.Stage == stage) ?? new CaptureResult(stage, null, $"capture \"{stage.Start}\": no picture, no line of the run started with it"))
            .ToList();
    }

    // Whether another process holds the file open: the game holds the map from the moment it opens it (once it has logged in).
    private static bool HeldOpen(string path)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
    }

    private static string Seconds(TimeSpan? at)
    {
        return at is { } value ? "after " + value.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s" : "never";
    }

    // Whether the game's crash dialog is open in its job, or opens within the time.
    private static bool CrashDialogWithin(GameJob game, TimeSpan limit)
    {
        var waited = Stopwatch.StartNew();
        while (!game.CrashDialogOpen)
        {
            if (waited.Elapsed >= limit)
            {
                return false;
            }

            Thread.Sleep(100);
        }

        return true;
    }

    // What the processes of the game's name are now. They are read before the job's list: a process the job gains between the two is then in the list.
    private static OtherGameLook LookForOtherGame(GameJob game, OtherGameCheck check, string name)
    {
        var seen = OtherGameCheck.ReadNamed(name);
        return check.Look(seen, game.ProcessIds);
    }

    // Waits until no Warcraft III runs, saying so once; a game this runner did not start is never ended.
    private static void WaitUntilFree(string name, TimeSpan limit, Action<string> say)
    {
        var waited = Stopwatch.StartNew();
        var said = false;
        while (AnyGameRuns(name))
        {
            if (waited.Elapsed >= limit)
            {
                throw new InvalidOperationException($"a Warcraft III this runner did not start runs{AfterWaiting(limit)}; it was not ended. Run again when it has ended.");
            }

            if (!said)
            {
                say("a Warcraft III runs: waiting for it to end (two games at once do not both report)");
                said = true;
            }

            Thread.Sleep(2000);
        }
    }

    // A game that has exited may still be listed for a moment, so it is not counted; one Windows does not say it of, is.
    private static bool AnyGameRuns(string name)
    {
        var any = false;
        foreach (var game in Process.GetProcessesByName(name))
        {
            using (game)
            {
                try
                {
                    any |= !game.HasExited;
                }
                catch (Win32Exception)
                {
                    any = true;
                }
            }
        }

        return any;
    }

    private static string AfterWaiting(TimeSpan limit)
    {
        return limit > TimeSpan.Zero ? string.Create(CultureInfo.InvariantCulture, $" after {limit.TotalSeconds:0.#} s of waiting") : "";
    }

    // A copy of the map in a short folder of the runner's own, for a map whose path the game would never load.
    private static string ShortCopy(string map)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Moonwell", "runs");
        Directory.CreateDirectory(folder);
        var copy = Path.Combine(folder, Guid.NewGuid().ToString("N").Substring(0, 8) + ".w3x");
        if (copy.Length > LongestMapPath)
        {
            throw new InvalidOperationException($"the map's path is {map.Length} characters and the game never loads one over {LongestMapPath}; even a copy in {folder} would be {copy.Length}");
        }

        System.IO.File.Copy(map, copy);
        return copy;
    }
}
