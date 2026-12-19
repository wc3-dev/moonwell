using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Moonwell.GameRun;

/// <summary>A process of the game's name, as one look saw it.</summary>
/// <param name="Id">Its id.</param>
/// <param name="ParentId">The id of the process that started it; null when Windows does not say.</param>
/// <param name="Started">When it started, in UTC; null when Windows does not say.</param>
/// <param name="Path">The program's full path; null when Windows does not say.</param>
/// <param name="ParentName">The name of its parent's program, when the parent runs and Windows says.</param>
public sealed record SeenProcess(int Id, int? ParentId, DateTime? Started, string? Path, string? ParentName = null)
{
    /// <summary>The process as one line to say: its id, parent, start time and path, each "not known" when Windows does not say.</summary>
    public string Describe()
    {
        var parent = ParentId is { } id ? string.Create(CultureInfo.InvariantCulture, $"{id}{(ParentName != null ? $" ({ParentName})" : "")}") : "not known";
        var started = Started is { } at ? at.ToString("HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture) : "not known";
        return string.Create(CultureInfo.InvariantCulture, $"process {Id}, parent {parent}, started {started}, path {Path ?? "not known"}");
    }
}

/// <summary>What one look at the game's processes made of them.</summary>
/// <param name="Another">Whether a real second game runs: this run tells nothing.</param>
/// <param name="Notes">What was seen and how each process was judged, to say; empty when only the run's own processes were there.</param>
public sealed record OtherGameLook(bool Another, IReadOnlyList<string> Notes);

/// <summary>
/// Tells the run's own processes of the game's name from a second game, by what can be known of each: the processes of the run's job, the
/// ones that were in it at an earlier look (one that ended may still be listed), a process started by one of those, and the time it
/// started. A process of the game's name that is none of those and started before the run's game is another game at once (a reused id cannot
/// give that). One that started after it and is tied to nothing of ours is not counted at its first sight: a restart the game makes
/// through another program, or a process that is listed after it has gone, is gone at the next look; one that is still there is another game.
/// The runner never ends it.
/// </summary>
public sealed class OtherGameCheck
{
    private readonly int gameId;
    private readonly DateTime gameStarted;
    private readonly HashSet<int> ours = new();
    private readonly Dictionary<int, DateTime?> pending = new();
    private readonly HashSet<int> told = new();

    /// <summary>Makes the check of one run's game.</summary>
    /// <param name="gameId">The id of the game's own process.</param>
    /// <param name="gameStarted">When the runner began to start the game, in UTC: a process that started before is not ours.</param>
    public OtherGameCheck(int gameId, DateTime gameStarted)
    {
        this.gameId = gameId;
        this.gameStarted = gameStarted;
        ours.Add(gameId);
    }

    /// <summary>Judges the processes of the game's name that run now.</summary>
    /// <param name="seen">The processes of the game's name, read before the job's list so that one the job gains meanwhile is in the list.</param>
    /// <param name="jobIds">The ids of the run's job's processes, read after <paramref name="seen"/>.</param>
    public OtherGameLook Look(IReadOnlyList<SeenProcess> seen, IReadOnlyCollection<int> jobIds)
    {
        foreach (var id in jobIds)
        {
            ours.Add(id);
        }

        var notes = new List<string>();
        var another = false;
        var still = new Dictionary<int, DateTime?>();

        // Children first: a process started by one of ours (or by a child of ours, in any order the list gives) is ours.
        var unsettled = seen.Where(process => !ours.Contains(process.Id)).ToList();
        bool grew;
        do
        {
            grew = false;
            foreach (var process in unsettled.ToList())
            {
                if (process.ParentId is { } parent && ours.Contains(parent))
                {
                    ours.Add(process.Id);
                    unsettled.Remove(process);
                    grew = true;
                    if (told.Add(process.Id))
                    {
                        notes.Add($"a process of the game's name was started by one of the run's own, so it is ours: {process.Describe()}");
                    }
                }
            }
        }
        while (grew);

        foreach (var process in unsettled)
        {
            if (process.Started is { } at && at < gameStarted)
            {
                another = true;
                notes.Add($"a process of the game's name started before this run's game, so it is another game: {process.Describe()}");
            }
            else if (pending.TryGetValue(process.Id, out var first) && first == process.Started)
            {
                another = true;
                notes.Add($"a process of the game's name tied to nothing of ours was there at two looks in a row, so it is another game: {process.Describe()}");
            }
            else
            {
                still[process.Id] = process.Started;
                notes.Add($"a process of the game's name tied to nothing of ours is seen; it counts as another game if it is still there at the next look: {process.Describe()}");
            }
        }

        foreach (var gone in pending.Keys.Where(id => !still.ContainsKey(id) && !ours.Contains(id) && seen.All(process => process.Id != id)))
        {
            notes.Add(string.Create(CultureInfo.InvariantCulture, $"process {gone}, seen at the look before and tied to nothing of ours, is gone: not counted as another game"));
        }

        pending.Clear();
        foreach (var pair in still)
        {
            pending[pair.Key] = pair.Value;
        }

        return new OtherGameLook(another, notes);
    }

    /// <summary>The processes of the given name that run now, each with what Windows says of it; one that has ended is left out.</summary>
    public static IReadOnlyList<SeenProcess> ReadNamed(string name)
    {
        var seen = new List<SeenProcess>();
        foreach (var process in Process.GetProcessesByName(name))
        {
            using (process)
            {
                try
                {
                    if (process.HasExited)
                    {
                        continue;
                    }
                }
                catch (Win32Exception)
                {
                    // Windows does not say whether it has ended: it counts as running.
                }

                seen.Add(Read(process));
            }
        }

        return seen;
    }

    /// <summary>The process as a line to say, with what Windows says of it.</summary>
    public static string Describe(Process process)
    {
        return Read(process).Describe();
    }

    private static SeenProcess Read(Process process)
    {
        DateTime? started = null;
        try
        {
            started = process.StartTime.ToUniversalTime();
        }
        catch (Exception problem) when (problem is Win32Exception or InvalidOperationException)
        {
            // Not read: the start is not known.
        }

        var (parent, path) = OperatingSystem.IsWindows() ? Native.Read(process.Id) : (null, null);
        string? parentName = null;
        if (parent is { } parentId)
        {
            try
            {
                using var other = Process.GetProcessById(parentId);
                parentName = other.ProcessName;
            }
            catch (Exception problem) when (problem is ArgumentException or InvalidOperationException or Win32Exception)
            {
                // The parent has ended (its id may be another program's now): no name.
            }
        }

        return new SeenProcess(process.Id, parent, started, path, parentName);
    }

    private static class Native
    {
        private const uint QueryLimitedInformation = 0x1000;

        public static (int? Parent, string? Path) Read(int id)
        {
            var handle = OpenProcess(QueryLimitedInformation, false, id);
            if (handle == 0)
            {
                return (null, null);
            }

            try
            {
                int? parent = null;
                var info = new BasicInformation();
                if (NtQueryInformationProcess(handle, 0, ref info, Marshal.SizeOf<BasicInformation>(), out _) == 0)
                {
                    parent = (int)info.InheritedFromUniqueProcessId;
                }

                string? path = null;
                var text = new StringBuilder(1024);
                var size = text.Capacity;
                if (QueryFullProcessImageNameW(handle, 0, text, ref size))
                {
                    path = text.ToString(0, size);
                }

                return (parent, path);
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BasicInformation
        {
            public nint ExitStatus;
            public nint PebBaseAddress;
            public nint AffinityMask;
            public nint BasePriority;
            public nint UniqueProcessId;
            public nint InheritedFromUniqueProcessId;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int id);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(nint handle);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryFullProcessImageNameW(nint process, uint flags, StringBuilder name, ref int size);

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(nint process, int kind, ref BasicInformation information, int size, out int returned);
    }
}
