namespace Moonwell.Build
{
    /// <summary>Writes the C# files the build gives the map's compile (<c>build\generated</c>) without moving the time of one that holds the same text.</summary>
    internal static class GeneratedFile
    {
        /// <summary>
        /// Writes a file, unless it holds this text already. A file written anew is newer than the compiled map, so <c>dotnet build</c> compiles
        /// the map again, for the 3 to 8 seconds that takes, though nothing in it changed.
        /// </summary>
        /// <param name="path">The file.</param>
        /// <param name="text">What it holds.</param>
        /// <param name="inputs">
        /// The files it is made from, when something compares their times with its own (<c>MoonwellCheckData</c> does for the data files): a file that
        /// holds the text but is older than one of them is touched, so that it reads as made from them, and it is compiled again only then.
        /// </param>
        public static void Write(string path, string text, IEnumerable<string>? inputs = null)
        {
            if (!File.Exists(path) || File.ReadAllText(path) != text)
            {
                File.WriteAllText(path, text);
                return;
            }

            var written = File.GetLastWriteTimeUtc(path);
            if (inputs != null && inputs.Any(input => File.Exists(input) && File.GetLastWriteTimeUtc(input) > written))
            {
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
            }
        }
    }
}
