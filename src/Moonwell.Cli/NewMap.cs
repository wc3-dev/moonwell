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

        /// <summary>Writes the project into a new folder of the map's name in <paramref name="parent"/>.</summary>
        /// <param name="name">The map's name: the folder as given, and the project file's name and the code's namespace as <see cref="ProjectName"/> derives them.</param>
        /// <param name="parent">The folder to make it in.</param>
        /// <param name="version">The Moonwell version its packages reference.</param>
        /// <param name="codeNamespace">The code's namespace, or null to use the project's name.</param>
        /// <param name="size">The ground's width and height in tiles (J532), as <c>moonwell resize</c> makes it, centered on 0, 0; null keeps the template's.</param>
        /// <returns>The project's folder.</returns>
        /// <exception cref="BuildException">The name or namespace is not usable, or the folder exists and is not empty, or the size is not one World Editor allows.</exception>
        public static string Write(string name, string parent, string version, string? codeNamespace = null, (int Width, int Height)? size = null)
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

            if (size is { } wanted)
            {
                MapResize.CheckSize(wanted.Width, "width");
                MapResize.CheckSize(wanted.Height, "height");
            }

            var folder = Path.Combine(Path.GetFullPath(parent), name);
            if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
            {
                throw new BuildException($"{folder} is not empty; pick another name or folder");
            }

            var assembly = typeof(NewMap).Assembly;
            foreach (var resource in assembly.GetManifestResourceNames().Where(resource => resource.StartsWith(Prefix, StringComparison.Ordinal)))
            {
                var relative = resource[Prefix.Length..].Replace('\\', '/').Replace(TemplateName, project, StringComparison.Ordinal);
                var target = Path.Combine(folder, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                using var source = assembly.GetManifestResourceStream(resource)!;
                if (IsText(relative))
                {
                    using var reader = new StreamReader(source);
                    // The name in quotes (the map's name in its code, in the strings file) is the project's; the rest is namespace.
                    var isStrings = relative.EndsWith(".wts", StringComparison.Ordinal);
                    // One pass, so a value put in is never read again as a placeholder.
                    var text = Placeholders.Replace(reader.ReadToEnd(), match => match.Value switch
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

            return folder;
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
                throw new BuildException($"\"{name}\" cannot be a map's name: use letters, digits, _, - and . only (the code's namespace is made from it)");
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
