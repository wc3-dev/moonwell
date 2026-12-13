using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;

namespace Moonwell.Build
{
    public static partial class ObjectMigration
    {
        // Folders of a project that hold no code of the map's own: what the builds and the tools write.
        private static readonly string[] OutsideCode = { "obj", "bin", "build", ".git", ".vs", ".idea" };

        /// <summary>
        /// Rewrites the object classes of the map project in a folder: finds the project (<see cref="MapProject.Find"/>), asks
        /// <c>dotnet msbuild</c> for the C# files it compiles, the references it resolves (restoring its packages first) and its
        /// symbols, and migrates the files under the project's folder. With <paramref name="write"/> the files are written; the
        /// rest only reports.
        /// </summary>
        /// <param name="folder">The project's folder, or its <c>.csproj</c>.</param>
        /// <param name="write">True to write the changed files in place.</param>
        /// <param name="log">Where progress goes.</param>
        /// <returns>What was, or would be, changed.</returns>
        /// <exception cref="BuildException">The project cannot be loaded, or has no <c>Moonwell.Objects</c>.</exception>
        public static Outcome Run(string folder, bool write, TextWriter log)
        {
            var project = MapProject.Find(folder);
            var (compiled, references, symbols) = Load(project, log);
            var root = project.Folder;
            var files = compiled
                .Where(File.Exists)
                .Select(path => (Path: path, Editable: IsOwnCode(root, path)))
                .ToList();
            return MigrateFiles(root, files, references, symbols, write, log);
        }

        /// <summary>
        /// Reads the files, migrates them and, with <paramref name="write"/>, writes the changed ones back with the encoding they had: a byte order
        /// mark kept or not as it was, and the line endings and everything else the rewrite does not touch.
        /// </summary>
        /// <param name="root">The folder the reported paths are relative to.</param>
        /// <param name="files">The files, and whether each may be rewritten.</param>
        /// <param name="references">What the project references.</param>
        /// <param name="symbols">The project's preprocessor symbols.</param>
        /// <param name="write">True to write.</param>
        /// <param name="log">Where progress goes.</param>
        /// <returns>What was, or would be, changed; its paths are relative to <paramref name="root"/>.</returns>
        public static Outcome MigrateFiles(string root, IReadOnlyList<(string Path, bool Editable)> files, IReadOnlyList<MetadataReference> references, IReadOnlyList<string> symbols, bool write, TextWriter log)
        {
            var sources = new List<Source>();
            var encodings = new Dictionary<string, (Encoding Encoding, bool Bom)>(StringComparer.Ordinal);
            var unreadable = new List<Left>();
            foreach (var (path, editable) in files)
            {
                var relative = Path.GetRelativePath(root, path);
                var bytes = File.ReadAllBytes(path);
                if (!TryDecode(bytes, out var text, out var encoding, out var bom))
                {
                    unreadable.Add(new Left(relative, 1, "is not UTF-8 or UTF-16 text, so it is not touched"));
                    continue;
                }

                encodings[relative] = (encoding, bom);
                sources.Add(new Source(relative, text, editable));
            }

            var outcome = Migrate(sources, references, symbols);
            var result = new Outcome(outcome.Changes, outcome.LeftForHand, outcome.Unreadable.Concat(unreadable).ToList(), outcome.Texts);
            if (write)
            {
                foreach (var (relative, text) in result.Texts)
                {
                    var (encoding, bom) = encodings[relative];
                    var preamble = bom ? encoding.GetPreamble() : Array.Empty<byte>();
                    File.WriteAllBytes(Path.Combine(root, relative), preamble.Concat(encoding.GetBytes(text)).ToArray());
                }
            }

            return result;
        }

        private static bool IsOwnCode(string root, string path)
        {
            var relative = Path.GetRelativePath(root, path);
            if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
            {
                return false;
            }

            return !OutsideCode.Contains(relative.Split(Path.DirectorySeparatorChar)[0], StringComparer.OrdinalIgnoreCase);
        }

        private static bool TryDecode(byte[] bytes, out string text, out Encoding encoding, out bool bom)
        {
            text = string.Empty;
            bom = true;
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                encoding = new UTF8Encoding(true, true);
                text = encoding.GetString(bytes, 3, bytes.Length - 3);
                return true;
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE && !(bytes.Length >= 4 && bytes[2] == 0 && bytes[3] == 0))
            {
                encoding = new UnicodeEncoding(false, true, true);
                text = encoding.GetString(bytes, 2, bytes.Length - 2);
                return true;
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                encoding = new UnicodeEncoding(true, true, true);
                text = encoding.GetString(bytes, 2, bytes.Length - 2);
                return true;
            }

            bom = false;
            encoding = new UTF8Encoding(false, true);
            try
            {
                text = encoding.GetString(bytes);
                return true;
            }
            catch (DecoderFallbackException)
            {
                return false;
            }
        }

        // The C# files the project compiles, what it references and the symbols it compiles with, as dotnet msbuild resolves them; it
        // restores the packages first, so a project that has never been restored loads too.
        private static (IReadOnlyList<string> Compiled, IReadOnlyList<MetadataReference> References, IReadOnlyList<string> Symbols) Load(MapProject project, TextWriter log)
        {
            var start = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = project.Folder,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (var argument in new[] { "msbuild", project.ProjectFile, "-restore", "-nologo", "-t:ResolveAssemblyReferences;FindReferenceAssembliesForReferences", "-getItem:ReferencePathWithRefAssemblies", "-getItem:Compile", "-getProperty:DefineConstants", "--disable-build-servers" })
            {
                start.ArgumentList.Add(argument);
            }

            using var process = new Process { StartInfo = start };
            var output = new StringBuilder();
            var errors = new StringBuilder();
            process.OutputDataReceived += (_, line) =>
            {
                if (line.Data != null)
                {
                    lock (output)
                    {
                        output.AppendLine(line.Data);
                    }
                }
            };
            process.ErrorDataReceived += (_, line) =>
            {
                if (line.Data != null)
                {
                    lock (output)
                    {
                        errors.AppendLine(line.Data);
                    }
                }
            };
            try
            {
                process.Start();
            }
            catch (System.ComponentModel.Win32Exception)
            {
                throw new BuildException("dotnet is not installed or not on the PATH");
            }

            log.WriteLine("moonwell: reading " + Path.GetFileName(project.ProjectFile) + "'s files and references");
            process.StandardInput.Close();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();
            var text = output.ToString();
            var open = text.IndexOf('{', StringComparison.Ordinal);
            var close = text.LastIndexOf('}');
            if (process.ExitCode != 0 || open < 0 || close < open)
            {
                var lines = (text + errors).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(line => line.Contains("error", StringComparison.OrdinalIgnoreCase)).Take(5);
                throw new BuildException("cannot load " + Path.GetFileName(project.ProjectFile) + ": " + string.Join(" ", lines) + " (the project must restore its packages; run dotnet restore in its folder)");
            }

            using var answer = JsonDocument.Parse(text.Substring(open, close - open + 1));
            List<string> Paths(string item) => answer.RootElement.TryGetProperty("Items", out var items) && items.TryGetProperty(item, out var found)
                ? found.EnumerateArray().Select(one => one.GetProperty("FullPath").GetString()!).ToList()
                : new List<string>();
            var references = Paths("ReferencePathWithRefAssemblies").Where(File.Exists).Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)).ToList();
            var symbols = (answer.RootElement.GetProperty("Properties").GetProperty("DefineConstants").GetString() ?? string.Empty)
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return (Paths("Compile"), references, symbols);
        }
    }
}
