using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace Moonwell.Lua.Tests;

/// <summary>
/// The temporary folders the Lua tests make. Each is named with the id of the process that made it
/// (<c>moonwell-cases-4242-x1y2z3</c>), and the first one a run makes sweeps the folders of the same prefixes whose process is no
/// longer running, which a killed or aborted run leaves behind (each holds a copy of the test map's project, hundreds of files).
/// A folder with no process id in its name, or of a process still running, is left alone. The copy <c>LuaScript.Compile</c> makes
/// (<c>moonwell-lua-...</c>) lies inside one of these folders, so it goes with it.
/// </summary>
internal static class TempFolders
{
    /// <summary>The prefixes of the folders the Lua tests make.</summary>
    public static readonly string[] Prefixes = { "moonwell-cases-", "moonwell-cases-game-", "moonwell-pathspeed-", "moonwell-lua-" };

    private static readonly object Gate = new();

    private static bool swept;

    /// <summary>Makes a folder of this run's own in the temporary folder, named <paramref name="prefix"/>, this process's id and a random part; the first call of a run sweeps the folders dead runs left.</summary>
    public static DirectoryInfo Create(string prefix)
    {
        lock (Gate)
        {
            if (!swept)
            {
                swept = true;
                Sweep(Path.GetTempPath());
            }
        }

        return Directory.CreateTempSubdirectory(prefix + Environment.ProcessId + "-");
    }

    /// <summary>Deletes the folders of <paramref name="root"/> named for one of the <see cref="Prefixes"/> and a process id that is not running; a folder that cannot be deleted is left. Returns the folders deleted.</summary>
    public static int Sweep(string root)
    {
        var deleted = 0;
        foreach (var folder in Directory.EnumerateDirectories(root, "moonwell-*"))
        {
            var pid = OwnerOf(Path.GetFileName(folder));
            if (pid == null || IsRunning(pid.Value))
            {
                continue;
            }

            try
            {
                Directory.Delete(folder, true);
                deleted++;
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                // Something in it is held: left for a later run.
            }
        }

        return deleted;
    }

    /// <summary>The process id in a folder's name, or null when the name is not one of the Lua tests' (an older folder, another project's).</summary>
    public static int? OwnerOf(string name)
    {
        foreach (var prefix in Prefixes)
        {
            var match = Regex.Match(name, "^" + Regex.Escape(prefix) + @"(\d{1,10})-");
            if (match.Success && int.TryParse(match.Groups[1].Value, out var pid))
            {
                return pid;
            }
        }

        return null;
    }

    private static bool IsRunning(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
