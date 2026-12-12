using Moonwell.GameRun;

namespace Moonwell.Build.Tests
{
    /// <summary>The one lock around the game's settings file for every project's runs: it is held, waited for, and let go of with its holder.</summary>
    public sealed class PreferencesLockTests : IDisposable
    {
        private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(5);
        private static readonly TimeSpan Guard = TimeSpan.FromMinutes(2);
        private readonly string root = Path.Combine(Path.GetTempPath(), "moonwell-lock-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }

        private string LockFile => Path.Combine(root, "inner", PreferencesLock.FileName);

        [Fact]
        public void the_lock_file_is_the_same_for_every_project_in_the_runners_own_folder()
        {
            var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Moonwell", "War3Preferences.lock");

            Assert.Equal(expected, PreferencesLock.DefaultPath);
            Assert.Equal(expected, new GameRunOptions { Map = "m.w3x", File = "r.txt" }.PreferencesLockFile);
        }

        [Fact]
        public void a_second_taker_is_refused_with_who_holds_it_and_gets_it_once_it_is_let_go()
        {
            using (PreferencesLock.Acquire(LockFile, TimeSpan.Zero, "castle-fight run", poll: Poll))
            {
                var problem = Assert.Throws<InvalidOperationException>(() => PreferencesLock.Acquire(LockFile, TimeSpan.Zero, "second", poll: Poll));

                Assert.Contains("castle-fight run", problem.Message);
                Assert.Contains("process " + Environment.ProcessId, problem.Message);
            }

            using var again = PreferencesLock.Acquire(LockFile, TimeSpan.Zero, "second", poll: Poll);
            Assert.Contains("second", PreferencesLock.Holder(LockFile));
        }

        [Fact]
        public void a_taker_that_waits_gets_it_when_the_holder_lets_go_and_says_it_waits()
        {
            var said = new List<string>();
            using var takerWaits = new ManualResetEventSlim();
            var first = PreferencesLock.Acquire(LockFile, TimeSpan.Zero, "first", poll: Poll);

            // The holder lets go once the taker has said it waits, and runs on a thread of its own: a pool thread can start late when
            // other tests keep the pool busy, and a fixed sleep would race with the taker's deadline. The waits below only guard.
            var letGo = new Thread(() =>
            {
                takerWaits.Wait(Guard);
                first.Dispose();
            })
            {
                IsBackground = true,
            };
            letGo.Start();

            try
            {
                using var second = PreferencesLock.Acquire(LockFile, Guard, "second", text =>
                {
                    said.Add(text);
                    takerWaits.Set();
                }, Poll);

                Assert.Single(said);
                Assert.Contains("first", said[0]);
            }
            finally
            {
                takerWaits.Set();
                Assert.True(letGo.Join(Guard), "the holder did not let go");
            }
        }

        [Fact]
        public void a_wait_that_runs_out_says_so()
        {
            using var first = PreferencesLock.Acquire(LockFile, TimeSpan.Zero, "first", poll: Poll);

            var problem = Assert.Throws<InvalidOperationException>(() => PreferencesLock.Acquire(LockFile, TimeSpan.FromMilliseconds(100), "second", poll: Poll));

            Assert.Contains("after 0.1 s of waiting", problem.Message);
        }

        [Fact]
        public void the_file_stays_after_the_lock_is_let_go_and_a_new_holder_replaces_the_text()
        {
            PreferencesLock.Acquire(LockFile, TimeSpan.Zero, "a much longer name of the first holder", poll: Poll).Dispose();
            Assert.True(File.Exists(LockFile));

            using var second = PreferencesLock.Acquire(LockFile, TimeSpan.Zero, "b", poll: Poll);

            var holder = PreferencesLock.Holder(LockFile);
            Assert.DoesNotContain("longer", holder);
            Assert.StartsWith("held by b,", holder);
        }

        [Fact]
        public void a_run_holds_the_lock_before_it_touches_the_settings_and_is_refused_while_another_has_it()
        {
            Directory.CreateDirectory(root);
            var map = Path.Combine(root, "map.w3x");
            var program = Path.Combine(root, "moonwell-standin-" + Guid.NewGuid().ToString("N")[..8] + ".exe");
            File.WriteAllText(map, "map");
            File.WriteAllText(program, "not a program: it must never start");
            var options = new GameRunOptions
            {
                Map = map,
                File = "run.txt",
                Program = program,
                StandInGame = true,
                Documents = Path.Combine(root, "Documents"),
                PreferencesKeptIn = Path.Combine(root, "kept"),
                PreferencesLockFile = LockFile,
            };

            using (PreferencesLock.Acquire(LockFile, TimeSpan.Zero, "another project's run", poll: Poll))
            {
                var problem = Assert.Throws<InvalidOperationException>(() => GameRunner.Run(options));

                Assert.Contains("lock around the game's settings file", problem.Message);
                Assert.Contains("another project's run", problem.Message);
            }

            Assert.False(Directory.Exists(options.PreferencesKeptIn));
        }
    }
}