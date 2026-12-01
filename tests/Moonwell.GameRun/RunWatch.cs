namespace Moonwell.GameRun;

/// <summary>What the runner does after a look at the game and its run's file.</summary>
public enum RunAction
{
    /// <summary>Nothing yet: look again on the next turn.</summary>
    Wait,

    /// <summary>Post the space bar to the game's window: the loading screen waits for a key ("Press any key to continue").</summary>
    PostSpace,

    /// <summary>Resume a game that may be paused, as a person does: F10 (the game's menu), then Escape. Asked once a run.</summary>
    Resume,

    /// <summary>The run is over, or will not be: end the game and give the outcome.</summary>
    Stop,
}

/// <summary>Which window had the focus (was the foreground window) when the runner looked.</summary>
public enum GameFocus
{
    /// <summary>Not known: there was no foreground window, or reading it failed.</summary>
    NotKnown,

    /// <summary>The game's own.</summary>
    Game,

    /// <summary>Another window; which one is not kept.</summary>
    Another,
}

/// <summary>A change of the focus, and when it was first seen, from the game's start.</summary>
public readonly record struct FocusChange(TimeSpan At, GameFocus Focus);

/// <summary>How a run ended.</summary>
public enum RunOutcome
{
    /// <summary>Not ended yet.</summary>
    None,

    /// <summary>The file holds the over line.</summary>
    Over,

    /// <summary>No file written after the game's start came within the load limit: see <see cref="RunWatch.MapOpenedAt"/> for whether the game loaded the map.</summary>
    NoFile,

    /// <summary>The file kept its loading line: the game did not get past the loading screen.</summary>
    StuckLoading,

    /// <summary>The file did not change for the stall time, even after the game was resumed: no game time passes, or the map waits for something.</summary>
    Stalled,

    /// <summary>The time limit was over before the over line came.</summary>
    TimedOut,

    /// <summary>The game ended by itself before the over line came.</summary>
    GameEnded,

    /// <summary>A game this run did not start ran during it: two games at once do not both report, so the run tells nothing.</summary>
    AnotherGame,

    /// <summary>The game's crash dialog opened before the over line came.</summary>
    Crashed,
}

/// <summary>The times and lines a run is watched by.</summary>
public sealed record RunRules
{
    /// <summary>The line a map may write in its file while it loads; space is posted while it is the file's last line.</summary>
    public const string DefaultLoadingLine = "-- loading";

    /// <summary>The line a map writes last, when its run is over (the step runner's).</summary>
    public const string DefaultOverLine = "-- run over";

    /// <summary>The line a map may write while it loads (a Moonwell map's components are added only once the loading screen is past, so it cannot); space is posted while it is the file's last line.</summary>
    public string LoadingLine { get; init; } = DefaultLoadingLine;

    /// <summary>The line that ends the run.</summary>
    public string OverLine { get; init; } = DefaultOverLine;

    /// <summary>How long the whole run may take from the game's start.</summary>
    public TimeSpan Limit { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// How long after the game's start the file may take to come: the game logs in to Battle.net (10 to 14 s, game facts)
    /// and loads the map first.
    /// </summary>
    public TimeSpan LoadLimit { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>How long the file may stay the same before the game is taken as paused; resumed once, then given up.</summary>
    public TimeSpan Stall { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How long the file may stay the same when the game was seen to lose the focus before it was seen to start, still
    /// without it, and the file last changed within <see cref="FocusStallWithin"/> of that; only when it is shorter than
    /// <see cref="Stall"/>, and zero turns it off. Losing the focus before the start can start the game paused (game
    /// facts, 3.0.1.24371), so such a run is resumed sooner; it still never passes. The file cannot tell a paused game
    /// from a map that is meant to write nothing from its start for that long: give such a map a longer time, or zero.
    /// </summary>
    public TimeSpan FocusStall { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long after the start was seen the file may have last changed for <see cref="FocusStall"/> to count: in the
    /// stalls with file times, the file last changed 0 to 0.3 s after it. 2 s leaves room for slow looks and a few lines
    /// written from zero-second timers; it is chosen, not a measured limit.
    /// </summary>
    public TimeSpan FocusStallWithin { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>How often space is posted while the loading screen waits.</summary>
    public TimeSpan SpaceEvery { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>How long after the game opened the map the first space is posted: the game opens it behind its door screen, a moment before the loading screen.</summary>
    public TimeSpan SpaceAfterOpen { get; init; } = TimeSpan.FromSeconds(2);
}

/// <summary>
/// The runner's watch of one run, with no game or clock of its own: each turn it is given the time since the game's start,
/// the run's lines (null while no file written since the start is there), whether the game still runs and whether it holds
/// the map open, and says what to do. The game opens the map once it has logged in (it holds the file open from then on),
/// and its loading screen then waits for a key: space is posted from the open until the file shows the game started.
/// </summary>
public sealed class RunWatch
{
    private readonly RunRules rules;
    private IReadOnlyList<string>? last;
    private TimeSpan changedAt;
    private TimeSpan? spacedAt;
    private TimeSpan? resumedAt;
    private readonly List<FocusChange> focusChanges = new();
    private GameFocus lastKnownFocus = GameFocus.NotKnown;

    /// <summary>A watch by the rules.</summary>
    public RunWatch(RunRules rules)
    {
        this.rules = rules;
    }

    /// <summary>How the run ended; <see cref="RunOutcome.None"/> until <see cref="Look"/> says <see cref="RunAction.Stop"/>.</summary>
    public RunOutcome Outcome { get; private set; }

    /// <summary>The run's lines last seen; empty while there is no file.</summary>
    public IReadOnlyList<string> Lines => last ?? Array.Empty<string>();

    /// <summary>When the game was first seen holding the map open, from the game's start; null while it has not been.</summary>
    public TimeSpan? MapOpenedAt { get; private set; }

    /// <summary>When the file was first seen, from the game's start; null while it has not been.</summary>
    public TimeSpan? FileAt { get; private set; }

    /// <summary>When the file first held more than its loading line (the game had started), from the game's start; null while it has not.</summary>
    public TimeSpan? StartedAt { get; private set; }

    /// <summary>Whether the last look found the file new or changed.</summary>
    public bool Changed { get; private set; }

    /// <summary>How many times space was posted.</summary>
    public int Spaces { get; private set; }

    /// <summary>When the game was resumed (F10, then Escape), from the game's start; null while it has not been.</summary>
    public TimeSpan? ResumedAt => resumedAt;

    /// <summary>How many lines the file held when the game was resumed; 0 while it has not been.</summary>
    public int LinesAtResume { get; private set; }

    /// <summary>Whether the game was resumed after <see cref="RunRules.FocusStall"/>, not <see cref="RunRules.Stall"/>.</summary>
    public bool ResumedEarly { get; private set; }

    /// <summary>
    /// What had the focus on each look before the one that found the game started (the file holds more than its loading
    /// line): the first reading and each change. The runner waits 250 ms between looks, so shorter changes can be missed,
    /// and a map that writes its first line late lets changes after the game's real start in.
    /// </summary>
    public IReadOnlyList<FocusChange> FocusBeforeStart => focusChanges;

    /// <summary>
    /// When the game was last seen to lose the focus before its start was seen: another window had it after the game did
    /// (looks that did not know in between do not matter). Null when it was not seen to, or never had the focus.
    /// </summary>
    public TimeSpan? FocusLostAt { get; private set; }

    /// <summary>When the game was seen with the focus again after <see cref="FocusLostAt"/>, before its start was seen; null when it was not.</summary>
    public TimeSpan? FocusBackAt { get; private set; }

    /// <summary>Looks at the game and its file, and says what to do.</summary>
    /// <param name="elapsed">The time since the game was started.</param>
    /// <param name="lines">The file's lines, or null when no file written since the start is there.</param>
    /// <param name="gameRuns">Whether the game's process still runs.</param>
    /// <param name="mapOpen">Whether the game holds the map open (it has opened it).</param>
    /// <param name="focus">What had the focus, read before the file.</param>
    public RunAction Look(TimeSpan elapsed, IReadOnlyList<string>? lines, bool gameRuns, bool mapOpen, GameFocus focus = GameFocus.NotKnown)
    {
        if (Outcome != RunOutcome.None)
        {
            return RunAction.Stop;
        }

        Changed = lines != null && (last == null || !last.SequenceEqual(lines));
        if (Changed)
        {
            FileAt ??= elapsed;
            last = lines;
            changedAt = elapsed;
        }

        if (mapOpen)
        {
            MapOpenedAt ??= elapsed;
        }

        var loading = last != null && last.Count > 0 && last[last.Count - 1] == rules.LoadingLine;
        if (last != null && !loading)
        {
            StartedAt ??= elapsed;
        }

        // Not on the look that finds the game started: what it read may have changed after the start.
        if (!StartedAt.HasValue)
        {
            SeeFocus(elapsed, focus);
        }

        if (last != null && last.Contains(rules.OverLine))
        {
            return Stop(RunOutcome.Over);
        }

        if (!gameRuns)
        {
            return Stop(RunOutcome.GameEnded);
        }

        if (elapsed >= rules.Limit)
        {
            return Stop(RunOutcome.TimedOut);
        }

        if (last == null)
        {
            if (elapsed >= rules.LoadLimit)
            {
                return Stop(RunOutcome.NoFile);
            }

            return MapOpenedAt is { } opened && elapsed - opened >= rules.SpaceAfterOpen ? Space(elapsed) : RunAction.Wait;
        }

        var early = !resumedAt.HasValue && MayStartPaused();
        if (elapsed - changedAt >= (early ? rules.FocusStall : rules.Stall) && (!resumedAt.HasValue || elapsed - resumedAt.Value >= rules.Stall))
        {
            if (!resumedAt.HasValue)
            {
                resumedAt = elapsed;
                ResumedEarly = early;
                LinesAtResume = last.Count;
                return RunAction.Resume;
            }

            return Stop(loading ? RunOutcome.StuckLoading : RunOutcome.Stalled);
        }

        return loading ? Space(elapsed) : RunAction.Wait;
    }

    /// <summary>Ends the watch with an outcome found outside it (another game ran).</summary>
    public void End(RunOutcome outcome)
    {
        if (Outcome == RunOutcome.None)
        {
            Outcome = outcome;
        }
    }

    /// <summary>
    /// The game's crash dialog was seen: a run not yet ended, or ended as the game ended, ended by a crash. A run that is
    /// over, or ended for another reason, keeps its outcome.
    /// </summary>
    public void SeeCrash()
    {
        if (Outcome is RunOutcome.None or RunOutcome.GameEnded)
        {
            Outcome = RunOutcome.Crashed;
        }
    }

    private void SeeFocus(TimeSpan elapsed, GameFocus focus)
    {
        if (focusChanges.Count == 0 || focusChanges[focusChanges.Count - 1].Focus != focus)
        {
            focusChanges.Add(new FocusChange(elapsed, focus));
        }

        if (focus == GameFocus.Another && lastKnownFocus == GameFocus.Game)
        {
            FocusLostAt = elapsed;
            FocusBackAt = null;
        }
        else if (focus == GameFocus.Game && lastKnownFocus == GameFocus.Another && FocusLostAt.HasValue)
        {
            FocusBackAt = elapsed;
        }

        if (focus != GameFocus.NotKnown)
        {
            lastKnownFocus = focus;
        }
    }

    // Whether the file stopped right after the start of a game that had lost the focus, and on the last look before the
    // start another window still had it. When the focus came back, or was not known then, the normal stall time counts:
    // what the game does then is not known.
    private bool MayStartPaused()
    {
        return rules.FocusStall > TimeSpan.Zero && rules.FocusStall < rules.Stall
            && StartedAt is { } started && changedAt - started <= rules.FocusStallWithin
            && FocusLostAt.HasValue && focusChanges[focusChanges.Count - 1].Focus == GameFocus.Another;
    }

    // Space, when the last was SpaceEvery ago or more.
    private RunAction Space(TimeSpan elapsed)
    {
        if (spacedAt.HasValue && elapsed - spacedAt.Value < rules.SpaceEvery)
        {
            return RunAction.Wait;
        }

        spacedAt = elapsed;
        Spaces++;
        return RunAction.PostSpace;
    }

    private RunAction Stop(RunOutcome outcome)
    {
        Outcome = outcome;
        return RunAction.Stop;
    }
}
