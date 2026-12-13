using Moonwell.GameRun;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The runner's giving of a client size to the game's window: reading the size asked for, the arithmetic from client to window
    /// with its frame, the holding of the size against a game that changes it, a refusal reported, and what the settings file keeps. The
    /// window is faked, so no game starts.
    /// </summary>
    public sealed class GameRunWindowTests
    {
        // A window with a frame of 20 pixels across and 47 down, as the game's window on this machine had (1920 by 1046 round a client of 1900 by 1013, about).
        private sealed class FakeWindow
        {
            public int ClientWidth = 1900;
            public int ClientHeight = 1013;
            public bool Present = true;
            public int Calls;
            public Func<WindowSize, WindowSize>? Refuse;
            public List<WindowSize> Outers = new();

            public WindowReading? Read()
            {
                return Present ? new WindowReading(ClientWidth + 20, ClientHeight + 47, ClientWidth, ClientHeight) : null;
            }

            public bool Set(WindowSize outer)
            {
                Calls++;
                Outers.Add(outer);
                var client = Refuse?.Invoke(outer) ?? new WindowSize(outer.Width - 20, outer.Height - 47);
                ClientWidth = client.Width;
                ClientHeight = client.Height;
                return true;
            }
        }

        [Theory]
        [InlineData("1280x720", 1280, 720)]
        [InlineData("1920X1080", 1920, 1080)]
        [InlineData("200x16384", 200, 16384)]
        public void a_client_size_is_read_as_width_x_height(string text, int width, int height)
        {
            var size = WindowSize.Parse(text);

            Assert.Equal(new WindowSize(width, height), size);
            Assert.Equal($"{width}x{height}", size.ToString());
        }

        [Theory]
        [InlineData("")]
        [InlineData("720")]
        [InlineData("1280x")]
        [InlineData("x720")]
        [InlineData("1280x720x1")]
        [InlineData("-1280x720")]
        [InlineData("12.5x720")]
        [InlineData("199x720")]
        [InlineData("1280x16385")]
        [InlineData("wide x tall")]
        public void a_text_that_is_no_client_size_is_refused(string text)
        {
            Assert.Throws<ArgumentException>(() => WindowSize.Parse(text));
        }

        [Fact]
        public void the_window_with_its_frame_is_the_client_plus_the_frame_as_it_stands()
        {
            var reading = new WindowReading(1920, 1060, 1900, 1013);

            Assert.Equal(new WindowSize(1280 + 20, 720 + 47), reading.OuterFor(new WindowSize(1280, 720)));
            Assert.Equal(new WindowSize(1900, 1013), reading.Client);
            Assert.Equal(new WindowSize(1500, 900), new WindowReading(1500, 900, 1500, 900).OuterFor(new WindowSize(1500, 900)));
        }

        [Fact]
        public void a_window_of_another_size_is_set_once_and_then_held_without_more_calls()
        {
            var window = new FakeWindow();
            var said = new List<string>();
            var sizing = new WindowSizing(new WindowSize(1280, 720), window.Read, window.Set, said.Add);

            sizing.Look(TimeSpan.FromSeconds(1));
            sizing.Look(TimeSpan.FromSeconds(1.25));
            sizing.Look(TimeSpan.FromSeconds(1.5));

            Assert.Equal(1, window.Calls);
            Assert.Equal(new WindowSize(1300, 767), window.Outers[0]);
            Assert.True(sizing.Held);
            Assert.Equal(1, sizing.Sets);
            Assert.Equal(0, sizing.Resets);
            Assert.Equal("asked for a client of 1280x720; set a client of 1280x720 (set 1 time(s), changed by the game or system 0 time(s), first held 1.3 s); read back at the end: 1280x720", sizing.Finish(TimeSpan.FromSeconds(9)));
        }

        [Fact]
        public void a_window_the_game_changes_after_it_was_held_is_set_again_and_counted()
        {
            var window = new FakeWindow();
            var sizing = new WindowSizing(new WindowSize(1280, 720), window.Read, window.Set, _ => { });
            sizing.Look(TimeSpan.FromSeconds(1));
            sizing.Look(TimeSpan.FromSeconds(2));
            Assert.True(sizing.Held);

            window.ClientWidth = 1900;
            window.ClientHeight = 1013;
            sizing.Look(TimeSpan.FromSeconds(3));
            Assert.False(sizing.Held);
            Assert.Equal(1, sizing.Sets);
            sizing.Look(TimeSpan.FromSeconds(1) + WindowSizing.Settle);
            sizing.Look(TimeSpan.FromSeconds(6));

            Assert.True(sizing.Held);
            Assert.Equal(2, sizing.Sets);
            Assert.Equal(1, sizing.Resets);
            Assert.Contains("changed by the game or system 1 time(s)", sizing.Finish(TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public void a_window_set_is_given_time_to_take_its_size_before_it_is_set_again_or_called_refused()
        {
            // A game whose window is busy: it shows the size asked for only some seconds after the call.
            var window = new FakeWindow();
            var said = new List<string>();
            var slow = new WindowSizing(new WindowSize(1280, 720), window.Read, _ => true, said.Add);

            slow.Look(TimeSpan.FromSeconds(0));
            slow.Look(TimeSpan.FromSeconds(1));
            slow.Look(TimeSpan.FromSeconds(2));
            slow.Look(WindowSizing.Settle - TimeSpan.FromMilliseconds(1));

            Assert.Equal(1, slow.Sets);
            Assert.DoesNotContain(said, line => line.Contains("refuses"));
            window.ClientWidth = 1280;
            window.ClientHeight = 720;
            slow.Look(WindowSizing.Settle);
            Assert.True(slow.Held);
            Assert.Equal(1, slow.Sets);
        }

        [Fact]
        public void a_window_already_the_size_asked_for_is_not_set()
        {
            var window = new FakeWindow { ClientWidth = 1280, ClientHeight = 720 };
            var sizing = new WindowSizing(new WindowSize(1280, 720), window.Read, window.Set, _ => { });

            sizing.Look(TimeSpan.Zero);

            Assert.Equal(0, window.Calls);
            Assert.True(sizing.Held);
        }

        [Fact]
        public void no_window_yet_is_waited_for_and_never_seen_is_said()
        {
            var window = new FakeWindow { Present = false };
            var sizing = new WindowSizing(new WindowSize(1280, 720), window.Read, window.Set, _ => { });

            sizing.Look(TimeSpan.FromSeconds(1));

            Assert.Equal(0, window.Calls);
            Assert.Equal("asked for a client of 1280x720; the game's window was never seen, so nothing was set: NOT the size asked for", sizing.Finish(TimeSpan.FromSeconds(5)));

            window.Present = true;
            sizing.Look(TimeSpan.FromSeconds(6));
            Assert.Equal(1, window.Calls);
        }

        [Fact]
        public void a_size_the_system_refuses_is_tried_a_few_times_then_reported_with_the_size_the_window_kept()
        {
            // The system keeps a window no wider than 1920 and no taller than 1080 with its frame, as a screen that size would.
            var window = new FakeWindow { Refuse = outer => new WindowSize(Math.Min(outer.Width, 1920) - 20, Math.Min(outer.Height, 1080) - 47) };
            var said = new List<string>();
            var sizing = new WindowSizing(new WindowSize(3000, 2000), window.Read, window.Set, said.Add);

            for (var i = 0; i < 20; i++)
            {
                sizing.Look(TimeSpan.FromSeconds(i));
            }

            // The first look sees 1900x1013 and sets; the next sees 1900x1033 (clamped) and sets again; then the reading no longer changes.
            Assert.False(sizing.Held);
            Assert.True(window.Calls <= 1 + WindowSizing.TriesPerReading);
            Assert.Equal(1, said.Count(line => line.Contains("refuses that size")));
            var end = sizing.Finish(TimeSpan.FromSeconds(30));
            Assert.Contains("NOT SET", end);
            Assert.Contains("NOT the size asked for", end);
            Assert.Equal(end, sizing.Note);
            Assert.Contains("read back at the end: 1900x1033", end);
            Assert.Contains("asked for a client of 3000x2000", end);
        }

        [Fact]
        public void a_window_that_was_held_and_then_lost_it_says_it_did_not_stay()
        {
            var window = new FakeWindow();
            var sizing = new WindowSizing(new WindowSize(1280, 720), window.Read, window.Set, _ => { });
            sizing.Look(TimeSpan.FromSeconds(1));
            sizing.Look(TimeSpan.FromSeconds(2));
            window.ClientWidth = 1900;
            window.ClientHeight = 1013;

            var end = sizing.Finish(TimeSpan.FromSeconds(3));

            Assert.Contains("did not stay", end);
            Assert.Contains("read back at the end: 1900x1013, NOT the size asked for", end);
        }

        [Fact]
        public void a_run_whose_window_missed_the_size_fails_and_the_verdict_says_so()
        {
            var over = new GameRunResult(RunOutcome.Over, new[] { "DONE" }, Array.Empty<string>(), "", "3.0.1");

            Assert.True(over.Passed);
            var missed = over with { WindowMissed = "asked for a client of 1920x1200; NOT SET" };
            Assert.False(missed.Passed);
            Assert.Contains("WINDOW SIZE NOT REACHED: asked for a client of 1920x1200", missed.Verdict);
            Assert.StartsWith("FAIL", missed.Verdict);
        }

        [Fact]
        public void a_window_is_a_reason_to_keep_the_settings_file_and_the_game_s_window_lines_are_its_own()
        {
            var plain = new GameRunOptions { Map = "m.w3x", File = "r.txt" };

            Assert.False(plain.KeepsPreferences);
            Assert.True((plain with { Window = new WindowSize(1280, 720) }).KeepsPreferences);
            Assert.All(new[] { "windowwidth", "windowheight", "windowx", "windowy" }, name => Assert.Contains(name, Preferences.GameChangedSettings));
        }

        [Fact]
        public void the_lines_a_sized_window_changes_in_the_settings_file_are_listed()
        {
            var before = "[Video]\r\nwindowheight=1013\r\nwindowmode=0\r\nwindowwidth=1900\r\nwindowx=10\r\nwindowy=33\r\n"u8.ToArray();
            var after = "[Video]\r\nwindowheight=720\r\nwindowmode=0\r\nwindowwidth=1280\r\nwindowx=10\r\nwindowy=33\r\n"u8.ToArray();

            var changes = Preferences.Differences(before, after);

            Assert.Equal(new[] { "windowheight=1013 -> windowheight=720", "windowwidth=1900 -> windowwidth=1280" }, changes);
        }

        [Fact]
        public void a_sized_window_s_settings_are_put_back_byte_for_byte()
        {
            var root = Path.Combine(Path.GetTempPath(), "moonwell-window-" + Guid.NewGuid().ToString("N"));
            try
            {
                var documents = Path.Combine(root, "Documents", "Warcraft III");
                Directory.CreateDirectory(documents);
                var settings = Path.Combine(documents, Preferences.FileName);
                var original = "[Video]\r\nwindowheight=1013\r\nwindowmode=1\r\nwindowwidth=1900\r\nwindowx=10\r\nwindowy=33\r\nreswidth=1920\r\n"u8.ToArray();
                System.IO.File.WriteAllBytes(settings, original);
                var preferences = new Preferences(documents, Path.Combine(root, "runner"), () => Array.Empty<string>(), _ => { }, TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(5));

                var report = preferences.Around(
                    () => System.IO.File.WriteAllBytes(settings, "[Video]\r\nwindowheight=720\r\nwindowmode=0\r\nwindowwidth=1280\r\nwindowx=0\r\nwindowy=0\r\nreswidth=1920\r\n"u8.ToArray()),
                    hook: false);

                Assert.Equal(PreferencesOutcome.PutBack, report.Outcome);
                Assert.Equal(original, System.IO.File.ReadAllBytes(settings));
                Assert.Contains("windowwidth=1900 -> windowwidth=1280", report.Changes);
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
