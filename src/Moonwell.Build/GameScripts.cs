using Moonwell.GameData;

namespace Moonwell.Build
{
    /// <summary>
    /// The game's common.j and Blizzard.j, which CSharp.lua reads to compile the map's main and config. They are read from
    /// the install's storage once for each build of the game, as opening it takes most of a second, and kept in a folder
    /// named for that build.
    /// </summary>
    internal static class GameScripts
    {
        private const string Common = "common.j";
        private const string Blizzard = "Blizzard.j";

        /// <summary>The environment variable that names the folder holding a folder for each build of the game.</summary>
        public const string Variable = "MOONWELL_SCRIPTS";

        /// <summary>Where the files of each build of the game are kept: the folder MOONWELL_SCRIPTS names, else Moonwell's folder in the user's local application data.</summary>
        public static string CacheRoot => Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } named
            ? named
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Moonwell", "scripts");

        /// <summary>The names the two files declare: each native and function, and each constant and global, as Lua has them.</summary>
        public static IReadOnlyCollection<string> Names(string commonPath, string blizzardPath)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var declared = new System.Text.RegularExpressions.Regex(@"^\s*(?:constant\s+)?(?:native|function)\s+(\w+)|^\s*constant\s+\w+\s+(\w+)\s*=", System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
            foreach (var path in new[] { commonPath, blizzardPath })
            {
                foreach (System.Text.RegularExpressions.Match match in declared.Matches(File.ReadAllText(path)))
                {
                    names.Add(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
                }
            }

            return names;
        }

        /// <summary>The two files of the install, read into <paramref name="cacheRoot"/> when they are not there yet.</summary>
        /// <param name="gameFolder">The install's folder; null for MOONWELL_WAR3, else the usual folder.</param>
        /// <param name="cacheRoot">The folder that holds a folder for each build of the game.</param>
        /// <param name="fallbackCacheRoot">Optional fallback cache folder if <paramref name="cacheRoot"/> cannot be written.</param>
        /// <param name="log">Optional log receiving a note when falling back to <paramref name="fallbackCacheRoot"/>.</param>
        /// <exception cref="BuildException">There is no install, its storage cannot be read or lacks a file, or the cache cannot be written.</exception>
        public static (string Common, string Blizzard) Find(string? gameFolder, string cacheRoot, string? fallbackCacheRoot = null, TextWriter? log = null)
        {
            if (gameFolder == null && GameInstall.Find() == null && OnlyCached(cacheRoot) is { } cached)
            {
                return cached;
            }

            var (install, build) = Locate(gameFolder);
            try
            {
                return FindInRoot(install, build, cacheRoot);
            }
            catch (CacheWriteException error)
            {
                if (fallbackCacheRoot != null && !string.Equals(Path.GetFullPath(cacheRoot), Path.GetFullPath(fallbackCacheRoot), StringComparison.OrdinalIgnoreCase))
                {
                    log?.WriteLine($"note: script cache {cacheRoot} cannot be written; using {fallbackCacheRoot}");
                    try
                    {
                        return FindInRoot(install, build, fallbackCacheRoot);
                    }
                    catch (CacheWriteException fallbackError)
                    {
                        throw new BuildException(fallbackError.Message);
                    }
                }

                throw new BuildException(error.Message);
            }
        }

        /// <summary>
        /// The files of the one build of the game a cache holds, for a machine with no install, such as a CI runner given the
        /// files with <c>moonwell game scripts --out</c> from another machine; null when the cache holds no build or more than
        /// one, as it is then unknown which the map is for.
        /// </summary>
        private static (string Common, string Blizzard)? OnlyCached(string cacheRoot)
        {
            if (!Directory.Exists(cacheRoot))
            {
                return null;
            }

            var builds = Directory.GetDirectories(cacheRoot)
                .Where(folder => File.Exists(Path.Combine(folder, Common)) && File.Exists(Path.Combine(folder, Blizzard)))
                .ToList();
            return builds.Count == 1 ? (Path.Combine(builds[0], Common), Path.Combine(builds[0], Blizzard)) : null;
        }

        private static (string Common, string Blizzard) FindInRoot(string install, GameBuild build, string cacheRoot)
        {
            var folder = Path.Combine(cacheRoot, build.Key);
            var common = Path.Combine(folder, Common);
            var blizzard = Path.Combine(folder, Blizzard);
            if (!File.Exists(common) || !File.Exists(blizzard))
            {
                try
                {
                    Directory.CreateDirectory(folder);
                }
                catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
                {
                    throw CannotWrite(common);
                }

                try
                {
                    using var storage = CascStorage.Open(install);
                    Keep(storage, Common, common);
                    Keep(storage, Blizzard, blizzard);
                }
                catch (IOException failure)
                {
                    throw new BuildException(failure.Message.StartsWith("The game's storage", StringComparison.Ordinal)
                        ? failure.Message
                        : $"The game's storage in {install} cannot be read: {failure.Message}");
                }
            }

            return (common, blizzard);
        }

        /// <summary>Writes the install's two files into <paramref name="cacheRoot"/>'s folder for its build, each directly and over one already there, so it works where moving a file is denied.</summary>
        /// <param name="gameFolder">The install's folder; null for MOONWELL_WAR3, else the usual folder.</param>
        /// <param name="cacheRoot">The folder that holds a folder for each build of the game.</param>
        /// <returns>The folder the files are in.</returns>
        /// <exception cref="BuildException">There is no install, its storage cannot be read or lacks a file, or the folder cannot be written.</exception>
        public static string Seed(string? gameFolder, string cacheRoot)
        {
            var (install, build) = Locate(gameFolder);
            var folder = Path.Combine(cacheRoot, build.Key);
            try
            {
                Directory.CreateDirectory(folder);
                using var storage = CascStorage.Open(install);
                foreach (var name in new[] { Common, Blizzard })
                {
                    var bytes = storage.Read("War3.w3mod:Scripts/" + name) ?? throw new BuildException($"the game's storage has no Scripts/{name}");
                    var path = Path.Combine(folder, name);
                    try
                    {
                        File.WriteAllBytes(path, bytes);
                    }
                    catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
                    {
                        // A half-written file would be read as the game's by the next build: remove it.
                        Discard(path);
                        throw;
                    }
                }
            }
            catch (UnauthorizedAccessException failure)
            {
                throw new BuildException($"The scripts cannot be written into {folder}: {failure.Message}");
            }
            catch (IOException failure)
            {
                throw new BuildException($"The scripts cannot be written into {folder}, or the game's storage in {install} cannot be read: {failure.Message}");
            }

            return folder;
        }

        private static (string Install, GameBuild Build) Locate(string? gameFolder)
        {
            try
            {
                var install = GameInstall.Require(gameFolder);
                return (install, GameInstall.Build(install));
            }
            catch (Exception failure) when (failure is IOException or InvalidDataException)
            {
                throw new BuildException(failure.Message + " The build reads common.j and Blizzard.j from the game.");
            }
        }

        // Written beside the file and moved into place, so a build running at the same time never reads half of it; the
        // first to move it wins.
        private static void Keep(CascStorage storage, string name, string path)
        {
            if (File.Exists(path))
            {
                return;
            }

            var bytes = storage.Read("War3.w3mod:Scripts/" + name) ?? throw new BuildException($"the game's storage has no Scripts/{name}");
            var written = path + "." + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllBytes(written, bytes);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                Discard(written);
                throw CannotWrite(path);
            }

            try
            {
                File.Move(written, path);
            }
            catch (IOException) when (File.Exists(path))
            {
                File.Delete(written);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                Discard(written);
                throw CannotWrite(path);
            }
        }

        // The message names the cache file and the CLI's way to write both files there. The second way is for a cache
        // elsewhere: --out takes a cache root, which MOONWELL_SCRIPTS then names.
        private static CacheWriteException CannotWrite(string path)
        {
            var root = Path.GetDirectoryName(Path.GetDirectoryName(path))!;
            return new CacheWriteException($"The cache file {path} cannot be written. Write both files there with moonwell game scripts, or into a folder of your own with moonwell game scripts --out \"{root}\" and set {Variable} to that folder.");
        }

        private sealed class CacheWriteException : Exception
        {
            public CacheWriteException(string message)
                : base(message)
            {
            }
        }

        // Removes what a failed write left behind; a file that cannot be removed is left as it is.
        private static void Discard(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
