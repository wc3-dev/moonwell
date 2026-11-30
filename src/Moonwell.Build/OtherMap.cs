using War3Net.IO.Mpq;

namespace Moonwell.Build
{
    /// <summary>
    /// The files of a map that is not the project's, an archive or a folder, read one by one. A name is looked up among the
    /// map's own files, so one out of the map's data reaches nothing outside it.
    /// </summary>
    internal sealed class OtherMap : IDisposable
    {
        private readonly string source;
        private readonly MpqArchive? archive;
        private readonly Dictionary<string, string> files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private OtherMap(string source, MpqArchive? archive)
        {
            this.source = source;
            this.archive = archive;
            Name = Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(source)));
            if (archive != null)
            {
                Names = Enumerable.Range(0, archive.Count).Select(i => archive[i].FileName).OfType<string>().ToList();
                return;
            }

            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                files[Path.GetRelativePath(source, file).Replace('/', '\\')] = file;
            }

            Names = files.Keys.ToList();
        }

        /// <summary>The map's file or folder name, for messages.</summary>
        public string Name { get; }

        /// <summary>The names the map gives its files; a protected map hides some, which <see cref="Has"/> still finds.</summary>
        public IReadOnlyList<string> Names { get; }

        /// <summary>Opens a map.</summary>
        /// <param name="source">A <c>.w3x</c> or <c>.w3m</c> archive, or a map saved as a folder.</param>
        /// <exception cref="BuildException">There is no map there, or it cannot be read.</exception>
        public static OtherMap Open(string source)
        {
            return new OtherMap(source, Directory.Exists(source) ? null : OldMapImport.OpenArchive(source));
        }

        /// <summary>Whether the map has a file of this name.</summary>
        public bool Has(string name) => archive?.FileExists(name) ?? files.ContainsKey(name);

        /// <summary>A file's bytes; null when the map has none of this name.</summary>
        /// <exception cref="BuildException">The file cannot be read.</exception>
        public byte[]? Read(string name)
        {
            try
            {
                if (archive == null)
                {
                    return files.TryGetValue(name, out var path) ? File.ReadAllBytes(path) : null;
                }

                if (!archive.TryOpenFile(name, out var stream))
                {
                    return null;
                }

                using (stream)
                using (var bytes = new MemoryStream())
                {
                    stream.CopyTo(bytes);
                    return bytes.ToArray();
                }
            }
            catch (Exception failure)
            {
                throw new BuildException($"cannot read {name} in {source}: {failure.Message}");
            }
        }

        /// <summary>A file as War3Net reads it; null when the map has none of this name.</summary>
        /// <exception cref="BuildException">The file cannot be read.</exception>
        public T? Parse<T>(string name, Func<BinaryReader, T> parse)
            where T : class
        {
            if (Read(name) is not { } bytes)
            {
                return null;
            }

            try
            {
                using var reader = new BinaryReader(new MemoryStream(bytes));
                return parse(reader);
            }
            catch (Exception failure)
            {
                throw new BuildException($"cannot read {name} in {source}: {failure.Message}");
            }
        }

        public void Dispose() => archive?.Dispose();
    }
}
