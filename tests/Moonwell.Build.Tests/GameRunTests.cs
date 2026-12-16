using Moonwell.GameRun;
using Moonwell.Tool;
using Xunit;
using Xunit.Abstractions;

namespace Moonwell.Build.Tests
{
    /// <summary>A fact that starts the game: skipped unless MOONWELL_LAUNCH=1 and the game is installed (GameRunOptions.WhyNoLaunch).</summary>
    public sealed class LaunchFactAttribute : FactAttribute
    {
        /// <summary>Skips the fact, saying why, when it cannot play here.</summary>
        public LaunchFactAttribute()
        {
            if (GameRunOptions.WhyNoLaunch() is { } why)
            {
                Skip = why;
            }
        }
    }

    /// <summary>A fact that runs on Windows only: it makes a desktop or a job of Windows' own.</summary>
    public sealed class WindowsFactAttribute : FactAttribute
    {
        /// <summary>Skips the fact elsewhere.</summary>
        public WindowsFactAttribute()
        {
            if (!OperatingSystem.IsWindows())
            {
                Skip = "Windows only.";
            }
        }
    }

    /// <summary>The runner that plays a built map in the game with nobody at the keyboard: its file reading and its watch, and one run in the game.</summary>
    [Collection("Builds alone")]
    public sealed class GameRunTests : IDisposable
    {
        private static readonly RunRules Rules = new RunRules
        {
            Limit = TimeSpan.FromSeconds(300),
            LoadLimit = TimeSpan.FromSeconds(120),
            Stall = TimeSpan.FromSeconds(30),
            SpaceEvery = TimeSpan.FromSeconds(2),
        };

        private readonly ITestOutputHelper output;

        private readonly TestFolders folders;

        public GameRunTests(ITestOutputHelper output)
        {
            this.output = output;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        private static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);

        [Fact]
        public void the_file_gives_the_text_between_each_preload_line_and_its_close()
        {
            var text = "function PreloadFiles takes nothing returns nothing\r\n\r\n\tcall PreloadStart()\r\n" +
                "\tcall Preload( \"\")\r\nstarted\r\n//\" )\r\n" +
                "\tcall Preload( \"\")\r\nERROR in measure: x\r\n//\" )\r\n" +
                "\tcall PreloadEnd( 0.0 )\r\n\r\nendfunction\r\n";

            Assert.Equal(new[] { "started", "ERROR in measure: x" }, RunFile.Parse(text));
        }

        [Fact]
        public void a_file_written_before_the_game_started_is_an_earlier_runs()
        {
            var folder = folders.TemporaryCopyOf("InTheGame");
            var path = Path.Combine(folder, "run.txt");
            File.WriteAllText(path, "\tcall Preload( \"\")\nold\n//\" )\n");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(-1));

            Assert.Null(RunFile.ReadIfWrittenSince(path, DateTime.UtcNow.AddSeconds(-5)));
            Assert.Equal(new[] { "old" }, RunFile.ReadIfWrittenSince(path, DateTime.UtcNow.AddMinutes(-2)));
            Assert.Null(RunFile.ReadIfWrittenSince(Path.Combine(folder, "none.txt"), DateTime.MinValue));
        }

        [Fact]
        public void space_is_posted_every_two_seconds_from_two_seconds_after_the_game_opens_the_map_until_it_has_started()
        {
            var watch = new RunWatch(Rules);

            Assert.Equal(RunAction.Wait, watch.Look(At(10), null, true, false));
            Assert.Equal(RunAction.Wait, watch.Look(At(15), null, true, true));
            Assert.Equal(RunAction.Wait, watch.Look(At(16), null, true, true));
            Assert.Equal(RunAction.PostSpace, watch.Look(At(17), null, true, true));
            Assert.Equal(RunAction.Wait, watch.Look(At(18), null, true, true));
            Assert.Equal(RunAction.PostSpace, watch.Look(At(19), new[] { "-- loading" }, true, true));
            Assert.Equal(RunAction.Wait, watch.Look(At(20), new[] { "-- loading" }, true, true));
            Assert.Equal(RunAction.PostSpace, watch.Look(At(21), new[] { "-- loading" }, true, true));
            Assert.Equal(RunAction.Wait, watch.Look(At(23), new[] { "started" }, true, true));
            Assert.Equal(RunAction.Wait, watch.Look(At(25), new[] { "started" }, true, true));

            Assert.Equal(3, watch.Spaces);
            Assert.Equal(At(15), watch.MapOpenedAt);
            Assert.Equal(At(19), watch.FileAt);
            Assert.Equal(At(23), watch.StartedAt);
        }

        [Fact]
        public void no_space_is_posted_before_the_game_opens_the_map()
        {
            var watch = new RunWatch(Rules);
            for (var second = 1; second < 120; second++)
            {
                Assert.Equal(RunAction.Wait, watch.Look(At(second), null, true, false));
            }

            Assert.Equal(RunAction.Stop, watch.Look(At(120), null, true, false));
            Assert.Equal(RunOutcome.NoFile, watch.Outcome);
            Assert.Null(watch.MapOpenedAt);
            Assert.Equal(0, watch.Spaces);
        }

        [Fact]
        public void the_over_line_stops_the_run_even_when_the_game_has_ended()
        {
            var watch = new RunWatch(Rules);

            Assert.Equal(RunAction.Stop, watch.Look(At(30), new[] { "started", "-- run over" }, false, true));
            Assert.Equal(RunOutcome.Over, watch.Outcome);
            Assert.Equal(At(30), watch.StartedAt);
            Assert.Equal(RunAction.Stop, watch.Look(At(31), null, true, true));
        }

        [Fact]
        public void a_game_that_ends_before_the_over_line_stops_the_run()
        {
            var watch = new RunWatch(Rules);
            watch.Look(At(20), new[] { "started" }, true, true);

            Assert.Equal(RunAction.Stop, watch.Look(At(21), new[] { "started" }, false, true));
            Assert.Equal(RunOutcome.GameEnded, watch.Outcome);
        }

        [Fact]
        public void a_file_that_stops_changing_is_resumed_once_and_then_given_up()
        {
            var watch = new RunWatch(Rules);
            watch.Look(At(20), new[] { "started" }, true, true);

            Assert.Equal(RunAction.Wait, watch.Look(At(49), new[] { "started" }, true, true));
            Assert.Equal(RunAction.Resume, watch.Look(At(50), new[] { "started" }, true, true));
            Assert.Equal(RunAction.Wait, watch.Look(At(79), new[] { "started" }, true, true));
            Assert.Equal(RunAction.Stop, watch.Look(At(80), new[] { "started" }, true, true));
            Assert.Equal(RunOutcome.Stalled, watch.Outcome);
            Assert.Equal(At(50), watch.ResumedAt);
            Assert.Equal(1, watch.LinesAtResume);
        }

        [Fact]
        public void a_resumed_run_never_passes_and_its_verdict_says_where_readings_may_be_off()
        {
            var watch = new RunWatch(Rules);
            watch.Look(At(20), new[] { "started", "at 0" }, true, true);
            Assert.Null(watch.ResumedAt);
            Assert.Equal(RunAction.Resume, watch.Look(At(50.25), new[] { "started", "at 0" }, true, true));
            var lines = new[] { "started", "at 0", "at 1", "-- run over" };
            Assert.Equal(RunAction.Stop, watch.Look(At(52), lines, true, true));
            Assert.Equal(RunOutcome.Over, watch.Outcome);

            var none = Array.Empty<string>();
            var result = new GameRunResult(watch.Outcome, watch.Lines, none, "", "3.0.1.24371", true, watch.ResumedAt, watch.LinesAtResume);
            Assert.False(result.Passed);
            Assert.StartsWith("FAIL: the run is over; 4 line(s), none failing; RESUMED: ", result.Verdict);
            Assert.Contains("F10 and Escape were pressed 50.3 s in, after line 2, and readings after that may be off", result.Verdict);

            Assert.DoesNotContain("RESUMED", new GameRunResult(RunOutcome.Over, lines, none, "", "3.0.1.24371").Verdict);
        }

        // The rules of the command line: a stall of 60 s, resumed after 10 s when the game may have started paused.
        private static readonly RunRules Focused = Rules with { Stall = TimeSpan.FromSeconds(60) };

        private static readonly string[] Started = { "started" };

        private static GameFocus Focus(char focus) => focus switch
        {
            'G' => GameFocus.Game,
            'A' => GameFocus.Another,
            _ => GameFocus.NotKnown,
        };

        // A look each second from 1 s with no file and the focus of each letter, then the look at 20 s that finds the game started.
        private static RunWatch StartedAfter(string focusBefore, char atStart, RunRules? rules = null)
        {
            var watch = new RunWatch(rules ?? Focused);
            for (var i = 0; i < focusBefore.Length; i++)
            {
                Assert.Equal(RunAction.Wait, watch.Look(At(i + 1), null, true, false, Focus(focusBefore[i])));
            }

            Assert.Equal(RunAction.Wait, watch.Look(At(20), Started, true, false, Focus(atStart)));
            Assert.Equal(At(20), watch.StartedAt);
            return watch;
        }

        private static void ResumesAt(RunWatch watch, double seconds, bool early, char focus = 'A', string[]? lines = null)
        {
            Assert.Equal(RunAction.Wait, watch.Look(At(seconds - 0.25), lines ?? Started, true, false, Focus(focus)));
            Assert.Equal(RunAction.Resume, watch.Look(At(seconds), lines ?? Started, true, false, Focus(focus)));
            Assert.Equal(early, watch.ResumedEarly);
        }

        [Theory]
        [InlineData("AGA", 3)]
        [InlineData("GNA", 3)] // not known in between does not matter
        [InlineData("GAGA", 4)] // lost again after it came back
        public void a_game_that_lost_the_focus_before_its_start_and_stops_there_is_resumed_after_ten_seconds(string before, int lostAt)
        {
            var watch = StartedAfter(before, 'A');

            Assert.Equal(At(lostAt), watch.FocusLostAt);
            Assert.Null(watch.FocusBackAt);
            ResumesAt(watch, 30, early: true);

            // Given up after the normal stall time from the resume, not ten seconds.
            Assert.Equal(RunAction.Wait, watch.Look(At(89.75), Started, true, false));
            Assert.Equal(RunAction.Stop, watch.Look(At(90), Started, true, false));
            Assert.Equal(RunOutcome.Stalled, watch.Outcome);
        }

        [Theory]
        [InlineData("", 'A', 'A')] // nothing read before the start
        [InlineData("A", 'A', 'A')] // never seen in front
        [InlineData("AG", 'G', 'G')] // kept to the start
        [InlineData("GAG", 'G', 'G')] // lost, and back before the start
        [InlineData("GAN", 'A', 'A')] // not known on the last look before the start
        [InlineData("N", 'N', 'N')] // never known
        [InlineData("G", 'A', 'A')] // seen to change on the look that finds the start
        [InlineData("G", 'G', 'A')] // lost after the start
        public void the_normal_stall_time_counts_when_no_other_window_was_seen_to_take_the_focus_and_hold_it_to_the_start(string before, char atStart, char after)
        {
            var watch = StartedAfter(before, atStart);

            Assert.Equal(RunAction.Wait, watch.Look(At(30), Started, true, false, Focus(after)));
            ResumesAt(watch, 80, early: false, after);
        }

        [Fact]
        public void a_focus_lost_and_back_before_the_start_is_reported_as_both()
        {
            var watch = StartedAfter("GAG", 'G');

            Assert.Equal(At(2), watch.FocusLostAt);
            Assert.Equal(At(3), watch.FocusBackAt);
            Assert.Equal(new[] { GameFocus.Game, GameFocus.Another, GameFocus.Game }, watch.FocusBeforeStart.Select(change => change.Focus));
        }

        [Theory]
        [InlineData(2, 32, true)]
        [InlineData(2.25, 82.25, false)]
        public void a_file_that_changed_over_two_seconds_after_the_start_has_the_normal_stall_time(double changedAfter, double resumedAt, bool early)
        {
            var watch = StartedAfter("GA", 'A');
            var lines = new[] { "started", "more" };
            Assert.Equal(RunAction.Wait, watch.Look(At(20 + changedAfter), lines, true, false, GameFocus.Another));

            ResumesAt(watch, resumedAt, early, lines: lines);
        }

        [Theory]
        [InlineData(5, 10, 25, false)] // a shorter --stall counts
        [InlineData(60, 0, 80, false)] // 0 turns the early resume off
        [InlineData(60, 30, 50, true)]
        public void the_shorter_of_the_stall_times_counts_and_zero_turns_the_early_resume_off(int stall, int focusStall, int resumedAt, bool early)
        {
            var watch = StartedAfter("GA", 'A', Focused with { Stall = At(stall), FocusStall = At(focusStall) });

            ResumesAt(watch, resumedAt, early);
        }

        [Fact]
        public void a_map_that_is_meant_to_be_quiet_is_resumed_early_too_when_the_focus_was_lost()
        {
            // The limit of the rule: this map would write again 15 s after its start. A file looks the same when the game
            // is paused, so it is resumed, and its run fails, though it may have lost nothing.
            var watch = StartedAfter("GA", 'A');

            ResumesAt(watch, 30, early: true);
            Assert.Equal(RunAction.Stop, watch.Look(At(35), new[] { "started", "measured", "-- run over" }, true, false));
            var result = new GameRunResult(watch.Outcome, watch.Lines, Array.Empty<string>(), "", "3.0.1.24371", true, watch.ResumedAt, watch.LinesAtResume, watch.ResumedEarly, watch.FocusLostAt, watch.FocusBackAt);
            Assert.False(result.Passed);
            Assert.StartsWith("FAIL: the run is over; 3 line(s), none failing; RESUMED: ", result.Verdict);
        }

        [Fact]
        public void a_run_with_no_file_names_the_error_the_maps_log_holds()
        {
            var log = new[] { "Moonwell log: started 2026-12-15 10:00:00", "Moonwell: Moonwell.Map failed: no name (Map.cs:9)", "a plain line" };
            var errors = GameRunner.LogErrorLines(log);
            Assert.Equal(new[] { "Moonwell: Moonwell.Map failed: no name (Map.cs:9)" }, errors);

            var result = new GameRunResult(RunOutcome.NoFile, Array.Empty<string>(), Array.Empty<string>(), "", "3.0.1.24371") { LogErrors = errors };

            Assert.StartsWith("FAIL: the game loaded the map, but no run file came: the map's log names an error: Moonwell: Moonwell.Map failed: no name (Map.cs:9);", result.Verdict);
            Assert.DoesNotContain("a Lua error before it", result.Verdict);
        }

        [Fact]
        public void a_run_with_no_file_and_no_error_in_the_log_says_what_the_log_cannot_hold()
        {
            var result = new GameRunResult(RunOutcome.NoFile, Array.Empty<string>(), Array.Empty<string>(), "", "3.0.1.24371");

            Assert.Contains("the map's log names no error", result.Verdict);
            Assert.Contains("top level or before the runtime started", result.Verdict);
        }

        [Fact]
        public void a_run_that_never_opened_the_map_names_the_last_line_of_the_games_log()
        {
            var phase = GameRunner.LastPhase(new[] { "12/15 10:00:01 Activating WebUI", "12/15 10:00:09 Scanning map list in Downloads", string.Empty });
            var none = new GameRunResult(RunOutcome.NoFile, Array.Empty<string>(), Array.Empty<string>(), "", "3.0.1.24371", false);
            var with = new GameRunResult(RunOutcome.NoFile, Array.Empty<string>(), Array.Empty<string>(), "", "3.0.1.24371", false) { StartPhase = phase };

            Assert.Equal("12/15 10:00:09 Scanning map list in Downloads", phase);
            Assert.Null(GameRunner.LastPhase(null));
            Assert.Null(GameRunner.LastPhase(new[] { " " }));
            Assert.Contains("the game's log holds no line from this run", none.Verdict);
            Assert.Contains("the last start-up step in the game's log is \"12/15 10:00:09 Scanning map list in Downloads\"", with.Verdict);
            Assert.Contains("the game never opened the map", with.Verdict);
        }

        // The start of a War3Log.txt as 3.0.1.24371 writes it (seen 12-16): the command line, a graphics report of some 200 lines, and
        // a line for each map in the game's folders, whatever the map the run loads.
        private static readonly string[] Log =
        {
            "12/16 18:09:17.361  GameMain Started",
            "12/16 18:09:17.361  Command Line: \"C:\\Program Files (x86)\\Warcraft III\\_retail_\\x86_64\\Warcraft III.exe\" -launch -loadfile \"C:\\Maps\\Mine.w3x\"",
            "12/16 18:09:17.949  prism: Info: name: AMD Radeon RX 6600",
            "12/16 18:09:17.949  prism: Info: api: Dx11",
            "12/16 18:09:19.768  Opening map - C:/Users/x/Documents/Warcraft III/Maps/Download/Other.w3x",
            "12/16 18:09:19.768  Opening mod - C:/Users/x/Documents/Warcraft III/Maps/Download/Other.w3x",
            string.Empty,
        };

        [Fact]
        public void the_last_start_up_step_leaves_out_the_graphics_report_and_the_maps_the_game_lists()
        {
            Assert.Equal("12/16 18:09:17.361  Command Line: \"C:\\Program Files (x86)\\Warcraft III\\_retail_\\x86_64\\Warcraft III.exe\" -launch -loadfile \"C:\\Maps\\Mine.w3x\"", GameRunner.LastPhase(Log, @"C:\Maps\Mine.w3x"));

            var opened = Log.Append("12/16 18:09:20.100  Opening map - C:/Maps/Mine.w3x").ToArray();
            Assert.Equal("12/16 18:09:20.100  Opening map - C:/Maps/Mine.w3x", GameRunner.LastPhase(opened, @"C:\Maps\Mine.w3x"));
            Assert.Equal("12/16 18:09:17.361  Command Line: \"C:\\Program Files (x86)\\Warcraft III\\_retail_\\x86_64\\Warcraft III.exe\" -launch -loadfile \"C:\\Maps\\Mine.w3x\"", GameRunner.LastPhase(opened, @"C:\Maps\Another.w3x"));
            Assert.Null(GameRunner.LastPhase(new[] { "12/16 18:09:17.949  prism: Info: api: Dx11" }));
        }

        [Fact]
        public void a_log_that_shows_a_login_does_not_send_the_reader_to_the_login()
        {
            var shown = Log.Take(1).Append("12/16 18:09:18.500  Login Queue: position 1").Concat(Log.Skip(1)).ToArray();
            Assert.Null(GameRunner.LoginLine(Log));
            Assert.Equal("12/16 18:09:18.500  Login Queue: position 1", GameRunner.LoginLine(shown));

            var without = new GameRunResult(RunOutcome.NoFile, Array.Empty<string>(), Array.Empty<string>(), "", "3.0.1.24371", false) { StartPhase = GameRunner.LastPhase(Log), LoginLine = GameRunner.LoginLine(Log) };
            var with = new GameRunResult(RunOutcome.NoFile, Array.Empty<string>(), Array.Empty<string>(), "", "3.0.1.24371", false) { StartPhase = GameRunner.LastPhase(shown), LoginLine = GameRunner.LoginLine(shown) };

            Assert.Contains("is the Battle.net app running and logged in?", without.Verdict);
            Assert.DoesNotContain("is the Battle.net app running and logged in?", with.Verdict);
            Assert.DoesNotContain("sandboxed shell", with.Verdict);
            Assert.Contains("the game never opened the map, though its log shows a login (\"12/16 18:09:18.500  Login Queue: position 1\")", with.Verdict);
            Assert.Contains("the last start-up step in the game's log is", with.Verdict);
        }

        [Fact]
        public void a_map_that_writes_nothing_or_only_its_loading_line_is_not_resumed_early()
        {
            var nothing = new RunWatch(Focused);
            Assert.Equal(RunAction.Wait, nothing.Look(At(1), null, true, false, GameFocus.Game));
            Assert.Equal(RunAction.Wait, nothing.Look(At(2), null, true, false, GameFocus.Another));
            Assert.Equal(RunAction.Wait, nothing.Look(At(119.75), null, true, false, GameFocus.Another));
            Assert.Equal(RunAction.Stop, nothing.Look(At(120), null, true, false, GameFocus.Another));
            Assert.Equal(RunOutcome.NoFile, nothing.Outcome);
            Assert.Null(nothing.ResumedAt);

            var loading = new RunWatch(Focused);
            var line = new[] { "-- loading" };
            loading.Look(At(1), null, true, false, GameFocus.Game);
            Assert.Equal(RunAction.PostSpace, loading.Look(At(20), line, true, false, GameFocus.Another));
            Assert.Equal(At(20), loading.FocusLostAt);
            Assert.Equal(RunAction.PostSpace, loading.Look(At(79), line, true, false, GameFocus.Another));
            Assert.Equal(RunAction.Resume, loading.Look(At(80), line, true, false, GameFocus.Another));
            Assert.False(loading.ResumedEarly);
        }

        [Fact]
        public void the_verdict_of_a_resumed_run_says_what_was_seen_of_the_focus_and_not_that_it_was_the_cause()
        {
            var lines = new[] { "started", "-- run over" };
            string Verdict(TimeSpan? resumedAt, bool early, TimeSpan? lost, TimeSpan? back) =>
                new GameRunResult(RunOutcome.Over, lines, Array.Empty<string>(), "", "3.0.1.24371", true, resumedAt, 1, early, lost, back).Verdict;

            var early = Verdict(At(30), true, At(5.125), null);
            Assert.StartsWith("FAIL: ", early);
            Assert.Contains("(with a longer --focus-stall, or 0 to turn it off, if the map is quiet that long)", early);
            Assert.Contains("the game lost the focus (5.1 s in). Losing it before the start can start the game paused; game 3", early);

            var back = Verdict(At(80), false, At(5), At(7));
            Assert.Contains("(with a longer --stall if the map is quiet that long)", back);
            Assert.Contains("lost the focus (5.0 s in) and had it again (7.0 s in)", back);
            Assert.Contains("what happens when it comes back is not known", back);
            foreach (var verdict in new[] { early, back })
            {
                Assert.DoesNotContain("cause", verdict, StringComparison.OrdinalIgnoreCase);
            }

            Assert.DoesNotContain("focus", Verdict(At(80), false, null, null));
            Assert.DoesNotContain("focus", Verdict(null, false, At(5), null));
        }

        [Fact]
        public void the_detail_lists_the_focus_before_the_start_without_naming_a_window()
        {
            Assert.Equal("focus before the start not read", GameRunner.FocusText(Array.Empty<FocusChange>()));
            Assert.Equal(
                "focus before the start was seen: not known at 0.1 s, the game at 2.0 s, another window at 5.1 s",
                GameRunner.FocusText(new[] { new FocusChange(At(0.125), GameFocus.NotKnown), new FocusChange(At(2), GameFocus.Game), new FocusChange(At(5.125), GameFocus.Another) }));

            var many = Enumerable.Range(0, 10).Select(i => new FocusChange(At(i), i % 2 == 0 ? GameFocus.Game : GameFocus.Another)).ToList();
            Assert.EndsWith("another window at 7.0 s, and 2 more change(s)", GameRunner.FocusText(many));
        }

        [Fact]
        public void a_run_waits_for_no_other_game_or_run_unless_asked_to()
        {
            var options = new GameRunOptions { Map = "map.w3x", File = "run.txt" };

            Assert.Equal(TimeSpan.Zero, options.WaitForFree);
            Assert.Equal(TimeSpan.Zero, options.WaitForTurn);
        }

        [Fact]
        public void a_run_plays_on_the_screen_unless_asked_to_hide_and_the_launch_tests_hide_only_with_one()
        {
            Assert.False(new GameRunOptions { Map = "map.w3x", File = "run.txt" }.Hidden);
            Assert.True(GameRunOptions.HiddenFrom("1"));
            foreach (var value in new[] { null, "", "0", "true", "yes", " 1" })
            {
                Assert.False(GameRunOptions.HiddenFrom(value));
            }
        }

        [Fact]
        public void a_crash_dialog_ends_a_running_run_or_one_ended_with_the_game_as_a_crash_and_leaves_any_other_outcome()
        {
            var running = new RunWatch(Rules);
            running.Look(At(20), new[] { "started" }, true, true);
            running.SeeCrash();
            Assert.Equal(RunOutcome.Crashed, running.Outcome);
            Assert.Equal(RunAction.Stop, running.Look(At(21), new[] { "started" }, true, true));

            var ended = new RunWatch(Rules);
            ended.Look(At(20), new[] { "started" }, true, true);
            Assert.Equal(RunAction.Stop, ended.Look(At(21), new[] { "started" }, false, true));
            ended.SeeCrash();
            Assert.Equal(RunOutcome.Crashed, ended.Outcome);

            var over = new RunWatch(Rules);
            over.Look(At(20), new[] { "started", "-- run over" }, false, true);
            over.SeeCrash();
            Assert.Equal(RunOutcome.Over, over.Outcome);

            var other = new RunWatch(Rules);
            other.End(RunOutcome.AnotherGame);
            other.SeeCrash();
            Assert.Equal(RunOutcome.AnotherGame, other.Outcome);
        }

        [Fact]
        public void a_crash_fails_the_run_and_says_where_its_dialog_and_report_are()
        {
            var lines = new[] { "started" };
            var shown = new GameRunResult(RunOutcome.Crashed, lines, Array.Empty<string>(), "", "3.0.1.24371");
            var hidden = shown with { Hidden = true };

            Assert.False(shown.Passed);
            Assert.False(hidden.Passed);
            Assert.Equal("FAIL: the game crashed: its crash dialog (BlizzardError) opened and was closed with the game; its report is in Documents\\Warcraft III\\Errors; game 3.0.1.24371", shown.Verdict);
            Assert.Equal("FAIL: the game crashed: its crash dialog (BlizzardError) opened on the hidden desktop, where nobody can see or answer it, and was closed with the game; its report is in Documents\\Warcraft III\\Errors; game 3.0.1.24371", hidden.Verdict);
        }

        [Fact]
        public void on_a_hidden_desktop_the_detail_says_only_whether_the_game_was_ever_seen_with_the_screens_focus()
        {
            var never = new[] { new FocusChange(At(0.1), GameFocus.Another), new FocusChange(At(3), GameFocus.NotKnown), new FocusChange(At(4), GameFocus.Another) };
            Assert.Equal(
                "played on a hidden desktop: the game never had the focus on the screen's desktop before its start, so it could not lose it to a window there",
                GameRunner.FocusText(never, hidden: true));

            var seen = new[] { new FocusChange(At(0.1), GameFocus.Another), new FocusChange(At(2), GameFocus.Game) };
            Assert.Equal(
                "played on a hidden desktop, yet the game was seen with the focus on the screen's desktop before its start: another window at 0.1 s, the game at 2.0 s",
                GameRunner.FocusText(seen, hidden: true));

            Assert.Equal("focus before the start not read", GameRunner.FocusText(Array.Empty<FocusChange>(), hidden: true));
        }

        [WindowsFact]
        public void a_hidden_desktop_holds_the_jobs_programs_sees_a_crash_dialog_among_them_and_is_gone_once_they_and_it_are_closed()
        {
            // A stand-in for the crash dialog: a copy of a program that waits, under the dialog's name, started in a job on the desktop.
            var folder = folders.TemporaryCopyOf("InTheGame");
            var dialog = Path.Combine(folder, GameJob.CrashDialog + ".exe");
            File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), dialog);

            var desktop = HiddenDesktop.Create();
            string name;
            try
            {
                name = desktop.Name;
                Assert.StartsWith(HiddenDesktop.Prefix, name);
                Assert.Contains(name, HiddenDesktop.Ours());
                using var job = GameJob.Start(dialog, "-n 60 127.0.0.1", desktop);
                Assert.False(job.HasExited);
                Assert.True(job.CrashDialogOpen);
                Assert.NotEqual(GameFocus.Game, job.Focus);
            }
            finally
            {
                desktop.Dispose();
            }

            Assert.True(desktop.WaitGone(TimeSpan.FromSeconds(5)), "the desktop is still there");
            Assert.DoesNotContain(name, HiddenDesktop.Ours());
        }

        [Fact]
        public void a_file_that_changes_after_the_resume_runs_on()
        {
            var watch = new RunWatch(Rules);
            watch.Look(At(20), new[] { "-- loading" }, true, true);

            Assert.Equal(RunAction.Resume, watch.Look(At(50), new[] { "-- loading" }, true, true));
            Assert.Equal(RunAction.Wait, watch.Look(At(55), new[] { "started" }, true, true));
            Assert.Equal(RunAction.Wait, watch.Look(At(84), new[] { "started" }, true, true));
            Assert.Equal(RunAction.Stop, watch.Look(At(85), new[] { "started" }, true, true));
            Assert.Equal(RunOutcome.Stalled, watch.Outcome);
        }

        [Fact]
        public void a_loading_line_that_stays_is_given_up_as_stuck_loading()
        {
            var watch = new RunWatch(Rules);
            var loading = new[] { "-- loading" };
            watch.Look(At(20), loading, true, true);
            watch.Look(At(50), loading, true, true);

            Assert.Equal(RunAction.Stop, watch.Look(At(80), loading, true, true));
            Assert.Equal(RunOutcome.StuckLoading, watch.Outcome);
        }

        [Fact]
        public void the_time_limit_stops_a_run_that_keeps_writing()
        {
            var watch = new RunWatch(Rules);
            for (var second = 20; second < 300; second += 10)
            {
                Assert.Equal(RunAction.Wait, watch.Look(At(second), new[] { "line " + second }, true, true));
            }

            Assert.Equal(RunAction.Stop, watch.Look(At(300), new[] { "line 300" }, true, true));
            Assert.Equal(RunOutcome.TimedOut, watch.Outcome);
        }

        [Fact]
        public void a_run_passes_only_when_it_is_over_and_no_line_fails()
        {
            var lines = new[] { "started", "FAIL maths.one: 2", "ERROR in measure: x", "-- run over" };
            var failing = GameRunner.FailingLines(lines, new[] { "ERROR", "FAIL" });

            Assert.Equal(new[] { "FAIL maths.one: 2", "ERROR in measure: x" }, failing);
            Assert.False(new GameRunResult(RunOutcome.Over, lines, failing, "", "3.0.1.24371").Passed);
            Assert.True(new GameRunResult(RunOutcome.Over, new[] { "-- run over" }, Array.Empty<string>(), "", "3.0.1.24371").Passed);
            Assert.False(new GameRunResult(RunOutcome.TimedOut, Array.Empty<string>(), Array.Empty<string>(), "", null).Passed);
            Assert.StartsWith("FAIL: the time limit was over", new GameRunResult(RunOutcome.TimedOut, Array.Empty<string>(), Array.Empty<string>(), "", null).Verdict);
        }

        [Fact]
        public void a_run_passes_only_when_every_expected_line_came()
        {
            var lines = new[] { "units created 60", "result: 60 of 60", "-- run over" };
            var expect = new[] { "units created 60", "result:" };

            var missing = GameRunner.MissingStarts(lines, expect);

            Assert.Empty(missing);
            var result = new GameRunResult(RunOutcome.Over, lines, Array.Empty<string>(), "", "3.0.1.24371", Missing: missing);
            Assert.True(result.Passed);
            Assert.Equal("PASS: the run is over; 3 line(s), none failing; game 3.0.1.24371", result.Verdict);
        }

        [Fact]
        public void a_run_without_an_expected_line_fails_and_the_verdict_names_it()
        {
            var lines = new[] { "units created 0", "result: 0 of 60", "-- run over" };

            var missing = GameRunner.MissingStarts(lines, new[] { "units created 60", "result:", "all done" });

            Assert.Equal(new[] { "units created 60", "all done" }, missing);
            var result = new GameRunResult(RunOutcome.Over, lines, Array.Empty<string>(), "", "3.0.1.24371", Missing: missing);
            Assert.False(result.Passed);
            Assert.Equal("FAIL: the run is over; 3 line(s), none failing, but no line starts with: units created 60; all done; game 3.0.1.24371", result.Verdict);
        }

        [Fact]
        public void a_failing_line_and_a_missing_one_are_both_said()
        {
            var result = new GameRunResult(RunOutcome.Over, new[] { "FAIL x" }, new[] { "FAIL x" }, "", null, Missing: new[] { "done" });

            Assert.False(result.Passed);
            Assert.Contains("1 of 1 line(s) failing, and no line starts with: done", result.Verdict);
        }

        [Fact]
        public void the_expected_starts_are_empty_by_default()
        {
            Assert.Empty(new GameRunOptions { Map = "m.w3x", File = "f.txt" }.Expect);
            Assert.Empty(new GameRunResult(RunOutcome.Over, Array.Empty<string>(), Array.Empty<string>(), "", null).Missing);
        }

        /// <summary>
        /// The fixture InTheGame, built and played in the game with nobody at the keyboard: once the runner has got the game past
        /// its loading screen, the map writes what it measured and the over line.
        /// </summary>
        [LaunchFact]
        public void a_print_only_map_plays_in_the_game_start_to_finish()
        {
            var folder = folders.TemporaryCopyOf("InTheGame");
            var build = new StringWriter();
            Assert.True(Cli.Run(new[] { "build", folder }, build, build, (_, _) => throw new InvalidOperationException("build starts nothing")) == 0, build.ToString());

            var result = GameRunner.Run(new GameRunOptions
            {
                Map = Path.Combine(folder, "build", "InTheGame.w3x"),
                File = "MoonwellTests\\InTheGame.txt",
                Rules = Rules,
                WaitForTurn = TimeSpan.FromMinutes(20),
                Hidden = GameRunOptions.LaunchHidden,
                Progress = output.WriteLine,
            });

            foreach (var line in result.Lines)
            {
                output.WriteLine(line);
            }

            output.WriteLine(result.Verdict);
            output.WriteLine(result.Detail);
            Assert.True(result.Passed, result.Verdict);
            Assert.Equal(new[] { "started", "integer max + 1 = -2147483648", "-- run over" }, result.Lines);
        }

        /// <summary>
        /// The fixture PowerupInTheGame, played in the game: a hero is made with Unit.Create and given a Tome of Agility with
        /// UnitAddItemById, the call the game crashed in (ACCESS_VIOLATION at address 0) while the runtime asked IsItemInBag
        /// and IsItemEquipped of the used-up item. The game must survive, the agility rise, no slot hold the item, and the
        /// pick-up reaction run.
        /// </summary>
        [LaunchFact]
        public void a_powerup_picked_up_does_not_crash_the_game()
        {
            var folder = folders.TemporaryCopyOf("PowerupInTheGame");
            var build = new StringWriter();
            Assert.True(Cli.Run(new[] { "build", folder }, build, build, (_, _) => throw new InvalidOperationException("build starts nothing")) == 0, build.ToString());

            var result = GameRunner.Run(new GameRunOptions
            {
                Map = Path.Combine(folder, "build", "PowerupInTheGame.w3x"),
                File = "MoonwellTests\\PowerupInTheGame.txt",
                Rules = Rules,
                WaitForFree = TimeSpan.FromSeconds(0.1),
                WaitForTurn = TimeSpan.FromMinutes(20),
                Hidden = GameRunOptions.LaunchHidden,
                Progress = output.WriteLine,
            });

            foreach (var line in result.Lines)
            {
                output.WriteLine(line);
            }

            output.WriteLine(result.Verdict);
            output.WriteLine(result.Detail);
            Assert.True(result.Passed, result.Verdict);
            Assert.Equal(
                new[] { "started", "survived", "agility rose = True", "heard pick-up = True", "hero holds it = False", "-- run over" },
                result.Lines);
        }

        /// <summary>
        /// The fixture AreaCreatedInTheGame, played in the game: sixty footmen are made with the raw native CreateUnit inside an
        /// Area's rect, ten waves of six, so that the game's order of the area's enter trigger and the world's enter trigger
        /// can vary (it runs one event's triggers in no fixed order). Each must reach the area's OnUnitEntered and the map's
        /// OnUnitCreated exactly once (J319: with the area's trigger first, OnUnitCreated never ran). The line that counts
        /// which came first is not asserted: it is the game's choice.
        /// </summary>
        [LaunchFact]
        public void a_unit_the_game_makes_inside_an_area_reaches_on_unit_created_once()
        {
            var folder = folders.TemporaryCopyOf("AreaCreatedInTheGame");
            var build = new StringWriter();
            Assert.True(Cli.Run(new[] { "build", folder }, build, build, (_, _) => throw new InvalidOperationException("build starts nothing")) == 0, build.ToString());

            var result = GameRunner.Run(new GameRunOptions
            {
                Map = Path.Combine(folder, "build", "AreaCreatedInTheGame.w3x"),
                File = "MoonwellTests\\AreaCreatedInTheGame.txt",
                Rules = Rules,
                WaitForFree = TimeSpan.FromSeconds(0.1),
                WaitForTurn = TimeSpan.FromMinutes(20),
                Hidden = GameRunOptions.LaunchHidden,
                Progress = output.WriteLine,
            });

            foreach (var line in result.Lines)
            {
                output.WriteLine(line);
            }

            output.WriteLine(result.Verdict);
            output.WriteLine(result.Detail);
            Assert.True(result.Passed, result.Verdict);
            Assert.Equal(
                new[] { "started", "spawned = 60", "heard by the area once = True", "reached OnUnitCreated once = True", "-- run over" },
                result.Lines.Where(line => !line.StartsWith("order:", StringComparison.Ordinal)).ToArray());
        }
    }
}
