using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Moonwell.Build;

namespace Moonwell.Tool
{
    /// <summary><c>moonwell new</c>: a map project from the template the tool carries, as <c>dotnet new moonwell</c> makes it (decision 253).</summary>
    internal static class NewMap
    {
        // The template's name, replaced by the map's in its file names and code, as dotnet new's sourceName.
        private const string TemplateName = "MoonwellMap";
        private const string Prefix = "template/";

        // The template's name in quotes, the name alone, and the version's mark: the quoted one first, as it holds the second.
        private static readonly Regex Placeholders = new Regex("\"" + TemplateName + "\"|" + TemplateName + "|MOONWELL_VERSION", RegexOptions.CultureInvariant);

        // A package the template's project leaves commented out: the whole reference, and the name after Moonwell.
        private static readonly Regex Commented = new Regex(@"<!--\s*(<PackageReference Include=""Moonwell\.([\w.]+)"" Version=""MOONWELL_VERSION"" />)\s*-->", RegexOptions.CultureInvariant);

        // A melee map's ground, in tiles across and up: room for four starts a long walk apart.
        private const int MeleeSize = 96;

        private const string ObjectsReference = "<PackageReference Include=\"Moonwell.Objects\" Version=\"MOONWELL_VERSION\" />";

        private const string MeleeReference = "<PackageReference Include=\"Moonwell.Melee\" Version=\"MOONWELL_VERSION\" />";

        // The melee map's class: an open lobby for four, the melee flag, and the melee start and victory, in place of the template's one player.
        private const string MeleeMapClass = "using Moonwell;\n\nnamespace MoonwellMap\n{\n    /// <summary>The map's settings: an open lobby for four, who pick race, team and computers in it, and the melee rules.</summary>\n    public sealed class Settings : Map\n    {\n        public Settings()\n        {\n            Name = \"MoonwellMap\";\n            Author = \"\";\n            Description = \"A melee map made with Moonwell.\";\n            RecommendedPlayers = \"4\";\n            Melee = true;\n            Slots.Open(4);\n            Components.Add(new MeleeStart(), new MeleeVictory());\n        }\n    }\n}\n";

        /// <summary>Writes the project into a new folder of the map's name in <paramref name="parent"/>.</summary>
        /// <param name="name">The map's name: the folder as given, and the project file's name and the code's namespace as <see cref="ProjectName"/> derives them.</param>
        /// <param name="parent">The folder to make it in.</param>
        /// <param name="version">The Moonwell version its packages reference.</param>
        /// <param name="codeNamespace">The code's namespace, or null to use the project's name.</param>
        /// <param name="size">The ground's width and height in tiles (J532), as <c>moonwell resize</c> makes it, centered on 0, 0; null keeps the template's.</param>
        /// <param name="packages">The packages to reference besides Moonwell.Objects, by their names with or without <c>Moonwell.</c> (<c>AI</c>, <c>Kit</c>), or <c>all</c>; null for none.</param>
        /// <param name="melee">Whether to make a melee map instead (since 0.63.0): 96 by 96 tiles unless <paramref name="size"/> says otherwise, four starts with a gold mine and trees each, an open lobby for four, and <c>Moonwell.Melee</c> turned on.</param>
        /// <returns>The project's folder.</returns>
        /// <exception cref="BuildException">The name or namespace is not usable, or the folder exists and is not empty, or the size is not one World Editor allows.</exception>
        public static string Write(string name, string parent, string version, string? codeNamespace = null, (int Width, int Height)? size = null, IReadOnlyList<string>? packages = null, bool melee = false)
        {
            var project = ProjectName(name);
            codeNamespace ??= project;
            if (!IsNamespace(codeNamespace))
            {
                throw new BuildException($"\"{codeNamespace}\" cannot be a namespace: use letters, digits and _ only, not starting with a digit");
            }

            if (codeNamespace.Split('.').FirstOrDefault(IsKeyword) is { } keyword)
            {
                throw new BuildException($"\"{keyword}\" cannot be a namespace: it is a reserved C# keyword");
            }

            if (melee)
            {
                size ??= (MeleeSize, MeleeSize);
            }

            if (size is { } wanted)
            {
                MapResize.CheckSize(wanted.Width, "width");
                MapResize.CheckSize(wanted.Height, "height");
            }

            var assembly = typeof(NewMap).Assembly;
            var chosen = Chosen(packages, assembly, melee);
            var folder = Path.Combine(Path.GetFullPath(parent), name);
            if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
            {
                throw new BuildException($"{folder} is not empty; pick another name or folder");
            }

            foreach (var resource in assembly.GetManifestResourceNames().Where(resource => resource.StartsWith(Prefix, StringComparison.Ordinal)))
            {
                var relative = resource[Prefix.Length..].Replace('\\', '/').Replace(TemplateName, project, StringComparison.Ordinal);
                if (melee && (relative == "Start.cs" || relative.StartsWith("Heroes/", StringComparison.Ordinal)))
                {
                    continue;
                }

                var target = Path.Combine(folder, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                using var source = assembly.GetManifestResourceStream(resource)!;
                if (IsText(relative))
                {
                    using var reader = new StreamReader(source);
                    // The name in quotes (the map's name in its code, in the strings file) is the project's; the rest is namespace.
                    var isStrings = relative.EndsWith(".wts", StringComparison.Ordinal);
                    // One pass, so a value put in is never read again as a placeholder.
                    var read = reader.ReadToEnd();
                    if (melee && relative == "Map.cs")
                    {
                        read = MeleeMapClass;
                    }

                    if (relative.EndsWith(".csproj", StringComparison.Ordinal))
                    {
                        read = Commented.Replace(read, match => chosen.Contains(match.Groups[2].Value) ? match.Groups[1].Value : match.Value);
                        if (melee && !read.Contains(MeleeReference, StringComparison.Ordinal))
                        {
                            read = read.Replace(ObjectsReference, ObjectsReference + "\n    " + MeleeReference, StringComparison.Ordinal);
                        }
                    }

                    var text = Placeholders.Replace(read, match => match.Value switch
                    {
                        "\"" + TemplateName + "\"" => $"\"{project}\"",
                        TemplateName => isStrings ? project : codeNamespace,
                        _ => version,
                    });
                    // World Editor's strings file keeps the byte order mark World Editor writes.
                    File.WriteAllText(target, text, isStrings ? new UTF8Encoding(true) : new UTF8Encoding(false));
                }
                else
                {
                    using var written = File.Create(target);
                    source.CopyTo(written);
                }
            }

            if (size is { } resized)
            {
                MapResize.Run(MapProject.Find(folder), resized.Width, resized.Height, false, true, TextWriter.Null);
            }

            if (melee)
            {
                MeleeGround.Write(Path.Combine(folder, "map.w3x"));
            }

            return folder;
        }

        // The package names to turn on; a name the template has no package of stops the new project before any file is written.
        private static HashSet<string> Chosen(IReadOnlyList<string>? packages, Assembly assembly, bool melee)
        {
            var chosen = new HashSet<string>(StringComparer.Ordinal);
            var available = Template(assembly).Select(match => match.Groups[2].Value).ToList();
            foreach (var asked in packages ?? Array.Empty<string>())
            {
                var name = asked.Trim();
                if (name.Equals("all", StringComparison.OrdinalIgnoreCase))
                {
                    chosen.UnionWith(available);
                    continue;
                }

                var bare = name.StartsWith("Moonwell.", StringComparison.OrdinalIgnoreCase) ? name["Moonwell.".Length..] : name;
                if (bare.Equals("Objects", StringComparison.OrdinalIgnoreCase) || (melee && bare.Equals("Melee", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var found = available.FirstOrDefault(have => have.Equals(bare, StringComparison.OrdinalIgnoreCase))
                    ?? throw new BuildException($"\"{asked}\" is no package of the template: use {string.Join(", ", available)}, or all (Objects is always on)");
                chosen.Add(found);
            }

            // A melee map's package is on whatever else is asked for; with the template's own line commented, it is the one turned on.
            if (melee)
            {
                chosen.Add("Melee");
            }

            return chosen;
        }

        private static IEnumerable<Match> Template(Assembly assembly)
        {
            var resource = assembly.GetManifestResourceNames().First(one => one.StartsWith(Prefix, StringComparison.Ordinal) && one.EndsWith(".csproj", StringComparison.Ordinal));
            using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
            return Commented.Matches(reader.ReadToEnd());
        }

        /// <summary>The project's name, and the namespace unless one is given, from the map's name: split at <c>-</c>, <c>.</c> and spaces, each part starting with a capital, <c>_</c> kept, and a <c>_</c> in front of a leading digit.</summary>
        /// <param name="name">The map's name.</param>
        /// <returns>The project's name, as <c>peasant-life-moonwell</c> gives <c>PeasantLifeMoonwell</c>.</returns>
        /// <exception cref="BuildException">The name has a character other than letters, digits, <c>_</c>, <c>-</c>, <c>.</c> and space, or no letter or digit.</exception>
        public static string ProjectName(string name)
        {
            var parts = name.Split(new[] { '-', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var derived = string.Concat(parts.Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
            if (derived.Length == 0 || !derived.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
            {
                throw new BuildException($"\"{name}\" cannot be a map's name: use the letters A to Z (no accents), digits, _, -, . and spaces only (the code's namespace is made from it)");
            }

            return char.IsAsciiDigit(derived[0]) ? "_" + derived : derived;
        }

        // Reserved keywords only: a contextual one, such as var or record, is a valid name.
        private static bool IsKeyword(string name)
        {
            return SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None;
        }

        private static bool IsNamespace(string name)
        {
            return name.Length > 0 && !char.IsAsciiDigit(name[0]) && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
        }

        // The code and project files, and World Editor's strings, which hold the map's name; the map's other files are copied byte for byte.
        private static bool IsText(string relative)
        {
            return Path.GetExtension(relative) is ".cs" or ".csproj" or ".wts" || Path.GetFileName(relative) == ".gitignore";
        }
    }
}
