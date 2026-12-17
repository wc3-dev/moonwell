using System.Text;
using System.Text.RegularExpressions;

namespace Moonwell.Analyzers.Tests;

/// <summary>Markdown read as GitHub shows it: the headings of a file and the anchors GitHub gives them.</summary>
internal static class Markdown
{
    /// <summary>The headings of lines outside code blocks, in order: the line index, the level (2 for ##), the text and the anchor GitHub gives it.</summary>
    public static List<(int Line, int Level, string Text, string Anchor)> Headings(string[] lines)
    {
        var headings = new List<(int, int, string, string)>();
        var used = new Dictionary<string, int>();
        var inCode = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                inCode = !inCode;
                continue;
            }

            var match = Regex.Match(line, "^(#{1,6}) (.+)$");
            if (inCode || !match.Success)
            {
                continue;
            }

            var text = match.Groups[2].Value.Trim();
            var anchor = Slug(text);
            used.TryGetValue(anchor, out var count);
            used[anchor] = count + 1;
            headings.Add((i, match.Groups[1].Length, text, count == 0 ? anchor : anchor + "-" + count));
        }

        return headings;
    }

    /// <summary>The anchor GitHub makes of a heading: lower case, a hyphen for each space, and every character but letters, digits, hyphens and underscores dropped.</summary>
    public static string Slug(string heading)
    {
        var slug = new StringBuilder();
        foreach (var c in heading.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c) || c == '-' || c == '_')
            {
                slug.Append(c);
            }
            else if (c == ' ')
            {
                slug.Append('-');
            }
        }

        return slug.ToString();
    }

    /// <summary>The folder that holds Moonwell.slnx.</summary>
    public static string RepositoryRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "Moonwell.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("Moonwell.slnx is not above " + AppContext.BaseDirectory);
    }
}
