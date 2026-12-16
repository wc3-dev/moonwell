using System.Text;
using System.Text.RegularExpressions;

namespace Moonwell.Build
{
    /// <summary>
    /// The files a build step names with <c>Reads</c>: a pattern from the project's folder, with <c>*</c> for any letters of a name,
    /// <c>?</c> for one and <c>**</c> for any folders (<c>Chapters/**/*.cs</c>), which <see cref="BuildTimeCode"/> adds to what it
    /// fingerprints.
    /// </summary>
    internal static class ReadGlob
    {
        /// <summary>The files a pattern names, by their full paths in name order; none when its folder is not there.</summary>
        /// <param name="folder">The project's folder.</param>
        /// <param name="pattern">The pattern.</param>
        public static List<string> Files(string folder, string pattern)
        {
            var parts = pattern.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            var plain = parts.TakeWhile(part => part.IndexOfAny(new[] { '*', '?' }) < 0).Count();
            if (plain == parts.Length)
            {
                var one = Path.GetFullPath(Path.Combine(new[] { folder }.Concat(parts).ToArray()));
                return File.Exists(one) ? new List<string> { one } : new List<string>();
            }

            var start = Path.GetFullPath(Path.Combine(new[] { folder }.Concat(parts.Take(plain)).ToArray()));
            if (!Directory.Exists(start))
            {
                return new List<string>();
            }

            var rest = parts.Skip(plain).ToList();
            var expression = new Regex("^" + Expression(string.Join('/', rest)) + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            var deep = rest.Count > 1 || rest[0].Contains("**", StringComparison.Ordinal);
            return Directory.EnumerateFiles(start, "*", deep ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                .Where(file => expression.IsMatch(Path.GetRelativePath(start, file).Replace('\\', '/')))
                .OrderBy(file => file, StringComparer.Ordinal)
                .ToList();
        }

        // The regular expression of the part of a pattern after its plain folders.
        private static string Expression(string pattern)
        {
            var text = new StringBuilder();
            for (var at = 0; at < pattern.Length; at++)
            {
                if (pattern[at] == '*' && at + 1 < pattern.Length && pattern[at + 1] == '*')
                {
                    var folders = at + 2 < pattern.Length && pattern[at + 2] == '/';
                    text.Append(folders ? "(?:.*/)?" : ".*");
                    at += folders ? 2 : 1;
                }
                else if (pattern[at] == '*')
                {
                    text.Append("[^/]*");
                }
                else if (pattern[at] == '?')
                {
                    text.Append("[^/]");
                }
                else
                {
                    text.Append(Regex.Escape(pattern[at].ToString()));
                }
            }

            return text.ToString();
        }
    }
}
