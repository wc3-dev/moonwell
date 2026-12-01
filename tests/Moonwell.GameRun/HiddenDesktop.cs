using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Moonwell.GameRun;

/// <summary>
/// A Windows desktop of this runner's own, never shown: a game started on it draws nothing on the screen and cannot take or
/// lose the focus to the windows of the person at the PC. Windows removes it once its handle is closed and nothing runs on
/// it any more, also when this process ends without closing it. Only the window station's names that start with
/// <see cref="Prefix"/> are ever read.
/// </summary>
public sealed class HiddenDesktop : IDisposable
{
    /// <summary>How the names of this runner's desktops start.</summary>
    public const string Prefix = "Moonwell.GameRun.";

    private const uint AllAccess = 0x10000000;

    private HiddenDesktop(DesktopHandle handle, string name)
    {
        Handle = handle;
        Name = name;
    }

    /// <summary>The desktop's name, which a program is started on by giving it in <c>STARTUPINFO.lpDesktop</c>.</summary>
    public string Name { get; }

    internal DesktopHandle Handle { get; }

    /// <summary>Makes a new desktop on this process's window station, with a name of its own.</summary>
    /// <exception cref="InvalidOperationException">Windows refused it; the message gives its reason.</exception>
    public static HiddenDesktop Create()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new InvalidOperationException("a hidden desktop is made on Windows only");
        }

        var name = Prefix + Guid.NewGuid().ToString("N").Substring(0, 12);
        var handle = CreateDesktopW(name, 0, 0, 0, AllAccess, 0);
        if (handle.IsInvalid)
        {
            throw new InvalidOperationException("cannot make a hidden desktop: " + new Win32Exception(Marshal.GetLastPInvokeError()).Message);
        }

        return new HiddenDesktop(handle, name);
    }

    /// <summary>The names of the desktops of this runner (any run's) on this process's window station now.</summary>
    public static IReadOnlyList<string> Ours()
    {
        var names = new List<string>();
        if (!OperatingSystem.IsWindows())
        {
            return names;
        }

        EnumDesktopsW(
            GetProcessWindowStation(),
            (name, _) =>
            {
                if (name.StartsWith(Prefix, StringComparison.Ordinal))
                {
                    names.Add(name);
                }

                return true;
            },
            0);
        return names;
    }

    /// <summary>Waits up to the limit for Windows to remove this desktop once it is closed, and says whether it did.</summary>
    public bool WaitGone(TimeSpan limit)
    {
        var waited = Stopwatch.StartNew();
        while (Ours().Contains(Name))
        {
            if (waited.Elapsed >= limit)
            {
                return false;
            }

            Thread.Sleep(100);
        }

        return true;
    }

    /// <summary>Closes this runner's handle to the desktop; Windows removes it once nothing runs on it.</summary>
    public void Dispose()
    {
        Handle.Dispose();
    }

    internal sealed class DesktopHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public DesktopHandle()
            : base(ownsHandle: true)
        {
        }

        protected override bool ReleaseHandle()
        {
            return CloseDesktop(handle);
        }
    }

    private delegate bool NameVisitor([MarshalAs(UnmanagedType.LPWStr)] string name, nint state);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern DesktopHandle CreateDesktopW(string name, nint device, nint mode, uint flags, uint access, nint security);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseDesktop(nint desktop);

    [DllImport("user32.dll")]
    private static extern nint GetProcessWindowStation();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDesktopsW(nint station, NameVisitor visitor, nint state);
}
