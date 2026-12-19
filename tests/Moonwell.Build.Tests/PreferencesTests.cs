using Moonwell.GameRun;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The runner's keeping of the game's settings file (War3Preferences.txt) while a run changes it: a copy kept byte for byte, the file
    /// put back by every way a run ends, and never written while a game or its crash dialog is open. The files are real, in a folder of
    /// the test's own; what is open is faked, so no game starts.
    /// </summary>
    public sealed class PreferencesTests : IDisposable
    {
        // A game that closes is waited for long enough that a loaded machine does not run it out; one that never does, briefly.
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(100);
        private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(5);
        private static readonly byte[] Original = "[Video]\r\nhd=0\r\nwindowmode=1\r\n[Sound]\r\nvolume=70\r\n"u8.ToArray();
        private static readonly byte[] Changed = "[Video]\r\nhd=2\r\nwindowmode=0\r\n[Sound]\r\nvolume=70\r\n"u8.ToArray();

        private readonly string root = Path.Combine(Path.GetTempPath(), "moonwell-preferences-" + Guid.NewGuid().ToString("N"));
        private readonly string documents;
        private readonly string kept;
        private readonly List<string> said = new();

        public PreferencesTests()
        {
            documents = Path.Combine(root, "Documents", "Warcraft III");
            kept = Path.Combine(root, "runner");
            Directory.CreateDirectory(documents);
        }

        public void Dispose()
        {
            Directory.Delete(root, recursive: true);
        }

        private string Settings => Path.Combine(documents, Preferences.FileName);

        private Preferences Make(Func<IReadOnlyList<string>>? open = null, string? folder = null, bool never = false)
        {
            return new Preferences(folder ?? documents, kept, open ?? (() => Array.Empty<string>()), said.Add, never ? Short : Limit, Poll);
        }

        public static IEnumerable<object[]> Contents()
        {
            yield return new object[] { "[Video]\r\nhd=0\r\n"u8.ToArray() };
            yield return new object[] { "[Video]\nhd=0\n"u8.ToArray() };
            yield return new object[] { "[Video]\r\nhd=0\n[Sound]\r\nvolume=70"u8.ToArray() };
            yield return new object[] { new byte[] { 0xEF, 0xBB, 0xBF, 0x68, 0x64, 0x3D, 0x30, 0x0D, 0x0A } };
            yield return new object[] { new byte[] { 0x00, 0xFF, 0xFE, 0x0D, 0x0D, 0x0A, 0x80, 0x00, 0x0A, 0xC3 } };
            yield return new object[] { Array.Empty<byte>() };
        }

        [Theory]
        [MemberData(nameof(Contents))]
        public void the_copy_is_kept_and_the_file_put_back_byte_for_byte(byte[] content)
        {
            System.IO.File.WriteAllBytes(Settings, content);
            var preferences = Make();

            preferences.Keep();
            Assert.Equal(content, System.IO.File.ReadAllBytes(preferences.KeptPath));
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
            Assert.True(report.Ok);
            Assert.Equal(content, System.IO.File.ReadAllBytes(Settings));
            Assert.False(System.IO.File.Exists(preferences.KeptPath));
            Assert.False(System.IO.File.Exists(preferences.InfoPath));
        }

        [Fact]
        public void a_file_the_game_left_alone_is_reported_unchanged_and_the_copy_is_let_go()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make();

            preferences.Keep();
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.Unchanged, report.Outcome);
            Assert.Empty(report.Changes);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
            Assert.False(System.IO.File.Exists(preferences.KeptPath));
        }

        [Fact]
        public void the_copy_is_kept_beside_the_runners_own_files_and_not_in_the_documents_folder()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make();

            preferences.Keep();

            Assert.StartsWith(kept, preferences.KeptPath);
            Assert.StartsWith(kept, preferences.InfoPath);
            Assert.Equal(new[] { Preferences.FileName }, Directory.GetFiles(documents).Select(Path.GetFileName));
            var options = new GameRunOptions { Map = "m.w3x", File = "f.txt" };
            Assert.False(options.PreferencesKeptIn.StartsWith(options.Documents, StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void what_the_game_changed_is_said_as_the_lines_that_differ()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make();

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.Equal(new[] { "hd=0 -> hd=2", "windowmode=1 -> windowmode=0" }, report.Changes);
            Assert.Contains("  hd=0 -> hd=2", report.Lines);
            Assert.Contains("put back, byte for byte", report.Message);
        }

        [Fact]
        public void differences_pair_a_changed_setting_and_name_an_added_and_a_removed_line()
        {
            Assert.Empty(Preferences.Differences(Original, Original));
            Assert.Empty(Preferences.Differences(null, null));
            Assert.Equal(
                new[] { "hd=0 -> hd=2", "removed: gone=1", "added: new=1" },
                Preferences.Differences("hd=0\r\ngone=1\r\nkeep=1\r\n"u8.ToArray(), "keep=1\r\nhd=2\r\nnew=1\r\n"u8.ToArray()));
            Assert.Equal(new[] { "added: a=1", "added: b=2" }, Preferences.Differences(null, "a=1\nb=2\n"u8.ToArray()));
            Assert.Equal(new[] { "removed: a=1" }, Preferences.Differences("a=1\n"u8.ToArray(), Array.Empty<byte>()));
            Assert.Equal(new[] { "the file is gone" }, Preferences.Differences(Array.Empty<byte>(), null));
        }

        [Fact]
        public void a_change_of_only_the_line_endings_is_said_and_put_back()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make();

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, "[Video]\nhd=0\nwindowmode=1\n[Sound]\nvolume=70\n"u8.ToArray());
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
            Assert.Single(report.Changes);
            Assert.Contains("only their order, line endings or bytes differ", report.Changes[0]);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void the_file_is_put_back_after_a_play_that_throws_and_the_exception_goes_on()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make();

            var thrown = Assert.Throws<InvalidOperationException>(() => preferences.Around(
                () =>
                {
                    System.IO.File.WriteAllBytes(Settings, Changed);
                    throw new InvalidOperationException("the game could not start");
                },
                hook: false));

            Assert.Equal("the game could not start", thrown.Message);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
            Assert.False(System.IO.File.Exists(preferences.KeptPath));
        }

        [Fact]
        public void the_file_is_put_back_when_the_run_is_cut_off_by_ctrl_c_and_a_second_one_is_not_swallowed()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make();

            Assert.Throws<OperationCanceledException>(() => preferences.Around(
                () =>
                {
                    System.IO.File.WriteAllBytes(Settings, Changed);
                    Assert.False(preferences.Interrupted);
                    Assert.True(preferences.Interrupt());
                    Assert.True(preferences.Interrupted);
                    Assert.False(preferences.Interrupt());
                    throw new OperationCanceledException("the run was cut off by Ctrl+C");
                },
                hook: false));

            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void the_exit_handler_ends_the_game_first_and_puts_the_file_back_once_and_the_play_that_follows_finds_it_done()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var gameEnded = false;
            var preferences = Make(() => gameEnded ? Array.Empty<string>() : new[] { "Warcraft III (process 7)" });
            preferences.EndGame = () => gameEnded = true;

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            preferences.Exiting();

            Assert.True(gameEnded);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));

            // The play's own finally comes after and puts nothing back a second time.
            System.IO.File.WriteAllBytes(Settings, Changed);
            var again = preferences.Restore();
            Assert.Equal(PreferencesOutcome.PutBack, again.Outcome);
            Assert.Equal(Changed, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void the_file_is_not_written_while_a_game_is_open_and_is_written_once_it_has_closed()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var looks = 0;
            var seenWhileOpen = new List<byte[]>();
            var preferences = Make(() =>
            {
                looks++;
                if (looks <= 4)
                {
                    seenWhileOpen.Add(System.IO.File.ReadAllBytes(Settings));
                    return new[] { "Warcraft III (process 7)" };
                }

                return Array.Empty<string>();
            });

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.Equal(4, seenWhileOpen.Count);
            Assert.All(seenWhileOpen, seen => Assert.Equal(Changed, seen));
            Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
            Assert.Contains(said, line => line.Contains("Warcraft III (process 7) is open: waiting"));
        }

        [Fact]
        public void the_crash_dialog_alone_holds_the_file_back_too()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var looks = 0;
            var preferences = Make(() => ++looks <= 2 ? new[] { GameJob.CrashDialog + " (process 9)" } : Array.Empty<string>());

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.True(looks > 2);
            Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void a_game_that_does_not_close_in_time_leaves_the_file_and_the_copy_and_says_where_and_how_to_put_it_back()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make(() => new[] { "Warcraft III (process 7)", GameJob.CrashDialog + " (process 9)" }, never: true);

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.NotPutBack, report.Outcome);
            Assert.False(report.Ok);
            Assert.Equal(Changed, System.IO.File.ReadAllBytes(Settings));
            Assert.Equal(Original, System.IO.File.ReadAllBytes(preferences.KeptPath));
            Assert.Contains("SETTINGS NOT PUT BACK", report.Message);
            Assert.Contains("Warcraft III (process 7), BlizzardError (process 9) was still open after 0.1 s", report.Message);
            Assert.Contains(preferences.KeptPath, report.Message);
            Assert.Contains($"Copy-Item -LiteralPath '{preferences.KeptPath}' -Destination '{Settings}' -Force", report.Message);
            Assert.Contains($"Remove-Item -LiteralPath '{preferences.KeptPath}', '{preferences.InfoPath}'", report.Message);

            // The copy stays for the next run to put back; a second restore says the same and does not try again.
            Assert.Same(report, preferences.Restore());
            Assert.True(System.IO.File.Exists(preferences.InfoPath));
        }

        [Fact]
        public void a_play_that_throws_with_a_game_still_open_fails_with_both_messages()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make(() => new[] { "Warcraft III (process 7)" }, never: true);

            var thrown = Assert.Throws<InvalidOperationException>(() => preferences.Around(
                () => throw new InvalidOperationException("the game crashed"),
                hook: false));

            Assert.StartsWith("the game crashed; SETTINGS NOT PUT BACK", thrown.Message);
            Assert.Contains(preferences.KeptPath, thrown.Message);
            Assert.IsType<InvalidOperationException>(thrown.InnerException);
        }

        [Fact]
        public void a_run_whose_file_was_not_put_back_does_not_pass_and_its_verdict_says_so()
        {
            var lines = new[] { "ok" };
            var passed = new GameRunResult(RunOutcome.Over, lines, Array.Empty<string>(), "", "1.0");
            Assert.True(passed.Passed);

            var report = new PreferencesReport(PreferencesOutcome.NotPutBack, Array.Empty<string>(), "SETTINGS NOT PUT BACK: copy at x");
            var failed = passed with { Preferences = report };

            Assert.False(failed.Passed);
            Assert.StartsWith("FAIL: the run is over; 1 line(s), none failing; SETTINGS NOT PUT BACK: copy at x", failed.Verdict);
            Assert.True((passed with { Preferences = new PreferencesReport(PreferencesOutcome.PutBack, Array.Empty<string>(), "put back") }).Passed);
        }

        [Fact]
        public void a_copy_an_unfinished_run_left_is_put_back_at_the_next_start_and_said()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var killed = Make();
            killed.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);

            // The runner was killed here: nothing restored. The next run starts.
            var next = Make();
            var report = next.RecoverLeftover();

            Assert.NotNull(report);
            Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
            Assert.Contains("an earlier run of this runner did not put", report.Message);
            Assert.Contains("hd=0 -> hd=2", report.Changes);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
            Assert.False(System.IO.File.Exists(next.KeptPath));
            Assert.Contains(said, line => line.Contains("looking at whether it can be put back first"));
            Assert.Null(Make().RecoverLeftover());
        }

        [Fact]
        public void a_leftover_copy_is_put_back_byte_for_byte_when_only_the_lines_the_game_changes_differ()
        {
            // The game's own lines changed, and one of them moved and got another line ending; nothing else differs.
            System.IO.File.WriteAllBytes(Settings, Original);
            Make().Keep();
            System.IO.File.WriteAllBytes(Settings, "[Video]\nwindowmode=0\nHD=2\n[Sound]\nvolume=70\n"u8.ToArray());

            var report = Make().RecoverLeftover();

            Assert.Equal(PreferencesOutcome.PutBack, report!.Outcome);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
            Assert.Empty(Directory.GetFiles(kept));
        }

        [Fact]
        public void a_leftover_copy_is_not_put_back_over_a_file_whose_other_line_was_edited_and_is_moved_aside()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var killed = Make();
            killed.Keep();
            var edited = "[Video]\r\nhd=0\r\nwindowmode=1\r\n[Sound]\r\nvolume=30\r\n"u8.ToArray();
            System.IO.File.WriteAllBytes(Settings, edited);

            var report = Make().RecoverLeftover();

            Assert.Equal(PreferencesOutcome.LeftAsEdited, report!.Outcome);
            Assert.True(report.Ok);
            Assert.Equal(edited, System.IO.File.ReadAllBytes(Settings));
            Assert.Equal(new[] { "volume=70 -> volume=30" }, report.Changes);
            Assert.False(System.IO.File.Exists(killed.KeptPath));
            Assert.False(System.IO.File.Exists(killed.InfoPath));
            var aside = Assert.Single(Directory.GetFiles(kept));
            Assert.StartsWith(killed.KeptPath + ".", aside);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(aside));
            Assert.Contains(aside, report.Message);
            Assert.Contains("volume=70 -> volume=30", report.Lines.Select(line => line.Trim()));

            // The note is gone: the next run has nothing to put back and the file is still the person's.
            Assert.Null(Make().RecoverLeftover());
            Assert.Equal(edited, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void a_leftover_copy_is_not_put_back_when_both_the_games_lines_and_another_line_differ()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            Make().Keep();
            var both = "[Video]\r\nhd=2\r\nwindowmode=0\r\n[Sound]\r\nvolume=70\r\nmusic=0\r\n"u8.ToArray();
            System.IO.File.WriteAllBytes(Settings, both);

            var report = Make().RecoverLeftover();

            Assert.Equal(PreferencesOutcome.LeftAsEdited, report!.Outcome);
            Assert.Equal(both, System.IO.File.ReadAllBytes(Settings));
            Assert.Equal(new[] { "added: music=0" }, report.Changes);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Assert.Single(Directory.GetFiles(kept))));
        }

        [Fact]
        public void a_leftover_copy_whose_file_is_gone_is_written_back()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            Make().Keep();
            System.IO.File.Delete(Settings);

            var report = Make().RecoverLeftover();

            Assert.Equal(PreferencesOutcome.PutBack, report!.Outcome);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void a_leftover_copy_goes_back_to_the_file_it_was_of_and_waits_for_a_game_to_close()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            Make().Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var elsewhere = Path.Combine(root, "Other");
            var looks = 0;

            var report = Make(() => ++looks <= 3 ? new[] { "Warcraft III (process 7)" } : Array.Empty<string>(), folder: elsewhere).RecoverLeftover();

            Assert.Equal(PreferencesOutcome.PutBack, report!.Outcome);
            Assert.True(looks > 3);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
            Assert.False(Directory.Exists(elsewhere));
        }

        [Fact]
        public void a_leftover_copy_that_cannot_be_put_back_stops_the_run_before_it_starts_and_stays()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var killed = Make();
            killed.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);

            var next = Make(() => new[] { GameJob.CrashDialog + " (process 9)" }, never: true);
            var thrown = Assert.Throws<InvalidOperationException>(() => next.RecoverLeftover());

            Assert.Contains("the run was not started", thrown.Message);
            Assert.Contains("SETTINGS NOT PUT BACK", thrown.Message);
            Assert.Contains(next.KeptPath, thrown.Message);
            Assert.Equal(Changed, System.IO.File.ReadAllBytes(Settings));
            Assert.Equal(Original, System.IO.File.ReadAllBytes(next.KeptPath));
        }

        [Fact]
        public void a_run_that_finds_no_file_leaves_the_one_the_game_made_and_says_so()
        {
            var preferences = Make();

            preferences.Keep();
            Assert.False(System.IO.File.Exists(preferences.KeptPath));
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.GameMadeFile, report.Outcome);
            Assert.True(report.Ok);
            Assert.Contains("did not exist before the run; the game made it, and it is left in place", report.Message);
            Assert.Contains("added: hd=2", report.Changes);
            Assert.Equal(Changed, System.IO.File.ReadAllBytes(Settings));
            Assert.False(System.IO.File.Exists(preferences.InfoPath));
        }

        [Fact]
        public void a_run_that_finds_no_file_and_makes_none_reports_that()
        {
            var preferences = Make();

            preferences.Keep();
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.Unchanged, report.Outcome);
            Assert.Contains("did not exist before the run and does not now", report.Message);
            Assert.False(System.IO.File.Exists(Settings));
        }

        [Fact]
        public void a_file_the_game_removed_is_written_again()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make();

            preferences.Keep();
            System.IO.File.Delete(Settings);
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void a_second_keep_and_a_restore_before_any_keep_are_harmless()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make();

            Assert.Equal(PreferencesOutcome.NotKept, preferences.Restore().Outcome);
            preferences.Keep();
            Assert.Throws<InvalidOperationException>(() => preferences.Keep());
            Assert.Equal(PreferencesOutcome.Unchanged, preferences.Restore().Outcome);
        }

        [Fact]
        public void the_game_is_started_with_hd_only_when_a_mode_is_asked_for()
        {
            Assert.Equal("-launch -nowfpause -windowmode windowedfullscreen -loadfile \"C:\\m.w3x\"", GameRunner.LaunchArguments("C:\\m.w3x", null));
            Assert.Equal("-launch -nowfpause -windowmode windowedfullscreen -hd 0 -loadfile \"C:\\m.w3x\"", GameRunner.LaunchArguments("C:\\m.w3x", 0));
            Assert.Equal("-launch -nowfpause -windowmode windowedfullscreen -hd 2 -loadfile \"C:\\m.w3x\"", GameRunner.LaunchArguments("C:\\m.w3x", 2));
        }

        [Fact]
        public void a_run_keeps_the_settings_file_when_it_asks_for_a_mode_or_a_hidden_desktop_and_only_then()
        {
            var plain = new GameRunOptions { Map = "m.w3x", File = "f.txt" };

            Assert.False(plain.KeepsPreferences);
            Assert.True((plain with { Hd = 0 }).KeepsPreferences);
            Assert.True((plain with { Hd = 2 }).KeepsPreferences);
            Assert.True((plain with { Hidden = true }).KeepsPreferences);
        }

        [Fact]
        public void a_game_of_another_file_name_is_still_checked_for_as_warcraft_iii_unless_it_is_a_stand_in()
        {
            var options = new GameRunOptions { Map = "m.w3x", File = "f.txt", Program = @"C:\x\Launcher.exe" };

            Assert.Equal(GameRunner.ProcessName, options.GameProcessName);
            Assert.Equal("Warcraft III", options.GameProcessName);
            Assert.Equal("Launcher", (options with { StandInGame = true }).GameProcessName);
        }

        private GameRunOptions PutBackOptions(TimeSpan within)
        {
            return new GameRunOptions
            {
                Map = "",
                File = "",
                Documents = documents,
                PreferencesKeptIn = kept,
                PreferencesLockFile = Path.Combine(root, "lock", PreferencesLock.FileName),
                PutBackWithin = within,
                Progress = said.Add,
            };
        }

        [Fact]
        public void the_wait_before_the_file_is_put_back_is_60_s_unless_it_is_given()
        {
            var plain = new GameRunOptions { Map = "m.w3x", File = "f.txt" };

            Assert.Equal(TimeSpan.FromSeconds(60), plain.PutBackWithin);
            Assert.Equal(TimeSpan.FromSeconds(5), (plain with { PutBackWithin = TimeSpan.FromSeconds(5) }).PutBackWithin);
        }

        [Fact]
        public void a_wait_that_runs_out_names_the_command_that_puts_the_copy_back_without_a_game()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var preferences = Make(() => new[] { "Warcraft III (process 7)" }, never: true);

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.False(report.Ok);
            Assert.Contains($"Moonwell.GameRun --put-back --kept-in '{kept}'", report.Message);
            Assert.Contains("--put-back-wait", report.Message);
        }

        [Fact]
        public void a_second_game_that_closes_during_the_wait_lets_the_file_be_put_back()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var looks = 0;
            var preferences = Make(() => ++looks <= 6 ? new[] { "Warcraft III (process 7)" } : Array.Empty<string>());

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void a_second_game_that_rewrites_the_games_own_lines_during_the_wait_does_not_stop_the_put_back()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var looks = 0;
            var preferences = Make(() =>
            {
                if (++looks == 2)
                {
                    System.IO.File.WriteAllBytes(Settings, "[Video]\r\nhd=0\r\nwindowmode=0\r\n[Sound]\r\nvolume=70\r\n"u8.ToArray());
                }

                return looks <= 3 ? new[] { "Warcraft III (process 7)" } : Array.Empty<string>();
            });

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void a_file_the_user_edited_during_the_wait_is_not_written_over_and_the_copy_is_moved_aside()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var looks = 0;
            var edited = "[Video]\r\nhd=2\r\nwindowmode=0\r\n[Sound]\r\nvolume=30\r\n"u8.ToArray();
            var preferences = Make(() =>
            {
                if (++looks == 2)
                {
                    System.IO.File.WriteAllBytes(Settings, edited);
                }

                return looks <= 3 ? new[] { "Warcraft III (process 7)" } : Array.Empty<string>();
            });

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.LeftAsEdited, report.Outcome);
            Assert.True(report.Ok);
            Assert.Equal(edited, System.IO.File.ReadAllBytes(Settings));
            Assert.Contains("volume=70 -> volume=30", report.Changes);
            var aside = Assert.Single(Directory.GetFiles(kept));
            Assert.Equal(Original, System.IO.File.ReadAllBytes(aside));
            Assert.False(System.IO.File.Exists(preferences.InfoPath));
        }

        [Fact]
        public void put_back_with_no_copy_kept_says_so_and_changes_nothing()
        {
            System.IO.File.WriteAllBytes(Settings, Changed);

            var report = GameRunner.PutBack(PutBackOptions(Limit), () => Array.Empty<string>());

            Assert.Null(report);
            Assert.Equal(Changed, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void put_back_writes_a_kept_copy_once_the_game_has_closed_and_takes_and_lets_go_of_the_lock()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var killed = Make();
            killed.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);
            var looks = 0;
            var options = PutBackOptions(Limit);

            var report = GameRunner.PutBack(options, () => ++looks <= 3 ? new[] { "Warcraft III (process 7)" } : Array.Empty<string>());

            Assert.Equal(PreferencesOutcome.PutBack, report!.Outcome);
            Assert.True(looks > 3);
            Assert.Equal(Original, System.IO.File.ReadAllBytes(Settings));
            Assert.False(System.IO.File.Exists(killed.KeptPath));
            Assert.False(System.IO.File.Exists(killed.InfoPath));
            using (PreferencesLock.Acquire(options.PreferencesLockFile, TimeSpan.Zero, "the test"))
            {
            }
        }

        [Fact]
        public void put_back_leaves_the_copy_when_the_game_stays_open_for_the_whole_wait_and_does_not_throw()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var killed = Make();
            killed.Keep();
            System.IO.File.WriteAllBytes(Settings, Changed);

            var report = GameRunner.PutBack(PutBackOptions(Short), () => new[] { "Warcraft III (process 7)" });

            Assert.False(report!.Ok);
            Assert.Equal(PreferencesOutcome.NotPutBack, report.Outcome);
            Assert.Equal(Changed, System.IO.File.ReadAllBytes(Settings));
            Assert.True(System.IO.File.Exists(killed.InfoPath));
            Assert.Contains("SETTINGS NOT PUT BACK", report.Message);
        }

        [Fact]
        public void put_back_never_writes_over_a_file_the_user_edited_since()
        {
            System.IO.File.WriteAllBytes(Settings, Original);
            var killed = Make();
            killed.Keep();
            var edited = "[Video]\r\nhd=0\r\nwindowmode=1\r\n[Sound]\r\nvolume=30\r\n"u8.ToArray();
            System.IO.File.WriteAllBytes(Settings, edited);

            var report = GameRunner.PutBack(PutBackOptions(Limit), () => Array.Empty<string>());

            Assert.Equal(PreferencesOutcome.LeftAsEdited, report!.Outcome);
            Assert.Equal(edited, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void put_back_gives_up_at_once_when_another_run_holds_the_lock_and_the_wait_is_over()
        {
            var options = PutBackOptions(Short);
            using var held = PreferencesLock.Acquire(options.PreferencesLockFile, TimeSpan.Zero, "another run");

            var thrown = Assert.Throws<InvalidOperationException>(() => GameRunner.PutBack(options, () => Array.Empty<string>()));

            Assert.Contains("another run holds the lock", thrown.Message);
        }

        [Fact]
        public void a_kept_copy_is_put_back_when_the_game_also_changed_gamespeed()
        {
            var before = "[Video]\r\nwindowmode=1\r\n[Game]\r\ngamespeed=1\r\n"u8.ToArray();
            var after = "[Video]\r\nwindowmode=0\r\n[Game]\r\ngamespeed=2\r\n"u8.ToArray();
            System.IO.File.WriteAllBytes(Settings, before);
            Make().Keep();
            System.IO.File.WriteAllBytes(Settings, after);

            var report = Make().PutBackKept();

            Assert.Equal(PreferencesOutcome.PutBack, report!.Outcome);
            Assert.Equal(before, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void gamespeed_written_by_a_game_while_the_put_back_waits_is_no_edit()
        {
            var before = "[Video]\r\nwindowmode=1\r\n[Game]\r\ngamespeed=1\r\n"u8.ToArray();
            System.IO.File.WriteAllBytes(Settings, before);
            var looks = 0;
            var preferences = Make(() =>
            {
                if (++looks == 2)
                {
                    System.IO.File.WriteAllBytes(Settings, "[Video]\r\nwindowmode=0\r\n[Game]\r\ngamespeed=2\r\n"u8.ToArray());
                }

                return looks <= 3 ? new[] { "Warcraft III (process 7)" } : Array.Empty<string>();
            });

            preferences.Keep();
            System.IO.File.WriteAllBytes(Settings, "[Video]\r\nwindowmode=0\r\n[Game]\r\ngamespeed=1\r\n"u8.ToArray());
            var report = preferences.Restore();

            Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
            Assert.Equal(before, System.IO.File.ReadAllBytes(Settings));
        }

        [Fact]
        public void a_mode_that_is_neither_classic_nor_reforged_is_refused_before_anything_starts()
        {
            var options = new GameRunOptions { Map = "m.w3x", File = "f.txt", Hd = 1 };

            var thrown = Assert.Throws<InvalidOperationException>(() => GameRunner.Run(options));

            Assert.Equal("-hd 1 is not a graphics mode: 0 is classic and 2 is Reforged, which reads the Definitive Edition art", thrown.Message);
        }
    }
}
