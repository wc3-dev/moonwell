using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Moonwell.Lua.Tests;

public class TempFoldersTests
{
    [Fact]
    public void A_folder_of_a_dead_process_is_swept_and_the_others_are_kept()
    {
        var root = Directory.CreateTempSubdirectory("moonwell-sweeptest-").FullName;
        try
        {
            var dead = DeadProcessId();
            var self = Environment.ProcessId;
            var swept = new[]
            {
                "moonwell-cases-" + dead + "-abc",
                "moonwell-cases-game-" + dead + "-abc",
                "moonwell-pathspeed-" + dead + "-abc",
                "moonwell-lua-" + dead + "-abc",
            };
            var kept = new[]
            {
                "moonwell-cases-" + self + "-abc",
                "moonwell-cases-game-" + self + "-abc",
                "moonwell-pathspeed-" + self + "-abc",
                // No process id in the name: an older folder of the Lua tests, and other projects' folders.
                "moonwell-cases-052gxyjy.neo",
                "moonwell-build-tests",
                "moonwell-samplebuilds-cc4586c642ed4f17bba5ba8d99b5bf27",
                "other-" + dead + "-abc",
            };
            foreach (var name in swept.Concat(kept))
            {
                Directory.CreateDirectory(Path.Combine(root, name, "inner"));
                File.WriteAllText(Path.Combine(root, name, "inner", "file.txt"), "x");
            }

            Assert.Equal(swept.Length, TempFolders.Sweep(root));

            foreach (var name in swept)
            {
                Assert.False(Directory.Exists(Path.Combine(root, name)), name + " was kept");
            }

            foreach (var name in kept)
            {
                Assert.True(Directory.Exists(Path.Combine(root, name)), name + " was swept");
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void A_folder_a_run_makes_names_its_process_and_survives_the_sweep()
    {
        var folder = TempFolders.Create("moonwell-cases-");
        try
        {
            Assert.Equal(Environment.ProcessId, TempFolders.OwnerOf(folder.Name));
            Assert.StartsWith("moonwell-cases-" + Environment.ProcessId + "-", folder.Name);
            TempFolders.Sweep(Path.GetTempPath());
            Assert.True(Directory.Exists(folder.FullName));
        }
        finally
        {
            folder.Delete(true);
        }
    }

    [Theory]
    [InlineData("moonwell-cases-12-x", 12)]
    [InlineData("moonwell-cases-game-34-x", 34)]
    [InlineData("moonwell-pathspeed-56-x", 56)]
    [InlineData("moonwell-lua-78-x", 78)]
    [InlineData("moonwell-cases-game-x", null)]
    [InlineData("moonwell-cases-052gxyjy.neo", null)]
    [InlineData("moonwell-cases-12", null)]
    public void The_owner_is_read_from_the_name(string name, int? owner)
    {
        Assert.Equal(owner, TempFolders.OwnerOf(name));
    }

    // An id no process has: the first of a run of high ones that Process cannot open.
    private static int DeadProcessId()
    {
        for (var pid = 2_000_000_000; pid > 1_900_000_000; pid--)
        {
            try
            {
                using var process = Process.GetProcessById(pid);
            }
            catch (ArgumentException)
            {
                return pid;
            }
        }

        throw new InvalidOperationException("no free process id found");
    }
}
