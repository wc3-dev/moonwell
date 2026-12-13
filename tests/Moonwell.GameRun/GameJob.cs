using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Moonwell.GameRun;

/// <summary>A key the runner posts to the game's window.</summary>
public enum GameKey
{
    /// <summary>Gets the loading screen past, which waits for a key.</summary>
    Space = 0x20,

    /// <summary>Opens the game's menu.</summary>
    F10 = 0x79,

    /// <summary>Closes the menu and returns to the game.</summary>
    Escape = 0x1B,

    /// <summary>The game's own screenshot key (Print Screen, <c>VK_SNAPSHOT</c>): the game writes the picture it renders to its ScreenShots folder.</summary>
    Snapshot = 0x2C,
}

/// <summary>
/// A game this runner started, and everything it started in turn, in one Windows job: the process is made suspended, put in
/// the job and only then let run, so nothing it starts is outside the job, and ending the job ends them all (a game that
/// ends by itself leaves its BlizzardBrowser processes running otherwise, game facts). The job also ends them when this
/// process ends, however it ends.
/// </summary>
public sealed class GameJob : IDisposable
{
    private const uint CreateSuspended = 0x4;
    private const int ExtendedLimitInformation = 9;
    private const int BasicProcessIdList = 3;
    private const uint KillOnJobClose = 0x2000;
    private const uint KeyDown = 0x100;
    private const uint KeyUp = 0x101;
    private const uint OwnerOf = 4;
    private const uint RenderFullContent = 2;
    private const uint NoZOrder = 0x4;
    private const uint NoMove = 0x2;
    private const uint NoActivate = 0x10;
    private const uint AsyncWindowPos = 0x4000;
    private static readonly nint PerMonitorAwareV2 = -4;

    private readonly SafeFileHandle job;
    private readonly SafeProcessHandle process;
    private readonly HiddenDesktop? desktop;
    private readonly object gate = new();

    private GameJob(SafeFileHandle job, SafeProcessHandle process, int processId, HiddenDesktop? desktop)
    {
        this.job = job;
        this.process = process;
        this.desktop = desktop;
        ProcessId = processId;
    }

    /// <summary>The name of the program the game opens its crash dialog with (game facts, 3.0.1.24371).</summary>
    public const string CrashDialog = "BlizzardError";

    /// <summary>The id of the game's own process.</summary>
    public int ProcessId { get; }

    /// <summary>
    /// Whether one of the job's processes is the game's crash dialog. It is in the job, as the game starts it, and stays open
    /// after the game has ended until the job is ended.
    /// </summary>
    public bool CrashDialogOpen => ProcessIds.Any(id => IsNamed(id, CrashDialog));

    /// <summary>Whether the game's own process has ended.</summary>
    public bool HasExited => process.IsClosed || WaitForSingleObject(process, 0) == 0;

    /// <summary>
    /// What has the focus now: the game's own process's window, another window, or not known (no foreground window, or
    /// Windows does not say whose it is). It only reads: no window's title, program or process is kept. It is read on this
    /// process's desktop, the one on the screen, also when the game plays on a hidden one.
    /// </summary>
    public GameFocus Focus
    {
        get
        {
            var window = GetForegroundWindow();
            return window == 0 || GetWindowThreadProcessId(window, out var owner) == 0 ? GameFocus.NotKnown
                : owner == ProcessId ? GameFocus.Game
                : GameFocus.Another;
        }
    }

    /// <summary>The ids of the job's processes that run now: the game and what it started.</summary>
    public IReadOnlyList<int> ProcessIds
    {
        get
        {
            if (job.IsClosed)
            {
                return Array.Empty<int>();
            }

            var list = new ProcessIdList { Ids = new nuint[ProcessIdList.Room] };
            return QueryInformationJobObject(job, BasicProcessIdList, ref list, Marshal.SizeOf<ProcessIdList>(), 0)
                ? list.Ids.Take((int)list.Listed).Select(id => (int)id).ToList()
                : Array.Empty<int>();
        }
    }

    /// <summary>Starts the program with the arguments, in its own folder, inside a new job, on the desktop given or this process's own.</summary>
    /// <exception cref="InvalidOperationException">Windows refused one of the calls; the message gives its reason.</exception>
    public static GameJob Start(string program, string arguments, HiddenDesktop? desktop = null)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new InvalidOperationException("the game runs on Windows only");
        }

        var job = CreateJobObjectW(0, null);
        var limits = new ExtendedLimits { Basic = { LimitFlags = KillOnJobClose } };
        if (job.IsInvalid || !SetInformationJobObject(job, ExtendedLimitInformation, ref limits, Marshal.SizeOf<ExtendedLimits>()))
        {
            throw Refused(program, job);
        }

        var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>(), Desktop = desktop == null ? 0 : Marshal.StringToHGlobalUni(desktop.Name) };
        var commandLine = new StringBuilder($"\"{program}\" {arguments}");
        var folder = Path.GetDirectoryName(program);
        ProcessInformation made;
        try
        {
            if (!CreateProcessW(null, commandLine, 0, 0, false, CreateSuspended, 0, string.IsNullOrEmpty(folder) ? null : folder, ref startup, out made))
            {
                throw Refused(program, job);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(startup.Desktop);
        }

        var process = new SafeProcessHandle(made.Process, ownsHandle: true);
        try
        {
            if (!AssignProcessToJobObject(job, made.Process))
            {
                var refused = Refused(program, job);
                TerminateProcess(made.Process, 1);
                process.Dispose();
                throw refused;
            }

            ResumeThread(made.Thread);
            return new GameJob(job, process, made.ProcessId, desktop);
        }
        finally
        {
            CloseHandle(made.Thread);
        }
    }

    /// <summary>
    /// What a key message carries besides the key: a count of one, the key's scan code (bits 16 to 23), the extended-key bit (24) for a
    /// scan code of 0x100 and over (Print Screen's is 0x137), and for a release the two bits that say so (30 and 31).
    /// </summary>
    /// <returns>The values of the press's and the release's lParam.</returns>
    public static (nint Down, nint Up) KeyMessage(GameKey key)
    {
        var scan = key switch { GameKey.Space => 0x39, GameKey.F10 => 0x44, GameKey.Snapshot => 0x137, _ => 0x01 };
        var extended = scan > 0xFF ? 1 << 24 : 0;
        nint down = 1 | ((scan & 0xFF) << 16) | extended;
        nint up = down | unchecked((nint)0xC0000000);
        return (down, up);
    }

    /// <summary>
    /// Posts a press and a release of the key to the game's own shown top windows, without giving them the focus. They are
    /// looked for on the game's desktop: a hidden one's windows are not among this process's desktop's.
    /// </summary>
    /// <returns>False when the game has no such window (yet, or any more).</returns>
    public bool PostKey(GameKey key)
    {
        if (HasExited)
        {
            return false;
        }

        var (down, up) = KeyMessage(key);
        var posted = false;
        WindowVisitor visit = (window, _) =>
        {
            GetWindowThreadProcessId(window, out var owner);
            if (owner == ProcessId && IsWindowVisible(window) && GetWindow(window, OwnerOf) == 0)
            {
                PostMessageW(window, KeyDown, (nuint)key, down);
                PostMessageW(window, KeyUp, (nuint)key, up);
                posted = true;
            }

            return true;
        };
        if (desktop == null)
        {
            EnumWindows(visit, 0);
        }
        else
        {
            EnumDesktopWindows(desktop.Handle, visit, 0);
        }

        return posted;
    }

    /// <summary>
    /// A picture of the game's own largest shown top window (<c>PrintWindow</c> with <c>PW_RENDERFULLCONTENT</c>), whole with its frame; the
    /// picture says where the window's client area is in it.
    /// Only a window of the game's own process is ever drawn: never the screen or another program's window. On a hidden desktop
    /// the game's picture is black inside its frame (game facts, 3.0.1.24371). Not checked in the game for this runner.
    /// </summary>
    /// <returns>The picture, or null when the game has no such window (yet, or any more) or Windows would not draw it.</returns>
    public WindowPicture? Snapshot()
    {
        if (HasExited || !OperatingSystem.IsWindows())
        {
            return null;
        }

        var best = MainWindow();
        if (best == 0 || !GetWindowRect(best, out var size))
        {
            return null;
        }

        var width = size.Right - size.Left;
        var height = size.Bottom - size.Top;
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        var header = new BitmapHeader { Size = Marshal.SizeOf<BitmapHeader>(), Width = width, Height = -height, Planes = 1, BitCount = 32 };
        var memory = CreateCompatibleDC(0);
        if (memory == 0)
        {
            return null;
        }

        try
        {
            var bitmap = CreateDIBSection(memory, ref header, 0, out var bits, 0, 0);
            if (bitmap == 0 || bits == 0)
            {
                return null;
            }

            try
            {
                var old = SelectObject(memory, bitmap);
                var drawn = PrintWindow(best, memory, RenderFullContent);
                SelectObject(memory, old);
                if (!drawn)
                {
                    return null;
                }

                var pixels = new byte[width * height * 4];
                Marshal.Copy(bits, pixels, 0, pixels.Length);
                return new WindowPicture(width, height, pixels) { Client = ClientIn(best, size) };
            }
            finally
            {
                DeleteObject(bitmap);
            }
        }
        finally
        {
            DeleteDC(memory);
        }
    }

    // Where the window's client area is within its picture; null when Windows does not say.
    private static PictureRect? ClientIn(nint window, WindowRect outer)
    {
        var origin = new Point();
        return GetClientRect(window, out var client) && ClientToScreen(window, ref origin)
            ? new PictureRect(origin.X - outer.Left, origin.Y - outer.Top, client.Right - client.Left, client.Bottom - client.Top)
            : null;
    }

    /// <summary>
    /// The game's own largest shown top window, on the game's desktop; 0 when it has none (yet, or any more).
    /// </summary>
    private nint MainWindow()
    {
        nint best = 0;
        var bestArea = 0L;
        WindowVisitor visit = (window, _) =>
        {
            GetWindowThreadProcessId(window, out var owner);
            if (owner == ProcessId && IsWindowVisible(window) && GetWindow(window, OwnerOf) == 0 && GetWindowRect(window, out var rect))
            {
                var area = (long)(rect.Right - rect.Left) * (rect.Bottom - rect.Top);
                if (area > bestArea)
                {
                    best = window;
                    bestArea = area;
                }
            }

            return true;
        };
        if (desktop == null)
        {
            EnumWindows(visit, 0);
        }
        else
        {
            EnumDesktopWindows(desktop.Handle, visit, 0);
        }

        return best;
    }

    /// <summary>
    /// What the game's main window measures now, in the screen's own pixels (the call is made per-monitor DPI aware, so a scaled
    /// screen does not shrink what is read). Null when the game has no such window yet or it is minimised.
    /// </summary>
    public WindowReading? ReadWindow()
    {
        if (HasExited || !OperatingSystem.IsWindows())
        {
            return null;
        }

        var window = MainWindow();
        if (window == 0)
        {
            return null;
        }

        var before = Aware();
        try
        {
            return IsIconic(window) || !GetWindowRect(window, out var outer) || !GetClientRect(window, out var client)
                ? null
                : new WindowReading(outer.Right - outer.Left, outer.Bottom - outer.Top, client.Right - client.Left, client.Bottom - client.Top);
        }
        finally
        {
            Restore(before);
        }
    }

    /// <summary>
    /// Sets the size of the game's main window with its frame, without moving, raising or waiting for the game to handle it.
    /// </summary>
    /// <returns>False when the game has no window or Windows refused the call.</returns>
    public bool SetWindowOuter(WindowSize outer)
    {
        if (HasExited || !OperatingSystem.IsWindows())
        {
            return false;
        }

        var window = MainWindow();
        if (window == 0)
        {
            return false;
        }

        var before = Aware();
        try
        {
            return SetWindowPos(window, 0, 0, 0, outer.Width, outer.Height, NoMove | NoZOrder | NoActivate | AsyncWindowPos);
        }
        finally
        {
            Restore(before);
        }
    }

    // Makes this thread per-monitor DPI aware (v2) for the call, so the sizes read and set are the screen's pixels; the old context, or 0 when it cannot be.
    private static nint Aware()
    {
        try
        {
            return SetThreadDpiAwarenessContext(PerMonitorAwareV2);
        }
        catch (EntryPointNotFoundException)
        {
            return 0;
        }
    }

    private static void Restore(nint before)
    {
        if (before != 0)
        {
            SetThreadDpiAwarenessContext(before);
        }
    }

    // Whether the process with the id runs the named program; false when it has ended or Windows does not say.
    private static bool IsNamed(int id, string name)
    {
        try
        {
            using var running = System.Diagnostics.Process.GetProcessById(id);
            return string.Equals(running.ProcessName, name, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception problem) when (problem is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Ends the game and everything it started, and waits up to 30 s for them all to be gone: a desktop they used stays until
    /// the last has, and a browser process of the game's was seen to take 15 s to end. It may be called from another thread, as
    /// a process that is going down does, and does nothing once the job is disposed.
    /// </summary>
    public void Stop()
    {
        lock (gate)
        {
            if (job.IsClosed)
            {
                return;
            }

            var waited = System.Diagnostics.Stopwatch.StartNew();
            TerminateJobObject(job, 1);
            WaitForSingleObject(process, 10000);
            while (ProcessIds.Count > 0 && waited.Elapsed < TimeSpan.FromSeconds(30))
            {
                Thread.Sleep(100);
            }
        }
    }

    /// <summary>Ends the game and everything it started (<see cref="Stop"/>) and lets go of the job.</summary>
    public void Dispose()
    {
        lock (gate)
        {
            if (job.IsClosed)
            {
                return;
            }

            Stop();
            job.Dispose();
            process.Dispose();
        }
    }

    private static InvalidOperationException Refused(string program, SafeFileHandle job)
    {
        var reason = new Win32Exception(Marshal.GetLastPInvokeError()).Message;
        job.Dispose();
        return new InvalidOperationException($"cannot start {program}: {reason}");
    }

    private delegate bool WindowVisitor(nint window, nint state);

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

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass, SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperations, WriteOperations, OtherOperations, ReadBytes, WriteBytes, OtherBytes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimits
    {
        public BasicLimits Basic;
        public IoCounters Io;
        public nuint ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }

    // A job's processes: how many there are, how many ids follow, and the ids.
    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessIdList
    {
        public const int Room = 256;

        public uint Assigned, Listed;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = Room)]
        public nuint[] Ids;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessW(
        string? application, StringBuilder commandLine, nint processSecurity, nint threadSecurity,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, nint environment, string? directory,
        ref StartupInfo startup, out ProcessInformation information);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateJobObjectW(nint security, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int kind, ref ExtendedLimits limits, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryInformationJobObject(SafeFileHandle job, int kind, ref ProcessIdList list, int size, nint returned);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, nint process);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TerminateJobObject(SafeFileHandle job, uint exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TerminateProcess(nint process, uint exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint ResumeThread(nint thread);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(nint handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(WindowVisitor visitor, nint state);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDesktopWindows(HiddenDesktop.DesktopHandle desktop, WindowVisitor visitor, nint state);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out int processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint window);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint window, uint relation);

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowRect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapHeader
    {
        public int Size, Width, Height;
        public short Planes, BitCount;
        public int Compression, ImageSize, XPixelsPerMeter, YPixelsPerMeter, ColorsUsed, ColorsImportant;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint window, out WindowRect rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetClientRect(nint window, out WindowRect rect);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X, Y;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ClientToScreen(nint window, ref Point point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint window);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern nint SetThreadDpiAwarenessContext(nint context);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PrintWindow(nint window, nint deviceContext, uint flags);

    [DllImport("gdi32.dll")]
    private static extern nint CreateCompatibleDC(nint deviceContext);

    [DllImport("gdi32.dll")]
    private static extern nint CreateDIBSection(nint deviceContext, ref BitmapHeader header, uint usage, out nint bits, nint section, uint offset);

    [DllImport("gdi32.dll")]
    private static extern nint SelectObject(nint deviceContext, nint item);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(nint item);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(nint deviceContext);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(nint window, uint message, nuint wide, nint value);
}
