using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;
using Moonwell.Build;

namespace Moonwell.Tool
{
    /// <summary>
    /// Runs a map with the Moonwell version its project is pinned to (J484). A map's <c>Moonwell.*</c> package references name
    /// one version, and the build reads the internals of those packages, so a <c>moonwell</c> of another version cannot build it.
    /// When the versions differ the command is passed to a <c>moonwell</c> of the pinned version if the machine has one: the one
    /// in the map's local tool manifest (<c>.config\dotnet-tools.json</c>, as <c>dotnet tool run</c> finds), or one installed
    /// side by side in <c>%USERPROFILE%\.moonwell\&lt;version&gt;</c>. Without one it says which command installs it.
    /// </summary>
    internal static class PinnedVersion
    {
        /// <summary>Set for the <c>moonwell</c> that was passed a command, so that it never passes it on again.</summary>
        public const string PassedOn = "MOONWELL_PASSED_ON";

        private const string ToolName = "Moonwell.Cli";

        /// <summary>Where the commands that need the pinned version run: the program and its arguments, or the reason there is none.</summary>
        /// <param name="Version">The version the map's packages have.</param>
        /// <param name="Program">The program that runs it, or null when the machine has none.</param>
        /// <param name="Arguments">The arguments to put before the command's own, when <paramref name="Program"/> is <c>dotnet</c>.</param>
        /// <param name="Missing">When <paramref name="Program"/> is null: the message that says how to get it.</param>
        public sealed record Target(string Version, string? Program, IReadOnlyList<string> Arguments, string Missing);

        /// <summary>The version a map's Moonwell packages are pinned to.</summary>
        /// <param name="project">The map's <c>.csproj</c> file.</param>
        /// <returns>The version, or null when the project names none, or names more than one, or one that is a property.</returns>
        public static string? Pinned(string project)
        {
            if (!File.Exists(project))
            {
                return null;
            }

            XDocument document;
            try
            {
                document = XDocument.Load(project);
            }
            catch (System.Xml.XmlException)
            {
                return null;
            }

            var versions = document.Descendants()
                .Where(element => element.Name.LocalName == "PackageReference")
                .Where(element => ((string?)element.Attribute("Include") ?? string.Empty) is var id && (id == "Moonwell" || id.StartsWith("Moonwell.", StringComparison.Ordinal)))
                .Select(element => (string?)element.Attribute("Version") ?? element.Elements().FirstOrDefault(child => child.Name.LocalName == "Version")?.Value)
                .Where(version => !string.IsNullOrWhiteSpace(version))
                .Select(version => version!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            return versions.Count == 1 && !versions[0].Contains("$(", StringComparison.Ordinal) ? versions[0] : null;
        }

        /// <summary>Finds what runs a command of a map pinned to another version than this tool's.</summary>
        /// <param name="project">The map's <c>.csproj</c> file.</param>
        /// <param name="toolVersion">This tool's version.</param>
        /// <param name="home">The user's folder, where side-by-side installs are.</param>
        /// <returns>Null when the map is pinned to this version or to none; else where the pinned version runs from, or how to get it.</returns>
        public static Target? Find(string project, string toolVersion, string home)
        {
            var pinned = Pinned(project);
            if (pinned == null || string.Equals(pinned, toolVersion, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (InManifest(Path.GetDirectoryName(Path.GetFullPath(project))!, pinned))
            {
                return new Target(pinned, "dotnet", new[] { "tool", "run", "moonwell", "--" }, string.Empty);
            }

            var folder = Path.Combine(home, ".moonwell", pinned);
            var exe = Path.Combine(folder, OperatingSystem.IsWindows() ? "moonwell.exe" : "moonwell");
            if (File.Exists(exe))
            {
                return new Target(pinned, exe, Array.Empty<string>(), string.Empty);
            }

            return new Target(pinned, null, Array.Empty<string>(),
                $"the map's Moonwell packages are {pinned} and this moonwell is {toolVersion}, and they must be one version. Install {pinned} next to this one with "
                + $"dotnet tool install {ToolName} --version {pinned} --tool-path \"{folder}\" and run the command again (moonwell then passes it on to that version), "
                + $"or add it to the map's tool manifest with dotnet tool install {ToolName} --version {pinned} --local and run dotnet tool run moonwell, "
                + $"or run dotnet tool update -g {ToolName} --version {pinned}"
                + (BreakingLine(pinned, toolVersion) is { } breaking ? "\n" + breaking : string.Empty));
        }

        /// <summary>The line that names the page of what a map has to change between two versions, for a map older than the tool.</summary>
        /// <param name="pinned">The version the map's packages have.</param>
        /// <param name="toolVersion">This tool's version.</param>
        /// <returns>Null when the map's version is not the older one, or either is no version; else the line.</returns>
        public static string? BreakingLine(string pinned, string toolVersion)
        {
            if (!TryNumbers(pinned, out var pinnedNumbers) || !TryNumbers(toolVersion, out var toolNumbers) || pinnedNumbers >= toolNumbers)
            {
                return null;
            }

            return $"What a map has to change between {pinned} and {toolVersion}: https://github.com/wc3-dev/moonwell/blob/main/docs/breaking.md";
        }

        /// <summary>The note for a build run by a newer tool than the map's packages (J533): the guide it reads is the pinned version's, not this tool's.</summary>
        /// <param name="project">The map's <c>.csproj</c> file.</param>
        /// <param name="toolVersion">This tool's version.</param>
        /// <returns>Null when the map is pinned to none, or to this version or a newer one; else the note.</returns>
        public static string? NewerNote(string project, string toolVersion)
        {
            var pinned = Pinned(project);
            if (pinned == null || !TryNumbers(pinned, out var pinnedNumbers) || !TryNumbers(toolVersion, out var toolNumbers) || toolNumbers <= pinnedNumbers)
            {
                return null;
            }

            return $"this moonwell is {toolVersion} and the map's Moonwell packages are {pinned}; the guide on GitHub's main branch may describe members the packages lack; the guide for {pinned} is at https://github.com/wc3-dev/moonwell/blob/v{pinned}/docs/guide.md";
        }

        // The version's numbers without a prerelease or build suffix.
        private static bool TryNumbers(string text, out Version version)
        {
            var end = text.IndexOfAny(new[] { '-', '+' });
            return Version.TryParse(end < 0 ? text : text[..end], out version!);
        }

        /// <summary>Passes a command to the pinned version and waits for it.</summary>
        /// <param name="target">What <see cref="Find"/> found; its program is not null.</param>
        /// <param name="args">The command's arguments.</param>
        /// <param name="workingFolder">The folder to run in, the one the command was given in.</param>
        /// <returns>The pinned version's exit code.</returns>
        public static int Run(Target target, IEnumerable<string> args, string workingFolder)
        {
            var info = new ProcessStartInfo(target.Program!) { UseShellExecute = false, WorkingDirectory = workingFolder };
            foreach (var argument in target.Arguments.Concat(args))
            {
                info.ArgumentList.Add(argument);
            }

            info.Environment[PassedOn] = "1";
            using var process = Process.Start(info) ?? throw new BuildException($"the Moonwell {target.Version} tool did not start");
            process.WaitForExit();
            return process.ExitCode;
        }

        // Whether the nearest local tool manifest above the map lists Moonwell.Cli at the version.
        private static bool InManifest(string folder, string version)
        {
            for (var at = new DirectoryInfo(folder); at != null; at = at.Parent)
            {
                var manifest = Path.Combine(at.FullName, ".config", "dotnet-tools.json");
                if (!File.Exists(manifest))
                {
                    continue;
                }

                try
                {
                    using var document = JsonDocument.Parse(File.ReadAllText(manifest));
                    if (document.RootElement.TryGetProperty("tools", out var tools) && tools.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var tool in tools.EnumerateObject())
                        {
                            if (string.Equals(tool.Name, ToolName, StringComparison.OrdinalIgnoreCase)
                                && tool.Value.TryGetProperty("version", out var found)
                                && string.Equals(found.GetString(), version, StringComparison.OrdinalIgnoreCase))
                            {
                                return true;
                            }
                        }
                    }
                }
                catch (JsonException)
                {
                    // A manifest dotnet cannot read is none.
                }

                // dotnet reads the nearest manifest unless it says it is the root, and goes on up for others.
                if (IsRootManifest(manifest))
                {
                    return false;
                }
            }

            return false;
        }

        private static bool IsRootManifest(string manifest)
        {
            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(manifest));
                return document.RootElement.TryGetProperty("isRoot", out var root) && root.ValueKind == JsonValueKind.True;
            }
            catch (JsonException)
            {
                return true;
            }
        }
    }
}
