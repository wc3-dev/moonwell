using System.Security.Cryptography;
using Moonwell.GameData;

namespace Moonwell.Build
{
    /// <summary>
    /// Compares the installed game with the one the natives and the standard objects were made from (<c>Data/MadeFrom.txt</c>,
    /// which <c>Moonwell.Generator natives</c> writes), and says when they differ: after a patch the C# API and the standard
    /// values are the old game's, and nothing else tells. It never stops a build.
    /// </summary>
    internal static class GameVersionCheck
    {
        private const string Resource = "Moonwell.Build.Data.MadeFrom.txt";

        private static readonly object Gate = new object();

        private static readonly HashSet<string> Said = new HashSet<string>(StringComparer.Ordinal);

        private static readonly Lazy<(string Version, string CommonHash)> Made = new Lazy<(string, string)>(ReadMadeFrom);

        /// <summary>The game version the natives and the standard objects were made from.</summary>
        internal static string MadeFromVersion => Made.Value.Version;

        /// <summary>The SHA-256 of the <c>common.j</c> the natives were made from, in lower case hex.</summary>
        internal static string MadeFromCommonHash => Made.Value.CommonHash;

        /// <summary>Warns when the installed game is not the one the data was made from; silent with no install, a version that cannot be read, or the same version.</summary>
        /// <param name="log">The build log.</param>
        /// <param name="once">True to say it once for the process, as <c>moonwell watch</c> builds again and again.</param>
        public static void Warn(TextWriter log, bool once)
        {
            Warn(log, once, null, GameScripts.CacheRoot);
        }

        /// <summary>Warns for the game installed in a folder.</summary>
        /// <param name="log">The build log.</param>
        /// <param name="once">True to say it once for the process.</param>
        /// <param name="installFolder">The install's folder; null for the one MOONWELL_WAR3 names, else the usual folder.</param>
        /// <param name="cacheRoot">The folder that holds the install's <c>common.j</c> for each build of the game.</param>
        internal static void Warn(TextWriter log, bool once, string? installFolder, string cacheRoot)
        {
            string? message;
            try
            {
                message = Installed(installFolder, cacheRoot);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or InvalidDataException or IndexOutOfRangeException or ArgumentException)
            {
                return;
            }

            if (message == null)
            {
                return;
            }

            if (once)
            {
                lock (Gate)
                {
                    if (!Said.Add(message))
                    {
                        return;
                    }
                }
            }

            log.WriteLine(message);
        }

        /// <summary>Makes the warning for a version of the game.</summary>
        /// <param name="installed">The installed game's version (<c>3.0.1.24371</c>).</param>
        /// <param name="commonHash">The SHA-256 of the install's <c>common.j</c> in hex, when it is known.</param>
        /// <returns>The warning; null when the versions are the same or the installed one cannot be read as a version.</returns>
        internal static string? Message(string? installed, string? commonHash)
        {
            var made = Made.Value.Version;
            if (!Version.TryParse(installed, out var have) || !Version.TryParse(made, out var data) || have == data)
            {
                return null;
            }

            var sameNatives = commonHash != null && string.Equals(commonHash, Made.Value.CommonHash, StringComparison.OrdinalIgnoreCase);
            if (have < data)
            {
                return $"warning: the installed game is {installed}, older than {made}, which Moonwell's natives and standard object values were made from: a native or an object value the newer game added is not in yours, so it fails or is ignored there"
                    + (sameNatives ? " (its common.j is the one the natives were made from, so only the object values can differ)" : string.Empty)
                    + $"; update the game to {made} or later";
            }

            var wrong = sameNatives
                ? "its common.j is the one the natives were made from, so the natives are right, but a value of a standard object that the patch changed is the old one in Default and in what the build writes"
                : "a native the patch added is missing from the C# API, one it changed or removed may not work in the game, and a value of a standard object that the patch changed is the old one in Default and in what the build writes";
            return $"warning: the installed game is {installed}, but Moonwell's natives and standard object values were made from {made}: {wrong}; use a Moonwell release made for this game, and until there is one check in the game what the patch changed";
        }

        private static string? Installed(string? installFolder, string cacheRoot)
        {
            if (GameInstall.Find(installFolder) is not { } folder)
            {
                return null;
            }

            var build = GameInstall.Build(folder);
            if (string.IsNullOrWhiteSpace(build.Version))
            {
                return null;
            }

            // The build's compile has kept the install's common.j for this build of the game; without it the natives are not told apart.
            string? hash = null;
            var common = Path.Combine(cacheRoot, build.Key, "common.j");
            if (File.Exists(common))
            {
                hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(common))).ToLowerInvariant();
            }

            return Message(build.Version, hash);
        }

        private static (string Version, string CommonHash) ReadMadeFrom()
        {
            using var stream = typeof(GameVersionCheck).Assembly.GetManifestResourceStream(Resource) ?? throw new InvalidOperationException(Resource + " is not in the assembly");
            using var reader = new StreamReader(stream);
            string version = string.Empty;
            string hash = string.Empty;
            while (reader.ReadLine() is { } line)
            {
                var parts = line.Split('\t');
                if (parts.Length == 2 && parts[0] == "version")
                {
                    version = parts[1].Trim();
                }
                else if (parts.Length == 2 && parts[0] == "common.j")
                {
                    hash = parts[1].Trim().ToLowerInvariant();
                }
            }

            if (version.Length == 0 || hash.Length == 0)
            {
                throw new InvalidOperationException(Resource + " names no version or no common.j hash");
            }

            return (version, hash);
        }
    }
}
