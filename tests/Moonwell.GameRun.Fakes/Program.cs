using System.Globalization;
using System.Runtime.InteropServices;

// With no first argument it is a game: it writes the settings the way a game does when it logs in, and runs until it is ended.
//   MOONWELL_FAKE_SETTINGS  the file to write; MOONWELL_FAKE_CONTENT  the text to write to it.
// "ctrl-c <pid>" sends a Ctrl+C to the console of the process, as a person's keys do.
// "close <pid>" closes the console of the process the way its window's close button does.
// It exits 0 when it sent, and 1 when it could not, with the reason in the file named by MOONWELL_FAKE_SAID.
if (args.Length == 2 && args[0] is "ctrl-c" or "close")
{
    return Send(args[0], int.Parse(args[1], CultureInfo.InvariantCulture));
}

var settings = Environment.GetEnvironmentVariable("MOONWELL_FAKE_SETTINGS");
if (settings != null)
{
    File.WriteAllText(settings, Environment.GetEnvironmentVariable("MOONWELL_FAKE_CONTENT") ?? "");
}

Thread.Sleep(Timeout.Infinite);
return 0;

static int Send(string what, int pid)
{
    FreeConsole();
    if (!AttachConsole((uint)pid))
    {
        return Fail($"AttachConsole({pid}) failed: {Marshal.GetLastPInvokeError()}");
    }

    if (what == "ctrl-c")
    {
        // This process takes none of it itself; group 0 is every process on the console.
        SetConsoleCtrlHandler(0, true);
        if (!GenerateConsoleCtrlEvent(0, 0))
        {
            return Fail($"GenerateConsoleCtrlEvent failed: {Marshal.GetLastPInvokeError()}");
        }
    }
    else
    {
        var window = GetConsoleWindow();
        if (window == 0)
        {
            return Fail("the console has no window");
        }

        if (!PostMessageW(window, 0x0010, 0, 0))
        {
            return Fail($"PostMessage(WM_CLOSE) failed: {Marshal.GetLastPInvokeError()}");
        }
    }

    // The event is delivered to the others on their own threads: stay attached a moment.
    Thread.Sleep(1000);
    FreeConsole();
    return 0;
}

static int Fail(string text)
{
    var said = Environment.GetEnvironmentVariable("MOONWELL_FAKE_SAID");
    if (said != null)
    {
        File.WriteAllText(said, text);
    }

    return 1;
}

[DllImport("kernel32.dll", SetLastError = true)]
static extern bool FreeConsole();

[DllImport("kernel32.dll", SetLastError = true)]
static extern bool AttachConsole(uint processId);

[DllImport("kernel32.dll", SetLastError = true)]
static extern bool SetConsoleCtrlHandler(nint handler, bool add);

[DllImport("kernel32.dll", SetLastError = true)]
static extern bool GenerateConsoleCtrlEvent(uint kind, uint group);

[DllImport("kernel32.dll")]
static extern nint GetConsoleWindow();

[DllImport("user32.dll", SetLastError = true)]
static extern bool PostMessageW(nint window, uint message, nuint wide, nint value);
