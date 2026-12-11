using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Xunit.Abstractions;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// What the real runner program does with the player's settings file when its console gets a Ctrl+C or is closed: it is started in a
    /// console of its own, on a stand-in for the game (a program that writes the settings as the game does and then waits to be ended),
    /// and the event is sent to that console by a helper that attaches to it. The settings folder is a temporary one standing in for
    /// Documents; no Warcraft III starts. The runner takes the machine's turn and refuses to start while a Warcraft III is open.
    /// </summary>
    [Collection("Builds alone")]
    public sealed class GameRunConsoleTests : IDisposable
    {
        // Generous: the program starts a .NET runtime in a new console and the machine may be busy with other builds.
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(90);
        private static readonly string Original = "[Video]\r\nhd=0\r\nwindowmode=1\r\n[Sound]\r\nvolume=70\r\n";
        private static readonly string Changed = "[Video]\r\nhd=2\r\nwindowmode=0\r\n[Sound]\r\nvolume=70\r\n";

        private readonly ITestOutputHelper output;
        private readonly string root = Path.Combine(Path.GetTempPath(), "moonwell-console-" + Guid.NewGuid().ToString("N"));
        private readonly string fakeName = "moonwell-fakegame-" + Guid.NewGuid().ToString("N")[..8];
        private readonly List<int> started = new();
        private readonly Dictionary<int, nint> handles = new();

        public GameRunConsoleTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        public void Dispose()
        {
            // Only what this test started: the runner by the id Windows gave it, the stand-in by its own unique name.
            foreach (var id in started)
            {
                Stop(() => Process.GetProcessById(id));
            }

            foreach (var process in Process.GetProcessesByName(fakeName))
            {
                Stop(() => process);
            }

            foreach (var handle in handles.Values)
            {
                NewConsole.Close(handle);
            }

            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (IOException)
            {
                // A process that is still going down may hold the folder; it is in the temporary folder.
            }
        }

        private static void Stop(Func<Process> get)
        {
            try
            {
                using var process = get();
                process.Kill(entireProcessTree: true);
            }
            catch (Exception problem) when (problem is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // It has ended.
            }
        }

        [WindowsFact]
        public void ctrl_c_in_the_runners_console_ends_the_game_and_puts_the_settings_back()
        {
            var run = Start();

            Send("ctrl-c", run.RunnerId);

            var exit = WaitForExit(run.RunnerId);
            output.WriteLine($"the runner ended with exit code {exit}");
            Assert.Equal(130, exit);
            AssertPutBackAndGameEnded(run);
        }

        [WindowsFact]
        public void closing_the_runners_console_ends_the_game_and_puts_the_settings_back()
        {
            var run = Start();

            Send("close", run.RunnerId);

            var exit = WaitForExit(run.RunnerId);
            output.WriteLine($"the runner ended with exit code {exit}");
            AssertPutBackAndGameEnded(run);
        }

        private void AssertPutBackAndGameEnded(Run run)
        {
            Assert.Equal(Original, File.ReadAllText(run.Settings));
            Assert.Empty(Directory.GetFiles(run.Kept));
            var waited = Stopwatch.StartNew();
            while (Process.GetProcessesByName(fakeName).Length > 0 && waited.Elapsed < TimeSpan.FromSeconds(15))
            {
                Thread.Sleep(100);
            }

            Assert.Empty(Process.GetProcessesByName(fakeName));
        }

        private sealed record Run(int RunnerId, string Settings, string Kept);

        // Starts the runner in a console of its own on the stand-in game, and waits until the game has written the settings.
        private Run Start()
        {
            var documents = Path.Combine(root, "Documents", "Warcraft III");
            var kept = Path.Combine(root, "kept");
            Directory.CreateDirectory(documents);
            Directory.CreateDirectory(kept);
            var settings = Path.Combine(documents, "War3Preferences.txt");
            File.WriteAllText(settings, Original);
            var map = Path.Combine(root, "map.w3x");
            File.WriteAllText(map, "not a map: the stand-in game does not open it");

            // The stand-in game under a name of its own, so nothing else's process is taken for it; its program files come with it.
            var fakes = Path.Combine(root, "fakes");
            Directory.CreateDirectory(fakes);
            foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "Moonwell.GameRun.Fakes.*"))
            {
                File.Copy(file, Path.Combine(fakes, Path.GetFileName(file)));
            }

            var fake = Path.Combine(fakes, fakeName + ".exe");
            File.Move(Path.Combine(fakes, "Moonwell.GameRun.Fakes.exe"), fake);

            var runner = Path.Combine(AppContext.BaseDirectory, "Moonwell.GameRun.exe");
            Assert.True(File.Exists(runner), runner + " is not beside the tests");
            var command = $"\"{runner}\" \"{map}\" --file run.txt --hd 2 --game \"{fake}\" --docs \"{documents}\" --kept-in \"{kept}\" --lock \"{Path.Combine(root, "settings.lock")}\" --limit 3000 --load-limit 3000 --stall 3000";
            var environment = new Dictionary<string, string>
            {
                ["MOONWELL_GAMERUN_STAND_IN"] = "1",
                ["MOONWELL_FAKE_SETTINGS"] = settings,
                ["MOONWELL_FAKE_CONTENT"] = Changed,
            };

            var id = NewConsole.Start(command, environment, out var handle);
            started.Add(id);
            handles[id] = handle;
            output.WriteLine($"the runner is process {id}");

            var waited = Stopwatch.StartNew();
            while (waited.Elapsed < Patience)
            {
                if (NewConsole.Wait(handles[id], TimeSpan.Zero) is { } early)
                {
                    Assert.Fail($"the runner ended (exit code {early}) before the stand-in game wrote the settings");
                }

                if (TryRead(settings) == Changed && Process.GetProcessesByName(fakeName).Length > 0)
                {
                    // The game has written the settings and runs, so the runner is in its watch, with its handlers on.
                    Thread.Sleep(500);
                    return new Run(id, settings, kept);
                }

                Thread.Sleep(100);
            }

            throw new TimeoutException("the stand-in game did not start in time");
        }

        private static string? TryRead(string path)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException)
            {
                return null;
            }
        }

        // The helper attaches to the runner's console and sends the event there; it runs without a console of its own.
        private void Send(string what, int runner)
        {
            var said = Path.Combine(root, "sent.txt");
            var helper = Path.Combine(AppContext.BaseDirectory, "Moonwell.GameRun.Fakes.exe");
            var info = new ProcessStartInfo(helper, $"{what} {runner}") { UseShellExecute = false, CreateNoWindow = true };
            info.Environment["MOONWELL_FAKE_SAID"] = said;
            using var sender = Process.Start(info)!;
            Assert.True(sender.WaitForExit(Patience), "the sender of the event did not end");

            // A closed console ends what is attached to it, the sender too; it says in the file when it could not send.
            Assert.True(
                File.Exists(said) ? false : what == "close" || sender.ExitCode == 0,
                File.Exists(said) ? File.ReadAllText(said) : $"the sender ended with {sender.ExitCode}");
        }

        private int WaitForExit(int id)
        {
            var exit = NewConsole.Wait(handles[id], Patience);
            Assert.True(exit != null, "the runner did not end in time after the event");
            return exit!.Value;
        }

        /// <summary>Starts a program in a console window of its own, minimised and without taking the focus.</summary>
        private static class NewConsole
        {
            private const uint NewConsoleFlag = 0x10;
            private const uint UnicodeEnvironment = 0x400;
            private const int UseShowWindow = 0x1;
            private const short ShowMinimizedNoActivate = 7;

            public static int Start(string commandLine, IReadOnlyDictionary<string, string> extra, out nint process)
            {
                var variables = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
                {
                    variables[(string)entry.Key] = (string?)entry.Value ?? "";
                }

                foreach (var pair in extra)
                {
                    variables[pair.Key] = pair.Value;
                }

                // A program started with its Ctrl+C turned off (a test run started from a script may be) hands that on to what it starts;
                // the runner would never see the Ctrl+C, so it is turned on for the program started here.
                SetConsoleCtrlHandler(0, false);
                var block = new StringBuilder();
                foreach (var pair in variables)
                {
                    block.Append(pair.Key).Append('=').Append(pair.Value).Append('\0');
                }

                block.Append('\0');
                var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>(), Flags = UseShowWindow, ShowWindow = ShowMinimizedNoActivate };
                var text = new StringBuilder(commandLine);
                var environment = Marshal.StringToHGlobalUni(block.ToString());
                try
                {
                    if (!CreateProcessW(null, text, 0, 0, false, NewConsoleFlag | UnicodeEnvironment, environment, null, ref startup, out var made))
                    {
                        throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    }

                    process = made.Process;
                    CloseHandle(made.Thread);
                    return made.ProcessId;
                }
                finally
                {
                    Marshal.FreeHGlobal(environment);
                }
            }

            /// <summary>The exit code of the program once it has ended within the time; null while it runs.</summary>
            public static int? Wait(nint process, TimeSpan limit)
            {
                if (WaitForSingleObject(process, (uint)limit.TotalMilliseconds) != 0)
                {
                    return null;
                }

                return GetExitCodeProcess(process, out var code) ? code : throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            }

            public static void Close(nint process)
            {
                CloseHandle(process);
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct StartupInfo
            {
                public int Size;
                public nint Reserved, Desktop, Title;
                public int X, Y, Width, Height, ColumnCount, RowCount, FillAttribute, Flags;
                public short ShowWindow, Reserved2Size;
                public nint Reserved2, Input, Output, Error;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct ProcessInformation
            {
                public nint Process, Thread;
                public int ProcessId, ThreadId;
            }

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool CreateProcessW(
                string? application, StringBuilder commandLine, nint processSecurity, nint threadSecurity,
                [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, nint environment, string? directory,
                ref StartupInfo startup, out ProcessInformation information);

            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool CloseHandle(nint handle);

            [DllImport("kernel32.dll", SetLastError = true)]
            private static extern uint WaitForSingleObject(nint handle, uint milliseconds);

            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool GetExitCodeProcess(nint process, out int code);

            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool SetConsoleCtrlHandler(nint handler, [MarshalAs(UnmanagedType.Bool)] bool add);
        }
    }
}
