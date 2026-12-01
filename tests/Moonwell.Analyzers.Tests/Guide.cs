using System.Text;
using System.Text.RegularExpressions;

namespace Moonwell.Analyzers.Tests;

/// <summary>The map maker's guide, docs/guide.md, read as GitHub shows it: its lines, its headings and their anchors.</summary>
internal static class Guide
{
    private static readonly Lazy<string[]> Read = new(() => File.ReadAllLines(Path.Combine(RepositoryRoot(), "docs", "guide.md")));

    /// <summary>The guide's lines.</summary>
    public static string[] Lines => Read.Value;

    /// <summary>The guide's headings outside code blocks, in order: the line index, the level (2 for ##), the text and the anchor GitHub gives it.</summary>
    public static List<(int Line, int Level, string Text, string Anchor)> Headings()
    {
        var headings = new List<(int, int, string, string)>();
        var used = new Dictionary<string, int>();
        var inCode = false;
        for (var i = 0; i < Lines.Length; i++)
        {
            var line = Lines[i];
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

    /// <summary>The links of a line to a place in the guide itself, as the anchors after the #.</summary>
    public static IEnumerable<string> AnchorLinks(string line)
    {
        return Regex.Matches(line, @"\]\(#([^)\s]+)\)").Select(m => m.Groups[1].Value);
    }

    private static string RepositoryRoot()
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
