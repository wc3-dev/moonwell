using War3Net.IO.Mpq;

namespace Moonwell.Build
{
    /// <summary>Packs the staged map folder into a map archive.</summary>
    public static class Archive
    {
        /// <summary>Packs every file under the staged folder, byte for byte, with names that use <c>\</c> as the separator.</summary>
        /// <param name="stagedFolder">The staged map folder.</param>
        /// <param name="archivePath">The archive to write; replaced if it exists.</param>
        public static void Pack(string stagedFolder, string archivePath)
        {
            var streams = new List<FileStream>();
            try
            {
                var builder = new MpqArchiveBuilder();
                var files = Directory.GetFiles(stagedFolder, "*", SearchOption.AllDirectories)
                    .Select(file => Path.GetRelativePath(stagedFolder, file))
                    .OrderBy(file => file, StringComparer.Ordinal);
                foreach (var file in files)
                {
                    var stream = File.OpenRead(Path.Combine(stagedFolder, file));
                    streams.Add(stream);
                    builder.AddFile(MpqFile.New(stream, file.Replace('/', '\\')));
                }

                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(archivePath))!);

                // Written beside it first, so a save that fails keeps the old archive. The name is new, so no file of the
                // user's is overwritten, and it is on the output's volume, so the move is a rename.
                var written = TemporaryPath(archivePath);
                try
                {
                    builder.SaveTo(written, new MpqArchiveCreateOptions
                    {
                        ListFileCreateMode = MpqFileCreateMode.Overwrite,
                        AttributesCreateMode = MpqFileCreateMode.Prune,
                        BlockSize = 3,
                    });
                    File.Move(written, archivePath, true);
                }
                catch
                {
                    File.Delete(written);
                    throw;
                }
            }
            finally
            {
                foreach (var stream in streams)
                {
                    stream.Dispose();
                }
            }
        }

        /// <summary>The name the pack writes to before it moves the archive into place: beside the archive, and never an existing file's.</summary>
        private static string TemporaryPath(string archivePath)
        {
            var full = Path.GetFullPath(archivePath);
            return Path.Combine(Path.GetDirectoryName(full)!, $"{Path.GetFileName(full)}.{Guid.NewGuid():N}{TemporarySuffix}");
        }

        /// <summary>Whether <paramref name="path"/> is a file the pack of <paramref name="archivePath"/> writes to before it moves it into place.</summary>
        public static bool IsTemporaryOf(string archivePath, string path)
        {
            var full = Path.GetFullPath(archivePath);
            var other = Path.GetFullPath(path);
            var name = Path.GetFileName(full) + ".";
            return string.Equals(Path.GetDirectoryName(full), Path.GetDirectoryName(other), StringComparison.OrdinalIgnoreCase)
                && Path.GetFileName(other).StartsWith(name, StringComparison.OrdinalIgnoreCase)
                && other.EndsWith(TemporarySuffix, StringComparison.OrdinalIgnoreCase);
        }

        private const string TemporarySuffix = ".moonwell-tmp";
    }
}
