using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using War3Net.IO.Mpq;
using Xunit;

namespace Moonwell.Build.Tests
{
    public sealed class ArchiveTests : IDisposable
    {
        private readonly TestFolders folders = new TestFolders();

        public void Dispose() => folders.Dispose();

        // A folder that refuses new files, where the old archive can still be deleted: the write of the new one fails.
        [Fact]
        [SupportedOSPlatform("windows")]
        public void a_failed_pack_keeps_the_old_archive()
        {
            var folder = folders.TemporaryFolderOutsideRepository();
            var staged = Directory.CreateDirectory(Path.Combine(folder, "staged")).FullName;
            File.WriteAllText(Path.Combine(staged, "war3map.lua"), "print(1)");
            var output = Directory.CreateDirectory(Path.Combine(folder, "build"));
            var archivePath = Path.Combine(output.FullName, "Map.w3x");
            File.WriteAllText(archivePath, "the old map");

            var refuse = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.CreateFiles, AccessControlType.Deny);
            var security = output.GetAccessControl();
            security.AddAccessRule(refuse);
            output.SetAccessControl(security);
            try
            {
                Assert.ThrowsAny<UnauthorizedAccessException>(() => Archive.Pack(staged, archivePath));
            }
            finally
            {
                security.RemoveAccessRule(refuse);
                output.SetAccessControl(security);
            }

            Assert.Equal(new[] { archivePath }, Directory.GetFiles(output.FullName));
            Assert.Equal("the old map", File.ReadAllText(archivePath));
        }

        // J567: the file the pack wrote to was named by adding .tmp, so a file of the user's by that name was lost.
        [Fact]
        public void a_pack_leaves_a_file_beside_the_output_alone()
        {
            var folder = folders.TemporaryFolderOutsideRepository();
            var staged = Directory.CreateDirectory(Path.Combine(folder, "staged")).FullName;
            File.WriteAllText(Path.Combine(staged, "sample.txt"), "sample");
            var output = Directory.CreateDirectory(Path.Combine(folder, "out")).FullName;
            var archivePath = Path.Combine(output, "Export.w3x");
            var neighbour = archivePath + ".tmp";
            File.WriteAllText(neighbour, "KEEP");

            Archive.Pack(staged, archivePath);

            Assert.Equal("KEEP", File.ReadAllText(neighbour));
            Assert.Equal(new[] { archivePath, neighbour }.OrderBy(file => file), Directory.GetFiles(output).OrderBy(file => file));
            using var archive = MpqArchive.Open(archivePath, true);
            Assert.True(archive.FileExists("sample.txt"));
        }

        // The temporary file is a new one, so it is gone after a pack that fails too, and the old output stays.
        [Fact]
        public void a_pack_that_fails_removes_its_temporary_file_and_keeps_the_neighbour()
        {
            var folder = folders.TemporaryFolderOutsideRepository();
            var staged = Directory.CreateDirectory(Path.Combine(folder, "staged")).FullName;
            File.WriteAllText(Path.Combine(staged, "sample.txt"), "sample");
            var output = Directory.CreateDirectory(Path.Combine(folder, "out")).FullName;
            var archivePath = Path.Combine(output, "Export.w3x");
            File.WriteAllText(archivePath, "the old map");
            File.WriteAllText(archivePath + ".tmp", "KEEP");

            // Locked for reading, so the move over it fails after the archive was written.
            using (new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.ThrowsAny<SystemException>(() => Archive.Pack(staged, archivePath));
            }

            Assert.Equal("the old map", File.ReadAllText(archivePath));
            Assert.Equal("KEEP", File.ReadAllText(archivePath + ".tmp"));
            Assert.Equal(2, Directory.GetFiles(output).Length);
        }
    }
}
